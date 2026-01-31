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
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

/// <summary>
/// the manager that controls all units
/// </summary>
public class UnitManager : MonoBehaviour
{
    public static UnitManager Instance;
    public Dictionary<string, Unit> allUnits { get; private set; }
    public Dictionary<string, Building> allBuildings { get; private set; }
    public Dictionary<string, BuildingGroup> allBases { get; private set; }
    public Dictionary<string, Munition> allMunition { get; private set; }
    public Dictionary<string, Interactable> AllInteractables
    {
        get
        {
            List<Interactable> interactables = allUnits.Values.ToList<Interactable>().Concat(allBuildings.Values.ToList<Interactable>()).ToList();
            return interactables.ToDictionary(x => x.name, x => x);
        }
    }

    public List<Unit> allFriendlyUnits
    {
        get
        {
            return allUnits.Values.ToList().FindAll(x => x.team == GameDataManager.Instance.GetLocalPlayerTeam());
        }
    }

    // use unix time as key
    public Dictionary<long, GameObject> allStorms;


    [SerializeField]
    GameObject airUnitPrefab;
    [SerializeField]
    GameObject radarUnitUnitPrefab;
    public Transform unitPlaneContainer, stormContainer;
    [SerializeField]
    FlyCamera flyCamera;
    public SpriteAtlas UnitSpriteAtlas;

    [Header("Team Colors Mats")]
    [SerializeField]
    public Material selectedMat;
    [SerializeField]
    public Material blueMat;
    [SerializeField]
    public Material redMat;
    [SerializeField]
    public Material whiteMat;


    [Header("Colors")]
    [SerializeField]
    public Color redTeamColor;
    [SerializeField]
    public Color blueTeamColor;
    [SerializeField]
    public Color neutralPlaneColor;
    [SerializeField]
    public Color neutralBuildingColor;
    [SerializeField]
    public Color selectedColor;
    [SerializeField]
    public Color detectedColor;
    [SerializeField]
    public Color redTeamDestroyedColor;
    [SerializeField]
    public Color blueTeamDestroyedColor;
    [SerializeField]
    public Color neutralBuildingDestroyedColor;

    [Header("Admin Create Unit")]
    [SerializeField]
    Button SetupViewToggleButton;
    UnitTeam setUpTeam = UnitTeam.NEUTRAL;
    [SerializeField]
    GameObject SetupViewInfoContainer;
    public UnitTeam SetUpTeam
    {
        get => setUpTeam; set
        {
            setUpTeam = value;
            //loop over all units and hide if not this team
            allUnits.Values.ToList().ForEach(unit =>
            {
                unit.gameObject.SetActive(setUpTeam == UnitTeam.NEUTRAL || unit.team == setUpTeam);
            });
        }
    }
    [SerializeField]
    ToggleGroup teamToggleGroup;
    [SerializeField]
    GameObject togglePlaneTypeButtonPrefab, toggleRadarTypeButtonPrefab;
    [SerializeField]
    Transform planeButtonParent;
    [SerializeField]
    Sprite planeTypeFallbackImg;
    [SerializeField]
    Sprite radarLogo;
    [SerializeField]
    Sprite gbadLogo;
    [SerializeField]
    Sprite NavalLogo;
    [SerializeField]
    SpriteAtlas planeSpriteAtlas;
    [SerializeField]
    Image unitTypeMask;
    [SerializeField]
    UIButton confirmPlaneDetailBtn;
    UnitTeam unitToCreateTeam;
    string unitToCreateType;

    PhotonView pv;

    Unit unitToDelete;
    public Unit UnitToDelete { get => unitToDelete; set => unitToDelete = value; }
    Storm stormToDelete;
    public Storm StormToDelete { get => stormToDelete; set => stormToDelete = value; }
    [SerializeField]
    UIButton deleteUnitButton, deleteStormButton;
    BuildingGroup baseToSwapTeam;
    [SerializeField]
    UIButton ExitSwapAllegianceButton;
    public BuildingGroup BaseToSwapTeam { get => baseToSwapTeam; set => baseToSwapTeam = value; }
    Building buildingToRestore;
    public Building BuildingToRestore { get => buildingToRestore; set => buildingToRestore = value; }
    FuelDepot fuelDepotToEdit;
    public FuelDepot FuelDepotToEdit { get => fuelDepotToEdit; set => fuelDepotToEdit = value; }
    AmmoDepot ammoDepotToEdit;
    public AmmoDepot AmmoDepotToEdit { get => ammoDepotToEdit; set => ammoDepotToEdit = value; }
    Unit unitToMove;
    public Unit UnitToMove { get => unitToMove; set => unitToMove = value; }

    [Header("Misc")]
    [SerializeField]
    ToggleGroup baseTeamToggleGroup;
    [SerializeField]
    EditFuelDepotUI editFuelDepotUI;
    [SerializeField]
    EditAmmoDepotUI editAmmoDepotUI;
    [SerializeField]
    HubDepot redHubDepot;
    [SerializeField]
    HubDepot blueHubDepot;

    [SerializeField]
    Transform unitListViewContainer, radarListViewContainer, gbadListViewContainer, navalListViewContainer, baseListViewContainer;
    [SerializeField]
    GameObject unitListRowPrefab, GroundListRowPrefab;
    [SerializeField]
    GameObject unitListItemPrefab, groundListItemPrefab, baseItemPrefab;
    [SerializeField]
    GameObject unitListDividerPrefab;
    [SerializeField]
    GameObject stormPrefab;

    [SerializeField]
    UIButton OrbatGameStateButton, ORBATUnitButton, ORBATBuildingButton;


    // Start is called before the first frame update
    void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        // DontDestroyOnLoad(gameObject);
        Instance = this;
        pv = GetComponent<PhotonView>();

