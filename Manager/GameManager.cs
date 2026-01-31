using Doozy.Engine;
using Doozy.Engine.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 
/// </summary>
public class GameManager : MonoBehaviour
{

    public static GameManager Instance;

    public Dictionary<string, Building> allBuildings { get => UnitManager.Instance.allBuildings; }
    public Dictionary<string, BuildingGroup> Allbasess { get => UnitManager.Instance.allBases; }

    public Dictionary<string, int[]> munitionCount;//how much munition does either team have. len =  2. key is munition name
    public int[] fuel; //how much fuel does either team have. len =  2

    [SerializeField]
    TextMeshProUGUI idText, timeText, lastSaveInfoTextField;
    [SerializeField]
    RectTransform mapScaleRect;
    [SerializeField]
    TextMeshProUGUI mapScaleText;
    [SerializeField]
    Slider mapScaleSlider;
    [SerializeField]
    FlyCamera flyCamera;
    //public Button startGameButton;
    //public Button spawnUnitButton;

    public float CamSize { get; private set; }

    public delegate void GameStartEvent();
    public GameStartEvent onGameStarted;

    bool gameDataDownloaded = false;
    [SerializeField]
    UIView BlockerView;

    List<string> playersDownloadedData = new List<string>();


    /// <summary>
    /// number of in-game seconds that has passed since the start of the game. It should scale with <see cref="Time.timeScale"/>
    /// </summary>
    public float currTime
    {
        get
        {
            try
            {
                //Debug.Log("Game started for " + (DateTimeOffset.Now.ToUnixTimeMilliseconds() / 1000f - GameDataManager.Instance.gameData.speed_change_ts));
                float last_game_time = GameDataManager.Instance.gameData.game_time;
                long milisec_added = DateTimeOffset.Now.ToUnixTimeMilliseconds() - GameDataManager.Instance.gameData.speed_change_ts * 1000;
                float seconds_since_last = Convert.ToSingle(milisec_added) / 1000.0f;
                return (float)(last_game_time + GameDataManager.Instance.gameData.speed * seconds_since_last);
            }
            catch (Exception e)
            {
                return 0f;
            }
        }
    }

    bool gameStarted { get => GameDataManager.Instance.gameData.game_time > 0; }
    public bool isAdmin { get; protected set; }
    public bool GameDataDownloaded
    {
        get => gameDataDownloaded; set
        {
            gameDataDownloaded = value;
            if (value)
            {
                Debug.Log("hide blocker");
                BlockerView.Hide();
            }
            else
            {
                Debug.Log("show blocker");
                BlockerView.Show();
            }
        }
    }


    PhotonView pv;

    //admin functions
    [SerializeField]
    GameObject itemNumDisplayPrefab, ORBATBaseInfoDisplay;
    [SerializeField]
    VerticalLayoutGroup airUnitInfoContainer, groundUnitInfoContainer, navalInfoContainer, baseInfoContainer;
    [SerializeField]
    VerticalLayoutGroup munitionInfoContainer;
    [SerializeField]
    ItemNumberDisplay fuelItemDisplay;

    #region game speed button ref
    [SerializeField]
    List<Toggle> speedToggles = new List<Toggle>();
    /// <summary>
    /// same length as <see cref="speedToggles"/>, value of the game speed 
    /// </summary>
    [SerializeField]
    List<int> speeds = new List<int>();
    int toSpeed = 0;
    [SerializeField]
    UIButton speedConfirmBtn;
    #endregion


    #region collapsible that displays depends on role
    [SerializeField]
    GameObject UnitCommanderView, BaseCommanderView;
    [SerializeField]
    GameObject AdminGameStateView; //ORBAT
    [SerializeField]
    GameObject AdminButonView;
    #endregion
    [SerializeField]
    UIButton saveGameBtn, loadGameBtn, saveLoadBtn;

    public Color activeButtonColor;
    public Color disabledButtonColor;

    void Awake()
    {
        Debug.Log("***************************\n GAMEMANAGER AWAKE");
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        // DontDestroyOnLoad(gameObject);
        Instance = this;

        PhotonNetwork.IsMessageQueueRunning = true;
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.MinimalTimeScaleToDispatchInFixedUpdate = 0;


        pv = GetComponent<PhotonView>();
        CamSize = Camera.main.orthographicSize;

        DistributeResources(); //TODO question: this should only be called if not rejoining, yes?

        Debug.Log($"***** Game ID: {PhotonNetwork.CurrentRoom.Name}");

        PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(Constants.IS_ADMIN, out var isPlayerAdmin);

        isAdmin = (bool)isPlayerAdmin;

        // limit frame rate to 30
        // QualitySettings.vSyncCount = 0;
        // Application.targetFrameRate = 30;
    }

