using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Script to handle ammo depot actions
/// </summary>
public class AmmoDepotActionMenu : MonoBehaviour
{
    [Header("Main Screen")]
    [SerializeField]
    GameObject mainScreen;
    [SerializeField]
    AbilityButton requestAmmoButton, returnAmmoButton;
    [SerializeField]
    TextMeshProUGUI mainNameText;
    [SerializeField]
    Transform mainAmmoButtonContainer;
    [SerializeField]
    AdminAmmoButton ammoButtonPrefab, ammoTogglePrefab;

    [Header("Request/Return Fuel")]
    [SerializeField]
    GameObject editAmmoScreen;
    [SerializeField]
    GameObject editAmmoConfirmationScreen, upperContainerObject;
    [SerializeField]
    CustomizedButton confirmButton;
    [SerializeField]
    Button cancelButton, yesButton, noButton;
    [SerializeField]
    TextMeshProUGUI editTitleText, editDepotNameText, confirmationTitleText, confirmationText;
    [SerializeField]
    TMP_InputField editAmmoInputField;
    [SerializeField]
    Transform ammoToggleContainer;
    [SerializeField]
    ToggleGroup toggleGroup;

    AmmoDepot selectedAmmoDepot;
    Dictionary<string, AdminAmmoButton> ammoButtonDict;
    Dictionary<string, AdminAmmoButton> editAmmoButtonDict;
    string selectedAmmoType;
    bool isRequest = true;

    HubDepot hubDepot { get { return UnitManager.Instance.GetHubDepot(GameDataManager.Instance.GetLocalPlayerTeam()); } }

    // Start is called before the first frame update
    void Start()
    {
        requestAmmoButton.Button.onClick.AddListener(() => 
        {
            isRequest = true;
            editAmmoInputField.text = "";
            editTitleText.text = "Request Ammo Amount";
            confirmButton.SetInteractable(false);
            DeselectAmmo();
            ShowScreen(editAmmoScreen); 
        });

        returnAmmoButton.Button.onClick.AddListener(() =>
        {
            isRequest = false;
            editAmmoInputField.text = "";
            editTitleText.text = "Return Ammo Amount";
            confirmButton.SetInteractable(false);
            DeselectAmmo();
            ShowScreen(editAmmoScreen);
        });

        cancelButton.onClick.AddListener(() => { ShowScreen(mainScreen); });
        confirmButton.btn.Button.onClick.AddListener(() => 
        { 
            ShowScreen(editAmmoConfirmationScreen);
            confirmationTitleText.text = isRequest ? "request ammo?" : "return ammo?";
            float castTime = GameDataManager.Instance.allAbilityData[isRequest ? Constants.REQUEST_AMMO_KEY : Constants.RETURN_AMMO_KEY].castTime;
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });
        noButton.onClick.AddListener(() => { ShowScreen(editAmmoScreen); });
        yesButton.onClick.AddListener(EditAmmo);

        editAmmoInputField.text = "";
        confirmButton.SetInteractable(false);
        editAmmoInputField.onValueChanged.AddListener(InputOnValueChanged);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (selectedAmmoDepot == null)
        {
            return;
        }

        requestAmmoButton.SetInteractable(selectedAmmoDepot.Integrity > 0);
        returnAmmoButton.SetInteractable(selectedAmmoDepot.Integrity > 0);
    }

    /// <summary>
    /// Set the selected ammo depot for this menu, populate button containers if not yet populated, refresh UI values
    /// </summary>
    /// <param name="ammoDepot"></param>
    public void SetAmmoDepot(AmmoDepot ammoDepot)
    {
        if (selectedAmmoDepot != null)
        {
            selectedAmmoDepot.UnregisterValueChangedCallback(RefreshAmmoValue);
        }

        // populate button containers
        if (ammoButtonDict == null || ammoButtonDict.Count == 0)
        {
            ammoButtonDict = new Dictionary<string, AdminAmmoButton>();
            editAmmoButtonDict = new Dictionary<string, AdminAmmoButton>();
            foreach (string ammoName in GameDataManager.Instance.allMunitionData.Keys)
            {
                // no need to show chaff and flares
                if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY)
                {
                    continue;
                }

                // no need to show gbad munitions
                if (Array.IndexOf(Constants.GBAD_MUNITIONS, ammoName) > -1)
                {
                    continue;
                }

                AdminAmmoButton btn = Instantiate(ammoButtonPrefab, mainAmmoButtonContainer).GetComponent<AdminAmmoButton>();
                btn.SetText(ammoName, 0);
                ammoButtonDict.Add(ammoName, btn);

                AdminAmmoButton requestBtn = Instantiate(ammoTogglePrefab, ammoToggleContainer).GetComponent<AdminAmmoButton>();
                requestBtn.SetText(ammoName, 0);
                editAmmoButtonDict.Add(ammoName, requestBtn);
                requestBtn.GetComponent<Toggle>().group = toggleGroup;
                requestBtn.GetComponent<Toggle>().onValueChanged.AddListener((isOn) =>
                {
                    if (isOn)
                    {
                        SelectAmmo(ammoName);
                    }
                    else
                    {
                        DeselectAmmo();
                    }
                });
            }
        }

