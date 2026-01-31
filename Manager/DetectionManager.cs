using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Class that contains list of all detected units - this class is now useless
/// </summary>
public class DetectionManager : MonoBehaviour
{
    public static DetectionManager Instance;

    public string[] unitsInRadialRangeArr;

    public List<Radar> allFriendlyRadars;
    public List<string> unitsInRadialRange;

    void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        allFriendlyRadars = new List<Radar>();
        unitsInRadialRange = new List<string>();
    }

    private void FixedUpdate()
    {
        /*
        unitsInRadialRange = new List<string>();
        foreach (Unit unit in UnitManager.Instance.allFriendlyUnits)
        {
            foreach (Unit otherUnit in unit.Radar.detectedUnits)
            {
                if (!unitsInRadialRange.Contains(otherUnit.name))
                {
                    unitsInRadialRange.Add(otherUnit.name);
                }
            }

            foreach (Interactable interactable in unit.VisualIdentifier.overlappedInteractables)
            {
                Unit otherUnit = interactable as Unit;

                if (otherUnit == null)
                {
                    continue;
                }

                if (!unitsInRadialRange.Contains(otherUnit.name))
                {
                    unitsInRadialRange.Add(otherUnit.name);
                }
            }

        }

        unitsInRadialRangeArr = unitsInRadialRange.ToArray();
        */
    }

    public void AddDetectedUnit(string unitName)
    {
        if (!unitsInRadialRange.Contains(unitName))
        {
            unitsInRadialRange.Add(unitName);
        }

        unitsInRadialRangeArr = unitsInRadialRange.ToArray();
    }

    public void RemoveDetectedUnit(string unitName)
    {
        if (unitsInRadialRange.Contains(unitName))
        {
            unitsInRadialRange.Remove(unitName);
        }

        unitsInRadialRangeArr = unitsInRadialRange.ToArray();
    }
}
