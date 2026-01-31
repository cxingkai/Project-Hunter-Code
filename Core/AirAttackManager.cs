using Doozy.Engine;
using Doozy.Engine.UI;
using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// manages all attacks issued by air units
/// </summary>
public class AirAttackManager : MonoBehaviour
{
    public static AirAttackManager Instance;
    public MunitionData MunitionToFire { get => munitionToFire; set => munitionToFire = value; }

    [SerializeField]
    Munition munitionPrefab;

    [Header("Air Unit Action Menu")]
    [SerializeField]
    GameObject AirUnitPanel;
    [SerializeField]
    GameObject AirAttackPanel;
    [SerializeField]
    UIButton[] munitionButtons;
    [SerializeField]
    AbilityButton[] commandButtons;
    [SerializeField]
    public SelectLandingAreaUI selectLandingAreaUI;

    [Header("Radar Unit Action Menu")]
    [SerializeField]
    GameObject RadarAttackPanel;
    [SerializeField]
    GameObject RadarInstructionsPanel, ReloadRadarConfirmationScreen;
    [SerializeField]
    AbilityButton[] radarMunitionButtons;
    [SerializeField]
    AbilityButton[] radarCommandButtons;
    [SerializeField]
    SelectRedeployUI selectRedeployUI;
    [SerializeField]
    TextMeshProUGUI reloadConfirmationText;
    [SerializeField]
    Button reloadConfirmationYesButton, reloadConfirmationNoButton;

    [Header("Other Action Menus")]
    [SerializeField]
    RunwayActionMenu runwayActionMenu;
    [SerializeField]
    FuelDepotActionMenu fuelDepotActionMenu;
    [SerializeField]
    AmmoDepotActionMenu ammoDepotActionMenu;
    [SerializeField]
    AircraftShelterActionMenu aircraftShelterActionMenu;
    [SerializeField]
    FuelTransportMenu fuelTransportMenu;

    Unit attacker;
    MunitionData munitionToFire;
    public RadarUnit selectedRadarUnit { get; protected set; }

    PhotonView pv;