        if (ammoDepot.MiscData != null && ammoDepot.MiscData.ammo != null)
        {
            foreach (KeyValuePair<string, int> kvp in ammoDepot.MiscData.ammo)
            {
                // no need for chaffs and flares
                if (kvp.Key == Constants.CM_CHAFF_KEY || kvp.Key == Constants.CM_FLARES_KEY)
                {
                    continue;
                }

                // no need to show gbad munitions
                if (Array.IndexOf(Constants.GBAD_MUNITIONS, kvp.Key) > -1)
                {
                    continue;
                }

                RefreshAmmoValue(kvp.Key, kvp.Value);
            }
        }

        toggleGroup.SetAllTogglesOff();
        DeselectAmmo();

        selectedAmmoDepot = ammoDepot;
        selectedAmmoDepot.RegisterValueChangedCallback(RefreshAmmoValue);
        mainNameText.text = $"{ammoDepot.interactableDataKey} ({ammoDepot.BaseName})";
        editDepotNameText.text = $"{ammoDepot.interactableDataKey} ({ammoDepot.BaseName})";
        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Set a screen active, set all other screens inactive
    /// </summary>
    /// <param name="screen"></param>
    void ShowScreen(GameObject screen)
    {
        mainScreen.SetActive(false);
        editAmmoScreen.SetActive(false);
        editAmmoConfirmationScreen.SetActive(false);

        screen.SetActive(true);
    }

    /// <summary>
    /// Display new value of ammo
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="newValue"></param>
    public void RefreshAmmoValue(string ammoType, int newValue)
    {
        Debug.Log("Refresh ammo value");
        if (ammoButtonDict.ContainsKey(ammoType))
        {
            ammoButtonDict[ammoType].SetText(ammoType, newValue);
            editAmmoButtonDict[ammoType].SetText(ammoType, newValue);
        }
        else
        {
            Debug.LogError("Error: Munition " + ammoType + " exists in database but not in local data json!");
        }
    }

    /// <summary>
    /// Select an ammo type
    /// </summary>
    /// <param name="ammoType"></param>
    public void SelectAmmo(string ammoType)
    {
        selectedAmmoType = ammoType;
        upperContainerObject.SetActive(true);
        editAmmoInputField.text = "";
    }

    /// <summary>
    /// Deselect currently selected ammo type
    /// </summary>
    public void DeselectAmmo()
    {
        selectedAmmoType = "";
        upperContainerObject.SetActive(false);
        editAmmoInputField.text = "";
    }

    /// <summary>
    /// Add or take ammo from selected depot depending on isRequest. The opposite is done to the hub depot.
    /// </summary>
    void EditAmmo()
    {
        Dictionary<string, string> parameters = new Dictionary<string, string>();
        parameters["value"] = editAmmoInputField.text; // parse int later
        parameters["ammo_type"] = selectedAmmoType;

        if (isRequest)
        {
            hubDepot.TakeAmmo(selectedAmmoType, int.Parse(editAmmoInputField.text));
            selectedAmmoDepot.StartCastAbility(Constants.REQUEST_AMMO_KEY, GameManager.Instance.currTime, parameters);
        }
        else
        {
            selectedAmmoDepot.TakeAmmo(selectedAmmoType, int.Parse(editAmmoInputField.text));
            selectedAmmoDepot.StartCastAbility(Constants.RETURN_AMMO_KEY, GameManager.Instance.currTime, parameters);
        }

        editAmmoInputField.text = "";
        ShowScreen(mainScreen);
    }

    void InputOnValueChanged(string valueString)
    {
        if (selectedAmmoDepot == null || editAmmoInputField.text == "")
        {
            confirmButton.SetInteractable(false);
            return;
        }

        int value = int.Parse(valueString);

        if (isRequest)
        {
            int addAmmoCapacity = Constants.MAX_AMMO_CAPACITY - selectedAmmoDepot.GetAmmoValue(selectedAmmoType);
            int hubAmmo = hubDepot.GetAmmoValue(selectedAmmoType);

            int maxRequestValue = Math.Min(addAmmoCapacity, hubAmmo);

            if (value > maxRequestValue)
            {
                editAmmoInputField.text = maxRequestValue.ToString();
            }
        }
        else
        {
            int maxReturnValue = selectedAmmoDepot.GetAmmoValue(selectedAmmoType);
            if (value > maxReturnValue)
            {
                editAmmoInputField.text = maxReturnValue.ToString();
            }
        }

        confirmButton.SetInteractable(int.Parse(editAmmoInputField.text) > 0);
    }
}
