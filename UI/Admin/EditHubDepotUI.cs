using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Photon.Pun.UtilityScripts.PunTeams;

/// <summary>
/// Controls UI for edit hub depot screen (admin)
/// </summary>
public class EditHubDepotUI : MonoBehaviour
{
    [SerializeField]
    ToggleGroup teamToggleGroup;
    [SerializeField]
    ToggleGroup ammoFuelToggleGroup;
    [Header("Edit Fuel Panel")]
    [SerializeField]
    GameObject editFuelPanel;
    [SerializeField]
    TMP_InputField newFuelInput;
    [SerializeField]
    TextMeshProUGUI maxValueText;
    [Header("Edit Ammo Panel")]
    [SerializeField]
    GameObject editAmmoPanel;
    [SerializeField]
    TMP_InputField newAmmoInput;
    [Header("Lower Container")]
    [SerializeField]
    Transform buttonContainer;
    [SerializeField]
    Toggle fuelButton;
    [SerializeField]
    GameObject ammoButtonPrefab;

    Dictionary<string, AdminAmmoButton> ammoButtonDict;
    string selectedAmmoType;
    UnitTeam teamToEdit = UnitTeam.RED;
    HubDepot hubDepot;

    void Start()
    {
        selectedAmmoType = "";
        /*
        ammoButtonDict = new Dictionary<string, AdminAmmoButton>();

        foreach (string ammoName in GameDataManager.Instance.allMunitionData.Keys)
        {
            AdminAmmoButton btn = Instantiate(ammoButtonPrefab, buttonContainer).GetComponent<AdminAmmoButton>();
            btn.SetText(ammoName, 0);

            btn.GetComponent<Button>().onClick.AddListener(() => { SelectAmmo(ammoName); });
            ammoButtonDict.Add(ammoName, btn);
        }
        */

        // editFuelPanel.SetActive(false);
        // editAmmoPanel.SetActive(false);

        fuelButton.group = ammoFuelToggleGroup;
        fuelButton.onValueChanged.AddListener((isOn) =>
        {
            if (isOn)
            {
                SelectFuel();
            }
            else
            {
                DeselectFuel();
            }
        });

        foreach (Toggle tTog in teamToggleGroup.GetComponentsInChildren<Toggle>())
        {
            tTog.onValueChanged.AddListener((isOn) =>
            {
                if (isOn)
                {
                    string unitStr = tTog.GetComponentInChildren<TextMeshProUGUI>().text;
                    teamToEdit = unitStr.ToLower() == "redland" ? UnitTeam.RED : UnitTeam.BLUE;

                    if (hubDepot != null)
                    {
                        hubDepot.UnregisterFuelValueChangedCallback(RefreshFuelValue);
                        hubDepot.UnregisterAmmoValueChangedCallback(RefreshAmmoValue);
                    }

                    hubDepot = UnitManager.Instance.GetHubDepot(teamToEdit);
                    hubDepot.RegisterFuelValueChangedCallback(RefreshFuelValue);
                    hubDepot.RegisterAmmoValueChangedCallback(RefreshAmmoValue);
                    RefreshAmmoFuelValues();
                }

            });
        }



        // teamToggleGroup.transform.GetChild(0).GetComponent<Toggle>().isOn = true;
    }

    /// <summary>
    /// Deselect everything when cancel button is clicked
    /// </summary>
    public void OnCancel()
    {
        ammoFuelToggleGroup.SetAllTogglesOff();
    }

    #region Fuel

    /// <summary>
    /// Select fuel for editing
    /// </summary>
    public void SelectFuel()
    {
        editFuelPanel.SetActive(true);
        editAmmoPanel.SetActive(false);
        newFuelInput.text = "";
    }

    /// <summary>
    /// Deselect fuel for editing
    /// </summary>
    public void DeselectFuel()
    {
        editFuelPanel.SetActive(false);
        newFuelInput.text = "";
    }

    /// <summary>
    /// Update fuel button with new value
    /// </summary>
    /// <param name="newValue"></param>
    public void RefreshFuelValue(int newValue)
    {
        Debug.Log("RefreshFuelValue");
        fuelButton.GetComponent<AdminAmmoButton>().SetText("fuel", newValue);
    }

