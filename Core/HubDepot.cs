using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Stores and edits hub depot information for each team
/// </summary>
public class HubDepot : MonoBehaviour
{
    public UnitTeam Team;

    public int Fuel { get; protected set; }
    public Dictionary<string, int> AmmoDict { get; protected set; }

    Action<int> cbFuelValueChanged;
    Action<string, int> cbAmmoValueChanged;
    PhotonView pv;

    int fuelCapacity { get { return Constants.MAX_FUEL_CAPACITY; } }

    void Awake()
    {
        pv = GetComponent<PhotonView>();
    }

    void Start()
    {
        if (GameDataManager.Instance.gameData == null || GameDataManager.Instance.gameData.fuel == null || GameDataManager.Instance.gameData.ammo == null)
        {
            // Debug.LogError("Game data does not contain fuel or ammo!");
            return;
        }

        InitializeHubDepot();

    }

    /// <summary>
    /// Set fuel and ammo dict to follow game data
    /// </summary>
    public void InitializeHubDepot()
    {
        Fuel = GameDataManager.Instance.gameData.fuel[(int)Team];
        AmmoDict = GameDataManager.Instance.gameData.ammo.ToDictionary(x => x.Key, x => x.Value[(int)Team]);
    }

    /// <summary>
    /// Add fuel to hub depot
    /// </summary>
    /// <param name="amount"></param>
    public void AddFuel(int amount)
    {
        SetFuel(Fuel + amount);
    }

    /// <summary>
    /// Remove fuel from hub depot
    /// </summary>
    /// <param name="amount"></param>
    public void TakeFuel(int amount)
    {
        SetFuel(Fuel - amount);
    }

    /// <summary>
    /// Set new fuel value
    /// </summary>
    /// <param name="newValue">New quantity of fuel</param>
    public void SetFuel(int newValue, bool isAdminFunction = false)
    {
        Fuel = Math.Min(newValue, fuelCapacity);
        if (cbFuelValueChanged != null)
        {
            cbFuelValueChanged(newValue);
        }

        GameDataManager.Instance.gameData.fuel[(int)Team] = newValue;
        pv.RPC("SetFuelRPC", RpcTarget.Others, newValue);

        APIHelper.Instance.UpdateHubDepot(PhotonNetwork.CurrentRoom.Name, Team, "fuel", newValue,
            (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });

        if (GameManager.Instance.isAdmin && isAdminFunction)
        {
            GameUtils.ShowSuccessPopup($"{GameUtils.TeamToDisplayName(Team)} now has {newValue} fuel in their hub depot.");
        }
    }

    [PunRPC]
    void SetFuelRPC(int newValue)
    {
        Debug.Log("SetFuelRPC");
        Fuel = Math.Min(newValue, fuelCapacity);
        if (cbFuelValueChanged != null)
        {
            cbFuelValueChanged(Fuel);
        }
        GameDataManager.Instance.gameData.fuel[(int)Team] = newValue;
    }

    /// <summary>
    /// Add ammo to hub depot
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="amount"></param>
    public void AddAmmo(string ammoType, int amount)
    {
        SetAmmo(ammoType, AmmoDict[ammoType] + amount);
    }

    /// <summary>
    /// Remove ammo from hub depot
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="amount"></param>
    public void TakeAmmo(string ammoType, int amount)
    {
        SetAmmo(ammoType, AmmoDict[ammoType] - amount);
    }

    /// <summary>
    /// Set new value for given munition type
    /// </summary>
    /// <param name="ammoType">Name of munition to set new value</param>
    /// <param name="newValue">New quantity to assign to munition</param>
    public void SetAmmo(string ammoType, int newValue, bool isAdminFunction = false)
    {
        AmmoDict[ammoType] = Math.Min(newValue, Constants.MAX_AMMO_CAPACITY);
        if (cbAmmoValueChanged != null)
        {
            cbAmmoValueChanged(ammoType, AmmoDict[ammoType]);
        }
        
        GameDataManager.Instance.gameData.ammo[ammoType][(int)Team] = newValue;
        pv.RPC("SetAmmoRPC", RpcTarget.Others, ammoType, newValue);
        APIHelper.Instance.UpdateHubDepot(PhotonNetwork.CurrentRoom.Name, Team, ammoType, newValue,
            (successString) =>
            {
                Debug.Log(successString);
                // pv.RPC("SetAmmoRPC", RpcTarget.Others, ammoType, newValue);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });

        if (GameManager.Instance.isAdmin && isAdminFunction)
        {
            GameUtils.ShowSuccessPopup($"{GameUtils.TeamToDisplayName(Team)} now has {newValue} {ammoType} in their hub depot.");
        }
    }

    [PunRPC]
    void SetAmmoRPC(string ammoType, int newValue)
    {
        AmmoDict[ammoType] = Math.Min(newValue, Constants.MAX_AMMO_CAPACITY);

        if (cbAmmoValueChanged != null)
        {
            cbAmmoValueChanged(ammoType, AmmoDict[ammoType]);
        }
        GameDataManager.Instance.gameData.ammo[ammoType][(int)Team] = newValue;
    }

    public bool CheckEnoughAmmoForReload(Dictionary<string, int> ammoUsage)
    {
        foreach(string ammoType in ammoUsage.Keys)
        {
            if (AmmoDict[ammoType] < ammoUsage[ammoType])
            {
                return false;
            }
        }
        return true;
    }

    public int GetAmmoValue(string ammoType)
    {
        return AmmoDict[ammoType];
    }

    public void RegisterFuelValueChangedCallback(Action<int> cb)
    {
        cbFuelValueChanged += cb;
    }

    public void UnregisterFuelValueChangedCallback(Action<int> cb)
    {
        cbFuelValueChanged -= cb;
    }

    public void RegisterAmmoValueChangedCallback(Action<string, int> cb)
    {
        cbAmmoValueChanged += cb;
    }

    public void UnregisterAmmoValueChangedCallback(Action<string, int> cb)
    {
        cbAmmoValueChanged -= cb;
    }
}
