using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Script to handle aircraft shelter actions
/// </summary>
public class AircraftShelterActionMenu : MonoBehaviour
{
    Building selectedAircraftShelter;
    AircraftShelterItem selectedAircraftShelterItem;

    [SerializeField]
    AircraftShelterItem aircraftShelterItem1, aircraftShelterItem2;
    [SerializeField]
    GameObject mainScreen, confirmationScreen, errorPopupScreen, loadoutsScreen;
    [SerializeField]
    CustomizedButton launchButton1, launchButton2, resupplyButton1, resupplyButton2; 
    [SerializeField]
    Button confirmationYesButton, confirmationNoButton, errorPopupButton;
    [SerializeField]
    TextMeshProUGUI confirmationText, fuelLeftText;
    [SerializeField]
    Slider fuelLeftSlider;
    [SerializeField]
    LoadoutItem loadoutItemPrefab;
    [SerializeField]
    Transform loadoutItemContainer;

    int launchIndex = 1;

    // Start is called before the first frame update
    void Start()
    {
        launchButton1.btn.Button.onClick.AddListener(() =>
        {
            launchIndex = 1;
            selectedAircraftShelterItem = aircraftShelterItem1;
            ShowScreen(confirmationScreen);
            float castTime = GameDataManager.Instance.allAbilityData[Constants.LAUNCH_UNIT_KEY].castTime;
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });
        launchButton2.btn.Button.onClick.AddListener(() =>
        {
            launchIndex = 2;
            selectedAircraftShelterItem = aircraftShelterItem2;
            ShowScreen(confirmationScreen);
            float castTime = GameDataManager.Instance.allAbilityData[Constants.LAUNCH_UNIT_KEY].castTime;
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });

        resupplyButton1.btn.Button.onClick.AddListener(() =>
        {
            loadoutsScreen.gameObject.SetActive(true);
            ShowLoadouts(aircraftShelterItem1.containedUnit);
            aircraftShelterItem1.ShowSelected(true);
            aircraftShelterItem2.ShowSelected(false);
        });
        resupplyButton2.btn.Button.onClick.AddListener(() =>
        {
            loadoutsScreen.gameObject.SetActive(true);
            ShowLoadouts(aircraftShelterItem2.containedUnit);
            aircraftShelterItem2.ShowSelected(true);
            aircraftShelterItem1.ShowSelected(false);
        });

        confirmationYesButton.onClick.AddListener(() =>
        {
            if (selectedAircraftShelterItem == null)
            {
                return;
            }

            Building runway = selectedAircraftShelter.Group.GetClosestAvailableRunway(selectedAircraftShelter.LocalPositionRelativeToPlane);
            if (runway != null)
            {
                selectedAircraftShelterItem = null;

                Dictionary<string, string> parameters = new Dictionary<string, string>();
                parameters.Add("container_name", selectedAircraftShelter.name);
                parameters.Add("container_is_building", "true");

                string unit_id;
                float currTime = GameManager.Instance.currTime;

                if (launchIndex == 1)
                {
                    unit_id = aircraftShelterItem1.containedUnit.unit_id;
                    launchButton1.SetText("Launching");
                    launchButton1.SetInteractable(false);
                    resupplyButton1.SetInteractable(false);
                }
                else
                {
                    unit_id = aircraftShelterItem2.containedUnit.unit_id;
                    launchButton2.SetText("Launching");
                    launchButton2.SetInteractable(false);
                    resupplyButton2.SetInteractable(false);
                }

                parameters.Add("unit_id", unit_id);
                selectedAircraftShelter.Group.fuelDepot.SetUnitLaunch(unit_id, currTime);
                selectedAircraftShelter.StartCastAbility(Constants.LAUNCH_UNIT_KEY, currTime, parameters);
            }
            else
            {
                // no available runways
                ShowScreen(errorPopupScreen);
            }

            ShowScreen(mainScreen);
        });

        confirmationNoButton.onClick.AddListener(() =>
        {
            selectedAircraftShelterItem = null;
            ShowScreen(mainScreen);
        });

        errorPopupButton.onClick.AddListener(() =>
        {
            selectedAircraftShelterItem = null;
            ShowScreen(mainScreen);
        });
    }

    private void FixedUpdate()
    {
        UpdateFuelUI();
        UpdateLaunchButtons();
    }

