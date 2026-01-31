using Doozy.Engine;
using Newtonsoft.Json;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum SelectionMode
{
    DEFAULT,
    ATTACK,
    ABILITY_TARGET, // TODO: Need more modes for different kinds of ability secondary input
    DRAW_POLYGON,
    SELECT_SPAWN_LOC,
    SELECT_UNIT_TO_DELETE,
    SELECT_BASE_TO_SWAP_TEAM,
    SELECT_BUILDING_TO_RESTORE,
    WHITEBOARD,
    SELECT_FUEL_DEPOT_TO_EDIT,
    SELECT_AMMO_DEPOT_TO_EDIT,
    SELECT_UNIT_TO_MOVE,
    SELECT_LOCATION_TO_MOVE,
    SELECT_LOCATION_TO_STORM,
    SELECT_RUNWAY_TO_REPAIR,
    SELECT_AIR_REFUEL,
    SELECT_LOCATION_TO_REDEPLOY
}

/// <summary>
/// Class that handles mouse input and selection
/// </summary>
public class MouseController : MonoBehaviour //TODO unit commander and base commander can only interact with airunits/radar+building respectively
{
    public static MouseController Instance;

    [SerializeField]
    Camera Camera;
    [SerializeField]
    RectTransform SelectionBox;
    [SerializeField]
    Transform abilityPanel;
    [SerializeField]
    Button abilityButtonPrefab;
    [SerializeField]
    Transform munitionsPanel;
    [SerializeField]
    Button munitionsButtonPrefab;
    [SerializeField]
    RunwayActionMenu runwayActionMenu;

    public List<Unit> SelectedUnits
    {
        get;
        protected set;
    }

    /// <summary>
    /// only one building may be selected at a time
    /// </summary>
    Building selectedBuilding;
    public Building SelectedBuilding
    {
        get => selectedBuilding;
        protected set
        {
            DeselectAllUnits();
            selectedBuilding = value;
        }
    }
    MunitionData selectedMunition;
    Building prevBuildingHovered;

    public List<Interactable> SelectedInteractables
    {
        get => selectedBuilding == null ? SelectedUnits.ToList<Interactable>() : SelectedUnits.ToList<Interactable>().Concat(new List<Interactable>() { selectedBuilding }).ToList();
    }
    Vector3 p1;
    Vector3 p2;
    bool dragSelect;
    bool clickUI = false;


    public SelectionMode mode { get; protected set; }

    private static StandaloneInputModuleV2 currentInput;
    private StandaloneInputModuleV2 CurrentInput
    {
        get
        {
            if (currentInput == null)
            {
                currentInput = EventSystem.current.currentInputModule as StandaloneInputModuleV2;
                if (currentInput == null)
                {
                    Debug.LogError("Missing StandaloneInputModuleV2.");
                    // some error handling
                }
            }

            return currentInput;
        }
    }

    public PlayerRole playerRole { get { return GameDataManager.Instance.GetLocalPlayerRole(); } }
    protected bool isDevMode = false;