    // Start is called before the first frame update
    void Start()
    {
        saveGameBtn.Button.onClick.AddListener(SaveGame);
        loadGameBtn.Button.onClick.AddListener(LoadGame);
        saveLoadBtn.Button.onClick.AddListener(FetchSavedGameDataTimstamp);
        //CamSize = Camera.main.orthographicSize;
        #region topbar id text
        StartCoroutine(DisplayID());
        #endregion
        GameDataDownloaded = false;
        GameDataManager.Instance.DownloadGameData(PhotonNetwork.CurrentRoom.Name,
            () =>
            {
                if (!isAdmin && !GameDataManager.Instance.playerDict.ContainsKey(PhotonNetwork.LocalPlayer.NickName))
                {
                    ShowHardErrorPopup("Account does not belong to game!\nPlease login with a different account and try again.");
                    return;
                }

                UnitManager.Instance.HandleGameData();
                UnitManager.Instance.InitializeBuildings();
                UnitManager.Instance.SpawnStorms();
                StartCoroutine(UnitManager.Instance.SpawnMunitions());
                //paused game after data is downloaded
                if (PhotonNetwork.IsMasterClient)
                {
                    AdminSetGameSpeed(0);
                }
                else
                {
                    StartCoroutine(ChangeTimeScaleNextFrame(GameDataManager.Instance.gameData.speed));
                }
                #region show and hide the collasiple based on the role. ORBAT
                if (isAdmin)
                {
                    UnitCommanderView.SetActive(false);
                    BaseCommanderView.SetActive(false);
                }
                else
                {
                    UnitCommanderView.SetActive(GameDataManager.Instance.GetLocalPlayerRole() == PlayerRole.UNIT_COMMANDER);
                    BaseCommanderView.SetActive(GameDataManager.Instance.GetLocalPlayerRole() == PlayerRole.BASE_COMMANDER);
                    AdminButonView.SetActive(false);
                    AdminGameStateView.SetActive(GameDataManager.Instance.GetLocalPlayerRole() == PlayerRole.PLANNER);
                }
                #endregion
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });

        if (isAdmin)
        {
            foreach (var item in speedToggles.Select((value, idx) => new { idx, value }))
            {
                Toggle tog = item.value;
                int idx = item.idx;
                tog.onValueChanged.AddListener((isOn) =>
                {
                    if (isOn)
                    {
                        toSpeed = speeds[idx];
                    }
                });
            }
            speedConfirmBtn.Button.onClick.AddListener(() => { AdminSetGameSpeedFromUI(); });

            StartCoroutine(CheckGameStart());
        }

    }

    // Update is called once per frame
    void Update()
    {
        RefreshGameTimeUI();
        RefreshMapScaleUI();
    }

    IEnumerator CheckGameStart()
    {
        yield return new WaitUntil(() => GameDataManager.Instance.gameData != null);
        Debug.Log("Game time: " + GameDataManager.Instance.gameData.game_time);
        if (gameStarted)
        {
            onGameStarted?.Invoke();
        }
    }

    /// <summary>
    /// displays the identity of the local player. It waits until the <see cref="GameDataManager.Instance.playerDict"/> is initialized to avoid exceptions
    /// </summary>
    IEnumerator DisplayID()
    {
        if (isAdmin)
        {
            idText.text = $"Facilitator<{PhotonNetwork.CurrentRoom.Name}>";
        }
        else
        {
            yield return new WaitUntil(() => GameDataManager.Instance.playerDict != null);
            Debug.Log("running DisplayID");
            string[] strs = GameDataManager.Instance.GetLocalPlayerRole().ToString().Split('_');
            string res = "";
            foreach (string str in strs)
            {
                res += (" " + char.ToUpper(str[0]) + str.Substring(1).ToLower());
            }
            res = res.Substring(1);
            idText.text = $"{res}, {GameUtils.TeamToDisplayName(GameDataManager.Instance.GetLocalPlayerTeam())}<{PhotonNetwork.CurrentRoom.Name}>";
        }
    }

    /// <summary>
    /// Shows current game time on top right of the screen. Game starts at local real time.
    /// </summary>
    void RefreshGameTimeUI()
    {
        if (!GameDataDownloaded) { return; }
        if (GameDataManager.Instance.gameData.started_at < 0)
        {
            timeText.text = $"{GameUtils.DtToDisplayString(DateTime.Now)}";
        }
        else
        {
            //timeText.text = currTime.ToString("0.0");

            DateTime dt = GameUtils.UnixTimeStampToDateTime(GameDataManager.Instance.gameData.started_at + currTime);
            timeText.text = GameUtils.DtToDisplayString(dt);
        }
    }

