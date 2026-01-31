using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Building : Interactable
{
    //public bool isHardened;
    /// <summary>
    /// set this in the editor to decide interactable data during run time
    /// </summary>
    public string interactableDataKey;

    /// <summary>
    /// value depends on <see cref="interactableDataKey"/>. unique for building
    /// </summary>
    public new InteractableData Data { get => GameDataManager.Instance.allInteractableData[interactableDataKey]; }

    /// <summary>
    /// assigned via <see cref="BuildingGroup.Start"/>
    /// </summary>
    BuildingGroup group;
    public BuildingGroup Group { get => group; set => group = value; }
    public string BaseName { get => Group.InfoTextField.text; }
    public bool CanBeRestored { get { return Integrity < Data.integrity; } }
    public MiscBuildingData MiscData { get; protected set; }

    [Header("Info Popup")]
    [SerializeField]
    GameObject infoPopupObject;
    [SerializeField]
    TMP_Text nameText, teamText, hpText;

    bool restoreBuildingMode = false;

    public Vector3 LocalPositionRelativeToPlane { get {
            return new Vector3(Group.transform.localPosition.x + transform.localPosition.x,
                                  Group.transform.localPosition.y + transform.localPosition.z,
                                  Group.transform.localPosition.z + transform.localPosition.y);
        }}

    public BaseCommanderItem display;
    protected virtual void Start()
    {
        // meshRenderer.material = defaultMat;
        // name = $"{ BaseName }-{ transform.GetSiblingIndex() - 3 }-{ gameObject.name }";

        //Debug.Log("OnEnable");
        containedUnits = new List<ContainedUnitData>();
        targetIndicator.gameObject.SetActive(false);
        selectedBox.SetActive(false);

        elevation = Elevation.LANDED;

        Integrity = Data.integrity;
        RefreshOverlay();

        onIntegrityChanged += SetDisplayDirty;
        // onIntegrityChanged += SaveBuildingIntegrity;
        onIntegrityChanged += RefreshOverlay;

    }

    /// <summary>
    /// update the color of the sprite based on the current team
    /// </summary>
    public void RefreshOverlay()
    {
        if (GameManager.Instance.isAdmin || GameDataManager.Instance.GetLocalPlayerTeam() == team || (GameDataManager.Instance.GetLocalPlayerTeam() != team && isIdentified))
        {
            unitRenderer.color = defaultDestroyedColor;
        }
        else
        {
            unitRenderer.color = defaultColor;
        }
    }

    public override void TakeDamage(int dmg, float time)
    {
        Debug.Log("Building take damage");
        base.TakeDamage(dmg, time);
        SaveBuildingIntegrity();

        if (Integrity == 0)
        {
            if (this.Data.name.Contains("Aircraft Shelter") && containedUnits.Count > 0)
            {
                foreach (ContainedUnitData containedUnit in containedUnits)
                {
                    Group.fuelDepot.RemoveFuellingUnit(containedUnit.unit_id, time);
                    APIHelper.Instance.LaunchUnit(PhotonNetwork.CurrentRoom.Name, name, true, containedUnit.unit_id);
                }
            }

            containedUnits.Clear();
        }
    }

    /// <summary>
    /// Update database with default building data, can only be used by master client
    /// </summary>
    public void SaveBuildingData()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        APIHelper.Instance.UpdateBuilding(PhotonNetwork.CurrentRoom.Name, name, Integrity, team, MiscData,
            (successString) =>
            {
                Debug.Log("Building added to database");
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    public void SaveBuildingIntegrity()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        APIHelper.Instance.UpdateBuildingIntegrity(PhotonNetwork.CurrentRoom.Name, name, Integrity,
            (successString) =>
            {
                Debug.Log("Building integrity updated");
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    public void SaveBuildingTeam()
    {
        APIHelper.Instance.UpdateBuildingTeam(PhotonNetwork.CurrentRoom.Name, name, team,
            (successString) =>
            {
                Debug.Log("Saved building team");
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
    }

    /// <summary>
    /// Updates existing building with building data from database
    /// </summary>
    /// <param name="data"></param>
    public virtual void Initialize(BuildingData data)
    {
        Integrity = data.integrity;
        team = data.team;
        if (group.team != team)
        {
            group.team = team;
            group.display?.SetDirty();
        }
        if (this is FuelDepot || this is AmmoDepot)
        {
            //Debug.Log(data.data);
            if (data.misc_data == null || data.misc_data == "null" || data.misc_data == "")
            {
                Debug.Log("Misc data is null, rebuilding");
                GenerateNewMiscData();
                SaveBuildingData();
            }
            else
            {
                MiscData = JsonConvert.DeserializeObject<MiscBuildingData>(data.misc_data);
            }
        }
        RefreshOverlay();

        if (data.casts != null)
        {
            castingAbilities = new List<ActiveAbilityData>(data.casts);
            SortAbilityList();
        }

        containedUnits = new List<ContainedUnitData>();
        if (data.contained_units != null)
        {
            containedUnits = new List<ContainedUnitData>(data.contained_units);

            foreach (ContainedUnitData containedUnitData in containedUnits)
            {
                float maxFuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel;
                if (containedUnitData.fuel >= maxFuel)
                {
                    containedUnitData.refuel_at = -1;
                    containedUnitData.fuel = maxFuel;
                }

                Group.fuelDepot.AddFuellingUnit(containedUnitData, GameManager.Instance.currTime, true);
                containedUnitData.container_id = this.name;
                containedUnitData.container_is_building = true;
            }
        }
    }

    public void GenerateNewMiscData()
    {
        MiscData = new MiscBuildingData(Group.Name.ToUpper(), this is AmmoDepot);
    }

    void SetDisplayDirty()
    {
        display?.SetDirty();
        if (interactableDataKey.Contains("Base CP"))
        {
            group.display?.SetDirty();
        }
    }

    /// <summary>
    /// Enable or disable Restore Building Mode. If Restore Building Mode is on, target indicator will be set active if current building integrity is less than max integrity.
    /// </summary>
    /// <param name="isOn"></param>
    public void SetRestoreBuildingMode(bool isOn)
    {
        restoreBuildingMode = isOn;
        targetIndicator.gameObject.SetActive(isOn && Integrity < Data.integrity);
        if (!isOn)
        {
            infoPopupObject.SetActive(false);
        }
    }

    public void SetTargetIndicatorActive(bool isActive)
    {
        targetIndicator.gameObject.SetActive(isActive);
    }

    /// <summary>
    /// Called when munition hits unit
    /// </summary>
    [PunRPC]
    public override void TakeDamageRPC(int dmg, float time)
    {
        display?.SetDirty();
        base.TakeDamageRPC(dmg, time);
        hpText.text = $"<color=#FFCC00>{Integrity}</color> / {Data.integrity}";

        if (Integrity == 0)
        {
            foreach (ContainedUnitData containedUnit in containedUnits)
            {
                Group.fuelDepot.RemoveFuellingUnit(containedUnit.unit_id, time);
            }
            containedUnits.Clear();
        }
    }

    /// <summary>
    /// Sets current building integrity to max integrity, updates building to database.
    /// </summary>
    public void Restore(bool isAdminFunction = false, int newIntegrity = -1)
    {
        Integrity = newIntegrity == -1 ? Data.integrity : newIntegrity;
        targetIndicator.gameObject.SetActive(false);
        pv.RPC("RestoreRPC", RpcTarget.Others, Integrity);
        SaveBuildingIntegrity();

        if (isAdminFunction)
        {
            GameUtils.ShowSuccessPopup($"Building integrity has been restored to full.");
        }

    }

    [PunRPC]
    public void RestoreRPC(int newIntegrity)
    {
        Debug.Log("Restore building");
        Integrity = newIntegrity;
        hpText.text = $"<color=#FFCC00>{Integrity}</color> / {Data.integrity}";
        targetIndicator.gameObject.SetActive(false);
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    public void Select(bool isSelect)
    {
        selectedBox.SetActive(isSelect);
    }

    public JObject ToSerializedJObject()
    {
        JObject copy = new JObject();
        copy.Add(new JProperty("id", name));
        copy.Add(new JProperty("team", team));
        copy.Add(new JProperty("unit_type", Data.name));
        copy.Add(new JProperty("integrity", Integrity));
        copy.Add(new JProperty("misc_data", JsonConvert.SerializeObject(MiscData)));

        if (containedUnits != null && containedUnits.Count > 0)
        {
            copy.Add(new JProperty("containedUnits", JsonConvert.SerializeObject(containedUnits)));
        }
        if (castingAbilities != null && castingAbilities.Count > 0)
        {
            copy.Add(new JProperty("castingAbilities", JsonConvert.SerializeObject(castingAbilities)));
        }
        //Debug.Log(copy);
        return copy;
    }

    /// <summary>
    /// Show popup with building info
    /// </summary>
    /// <param name="show"></param>
    public void ShowInfoPopup(bool show)
    {
        if (show)
        {
            nameText.text = Data.name;
            teamText.text = Group.Name; // team == UnitTeam.RED ? "Daiwa" : (team == UnitTeam.BLUE ? "LOTUS" : "NEUTRAL");
            hpText.text = $"<color=#FFCC00>{Integrity}</color> / {Data.integrity}";
        }

        infoPopupObject.SetActive(show);
    }

    public override void IsIdentified(bool identified)
    {
        base.IsIdentified(identified);
        RefreshOverlay();
    }

    [PunRPC]
    public override void LaunchUnitRPC(string unit_id, float launchTime)
    {
        base.LaunchUnitRPC(unit_id, launchTime);
    }

    /// <summary>
    /// Set contained air unit identified by unitId to given loadout
    /// </summary>
    /// <param name="unitId"></param>
    /// <param name="loadoutName"></param>
    public void LoadContainedUnit(string unitId, string loadoutName)
    {
        pv.RPC("LoadContainedUnitRPC", RpcTarget.All, unitId, loadoutName);
    }

    [PunRPC]
    void LoadContainedUnitRPC(string unitId, string loadoutName)
    {
        ContainedUnitData selectedUnit = null;

        foreach (ContainedUnitData containedUnit in containedUnits)
        {
            if (containedUnit.unit_id == unitId)
            {
                Dictionary<string, int> prevLoadout = GameDataManager.Instance.allInteractableData[containedUnit.unit_type].loadouts;
                Dictionary<string, int> newLoadout = GameDataManager.Instance.allInteractableData[loadoutName].loadouts;
                Dictionary<string, int> newAmmoUsage = new Dictionary<string, int>();
                selectedUnit = containedUnit;

                // First check for common munition in both loadouts
                List<string> commonMunitions = prevLoadout.Keys.Intersect(newLoadout.Keys).ToList<string>();

                // load common munitions, taking into account the munitions that the contained air unit already has
                foreach (string commonMunition in commonMunitions)
                {
                    if (commonMunition == Constants.CM_CHAFF_KEY || commonMunition == Constants.CM_FLARES_KEY)
                    {
                        continue;
                    }

                    int currentValue = prevLoadout[commonMunition] - (containedUnit.ammoUsage.ContainsKey(commonMunition) ? containedUnit.ammoUsage[commonMunition] : 0);
                    if (newLoadout[commonMunition] > currentValue)
                    {
                        int requiredQty = newLoadout[commonMunition] - currentValue;

                        int depotQty = Group.ammoDepot.GetAmmoValue(commonMunition);
                        if (depotQty < requiredQty)
                        {
                            // not enough, so just take all from depot and set value in ammo usage
                            Group.ammoDepot.TakeAmmo(commonMunition, depotQty, false);
                            newAmmoUsage.Add(commonMunition, requiredQty - depotQty);
                        }
                        else
                        {
                            Group.ammoDepot.TakeAmmo(commonMunition, requiredQty, false);
                        }
                    }
                    else if (newLoadout[commonMunition] < currentValue)
                    {
                        Group.ammoDepot.AddAmmo(commonMunition, currentValue - newLoadout[commonMunition], false);
                    }
                    else
                    {
                        // do nothing
                    }
                }


                // now handle the rest of the munitions
                // return all ammo in previous loadout (excluding common) to ammo depot
                foreach (string ammoName in prevLoadout.Keys.ToList())
                {
                    if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY || commonMunitions.Contains(ammoName))
                    {
                        continue;
                    }

                    Group.ammoDepot.AddAmmo(ammoName,
                                            containedUnit.ammoUsage.ContainsKey(ammoName) ? prevLoadout[ammoName] - containedUnit.ammoUsage[ammoName] : prevLoadout[ammoName], 
                                            false);
                }

                // take ammo in new loadout (excluding common) from ammo depot
                foreach (string ammoName in newLoadout.Keys)
                {
                    if (ammoName == Constants.CM_CHAFF_KEY || ammoName == Constants.CM_FLARES_KEY || commonMunitions.Contains(ammoName))
                    {
                        continue;
                    }

                    int depotQty = Group.ammoDepot.GetAmmoValue(ammoName);
                    if (depotQty < newLoadout[ammoName])
                    {
                        // not enough, so just take all from depot and set value in ammo usage
                        Group.ammoDepot.TakeAmmo(ammoName, depotQty, false);
                        newAmmoUsage.Add(ammoName, newLoadout[ammoName] - depotQty);
                    }
                    else
                    {
                        Group.ammoDepot.TakeAmmo(ammoName, newLoadout[ammoName], false);
                    }
                }

                containedUnit.unit_type = loadoutName;
                containedUnit.ammoUsage = newAmmoUsage;
            }
        }

        AirAttackManager.Instance.RefreshAircraftShelterMenu();

        if (PhotonNetwork.IsMasterClient)
        {
            Group.ammoDepot.UpdateAmmoDepotToDB();

            if (selectedUnit != null)
            {
                APIHelper.Instance.EditContainedUnitAmmo(PhotonNetwork.CurrentRoom.Name, name, true, unitId, JsonConvert.SerializeObject(selectedUnit.ammoUsage),
                    (successString) =>
                    {
                        Debug.Log("Building::LoadContainedUnitRPC:EditContainedUnitAmmo - " + successString);
                    },
                    (failureString) =>
                    {
                        Debug.LogError("Building::LoadContainedUnitRPC:EditContainedUnitAmmo - " + failureString);
                    });
            }
        }
    }
}

// for data field of building data
public class MiscBuildingData
{
    public float fuel_value;
    public float fuel_ts;
    public Dictionary<string, int> ammo;

    public MiscBuildingData(bool isAmmo = false)
    {
        fuel_value = 0;
        fuel_ts = -1;
        if (isAmmo)
        {
            ammo = new Dictionary<string, int>();
            foreach (MunitionData data in GameDataManager.Instance.allMunitionData.Values)
            {
                ammo.Add(data.name, 0);
            }
        }
    }

    public MiscBuildingData(string baseName, bool isAmmo = false)
    {
        Debug.Log("Misc Building Data: " + baseName);
        Dictionary<string, int> depotAmmoDict = GameDataManager.Instance.depotData[baseName];
        if (isAmmo)
        {
            depotAmmoDict.Remove("Fuel");
            ammo = depotAmmoDict;
        }
        else
        {
            fuel_value = depotAmmoDict["Fuel"];
            fuel_ts = 0;
        }
    }

    [JsonConstructor]
    public MiscBuildingData(float fuel_value, float fuel_ts, Dictionary<string, int> ammo)
    {
        this.fuel_value = fuel_value;
        this.fuel_ts = fuel_ts;
        this.ammo = ammo;
    }
}

