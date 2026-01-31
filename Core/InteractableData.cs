using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// information about an <see cref="Interactable"/>. An interactable is characterized by its abilities
/// </summary>
public class InteractableData
{
    /// <summary>
    /// name of the interactable, e.g.  "Base CP (Hardened)" "Hawk 200 (A/A)"
    /// </summary>
    public string name;
    /// <summary>
    /// the spritename column in the spreedsheet https://docs.google.com/spreadsheets/d/16ML_MYsbLTi83-Kdsxj7odjWDXbgUfFrCkMCkSp2XCM/edit#gid=1342111993
    /// </summary>
    public string spriteName;
    /// <summary>
    /// the type column in the spreedsheet https://docs.google.com/spreadsheets/d/16ML_MYsbLTi83-Kdsxj7odjWDXbgUfFrCkMCkSp2XCM/edit#gid=1342111993
    /// </summary>
    public string type;
    /// <summary>
    /// the class column in the spreedsheet https://docs.google.com/spreadsheets/d/16ML_MYsbLTi83-Kdsxj7odjWDXbgUfFrCkMCkSp2XCM/edit#gid=1342111993
    /// </summary>
    public string unitClass;
    /// <summary>
    /// the type In-game Text Description in the spreedsheet https://docs.google.com/spreadsheets/d/16ML_MYsbLTi83-Kdsxj7odjWDXbgUfFrCkMCkSp2XCM/edit#gid=1342111993
    /// </summary>
    public string description;
    /// <summary>
    /// the elevation the interactable can be at. one or more from [0,1,2]
    /// </summary>
    public int[] elevations;
    /// <summary>
    /// chance of hit
    /// </summary>
    public float hitChance;
    /// <summary>
    /// chance of dodge
    /// </summary>
    public float dodgeChance;
    /// <summary>
    /// Maximum HP
    /// </summary>
    public int integrity;
    /// <summary>
    /// name of abilities that the unit can use. All munition data is contained here <see cref="GameDataManager.allAbilityData"/>
    /// </summary>
    public List<string> abilityNames;
    /// <summary>
    /// number of units this can contain
    /// </summary>
    public int housingCapacity;
    /// <summary>
    /// key is the munition's id and the value is the number of maximum charge. All munition data is contained here <see cref="GameDataManager.allMunitionData"/>
    /// </summary>
    public Dictionary<string, int> loadouts = new Dictionary<string, int>();
    public override string ToString() {
        return JsonConvert.SerializeObject(this);
    }

    public float radarRange;
    public float radarAngle;

    public bool HasRadar => (radarRange > 0 && radarAngle > 0);
    public bool HasAfterburner => abilityNames.Contains("Afterburner");
}


/// <summary>
/// additional information for <see cref="AirUnit"/>
/// </summary>
public class AirUnitData : InteractableData {

    /// <summary>
    /// speed of the AirUnit in knots
    /// </summary>
    public float speed;
    /// <summary>
    /// the radius of the circular motion when the unit is not moving or landed
    /// </summary>
    public float hoverRadius;
    /// <summary>
    /// maximum amount of fuel the unit can hold
    /// </summary>
    public int maxFuel;
    /// <summary>
    /// range of visual identifier (default to 8 for non air units)
    /// </summary>
    public float visualRange;

}