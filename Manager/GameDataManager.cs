using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// Use this class to store all game data as it exists in both LobbyScene and MainScene
/// </summary>
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance;

    public TextAsset stationeryData;
    public TextAsset movingData;
    public TextAsset munitionData;
    public TextAsset abilityDataDev;
    public TextAsset abilityData; //normal value
    public TextAsset initDepotData;
    public TextAsset initUnitData;
    public TextAsset initBuildingData;
    public TextAsset heightmapData;
    public TextAsset playerData;

    public GameData gameData { get; protected set; }
    public Dictionary<string, PlayerData> playerDict { get; protected set; }
    public Dictionary<string, UnitData> unitDict { get; protected set; }
    public Dictionary<string, BuildingData> buildingDict { get; protected set; }
    public Dictionary<long, StormData> stormDict { get; protected set; }
    public Dictionary<string, ActiveMunitionData> munitionDict { get; protected set; }

    public Dictionary<string, AbilityData> allAbilityData; // only for active abilities
    public Dictionary<string, MunitionData> allMunitionData;
    public Dictionary<string, InteractableData> allInteractableData;
    public Dictionary<string, Dictionary<string, int>> depotData;
    public Dictionary<string, BuildingData> buildingSpawnData;
    public List<UnitSpawnData> unitSpawnData;
    public int[,] heightmap { get; protected set; }

    [SerializeField]
    public SpriteAtlas airUnitSpriteAtlas;


    private void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        Instance = this;

        if (Constants.env == "prod") { 
            // hide debug logs
            Debug.unityLogger.logEnabled = false;
        }
 
        LoadData();
    }
    void Start()
    {
        unitDict = new Dictionary<string, UnitData>();
    }

    /// <summary>
    /// Download game data from database using roomName. Writes new <see cref="playerDict"/> <see cref="unitDict"/> and <see cref="buildingDict"/>
    /// </summary>
    /// <param name="roomName"></param>
    /// <param name="successCallback"></param>
    /// <param name="failureCallback"></param>
    public void DownloadGameData(string roomName = "", Action successCallback = null, Action<string> failureCallback = null)
    {
        Debug.Log("GameDataManager.DownloadGameData");
        ResetData(false);

        APIHelper.Instance.GetGameById(roomName == "" ? PhotonNetwork.CurrentRoom.Name : roomName,
            (successString) =>
            {
                Debug.Log("DownloadGameData Success");
                JObject responseJson = JObject.Parse(successString);
                JToken data;
                responseJson.TryGetValue("GAME", out data);

                if (data != null && ((JArray)data).Count > 0)
                {
                    gameData = data[0].ToObject<GameData>();
                }
                else
                {
                    failureCallback?.Invoke("No game data!");
                    return;
                }

                /*
                JToken pData;
                responseJson.TryGetValue("PLAYER", out pData);

                if (pData != null && ((JArray)pData).Count > 0)
                {
                    // might not need this, but just save
                    playerDict = pData.ToObject<List<PlayerData>>().ToDictionary(pd => pd.SK.Substring(7), pd => pd);
                }
                */

                JToken uData;
                responseJson.TryGetValue("UNIT", out uData);
                unitDict = new Dictionary<string, UnitData>();

                if (uData != null && ((JArray)uData).Count > 0)
                {
                    Debug.Log("uData != null && ((JArray)uData).Count > 0");
                    foreach (JToken token in (JArray)uData)
                    {
                        UnitData unitData = token.ToObject<UnitData>();
                        if (token["contained_units"] != null && ((JArray)token["contained_units"]).Count > 0)
                        {
                            int idx = 0;
                            foreach (JToken containedUnitToken in (JArray)token["contained_units"])
                            {
                                if (containedUnitToken["ammo_usage"] != null)
                                {
                                    unitData.contained_units[idx].ammoUsage = JsonConvert.DeserializeObject<Dictionary<string, int>>(containedUnitToken["ammo_usage"].ToObject<string>());
                                }
                                else
                                {
                                    unitData.contained_units[idx].ammoUsage = new Dictionary<string, int>();
                                }

                                idx++;
                            }
                        }
                        unitDict.Add(unitData.SK.Substring(5), unitData);
                    }

                    // List<UnitData> unitDatList = uData.ToObject<List<UnitData>>();
                    // unitDict = uData.ToObject<List<UnitData>>().ToDictionary(ud => ud.SK.Substring(5), ud => ud);
                }

                JToken bData;
                responseJson.TryGetValue("BUILDING", out bData);
                buildingDict = new Dictionary<string, BuildingData>();

                if (bData != null && ((JArray)bData).Count > 0)
                {
                    Debug.Log("bData != null && ((JArray)bData).Count > 0");

                    foreach (JToken token in (JArray)bData)
                    {
                        BuildingData buildingData = token.ToObject<BuildingData>();
                        if (token["contained_units"] != null && ((JArray)token["contained_units"]).Count > 0)
                        {
                            int idx = 0;
                            foreach (JToken containedUnitToken in (JArray)token["contained_units"])
                            {
                                if (containedUnitToken["ammo_usage"] != null)
                                {
                                    buildingData.contained_units[idx].ammoUsage = JsonConvert.DeserializeObject<Dictionary<string, int>>(containedUnitToken["ammo_usage"].ToObject<string>());
                                }
                                else
                                {
                                    buildingData.contained_units[idx].ammoUsage = new Dictionary<string, int>();
                                }
                                idx++;
                            }
                        }
                        buildingDict.Add(buildingData.SK.Substring(9), buildingData);
                    }

                    // buildingDict = bData.ToObject<List<BuildingData>>().ToDictionary(bd => bd.SK.Substring(9), bd => bd);
                    //Debug.Log(JsonConvert.SerializeObject(buildingDict, Formatting.Indented));
                }

                JToken sData;
                responseJson.TryGetValue("STORM", out sData);

                if (sData != null && ((JArray)sData).Count > 0)
                {
                    stormDict = sData.ToObject<List<StormData>>().ToDictionary(sd => long.Parse(sd.SK.Substring(6)), sd => sd);
                    //Debug.Log(JsonConvert.SerializeObject(buildingDict, Formatting.Indented));
                }

                JToken mData;
                responseJson.TryGetValue("MISSILE", out mData);

                if (mData != null && ((JArray)mData).Count > 0)
                {
                    munitionDict = mData.ToObject<List<ActiveMunitionData>>().ToDictionary(md => md.SK.Substring(8), md => md);
                }

                // Debug.Log(unitData.Count);
                // UnitManager.Instance.HandleGameData();
                successCallback?.Invoke();
            },
            (failureString) =>
            {
                Debug.Log("DownloadGameData Fail");
                failureCallback?.Invoke(failureString);
            });
    }


    /// <summary>
    /// Clear all game data, used when leaving game
    /// </summary>
    public void ResetData(bool resetPlayerData = true)
    {
        gameData = null;
        /*
        if (resetPlayerData)
        {
            playerDict = new Dictionary<string, PlayerData>();
        }
        */
        unitDict = new Dictionary<string, UnitData>();
        buildingDict = new Dictionary<string, BuildingData>();
        stormDict = new Dictionary<long, StormData>();
        munitionDict = new Dictionary<string, ActiveMunitionData>();
    }

    /// <summary>
    /// load <see cref="allInteractableData"/> and <see cref="munitionData"/>
    /// </summary>
    void LoadData()
    {
        JArray[] interactableJArrs = new JArray[] {
            JArray.Parse(stationeryData.text),
            JArray.Parse(movingData.text)
        };
        allInteractableData = new Dictionary<string, InteractableData>();
        int idx = 0;
        foreach (JArray interactableJArr in interactableJArrs)
        {
            foreach (JObject item in interactableJArr)
            {
                InteractableData data = (idx == 0) ? new InteractableData() : new AirUnitData();
                data.name = item["Unit Name"].ToString();
                data.spriteName = item["Sprite Name"].ToString();
                data.type = item["Unit Type"].ToString();
                data.unitClass = item["Class"].ToString();
                data.description = item["In-game Text Description"].ToString();
                data.elevations = item["Elevation"].ToString().Split(',').Select(el => Int32.Parse(el)).ToArray();
                data.integrity = item["HP"].ToObject<int>();
                data.radarRange = item["Radar Range"].ToString().Trim().Length > 0 ? float.Parse(item["Radar Range"].ToString()) : 0f;
                data.radarAngle = item["Radar Angle"].ToString().Trim().Length > 0 ? float.Parse(item["Radar Angle"].ToString()) : 0f;
                if (idx == 1)
                {
                    ((AirUnitData)data).hoverRadius = 2f; //TODO
                    ((AirUnitData)data).speed = float.Parse(item["Movement Speed"].ToString());
                    ((AirUnitData)data).maxFuel = item["Fuel"].ToObject<int>();
                    ((AirUnitData)data).visualRange = item["Visual Range"].ToString().Trim().Length > 0 ? float.Parse(item["Visual Range"].ToString()) : Constants.VISUAL_IDENTIFICATION_RANGE;
                }
                for (int i = 1; i < 7; i++)
                {
                    if (item[$"Loadout{i}_type"] != null && item[$"Loadout{i}_type"].ToString().Length > 0)
                    {
                        //Debug.Log(item[$"Loadout{i}_type"].ToString());
                        //Debug.Log(item[$"Loadout{i}_num"].ToString());
                        data.loadouts.Add(item[$"Loadout{i}_type"].ToString(), item[$"Loadout{i}_num"].ToObject<int>());
                    }
                    else
                    {
                        continue;
                    }
                }

                data.abilityNames = new List<string>();
                for (int i = 1; i < 6; i++)
                {
                    string key = "Abilities" + i.ToString();
                    if (item[key].ToString() != "")
                    {
                        data.abilityNames.Add(item[key].ToString());
                    }
                }

                allInteractableData.Add(data.name, data);
            }
            idx++;
        }


        Debug.Log($"GameDataManager::Loads ${allInteractableData.Count()} interactable data entries.");

#region load munition data
        allMunitionData = new Dictionary<string, MunitionData>();
        foreach (JObject item in JArray.Parse(munitionData.text))
        {
            MunitionData data;
            if (item["is countermeasure"].ToObject<bool>())
            {
                data = new MunitionData()
                {
                    name = item["Unit Name"].ToString(),
                    isCountermeasure = true,
                };
            }
            else
            {
                string guidingStr = item["Guiding"].ToString();
                GuidingType gt = GuidingType.NONE;
                if (guidingStr.ToLower() == "radar")
                {
                    gt = GuidingType.RADAR;
                }
                else if (guidingStr.ToLower() == "ir")
                {
                    gt = GuidingType.IR;
                }

                data = new MunitionData()
                {
                    name = item["Unit Name"].ToString(),
                    munitionClass = item["Class"].ToString(),
                    description = item["In-game Text Description"].ToString(),
                    hitChance = float.Parse(item["Hit Chance"].ToString().Substring(0, item["Hit Chance"].ToString().Length - 1)) / 100,
                    dmg = int.Parse(item["DMG"].ToString()),
                    range = float.Parse(item["Range (nm)"].ToString()),
                    speed = float.Parse(item["Movement Speed (knots)"].ToString()),
                    guiding = gt,
                };
            }
            allMunitionData.Add(data.name, data);
        }
        Debug.Log(JsonConvert.SerializeObject(allMunitionData));
#endregion load munition data

#region load ability data

        allAbilityData = new Dictionary<string, AbilityData>();
#if DEBUG_FASTCAST
        foreach (JObject item in JArray.Parse(abilityDataDev.text))
#else
        foreach (JObject item in JArray.Parse(abilityData.text))
#endif
        {
            AbilityData data = new AbilityData();
            data.name = item["Ability Name"].ToString();
            string castTimeString = item["Casting Time"].ToString();
            data.castTime = castTimeString == "" ? -1 : int.Parse(castTimeString);

            allAbilityData.Add(data.name, data);
        }

#endregion

#region load depot  data

        depotData = new Dictionary<string, Dictionary<string, int>>();
        foreach (JToken item in JArray.Parse(initDepotData.text))
        {
            string depotName = item[""].ToString().ToUpper();
            Dictionary<string, int> depotAmmoDict = new Dictionary<string, int>();
            depotData.Add(depotName, depotAmmoDict);
            foreach (string ammoName in allMunitionData.Keys.ToList<string>().Concat(new List<string> { "Fuel" }))
            { //loop over all ammos
                //Debug.Log(item["A120"]);
                if (item[ammoName]!=null && item[ammoName].ToString().Trim().Length>0)
                {
                    depotAmmoDict.Add(ammoName, item[ammoName].ToObject<int>());
                }
                else
                {
                    depotAmmoDict.Add(ammoName, 0);
                }
            }
        }
        Debug.Log(JsonConvert.SerializeObject(depotData, Formatting.Indented));

#endregion

#region load unit spawn data
        unitSpawnData = new List<UnitSpawnData>(JsonConvert.DeserializeObject<UnitSpawnData[]>(initUnitData.text));
        // unitSpawnData = new List<UnitSpawnData>();
#endregion

#region load building spawn data
        buildingSpawnData = new Dictionary<string, BuildingData>();
        foreach (JObject item in JArray.Parse(initBuildingData.text))
        {
            BuildingData data = item.ToObject<BuildingData>();
            buildingSpawnData.Add(data.SK.Substring(9), data);
        }
        #endregion

#region load heightmap
        heightmap = JsonConvert.DeserializeObject<int[,]>(heightmapData.text);
        /*
        for (int i = 0; i < 2048; i++)
        {
            for (int j = 0; j < 2048; j++)
            {
                if (heightmap[i, j] == 1)
                {
                    Debug.Log("1 at " + i + "," + j);
                }
            }
        }
        */
        #endregion
        #region load player data
        playerDict = new Dictionary<string, PlayerData>();
        foreach (JObject item in JArray.Parse(playerData.text))
        {
            PlayerData pd = new PlayerData();
            pd.SK = item["Username"].ToString();
            pd.team = (UnitTeam) Enum.Parse(typeof(UnitTeam), item["Team"].ToString());
            pd.type = (PlayerRole)Enum.Parse(typeof(PlayerRole), item["Role"].ToString());
            playerDict.Add(pd.SK, pd);
        }
#endregion
    }

    /// <summary>
    /// Returns local player team. Checks player data in player dict if it exists there, if not checks PhotonTeam of LocalPlayer.
    /// </summary>
    /// <returns>UnitTeam of local player</returns>
    public UnitTeam GetLocalPlayerTeam()
    {
        if (playerDict != null && playerDict.ContainsKey(PhotonNetwork.LocalPlayer.NickName))
        {
            return playerDict[PhotonNetwork.LocalPlayer.NickName].team;
        }
        else if (PhotonNetwork.LocalPlayer.GetPhotonTeam() == null)
        {
            return UnitTeam.NEUTRAL;
        }
        else
        {
            return (UnitTeam)Enum.Parse(typeof(UnitTeam), PhotonNetwork.LocalPlayer.GetPhotonTeam().Name, true);
        }
    }

    /// <summary>
    /// Returns local player team. Checks player data in player dict if it exists there, if not checks PhotonTeam of LocalPlayer.
    /// </summary>
    /// <returns>team of local player <seealso cref="PlayerRole"/></returns>
    public PlayerRole GetLocalPlayerRole()
    {
        if (playerDict != null && playerDict.ContainsKey(PhotonNetwork.LocalPlayer.NickName))
        {
            return playerDict[PhotonNetwork.LocalPlayer.NickName].type;
        }
        else if (PhotonNetwork.LocalPlayer.GetPhotonTeam() == null)
        {
            throw new Exception("Admin does not have a role.");
        }
        else
        {
            throw new Exception("Either player doesn't exist or player data not initialized.");
        }
    }

    public void SetPlayerDict(JToken pData)
    {
        if (pData != null && ((JArray)pData).Count > 0)
        {
            // might not need this, but just save
            playerDict = pData.ToObject<List<PlayerData>>().ToDictionary(pd => pd.SK.Substring(7), pd => pd);
        }
    }

    public List<InteractableData> GetUnitVariants(string unitName)
    {
        string unitType = unitName.Split('(')[0].Trim();
        return allInteractableData.Values.ToList().FindAll(x => x.name.Contains(unitType));
    }
}
