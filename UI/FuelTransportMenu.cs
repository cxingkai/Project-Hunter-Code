using Doozy.Engine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Script to handle fuel transport actions
/// </summary>
public class FuelTransportMenu : MonoBehaviour
{
    AirUnit selectedFuelTransport;

    [SerializeField]
    AircraftShelterItem aircraftShelterItem;
    [SerializeField]
    GameObject mainScreen, confirmationScreen;
    [SerializeField]
    AbilityButton landButton, airRefuelButton, radarButton;
    [SerializeField]
    CustomizedButton launchButton;
    [SerializeField]
    Button confirmationYesButton, confirmationNoButton;
    [SerializeField]
    TextMeshProUGUI airRefuelButtonText, radarButtonText, confirmationText, fuelLeftText;
    [SerializeField]
    Slider fuelLeftSlider;

    // Start is called before the first frame update
    void Start()
    {
        landButton.Button.onClick.AddListener(() =>
        {
            AirAttackManager.Instance.selectLandingAreaUI.Initialize(selectedFuelTransport);
            GameEventMessage.SendEvent(Constants.SELECT_LAND_EV);
        });

        airRefuelButton.Button.onClick.AddListener(() =>
        {
            selectedFuelTransport.ToggleAirRefuelingMode();
            SetToggleAirRefuelingText(selectedFuelTransport.isAirRefuelingMode);
        });

        /*
        radarButton.Button.onClick.AddListener(() =>
        {
            selectedFuelTransport.ToggleRadar();
            UpdateRadarButtonText(selectedFuelTransport.isRadarOn);

        });
        */

        launchButton.btn.Button.onClick.AddListener(() =>
        {
            ShowScreen(confirmationScreen);
            float castTime = GameDataManager.Instance.allAbilityData[Constants.LAUNCH_UNIT_KEY].castTime;
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });

        confirmationYesButton.onClick.AddListener(() =>
        {
            Dictionary<string, string> parameters = new Dictionary<string, string>();
            parameters.Add("container_name", selectedFuelTransport.name);
            parameters.Add("container_is_building", "false");

            string unit_id = aircraftShelterItem.containedUnit.unit_id;
            float currTime = GameManager.Instance.currTime;

            parameters.Add("unit_id", unit_id);
            selectedFuelTransport.SetUnitLaunch(currTime);
            selectedFuelTransport.StartCastAbility(Constants.LAUNCH_UNIT_KEY, currTime, parameters);

            launchButton.SetText("launching");
            launchButton.SetInteractable(false);

            ShowScreen(mainScreen);
        });

        confirmationNoButton.onClick.AddListener(() =>
        {
            ShowScreen(mainScreen);
        });

        radarButton.SetInteractable(false);
        radarButton.GetComponentInChildren<TextMeshProUGUI>().text = "Radar: \n<color=green>ON</color>";
    }

    private void FixedUpdate()
    {
        UpdateFuelUI();
        landButton.SetInteractable(selectedFuelTransport.containedUnits.Count == 0 && !selectedFuelTransport.isAirRefuelingMode);
        airRefuelButton.SetInteractable(selectedFuelTransport.containedUnits.Count == 0);
        launchButton.SetInteractable(!selectedFuelTransport.isStormed && selectedFuelTransport.castingAbilities.Find(x => x.ability_name == Constants.LAUNCH_UNIT_KEY) == null);
    }

    /// <summary>
    /// Designate fuel transport to this menu
    /// </summary>
    /// <param name="fuelTransport"></param>
    public void SetFuelTransport(AirUnit fuelTransport)
    {
        selectedFuelTransport = fuelTransport;

        aircraftShelterItem.ResetUnit();

        if (selectedFuelTransport.containedUnits.Count > 0)
        {
            aircraftShelterItem.SetUnit(selectedFuelTransport.containedUnits[0]);
        }

        UpdateFuelUI();
        SetToggleAirRefuelingText(selectedFuelTransport.isAirRefuelingMode);
        UpdateRadarButtonText(selectedFuelTransport.isRadarOn);

        ActiveAbilityData launchAbility = selectedFuelTransport.castingAbilities.Find(x => x.ability_name == Constants.LAUNCH_UNIT_KEY);
        if (launchAbility != null)
        {
            launchButton.SetText("launching");
            launchButton.SetInteractable(false);
        }
        else
        {
            launchButton.SetText("launch");
            launchButton.SetInteractable(true);
        }

        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Refresh menu UI
    /// </summary>
    public void RefreshMenu()
    {
        if (selectedFuelTransport != null)
        {
            SetFuelTransport(selectedFuelTransport);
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

        screen.SetActive(true);
    }

    /// <summary>
    /// Update fuel left text and fuel slider
    /// </summary>
    void UpdateFuelUI()
    {
        float fuelLeft = selectedFuelTransport.currentFuel;
        float maxFuel = ((AirUnitData)selectedFuelTransport.Data).maxFuel;
        fuelLeftText.text = $"{fuelLeft.ToString("F0")}/{maxFuel}"; 
        fuelLeftSlider.value = fuelLeft / maxFuel;
    }

    public void SetToggleAirRefuelingText(bool isOn)
    {
        airRefuelButtonText.text = isOn ? "Air \nRefuel: \n<color=green>ON</color>" : "Air \nRefuel: \n<color=red>OFF</color>";
    }

    public void UpdateRadarButtonText(bool isRadarOn)
    {
        string radarOnText = "Radar: \n<color=green>ON</color>";
        string radarOffText = "Radar: \n<color=red>OFF</color>";
        radarButtonText.text = isRadarOn ? radarOnText : radarOffText;
    }
}