    /// <summary>
    /// Shows current map scale on bottom left of the screen.
    /// </summary>
    void RefreshMapScaleUI()
    {
        float aspect = (float)Screen.width / Screen.height;
        float worldHeight = flyCamera.camera.orthographicSize * 2;
        float width = worldHeight * aspect * mapScaleRect.rect.width / Screen.width * Constants.NM_PER_UNIT;
        mapScaleText.text = Mathf.Floor(width) + " nm";
        mapScaleSlider.value = flyCamera.GetZoomPercent();
    }

    /// <summary>
    /// change the game speed from UI (admin function)
    /// </summary>
    public void AdminSetGameSpeedFromUI()
    {
        if (toSpeed >= 0 && toSpeed != GameDataManager.Instance.gameData.speed)
        {
            AdminSetGameSpeed(toSpeed);
        }
        GameUtils.ShowSuccessPopup($"Game speed is now {toSpeed}.");
    }

    /// <summary>
    /// change the game speed (admin function)
    /// </summary>
    void AdminSetGameSpeed(int speed)
    {
        pv.RPC("SetGameSpeedRPC", RpcTarget.All, speed, DateTimeOffset.Now.ToUnixTimeSeconds(), currTime);
      
    }

    /// <summary>
    /// RPC of the speed change function. Also modifies the game data <see cref="GameDataManager.gameData"/>
    /// </summary>
    /// <param name="speed"></param>
    /// <param name="speed_change_ts"></param>
    /// <param name="game_time"></param>
    /// <param name="game_time">optional param. if -1, ignore</param>
    [PunRPC]
    void SetGameSpeedRPC(int speed, long speed_change_ts, float game_time)
    {

        //Debug.Log("SetGameSpeedRPC");
        StartCoroutine(ChangeTimeScaleNextFrame(speed));
        if (speed > 0 && GameDataManager.Instance.gameData.started_at < 0)
        { //if game was not started, then speed_change_ts is the start_at
            GameDataManager.Instance.gameData.started_at = DateTimeOffset.Now.ToUnixTimeSeconds();
            onGameStarted?.Invoke();
        }
        GameDataManager.Instance.gameData.speed_change_ts = speed_change_ts;
        GameDataManager.Instance.gameData.game_time = game_time;
        GameDataManager.Instance.gameData.speed = speed;

        if (PhotonNetwork.IsMasterClient)
        {
            //api call
            APIHelper.Instance.EditGameSpeed(GameDataManager.Instance.gameData.game_id, speed);
        }
    }

    /// <summary>
    /// change the time scale in the next frame (if it's a loaded game, we need to wait for all units to be rendered before setting timescale = 0, else the units won't be rendered.
    /// </summary>
    /// <param name="speed"></param>
    /// <returns></returns>
    IEnumerator ChangeTimeScaleNextFrame(int speed)
    {
        yield return null;

        Time.timeScale = speed;
    }

    /// <summary>
    /// callback when Game Speed view is active. Display the current speed
    /// </summary>
    public void DisplayCurrentSpeed()
    {
        Debug.Log("current speed: " + Time.timeScale);
        int spd = (int)Time.timeScale;
        int idx = speeds.IndexOf(spd);
        Debug.Log("idx: " + idx);

        int id = 0;
        foreach (Toggle tog in speedToggles)
        {
            tog.isOn = (id == idx);
            id++;
        }
    }
    /// <summary>
    /// serialize everything and save the current state of the game
    /// </summary>
    public void SaveGame()
    {
        GameDataDownloaded = false;
        //if (AllInteractables == null) return;
        ////TODO show overlay
        ////units
        //AllInteractables.Values.ToList().ForEach(intr =>
        //{
        //    if (intr is AirUnit)
        //    {
        //        JObject jobj = ((AirUnit)intr).ToSerialzedJObject();
        //    }
        //    else if (intr is Building)
        //    {
        //        JObject jobj = ((Building)intr).ToSerialzedJObject();
        //    }
        //    else if (intr is RadarUnit)
        //    {
        //        JObject jobj = ((RadarUnit)intr).ToSerialzedJObject();
        //    }
        //});
        //allMunition.Values.ToList().ForEach(munition =>
        //{
        //    JObject jobj = munition.ToSerialzedJObject();
        //});

        //Debug.Log(JsonConvert.SerializeObject(AllInteractables.Keys));
        APIHelper.Instance.SaveGameDataSnapshot(
            (resp) =>
            {
                Debug.Log(resp);
                GameDataDownloaded = true;
                FetchSavedGameDataTimstamp();//refresh display time
            },
            (err) =>
            {
                Debug.LogError(err);
                FetchSavedGameDataTimstamp();//refresh display time
            }
        );
    }

