using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI to select aircraft shelter for landing
/// </summary>
public class SelectLandingAreaUI : MonoBehaviour
{
    [SerializeField]
    ToggleGroup group;
    [SerializeField]
    Button confirmButton;
    [SerializeField]
    LandingAreaItem landingAreaItemPrefab;
    [SerializeField]
    Transform landingAreaItemContainer;

    AirUnit selectedAirUnit;
    public Interactable targetInteractable;

    // Start is called before the first frame update
    void Start()
    {
        confirmButton.onClick.AddListener(() =>
        {
            Dictionary<string, string> parameters = new Dictionary<string, string>();
            parameters.Add(Constants.LAND_TARGET_NAME_KEY, targetInteractable.name);
            parameters.Add("target_is_building", (targetInteractable is Building).ToString());

            selectedAirUnit.AddDestination(targetInteractable is Building ? ((Building)targetInteractable).LocalPositionRelativeToPlane : targetInteractable.transform.localPosition, false);
            selectedAirUnit.StartCastAbility(Constants.LAND_UNIT_KEY, GameManager.Instance.currTime, parameters);
        });
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (group.AnyTogglesOn() && targetInteractable != null && targetInteractable.containedUnits.Count < 2)
        {
            confirmButton.interactable = true;
            confirmButton.GetComponentInChildren<TextMeshProUGUI>().color = GameManager.Instance.activeButtonColor;
        }
        else
        {
            confirmButton.interactable = false;
            confirmButton.GetComponentInChildren<TextMeshProUGUI>().color = GameManager.Instance.disabledButtonColor;
        }
        // confirmButton.interactable = group.AnyTogglesOn() && targetInteractable != null && targetInteractable.containedUnits.Count < 2;
    }

    public void Initialize(AirUnit airUnit)
    {
        selectedAirUnit = airUnit;
        RefreshOptionsList();
    }

    void RefreshOptionsList()
    {
        foreach (Transform child in landingAreaItemContainer)
        {
            Destroy(child.gameObject);
        }

        /*
        if (selectedAirUnit.Data.abilityNames.Contains("Air Refuel"))
        {
            foreach (Unit unit in UnitManager.Instance.allUnits.Values)
            {
                AirUnit airUnit = unit as AirUnit;

                if (airUnit == null)
                {
                    continue;
                }

                if (airUnit.team == GameDataManager.Instance.GetLocalPlayerTeam() && airUnit.isAirRefuelingMode && airUnit.containedUnits.Count < 1)
                {
                    LandingAreaItem item = Instantiate(landingAreaItemPrefab, landingAreaItemContainer);
                    item.Initialize(airUnit, this);
                    item.button.group = group;
                    group.RegisterToggle(item.button);
                }
            }
        }
        */

        foreach (Building building in UnitManager.Instance.allBuildings.Values)
        {
            if (building.team == GameDataManager.Instance.GetLocalPlayerTeam() && building.Integrity > 0 && 
                building.interactableDataKey.Contains(Constants.AIRCRAFT_SHELTER_KEY))
            {
                LandingAreaItem item = Instantiate(landingAreaItemPrefab, landingAreaItemContainer);
                item.Initialize(building, this);
                item.button.group = group;
                group.RegisterToggle(item.button);
            }
        }

        confirmButton.interactable = false;
    }
}
