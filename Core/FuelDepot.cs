using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Class for fuel depot type buildings
/// Contains a reference to all stored units even if they are at max fuel already (only removed when launched)
/// </summary>
public class FuelDepot : Building
{
    int fuelCapacity { get { return Constants.MAX_FUEL_CAPACITY; } }
    Action<float> cbValueChanged;

    [SerializeField]
    public float currentFuelValue { get => MiscData.fuel_value <= 0 ? 0 : MiscData.fuel_value - (GameManager.Instance.currTime - MiscData.fuel_ts) * fuelUsageRate; }
    public float fuelUsageRate { get { return fuellingUnitDict.Values.ToList().FindAll(x => x.refuel_at != -1).Count * Constants.LAND_REFUEL_RATE; } } // per second
    public float endFuelTime { get { return MiscData.fuel_ts + MiscData.fuel_value / fuelUsageRate; } }

    public float CurrentFuelValue;
    public float EndFuelTime;

    Dictionary<string, ContainedUnitData> fuellingUnitDict;


    protected override void Start()
    {
        base.Start();
        fuellingUnitDict = new Dictionary<string, ContainedUnitData>();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        float currTime = GameManager.Instance.currTime;

        if (MiscData != null && currTime >= endFuelTime)
        {
            Debug.Log("Check fuel depot");
            Dictionary<string, float> fuelMap = new Dictionary<string, float>();
            List<string> editedContainerList = new List<string>();

            // need to update fuel value of all contained unit data and set refuel_at to -1
            foreach (ContainedUnitData containedUnitData in fuellingUnitDict.Values)
            {
                containedUnitData.fuel = Mathf.Min(containedUnitData.fuel + (currTime - containedUnitData.refuel_at) * Constants.LAND_REFUEL_RATE, ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel);
                containedUnitData.refuel_at = -1;

                fuelMap.Add(containedUnitData.unit_id, containedUnitData.fuel);
                
                if (!editedContainerList.Contains(containedUnitData.container_id))
                {
                    editedContainerList.Add(containedUnitData.container_id);
                }
            }

            UpdateFuelDepot(currTime, 0);

            if (PhotonNetwork.IsMasterClient && editedContainerList.Count > 0)
            {
                APIHelper.Instance.BatchEditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, editedContainerList, -1, fuelMap,
                    (successString) =>
                    {
                        Debug.Log("SetFuel - " + successString);
                    },
                    (failureString) =>
                    {
                        Debug.LogError("SetFuel - " + failureString);
                    });
            }
        }

