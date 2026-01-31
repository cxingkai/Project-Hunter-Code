using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Script for loadout item UI. Shows the types of ammo and quantity required for the given air unit loadout.
/// </summary>
public class LoadoutItem : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI loadoutName;
    [SerializeField]
    LoadoutItemAmmo[] loadoutItemAmmoButtons;
    [SerializeField]
    CustomizedButton loadAmmoButton;

    // public string unitId { get; protected set; }
    public ContainedUnitData containedUnit;
    public InteractableData airUnitData { get; protected set; }
    AmmoDepot ammoDepot;

    void FixedUpdate()
    {
        UpdateAmmoButtons();
    }

    /// <summary>
    /// Link air unit data, aircraft shelter's ammo depot and aircraft shelter action menu to this script
    /// </summary>
    /// <param name="data"></param>
    /// <param name="unitId"></param>
    /// <param name="depot"></param>
    /// <param name="menu"></param>
    public void SetLoadout(InteractableData data, ContainedUnitData unit, AmmoDepot depot, AircraftShelterActionMenu menu)
    {
        airUnitData = data;
        containedUnit = unit;
        ammoDepot = depot;
        loadoutName.text = data.name;

        UpdateAmmoButtons();

        loadAmmoButton.btn.Button.onClick.AddListener(() =>
        {
            menu.SelectLoadout(containedUnit.unit_id, data.name);
        });
    }

    /// <summary>
    /// Update ammo button text to display quantities of each ammo in ammo depot
    /// </summary>
    void UpdateAmmoButtons()
    {
        int idx = 0;
        foreach (string ammoName in airUnitData.loadouts.Keys)
        {
            // chaff and flares are automatically given so no need to show
            if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY)
            {
                continue;
            }

            loadoutItemAmmoButtons[idx].SetAmmo(ammoName, airUnitData.loadouts[ammoName], ammoDepot.GetAmmoValue(ammoName), 
                ammoDepot.GetAmmoValue(ammoName) < airUnitData.loadouts[ammoName]);
            idx++;
        }

        loadAmmoButton.SetInteractable(containedUnit.unit_type != airUnitData.name || (containedUnit.ammoUsage != null && containedUnit.ammoUsage.Count > 0));
        loadAmmoButton.SetText((containedUnit.unit_type == airUnitData.name && containedUnit.ammoUsage != null && containedUnit.ammoUsage.Count == 0) ? "LOADED" : "LOAD");
    }
}
