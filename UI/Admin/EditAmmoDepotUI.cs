using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls UI for edit ammo depot screen (admin)
/// </summary>
public class EditAmmoDepotUI : MonoBehaviour
{
    [Header("Upper Container")]
    [SerializeField]
    GameObject upperContainerObject;
    [SerializeField]
    TMP_InputField newAmmoInput;
    [Header("Lower Container")]
    [SerializeField]
    TextMeshProUGUI depotNameText;
    [SerializeField]
    Transform buttonContainer;
    [SerializeField]
    ToggleGroup toggleGroup;
    [SerializeField]
    GameObject ammoButtonPrefab;

    Dictionary<string, AdminAmmoButton> ammoButtonDict;
    string selectedAmmoType;

    AmmoDepot prevDepot;
    AmmoDepot Depot { get { return UnitManager.Instance.AmmoDepotToEdit; } }

    /// <summary>
    /// Displays info of selected ammo depot
    /// </summary>
    public void SetDepotInfo()
    {
        Debug.Log("Set depot info");

        if (prevDepot != null)
        {
            prevDepot.UnregisterValueChangedCallback(RefreshAmmoValue);
        }

        if (ammoButtonDict == null || ammoButtonDict.Count == 0)
        {
            ammoButtonDict = new Dictionary<string, AdminAmmoButton>();
            foreach (string ammoName in GameDataManager.Instance.allMunitionData.Keys)
            {
                // no need to show chaff or flares
                if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY)
                {
                    continue;
                }

                // no need to show gbad munitions
                if (Array.IndexOf(Constants.GBAD_MUNITIONS, ammoName) > -1)
                {
                    continue;
                }

                AdminAmmoButton btn = Instantiate(ammoButtonPrefab, buttonContainer).GetComponent<AdminAmmoButton>();
                btn.SetText(ammoName, 0);

                btn.GetComponent<Toggle>().group = toggleGroup;
                btn.GetComponent<Toggle>().onValueChanged.AddListener((isOn) => { 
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

        // selectedAmmoType = "";
        depotNameText.text = $"{Depot.interactableDataKey} ({Depot.BaseName})";

        if (Depot.MiscData != null && Depot.MiscData.ammo != null)
        {
            foreach (KeyValuePair<string, int> kvp in Depot.MiscData.ammo)
            {
                RefreshAmmoValue(kvp.Key, kvp.Value);
            }
        }

        // upperContainerObject.SetActive(false);
        toggleGroup.SetAllTogglesOff();
        DeselectAmmo();

        prevDepot = Depot;
        Depot.RegisterValueChangedCallback(RefreshAmmoValue);
    }

    /// <summary>
    /// Deselect everything when cancel button is clicked
    /// </summary>
    public void OnCancel()
    {
        Debug.Log("On cancel");
        UnitManager.Instance.SelectAmmoDepot(false);
        toggleGroup.SetAllTogglesOff();
    }

    /// <summary>
    /// Select type of munition to edit value of
    /// </summary>
    /// <param name="ammoType"></param>
    public void SelectAmmo(string ammoType)
    {
        selectedAmmoType = ammoType;
        upperContainerObject.SetActive(true);
        newAmmoInput.text = "";
    }

    /// <summary>
    /// Deselect type of munition to edit value of
    /// </summary>
    /// <param name="ammoType"></param>
    public void DeselectAmmo()
    {
        selectedAmmoType = "";
        upperContainerObject.SetActive(false);
        newAmmoInput.text = "";
    }

    /// <summary>
    /// Change value of selected ammo
    /// </summary>
    public void EditAmmoValue()
    {
        if (newAmmoInput.text == "")
        {
            return;
        }

        int newAmmoValue = int.Parse(newAmmoInput.text);
        Depot.SetAmmo(selectedAmmoType, newAmmoValue, true);
        DeselectAmmo();
        // callback should handle ui text change
        // ammoButtonDict[selectedAmmoType].SetText(selectedAmmoType, newAmmoValue);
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
        }
        else
        {
            Debug.LogError("Error: Munition " + ammoType + " exists in database but not in local data json!");
        }
    }
}
