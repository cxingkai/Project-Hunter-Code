using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Class for ammo depot type buildings
/// </summary>
public class AmmoDepot : Building
{
    Action<string, int> cbValueChanged;

    /// <summary>
    /// Enable or disable Edit Fuel Mode.
    /// </summary>
    /// <param name="isOn"></param>
    public void SetEditAmmoMode(bool isOn)
    {
        selectedBox.SetActive(false);
        targetIndicator.gameObject.SetActive(isOn);
    }

    /// <summary>
    /// Add ammo to depot
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="amount"></param>
    public void AddAmmo(string ammoType, int amount, bool updateDB = true)
    {
        SetAmmo(ammoType, MiscData.ammo[ammoType] + amount, updateDB: updateDB);
    }

    /// <summary>
    /// Remove ammo from depot
    /// </summary>
    /// <param name="ammoType"></param>
    /// <param name="amount"></param>
    public void TakeAmmo(string ammoType, int amount, bool updateDB = true)
    {
        if (MiscData.ammo[ammoType] < amount)
        {
            Debug.LogError("Not enough ammo to take!");
        }
        else
        {
            SetAmmo(ammoType, MiscData.ammo[ammoType] - amount, updateDB: updateDB);
        }
    }

    /// <summary>
    /// Get value of a particular ammo type
    /// </summary>
    /// <param name="ammoType"></param>
    /// <returns></returns>
    public int GetAmmoValue(string ammoType)
    {
        if (MiscData != null && MiscData.ammo != null && MiscData.ammo.ContainsKey(ammoType))
        {
            return MiscData.ammo[ammoType];
        }

        return 0;
    }

    /// <summary>
    /// Set new value of ammo
    /// </summary>
    /// <param name="ammoType">Name of ammo to set</param>
    /// <param name="newAmount">New value of ammo</param>
    public void SetAmmo(string ammoType, int newAmount, bool isAdminFunction = false, bool updateDB = true)
    {
        MiscData.ammo[ammoType] = Math.Min(newAmount, Constants.MAX_AMMO_CAPACITY);
        if (cbValueChanged != null)
        {
            cbValueChanged(ammoType, MiscData.ammo[ammoType]);
        }

        pv.RPC("SetAmmoRPC", RpcTarget.Others, ammoType, newAmount);

        if (updateDB)
        {
            APIHelper.Instance.UpdateBuildingData(PhotonNetwork.CurrentRoom.Name, name, MiscData,
                (successString) =>
                {
                    Debug.Log("Successfully set ammo!");
                },
                (failureString) =>
                {
                    Debug.LogError(failureString);
                });
        }

        if (GameManager.Instance.isAdmin && isAdminFunction)
        {
            GameUtils.ShowSuccessPopup($"New ammunition amount set.");
        }
    }


    [PunRPC]
    void SetAmmoRPC(string ammoType, int newAmount)
    {
        Debug.Log("Set ammo RPC");
        MiscData.ammo[ammoType] = Math.Min(newAmount, Constants.MAX_AMMO_CAPACITY);

        if (cbValueChanged != null)
        {
            cbValueChanged(ammoType, MiscData.ammo[ammoType]);
        }
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    public void UpdateAmmoDepotToDB()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        APIHelper.Instance.UpdateBuildingData(PhotonNetwork.CurrentRoom.Name, name, MiscData,
            (successString) =>
            {
                Debug.Log("Successfully set ammo!");
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    public void RegisterValueChangedCallback(Action<string, int> cb)
    {
        cbValueChanged += cb;
    }

    public void UnregisterValueChangedCallback(Action<string, int> cb)
    {
        cbValueChanged -= cb;
    }
}

