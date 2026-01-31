using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Class to handle air unit listings in fuel transport and aircraft shelter
/// </summary>
public class AircraftShelterItem : MonoBehaviour
{
    public ContainedUnitData containedUnit { get; protected set; }

    [SerializeField]
    GameObject emptyObject, nonEmptyObject;
    [SerializeField]
    Image unitImage, selectedImage;
    [SerializeField]
    TextMeshProUGUI unitNameText;
    [SerializeField]
    Image fuelSlider;
    [SerializeField]
    TextMeshProUGUI[] munitionButtonText;

    void FixedUpdate()
    {
        if (containedUnit != null)
        {
            AirUnitData data = GameDataManager.Instance.allInteractableData[containedUnit.unit_type] as AirUnitData;
            fuelSlider.fillAmount = (containedUnit.refuel_at == -1 ? containedUnit.fuel : 
                (containedUnit.fuel + (GameManager.Instance.currTime - containedUnit.refuel_at) * (containedUnit.container_is_building ? Constants.LAND_REFUEL_RATE : Constants.AIR_REFUEL_RATE))) / data.maxFuel;
        }
    }

    /// <summary>
    /// Unlink unit from this script
    /// </summary>
    public void ResetUnit()
    {
        containedUnit = null;
        emptyObject.SetActive(true);
        nonEmptyObject.SetActive(false);
    }

    /// <summary>
    /// Link contained unit data to this script
    /// </summary>
    /// <param name="newUnit"></param>
    public void SetUnit(ContainedUnitData newUnit)
    {
        emptyObject.SetActive(false);
        nonEmptyObject.SetActive(true);
        ShowSelected(false);
        containedUnit = newUnit;

        //Set UI
        unitNameText.text = containedUnit.unit_type;
        AirUnitData data = GameDataManager.Instance.allInteractableData[containedUnit.unit_type] as AirUnitData;
        unitImage.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(data.spriteName);
        fuelSlider.fillAmount = newUnit.fuel / data.maxFuel;

        // set munition buttons
        int idx = 0;
        int idx2 = 4; //counter measure button starts at
        foreach (string munition in data.loadouts.Keys)
        {
            Debug.Log("Aircraft shelter item - " + munition);
            int totalUse = data.loadouts[munition];
            int usedNum = 0;
            if (newUnit.ammoUsage != null && newUnit.ammoUsage.ContainsKey(munition))
            {
                usedNum = newUnit.ammoUsage[munition];
            }
            int leftNum = totalUse - usedNum;

            TextMeshProUGUI btn = munitionButtonText[idx];
            if (GameDataManager.Instance.allMunitionData[munition].isCountermeasure)
            {
                btn = munitionButtonText[idx2];
                idx2++;
            }
            else
            {
                idx++;
            }
            btn.text = $"{munition}\n{leftNum}/{totalUse}";
        }

        //loop the unused buttons
        for (; idx < 4; idx++)
        {
            munitionButtonText[idx].text = "";
        }
    }

    public void ShowSelected(bool isSelected)
    {
        selectedImage.enabled = isSelected;
    }
}