        foreach (ContainedUnitData containedUnitData in fuellingUnitDict.Values)
        {
            // ignore those that are -1 as they are not fuelling
            if (containedUnitData.refuel_at == -1)
            {
                continue;
            }

            float maxFuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel;

            // Debug.Log("Current fuel: " + (containedUnitData.fuel + (currTime - containedUnitData.refuel_at) * Constants.LAND_REFUEL_RATE) + ", max fuel: " + maxFuel);

            // if reach max fuel don't remove from fuelling dict, just set refuel_at to -1 to signify that they are not fuelling
            if (containedUnitData.fuel + (currTime - containedUnitData.refuel_at) * Constants.LAND_REFUEL_RATE >= maxFuel)
            {
                UpdateFuelDepot(currTime);

                containedUnitData.fuel = maxFuel;
                containedUnitData.refuel_at = -1;

                // update contained unit fuel data in db
                if (PhotonNetwork.IsMasterClient)
                {
                    APIHelper.Instance.EditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, containedUnitData.container_id, true, containedUnitData.unit_id, containedUnitData.fuel, containedUnitData.refuel_at,
                        (successString) =>
                        {
                            Debug.Log("Fuel Depot Fixed Update EditContainedUnitFuel - " + successString);
                        },
                        (failureString) =>
                        {
                            Debug.LogError("Fuel Depot Fixed Update EditContainedUnitFuel - " + failureString);
                        });
                }
            }
        }

        if (MiscData != null)
        {
            CurrentFuelValue = currentFuelValue;
            EndFuelTime = endFuelTime;
        }
    }

    public override void TakeDamage(int dmg, float time)
    {
        base.TakeDamage(dmg, time);

        if (Integrity == 0)
        {
            MiscData.fuel_value = 0;
            MiscData.fuel_ts = time;

            APIHelper.Instance.UpdateBuildingData(PhotonNetwork.CurrentRoom.Name, name, MiscData);
        }
    }

    [PunRPC]
    public override void TakeDamageRPC(int dmg, float time)
    {
        base.TakeDamageRPC(dmg, time);

        if (Integrity == 0)
        {
            MiscData.fuel_value = 0;
            MiscData.fuel_ts = time;
        }
    }

    /// <summary>
    /// Called before any change is made to the rate of fuel loss and when fuel value is directly modified
    /// </summary>
    /// <param name="time"></param>
    /// <param name="newFuelValue"></param>
    public void UpdateFuelDepot(float time, float newFuelValue = -1)
    {
        MiscData.fuel_value = newFuelValue == -1 ? MiscData.fuel_value - (time - MiscData.fuel_ts) * fuelUsageRate : newFuelValue;
        MiscData.fuel_ts = time;
        Debug.Log("Updated fuel depot, prev fuel value is now " + MiscData.fuel_value + " and prev fuel time is now " + MiscData.fuel_ts);

        if (PhotonNetwork.IsMasterClient)
        {
            APIHelper.Instance.UpdateBuildingData(PhotonNetwork.CurrentRoom.Name, name, MiscData,
                (successString) =>
                {
                    Debug.Log("Successfully set fuel!");
                },
                (failureString) =>
                {
                    Debug.LogError(failureString);
                });

        }
    }

    /// <summary>
    /// Add unit to be fuelled to depot (called during initialization and landing)
    /// </summary>
    /// <param name="unit"></param>
    /// <param name="time"></param>
    /// <param name="isInitialize"></param>
    public void AddFuellingUnit(ContainedUnitData unit, float time, bool isInitialize = false)
    {
        // if it is part of initialization then we just add unit to the dict
        if (!isInitialize)
        {
            UpdateFuelDepot(time);
            unit.refuel_at = currentFuelValue > 0 ? time : -1;
        }

        fuellingUnitDict.Add(unit.unit_id, unit);
    }

    /// <summary>
    /// Remove unit from depot (called during launch)
    /// </summary>
    /// <param name="unitName"></param>
    /// <param name="time"></param>
    public void RemoveFuellingUnit(string unitName, float time)
    {
        UpdateFuelDepot(time);
        // this should have been updated by SetUnitLaunch already
        // ContainedUnitData data = fuellingUnitDict[unitName];
        // data.fuel = data.fuel + (time - data.refuel_at) * Constants.LAND_REFUEL_RATE;
        // data.refuel_at = -1;
        fuellingUnitDict.Remove(unitName);
    }


    public override void Initialize(BuildingData data)
    {
        base.Initialize(data);
    }

    /// <summary>
    /// Enable or disable Edit Fuel Mode.
    /// </summary>
    /// <param name="isOn"></param>
    public void SetEditFuelMode(bool isOn)
    {
        selectedBox.SetActive(false);
        targetIndicator.gameObject.SetActive(isOn);
    }

    /// <summary>
    /// Add fuel to depot
    /// </summary>
    /// <param name="amount"></param>
    public void AddFuel(float amount)
    {
        SetFuel(currentFuelValue + amount);
    }

    /// <summary>
    /// Remove fuel from depot
    /// </summary>
    /// <param name="amount"></param>
    public void TakeFuel(float amount)
    {
        SetFuel(currentFuelValue - amount);
    }

    /// <summary>
    /// Set new value of fuel
    /// </summary>
    /// <param name="newAmount"></param>
    public void SetFuel(float newAmount, bool isAdminFunction = false)
    {
        float prevFuelValue = currentFuelValue;
        float currTime = GameManager.Instance.currTime;

        MiscData.fuel_value = Math.Min(newAmount, fuelCapacity);
        MiscData.fuel_ts = currTime;

        if (cbValueChanged != null)
        {
            cbValueChanged(MiscData.fuel_value);
        }

        pv.RPC("SetFuelRPC", RpcTarget.Others, newAmount, currTime);

        UpdateFuelDepot(currTime);

        Dictionary<string, float> fuelMap = new Dictionary<string, float>();
        List<string> editedContainerList = new List<string>();

        // need to update all contained unit data that is not completely filled up yet, if fuel value was previously <= 0
        if (prevFuelValue <= 0)
        {
            foreach (ContainedUnitData containedUnitData in fuellingUnitDict.Values)
            {
                // ignore all those that have max fuel already
                if (containedUnitData.fuel >= ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel)
                {
                    continue;
                }

                containedUnitData.refuel_at = currTime;
                fuelMap.Add(containedUnitData.unit_id, containedUnitData.fuel);
                if (!editedContainerList.Contains(containedUnitData.container_id))
                {
                    editedContainerList.Add(containedUnitData.container_id);
                }

            }

            APIHelper.Instance.BatchEditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, editedContainerList, currTime, fuelMap,
                (successString) =>
                {
                    Debug.Log("SetFuel - " + successString);
                },
                (failureString) =>
                {
                    Debug.LogError("SetFuel - " + failureString);
                });
        }


        if (GameManager.Instance.isAdmin && isAdminFunction)
        {
            GameUtils.ShowSuccessPopup($"New fuel amount set.");
        }
    }


    [PunRPC]
    void SetFuelRPC(float newAmount, float time)
    {
        Debug.Log("Set fuel RPC");
        float prevFuelValue = MiscData.fuel_value;

        MiscData.fuel_value = Math.Min(newAmount, fuelCapacity);
        MiscData.fuel_ts = time;

        if (cbValueChanged != null)
        {
            cbValueChanged(MiscData.fuel_value);
        }

        UpdateFuelDepot(time);

        // need to update all contained unit data that is not completely filled up yet, if fuel value was previously <= 0
        if (prevFuelValue <= 0)
        {
            foreach (ContainedUnitData containedUnitData in fuellingUnitDict.Values)
            {
                // ignore all those that have max fuel already
                if (containedUnitData.fuel >= ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel)
                {
                    continue;
                }

                containedUnitData.refuel_at = time;
            }
        }
    }

    public void SetUnitLaunch(string unitName, float launchTime)
    {
        pv.RPC("SetUnitLaunchRPC", RpcTarget.All, unitName, launchTime);
    }

    /// <summary>
    /// Prepare unit for launch i.e. update fuel and set refuel_at to -1
    /// </summary>
    /// <param name="unitName"></param>
    /// <param name="launchTime"></param>
    [PunRPC]
    void SetUnitLaunchRPC(string unitName, float launchTime)
    {
        Debug.Log("set unit launch RPC");
        UpdateFuelDepot(launchTime);

        ContainedUnitData unit = fuellingUnitDict[unitName];
        if (unit.refuel_at != -1)
        {
            unit.fuel = unit.fuel + (launchTime - unit.refuel_at) * Constants.LAND_REFUEL_RATE;
            unit.refuel_at = -1;
            Debug.Log("Launching unit with fuel " + unit.fuel);

            if (PhotonNetwork.IsMasterClient)
            {
                APIHelper.Instance.EditContainedUnitFuel(PhotonNetwork.CurrentRoom.Name, unit.container_id, true, unit.unit_id, unit.fuel, unit.refuel_at,
                    (successString) =>
                    {
                        Debug.Log("Set Unit Launch RPC  - " + successString);
                    },
                    (failureString) =>
                    {
                        Debug.LogError("Set Unit Launch RPC - " + failureString);
                    });
            }
        }

        // if unit refuel_at is -1 the fuel value should already be updated locally and in db
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    public void Reset()
    {
        fuellingUnitDict.Clear();
    }

    public void RegisterValueChangedCallback(Action<float> cb)
    {
        cbValueChanged += cb;
    }

    public void UnregisterValueChangedCallback(Action<float> cb)
    {
        cbValueChanged -= cb;
    }
}

