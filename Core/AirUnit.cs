using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AirUnit : Unit
{
    public List<MovementCommand> movementQueue = new List<MovementCommand>();
    public MovementCommand prevMovement;
    bool hasPrevMovement = false;
    public Interactable container; //if its landed

    public float speed { get => isAfterburnerOn ? 1.5f * ((AirUnitData)Data).speed / Constants.NM_PER_UNIT : ((AirUnitData)Data).speed / Constants.NM_PER_UNIT; }
    // public float currentFuel { get => prevFuelValue - (GameManager.Instance.currTime - prevFuelTime); }
    public float currentFuel;
    public float prevFuelValue = 0;
    public float prevFuelTime = 0;
    UnitCommanderItem unitCommanderItem; //reference to the commander item in the grid view

    public UnitCommanderItem UnitCommanderItem { get => unitCommanderItem; set => unitCommanderItem = value; }

    public bool isAfterburnerOn { get; protected set; } = false;
    public bool isAirRefuelingMode { get; protected set; } = false;

    protected override void Start()
    {
        base.Start();

        /*
        //Debug.Log($"AirUnit.Start of air {Data.name} {name}, local pos:{transform.localPosition} ");
        if (GameDataManager.Instance.unitDict.ContainsKey(name)) 
        { 
            // currentFuel = GameDataManager.Instance.unitDict[name].fuel;
            if (GameDataManager.Instance.unitDict[name].movementQueue != null)
            {
                movementQueue = new List<MovementCommand>(GameDataManager.Instance.unitDict[name].movementQueue);
            }
        }
        else if (Data != null)
        {
            // currentFuel = (int)Mathf.Round(((AirUnitData)Data).maxFuel * Constants.INIT_FUEL_PROPORTION);
        }

        //turn off radar indicator and become invisible if enemy
        if (!GameManager.Instance.isAdmin)
        {
            if (team != GameDataManager.Instance.GetLocalPlayerTeam())
            {
                // radar.gameObject.SetActive(false);
                // waypointRenderer.gameObject.SetActive(false);
                // BecomeVisible(false);
            }
        }
        //transform.localPosition = new Vector3(transform.position.x, 0, transform.position.z);
        */
    }

    protected override void FixedUpdate()
    {
        float currTime = GameManager.Instance.currTime;

        while (movementQueue.Count > 0)
        {
            MovementCommand command = movementQueue[0];
            if (GameManager.Instance.currTime >= command.reach_when)
            {
                transform.localPosition = new Vector3(command.target_x, Constants.AIRUNIT_POSY, command.target_z);
                transform.localEulerAngles = new Vector3(0, -Mathf.Atan2(command.target_z - command.from_z, command.target_x - command.from_x) * 180f / Mathf.PI + 90f);
                prevMovement = command;
                hasPrevMovement = true;
                movementQueue.RemoveAt(0);
            }
            else
            {
                //Debug.Log(JsonConvert.SerializeObject(command));
                if (command.reach_when - command.from_when <= 0)
                {
                    return;
                }
                Vector3 destination = new Vector3(command.target_x, Constants.AIRUNIT_POSY, command.target_z);
                Vector3 prevPos = new Vector3(command.from_x, Constants.AIRUNIT_POSY, command.from_z);
                transform.localPosition = prevPos + (destination - prevPos) * (GameManager.Instance.currTime - command.from_when) / (command.reach_when - command.from_when);
                transform.localEulerAngles = new Vector3(0, -Mathf.Atan2(command.target_z - command.from_z, command.target_x - command.from_x) * 180f / Mathf.PI + 90f);
                break;
            }

        }

        // update waypoint visual
        if (GameManager.Instance.isAdmin || team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            WaypointManager.Instance.UpdateWaypoints(this);
        }

        // easier to check
        currentFuel = prevFuelValue - (isAfterburnerOn ? 2.5f * (GameManager.Instance.currTime - prevFuelTime) : (GameManager.Instance.currTime - prevFuelTime))
                        - ((isAirRefuelingMode && containedUnits.Count > 0 && containedUnits[0].refuel_at != -1) ? Constants.AIR_REFUEL_RATE * (GameManager.Instance.currTime - prevFuelTime) : 0);

        // check fuel
        if (currentFuel <= 0 && GameDataManager.Instance.gameData.speed != 0)
        {
            Integrity = 0;
        }

        // is is air refuelling and there is one contained unit, check if contained unit is full
        if (isAirRefuelingMode && containedUnits.Count > 0)
        {
            ContainedUnitData containedUnitData = containedUnits[0];
            float maxFuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel;

            // ignore those that are -1 as they are not fuelling
            if (containedUnitData.refuel_at != -1)
            {
                if (containedUnitData.fuel + (currTime - containedUnitData.refuel_at) * Constants.AIR_REFUEL_RATE >= maxFuel)
                {
                    containedUnitData.fuel = maxFuel;
                    containedUnitData.refuel_at = -1;

                    UpdateFuel(currentFuel, currTime);

                    if (PhotonNetwork.IsMasterClient)
                    {
                        APIHelper.Instance.EditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, name, false, containedUnitData.unit_id, maxFuel, -1,
                            (successString) =>
                            {
                                Debug.Log("AirUnit::FixedUpdate::EditContainedUnitFuel - " + successString);
                            },
                            (failureString) =>
                            {
                                Debug.LogError("AirUnit::FixedUpdate::EditContainedUnitFuel - " + failureString);
                            });
                    }
                }
            }
        }


        if (UnitCommanderItem != null && UnitCommanderItem.gameObject.activeInHierarchy)
        {
            unitCommanderItem.RefreshFuelDisplay();
            unitCommanderItem.RefreshStatusText();
        }
        base.FixedUpdate();
    }

    /*
    protected override void EvaluateSelfDestruction()
    {
        base.EvaluateSelfDestruction();
    }
    */

    protected override void OnDestroy()
    {
        base.OnDestroy();

        movementQueue.Clear();
        WaypointManager.Instance.UpdateWaypoints(this);

    }

    public override void InitializeData(bool isNewUnit = false, bool isLoadGame = false)
    {
        base.InitializeData(isNewUnit, isLoadGame);

        if (GameDataManager.Instance.unitDict != null && GameDataManager.Instance.unitDict.ContainsKey(name))
        {
            UnitData ud = GameDataManager.Instance.unitDict[name];
            prevFuelValue = ud.fuel;
            prevFuelTime = ud.fuel_ts;
            if (ud.movementQueue != null)
            {
                movementQueue = new List<MovementCommand>(ud.movementQueue);
            }
            isAfterburnerOn = ud.is_afterburner_on;
            isAirRefuelingMode = ud.isAirRefuelingMode;
        }

    }

    /// <summary>
    /// Recalculate movement commands when afterburner is toggled
    /// </summary>
    /// <param name="toggleTime"></param>
    void RecalcMovementCommands(float toggleTime)
    {
        if (movementQueue.Count == 0)
        {
            return;
        }

        List<MovementCommand> newMovementQueue = new List<MovementCommand>();
        foreach (MovementCommand command in movementQueue)
        {
            // ignore those that should have passed already
            if (GameManager.Instance.currTime >= command.reach_when)
            {
                continue;
            }


            if (newMovementQueue.Count == 0)
            {
                // this is the first new command - we are currently in the middle of it
                Vector3 startLoc = transform.localPosition;
                Vector3 endLoc = new Vector3(command.target_x, Constants.AIRUNIT_POSY, command.target_z);
                float startTime = toggleTime;
                float arriveTime = startTime + (Vector3.Distance(endLoc, startLoc) / speed) * 3600;
                MovementCommand newCommand = new MovementCommand(startLoc.x, startLoc.z, command.target_x, command.target_z, startTime, arriveTime);
                newMovementQueue.Add(newCommand);
            }
            else
            {
                Vector3 startLoc = new Vector3(command.from_x, Constants.AIRUNIT_POSY, command.from_z);
                Vector3 endLoc = new Vector3(command.target_x, Constants.AIRUNIT_POSY, command.target_z);
                float startTime = newMovementQueue[newMovementQueue.Count - 1].reach_when;
                float arriveTime = startTime +( Vector3.Distance(endLoc, startLoc) / speed) * 3600;
                MovementCommand newCommand = new MovementCommand(command.from_x, command.from_z, command.target_x, command.target_z, startTime, arriveTime);
                newMovementQueue.Add(newCommand);
            }
        }

        movementQueue.Clear();
        movementQueue = newMovementQueue;
    }

    /// <summary>
    /// Calculates the movement command to get to the new destination, then calls <see cref="AddMovementCommandRPC(float, float, float, float, float, float, bool)"/>
    /// </summary>
    /// <param name="newDest"></param>
    /// <param name="isQueue"></param>
    public void AddDestination(Vector3 newDest, bool isQueue)
    {
        // cannot move in air refueling mode
        if (isAirRefuelingMode)
        {
            Debug.Log("is air refueling mode");
            return;
        }

        // Remove casts from DB (casts will be removed locally in AddMovementCommandRPC)
        foreach (ActiveAbilityData ability in castingAbilities)
        {
            APIHelper.Instance.RemoveCastAbility(PhotonNetwork.CurrentRoom.Name, name, ability.ability_name, ability.created_at, false);
        }

        // cap at 5 waypoints
        if (isQueue && movementQueue.Count > 4)
        {
            // do nothing
        }
        else if (isQueue && movementQueue.Count > 0)
        {
            Vector3 startDestination = new Vector3(movementQueue[movementQueue.Count - 1].target_x, Constants.AIRUNIT_POSY, movementQueue[movementQueue.Count - 1].target_z);
            float startTime = movementQueue[movementQueue.Count - 1].reach_when;
            float arriveTime = startTime + Vector3.Distance(newDest, startDestination) / speed;

            MovementCommand command = new MovementCommand(startDestination.x, startDestination.z, newDest.x, newDest.z, startTime, arriveTime);
            pv.RPC("AddMovementCommandRPC", RpcTarget.All, command.from_x, command.from_z, command.target_x, command.target_z, command.from_when, command.reach_when, isQueue);

            APIHelper.Instance.AddMovementToUnit(PhotonNetwork.CurrentRoom.Name, name, command, false, (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
        }
        else
        {
            float arriveTime = GameManager.Instance.currTime + (Vector3.Distance(newDest, transform.localPosition) / speed) * 3600;
            // Debug.Log("Distance is " + Vector3.Distance(newDest, transform.localPosition) + ", speed is " + speed + ", time taken is " + (Vector3.Distance(newDest, transform.localPosition) / speed) * 3600);
            MovementCommand command = new MovementCommand(transform.localPosition.x, transform.localPosition.z, newDest.x, newDest.z, GameManager.Instance.currTime, arriveTime);
            pv.RPC("AddMovementCommandRPC", RpcTarget.All, command.from_x, command.from_z, command.target_x, command.target_z, command.from_when, command.reach_when, isQueue);

            APIHelper.Instance.AddMovementToUnit(PhotonNetwork.CurrentRoom.Name, name, command, true, (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
        }
    }

    public JObject ToSerializedJObject()
    {
        JObject copy = new JObject();
        copy.Add(new JProperty("id", name));
        copy.Add(new JProperty("team", team));
        copy.Add(new JProperty("unit_type", Data.name));
        copy.Add(new JProperty("pos_x", transform.localPosition.x.ToString("0.00")));
        copy.Add(new JProperty("pos_z", transform.localPosition.z.ToString("0.00")));
        copy.Add(new JProperty("elevation", elevation));
        copy.Add(new JProperty("integrity", Integrity));
        copy.Add(new JProperty("fuel", prevFuelValue.ToString("0.00")));
        copy.Add(new JProperty("fuel_ts", prevFuelTime.ToString("0.00")));
        copy.Add(new JProperty("isAirRefuelingMode", isAirRefuelingMode));
        copy.Add(new JProperty("is_afterburner_on", isAfterburnerOn));
        copy.Add(new JProperty("is_radar_on", isRadarOn));
        if (movementQueue != null && movementQueue.Count>0)
        {
            copy.Add(new JProperty("movementQueue", JsonConvert.SerializeObject(movementQueue)));
        }
        else if (movementQueue != null && movementQueue.Count == 0 && hasPrevMovement)
        {
            List<MovementCommand> prevMovementList = new List<MovementCommand>();
            prevMovementList.Add(prevMovement);
            copy.Add(new JProperty("movementQueue", JsonConvert.SerializeObject(prevMovementList)));
        }
        if (munitionUsage != null && munitionUsage.Count > 0) 
        { 
            copy.Add(new JProperty("munitionUsage", JsonConvert.SerializeObject(munitionUsage)));
        }
        if (castingAbilities != null && castingAbilities.Count > 0) 
        { 
            copy.Add(new JProperty("castingAbilities", JsonConvert.SerializeObject(castingAbilities)));
        }
        if (containedUnits != null && containedUnits.Count > 0)
        {
            copy.Add(new JProperty("containedUnits", JsonConvert.SerializeObject(containedUnits)));
            /*
            JArray containedUnitsArray = new JArray();
            
            foreach (ContainedUnitData containedUnitData in containedUnits)
            {
                JToken containedUnitToken = JToken.FromObject(containedUnitData);
                Debug.Log(containedUnitData.unit_id);
                foreach (string key in containedUnitData.ammoDict.Keys)
                {
                    Debug.Log(key + ": " + containedUnitData.ammoDict[key]);
                }
            }
            */
        }
        // Debug.Log($"{name} pos_x:{transform.localPosition.x} pos_z:{transform.localPosition.z}");
        return copy;
    }

    /// <summary>
    /// the RPC version of <see cref="AddMovementCommand(Vector3, float, Vector3, float)"/>
    /// </summary>
    /// <param name="toPos"></param>
    /// <param name="toAt"></param>
    /// <param name="fromPos"></param>
    /// <param name="fromAt"></param>
    [PunRPC]
    void AddMovementCommandRPC(float from_x, float from_z, float target_x, float target_z, float from_when, float reach_when, bool isQueue)
    {
        castingAbilities.Clear();

        MovementCommand command = new MovementCommand(from_x, from_z, target_x, target_z, from_when, reach_when);

        if (float.IsNaN(from_x) || float.IsNaN(from_z) || float.IsNaN(target_x) || float.IsNaN(target_z))
        {
            return;
        }

        if (float.IsInfinity(from_x) || float.IsInfinity(from_z) || float.IsInfinity(target_x) || float.IsInfinity(target_z))
        {
            return;
        }

        if (!isQueue)
        {
            movementQueue.Clear();
        }

        movementQueue.Add(command);
    }


    public void Land(string targetName, bool isBuilding, float landTime)
    {
        pv.RPC("LandRPC", RpcTarget.All, targetName, isBuilding, landTime);
    }

    /// <summary>
    /// lands this Airunit in an interactable. Calls <see cref="LandRPC(Interactable)"/>
    /// </summary>
    /// <param name="target"></param>
    [PunRPC]
    public void LandRPC(string targetName, bool isBuilding, float landTime)
    {
        Debug.Log("Land RPC");
        movementQueue.Clear();
        WaypointManager.Instance.UpdateWaypoints(this);
        ContainedUnitData unitData = isBuilding? UnitManager.Instance.allBuildings[targetName].StoreUnit(this, landTime) : 
                                        UnitManager.Instance.allUnits[targetName].StoreUnit(this, landTime);

        //Update backend
        if (PhotonNetwork.IsMasterClient)
        {
            APIHelper.Instance.LandUnit(PhotonNetwork.CurrentRoom.Name, targetName, isBuilding, unitData,
                (successString) =>
                {
                    Debug.Log(successString);
                },
                (failureString)=>
                {
                    Debug.LogError(failureString);
                });
        }

        Destroy(this.gameObject);
    }

    /// <summary>
    /// turn on radar. pseudo-inherited method
    /// </summary>
    public void TurnOnRadar()
    {
        //TODO check viability
        radar.TurnOnRadar();
    }
    /// <summary>
    /// turn off radar. pseudo-inherited method
    /// </summary>
    public void TurnOffRadar()
    {
        //TODO check viability
        radar.TurnOffRadar();
    }

    /// <summary>
    /// toggle radar. pseudo-inherited method
    /// </summary>
    public override void ToggleRadar()
    {
        base.ToggleRadar();
        //TODO check viability
        // radar.ToggleRadar();
    }

    [PunRPC]
    protected override void ToggleRadarRPC(bool isOn)
    {
        base.ToggleRadarRPC(isOn);
    }

    /// <summary>
    /// toggle elevation between LOW and HIGH
    /// </summary>
    public void ToggleElevation()
    {
        if (elevation == Elevation.LOW)
        {
            elevation = Elevation.HIGH;
        }
        else if (elevation == Elevation.HIGH)
        {
            elevation = Elevation.LOW;
        }
        APIHelper.Instance.UpdateAirunitElevation(PhotonNetwork.CurrentRoom.Name, name, elevation);
        pv.RPC("ToggleElevationRPC", RpcTarget.Others, (int)elevation);
    }

    [PunRPC]
    public void ToggleElevationRPC(int newElevation)
    {
        elevation = (Elevation)newElevation;
    }

    public void ToggleAfterburner()
    {
        if (Time.timeScale == 0)
        {
            return;
        }

        float toggleTime = GameManager.Instance.currTime;

        isAfterburnerOn = !isAfterburnerOn;
        //AirAttackManager.Instance.SetAfterburnerText(isAfterburnerOn);
        RecalcMovementCommands(toggleTime);
        pv.RPC("ToggleAfterburnerRPC", RpcTarget.Others, isAfterburnerOn, toggleTime, currentFuel);

        UpdateFuel(currentFuel, toggleTime);
        APIHelper.Instance.ToggleAfterburner(PhotonNetwork.CurrentRoom.Name, name, isAfterburnerOn, movementQueue);
    }

    [PunRPC]
    protected void ToggleAfterburnerRPC(bool isOn, float toggleTime, float fuelValue)
    {
        isAfterburnerOn = isOn;
        RecalcMovementCommands(toggleTime);
        UpdateFuel(currentFuel, toggleTime);
        SortAbilityList(); // need to resort ability list because it might be faster/slower to reach any targets
    }

    #region Air Refueling
    public void ToggleAirRefuelingMode()
    {
        if (Time.timeScale == 0)
        {
            return;
        }

        float toggleTime = GameManager.Instance.currTime;
        isAirRefuelingMode = !isAirRefuelingMode;
        movementQueue.Clear();

        pv.RPC("ToggleAirRefuelingModeRPC", RpcTarget.Others, isAirRefuelingMode, toggleTime, currentFuel);

        // if exiting from air refuelling mode, launch contained unit
        if (isAirRefuelingMode == false && containedUnits.Count > 0)
        {
            LaunchUnitFromFuelTransport(toggleTime);
        }

        // Add movement command to db for staying in place
        Vector3 currPosition = transform.localPosition;
        MovementCommand movementCommand = new MovementCommand(currPosition.x, currPosition.z, currPosition.x, currPosition.z, toggleTime, toggleTime);
        prevMovement = movementCommand;
        APIHelper.Instance.AddMovementToUnit(PhotonNetwork.CurrentRoom.Name, name, movementCommand, true);

        APIHelper.Instance.SetAirRefuelingMode(PhotonNetwork.CurrentRoom.Name, name, isAirRefuelingMode);
    }

    [PunRPC]
    void ToggleAirRefuelingModeRPC(bool isOn, float toggleTime, float fuelValue)
    {
        isAirRefuelingMode = isOn;
        isAfterburnerOn = false;
        movementQueue.Clear();
        UpdateFuel(fuelValue, toggleTime);
        if (UnitCommanderItem != null && UnitCommanderItem.gameObject.activeInHierarchy)
        {
            UnitCommanderItem.RefreshTransportStatus();
        }
    }

    public void UpdateFuel(float newFuelValue, float time)
    {
        prevFuelValue = newFuelValue;
        prevFuelTime = time;

        if (PhotonNetwork.IsMasterClient)
        {
            APIHelper.Instance.UpdateUnitFuel(PhotonNetwork.CurrentRoom.Name, name, newFuelValue, time);
        }
    }

    protected void LaunchUnitFromFuelTransport(float launchTime)
    {
        pv.RPC("LaunchUnitFromFuelTransportRPC", RpcTarget.All, launchTime);
    }

    [PunRPC]
    protected void LaunchUnitFromFuelTransportRPC(float launchTime)
    {
        if (containedUnits.Count < 1)
        {
            return;
        }

        ContainedUnitData containedUnitData = containedUnits[0];
        if (containedUnitData.refuel_at != -1)
        {
            containedUnitData.fuel = containedUnitData.fuel + (launchTime - containedUnitData.refuel_at) * Constants.AIR_REFUEL_RATE;
            containedUnitData.refuel_at = -1;
        }

        if (PhotonNetwork.IsMasterClient)
        {
            UnitManager.Instance.LaunchUnit(containedUnitData, null);
            LaunchUnit(containedUnitData.unit_id, launchTime);
        }

        UpdateFuel(currentFuel, launchTime);
        if (UnitCommanderItem != null && UnitCommanderItem.gameObject.activeInHierarchy)
        {
            UnitCommanderItem.RefreshTransportStatus();
        }
    }

    public void SetUnitLaunch(float launchTime)
    {
        pv.RPC("SetUnitLaunchRPC", RpcTarget.All, launchTime);
    }

    [PunRPC]
    void SetUnitLaunchRPC(float launchTime)
    {
        Debug.Log("set unit launch RPC");
        UpdateFuel(currentFuel, launchTime);

        ContainedUnitData unit = containedUnits[0];
        if (unit.refuel_at != -1)
        {
            unit.fuel = unit.fuel + (launchTime - unit.refuel_at) * Constants.AIR_REFUEL_RATE;
            unit.refuel_at = -1;
            Debug.Log("Launching unit with fuel " + unit.fuel);

            if (PhotonNetwork.IsMasterClient)
            {
                APIHelper.Instance.EditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, unit.container_id, true, unit.unit_id, unit.fuel, unit.refuel_at,
                    (successString) =>
                    {
                        Debug.Log("AirUnit::SetUnitLaunchRPC  - " + successString);
                    },
                    (failureString) =>
                    {
                        Debug.LogError("AirUnit::SetUnitLaunchRPC - " + failureString);
                    });
            }
        }

        // if unit refuel_at is -1 the fuel value should already be updated locally and in db
    }

    #endregion

    /// <summary>
    /// RPC version of <see cref="FireAt(Unit)"/>. subtract the munition from attacker
    /// </summary>
    /// <param name="otherUnitName"></param>
    /// <param name="munitionName"></param>
    [PunRPC]
    new void FireAtRPC(string otherUnitName, string munitionName)
    {
        base.FireAtRPC(otherUnitName, munitionName);
    }

    /// <summary>
    /// Called when munition hits unit
    /// </summary>
    [PunRPC]
    public new void TakeDamageRPC(int dmg, float time)
    {
        base.TakeDamageRPC(dmg, time);
    }

    /// <summary>
    /// Called when munition misses unit
    /// </summary>
    [PunRPC]
    public new void MissHitRPC()
    {
        base.MissHitRPC();
    }

    /// <summary>
    /// Called when CM is deployed
    /// </summary>
    [PunRPC]
    public new void UseCMRPC(string cmName)
    {
        base.UseCMRPC(cmName);
    }

    [PunRPC]
    protected override void AdminMoveRPC(Vector3 newLoc)
    {
        movementQueue.Clear();
        base.AdminMoveRPC(newLoc);
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    [PunRPC]
    public override void LaunchUnitRPC(string unit_id, float launchTime)
    {
        base.LaunchUnitRPC(unit_id, launchTime);
    }
}

public struct MovementCommand
{
    /// <summary>
    /// world position
    /// </summary>
    public float from_x;
    public float from_z;
    public float target_x;
    public float target_z;
    public float reach_when;
    public float from_when;
    public string landee_id; //id of the landing place, optional 

    public MovementCommand(float from_x, float from_z, float target_x, float target_z, float from_when, float reach_when, string landee_id="")
    {
        this.from_x = from_x;
        this.from_z = from_z;
        this.target_x = target_x;
        this.target_z = target_z;
        this.from_when = from_when;
        this.reach_when = reach_when;
        this.landee_id = landee_id;
    }
}