        allUnits = new Dictionary<string, Unit>();
        allBuildings = new Dictionary<string, Building>();
        allBases = new Dictionary<string, BuildingGroup>();
        allMunition = new Dictionary<string, Munition>();
        allStorms = new Dictionary<long, GameObject>();
    }

    void Start()
    {

        foreach (Building bld in unitPlaneContainer.transform.GetComponentsInChildren<Building>())
        {
            allBuildings.Add(bld.name, bld);
            // bld.Initialize();
        }

        foreach (BuildingGroup bg in unitPlaneContainer.transform.GetComponentsInChildren<BuildingGroup>())
        {
            allBases.Add(bg.Name, bg);
        }

        /*
        APIHelper.Instance.GetGameById(PhotonNetwork.CurrentRoom.Name,
            (successString) =>
            {
                SpawnInitialUnits();
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });
        */
        #region dropdown click callback
        ORBATUnitButton.Button.onClick.AddListener(RefreshDisplayUnits);
        ORBATBuildingButton.Button.onClick.AddListener(RefreshDisplayGroundUnits);
        OrbatGameStateButton.Button.onClick.AddListener(GameManager.Instance.RefreshDisplayGameState);
        #endregion

        StartCoroutine(SpawnUIIfData());

        ExitSwapAllegianceButton.Button.onClick.AddListener(() =>
        {
            EnterSwapBaseTeamMode(false);
        });
        deleteUnitButton.Button.onClick.AddListener(() =>
        {
            DeleteUnit();
        });
        deleteStormButton.Button.onClick.AddListener(() =>
        {
            DeleteStorm();
        });

        #region setup view
        if (GameManager.Instance.isAdmin) // && PhotonNetwork.IsMasterClient) //only allow setup view on master admin
        {
            SetupViewToggleButton.onClick.AddListener(() =>
            {
                TMP_Text SetupViewToggleButtonText = SetupViewToggleButton.GetComponentInChildren<TMP_Text>();

                if (SetUpTeam == UnitTeam.NEUTRAL)
                {
                    SetUpTeam = UnitTeam.RED;
                    SetupViewToggleButtonText.text = "<color=#5E605E>view:</color> <color=#FB3D3D>red</color>";
                }
                else if (SetUpTeam == UnitTeam.RED)
                {
                    SetupViewToggleButtonText.text = "<color=#5E605E>view:</color> <color=#00FFFF>blue</color>";
                    SetUpTeam = UnitTeam.BLUE;
                }
                else if (SetUpTeam == UnitTeam.BLUE)
                {
                    SetupViewToggleButtonText.text = "<color=#5E605E>view:</color> <color=#FFCC00>god</color>";
                    SetUpTeam = UnitTeam.NEUTRAL;
                }

            });
            GameManager.Instance.onGameStarted += delegate
            {
                if (SetupViewToggleButton != null)
                {
                    Destroy(SetupViewToggleButton.gameObject);
                }

                if (SetupViewInfoContainer != null)
                {
                    Destroy(SetupViewInfoContainer);
                }
                
                SetUpTeam = UnitTeam.NEUTRAL;
            };
        }
        else
        {
            if (SetupViewToggleButton != null)
            {
                Destroy(SetupViewToggleButton.gameObject);
            }

            if (SetupViewInfoContainer != null)
            {
                Destroy(SetupViewInfoContainer);
            }
        }

        #endregion setup view
    }

    /*
    // TODO: To remove
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            SaveBuildingsToJson();
        }

        if (Input.GetKeyDown(KeyCode.U))
        {
            SaveUnitsToJson();
        }
    }
    */

    IEnumerator SpawnUIIfData()
    {
        Debug.Log("waiting in SpawnUIIfData");
        yield return new WaitUntil(() => GameDataManager.Instance.gameData != null);
        Debug.Log("starting SpawnUIIfData");
        SpawnBaseCommanderBaseInfo();
        SpawnGridToggles();
        GameManager.Instance.RefreshDisplayGameState();
    }
    /// <summary>
    /// callback after old game data is downloaded. only for masterclient
    /// </summary>
    public void HandleGameData(bool isLoadGame = false)
    {
        Debug.Log("HandleGameData");
        if (!PhotonNetwork.IsMasterClient)
        {
            if (!isLoadGame)
            {
                // by this point units should have been instantiated by photon already, so need to set correct values from db
                foreach (Unit unit in allUnits.Values)
                {
                    unit.InitializeData();
                }
            }

            return;
        }

        if (GameDataManager.Instance.gameData.started_at == -1 && (GameDataManager.Instance.unitDict == null || GameDataManager.Instance.unitDict.Count == 0))
        {
            // game not started, so spawn initial units
            Debug.Log("Spawn initial units");
            SpawnInitialUnits();
        }
        else
        {
            // load in the units
            Debug.Log("Loading units");
            Debug.Log(JsonConvert.SerializeObject(GameDataManager.Instance.unitDict, Formatting.Indented));
            foreach (UnitData unit in GameDataManager.Instance.unitDict.Values)
            {
                SpawnUnit(unit.coord_x, unit.coord_y, unit.team, unit.unit_type, unit.SK.Substring(5), false, unit.fuel, unit.fuel_ts, unit.marked_team, isLoadGame);
                // SpawnUnit(unit.coord_x, unit.coord_y, unit.team, unit.unit_type, unit.SK.Substring(5), false);
            }
            // GameManager.Instance.onGameStarted?.Invoke();
        }
    }

    /// <summary>
    /// delete all units. only works for masterclient
    /// </summary>
    public void DeleteAllUnits()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Debug.Log("UnitManager.DeleteAllUnits");
        //if (PhotonNetwork.IsMasterClient)
        //{
        //transfer all units ownship to this client
        allUnits.Values.ToList().ForEach(unit =>
        {
            if (unit.pv.IsMine)
            {
                PhotonNetwork.Destroy(unit.pv);
            }
        });
        //}
        allUnits.Clear();
    }


    /// <summary>
    /// delete all units. only works for masterclient
    /// </summary>
    public void DeleteAllMunitions()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }
        pv.RPC("DeleteAllMunitionsRPC", RpcTarget.All);
    }

    [PunRPC]
    void DeleteAllMunitionsRPC()
    {
        Debug.Log("UnitManager.DeleteAllMunitionsRPC");

        allMunition.Values.ToList().ForEach(munition =>
        {
            Destroy(munition.gameObject);
        });

        allMunition.Clear();
    }

    /// <summary>
    /// display Units drop down unique to <see cref="PlayerRole.UNIT_COMMANDER"/> based on <see cref="fuel"/> and <see cref="munitionCount"/> and <see cref="UnitManager.allUnits"/>. callback event to click the header of the collapse
    /// </summary>
    public void RefreshDisplayUnits()
    {
        if (GameDataManager.Instance.GetLocalPlayerRole() != PlayerRole.UNIT_COMMANDER)
        {
            return;
        }
        Debug.Log("RefreshDisplayUnits");
        //clean up
        foreach (Transform tf in unitListViewContainer.transform)
        {
            Destroy(tf.gameObject);
        }
        #region spawn units
        List<Unit> myUnits = new List<Unit>(); //sorted based on data.name
        myUnits = allUnits.Values.ToList().Where(un =>
            un.team == GameDataManager.Instance.GetLocalPlayerTeam() &&
                un.Data.type == "Basic"
        ).ToList().OrderBy((a) => a.Data.name).ToList();
        Debug.Log(JsonConvert.SerializeObject(myUnits.Select(un => un.Data.name)));
        #endregion
        Transform row = this.transform; //temp assign
        int idx = 0;
        myUnits.ForEach((unit) =>
        {
            if (idx % 2 == 0)
            {
                row = Instantiate(unitListRowPrefab, unitListViewContainer).transform;
            }
            else
            {
                Instantiate(unitListDividerPrefab, row);
            }
            Instantiate(unitListItemPrefab, row).GetComponent<UnitCommanderItem>().Init((AirUnit)unit);
            idx++;
        });
    }

    /// <summary>
    /// display ground units drop down unique to <see cref="PlayerRole.BASE_COMMANDER"/> based on <see cref="UnitManager.allUnits"/>. callback event to click the header of the collapse
    /// </summary>
    public void RefreshDisplayGroundUnits()
    {
        if (GameDataManager.Instance.GetLocalPlayerRole() != PlayerRole.BASE_COMMANDER)
        {
            return;
        }
        Debug.Log("RefreshDisplayGroundUnits");
        //clean up
        Transform[] parents = new Transform[] { radarListViewContainer, gbadListViewContainer, navalListViewContainer };
        foreach (Transform parent in parents)
        {
            foreach (Transform tf in parent)
            {
                Destroy(tf.gameObject);
            }
        }
        #region spawn units
        List<Unit> myUnits = new List<Unit>(); //sorted based on data.name
        myUnits = allUnits.Values.ToList().Where(un =>
        {
            //Debug.Log(un.name);
            //Debug.Log(un.Data.name);
            return (un.team == GameDataManager.Instance.GetLocalPlayerTeam() &&
                un.Data.type == "Building");
        }
        ).ToList().OrderBy((a) => a.Data.name).ToList();
        Debug.Log(JsonConvert.SerializeObject(myUnits.Select(un => un.Data.name)));
        #endregion
        Transform[] rows = new Transform[] { null, null, null }; //latest rows of each container
        int[] idx = new int[] { 0, 0, 0 }; //radar,gbad,naval,building
        myUnits.ForEach((unit) =>
        {
            int thisIdx = -1;
            Transform ctnr = radarListViewContainer;
            int type = 0;
            //choose container
            if (unit.Data.unitClass == "Naval Vessal")
            { //naval
                Debug.Log($"{unit.Data.name} is naval vessal");
                ctnr = navalListViewContainer;
                type = 2;
            }
            else if (((RadarUnit)unit).IsGBAD)
            {//gbad
                Debug.Log($"{unit.Data.name} is gbad");
                ctnr = gbadListViewContainer;
                type = 1;
            }
            else
            {
                Debug.Log($"{unit.Data.name} is radar");
            }
            Transform row = null; //the row to spawn in
            thisIdx = idx[type];
            //spawn rows
            if (thisIdx % 2 == 0)
            {
                row = Instantiate(GroundListRowPrefab, ctnr).transform;
                rows[type] = row;
            }
            else //already have row
            {
                row = rows[type];
                Instantiate(unitListDividerPrefab, row);
            }
            Debug.Log($"{unit.Data.name} spawning in row in {ctnr.gameObject.name}");
            var display = Instantiate(groundListItemPrefab, row).GetComponent<BaseCommanderItem>();
            display.Init(unit);
            ((RadarUnit)unit).display = display;
            thisIdx = ++idx[type];
        });
        //Debug.Log(JsonConvert.SerializeObject(idx));
    }

    /// <summary>
    /// spawn the initial planes and radars. Ie default configuration of the game
    /// </summary>
    void SpawnInitialUnits()
    {
        Debug.Log("SpawnInitialUnits");
        #region spawn initial units

        foreach (UnitSpawnData usd in GameDataManager.Instance.unitSpawnData)
        {
            if (usd.is_radar_unit)
            {
                SpawnUnit(usd.pos_x, usd.pos_z, (UnitTeam)usd.team, usd.unit_type);
            }
            else
            {
                var airUnitData = GameDataManager.Instance.allInteractableData[usd.unit_type] as AirUnitData;
                SpawnUnit(usd.pos_x, usd.pos_z, (UnitTeam)usd.team, usd.unit_type, fuel: airUnitData.maxFuel * Constants.INIT_FUEL_PROPORTION);
            }
        }
        #endregion spawn initial units

        //GameManager.Instance.RefreshDisplayGameState();

    }

    /// <summary>
    /// spawn the content of spawn unit grid
    /// </summary>
    void SpawnGridToggles()
    {
        Debug.Log("SpawnGridToggles");
        ToggleGroup unitTogGroup = planeButtonParent.GetComponent<ToggleGroup>();
        //Debug.Log("fall back sprite name is " + planeTypeFallbackImg.name);
        foreach (Toggle tTog in teamToggleGroup.GetComponentsInChildren<Toggle>())
        {
            tTog.onValueChanged.AddListener((isOn) =>
            {
                Debug.LogWarning("start of cb");
                if (isOn)
                {
                    string unitStr = tTog.GetComponentInChildren<TextMeshProUGUI>().text;
                    unitToCreateTeam = (unitStr.ToLower() == "redland" ? UnitTeam.RED : (unitStr.ToLower() == "neutral" ? UnitTeam.NEUTRAL : UnitTeam.BLUE));
                    SpawnPlaneTypeToggleContainer();
                }
                confirmPlaneDetailBtn.Interactable = (teamToggleGroup.AnyTogglesOn() && unitTogGroup.AnyTogglesOn());
                Debug.Log(teamToggleGroup.AnyTogglesOn());
                unitTypeMask.gameObject.SetActive(!teamToggleGroup.AnyTogglesOn());
                confirmPlaneDetailBtn.GetComponentInChildren<TextMeshProUGUI>().color = (confirmPlaneDetailBtn.Interactable) ? Constants.YELLOW_COLOR : Constants.GREY_COLOR;
                Debug.LogWarning("end of cb");

            });
        }
        teamToggleGroup.SetAllTogglesOff();
        confirmPlaneDetailBtn.Interactable = false;
        confirmPlaneDetailBtn.GetComponentInChildren<TextMeshProUGUI>().color = Constants.GREY_COLOR;

        //unitTogGroup.GetComponentInChildren<Toggle>().isOn = true;

        //tog.GetComponent<Toggle>().isOn = (btnIdx == 0);

        baseTeamToggleGroup.GetComponentsInChildren<Toggle>().ToList().ForEach(tg =>
        {
            tg.onValueChanged.AddListener(isOn =>
            {
                if (isOn && (BaseToSwapTeam != null))
                {
                    BaseToSwapTeam.Team = (UnitTeam)tg.transform.GetSiblingIndex();
                    Debug.LogWarning($"{BaseToSwapTeam.name} switched to {BaseToSwapTeam.Team}");
                    baseToSwapTeam.display?.SetDirty();
                    GameEventMessage.SendEvent(Constants.ALLEGIENCE_CHANGED_EV);
                    //TODO call api
                    baseTeamToggleGroup.SetAllTogglesOff();
                    EnterSwapBaseTeamMode(true);
                    GameUtils.ShowSuccessPopup($"Allegiance of base {BaseToSwapTeam.Name} has been changed to {GameUtils.TeamToDisplayName(BaseToSwapTeam.Team)}.");
                    BaseToSwapTeam = null;
                }
            });
        });


        //GameManager.Instance.RefreshDisplayGameState();
    }

    public void ResetFuelDepots()
    {
        foreach (Building building in allBuildings.Values)
        {
            var fuelDepot = building as FuelDepot;
            if (fuelDepot != null)
            {
                fuelDepot.Reset();
            }
        }
    }

    /// <summary>
    /// Load or save all buildings, depending on whether building dict has been initialized
    /// </summary>
    public void InitializeBuildings()
    {
        GameManager.Instance.GameDataDownloaded = false;
        if (GameDataManager.Instance.buildingDict != null && GameDataManager.Instance.buildingDict.Count > 0)
        {
            Debug.Log("InitializeBuildings - Loading");
            Debug.Log(JsonConvert.SerializeObject(GameDataManager.Instance.buildingDict, Formatting.Indented));
            foreach (string buildingName in allBuildings.Keys)
            {
                if (GameDataManager.Instance.buildingDict.ContainsKey(buildingName))
                {
                    allBuildings[buildingName].Initialize(GameDataManager.Instance.buildingDict[buildingName]);
                }
                else
                {
                    Debug.LogError($"{buildingName}: No such building name in database!");
                    //allBuildings[buildingName].SaveBuildingData();
                }
            }
            GameManager.Instance.GameDataDownloaded = true;
        }
        else
        {
            Debug.Log("InitializeBuildings - generating & saving");
            // building data does not exist yet in database, so save all building data
            foreach (Building building in allBuildings.Values)
            {
                if (GameDataManager.Instance.buildingSpawnData.ContainsKey(building.name))
                {
                    building.Initialize(GameDataManager.Instance.buildingSpawnData[building.name]);
                }
                else
                {
                    Debug.LogError($"{building.name}: No such building name in database!");
                }

                if (building is AmmoDepot || building is FuelDepot)
                {
                    building.GenerateNewMiscData();
                }
            }

            if (PhotonNetwork.IsMasterClient) //masterclient to save the new building data to db
            {
                GameManager.Instance.GameDataDownloaded = false;
                APIHelper.Instance.MassUpdateBuilding(PhotonNetwork.CurrentRoom.Name, allBuildings.Values.ToList(), (resp) =>
                {
                    GameManager.Instance.GameDataDownloaded = true;
                });
            }
            else
            {
                GameManager.Instance.GameDataDownloaded = true;
            }

        }

        redHubDepot.InitializeHubDepot();
        blueHubDepot.InitializeHubDepot();
    }


    /// <summary>
    /// spawn the plane type choice depending on which team is chosen <see cref="teamToggleGroup"/>. Blue and red team have all options except for civil, whereas neutral has the civil plane only
    /// </summary>
    void SpawnPlaneTypeToggleContainer()
    {
        if (!GameManager.Instance.isAdmin)
        {
            return;
        }

        if (!teamToggleGroup.AnyTogglesOn())
        {
            return;
        }

        foreach (Transform child in planeButtonParent)
        {
            Destroy(child.gameObject);
        }

        ToggleGroup unitTogGroup = planeButtonParent.GetComponent<ToggleGroup>();
        foreach (string ut in GameDataManager.Instance.allInteractableData.Keys)
        {
            InteractableData data = GameDataManager.Instance.allInteractableData[ut];
            if (data.unitClass != "Airbase Structure")
            {
                // Debug.Log(data.name);
                // Debug.Log(unitToCreateTeam);
                //cv plane can only be spawned for neutral
                if ((data.name == Constants.CV_PLANE_KEY && unitToCreateTeam == UnitTeam.NEUTRAL) ||
                    (data.name != Constants.CV_PLANE_KEY && unitToCreateTeam != UnitTeam.NEUTRAL))
                {
                    GameObject tog = Instantiate(data.type == "Basic" ? togglePlaneTypeButtonPrefab : toggleRadarTypeButtonPrefab, planeButtonParent);
                    tog.GetComponent<Toggle>().group = unitTogGroup;
                    TextMeshProUGUI[] lbs = tog.GetComponent<PlaneTypeToggle>().planeNameFields;
                    lbs.ToList().ForEach(lb => { lb.text = ut; });
                    Image[] imgs = tog.GetComponent<PlaneTypeToggle>().planeIconFields;

                    Sprite spr;
                    if (data.unitClass == "Radar")
                    {
                        spr = radarLogo;
                    }
                    else if (data.unitClass == "GBAD")
                    {
                        spr = gbadLogo;
                    }
                    else if (data.unitClass == "Naval Vessal")
                    {
                        spr = NavalLogo;
                    }
                    else
                    {
                        spr = planeSpriteAtlas.GetSprite(data.spriteName);
                        spr = (spr == null) ? planeTypeFallbackImg : spr;
                    }
                    imgs.ToList().ForEach(img => { img.sprite = spr; });
                    tog.GetComponent<Toggle>().onValueChanged.AddListener((isOn) =>
                    {
                        if (isOn)
                        {
                            Debug.Log($"tog on: {tog.GetComponentInChildren<TextMeshProUGUI>().text}");
                            unitToCreateType = tog.GetComponentInChildren<TextMeshProUGUI>().text;
                        }
                        confirmPlaneDetailBtn.Interactable = (teamToggleGroup.AnyTogglesOn() && unitTogGroup.AnyTogglesOn());
                        confirmPlaneDetailBtn.GetComponentInChildren<TextMeshProUGUI>().color = (confirmPlaneDetailBtn.Interactable) ? Color.white : Constants.GREY_COLOR;
                    });
                }
            }
        }
        unitTogGroup.SetAllTogglesOff();
    }

    /// <summary>
    /// spawn a unit with the selected input from UI dropdowns
    /// </summary>
    /// <param name="world_loc">The world location of the spawn point</param>
    public void SpawnUnitFromUI(Vector3 world_loc)
    {
        Debug.Log($"SpawnUnitFromUI: {unitToCreateTeam} - {unitToCreateType}");
        Vector3 localPos = unitPlaneContainer.transform.InverseTransformPoint(world_loc);
        var airUnitData = GameDataManager.Instance.allInteractableData[unitToCreateType] as AirUnitData;
        if (airUnitData != null)
        {
            SpawnUnit(localPos.x, localPos.z, unitToCreateTeam, unitToCreateType, fuel: airUnitData.maxFuel * Constants.INIT_FUEL_PROPORTION);
        }
        else
        {
            SpawnUnit(localPos.x, localPos.z, unitToCreateTeam, unitToCreateType);
        }

        GameUtils.ShowSuccessPopup($"{unitToCreateType}({GameUtils.TeamToDisplayName(unitToCreateTeam)}) has been created.");

    }

    public void SpawnStorms()
    {
        DeleteAllStorms();

        if (GameDataManager.Instance.stormDict != null)
        {
            foreach (long storm_id in GameDataManager.Instance.stormDict.Keys)
            {
                StormData stormData = GameDataManager.Instance.stormDict[storm_id];
                SpawnStormRPC(new Vector3(stormData.pos_x, Constants.AIRUNIT_POSY, stormData.pos_z), storm_id);
            }
        }
    }

    /// <summary>
    /// spawn a storm from UI dropdowns
    /// </summary>
    /// <param name="world_loc">The world location of the spawn point</param>
    public void SpawnStorm(Vector3 world_loc)
    {
        Vector3 relative_loc = unitPlaneContainer.InverseTransformPoint(world_loc);
        long created_at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        APIHelper.Instance.AddStorm(PhotonNetwork.CurrentRoom.Name, relative_loc.x, relative_loc.z, created_at);
        pv.RPC("SpawnStormRPC", RpcTarget.All, new Vector3(relative_loc.x, Constants.AIRUNIT_POSY, relative_loc.z), created_at);

        GameUtils.ShowSuccessPopup("Storm has been created.");
        GameEventMessage.SendEvent(Constants.UNIT_SPAWN_LOC_SELECTED_EV);
    }

    [PunRPC]
    void SpawnStormRPC(Vector3 relative_loc, long created_at)
    {
        GameObject storm = Instantiate(stormPrefab, stormContainer);
        storm.GetComponent<Storm>().Initialize(created_at);
        storm.transform.localPosition = relative_loc;
        allStorms.Add(created_at, storm);
        StartCoroutine(GameManager.Instance.SimulatePhysics());
    }

    public void DeleteStorm()
    {
        APIHelper.Instance.DeleteStorm(PhotonNetwork.CurrentRoom.Name, StormToDelete.spawnTime);

        pv.RPC("DeleteStormRPC", RpcTarget.All, StormToDelete.spawnTime);
        StormToDelete = null;
    }

    [PunRPC]
    void DeleteStormRPC(long spawn_time)
    {
        GameObject storm = allStorms[spawn_time];
        allStorms.Remove(spawn_time);
        Destroy(storm);
    }

    public void DeleteAllStorms()
    {
        foreach (Transform storm in stormContainer)
        {
            Destroy(storm.gameObject);
        }
        allStorms.Clear();
    }

    public IEnumerator SpawnMunitions()
    {
        foreach (Munition munition in allMunition.Values)
        {
            Destroy(munition.gameObject);
        }
        allMunition.Clear();

        yield return new WaitUntil(() => allUnits.Count == GameDataManager.Instance.unitDict.Count);

        if (GameDataManager.Instance.munitionDict != null)
        {
            foreach (string munitionId in GameDataManager.Instance.munitionDict.Keys)
            {
                ActiveMunitionData munitionData = GameDataManager.Instance.munitionDict[munitionId];
                AirAttackManager.Instance.SpawnMunitionRPC(munitionId, munitionData.munitionType, munitionData.launchedBy, munitionData.targetUnitId,
                    (int)munitionData.team, munitionData.originX, munitionData.originZ, munitionData.launchTime, munitionData.impactTime);
            }
        }
    }

    /// <summary>
    /// click event of delete unit button
    /// </summary>
    public void EnterDeleteUnitMode(bool enter = true)
    {
        Debug.Log("EnterDeleteUnitMode" + allUnits.Count);
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_UNIT_TO_DELETE : SelectionMode.DEFAULT);

        allUnits.Values.ToList().ForEach(unit =>
        {
            unit.targetIndicator.gameObject.SetActive(enter);
        });
    }

    /// <summary>
    /// click event of swap allegiance unit button
    /// </summary>
    public void EnterSwapBaseTeamMode(bool enter = true)
    {
        Debug.Log("EnterSwapBaseTeamMode" + allBases.Count);
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_BASE_TO_SWAP_TEAM : SelectionMode.DEFAULT);

        allBases.Values.ToList().ForEach(bs =>
        {
            bs.SelectionState = enter ? UnitSelectionState.SELECTABLE : UnitSelectionState.CANT_BE_SELECTED;
        });
    }

    /// <summary>
    /// click event of restore building button
    /// </summary>
    /// <param name="enter"></param>
    public void EnterBuildingRestoreMode(bool enter = true)
    {
        BuildingToRestore = null;
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_BUILDING_TO_RESTORE : SelectionMode.DEFAULT);
        flyCamera.EnableRaycaster(enter);

        allBuildings.Values.ToList().ForEach(building =>
        {
            building.SetRestoreBuildingMode(enter);
        });
    }

    /// <summary>
    /// click event of edit fuel depot button
    /// </summary>
    /// <param name="enter"></param>
    public void EnterFuelEditMode(bool enter = true)
    {
        FuelDepotToEdit?.Select(false);
        FuelDepotToEdit = null;
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_FUEL_DEPOT_TO_EDIT : SelectionMode.DEFAULT);

        allBuildings.Values.ToList().ForEach(building =>
        {
            if (building is FuelDepot f)
            {
                f.SetEditFuelMode(enter);
            }
        });
    }

    /// <summary>
    /// click event of move unit button
    /// </summary>
    /// <param name="enter"></param>
    public void EnterMoveUnitMode(bool enter = true)
    {
        UnitToMove?.PlannerSelect(false);
        UnitToMove = null;
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_UNIT_TO_MOVE : SelectionMode.DEFAULT);

        allUnits.Values.ToList().ForEach(unit =>
        {
            unit.targetIndicator.gameObject.SetActive(enter);
        });
    }

    /// <summary>
    /// click event of create storm button
    /// </summary>
    /// <param name="enter"></param>
    public void EnterCreateStormMode(bool enter = true)
    {
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_LOCATION_TO_STORM : SelectionMode.DEFAULT);
    }

    public void EnterSelectAirRefuelMode(bool enter = true)
    {
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_AIR_REFUEL : SelectionMode.DEFAULT);

        allUnits.Values.ToList().ForEach(unit =>
        {
            var asAirUnit = unit as AirUnit;
            if (asAirUnit != null && asAirUnit.isAirRefuelingMode && unit.containedUnits.Count < 1)
            {
                unit.targetIndicator.gameObject.SetActive(enter);
            }
            else
            {
                unit.targetIndicator.gameObject.SetActive(false);
            }
        });
    }

    /// <summary>
    /// Select or deselect fuel depot
    /// </summary>
    /// <param name="select"></param>
    public void SelectFuelDepot(bool select)
    {
        FuelDepotToEdit.Select(select);
        if (select)
        {
            editFuelDepotUI.SetDepotInfo();
        }
        else
        {
            fuelDepotToEdit = null;
        }
    }

    /// <summary>
    /// click event of edit ammo depot button
    /// </summary>
    /// <param name="enter"></param>
    public void EnterAmmoEditMode(bool enter = true)
    {
        AmmoDepotToEdit?.Select(false);
        AmmoDepotToEdit = null;
        MouseController.Instance.SetSelectionMode(enter ? SelectionMode.SELECT_AMMO_DEPOT_TO_EDIT : SelectionMode.DEFAULT);

        allBuildings.Values.ToList().ForEach(building =>
        {
            if (building is AmmoDepot a)
            {
                a.SetEditAmmoMode(enter);
            }
        });
    }

    /// <summary>
    /// Select or deselect ammo depot
    /// </summary>
    /// <param name="select"></param>
    public void SelectAmmoDepot(bool select)
    {
        AmmoDepotToEdit.Select(select);
        if (select)
        {
            editAmmoDepotUI.SetDepotInfo();
        }
        else
        {
            ammoDepotToEdit = null;
        }
    }

    /// <summary>
    /// Admin select or deselect unit
    /// </summary>
    /// <param name="select"></param>
    public void AdminSelectUnit(bool select)
    {
        UnitToMove.PlannerSelect(select);
        if (!select)
        {
            UnitToMove = null;
            MouseController.Instance.SetSelectionMode(SelectionMode.SELECT_UNIT_TO_MOVE);
        }

        allUnits.Values.ToList().ForEach(unit =>
        {
            unit.targetIndicator.gameObject.SetActive(!select);
        });
    }

    /// <summary>
    /// Admin move the selected unit
    /// </summary>
    /// <param name="world_loc">The world location to move the unit</param>
    public void AdminMoveUnit(Vector3 world_loc)
    {
        Vector3 localPos = unitPlaneContainer.transform.InverseTransformPoint(world_loc);
        UnitToMove.AdminMove(localPos);
        AdminSelectUnit(false);

        // GameUtils.ShowSuccessPopup($"{unitToCreateType}({GameUtils.TeamToDisplayName(unitToCreateTeam)}) has been created.");
    }

    public void LaunchUnit(ContainedUnitData unitData, Building runway = null, float pos_x = 0, float pos_z = 0, UnitTeam team = UnitTeam.NEUTRAL)
    {
        float maxFuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[unitData.unit_type]).maxFuel;
        float fuel = Mathf.Min(maxFuel, unitData.fuel);

        if (PhotonNetwork.IsMasterClient)
        {
            // TODO: create unit API
            if (runway != null)
            {
                SpawnUnit(runway.LocalPositionRelativeToPlane.x, runway.LocalPositionRelativeToPlane.z, runway.team, unitData.unit_type, fuel: fuel, fuel_ts: GameManager.Instance.currTime, ammoUsageDict: unitData.ammoUsage);
            }
            else if (UnitManager.Instance.allUnits.ContainsKey(unitData.container_id))
            {
                // launching from air unit
                Unit containerUnit = UnitManager.Instance.allUnits[unitData.container_id];
                SpawnUnit(containerUnit.transform.localPosition.x, containerUnit.transform.localPosition.z, containerUnit.team, unitData.unit_type, fuel: fuel, fuel_ts: GameManager.Instance.currTime, ammoUsageDict: unitData.ammoUsage);
            }
            else
            {
                // air unit is gone so use given position to spawn
                SpawnUnit(pos_x, pos_z, team, unitData.unit_type, fuel: fuel, fuel_ts: GameManager.Instance.currTime, ammoUsageDict: unitData.ammoUsage);
            }
        }
    }

    /// <summary>
    /// spawn a unit with team, type and location
    /// </summary>
    void SpawnUnit(float posX, float posZ, UnitTeam ut, string unitType, string unitName = "", bool isNewUnit = true, float fuel = -1f, float fuel_ts = -1f, UnitTeam markedTeam = UnitTeam.NEUTRAL, bool isLoadGame = false, Dictionary<string, int> ammoUsageDict = null)
    {
        GameObject newUnit;
        InteractableData data = GameDataManager.Instance.allInteractableData[unitType];
        Debug.Log($"SpawnUnit: {posX} - {posZ} - {ut} - {data}");
    
        //generate an unused id
        string newName = "";

        if (isNewUnit)
        {
            while (true)
            {
                newName = GameUtils.GenID(6);
                if (!allUnits.ContainsKey(newName))
                {
                    break;
                }
            }
        }

        object[] instantiationData = new object[] { unitType, isNewUnit ? newName : unitName, ut, posX, posZ, fuel, fuel_ts <= 0 ? GameManager.Instance.currTime : fuel_ts, isNewUnit, isLoadGame, ammoUsageDict };

        if (data.type == "Building")
        {
            newUnit = PhotonNetwork.Instantiate("Radar Unit", new Vector3(posX, 0, posZ), Quaternion.identity, data: instantiationData);
            //newUnit.transform.SetParent(unitPlaneContainer, false);
            //Debug.Log()
        }
        else
        {
            //newUnit = Instantiate(airUnitPrefab, unitPlaneContainer);
            newUnit = PhotonNetwork.Instantiate("Air Unit", new Vector3(0, 0, 0), Quaternion.identity, data: instantiationData);
            //newUnit.transform.SetParent(unitPlaneContainer, false);

            //newUnit.GetComponent<AirUnit>().data = data;
        }

        // newUnit.GetComponent<Unit>().Initialize(data, ut, newName);
        // newUnit.transform.localPosition = new Vector3(newUnit.transform.localPosition.x, 25, newUnit.transform.localPosition.z);

        if (isNewUnit)
        {
            bool isRadarOn = !data.abilityNames.Contains(Constants.RADAR_TOGGLE_KEY);
            APIHelper.Instance.UpdateUnit(PhotonNetwork.CurrentRoom.Name, posX, posZ, newName, data.name, data.integrity, ut, fuel, GameManager.Instance.currTime, isRadarOn, (resp) =>
            {
                //Debug.Log(resp);
                GameEventMessage.SendEvent(Constants.UNIT_SPAWN_LOC_SELECTED_EV);
            }, (errMsg) =>
            {
                Debug.Log(errMsg);
            });
        }

    }

    /// <summary>
    /// delete the selected unit (admin)
    /// </summary>
    public void DeleteUnit()
    {
        if (!GameManager.Instance.isAdmin)
        {
            return;
        }

        if (UnitToDelete != null)
        {
            Debug.Log("DeleteUnit:" + UnitToDelete.name + " (" + UnitToDelete.Data.name + ")");
            GameManager.Instance.GameDataDownloaded = false;
            pv.RPC("DeleteUnitRPC", RpcTarget.All, UnitToDelete.name);

            //TODO call api
            APIHelper.Instance.DeleteUnit(PhotonNetwork.CurrentRoom.Name, UnitToDelete.name,
                (successMsg) =>
                {
                    GameManager.Instance.GameDataDownloaded = true;
                    GameUtils.ShowSuccessPopup($"{UnitToDelete.Data.name}({GameUtils.TeamToDisplayName(UnitToDelete.team)}) has been deleted.");
                    UnitToDelete = null;
                    Debug.Log(successMsg);
                },
                (errMsg) =>
                {
                    GameManager.Instance.GameDataDownloaded = true;
                    GameUtils.ShowSuccessPopup($"Something went wrong. Please try again later.");
                    UnitToDelete = null;
                    Debug.Log(errMsg);
                }
            );
        }
        else
        {
            throw new ArgumentNullException("No Unit selected to delete!");
        }
    }

    [PunRPC]
    void DeleteUnitRPC(string unitKey)
    {
        Debug.Log("DeleteUnitRPC " + unitKey);
        // send it somewhere far off to trigger exit
        // allUnits[unitKey].transform.localPosition = new Vector3(-3000, -3000, -3000);
        allUnits[unitKey].Radar.TurnOffRadar();
        // GameManager.Instance.SimulatePhysics();

        //remove photon obj if owner
        if (allUnits[unitKey].pv.IsMine)
        {
            Debug.Log("this is the owner");
            PhotonNetwork.Destroy(allUnits[unitKey].gameObject);
        }
        //clean up the references
        AllInteractables.Remove(unitKey);
        allUnits.Remove(unitKey);
    }

    /// <summary>
    /// restore the selected building (admin)
    /// </summary>
    public void RestoreBuilding()
    {
        if (!GameManager.Instance.isAdmin)
        {
            return;
        }

        if (BuildingToRestore != null)
        {
            BuildingToRestore.Restore(true);
        }
        else
        {
            throw new ArgumentNullException("No Building selected to restore!");
        }
    }

    /// <summary>
    /// Returns hub depot of corresponding team
    /// </summary>
    /// <param name="team"></param>
    /// <returns></returns>
    public HubDepot GetHubDepot(UnitTeam team)
    {
        return team == UnitTeam.RED ? redHubDepot : blueHubDepot;
    }

    /// <summary>
    /// spawn the orbat view of base commander, building section only
    /// </summary>
    void SpawnBaseCommanderBaseInfo()
    {
        Debug.Log("SpawnBaseCommanderBaseInfo");
        if (GameManager.Instance.isAdmin)
        {
            return;
        }
        if (GameDataManager.Instance.GetLocalPlayerRole() == PlayerRole.BASE_COMMANDER)
        {
            Debug.Log("SpawnBaseCommanderBaseInfo");
            // loop over bases
            allBases.Values.ToList().ForEach((BuildingGroup bg) =>
            {
                BaseInfoDisplay display = Instantiate(baseItemPrefab, baseListViewContainer).GetComponent<BaseInfoDisplay>();
                display.Init(bg);
                bg.display = display;
            });

        }
    }

    public void SaveUnitsToJson()
    {
        List<UnitSpawnData> unitSpawnData = new List<UnitSpawnData>();
        foreach (Unit unit in allUnits.Values)
        {
            unitSpawnData.Add(new UnitSpawnData()
            {
                pos_x = unit.transform.localPosition.x,
                pos_z = unit.transform.localPosition.z,
                unit_type = unit.id,
                team = (int)unit.team,
                is_radar_unit = unit is RadarUnit
            });
        }

        string json = JsonConvert.SerializeObject(unitSpawnData.ToArray());
        string path = Application.persistentDataPath + "/unitSpawnData.json";

        Debug.Log("Saved units to json at " + path);

        File.WriteAllText(path, json);
    }

    public void SaveBuildingsToJson()
    {
        List<BuildingData> buildingDataList = new List<BuildingData>();
        foreach (Building building in allBuildings.Values)
        {
            BuildingData bd = new BuildingData()
            {
                SK = "BUILDING#" + building.name,
                integrity = building.Integrity,
                team = building.team,
                misc_data = "",
                contained_units = building.containedUnits.ToArray()
            };

            if (bd.contained_units != null)
            {
                foreach(ContainedUnitData cud in bd.contained_units)
                {
                    cud.refuel_at = -1;
                    cud.fuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[cud.unit_type]).maxFuel;
                    cud.ammoUsage = null;
                    cud.container_id = "";
                }
            }

            buildingDataList.Add(bd);
        }

        string json = JsonConvert.SerializeObject(buildingDataList.ToArray());
        string path = Application.persistentDataPath + "/buildingSpawnData.json";

        Debug.Log("Saved buildings to json at " + path);

        File.WriteAllText(path, json);
    }
}


public class UnitSpawnData
{
    public float pos_x;
    public float pos_z;
    public string unit_type;
    public int team;
    public bool is_radar_unit;
}