    private void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        SelectionBox.gameObject.SetActive(false);
        SetSelectionMode(SelectionMode.DEFAULT);
        SelectedUnits = new List<Unit>();

#if DEBUG_DEVMODE
        isDevMode = true;
#endif
    }

    // Update is called once per frame
    void Update()
    {
        switch(mode)
        {
            case SelectionMode.DEFAULT:
                CheckBuildingInfo();
                UpdateSelection();
                UpdateMoveUnit();
                break;
            case SelectionMode.ATTACK:
                CheckBuildingInfo();
                SelectMunitionTarget();
                UpdateMoveUnit(); //when targeting, allow movement
                break;
            case SelectionMode.WHITEBOARD:
                CheckBuildingInfo();
                break;
            case SelectionMode.ABILITY_TARGET:
                break;
            case SelectionMode.DRAW_POLYGON:
                DrawPoint();
                break;
            case SelectionMode.SELECT_SPAWN_LOC:
                SelectNewUnitLoc();
                break;
            case SelectionMode.SELECT_UNIT_TO_DELETE:
                SelectUnitToDelete();
                break;
            case SelectionMode.SELECT_BASE_TO_SWAP_TEAM:
                SelectBaseToSwapTeam();
                break;
            case SelectionMode.SELECT_BUILDING_TO_RESTORE:
                CheckBuildingInfo();
                SelectBuildingToRestore();
                break;
            case SelectionMode.SELECT_FUEL_DEPOT_TO_EDIT:
                SelectFuelDepotToEdit();
                break;
            case SelectionMode.SELECT_AMMO_DEPOT_TO_EDIT:
                SelectAmmoDepotToEdit();
                break;
            case SelectionMode.SELECT_UNIT_TO_MOVE:
                SelectUnitToMove();
                break;
            case SelectionMode.SELECT_LOCATION_TO_MOVE:
                SelectLocationToMove();
                break;
            case SelectionMode.SELECT_LOCATION_TO_STORM:
                SelectStormLoc();
                break;
            case SelectionMode.SELECT_RUNWAY_TO_REPAIR:
                SelectRunwayToRepair();
                break;
            case SelectionMode.SELECT_AIR_REFUEL:
                SelectAirRefuel();
                break;
            case SelectionMode.SELECT_LOCATION_TO_REDEPLOY:
                SelectLocationToRedeploy();
                break;
        }
    }

    public void SetSelectionModeSpawnUnit()
    {
        SetSelectionMode(SelectionMode.SELECT_SPAWN_LOC);
    }

    /// <summary>
    /// Set new selection mode and change UI accordingly
    /// </summary>
    /// <param name="newMode"></param>
    public void SetSelectionMode(SelectionMode newMode)
    {
        mode = newMode;
        switch (newMode)
        {
            case SelectionMode.DEFAULT:
                munitionsPanel.gameObject.SetActive(true);
                abilityPanel.gameObject.SetActive(true);
                break;
            case SelectionMode.ATTACK:
            case SelectionMode.ABILITY_TARGET:
                munitionsPanel.gameObject.SetActive(false);
                abilityPanel.gameObject.SetActive(false);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    void CheckBuildingInfo()
    {
        prevBuildingHovered?.ShowInfoPopup(false);
        prevBuildingHovered = null;
        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        int layerMask = 1 << 9; // only hit building layer

        // show info popup of building on mouse over
        if (Physics.Raycast(ray, out hit, 50000f, layerMask))
        {
            Building building = hit.transform.gameObject.GetComponentInParent<Building>();
            if (building != null && (GameManager.Instance.isAdmin || building.team == GameDataManager.Instance.GetLocalPlayerTeam() || (building.team != GameDataManager.Instance.GetLocalPlayerTeam() && building.isIdentified)))
            {
                building.ShowInfoPopup(true);
                prevBuildingHovered = building;
            }
        }
    }

    /// <summary>
    /// Update unit selection based on mouse left click (with left control for inclusive select) and dragging selection box
    /// </summary>
    void UpdateSelection()
    {
        //1. when left mouse button clicked (but not released)
        if (Input.GetMouseButtonDown(0))
        {
            //Debug.Log($"mouse down 1 {EventSystem.current.IsPointerOverGameObject()}");
            p1 = Input.mousePosition;
            if (EventSystem.current.IsPointerOverGameObject())
            {
                clickUI = true;
                return;
            }
            //temporarily comment out until we need a fix for its absence
            clickUI = false;
        }

        //2. while left mouse button held
        if (Input.GetMouseButton(0))
        {
            //Debug.Log("mouse down 2");
            if (clickUI)
            {
                return;
            }
            if ((p1 - Input.mousePosition).magnitude > 40)
            {
                ResizeSelectionBox();
                dragSelect = true;
            }
        }

        //3. when mouse button comes up
        if (Input.GetMouseButtonUp(0))
        {
            //Debug.Log("mouse down 3");
            if (clickUI)
            {
                return;
            }

            if (dragSelect == false) //single select
            {
                RaycastHit hit;
                Ray ray = Camera.ScreenPointToRay(p1);
                int layerMask = 1 << 9; // only hit unit layer

                if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
                {
                    Unit selectedUnit = hit.transform.gameObject.GetComponentInParent<Unit>();
                    Building selectedbd = hit.transform.gameObject.GetComponentInParent<Building>();

                    if (selectedUnit == null && selectedbd == null)
                    { //nothing is hit. clear all selection
                        DeselectEverything();
                    }
                    if (selectedUnit != null)
                    { //selected interactable is unit
                        if (Input.GetKey(KeyCode.LeftControl) && selectedUnit != null) //inclusive select units
                        {
                            if (SelectedUnits.Contains(selectedUnit))
                            {
                                // if already contains, deselect
                                DeselectUnit(selectedUnit);
                            }
                            else if (SelectedUnits.Count == 0 || SelectedUnits[0].GetType() == selectedUnit.GetType())
                            {
                                SelectUnit(selectedUnit);
                            }
                        }
                        // else if (SelectedUnits.Count == 0 || SelectedUnits[0].GetType() == selectedUnit.GetType())
                        else 
                        { //exclusive selected
                            DeselectEverything();
                            SelectUnit(selectedUnit);
                        }
                    }
                    else
                    { //selected interactable is building
                        SelectBuilding(selectedbd);
                    }
                }
                else //if we didnt hit something
                {
                    if (Input.GetKey(KeyCode.LeftControl))
                    {
                        //do nothing
                    }
                    else
                    {
                        DeselectEverything();
                    }
                }
            }
            else
            { //multiple select by drawing rectangle
                float pixelsToWorld = Camera.orthographicSize / (Screen.height / 2f);
                float boxWidth = SelectionBox.sizeDelta.x * pixelsToWorld;
                float boxHeight = SelectionBox.sizeDelta.y * pixelsToWorld;
                Vector3 boxSize = new Vector3(boxWidth, 200, boxHeight);
                int layerMask = 1 << 9; // only hit unit layer

                Vector3 boxPosition = Camera.ScreenToWorldPoint(SelectionBox.anchoredPosition);

                RaycastHit gridHit;
                int gridMask = 1 << 8; // grid layer
                Ray ray = Camera.ScreenPointToRay(SelectionBox.anchoredPosition);

                if (Physics.Raycast(ray, out gridHit, 50000.0f, gridMask))
                {
                    boxPosition = gridHit.point;
                }

                RaycastHit[] hits = Physics.BoxCastAll(
                    boxPosition,
                    boxSize / 2,
                    new Vector3(0, 1, 0),
                    Quaternion.identity,
                    maxDistance: 500.0f,
                    layerMask: layerMask
                );

                Debug.Log($"multiple {hits.Length} select by drawing rectangle");
                if (hits.Length == 0)
                {
                    DeselectEverything();
                }
                else
                {
                    DeselectEverything();
                    if (hits.Length == 1 && hits[0].transform.gameObject.GetComponentInParent<Building>() != null)
                    {
                        //only one is hit and its a building
                        SelectBuilding(hits[0].transform.gameObject.GetComponentInParent<Building>());

                    }
                    else
                    {
                        foreach (RaycastHit hit in hits)
                        {
                            // Debug.Log(hit.transform.gameObject.name);
                            Unit selectedUnit = hit.transform.gameObject.GetComponentInParent<Unit>();
                            if (selectedUnit == null)
                            {
                                continue;
                            }
                            if (SelectedUnits.Count > 0)
                            {
                                // multiple select for air unit only
                                if (SelectedUnits[0].GetType() == selectedUnit.GetType() && selectedUnit is AirUnit)
                                {
                                    SelectUnit(selectedUnit);
                                }
                            }
                            else
                            {
                                SelectUnit(selectedUnit);
                            }
                        }
                    }
                }

            }

            dragSelect = false;
            SelectionBox.gameObject.SetActive(false);
            //UpdateAbilityPanel();
            UpdateMunitionsPanel();
            AirAttackManager.Instance.RefreshDisplay();
        }
    }

    /// <summary>
    /// Resize selection box based on mouse position
    /// </summary>
    void ResizeSelectionBox()
    {
        p2 = Input.mousePosition;
        float width = p2.x - p1.x;
        float height = p2.y - p1.y;

        SelectionBox.gameObject.SetActive(true);
        SelectionBox.anchoredPosition = p1 + new Vector3(width / 2, height / 2);
        SelectionBox.sizeDelta = new Vector2(Mathf.Abs(width), Mathf.Abs(height));
    }

    /// <summary>
    /// Check if mouse clicks on valid munition target, then calls the currently selected unit to fire at the target if true
    /// </summary>
    void SelectMunitionTarget()
    {
        // Debug.Log("SelectMunitionTarget");

        Unit attackUnit = SelectedUnits[0];

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                Interactable targetedInteractable = hit.transform.gameObject.GetComponentInParent<Interactable>();
                //if (selectedUnit == null || attackUnit == selectedUnit)
                //{
                //    // do nothing
                //}
                //else if (Vector3.Distance(attackUnit.transform.position, selectedUnit.transform.position) > selectedMunition.range)
                //{
                //    selectedUnit.OnDeselected();
                //}
                //else
                //{
                //    //attackUnit.FireAt(selectedUnit, selectedMunition.speed);
                //    selectedUnit.OnDeselected();
                //}
                if (!targetedInteractable.targetIndicator.gameObject.activeSelf)
                {
                    Debug.Log("unit not targetable");
                }
                else
                {
                    SetSelectionMode(SelectionMode.DEFAULT);
                    AirAttackManager.Instance.Attack(targetedInteractable);
                    AirAttackManager.Instance.ResetTargetIndicators();
                    DeselectEverything();
                }
            }
            else
            {
                //if raycast didnt hit something, do nothing
                SetSelectionMode(SelectionMode.DEFAULT);
                AirAttackManager.Instance.MunitionToFire = null;
                AirAttackManager.Instance.ResetTargetIndicators();
                attackUnit.OnSelected();
            }

            //attackUnit.HideRangeIndicator();
        }
    }


    /// <summary>
    /// spawn unit at clicked location
    /// </summary>
    void SelectNewUnitLoc()
    {
        if (!GameManager.Instance.isAdmin)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            Debug.Log("SelectNewUnitLoc");
            Vector3 pos = Camera.ScreenToWorldPoint(Input.mousePosition);
            Debug.Log(pos);
            UnitManager.Instance.SpawnUnitFromUI(pos);
            SetSelectionMode(SelectionMode.DEFAULT);
        }
    }


    /// <summary>
    /// check if a unit is clicked. if so, it is set as <see cref="UnitManager.UnitToDelete"/>
    /// </summary>
    void SelectUnitToDelete()
    {
        // Debug.Log("SelectUnitToDelete");

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }


            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9 | 1 << 16; // only hit unit and storm layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.UnitToDelete = hit.transform.gameObject.GetComponentInParent<Unit>();

                if (UnitManager.Instance.UnitToDelete != null)
                {
                    SetSelectionMode(SelectionMode.DEFAULT);
                    UnitManager.Instance.allUnits.Values.ToList().ForEach(unit =>
                    {
                        unit.targetIndicator.gameObject.SetActive(false);
                    });

                    GameEventMessage.SendEvent(Constants.UNIT_TO_DELETE_SELECTED);
                }
                else
                {
                    UnitManager.Instance.StormToDelete = hit.transform.gameObject.GetComponentInParent<Storm>();
                    if (UnitManager.Instance.StormToDelete != null)
                    {
                        SetSelectionMode(SelectionMode.DEFAULT);
                        UnitManager.Instance.allUnits.Values.ToList().ForEach(unit =>
                        {
                            unit.targetIndicator.gameObject.SetActive(false);
                        });

                        GameEventMessage.SendEvent(Constants.STORM_TO_DELETE_SELECTED);
                    }
                }
            }
        }
    }

    /// <summary>
    /// spawn unit at clicked location
    /// </summary>
    void SelectStormLoc()
    {
        if (!GameManager.Instance.isAdmin)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            Debug.Log("SelectStormLoc");
            Vector3 pos = Camera.ScreenToWorldPoint(Input.mousePosition);
            Debug.Log(pos);
            UnitManager.Instance.SpawnStorm(pos);
            SetSelectionMode(SelectionMode.DEFAULT);
            GameEventMessage.SendEvent(Constants.STORM_SPAWN_LOC_SELECTED_EV);
        }
    }


    /// <summary>
    /// Checks if a base is clicked. If so, it is set as <see cref="UnitManager.BaseToSwapTeam"/>
    /// </summary>
    void SelectBaseToSwapTeam()
    {
        // Debug.Log("SelectBaseToSwapTeam");

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.BaseToSwapTeam = hit.transform.gameObject.GetComponentInParent<BuildingGroup>();
                if (UnitManager.Instance.BaseToSwapTeam != null)
                {
                    UnitManager.Instance.allBases.Values.ToList().ForEach(bs =>
                    {
                        bs.SelectionState = UnitSelectionState.CANT_BE_SELECTED;
                    });
                    UnitManager.Instance.BaseToSwapTeam.SelectionState = UnitSelectionState.SELECTED;
                    GameEventMessage.SendEvent(Constants.BASE_TO_SWAP_SELECTED);
                }
                //SetSelectionMode(SelectionMode.SELECT_BASE_TO_SWAP_TEAM);
            }
        }
    }

    /// <summary>
    /// Checks if a building is clicked. If it is not at full integrity, it is set as <see cref="UnitManager.BuildingToRestore"/>
    /// </summary>
    void SelectBuildingToRestore()
    {
        // Debug.Log("SelectBuildingToRestore");

        prevBuildingHovered?.ShowInfoPopup(false);
        prevBuildingHovered = null;
        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        int layerMask = 1 << 9 ; // only hit building layer

        // show info popup of building on mouse over
        if (Physics.Raycast(ray, out hit, 50000f, layerMask))
        {
            Building building = hit.transform.gameObject.GetComponentInParent<Building>();
            if (building != null)
            {
                building.ShowInfoPopup(true);
                prevBuildingHovered = building;
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            GameObject gameObjectUnderPointer = CurrentInput.GameObjectUnderPointer();
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject() && gameObjectUnderPointer.GetComponentInParent<Building>() == null)
            {
                // should not be able to click over UI but can click over storm
                if (gameObjectUnderPointer.GetComponentInParent<Storm>() == null)
                {
                    return;
                }
            }

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.BuildingToRestore = hit.transform.gameObject.GetComponentInParent<Building>();
                if (UnitManager.Instance.BuildingToRestore != null && UnitManager.Instance.BuildingToRestore.CanBeRestored)
                {
                    GameEventMessage.SendEvent(Constants.BUILDING_TO_RESTORE_SELECTED);
                }
            }
        }
    }

    /// <summary>
    /// Select fuel depot to edit fuel value
    /// </summary>
    void SelectFuelDepotToEdit()
    {
        // Debug.Log("SelectFuelDepotToEdit");

        if (UnitManager.Instance.FuelDepotToEdit != null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject() && CurrentInput.GameObjectUnderPointer().GetComponentInParent<Building>() == null)
            {
                // should not be able to click over UI
                return;
            }


            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.FuelDepotToEdit = hit.transform.gameObject.GetComponentInParent<FuelDepot>();
                if (UnitManager.Instance.FuelDepotToEdit != null)
                {
                    UnitManager.Instance.SelectFuelDepot(true);
                    GameEventMessage.SendEvent(Constants.ADMIN_FUEL_DEPOT_SELECTED);
                }
            }
        }
    }

    /// <summary>
    /// Select ammo depot to change munition values
    /// </summary>
    void SelectAmmoDepotToEdit()
    {
        // Debug.Log("SelectAmmoDepotToEdit");

        if (UnitManager.Instance.AmmoDepotToEdit != null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject() && CurrentInput.GameObjectUnderPointer().GetComponentInParent<Building>() == null)
            {
                // should not be able to click over UI
                return;
            }


            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.AmmoDepotToEdit = hit.transform.gameObject.GetComponentInParent<AmmoDepot>();
                if (UnitManager.Instance.AmmoDepotToEdit != null)
                {
                    UnitManager.Instance.SelectAmmoDepot(true);
                    GameEventMessage.SendEvent(Constants.ADMIN_AMMO_DEPOT_SELECTED);
                }
            }
        }
    }

    /// <summary>
    /// Select runway to repair (for base commander)
    /// </summary>
    void SelectRunwayToRepair()
    {
        // Debug.Log("SelectRunwayToRepair");

        if (Input.GetMouseButtonDown(0))
        {
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject() && CurrentInput.GameObjectUnderPointer().GetComponentInParent<Building>() == null)
            {
                // should not be able to click over UI
                return;
            }


            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                Building clickedBuilding = hit.transform.gameObject.GetComponentInParent<Building>();
                if (clickedBuilding.interactableDataKey.Contains("Runway") && clickedBuilding.Integrity == 0)
                {
                    runwayActionMenu.SetRunway(clickedBuilding);
                }
            }
        }
    }

    /// <summary>
    /// Select unit to be moved by admin
    /// </summary>
    void SelectUnitToMove()
    {
        // Debug.Log("SelectUnitToMove");

        if (UnitManager.Instance.UnitToMove != null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                UnitManager.Instance.UnitToMove = hit.transform.gameObject.GetComponentInParent<Unit>();
                if (UnitManager.Instance.UnitToMove != null)
                {
                    UnitManager.Instance.AdminSelectUnit(true);
                    GameEventMessage.SendEvent(Constants.ADMIN_MOVE_UNIT_SELECTED);
                    SetSelectionMode(SelectionMode.SELECT_LOCATION_TO_MOVE);
                }
            }
        }
    }

    /// <summary>
    /// Select location to move already selected unit by admin
    /// </summary>
    void SelectLocationToMove()
    {
        // Debug.Log("SelectLocationToMove");

        if (UnitManager.Instance.UnitToMove == null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            // requires an additional clause because for some weird reason IsPointerOverGameObject returns true here
            // even though it returns false on the same building in SelectMunitionTarget
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            Vector3 pos = Camera.ScreenToWorldPoint(Input.mousePosition);
            UnitManager.Instance.AdminMoveUnit(pos);
            GameEventMessage.SendEvent(Constants.ADMIN_MOVE_LOCATION_SELECTED);
            SetSelectionMode(SelectionMode.SELECT_UNIT_TO_MOVE);
        }
    }

    /// <summary>
    /// Select refuel transport for air refueling
    /// </summary>
    void SelectAirRefuel()
    {
        // Debug.Log("SelectAirRefuel");

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);
            int layerMask = 1 << 9; // only hit unit layer

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                AirUnit hitUnit = hit.transform.gameObject.GetComponentInParent<AirUnit>();
                if (hitUnit != null)
                {
                    if (SelectedInteractables.Count == 1 && hitUnit.isAirRefuelingMode && hitUnit.containedUnits.Count < 1)
                    {
                        Dictionary<string, string> parameters = new Dictionary<string, string>();
                        parameters.Add(Constants.LAND_TARGET_NAME_KEY, hitUnit.name);
                        parameters.Add("target_is_building", "false");

                        ((AirUnit)SelectedInteractables[0]).AddDestination(hitUnit.transform.localPosition, false);
                        SelectedInteractables[0].StartCastAbility(Constants.LAND_UNIT_KEY, GameManager.Instance.currTime, parameters);

                        GameEventMessage.SendEvent(Constants.AIR_REFUEL_SELECTED_EV);
                        UnitManager.Instance.EnterSelectAirRefuelMode(false);
                        SetSelectionMode(SelectionMode.DEFAULT);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Select location to move already selected radar unit
    /// </summary>
    void SelectLocationToRedeploy()
    {
        // Debug.Log("SelectLocationToRedeploy");

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

            int layerMask = 1 << 8;

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                Vector3 localHit = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(hit.point);
                AirAttackManager.Instance.SelectRedeployLocation(localHit);
            }
        }
    }

    /// <summary>
    /// Update munitions panel with buttons that can be clicked to choose and fire at other target unit
    /// </summary>
    void UpdateMunitionsPanel()
    {
        foreach (Transform child in munitionsPanel)
        {
            Destroy(child.gameObject);
        }

        if (SelectedUnits.Count != 1 || SelectedUnits[0].GetType() != typeof(AirUnit))
        {
            return;
        }

        AirUnit unit = (AirUnit)SelectedUnits[0];
        /*
        for (int i = 0; i < unit.munitionsArr.Length; i++)
        {
            Button button = Instantiate(munitionsButtonPrefab, munitionsPanel);
            button.GetComponentInChildren<TextMeshProUGUI>().text = unit.munitionsArr[i].name;
            MunitionData munition = unit.munitionsArr[i];

            button.onClick.AddListener(() =>
            {
                selectedMunition = munition;
                unit.ShowRangeIndicator(munition.range);
                SetSelectionMode(SelectionMode.ATTACK);
            });
        }
        */
    }

    /// <summary>
    /// Move units on right click
    /// </summary>
    void UpdateMoveUnit()
    {
        if (SelectedUnits.Count == 0 || SelectedUnits[0].GetType() == typeof(RadarUnit))
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Mouse1))
        {
            if (EventSystem.current.IsPointerOverGameObject())
            {
                // should not be able to click over UI
                return;
            }

            Debug.Log("UpdateMoveUnit - Mouse1");
            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

            int layerMask = 1 << 8;

            int movableUnitCount = 0;

            foreach (Unit unit in SelectedUnits)
            {
                if (!((AirUnit)unit).isAirRefuelingMode)
                {
                    movableUnitCount++;
                }
            }

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                Debug.Log("***hitpoint***");
                Vector3 localHit = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(hit.point);
                localHit = new Vector3(localHit.x, 25, localHit.z);
                List<Vector3> unitDests = CalculateUnitDestinations(localHit, movableUnitCount, Constants.UNIT_SPACING);
                int idx = 0;
                foreach (AirUnit unit in SelectedUnits)
                {
                    if (unit.isAirRefuelingMode)
                    {
                        continue;
                    }

                    //Debug.Log(JsonConvert.SerializeObject(unit));
                    if (Input.GetKey(KeyCode.LeftShift))
                    {
                        unit.AddDestination(unitDests[idx], true);
                    }
                    else
                    {
                        unit.AddDestination(unitDests[idx], false);
                    }

                    // movement commands reset unit ability
                    //unit.ResetCurrAbility();
                    idx++;
                }
            }

        }

    }

    /// <summary>
    /// Calculate positions when multiple units are moved
    /// Formation will follow a square, with the diagonals being prioritized, then the places at the front
    /// </summary>
    /// <param name="point">Center point for the moving units</param>
    /// <param name="numUnits">Number of moving units</param>
    /// <param name="spacing">Space in between units in the final formation</param>
    /// <returns></returns>
    List<Vector3> CalculateUnitDestinations(Vector3 point, int numUnits, float spacing)
    {
        List<Vector3> result = new List<Vector3>();

        if (numUnits <= 0)
        {
            Debug.LogError("Number of selected units cannot be <= 0!");
            return null;
        }
        else if (numUnits == 1)
        {
            result.Add(point);
        }
        else if (numUnits == 2)
        {
            Vector3 leftPoint = new Vector3(point.x - spacing / 2, point.y, point.z);
            Vector3 rightPoint = new Vector3(point.x + spacing / 2, point.y, point.z);
            result.Add(leftPoint);
            result.Add(rightPoint);
            Debug.Log(leftPoint);
            Debug.Log(rightPoint);
        }
        else if (numUnits == 3)
        {
            Vector3 topLeftPoint = new Vector3(point.x - spacing / 2, point.y, point.z + spacing / 2);
            Vector3 topRightPoint = new Vector3(point.x + spacing / 2, point.y, point.z + spacing / 2);
            Vector3 bottomLeftPoint = new Vector3(point.x - spacing / 2, point.y, point.z - spacing / 2);
            result.Add(topLeftPoint);
            result.Add(topRightPoint);
            result.Add(bottomLeftPoint);
        }
        else
        {
            // calculate size of square e.g. 4 units = 2x2, 5 units = 3x3, 10 units = 4x4
            int formationLength = (int)Mathf.Ceil(Mathf.Sqrt(numUnits));

            Vector3 topLeftPoint = new Vector3(point.x - ((formationLength - 1) / 2) * spacing, point.y, point.z + ((formationLength - 1) / 2) * spacing);

            // first fill in diagonals
            for (int i = 0; i < formationLength; i++)
            {
                if (formationLength % 2 == 1 && i == (formationLength - 1) / 2)
                {
                    // This is the exact center in an odd-sized square, so only add one value
                    result.Add(new Vector3(topLeftPoint.x + i * spacing, topLeftPoint.y, topLeftPoint.z - i * spacing));
                }
                else
                {
                    // add both top and bottom values
                    result.Add(new Vector3(topLeftPoint.x + i * spacing, topLeftPoint.y, topLeftPoint.z - i * spacing));
                    result.Add(new Vector3(topLeftPoint.x + i * spacing, topLeftPoint.y, topLeftPoint.z - (formationLength - i - 1) * spacing));
                }
            }

            // now fill in the rest of the values
            int numSpotsLeft = numUnits - result.Count;

            for (int i = 0; i < formationLength; i++)
            {
                for (int j = 0; j < formationLength; j++)
                {
                    if (numSpotsLeft <= 0)
                    {
                        return result;
                    }

                    // ignore diagonals
                    if (i == j || i + j == formationLength - 1)
                    {
                        continue;
                    }

                    result.Add(new Vector3(topLeftPoint.x + j * spacing, topLeftPoint.y, topLeftPoint.z - i * spacing));
                    numSpotsLeft--;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Check if unit can be selected, then add to list of selected units if true.
    /// </summary>
    /// <param name="unit">Unit to be selected</param>
    public void SelectUnit(Unit unit)
    {
        // admin should only be able to select neutral units
        if (GameManager.Instance.isAdmin)
        {
            if (unit is AirUnit && unit.team == UnitTeam.NEUTRAL)
            {
                if (unit.RequestPhotonOwnership())
                {
                    SelectedUnits.Add(unit);
                    unit.OnSelected();
                }
            }

            return;
        }
        
        // only unit commander should be able to select air unit unless dev mode
        if (unit is AirUnit && playerRole != PlayerRole.UNIT_COMMANDER && !isDevMode)
        {
            return;
        }

        // only unit commander should be able to select air unit unless dev mode
        if (unit is RadarUnit && playerRole != PlayerRole.BASE_COMMANDER && !isDevMode)
        {
            return;
        }

        if (SelectedBuilding != null)
        {
            DeselectBuilding();
        }

        Debug.Log($"SelectUnit - { unit.team.ToString().ToUpper()} ");
        // first check if unit belongs to player's team
        if (unit.team.ToString().ToUpper() != PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper())
        {
            return;
        }

        // then check if the unit is selected by another player //TODO
        if (unit.RequestPhotonOwnership())
        {
            SelectedUnits.Add(unit);
            unit.OnSelected();
        }
    }

    /// <summary>
    /// Select a building
    /// </summary>
    /// <param name="bd">Building to be selected</param>
    public void SelectBuilding(Building bd)
    {
        // Admin should not be able to select building
        if (GameManager.Instance.isAdmin)
        {
            return;
        }

        // only unit commander should be able to select unit unless dev mode
        if (playerRole != PlayerRole.BASE_COMMANDER && !isDevMode)
        {
            return;
        }

        if (SelectedBuilding != null)
        {
            DeselectBuilding();
        }

        Debug.Log($"SelectBuilding -  { bd.Data.name} - { bd.team.ToString().ToUpper()}");
        // first check if unit belongs to player's team
        if (bd.team.ToString().ToUpper() != PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper())
        {
            return;
        }
        SelectedBuilding = bd;
        bd.OnSelected();

        //TODO ownership resolution if needed
    }

    /// <summary>
    /// Removes unit from list of selected units
    /// </summary>
    /// <param name="unit">Unit to be deselected</param>
    public void DeselectUnit(Unit unit)
    {
        if (unit != null)
        {  //if unit is not already destroyed
            unit.OnDeselected();
            unit.ResetPhotonOwnership();
        }
        SelectedUnits.Remove(unit);
    }

    /// <summary>
    /// Deselect all units
    /// </summary>
    public void DeselectAllUnits()
    {
        if (SelectedUnits.Count > 0)
        {
            foreach (Unit unit in SelectedUnits)
            {
                if (unit != null)
                {  //if unit is not already destroyed
                    unit.OnDeselected();
                    unit.ResetPhotonOwnership();
                }
            }
            SelectedUnits.Clear();
            JsonConvert.SerializeObject(SelectedInteractables);
        }
    }

    /// <summary>
    /// Deselect building
    /// </summary>
    public void DeselectBuilding()
    {
        if (selectedBuilding != null)
        {
            selectedBuilding.OnDeselected();
            SelectedBuilding = null;
        }
    }

    /// <summary>
    /// Deselect all units and building
    /// </summary>
    public void DeselectEverything()
    {
        Debug.Log("DeselectEverything");
        DeselectAllUnits();
        DeselectBuilding();
        GameEventMessage.SendEvent(Constants.UNIT_DESELECTED_EV);
    }

    /// <summary>
    /// Used when loading game
    /// </summary>
    public void ClearSelectedUnits()
    {
        // no need to pass ownership because the units should be deleted by photon already
        SelectedUnits.Clear();
    }

    /// <summary>
    /// Check if currently selected unit is in range to fire at a unit
    /// </summary>
    /// <param name="otherPos">Position of unit to fire at</param>
    /// <returns>True if the currently selected munition of the first selected unit is in range to reach the target position, false otherwise</returns>
    public bool IsTargetInRange(Vector3 otherPos)
    {
        return Vector3.Distance(SelectedUnits[0].transform.position, otherPos) <= selectedMunition.range / Constants.NM_PER_UNIT;
    }

    public GameObject GetGameObjectUnderPointer()
    {
        return CurrentInput.GameObjectUnderPointer();
    }

    public void SetPolygonMode()
    {
        SetSelectionMode(SelectionMode.DRAW_POLYGON);
    }

    public void SetDefaultMode()
    {
        SetSelectionMode(SelectionMode.DEFAULT);
    }

    void DrawPoint()
    {
#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            RaycastHit hit;
            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

            int layerMask = 1 << 8;

            if (Physics.Raycast(ray, out hit, 50000.0f, layerMask))
            {
                DrawPolygonManager.Instance.DrawPoint(hit.point);
            }
        }
#endif
    }
}
