using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls UI for edit fuel depot screen (admin)
/// </summary>
public class EditFuelDepotUI : MonoBehaviour
{
    [Header("Upper Container")]
    [SerializeField]
    GameObject upperContainerObject;
    [SerializeField]
    TMP_InputField newFuelInput;
    [SerializeField]
    TextMeshProUGUI maxValueText;
    [Header("Lower Container")]
    [SerializeField]
    TextMeshProUGUI depotNameText;
    [SerializeField]
    TextMeshProUGUI fuelLeftText;
    [SerializeField]
    Slider fuelLeftSlider;

    FuelDepot prevDepot;
    FuelDepot Depot { get { return UnitManager.Instance.FuelDepotToEdit; } }
    int fuelCapacity { get { return Constants.MAX_FUEL_CAPACITY; } }

    private void FixedUpdate()
    {
        if (gameObject.activeInHierarchy && Depot != null)
        {
            RefreshFuelValue(Depot.currentFuelValue);
        }
    }

    /// <summary>
    /// Displays info of selected fuel depot
    /// </summary>
    public void SetDepotInfo()
    {
        if (prevDepot != null)
        {
            prevDepot.UnregisterValueChangedCallback(RefreshFuelValue);
        }
        
        depotNameText.text = $"{Depot.interactableDataKey} ({Depot.BaseName})";
        RefreshFuelValue(Depot.currentFuelValue);
        maxValueText.text = $"/{fuelCapacity}";
        newFuelInput.text = "";
        upperContainerObject.SetActive(false);

        prevDepot = Depot;
        Depot.RegisterValueChangedCallback(RefreshFuelValue);
    }

    /// <summary>
    /// Change value of fuel
    /// </summary>
    public void EditFuelValue()
    {
        if (newFuelInput.text == "")
        {
            return;
        }

        int newFuelValue = int.Parse(newFuelInput.text);
        Depot.SetFuel(newFuelValue, true);
        newFuelInput.text = "";
        upperContainerObject.SetActive(false);
        // callback should cause the values in UI to change
        // fuelLeftText.text = $"{Depot.MiscData.fuel}/{fuelCapacity}";
        // fuelLeftSlider.value = (float)(Depot.MiscData.fuel / fuelCapacity);
    }

    /// <summary>
    /// Displays new  value of fuel
    /// </summary>
    /// <param name="newValue"></param>
    void RefreshFuelValue(float newValue)
    {
        fuelLeftText.text = $"{newValue.ToString("F0")}/{fuelCapacity}";
        fuelLeftSlider.value = (float)newValue / (float)fuelCapacity;
    }
}