    void UpdateLaunchButtons()
    {
        launchButton1.SetText("Launch");
        launchButton2.SetText("Launch");
        launchButton1.SetInteractable(true);
        launchButton2.SetInteractable(true);
        resupplyButton1.SetInteractable(selectedAircraftShelter.Group.ammoDepot != null && selectedAircraftShelter.Group.ammoDepot.Integrity > 0);
        resupplyButton2.SetInteractable(selectedAircraftShelter.Group.ammoDepot != null && selectedAircraftShelter.Group.ammoDepot.Integrity > 0);

        if (selectedAircraftShelter.Group.GetClosestAvailableRunway(selectedAircraftShelter.LocalPositionRelativeToPlane) == null || selectedAircraftShelter.isStormed)
        {
            launchButton1.SetInteractable(false);
            launchButton2.SetInteractable(false);
            resupplyButton1.SetInteractable(selectedAircraftShelter.Group.ammoDepot.Integrity > 0);
            resupplyButton2.SetInteractable(selectedAircraftShelter.Group.ammoDepot.Integrity > 0);
        }
        else
        {
            List<ActiveAbilityData> launchAbilities = selectedAircraftShelter.castingAbilities.FindAll(x => x.ability_name == Constants.LAUNCH_UNIT_KEY);
            if (launchAbilities != null && launchAbilities.Count > 0)
            {
                foreach (ActiveAbilityData launchAbility in launchAbilities)
                {
                    string launchingUnitId = launchAbility.data["unit_id"];
                    if (aircraftShelterItem1.containedUnit.unit_id == launchingUnitId)
                    {
                        launchButton1.SetText("Launching");
                        launchButton1.SetInteractable(false);
                        resupplyButton1.SetInteractable(false);
                    }

                    if (aircraftShelterItem2.containedUnit.unit_id == launchingUnitId)
                    {
                        launchButton2.SetText("Launching");
                        launchButton2.SetInteractable(false);
                        resupplyButton2.SetInteractable(false);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Designate aircraft shelter to this menu and update UI
    /// </summary>
    /// <param name="aircraftShelter"></param>
    public void SetAircraftShelter(Building aircraftShelter)
    {
        selectedAircraftShelter = aircraftShelter;

        aircraftShelterItem1.ResetUnit();
        aircraftShelterItem2.ResetUnit();

        if (selectedAircraftShelter.containedUnits.Count > 0)
        {
            aircraftShelterItem1.SetUnit(selectedAircraftShelter.containedUnits[0]);
        }
        if (selectedAircraftShelter.containedUnits.Count > 1)
        {
            aircraftShelterItem2.SetUnit(selectedAircraftShelter.containedUnits[1]);
        }

        UpdateLaunchButtons();
        UpdateFuelUI();
        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Refresh menu UI
    /// </summary>
    public void RefreshMenu()
    {
        if (selectedAircraftShelter != null)
        {
            SetAircraftShelter(selectedAircraftShelter);
        }
    }

    /// <summary>
    /// Set a screen active, set all other screens inactive
    /// </summary>
    /// <param name="screen"></param>
    void ShowScreen(GameObject screen)
    {
        mainScreen.SetActive(false);
        confirmationScreen.SetActive(false);
        errorPopupScreen.SetActive(false);
        loadoutsScreen.SetActive(false);

        aircraftShelterItem1.ShowSelected(false);
        aircraftShelterItem2.ShowSelected(false);

        screen.SetActive(true);
    }

    /// <summary>
    /// Update fuel left text and fuel slider for fuel depot
    /// </summary>
    void UpdateFuelUI()
    {
        float fuelLeft = selectedAircraftShelter.Group.fuelDepot.Integrity > 0 ? (float)selectedAircraftShelter.Group.fuelDepot.currentFuelValue : 0f;
        fuelLeftText.text = $"{fuelLeft.ToString("F0")}/{Constants.MAX_FUEL_CAPACITY}"; 
        fuelLeftSlider.value = fuelLeft / (float)Constants.MAX_FUEL_CAPACITY;
    }

    /// <summary>
    /// Show all loadouts of the selected contained air unit
    /// </summary>
    /// <param name="unitType"></param>
    /// <param name="unitId"></param>
    void ShowLoadouts(ContainedUnitData containedUnit)
    {
        foreach (Transform child in loadoutItemContainer)
        {
            Destroy(child.gameObject);
        }

        List<InteractableData> variantList = GameDataManager.Instance.GetUnitVariants(containedUnit.unit_type);

        foreach(InteractableData variantData in variantList)
        {
            LoadoutItem item = Instantiate(loadoutItemPrefab, loadoutItemContainer) as LoadoutItem;
            item.SetLoadout(variantData, containedUnit, selectedAircraftShelter.Group.ammoDepot, this);
        }
    }

    /// <summary>
    /// Change selected contained air unit to use selected loadout
    /// </summary>
    /// <param name="unitId"></param>
    /// <param name="loadoutName"></param>
    public void SelectLoadout(string unitId, string loadoutName)
    {
        /*
        if (aircraftShelterItem1.containedUnit.unit_id == unitId)
        {

        }
        else if (aircraftShelterItem2.containedUnit.unit_id == unitId)
        {

        }
        */
        if (selectedAircraftShelter.Group.ammoDepot.Integrity <= 0)
        {
            return;
        }

        selectedAircraftShelter.LoadContainedUnit(unitId, loadoutName);
    }
}
