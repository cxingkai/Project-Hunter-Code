using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class BaseInfoOrbat : MonoBehaviour
{
    [SerializeField]
    TMP_Text baseNameField, allegianceField, cpNumField, fueldpNumField, ammoDpNumField, runwayNumField, shelterNumField, shelterHaNumField;

    void InitData(string baseName, UnitTeam allegiance, string cpNum, string fuelDpNum, string ammoDpNum, string runwayNum, string shelterNum, string shelterHaNum)
    {
        baseNameField.text = string.Join(" ", baseName.Split(' ').ToList().Select(str=>str[0].ToString().ToUpper()+ str.Substring(1).ToLower())); 
        allegianceField.text = allegiance == UnitTeam.NEUTRAL ? "GoldLand" : GameUtils.TeamToShortName(allegiance);
        allegianceField.color = (allegiance == UnitTeam.RED) ? Constants.REDLAND_COLOR :
            ((allegiance == UnitTeam.BLUE) ? Constants.BAUSAURIA_COLOR : Constants.GOLDLAND_COLOR);
        cpNumField.text = cpNum;
        fueldpNumField.text = fuelDpNum;
        ammoDpNumField.text = ammoDpNum;
        runwayNumField.text = runwayNum;
        shelterNumField.text = shelterNum;
        shelterHaNumField.text = shelterHaNum;
    }
    public void InitData(BuildingGroup bg)
    {
        Dictionary<string, int> buildingCount = new Dictionary<string, int>() {
            { "Base CP (Hardened)", 0},
            { "Fuel Depot", 0},
            { "Ammo Depot", 0},
            { "Runway", 0},
            { "Aircraft Shelter", 0},
            { "Aircraft Shelter (Hardened)", 0}
        };
        Dictionary<string, int> operationalbuildingCount = new Dictionary<string, int>() {
        { "Base CP (Hardened)", 0},
            { "Fuel Depot", 0},
            { "Ammo Depot", 0},
            { "Runway", 0},
            { "Aircraft Shelter", 0},
            { "Aircraft Shelter (Hardened)", 0}
        };
        foreach (Building bd in bg.buildings)
        {
            string key = bd.Data.name;
            if (!buildingCount.ContainsKey(key))
            {
                continue;
            }
            buildingCount[key]++;
            operationalbuildingCount[key] += (bd.Integrity > 0) ? 1 : 0;
        }
        Debug.Log(bg.Team);
        InitData(
            bg.Name,
            bg.Team,
            $"{operationalbuildingCount["Base CP (Hardened)"]}/{buildingCount["Base CP (Hardened)"]}",
            $"{operationalbuildingCount["Fuel Depot"]}/{buildingCount["Fuel Depot"]}",
            $"{operationalbuildingCount["Ammo Depot"]}/{buildingCount["Ammo Depot"]}",
            $"{operationalbuildingCount["Runway"]}/{buildingCount["Runway"]}",
            $"{operationalbuildingCount["Aircraft Shelter"]}/{buildingCount["Aircraft Shelter"]}",
            $"{operationalbuildingCount["Aircraft Shelter (Hardened)"]}/{buildingCount["Aircraft Shelter (Hardened)"]}"
        );
    }
}