    void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        pv = GetComponent<PhotonView>();

    }

    void Start()
    {
        reloadConfirmationNoButton.onClick.AddListener(() =>
        {
            ReloadRadarConfirmationScreen.SetActive(false);
        });

        reloadConfirmationYesButton.onClick.AddListener(() =>
        {
            if (selectedRadarUnit == null)
            {
                ReloadRadarConfirmationScreen.SetActive(false);
                return;
            }

            HubDepot hubDepot = UnitManager.Instance.GetHubDepot(selectedRadarUnit.team);
            if (!hubDepot.CheckEnoughAmmoForReload(selectedRadarUnit.munitionUsage))
            {
                ReloadRadarConfirmationScreen.SetActive(false);
                GameManager.Instance.ShowNormalErrorPopup("Hub Depot does not have enough ammo!");
                return;
            }

            foreach (string munitionType in selectedRadarUnit.munitionUsage.Keys)
            {
                hubDepot.TakeAmmo(munitionType, selectedRadarUnit.munitionUsage[munitionType]);
            }

            Dictionary<string, string> parameters = new Dictionary<string, string>();
            selectedRadarUnit.StartCastAbility(Constants.RELOAD_NAME_KEY, GameManager.Instance.currTime, parameters);
            ReloadRadarConfirmationScreen.SetActive(false);
            RefreshDisplay();
        });
    }

    void Update()
    {
        if (MouseController.Instance.mode != SelectionMode.ATTACK)
        {
            return;
        }
        if (munitionToFire != null)
        { // munition to fire is selected
            float range = munitionToFire.range / Constants.NM_PER_UNIT;

            foreach (Interactable other in UnitManager.Instance.AllInteractables.Values)
            {
                if (!CanTarget(munitionToFire, other))
                {
                    other.targetIndicator.gameObject.SetActive(false);
                }
                else if (other.team != attacker.team && Vector3.Distance(other.transform.position, attacker.transform.position) <= range && other.Integrity != 0)
                {
                    var otherUnit = other as Unit;
                    if (otherUnit != null)
                    {
                        // if other is a unit, need to check if it is in detection manager
                        // other.targetIndicator.gameObject.SetActive(DetectionManager.Instance.unitsInRadialRange.Contains(otherUnit.name));
                        other.targetIndicator.gameObject.SetActive(otherUnit.isDetected);
                    }
                    else
                    {

                        other.targetIndicator.gameObject.SetActive(true);
                    }
                }
                else
                {
                    other.targetIndicator.gameObject.SetActive(false);
                }
            }
        }
        else
        {
            // no munition is about to fire. remove all target indicator
            ResetTargetIndicators();
        }
    }

    /// <summary>
    /// decides if the target is valid for the munition 
    /// </summary>
    /// <param name="munition"></param>
    /// <param name="other">target</param>
    /// <returns></returns>
    bool CanTarget(MunitionData munition, Interactable other)
    {
        switch (munition.munitionClass)
        {
            case "Munition - AA":
            case "Munition - SAM":
                // hits only air units
                if (other is AirUnit)
                {
                    return true;
                }
                return false;
            case "Munition - Anti-Radar":
                // hits only radar units
                if (other is RadarUnit)
                {
                    return true;
                }
                return false;
            case "Munition - AG":
                // hits anything except air units
                if (other is AirUnit)
                {
                    return false;
                }
                return true;
        }

        return false;
    }

    /// <summary>
    /// log the info of the current munition and attacker in console. for debug only
    /// </summary>
    public void LogInfo()
    {
        Debug.Log("******** LogInfo ********");
        Debug.Log(
            $@"munitionToFire: {munitionToFire?.name}
attacker: {attacker?.name}
"
        );
    }

    /// <summary>
    /// refresh the context menu display. called when munition is used by peer for example
    /// </summary>
    public void RefreshDisplay()
    {
        ShowContextPanel(MouseController.Instance.SelectedInteractables);
    }

    /// <summary>
    /// show the context panel based on what units are selected./>
    /// </summary>
    /// <param name="interactables"></param>
    void ShowContextPanel(List<Interactable> interactables)
    {
        GameEventMessage.SendEvent(Constants.UNIT_DESELECTED_EV);
        Debug.Log($"ShowContextPanel. selected units count: {interactables.Count}");
        if (interactables.Count > 0)
        {
            // >1 units selected, don't show context panel
            if (interactables.Count > 1)
            {
                if (interactables[0] is AirUnit)
                {
                    GameEventMessage.SendEvent(Constants.AIR_UNIT_SELECTED_EV);
                    AirUnitPanel.SetActive(false);
                    // fuelTransportMenu.gameObject.SetActive(false);
                }
                else if (interactables[0] is RadarUnit)
                {
                    GameEventMessage.SendEvent(Constants.RADAR_UNIT_SELECTED_EV);
                    RadarAttackPanel.SetActive(false);
                    RadarInstructionsPanel.SetActive(false);
                }
            }
            else //only one unit is selected
            {
                Interactable firstIntr = interactables[0];

                if (firstIntr is AirUnit) //is unit
                {
                    AirUnit thisUnit = firstIntr as AirUnit;

                    if (thisUnit.Data.unitClass == "Transport (Refuel)") //is transporter
                    {
                        GameEventMessage.SendEvent(Constants.FUEL_TRANSPORT_SELECTED_EV);
                        fuelTransportMenu.SetFuelTransport(thisUnit);
                    }
                    else
                    {
                        GameEventMessage.SendEvent(Constants.AIR_UNIT_SELECTED_EV);
                        AirUnitPanel.SetActive(true);
                    }
                    //UpdateRadarButtonText(thisUnit.isRadarOn, true);
                    #region spawn the munition in attackpanel
                    int idx = 0;
                    int idx2 = 4; //counter measure button starts at
                    foreach (string munition in thisUnit.Data.loadouts.Keys)
                    {
                        Debug.Log(munition);
                        int totalUse = thisUnit.Data.loadouts[munition];
                        int usedNum = 0;
                        if (thisUnit.munitionUsage.ContainsKey(munition))
                        {
                            usedNum = thisUnit.munitionUsage[munition];
                        }
                        int leftNum = totalUse - usedNum;

                        UIButton btn = munitionButtons[idx];
                        if (GameDataManager.Instance.allMunitionData[munition].isCountermeasure)
                        {
                            btn = munitionButtons[idx2];
                            idx2++;
                        }
                        else
                        {
                            idx++;
                        }
                        btn.GetComponentInChildren<TextMeshProUGUI>().text = $"{munition}\n{leftNum}/{totalUse}";
                        #region button not interactable if countermeasure/no usage
                        if (GameDataManager.Instance.allMunitionData[munition].isCountermeasure || leftNum <= 0)
                        {
                            btn.Interactable = false;
                            //Color clr = btn.GetComponentInChildren<TextMeshProUGUI>().color;
                            //clr.a = 0.7f;
                            //btn.GetComponentInChildren<TextMeshProUGUI>().color = clr;
                        }
                        else
                        {
                            btn.Interactable = true;
                            //Color clr = btn.GetComponentInChildren<TextMeshProUGUI>().color;
                            //clr.a = 1f;
                            //btn.GetComponentInChildren<TextMeshProUGUI>().color = clr;
                        }
                        #endregion
                        btn.Button.onClick.RemoveAllListeners();
                        btn.Button.onClick.AddListener((UnityEngine.Events.UnityAction)(() =>
                        {
                            float radius = GameDataManager.Instance.allMunitionData[munition].range;
                            thisUnit.rangeCircleRenderer.gameObject.SetActive(true);
                            thisUnit.DrawMissileRangeIndicator(radius);
                            MunitionToFire = GameDataManager.Instance.allMunitionData[munition];
                            MouseController.Instance.SetSelectionMode(SelectionMode.ATTACK);
                            attacker = thisUnit;
                        }));
                    }

                    //loop the unused buttons, including countermeasure buttons
                    for (; idx < 4; idx++)
                    {
                        munitionButtons[idx].GetComponentInChildren<TextMeshProUGUI>().text = "";
                        munitionButtons[idx].Interactable = false;
                    }
                    for (; idx2 < 6; idx2++)
                    {
                        munitionButtons[idx2].GetComponentInChildren<TextMeshProUGUI>().text = "";
                        munitionButtons[idx2].Interactable = false;
                    }
                    #endregion spawn the munition in attackpanel

                    #region spawn the button in command panel
                    idx = 0;
                    foreach (AbilityButton commandButton in commandButtons)
                    {
                        bool canFill = thisUnit.Data.abilityNames.Count > idx;
                        commandButton.GetComponentInChildren<TextMeshProUGUI>().text = canFill ? thisUnit.Data.abilityNames[idx] : "";
                        commandButton.SetInteractable(canFill);
                        commandButton.Button.onClick.RemoveAllListeners();
                        if (canFill)
                        {
                            string abi = thisUnit.Data.abilityNames[idx];
                            //button onclick callback based on ability
                            if (abi.IndexOf("Radar") > -1)
                            {
                                commandButton.SetInteractable(false);
                                UpdateRadarButtonText(
                                       thisUnit.isRadarOn,
                                       commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                   );
                            }
                            if (abi == "Radar (Toggle)")
                            {
                                commandButton.SetInteractable(true);
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    thisUnit.ToggleRadar();
                                    UpdateRadarButtonText(
                                       thisUnit.isRadarOn,
                                       commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                   );

                                });
                            }
                            else if (abi == "Afterburner")
                            {
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    thisUnit.ToggleAfterburner();
                                    SetAfterburnerText(
                                        thisUnit.isAfterburnerOn,
                                        commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                    );

                                });
                                SetAfterburnerText(
                                    thisUnit.isAfterburnerOn,
                                    commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                );
                            }
                            else if (abi == "Toggle Altitude")
                            {
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    thisUnit.ToggleElevation();
                                    SetToggleElevationText(
                                        thisUnit.elevation,
                                        commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                    );

                                });

                                commandButton.SetInteractable(!thisUnit.isOnTerrain);

                                SetToggleElevationText(
                                    thisUnit.elevation,
                                    commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                );
                            }
                            else if (abi == "Land")
                            {
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    selectLandingAreaUI.Initialize(thisUnit);
                                    GameEventMessage.SendEvent(Constants.SELECT_LAND_EV);
                                });

                                // can't land while casting any other abilities
                                commandButton.SetInteractable(thisUnit.castingAbilities.Count == 0);
                            }
                            else if (abi == "Air Refueling")
                            {
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    thisUnit.ToggleAirRefuelingMode();
                                    SetToggleAirRefuelingText(
                                        thisUnit.isAirRefuelingMode, 
                                        commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                    );
                                });

                                SetToggleAirRefuelingText(
                                    thisUnit.isAirRefuelingMode,
                                    commandButton.GetComponentInChildren<TextMeshProUGUI>()
                                );
                            }
                            else if (abi == "Air Refuel")
                            {
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    GameEventMessage.SendEvent(Constants.SELECT_AIR_REFUEL_EV);
                                    UnitManager.Instance.EnterSelectAirRefuelMode(true);
                                });
                            }
                        }
                        idx++;
                    }
                    #endregion spawn the button in command panel
                    //// Add button for toggling on and off radar - for now we use idx 2
                    //if (thisUnit.Data.HasRadar)
                    //{
                    //    commandButtons[2].Interactable = (thisUnit.Data.abilityNames.IndexOf("Radar (Toggle)") > -1);
                    //    commandButtons[2].Button.onClick.RemoveAllListeners();
                    //    commandButtons[2].Button.onClick.AddListener(() =>
                    //    {
                    //        thisUnit.ToggleRadar();
                    //        UpdateRadarButtonText(thisUnit.isRadarOn, true);
                    //    });
                    //}
                    //else
                    //{
                    //    commandButtons[2].Interactable = false;
                    //    commandButtons[2].Button.onClick.RemoveAllListeners();
                    //}

                    //if (thisUnit.Data.HasAfterburner)
                    //{
                    //    commandButtons[3].Interactable = true;
                    //    commandButtons[3].Button.onClick.RemoveAllListeners();
                    //    commandButtons[3].Button.onClick.AddListener(() =>
                    //    {
                    //        thisUnit.ToggleAfterburner();
                    //    });
                    //    SetAfterburnerText(thisUnit.isAfterburnerOn);
                    //}
                    //else
                    //{
                    //    commandButtons[3].Interactable = false;
                    //    commandButtons[3].GetComponentInChildren<TextMeshProUGUI>().text = "";
                    //    commandButtons[3].Button.onClick.RemoveAllListeners();
                    //}
                }
                else if (firstIntr is RadarUnit)
                {
                    GameEventMessage.SendEvent(Constants.RADAR_UNIT_SELECTED_EV);
                    RadarUnit thisUnit = firstIntr as RadarUnit;
                    RadarAttackPanel.SetActive(true);
                    RadarInstructionsPanel.SetActive(true);
                    UpdateRadarButtonText(thisUnit.isRadarOn, false);
                    //spawn the munition
                    int idx = 0;
                    foreach (string munition in thisUnit.Data.loadouts.Keys)
                    {
                        int totalUse = thisUnit.Data.loadouts[munition];
                        int usedNum = 0;
                        if (thisUnit.munitionUsage.ContainsKey(munition))
                        {
                            usedNum = thisUnit.munitionUsage[munition];
                        }
                        int leftNum = totalUse - usedNum;

                        AbilityButton btn = radarMunitionButtons[idx];
                        idx++;
                        btn.GetComponentInChildren<TextMeshProUGUI>().text = $"{munition}\n{leftNum}/{totalUse}";
                        #region button not interactable if no usage
                        if (leftNum <= 0)
                        {
                            btn.SetInteractable(false);
                            //Color clr = btn.GetComponentInChildren<TextMeshProUGUI>().color;
                            //clr.a = 0.7f;
                            //btn.GetComponentInChildren<TextMeshProUGUI>().color = clr;
                        }
                        else
                        {
                            btn.SetInteractable(true);
                            //Color clr = btn.GetComponentInChildren<TextMeshProUGUI>().color;
                            //clr.a = 1f;
                            //btn.GetComponentInChildren<TextMeshProUGUI>().color = clr;
                        }
                        #endregion
                        btn.Button.onClick.RemoveAllListeners();
                        btn.Button.onClick.AddListener((UnityEngine.Events.UnityAction)(() =>
                        {
                            float radius = GameDataManager.Instance.allMunitionData[munition].range;
                            thisUnit.rangeCircleRenderer.gameObject.SetActive(true);
                            thisUnit.DrawMissileRangeIndicator(radius);
                            MunitionToFire = GameDataManager.Instance.allMunitionData[munition];
                            MouseController.Instance.SetSelectionMode(SelectionMode.ATTACK);
                            attacker = thisUnit;
                        }));
                    }

                    //loop the unused buttons
                    for (; idx < 3; idx++)
                    {
                        radarMunitionButtons[idx].GetComponentInChildren<TextMeshProUGUI>().text = "";
                        radarMunitionButtons[idx].SetInteractable(false);
                    }

                    // Add button for toggling on and off radar - for now we use idx 0
                    if (thisUnit.Data.HasRadar)
                    {
                        radarCommandButtons[0].SetInteractable(true);
                        radarCommandButtons[0].Button.onClick.RemoveAllListeners();
                        radarCommandButtons[0].Button.onClick.AddListener(() =>
                        {
                            thisUnit.ToggleRadar();
                            UpdateRadarButtonText(thisUnit.isRadarOn, false);
                        });
                    }
                    else
                    {
                        radarCommandButtons[0].SetInteractable(false);
                        radarCommandButtons[0].Button.onClick.RemoveAllListeners();
                    }

                    #region spawn the button in radar command panel
                    idx = 0;
                    foreach (AbilityButton commandButton in radarCommandButtons)
                    {
                        if (idx == 0)
                        {
                            idx++;
                            continue;
                        }

                        bool canFill = thisUnit.Data.abilityNames.Count > idx;
                        commandButton.GetComponentInChildren<TextMeshProUGUI>().text = canFill ? thisUnit.Data.abilityNames[idx] : "";
                        commandButton.SetInteractable(canFill && !thisUnit.IsReloading);
                        commandButton.Button.onClick.RemoveAllListeners();
                        if (canFill)
                        {
                            string abi = thisUnit.Data.abilityNames[idx];
                            //button onclick callback based on ability
                            if (abi == Constants.REDEPLOY_NAME_KEY)
                            {
                                commandButton.GetComponentInChildren<TextMeshProUGUI>().text = "Re-\ndeploy";
                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    GameEventMessage.SendEvent(Constants.REDEPLOY_ONCLICK_EV);
                                    MouseController.Instance.SetSelectionMode(SelectionMode.SELECT_LOCATION_TO_REDEPLOY);
                                    selectRedeployUI.SetRadarUnit(thisUnit);
                                });
                            }
                            else if (abi == Constants.RELOAD_NAME_KEY)
                            {
                                if (thisUnit.CheckMunitionUsageEmpty())
                                {
                                    commandButton.SetInteractable(false);
                                }

                                commandButton.Button.onClick.AddListener(() =>
                                {
                                    ReloadRadarConfirmationScreen.SetActive(true);
                                    selectedRadarUnit = thisUnit;
                                    float castTime = GameDataManager.Instance.allAbilityData[Constants.RELOAD_NAME_KEY].castTime;
                                    float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
                                    reloadConfirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                                        $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
                                });
                            }
                        }
                        idx++;
                    }
                    #endregion

                    if (thisUnit.IsReloading)
                    {
                        SetRadarButtonsInteractable(false);
                    }
                }
                else if (firstIntr is FuelDepot)
                {
                    GameEventMessage.SendEvent(Constants.FUEL_DEPOT_SELECTED_EV);
                    fuelDepotActionMenu.SetFuelDepot(firstIntr as FuelDepot);
                }
                else if (firstIntr is AmmoDepot)
                {
                    GameEventMessage.SendEvent(Constants.AMMO_DEPOT_SELECTED_EV);
                    ammoDepotActionMenu.SetAmmoDepot(firstIntr as AmmoDepot);
                }
                else if (firstIntr is Building)
                {
                    Building building = firstIntr as Building;
                    Debug.Log("Building selected : " + building.interactableDataKey);
                    if (building.Data.name.Contains("Base CP"))
                    {
                        GameEventMessage.SendEvent(Constants.CP_SELECTED_EV);
                        runwayActionMenu.SetCP(building);
                    }
                    else if (building.Data.name.Contains("Aircraft Shelter"))
                    {
                        GameEventMessage.SendEvent(Constants.AIRCRAFT_SHELTER_SELECTED_EV);
                        aircraftShelterActionMenu.SetAircraftShelter(building);

                    }
                }

            }
        }
        else
        { //no unit selected. clear context panel
            GameEventMessage.SendEvent(Constants.UNIT_DESELECTED_EV);
            attacker = null;
            munitionToFire = null;
        }

    }

    /// <summary>
    /// accessible method for attack from <see cref="MouseController"/>
    /// </summary>
    /// <param name="targetUnit"></param>
    public void Attack(Interactable targetUnit)
    {
        attacker.FireAt(targetUnit);
        float launchTime = GameManager.Instance.currTime;

        // GameObject munition = PhotonNetwork.Instantiate("Munition", Vector3.zero, Quaternion.identity);
        string munitionId = GameUtils.GenID(6);
        Vector3 origin = attacker.transform.localPosition;
        float dist = Vector3.Distance(attacker.transform.position, targetUnit.transform.position) * Constants.NM_PER_UNIT;
        UnitTeam team = GameDataManager.Instance.GetLocalPlayerTeam();

        float speed = MunitionToFire.speed;
#if DEBUG_FASTMUNITION
        speed = MunitionToFire.speed * 5;//TODO
#endif
        float flyTime = dist / speed * 3600; //in seconds
        Debug.Log($"distance is {dist} NM, speed is {speed} knots, flyTime is {flyTime}s, origin is {targetUnit.transform.localPosition}, hitchance is {MunitionToFire.hitChance}");
        float impactTime = launchTime + flyTime;

        APIHelper.Instance.AddMunition(PhotonNetwork.CurrentRoom.Name, munitionId, MunitionToFire.name, attacker.name, targetUnit.name, team, origin.x, origin.z, launchTime, impactTime);

        // munition.GetComponent<Munition>().Initialize(GameUtils.GenID(6), attacker, targetUnit, GameManager.Instance.currTime, MunitionToFire);
        pv.RPC("SpawnMunitionRPC", RpcTarget.All, munitionId, MunitionToFire.name, attacker.name, targetUnit.name, (int)team, origin.x, origin.z, launchTime, impactTime);
        munitionToFire = null;
    }

    [PunRPC]
    public void SpawnMunitionRPC(string munitionId, string munitionType, string attackerId, string targetId, int team, float origin_x, float origin_z, float launchTime, float impactTime)
    {
        Munition newMunition = Instantiate(munitionPrefab, UnitManager.Instance.unitPlaneContainer);
        newMunition.Initialize(munitionId, munitionType, attackerId, targetId, (UnitTeam)team, origin_x, origin_z, launchTime, impactTime);
    }

    public void ResetTargetIndicators()
    {
        foreach (Interactable other in UnitManager.Instance.AllInteractables.Values)
        {
            other.targetIndicator.gameObject.SetActive(false);
        }
    }

    public void SetAfterburnerText(bool isOn)
    {
        if (isOn)
        {
            commandButtons[3].GetComponentInChildren<TextMeshProUGUI>().text = "After-burner \n<color=green>ON</color>";
        }
        else
        {
            commandButtons[3].GetComponentInChildren<TextMeshProUGUI>().text = "After-burner \n<color=red>OFF</color>";
        }
    }

    public void SetAfterburnerText(bool isOn, TMP_Text textfield)
    {
        textfield.text = isOn ? "After-burner \n<color=green>ON</color>" : "After-burner \n<color=red>OFF</color>";
    }
    public void SetToggleElevationText(Elevation elev, TMP_Text textfield)
    {
        textfield.text = elev == Elevation.LOW ? "Toggle Elevation \n<color=green>LOW</color>" : "Toggle Elevation \n<color=red>HIGH</color>";
    }

    public void SetToggleAirRefuelingText(bool isOn, TMP_Text textfield)
    {
        textfield.text = isOn ? "Air \nRefuel: \n<color=green>ON</color>" : "Air \nRefuel: \n<color=red>OFF</color>";
    }

    public void UpdateRadarButtonText(bool isRadarOn, bool isAirUnit) //TODO deprecate
    {
        string radarOnText = "Radar: \n<color=green>ON</color>";
        string radarOffText = "Radar: \n<color=red>OFF</color>";

        if (isAirUnit)
        {
            commandButtons[2].GetComponentInChildren<TextMeshProUGUI>().text = isRadarOn ? radarOnText : radarOffText;
        }
        else
        {
            radarCommandButtons[0].GetComponentInChildren<TextMeshProUGUI>().text = isRadarOn ? radarOnText : radarOffText;
        }
    }

    public void UpdateRadarButtonText(bool isRadarOn, TMP_Text textfield)
    {
        string radarOnText = "Radar: \n<color=green>ON</color>";
        string radarOffText = "Radar: \n<color=red>OFF</color>";
        textfield.text = isRadarOn ? radarOnText : radarOffText;
    }

    public void RefreshAircraftShelterMenu()
    {
        aircraftShelterActionMenu.RefreshMenu();
    }

    public void RefreshFuelTransportMenu()
    {
        fuelTransportMenu.RefreshMenu();
    }

    public void SelectRedeployLocation(Vector3 location)
    {
        selectRedeployUI.SelectNewLocation(location);
    }

    public void SetRadarButtonsInteractable(bool isInteractable)
    {
        foreach (AbilityButton munitionButton in radarMunitionButtons)
        {
            munitionButton.SetInteractable(isInteractable);
        }

        int idx = 0;
        foreach (AbilityButton commandButton in radarCommandButtons)
        {
            // skip radar
            if (idx == 0)
            {
                continue;
            }

            commandButton.SetInteractable(isInteractable);
            idx++;
        }
    }
}
