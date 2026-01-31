using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class AbilityData
{
    public AbilityId id;
    public string name;
    public string description;
    public AbilityUsageType type;
    public float cooldown;
    public float castTime;
}
public enum AbilityUsageType
{
    ACTIVE = 0,
    PASSIVE = 1
}
public enum AbilityId
{
    AFTERBURNER,
    AIR_REFUELING,
    ALWAYS_VISIBLE,
    COUNTERMEASURE_CHAFF,
    COUNTERMEASURE_FLARE,
    GROUND_REFUELING_RESUPPLY,
    LAND,
    LAUNCH,
    RADAR,
    RADAR_TURN_ON,
    RADAR_TURN_OFF,
    REDEPLOYABLE,
    RELOAD,
    REPAIR_RUNWAY,
    REQUEST_AMMO,
    REQUEST_AMMO_GBAD,
    REQUEST_FUEL,
    RETURN_AMMO,
    RETURN_FUEL,
    TOGGLE_ALTITUDE,
    VISUAL_DETECTION,
}