    /// <summary>
    /// fetch the latest copy of save data and thus display the timestamp. save the fetched snapshot to <see cref="savedGameSnapshotString"/>
    /// </summary>
    public void FetchSavedGameDataTimstamp()
    {
        Debug.Log("FetchSavedGameDataTimstamp");
        GameDataDownloaded = false;

        APIHelper.Instance.GetGameInfoById(PhotonNetwork.CurrentRoom.Name, PhotonNetwork.LocalPlayer.NickName, (respStr) =>
        {
            //display timestamp
            JObject resp = JObject.Parse(respStr);
            if (resp["snapshot_saved_at"] == null)
            {
                loadGameBtn.Interactable = false;
                lastSaveInfoTextField.text = "No available save to load.";
            }
            else
            {
                loadGameBtn.Interactable = true;
                long ts = resp["snapshot_saved_at"].ToObject<long>();
                lastSaveInfoTextField.text = GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(ts));
            }
            GameDataDownloaded = true;
        },
            (err) =>
            {
                Debug.LogError(err);
                GameDataDownloaded = true;
            }
        );
    }

    /// <summary>
    /// admin call to load the db copy of the game. upon backend op, local client will ask to load the snapshot. after the op is finished, it will signal peers to download new data
    /// </summary>
    public void LoadGame()
    {
        Debug.Log("LoadGame");
        //pv.RPC("ClearDownloadedDataRPC", RpcTarget.Others); ///<see cref="ClearDownloadedDataRPC"/>
        pv.RPC("DeselectAllRPC", RpcTarget.All);

        /*
        List<string> unitNameList = UnitManager.Instance.allUnits.Keys.ToList();
        foreach (string unitName in unitNameList)
        {
            Unit unit = UnitManager.Instance.allUnits[unitName];
            Debug.Log("Destroy " + unit.name);
            PhotonNetwork.Destroy(unit.gameObject);
        }
        */

        // GameDataDownloaded = false;
        APIHelper.Instance.LoadSavedGameData("", () =>
        {
            Debug.Log("Master success DownloadGameData");
            pv.RPC("DownloadGameDataRPC", RpcTarget.All); ///<see cref="DownloadGameDataRPC"/>
        }, (errMsg) =>
        {
            Debug.LogError("failed DownloadGameData " + errMsg);
            GameDataDownloaded = true;
        });
    }

    [PunRPC]
    void DeselectAllRPC()
    {
        MouseController.Instance.DeselectEverything();
        GameDataDownloaded = false;
    }

    /// <summary>
    /// clean up data downloaded previously. clean up reference to units as they will be recreated
    /// </summary>
    void ClearDownloadedData()
    {
        GameDataDownloaded = false;
        MouseController.Instance.ClearSelectedUnits();
        MouseController.Instance.DeselectBuilding();

        UnitManager.Instance.DeleteAllUnits();
        UnitManager.Instance.DeleteAllMunitions();

        GameDataManager.Instance.unitDict?.Clear();
        GameDataManager.Instance.playerDict?.Clear();
        GameDataManager.Instance.buildingDict?.Clear();
        GameDataManager.Instance.munitionDict?.Clear();
        GameDataManager.Instance.stormDict?.Clear();

        playersDownloadedData.Clear();

        AirAttackManager.Instance.MunitionToFire = null;
        UnitManager.Instance.UnitToDelete = null;
        // MouseController.Instance.DeselectAllUnits();
    }

    /// <summary>
    /// download game data from server
    /// </summary>
    [PunRPC]
    void DownloadGameDataRPC()
    {
        Debug.Log("DownloadGameDataRPC");
        ClearDownloadedData();
        //FetchSnapshotAndCallback((resp) =>
        //{
        //    LoadSnapshot();
        //});
        //delete all units
        GameDataManager.Instance.DownloadGameData("", () =>
        {
            Debug.Log("success DownloadGameData");
            pv.RPC("PlayerDownloadedDataRPC", RpcTarget.All, PhotonNetwork.NickName);
            StartCoroutine(WaitUntilAllDownloadedThenHandleData());
        }, (errMsg) =>
        {
            Debug.LogError("failed DownloadGameData " + errMsg); //TODO error handling
            GameDataDownloaded = true;
        });
    }

    IEnumerator WaitUntilAllDownloadedThenHandleData()
    {
        yield return new WaitUntil(() => playersDownloadedData.Count == PhotonNetwork.PlayerList.Length);
        WaypointManager.Instance.ClearWaypoints();
        UnitManager.Instance.ResetFuelDepots();
        UnitManager.Instance.HandleGameData(true);
        UnitManager.Instance.InitializeBuildings();
        UnitManager.Instance.SpawnStorms();
        StartCoroutine(UnitManager.Instance.SpawnMunitions());
        GameDataDownloaded = true;

        // StartCoroutine(ChangeTimeScaleNextFrame(0));
        StartCoroutine(SimulatePhysics());
    }

    [PunRPC]
    void PlayerDownloadedDataRPC(string playerName)
    {
        playersDownloadedData.Add(playerName);
        Debug.Log(JsonConvert.SerializeObject(playersDownloadedData));
    }
    //void LoadSnapshot()
    //{
    //    //delete all units
    //    UnitManager.Instance.DeleteAllUnits();
    //    GameDataManager.Instance.unitDict.Clear();
    //    GameDataManager.Instance.buildingDict.Clear();
    //    /*
    //    if (savedGameSnapshotString == "") return;
    //    gameDataDownloaded = false;
    //    //spawn units from snapshot
    //    JObject data = JObject.Parse(JObject.Parse(savedGameSnapshotString)["snapshot_data"].ToString());
    //    Debug.Log(data);
    //    JArray airUnits = (JArray)data["AIRUNITS"];
    //    JArray radarUnits = (JArray)data["RADARS"];
    //    Debug.Log(airUnits);
    //    Debug.Log(radarUnits);
    //    foreach (JObject unt in airUnits)
    //    {
    //        float posX = unt["pos_x"].ToObject<float>();
    //        float posZ = unt["pos_z"].ToObject<float>();
    //        string unit_type = unt["unit_type"].ToString();
    //        int integrity = unt["integrity"].ToObject<int>();
    //        UnitTeam team = (UnitTeam)unt["team"].ToObject<int>();
    //        string unit_id = unt["id"].ToString();
    //        //add entry 
    //        GameDataManager.Instance.unitDict.Add(unt["id"].ToString(), new UnitData()
    //        {
    //            SK = $"UNIT#{unit_id}",
    //            team = team,
    //            integrity = integrity,
    //            unit_type = unit_type,
    //            coord_x = posX,
    //            coord_y = posZ
    //        });
    //        var newUnit = PhotonNetwork.Instantiate(
    //            "Air Unit",
    //            new Vector3(posX, 0, posZ),
    //            Quaternion.identity,
    //            data: new object[] { unit_type, unit_id, team }
    //        );
    //        if (data["movementQueue"] != null)
    //        {
    //            newUnit.GetComponent<AirUnit>().movementQueue = JsonConvert.DeserializeObject<List<MovementCommand>>(data["movementQueue"].ToString());
    //        }
    //        if (data["munitionUsage"] != null)
    //        {
    //            newUnit.GetComponent<AirUnit>().munitionUsage = JsonConvert.DeserializeObject<Dictionary<string, int>>(data["munitionUsage"].ToString());
    //        }
    //        if (data["abilityUsage"] != null)
    //        {
    //            newUnit.GetComponent<AirUnit>().abilityUsage = JsonConvert.DeserializeObject<Dictionary<AbilityId, long>>(data["abilityUsage"].ToString());
    //        }
    //        newUnit.GetComponent<AirUnit>().currentFuel = unt["fuel"].ToObject<float>();
    //        newUnit.GetComponent<AirUnit>().Integrity = unt["integrity"].ToObject<int>();

    //        //send the loaded snapshot to backend
    //        APIHelper.Instance.UpdateUnit(PhotonNetwork.CurrentRoom.Name, posX, posZ, unit_id, unit_type, integrity, team, (resp) =>
    //        {
    //            Debug.Log(resp);
    //        }, (errMsg) =>
    //        {
    //            Debug.Log(errMsg);
    //        });
    //    }
    //    foreach (JObject unt in radarUnits)
    //    {
    //        float posX = unt["pos_x"].ToObject<float>();
    //        float posZ = unt["pos_z"].ToObject<float>();
    //        string unit_type = unt["unit_type"].ToString();
    //        int integrity = unt["integrity"].ToObject<int>();
    //        UnitTeam team = (UnitTeam)unt["team"].ToObject<int>();
    //        string unit_id = unt["id"].ToString();
    //        var newUnit = PhotonNetwork.Instantiate(
    //            "Radar Unit",
    //            new Vector3(posX, 0, posZ),
    //            Quaternion.identity,
    //            data: new object[] { unit_type, unit_id, team, posX, posZ }
    //        );
    //        if (unt["isRadarOn"].ToObject<bool>())
    //        {
    //            newUnit.GetComponent<RadarUnit>().TurnOnRadar();
    //        }
    //        else
    //        {
    //            newUnit.GetComponent<RadarUnit>().TurnOffRadar();
    //        }
    //        //send the loaded snapshot to backend 
    //        //temp TODO this should be replaced by 1 single backend op
    //        APIHelper.Instance.UpdateUnit(PhotonNetwork.CurrentRoom.Name, posX, posZ, unit_id, unit_type, integrity, team, (resp) =>
    //        {
    //            Debug.Log(resp);
    //        }, (errMsg) =>
    //        {
    //            Debug.Log(errMsg);
    //        });
    //    }

    //    Time.timeScale = 1;
    //    //pause at next frame
    //    StartCoroutine(ChangeTimeScaleNextFrame(0));
    //    gameDataDownloaded = true;
    //    */
    //}

    /// <summary>
    /// convenient unity event method that can be linked in editor. For Toggles 
    /// </summary>
    /// <param name="msg"></param>
    public void SendGameEventMessage(string msg)
    {
        GameEventMessage.SendEvent(msg);
    }
    void DistributeResources()
    {
        #region distribute initial fuel and munition
        fuel = new int[2] { Constants.INITIAL_FUEL, Constants.INITIAL_FUEL };
        munitionCount = new Dictionary<string, int[]> { };
        foreach (KeyValuePair<string, MunitionData> pair in GameDataManager.Instance.allMunitionData)
        {
            munitionCount[pair.Key] = new int[] {
                Constants.INITIAL_MUNITION_NUM,
                Constants.INITIAL_MUNITION_NUM
            };
        }

        Debug.Log(JsonConvert.SerializeObject(fuel));
        Debug.Log(JsonConvert.SerializeObject(munitionCount));
        #endregion distribute initial fuel and munition
    }

    /// <summary>
    /// display gamestate based on <see cref="fuel"/> and <see cref="munitionCount"/> and <see cref="UnitManager.allUnits"/>. For <see cref="PlayerRole.PLANNER"/> and facilitator/admin
    /// </summary>
    public void RefreshDisplayGameState()
    {
        Debug.Log("RefreshDisplayGameState");


        if (!(isAdmin || GameDataManager.Instance.GetLocalPlayerRole() == PlayerRole.PLANNER))
        {
            return;
        }


        //clean up
        Transform[] parentsToClear = new Transform[] { groundUnitInfoContainer.transform, airUnitInfoContainer.transform, munitionInfoContainer.transform, navalInfoContainer.transform, baseInfoContainer.transform };
        foreach (Transform parentTf in parentsToClear)
        {
            foreach (Transform tf in parentTf)
            {
                if ((tf.GetComponent<ItemNumberDisplay>() != null && !tf.GetComponent<ItemNumberDisplay>().isHeader) || (tf.GetComponent<BaseInfoOrbat>() != null))
                {
                    Destroy(tf.gameObject);
                }
            }
        }
        #region units
        Debug.Log("RefreshDisplayGameState");
        Dictionary<string, int[]> teamUnits = new Dictionary<string, int[]> { };
        foreach (KeyValuePair<string, Unit> pair in UnitManager.Instance.allUnits)
        {
            if (!teamUnits.ContainsKey(pair.Value.Data.name))
            {
                teamUnits[pair.Value.Data.name] = new int[3];
            }
            teamUnits[pair.Value.Data.name][(int)pair.Value.team]++;

            // fuel transport
            AirUnit asAirUnit = pair.Value as AirUnit;
            if (asAirUnit != null && asAirUnit.isAirRefuelingMode)
            {
                if (asAirUnit.containedUnits != null && asAirUnit.containedUnits.Count > 0)
                {
                    foreach (ContainedUnitData unitData in asAirUnit.containedUnits)
                    {
                        if (!teamUnits.ContainsKey(unitData.unit_type))
                        {
                            teamUnits[unitData.unit_type] = new int[3];
                        }
                        teamUnits[unitData.unit_type][(int)asAirUnit.team]++;
                    }
                }
            }
        }

        foreach (Building building in UnitManager.Instance.allBuildings.Values)
        {
            if (building.containedUnits != null && building.containedUnits.Count > 0)
            {
                foreach (ContainedUnitData unitData in building.containedUnits)
                {
                    if (!teamUnits.ContainsKey(unitData.unit_type))
                    {
                        teamUnits[unitData.unit_type] = new int[3];
                    }
                    teamUnits[unitData.unit_type][(int)building.team]++;
                }
            }
        }

        Debug.Log($"teamUnits\n{JsonConvert.SerializeObject(teamUnits)}");

        foreach (KeyValuePair<string, int[]> pair in teamUnits)
        {
            //choose the correct list container to spawn in
            Transform ctnr = groundUnitInfoContainer.transform;
            if (GameDataManager.Instance.allInteractableData[pair.Key] is AirUnitData)
            {
                ctnr = airUnitInfoContainer.transform;
            }
            else if (GameDataManager.Instance.allInteractableData[pair.Key].unitClass == "Naval Vessal")
            {
                ctnr = navalInfoContainer.transform;
            }
            ItemNumberDisplay disp = Instantiate(itemNumDisplayPrefab, ctnr).GetComponent<ItemNumberDisplay>();
            disp.SetData(pair.Key, pair.Value[0].ToString(), pair.Value[1].ToString(), GameDataManager.Instance.GetLocalPlayerTeam());
        }
        #endregion
        Debug.Assert(fuelItemDisplay != null);
        Debug.Assert(GameDataManager.Instance != null);
        Debug.Assert(GameDataManager.Instance.gameData != null);
        Debug.Log(GameDataManager.Instance.GetLocalPlayerTeam());
        fuelItemDisplay.SetData("fuel", GameDataManager.Instance.gameData.fuel[0].ToString("N1"), GameDataManager.Instance.gameData.fuel[1].ToString("N1"), GameDataManager.Instance.GetLocalPlayerTeam());
        #region munition
        foreach (KeyValuePair<string, int[]> pair in GameDataManager.Instance.gameData.ammo)
        {
            if (pair.Key == Constants.CM_CHAFF_KEY || pair.Key == Constants.CM_FLARES_KEY)
            {
                continue;
            }
            ItemNumberDisplay disp = Instantiate(itemNumDisplayPrefab, munitionInfoContainer.transform).GetComponent<ItemNumberDisplay>();
            disp.SetData(pair.Key, pair.Value[0].ToString(), pair.Value[1].ToString(), GameDataManager.Instance.GetLocalPlayerTeam());
        }
        #endregion
        #region bases
        foreach (BuildingGroup bg in Allbasess.Values)
        {
            // admin sees all bases, player seens own bases
            if (GameDataManager.Instance.GetLocalPlayerTeam() == UnitTeam.NEUTRAL || GameDataManager.Instance.GetLocalPlayerTeam() == bg.Team)
            {
                BaseInfoOrbat orbatBase = Instantiate(ORBATBaseInfoDisplay, baseInfoContainer.transform).GetComponent<BaseInfoOrbat>();
                orbatBase.InitData(bg);
            }
        }
        #endregion
    }




    // If one client loses focus it asks master client to sync everything
    [PunRPC]
    void RequestSyncTimeRPC()
    {
        if (PhotonNetwork.MasterClient != PhotonNetwork.LocalPlayer)
        {
            return;
        }

        pv.RPC("SyncTimeRPC", RpcTarget.Others, currTime);
    }

    [PunRPC]
    void SyncTimeRPC(float time)
    {
        //currTime = time;
    }

    /*
    private void OnApplicationFocus(bool focus)
    {
        if (focus && PhotonNetwork.LocalPlayer != PhotonNetwork.MasterClient)
        {
            //pv.RPC("RequestSyncTimeRPC", PhotonNetwork.MasterClient);
        }
    }
    */

    /// <summary>
    /// Display popup that kicks player back to login screen upon clicking the button
    /// </summary>
    public void ShowHardErrorPopup(string message)
    {
        UIPopup errorPopup = UIPopupManager.GetPopup(Constants.ERROR_POPUP_NAME);
        errorPopup.Data.Labels[1].GetComponent<TextMeshProUGUI>().text = message;
        errorPopup.Data.Buttons[0].Button.onClick.AddListener(() =>
        {
            if (PhotonNetwork.IsConnected)
            {
                PhotonNetwork.LeaveRoom();

                PhotonNetwork.AutomaticallySyncScene = false;
                PhotonNetwork.LeaveLobby();
                PhotonNetwork.Disconnect();
            }

            Destroy(PhotonTeamsManager.Instance.gameObject);
            SceneManager.LoadScene(0);
        });
        UIPopupManager.AddToQueue(errorPopup);
    }

    /// <summary>
    /// Display popup that kicks player back to login screen upon clicking the button
    /// </summary>
    public void ShowNormalErrorPopup(string message)
    {
        UIPopup errorPopup = UIPopupManager.GetPopup(Constants.ERROR_POPUP_NAME);
        errorPopup.Data.Labels[1].GetComponent<TextMeshProUGUI>().text = message;
        errorPopup.Data.Buttons[0].Button.onClick.AddListener(() =>
        {
            errorPopup.Hide();
        });
        UIPopupManager.AddToQueue(errorPopup);
    }

    // This code uses DateTimeOffset.Now so there is no danger of time being desynced due to application focus going off
    // but there isn't really a way to fast forward this
    /*
    // Update is called once per frame
    void Update()
    {
        if (gameStarted)
        {
            timeText.text = (DateTimeOffset.Now.ToUnixTimeSeconds() - gameStartTime).ToString();
        }
    }

    public void StartGame()
    {
        pv.RPC("StartGameRPC", RpcTarget.All, DateTimeOffset.Now.ToUnixTimeSeconds()); // not very safe as this can differ due to system settings and timezone
    }


    [PunRPC]
    void StartGameRPC(long gameStartTime)
    {
        gameStarted = true;
        this.gameStartTime = gameStartTime;
    }
    */

    /// <summary>
    /// for syncing colliders and simulating collisions even when timescale is 0
    /// </summary>
    /// <returns></returns>
    public IEnumerator SimulatePhysics()
    {
        if (Time.timeScale != 0)
        {
            yield break;
        }

        Physics.SyncTransforms();
        Time.timeScale = 1;

        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Time.timeScale = 0;
    }
}

