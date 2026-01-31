using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Script to handle fuel depot actions
/// </summary>
public class FuelDepotActionMenu : MonoBehaviour
{
    [Header("Main Screen")]
    [SerializeField]
    GameObject mainScreen;
    [SerializeField]
    AbilityButton requestFuelButton, returnFuelButton;
    [SerializeField]
    TextMeshProUGUI mainNameText, mainFuelLeftText;
    [SerializeField]
    Slider mainFuelLeftSlider;

    [Header("Request Fuel")]
    [SerializeField]
    GameObject editFuelScreen;
    [SerializeField]
    GameObject editFuelConfirmationScreen;
    [SerializeField]
    CustomizedButton confirmButton;
    [SerializeField]
    Button cancelButton, yesButton, noButton;
    [SerializeField]
    TextMeshProUGUI editTitleText, editDepotNameText, editFuelLeftText, confirmationTitleText, confirmationText;
    [SerializeField]
    TMP_InputField editFuelInputField;
    [SerializeField]
    Slider editFuelLeftSlider;

    FuelDepot selectedFuelDepot;
    bool isRequest = true;

    HubDepot hubDepot { get { return UnitManager.Instance.GetHubDepot(GameDataManager.Instance.GetLocalPlayerTeam()); } }

    // Start is called before the first frame update
    void Start()
    {
        requestFuelButton.Button.onClick.AddListener(() => 
        {
            isRequest = true;
            editTitleText.text = "Request Fuel Amount";
            editFuelInputField.text = "";
            confirmButton.SetInteractable(false);
            ShowScreen(editFuelScreen); 
        });

        returnFuelButton.Button.onClick.AddListener(() =>
        {
            isRequest = false;
            editTitleText.text = "Return Fuel Amount";
            editFuelInputField.text = "";
            confirmButton.SetInteractable(false);
            ShowScreen(editFuelScreen);
        });

        cancelButton.onClick.AddListener(() => { ShowScreen(mainScreen); });
        confirmButton.btn.Button.onClick.AddListener(() => 
        { 
            ShowScreen(editFuelConfirmationScreen);
            confirmationTitleText.text = isRequest ? "request fuel?" : "return fuel?";
            float castTime = GameDataManager.Instance.allAbilityData[isRequest ? Constants.REQUEST_FUEL_KEY : Constants.RETURN_FUEL_KEY].castTime;
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });
        noButton.onClick.AddListener(() => { ShowScreen(editFuelScreen); });
        yesButton.onClick.AddListener(EditFuel);

        editFuelInputField.onValueChanged.AddListener(InputOnValueChanged);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (selectedFuelDepot == null)
        {
            return;
        }

        requestFuelButton.SetInteractable(selectedFuelDepot.Integrity > 0 && selectedFuelDepot.castingAbilities.Find(x => x.ability_name == Constants.REQUEST_FUEL_KEY) == null);
        returnFuelButton.SetInteractable(selectedFuelDepot.Integrity > 0 && selectedFuelDepot.castingAbilities.Find(x => x.ability_name == Constants.RETURN_FUEL_KEY) == null);

        RefreshFuelValue();
    }

    void InputOnValueChanged(string valueString)
    {
        if (selectedFuelDepot == null || editFuelInputField.text == "")
        {
            confirmButton.SetInteractable(false);
            return;
        }

        int value = int.Parse(valueString);

        if (isRequest)
        {
            float addFuelCapacity = Mathf.Floor(Constants.MAX_FUEL_CAPACITY - selectedFuelDepot.currentFuelValue);
            int hubFuel = hubDepot.Fuel;

            float maxRequestValue = Mathf.Min(addFuelCapacity, hubFuel);

            if (value > maxRequestValue)
            {
                editFuelInputField.text = ((int)maxRequestValue).ToString();
            }
        }
        else
        {
            float maxReturnValue = Mathf.Floor(selectedFuelDepot.currentFuelValue);

            if (value > maxReturnValue)
            {
                editFuelInputField.text = ((int)maxReturnValue).ToString();
            }
        }

        confirmButton.SetInteractable(int.Parse(editFuelInputField.text) > 0);
    }

    /// <summary>
    /// Add or take fuel from selected depot depending on isRequest. The opposite is done to the hub depot.
    /// </summary>
    void EditFuel()
    {
        Dictionary<string, string> parameters = new Dictionary<string, string>();
        parameters["value"] = editFuelInputField.text; // parse int later

        if (isRequest)
        {
            hubDepot.TakeFuel(int.Parse(editFuelInputField.text));
            selectedFuelDepot.StartCastAbility(Constants.REQUEST_FUEL_KEY, GameManager.Instance.currTime, parameters);
        }
        else
        {
            selectedFuelDepot.TakeFuel(int.Parse(editFuelInputField.text));
            selectedFuelDepot.StartCastAbility(Constants.RETURN_FUEL_KEY, GameManager.Instance.currTime, parameters);
        }
        
        editFuelInputField.text = "";
        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Designate the selected ammo depot for this menu and refresh UI values
    /// </summary>
    /// <param name="fuelDepot"></param>
    public void SetFuelDepot(FuelDepot fuelDepot)
    {
        /*
        if (selectedFuelDepot != null)
        {
            selectedFuelDepot.UnregisterValueChangedCallback(RefreshFuelValue);
        }
        */

        selectedFuelDepot = fuelDepot;
        mainNameText.text = $"{fuelDepot.interactableDataKey} ({fuelDepot.BaseName})";
        editDepotNameText.text = $"{fuelDepot.interactableDataKey} ({fuelDepot.BaseName})";

        // selectedFuelDepot.RegisterValueChangedCallback(RefreshFuelValue);
        RefreshFuelValue();
        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Set a screen active, set all other screens inactive
    /// </summary>
    /// <param name="screen"></param>
    void ShowScreen(GameObject screen)
    {
        mainScreen.SetActive(false);
        editFuelScreen.SetActive(false);
        editFuelConfirmationScreen.SetActive(false);

        screen.SetActive(true);
    }

    /// <summary>
    /// Display new value of fuel
    /// </summary>
    void RefreshFuelValue()
    {
        mainFuelLeftText.text = $"{selectedFuelDepot.currentFuelValue.ToString("F0")}/{Constants.MAX_FUEL_CAPACITY}";
        mainFuelLeftSlider.value = (float)selectedFuelDepot.currentFuelValue / (float)Constants.MAX_FUEL_CAPACITY;
        editFuelLeftText.text = $"{selectedFuelDepot.currentFuelValue.ToString("F0")}/{Constants.MAX_FUEL_CAPACITY}";
        editFuelLeftSlider.value = (float)selectedFuelDepot.currentFuelValue / (float)Constants.MAX_FUEL_CAPACITY;
    }
}