    /// <summary>
    /// Set new value for fuel
    /// </summary>
    public void EditFuelValue()
    {
        if (newFuelInput.text == "")
        {
            return;
        }

        int newFuelValue = int.Parse(newFuelInput.text);
        hubDepot.SetFuel(newFuelValue, true);
        fuelButton.isOn = false;
        // callback should cause the values in UI to change
    }

    #endregion

    #region Ammo
    /// <summary>
    /// Select munition for editing
    /// </summary>
    /// <param name="ammoType"></param>
    public void SelectAmmo(string ammoType)
    {
        selectedAmmoType = ammoType;
        editAmmoPanel.SetActive(true);
        editFuelPanel.SetActive(false);
        newAmmoInput.text = "";
    }

    /// <summary>
    /// Deselect munition for editing
    /// </summary>
    /// <param name="ammoType"></param>
    public void DeselectAmmo()
    {
        selectedAmmoType = "";
        editAmmoPanel.SetActive(false);
        newAmmoInput.text = "";
        ammoFuelToggleGroup.SetAllTogglesOff();
    }

    /// <summary>
    /// Update ammo button with new value
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="newValue"></param>
    public void RefreshAmmoValue(string ammoType, int newValue)
    {
        if (ammoType == Constants.CM_FLARES_KEY || ammoType == Constants.CM_CHAFF_KEY)
        {
            return;
        }

        Debug.Log("RefreshAmmoValue");

        if (ammoButtonDict.ContainsKey(ammoType))
        {
            ammoButtonDict[ammoType].SetText(ammoType, newValue);
        }
        else
        {
            Debug.LogError("Error: Munition " + ammoType + " exists in database but not in local data json!");
        }

    }

    /// <summary>
    /// Set new value for ammo
    /// </summary>
    public void EditAmmoValue()
    {
        if (newAmmoInput.text == "")
        {
            return;
        }

        int newAmmoValue = int.Parse(newAmmoInput.text);
        hubDepot.SetAmmo(selectedAmmoType, newAmmoValue, true);
        DeselectAmmo();
        // callback should handle ui text change
    }

    #endregion

    /// <summary>
    /// Instantiates the ammo buttons and sets their values according to game data
    /// </summary>
    public void RefreshAmmoFuelValues()
    {
        if (ammoButtonDict == null || ammoButtonDict.Count == 0)
        {
            ammoButtonDict = new Dictionary<string, AdminAmmoButton>();
            hubDepot = UnitManager.Instance.GetHubDepot(teamToEdit);
            hubDepot.RegisterAmmoValueChangedCallback(RefreshAmmoValue);
            hubDepot.RegisterFuelValueChangedCallback(RefreshFuelValue);

            foreach (string ammoName in GameDataManager.Instance.allMunitionData.Keys)
            {
                if (ammoName == Constants.CM_FLARES_KEY || ammoName == Constants.CM_CHAFF_KEY)
                {
                    return;
                }

                AdminAmmoButton btn = Instantiate(ammoButtonPrefab, buttonContainer).GetComponent<AdminAmmoButton>();
                btn.SetText(ammoName, 0);

                btn.GetComponent<Toggle>().group = ammoFuelToggleGroup;
                btn.GetComponent<Toggle>().onValueChanged.AddListener((isOn) =>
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
                // btn.GetComponent<Button>().onClick.AddListener(() => { SelectAmmo(ammoName); });
                ammoButtonDict.Add(ammoName, btn);
            }
        }

        RefreshFuelValue(hubDepot.Fuel);

        foreach (KeyValuePair<string, int> kvp in hubDepot.AmmoDict)
        {
            RefreshAmmoValue(kvp.Key, kvp.Value);
        }

        ammoFuelToggleGroup.SetAllTogglesOff();

        DeselectAmmo();
        DeselectFuel();

        // editFuelPanel.SetActive(false);
        // editAmmoPanel.SetActive(false);
    }


}