public class GameData
{
    public int winner;
    public long created_at;
    public long started_at;
    /// <summary>
    /// game time in second elapsed since last time speed was changed
    /// </summary>
    public float game_time = 0;
    /// <summary>
    /// timestamp of last time speed was changed
    /// </summary>
    public long speed_change_ts = 0;
    /// <summary>
    /// game speed
    /// </summary>
    public int speed;
    public string game_id;
    public int[] fuel;
    public Dictionary<string, int[]> ammo;
}

public class PlayerData
{
    public string SK;
    public UnitTeam team;
    public PlayerRole type;
}

public class UnitData
{
    public string SK;
    public UnitTeam team;
    public int integrity;
    public string unit_type;
    public float coord_x;
    public float coord_y;
    public float fuel;
    public float fuel_ts;
    public Elevation elevation = Elevation.LOW;
    public MovementCommand[] movementQueue;
    public UnitTeam marked_team = UnitTeam.NEUTRAL;
    public bool is_radar_on = true;
    public bool is_afterburner_on = false;
    public bool isAirRefuelingMode = false;
    public ActiveAbilityData[] casts;
    public ContainedUnitData[] contained_units;
    public Dictionary<string, int> munition_use = new Dictionary<string, int>();
}

public class ContainedUnitData
{
    public string unit_id;
    public string unit_type;

    [JsonConverter(typeof(AmmoDictConverter))]
    public Dictionary<string, int> ammoUsage;

    public float fuel;
    public float refuel_at = -1;
    public string container_id;
    public bool container_is_building;
}

public class AmmoDictConverter : JsonConverter
{
    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteValue("");
        }
        else
        {
            writer.WriteValue(JsonConvert.SerializeObject(value));
        }
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        throw new NotImplementedException();
    }

    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(Dictionary<string, int>);
    }

    public override bool CanRead
    {
        get
        {
            return false;
        }
    }
}

public class BuildingData
{
    public string SK;
    public int integrity;
    public UnitTeam team;
    public string misc_data;
    public ActiveAbilityData[] casts;
    public ContainedUnitData[] contained_units;
}

public class StormData
{
    public string SK;
    public float pos_x;
    public float pos_z;
}

public class ActiveAbilityData
{
    public string ability_name;
    public float created_at;
    public Dictionary<string, string> data; // optional parameters e.g. request ammo has ammo_type and ammo_qty
}

public class ActiveMunitionData
{
    public string SK;
    public float originX;
    public float originZ;
    public string targetUnitId;
    public string launchedBy;
    public float launchTime;
    public float impactTime;
    public string munitionType;
    public UnitTeam team;
}
