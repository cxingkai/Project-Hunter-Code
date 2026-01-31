
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using UnityEngine;
/// <summary>
/// spawnable unit that also has radar, but does not fly. These are GBAD, ground radar
/// </summary>
public class RadarUnit : Unit
{
    public bool IsGBAD { get => (Data.loadouts.Count > 0); }
    public BaseCommanderItem display; //reference to the commander item in the grid view

    public bool IsRedeploying { get { return castingAbilities.Find(x => x.ability_name == Constants.REDEPLOY_NAME_KEY) != null; } }
    public bool IsReloading { get { return castingAbilities.Find(x => x.ability_name == Constants.RELOAD_NAME_KEY) != null; } }

    protected override void Start()
    {
        base.Start();
    }
    
    /// <summary>
    /// turn on radar. pseudo-inherited method
    /// </summary>
    public new void TurnOnRadar()
    {
        //TODO check viability
        radar.TurnOnRadar();
        display?.SetDirty();
    }
    /// <summary>
    /// turn off radar. pseudo-inherited method
    /// </summary>
    public new void TurnOffRadar()
    {
        //TODO check viability
        radar.TurnOffRadar();
        display?.SetDirty();
    }

    /// <summary>
    /// toggle radar. pseudo-inherited method
    /// </summary>
    public override void ToggleRadar()
    {
        //TODO check viability
        base.ToggleRadar();
        display?.SetDirty();
    }

    [PunRPC]
    protected override void ToggleRadarRPC(bool isOn)
    {
        base.ToggleRadarRPC(isOn);
    }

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
        display?.SetDirty();
    }

    /// <summary>
    /// Called when munition misses unit
    /// </summary>
    [PunRPC]
    public new void MissHitRPC()
    {
        base.MissHitRPC();
    }

    [PunRPC]
    protected override void AdminMoveRPC(Vector3 newLoc)
    {
        base.AdminMoveRPC(newLoc);
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    public void Reload()
    {
        HubDepot hubDepot = UnitManager.Instance.GetHubDepot(team);

        foreach (string munitionType in munitionUsage.Keys)
        {
            APIHelper.Instance.UpdateMunitionUsage(PhotonNetwork.CurrentRoom.Name, name, munitionType, 0,
                (successString) =>
                {
                    Debug.Log("Reload::UpdateMunitionUsage - " + successString);
                },
                (failureString) =>
                {
                    Debug.LogError("Reload::UpdateMunitionUsage - " + failureString);
                });

            hubDepot.TakeAmmo(munitionType, munitionUsage[munitionType]);
        }

        pv.RPC("ReloadRPC", RpcTarget.All);

    }

    [PunRPC]
    protected void ReloadRPC()
    {
        munitionUsage.Clear();
        if (AirAttackManager.Instance.selectedRadarUnit != null && AirAttackManager.Instance.selectedRadarUnit.name == this.name)
        {
            // AirAttackManager.Instance.SetRadarButtonsInteractable(true);
            AirAttackManager.Instance.RefreshDisplay();
        }
    }

    public bool CheckMunitionUsageEmpty()
    {
        if (munitionUsage == null || munitionUsage.Count == 0)
        {
            return true;
        }

        foreach (int munitionValue in munitionUsage.Values)
        {
            if (munitionValue > 0)
            {
                return false;
            }
        }

        return true;
     }

    public JObject ToSerializedJObject()
    {
        JObject copy = new JObject();
        copy.Add(new JProperty("id", name));
        copy.Add(new JProperty("team", team));
        copy.Add(new JProperty("unit_type", Data.name));
        copy.Add(new JProperty("pos_x", transform.localPosition.x.ToString("0.00")));
        copy.Add(new JProperty("pos_z", transform.localPosition.z.ToString("0.00")));
        copy.Add(new JProperty("integrity", Integrity));
        copy.Add(new JProperty("is_radar_on", isRadarOn));
        if (munitionUsage != null && munitionUsage.Count > 0)
        {
            copy.Add(new JProperty("munitionUsage", JsonConvert.SerializeObject(munitionUsage)));
        }
        if (castingAbilities != null && castingAbilities.Count > 0)
        {
            copy.Add(new JProperty("castingAbilities", JsonConvert.SerializeObject(castingAbilities)));
        }
        // Debug.Log(copy);
        return copy;
    }
}
