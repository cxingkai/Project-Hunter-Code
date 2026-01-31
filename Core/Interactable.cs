using Newtonsoft.Json;
using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// characterized by abilities
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    /// <summary>
    /// name of the interactable for ui
    /// </summary>
    public new string name;
    /// <summary>
    /// health points left
    /// </summary>
    [SerializeField]
    private int integrity;
    /// <summary>
    /// list of <see cref="AirUnit"/>  within this object. applied to transport refuel units and shelter units
    /// </summary>
    public List<ContainedUnitData> containedUnits;
    /// <summary>
    /// key is the name of ability <see cref="AbilityData.name"/> and value is the last castTime in unix
    /// </summary>
    public Dictionary<AbilityId, long> abilityUsage;
    /// <summary>
    /// which team is it on. if building, then its decided by <see cref="Building.group.team"/>
    /// </summary>
    [HideInInspector]
    public UnitTeam team;

    [SerializeField]
    protected GameObject selectedBox;
    [SerializeField]
    protected ParticleSystem hitEffect;
    [SerializeField]
    protected ParticleSystem flareEffect;

    public SpriteRenderer unitRenderer;
    public SpriteRenderer targetIndicator;
    public PhotonView pv;
    public bool isIdentified { get; protected set; } = false;
    public bool isStormed { get; protected set; } = false;

    InteractableData data;

    HubDepot hubDepot { get { return UnitManager.Instance.GetHubDepot(GameDataManager.Instance.GetLocalPlayerTeam()); } }

    public InteractableData Data
    {
        get
        {
            if (this is Building)
            {
                return ((Building)this).Data;
            }
            return data;
        }
        set
        {
            this.integrity = value.integrity; //initial 
            containedUnits = new List<ContainedUnitData>();
            data = value;
        }
    }

    /// <summary>
    /// keeps info about how much munition is USED so far. should be cleared or key set to value 0 when recharged
    /// </summary>
    public Dictionary<string, int> munitionUsage = new Dictionary<string, int>();
    public int Integrity
    {
        get => integrity; set
        {
            integrity = value;
            onIntegrityChanged?.Invoke();
        }
    }

    /// <summary>
    /// the renderer of the unit
    /// </summary>
    // [SerializeField]
    // protected MeshRenderer meshRenderer;

    public delegate void IntegrityUpdatedEvent();
    public IntegrityUpdatedEvent onIntegrityChanged;
    [SerializeField]
    public Elevation elevation { get; protected set; } // TODO: Change back to protected set

    /*
    protected Material defaultMat
    {
        get
        {
            Material defaultMat = UnitManager.Instance.selectedMat;
            switch (team)
            {
                case UnitTeam.RED:
                    defaultMat = UnitManager.Instance.redMat;
                    break;
                case UnitTeam.BLUE:
                    defaultMat = UnitManager.Instance.blueMat;
                    break;
                case UnitTeam.NEUTRAL:
                    defaultMat = UnitManager.Instance.whiteMat;
                    break;
                default:
                    break;
            }
            return defaultMat;
        }
    }
    protected Material selectedMat { get => UnitManager.Instance.selectedMat; }

    // for testing
    public Material detectedMat;
    */

    protected Color defaultColor
    {
        get
        {
            switch (team)
            {
                case UnitTeam.RED:
                    return UnitManager.Instance.redTeamColor;
                case UnitTeam.BLUE:
                    return UnitManager.Instance.blueTeamColor;
                case UnitTeam.NEUTRAL:
                    // functionally the same but visually different
                    return this is Building ? UnitManager.Instance.neutralBuildingColor : UnitManager.Instance.neutralPlaneColor;
                default:
                    throw new System.Exception("No such team color!");
            }
        }
    }

    protected Color defaultDestroyedColor
    {
        get
        {
            switch (team)
            {
                case UnitTeam.RED:
                    return this is Building && Integrity <= 0 ? UnitManager.Instance.redTeamDestroyedColor : UnitManager.Instance.redTeamColor;
                case UnitTeam.BLUE:
                    return this is Building && Integrity <= 0 ? UnitManager.Instance.blueTeamDestroyedColor : UnitManager.Instance.blueTeamColor;
                case UnitTeam.NEUTRAL:
                    // functionally the same but visually different
                    return this is Building ? (Integrity <= 0 ? UnitManager.Instance.neutralBuildingDestroyedColor : UnitManager.Instance.neutralBuildingColor) : UnitManager.Instance.neutralPlaneColor;
                default:
                    throw new System.Exception("No such team color!");
            }
        }
    }

    protected Color selectedColor { get => UnitManager.Instance.selectedColor; }
    protected Color detectedColor { get => UnitManager.Instance.detectedColor; }

    // public Dictionary<string, ActiveAbilityData> castingAbilities { get; protected set; } = new Dictionary<string, ActiveAbilityData>();
    public List<ActiveAbilityData> castingAbilities = new List<ActiveAbilityData>();

    void Awake()
    {
        pv = GetComponent<PhotonView>();
    }

    protected virtual void FixedUpdate()
    {
        if (castingAbilities.Count == 0)
        {
            return;
        }

        ActiveAbilityData ability = castingAbilities[0];
        float castTime = GameDataManager.Instance.allAbilityData[ability.ability_name].castTime;
        if (castTime > 0 && ability.created_at + castTime <= GameManager.Instance.currTime)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                CastAbility(ability);
            }

            castingAbilities.RemoveAt(0);
        }
        else if (castTime == -1)
        {
            // TODO: handle land and redeploy
            if (ability.ability_name == Constants.LAND_UNIT_KEY)
            {
                AirUnit asAirUnit = this as AirUnit;
                string targetName = ability.data[Constants.LAND_TARGET_NAME_KEY];
                bool isBuilding = bool.Parse(ability.data["target_is_building"]);
                if (isBuilding)
                {
                    Building targetBuilding = UnitManager.Instance.allBuildings[targetName];
                    if (Vector3.Distance(targetBuilding.LocalPositionRelativeToPlane, this.transform.localPosition) <= Constants.VISUAL_IDENTIFICATION_RANGE / Constants.NM_PER_UNIT)
                    {
                        if (PhotonNetwork.IsMasterClient)
                        {
                            if (targetBuilding.Integrity > 0 && targetBuilding.containedUnits.Count < 2 &&
                                 targetBuilding.Group.GetClosestAvailableRunway(targetBuilding.LocalPositionRelativeToPlane) != null)
                            {
                                // CastAbility(ability);
                                asAirUnit.Land(targetName, isBuilding, GameManager.Instance.currTime);
                            }
                        }

                        // stop cast regardless of whether landing was successful
                        if (PhotonNetwork.IsMasterClient)
                        {
                            CastAbility(ability);
                        }
                        castingAbilities.RemoveAt(0);
                    }
                }
                else
                {
                    if (UnitManager.Instance.allUnits.ContainsKey(targetName))
                    {
                        Unit targetUnit = UnitManager.Instance.allUnits[targetName];
                        if (Vector3.Distance(targetUnit.transform.localPosition, this.transform.localPosition) <= Constants.VISUAL_IDENTIFICATION_RANGE / Constants.NM_PER_UNIT)
                        {
                            if (PhotonNetwork.IsMasterClient)
                            {
                                // Debug.Log("Integrity: " + targetUnit.integrity + ", Contained unit count: " + targetUnit.containedUnits.Count + ", Is Air Refueling: " + ((AirUnit)targetUnit).isAirRefuelingMode);
                                if (targetUnit.Integrity > 0 && targetUnit.containedUnits.Count < 1 && ((AirUnit)targetUnit).isAirRefuelingMode)
                                {
                                    // CastAbility(ability);
                                    asAirUnit.Land(targetName, isBuilding, GameManager.Instance.currTime);

                                }

                                CastAbility(ability);
                            }

                            castingAbilities.RemoveAt(0);
                        }
                    }
                    else
                    {
                        // else unit does not exist anymore, stop cast
                        if (PhotonNetwork.IsMasterClient)
                        {
                            CastAbility(ability);
                        }
                        castingAbilities.RemoveAt(0);

                    }

                }
            }
            else if (ability.ability_name == Constants.REDEPLOY_NAME_KEY)
            {
                if (float.Parse(ability.data["end_time"]) > GameManager.Instance.currTime)
                {
                    return;
                }
                
                float newLocX = float.Parse(ability.data["loc_x"]);
                float newLocZ = float.Parse(ability.data["loc_z"]);
                Vector3 newLoc = new Vector3(newLocX, Constants.AIRUNIT_POSY, newLocZ);
                // this.gameObject.SetActive(true);
                this.transform.localPosition = newLoc;

                if (PhotonNetwork.IsMasterClient)
                {
                    CastAbility(ability);
                    ((Unit)this).AdminMove(newLoc);

                    /*
                    // TODO: Change this to specific function to update location
                    APIHelper.Instance.UpdateUnit(PhotonNetwork.CurrentRoom.Name, newLocX, newLocZ, name, ((Unit)this).id, Integrity, team, 0, 0,
                        (successString) =>
                        {
                            Debug.Log(successString);
                        },
                        (failureString) =>
                        {
                            Debug.LogError(failureString);
                        });
                    */
                }
                castingAbilities.RemoveAt(0);
            }
        }
    }

    public void SortAbilityList()
    {
        if (castingAbilities == null || castingAbilities.Count == 0)
        {
            return;
        }

        castingAbilities = castingAbilities.OrderBy(GetEndCastTime).ToList();
    }

    /// <summary>
    /// Get timestamp when given ability finishes casting
    /// </summary>
    /// <param name="ability"></param>
    /// <returns></returns>
    float GetEndCastTime(ActiveAbilityData ability)
    {
        float castTime = GameDataManager.Instance.allAbilityData[ability.ability_name].castTime;

        if (castTime > 0)
        {
            return ability.created_at + castTime;
        }

        if (ability.data.ContainsKey(Constants.LAND_TARGET_NAME_KEY))
        {
            string land_target_id = ability.data[Constants.LAND_TARGET_NAME_KEY];
            bool isBuilding = bool.Parse(ability.data["target_is_building"]);
            var airUnit = this as AirUnit; // only air unit can land
            Vector3 targetPosition;

            if (!isBuilding)
            {
                // air unit
                Unit landee = UnitManager.Instance.allUnits[land_target_id];
                targetPosition = landee.transform.localPosition;
            }
            else
            {
                Building landee = UnitManager.Instance.allBuildings[land_target_id];
                targetPosition = landee.LocalPositionRelativeToPlane;
            }

            return GameManager.Instance.currTime + Vector3.Distance(transform.localPosition, targetPosition) / airUnit.speed;
        }
        else if (ability.data.ContainsKey(Constants.REDEPLOY_NAME_KEY))
        {
            return float.Parse(ability.data["end_time"]);
        }

        return -1;
    }

    /// <summary>
    /// Activate ability effects (after cast time or condition)
    /// </summary>
    /// <param name="ability"></param>
    protected void CastAbility(ActiveAbilityData ability)
    {
        Debug.Log("cast ability");
        switch (ability.ability_name)
        {
            case Constants.REPAIR_RUNWAY_KEY:
                if (this is Building)
                {
                    var building = this as Building;
                    Building runway = building.Group.GetBuildingByName(ability.data["runway_name"]);
                    if (building.Integrity > 0)
                    {
                        runway.Restore(newIntegrity: 1);
                    }
                }
                break;
            case Constants.REQUEST_FUEL_KEY:
                if (this is FuelDepot)
                {
                    var fuelDepot = this as FuelDepot;
                    int value = int.Parse(ability.data["value"]);
                    fuelDepot.AddFuel(value); // even if depot is dead, just add
                }
                break;
            case Constants.RETURN_FUEL_KEY:
                if (this is FuelDepot)
                {
                    var fuelDepot = this as FuelDepot;
                    int value = int.Parse(ability.data["value"]);
                    hubDepot.AddFuel(value);
                }
                break;
            case Constants.REQUEST_AMMO_KEY:
                if (this is AmmoDepot)
                {
                    var ammoDepot = this as AmmoDepot;
                    string ammoType = ability.data["ammo_type"];
                    int value = int.Parse(ability.data["value"]);
                    ammoDepot.AddAmmo(ammoType, value); // even if depot is dead, just add
                }
                break;
            case Constants.RETURN_AMMO_KEY:
                if (this is AmmoDepot)
                {
                    var ammoDepot = this as AmmoDepot;
                    string ammoType = ability.data["ammo_type"];
                    int value = int.Parse(ability.data["value"]);
                    hubDepot.AddAmmo(ammoType, value);
                }
                break;
            case Constants.LAND_UNIT_KEY:
                // handled in fixed update
                break;
            case Constants.LAUNCH_UNIT_KEY:
                string containerName = ability.data["container_name"];
                bool containerIsBuilding = bool.Parse(ability.data["container_is_building"]);
                string unit_id = ability.data["unit_id"];
                ContainedUnitData unitToLaunch;

                if (containerIsBuilding)
                {
                    Building containerBuilding = UnitManager.Instance.allBuildings[containerName];
                    unitToLaunch = containerBuilding.containedUnits.Find(x => x.unit_id == unit_id);
                    Building runwayForLaunch = containerBuilding.Group.GetClosestAvailableRunway(containerBuilding.LocalPositionRelativeToPlane);

                    if (runwayForLaunch != null && unitToLaunch != null)
                    {
                        UnitManager.Instance.LaunchUnit(unitToLaunch, runwayForLaunch);
                        containerBuilding.LaunchUnit(unit_id, GameManager.Instance.currTime);
                    }
                }
                else
                {
                    // Unit containerUnit = UnitManager.Instance.allUnits[containerName];
                    Unit containerUnit = this as Unit;
                    unitToLaunch = containerUnit.containedUnits.Find(x => x.unit_id == unit_id);
                    UnitManager.Instance.LaunchUnit(unitToLaunch, null);
                    containerUnit.LaunchUnit(unit_id, GameManager.Instance.currTime);
                }

                break;
            case Constants.REDEPLOY_NAME_KEY:
                // handled in fixed update
                break;
            case Constants.RELOAD_NAME_KEY:
                ((RadarUnit)this).Reload();
                break;
            default:
                break;
        }

        APIHelper.Instance.RemoveCastAbility(PhotonNetwork.CurrentRoom.Name, name, ability.ability_name, ability.created_at, this is Building ? true : false,
            (successString) =>
            {
                Debug.Log("Remove cast ability success");
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    /// <summary>
    /// Start casting ability (need to wait for cast time for ability to take effect)
    /// </summary>
    /// <param name="abilityName"></param>
    /// <param name="startTime"></param>
    /// <param name="parameters"></param>
    public void StartCastAbility(string abilityName, float startTime, Dictionary<string, string> parameters)
    {
        // for now don't allow abilities of the same name to be active at the same time
        if (abilityName != Constants.REQUEST_AMMO_KEY && abilityName != Constants.RETURN_AMMO_KEY && abilityName != Constants.LAUNCH_UNIT_KEY &&
            castingAbilities.Find(x => x.ability_name == abilityName) != null)
        {
            return;
        }

        float truncatedTime = float.Parse(startTime.ToString("0.00"));

        APIHelper.Instance.StartCastAbility(PhotonNetwork.CurrentRoom.Name, name, abilityName, truncatedTime, parameters, this is Building,
            (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
        pv.RPC("StartCastAbilityRPC", RpcTarget.All, abilityName, truncatedTime, JsonConvert.SerializeObject(parameters));
    }

    [PunRPC]
    public virtual void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        Debug.Log("start cast ability RPC");
        ActiveAbilityData newAbility = new ActiveAbilityData();
        newAbility.ability_name = name;
        newAbility.created_at = startTime;
        newAbility.data = JsonConvert.DeserializeObject<Dictionary<string, string>>(parameters);

        if (newAbility.ability_name == Constants.REDEPLOY_NAME_KEY)
        {
            // this.gameObject.SetActive(false);
            this.transform.localPosition = new Vector3(99999, 99999, 99999);
        }

        castingAbilities.Add(newAbility);
        SortAbilityList();
    }


    /// <summary>
    /// Called when munition hits interactable
    /// </summary>
    public virtual void TakeDamage(int dmg, float time)
    {
        if (integrity > 0) //if already at HP 0, do nothing (building)
        {
            Integrity -= dmg;
            pv.RPC("TakeDamageRPC", RpcTarget.Others, dmg, time);

            if (hitEffect != null)
            {
                hitEffect.Clear(true);
                hitEffect.Play(true);
            }
        }

        Debug.Log("Hit by munition, take damage. remaining HP:" + (this.integrity));
    }

    /// <summary>
    /// Visual change to the unit when it is selected
    /// </summary>
    public void OnSelected()
    {
        Debug.Log("Interactable: OnSelected");
        // meshRenderer.material = selectedMat;
        selectedBox?.SetActive(true);
        // unitRenderer.color = selectedColor;

        Building asBd = this as Building;
        if (asBd && asBd.display)
        {
            asBd.display.overlayImageField.enabled = true;
        }
    }

    /// <summary>
    /// Visual change to the unit when it is deselected
    /// </summary>
    public void OnDeselected()
    {
        // meshRenderer.material = defaultMat;
        // unitRenderer.color = defaultColor;
        selectedBox?.SetActive(false);

        Building asBd = this as Building;
        if (asBd && asBd.display)
        {
            asBd.display.overlayImageField.enabled = false;
        }

    }

    /// <summary>
    /// Called when munition hits interactable
    /// </summary>
    public virtual void TakeDamageRPC(int dmg, float time)
    {
        Integrity -= dmg;

        Debug.Log("Hit by munition, take damage");

        if (hitEffect != null)
        {
            hitEffect.Clear(true);
            hitEffect.Play(true);
        }
    }

    public void IsStormed(bool stormed)
    {
        isStormed = stormed;
    }


    /// <summary>
    /// Called when munition hits interactable
    /// </summary>
    public virtual void MissHit()
    {

    }

    [PunRPC]
    public virtual void MissHitRPC()
    {

    }

    /// <summary>
    /// Called when CM is deployed
    /// </summary>
    protected void UseCMRPC(string cmName)
    {
        Debug.Log("UseCMRPC");
        munitionUsage.TryGetValue(cmName, out var num);
        munitionUsage[cmName] = num + 1;
        AirAttackManager.Instance.RefreshDisplay();

        if (flareEffect != null)
        {
            flareEffect.Clear(true);
            flareEffect.Play(true);
        }
    }

    public virtual void IsIdentified(bool identified)
    {
        // should not be able to detect own team units
        if (team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            return;
        }

        isIdentified = identified;
    }

    /// <summary>
    /// Store unit in this interactable
    /// </summary>
    /// <param name="unit"></param>
    /// <param name="landTime"></param>
    /// <returns></returns>
    public ContainedUnitData StoreUnit(AirUnit unit, float landTime)
    {
        Debug.Log("Store unit " + unit.name);
        ContainedUnitData newUnitData = new ContainedUnitData();
        newUnitData.unit_id = unit.name;
        newUnitData.unit_type = unit.id;
        newUnitData.fuel = unit.currentFuel;
        newUnitData.refuel_at = landTime;
        newUnitData.ammoUsage = unit.munitionUsage == null ? new Dictionary<string, int>() : unit.munitionUsage;
        newUnitData.container_id = this.name;


        if (this is Building)
        {
            if (((Building)this).Group.fuelDepot.currentFuelValue <= 0)
            {
                newUnitData.refuel_at = -1;
            }

            ((Building)this).Group.fuelDepot.AddFuellingUnit(newUnitData, landTime);
            newUnitData.container_is_building = true;


            // CHAFF and flares are automatically restored (for free) upon landing
            foreach (string ammoName in newUnitData.ammoUsage.Keys.ToList())
            {
                if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY)
                {
                    newUnitData.ammoUsage.Remove(ammoName);
                }
            }
        }
        else
        {
            AirUnit asAirUnit = this as AirUnit;
            asAirUnit.UpdateFuel(asAirUnit.currentFuel, landTime);
            newUnitData.container_is_building = false;

            if (asAirUnit.UnitCommanderItem != null && asAirUnit.UnitCommanderItem.gameObject.activeInHierarchy)
            {
                asAirUnit.UnitCommanderItem.RefreshTransportStatus();
            }
        }

        containedUnits.Add(newUnitData);

        return newUnitData;
    }

    /// <summary>
    /// Launch unit from this interactable (only removes unit from contained_units list, spawn is done elsewhere)
    /// </summary>
    /// <param name="unit_id"></param>
    /// <param name="launchTime"></param>
    public void LaunchUnit(string unit_id, float launchTime)
    {
        Debug.Log("launch unit");
        pv.RPC("LaunchUnitRPC", RpcTarget.All, unit_id, launchTime);

        APIHelper.Instance.LaunchUnit(PhotonNetwork.CurrentRoom.Name, name, this is Building, unit_id,
            (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    [PunRPC]
    public virtual void LaunchUnitRPC(string unit_id, float launchTime)
    {
        int index = containedUnits.FindIndex(x => x.unit_id == unit_id);
        containedUnits.RemoveAt(index);
        AirAttackManager.Instance.RefreshAircraftShelterMenu();
        AirAttackManager.Instance.RefreshFuelTransportMenu();

        if (this is Building)
        {
            ((Building)this).Group.fuelDepot.RemoveFuellingUnit(unit_id, launchTime);
        }
        else
        {
            AirUnit asAirUnit = this as AirUnit;
            asAirUnit.UpdateFuel(asAirUnit.currentFuel, launchTime);
        }

    }
}

[System.Serializable]
public enum Elevation
{
    LANDED = 0, // only for air units
    LOW = 1, // for air unit, refers to between ground and mountain; for building, refers to below mountain
    HIGH = 2 // for air unit, refers to above mountain; for building, refers to on mountain
}
