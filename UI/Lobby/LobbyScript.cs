using ExitGames.Client.Photon;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

using Photon.Realtime;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using Newtonsoft.Json.Linq;
using TMPro;
using System;
using Newtonsoft.Json;
using System.Collections;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using UnityEngine.SceneManagement;
using Doozy.Engine.UI;

/// <summary>
/// Handles photon connections and callbacks, and changes UI accordingly
/// </summary>
public class LobbyScript : MonoBehaviourPunCallbacks
{
    public static LobbyScript Instance;

    [Header("Top Panel")]
    public TextMeshProUGUI ConnectionStatusText;
    public TextMeshProUGUI TimeText;

    [Header("Login Panel")]
    public GameObject LoginPanel;

    public TMP_InputField PlayerNameInput;
    public TMP_InputField PasswordInput;
    public TMP_InputField RoomNameInput; // for testing only, to remove

    [Header("Selection Panel")]
    public GameObject SelectionPanel;
    public GameObject AdminSelectionPanel;
    public CustomizedButton JoinRoomButton;
    public CustomizedButton LogoutButton;

    [Header("Create Room Panel")]
    public GameObject CreateRoomPanel;
    public CustomizedButton AdminCreateRoomButton;
    public CustomizedButton AdminJoinRoomButton;
    public CustomizedButton AdminLogoutButton;

    public InputField RoomNameInputField;
    public InputField MaxPlayersInputField;

    [Header("Room List Panel")]
    public GameObject RoomListPanel;
    public GameObject RoomListContent;
    public GameObject RoomListingPrefab;

    [Header("Inside Room Panel")]
    public GameObject InsideRoomPanel;
    public GameObject RoomRedTeamPanel;
    public GameObject RoomBlueTeamPanel;
    public GameObject FacilitatorListingPanel;
    public TextMeshProUGUI FacilitatorCountText;
    public TextMeshProUGUI RedCountText;
    public TextMeshProUGUI BlueCountText;
    public CustomizedButton StartGameButton;
    public CustomizedButton ReadyGameButton;
    public TextMeshProUGUI ReadyButtonText;
    public GameObject PlayerListingPrefab;
    public GameObject FacilitatorListingPrefab;
    public CustomizedButton ToRedButton;
    public CustomizedButton ToBlueButton;

    [Header("Dev options")]
    public string overrideRoomName;

    private Dictionary<int, GameObject> playerListEntries;

    bool isAdmin;
    bool isPlayerReady = false;
    // bool isPlayerExists { get { return GameDataManager.Instance.playerDict.ContainsKey("");  } }
    bool isGameStarted = false;
    bool isGameExists = false;

    string gameId;

    private readonly string connectionStatusMessage = "    Connection Status: ";
    public string GameId { get; private set; }

    PlayerListing localPlayerListing
    {
        get
        {
            return playerListEntries[PhotonNetwork.LocalPlayer.ActorNumber].GetComponent<PlayerListing>();
        }
    }

    string RoomNameToJoin
    {
        get
        {
            return RoomNameInput.text == "" ? overrideRoomName : RoomNameInput.text;
        }
    }

    #region Unity
    public void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        PhotonNetwork.AutomaticallySyncScene = false;
        Time.timeScale = 1;

        // PlayerNameInput.text = "Player " + UnityEngine.Random.Range(1000, 10000);

        if (PlayerPrefs.GetString(Constants.PLAYER_NAME_KEY) != "")
        {
            PlayerNameInput.text = PlayerPrefs.GetString(Constants.PLAYER_NAME_KEY);
        }

        /*
        if (PlayerPrefs.GetString(Constants.ROOM_NAME_KEY) != "")
        {
            RoomNameInput.text = PlayerPrefs.GetString(Constants.ROOM_NAME_KEY);
        }
        */

        RoomNameInput.text = "HUNTER1";
        RoomNameInput.gameObject.SetActive(false);

        // hide debug logs
        // Debug.unityLogger.logEnabled = false;
    }

    private void Start()
    {
        PhotonTeamsManager.PlayerJoinedTeam += OnPlayerJoinedTeam;
        PhotonTeamsManager.PlayerLeftTeam += OnPlayerLeftTeam;
    }

    private void Update()
    {
        ConnectionStatusText.text = connectionStatusMessage + PhotonNetwork.NetworkClientState;
        TimeText.text = DateTime.Now.ToString("dd MMMM yyyy - dddd, HHmm") + " hrs";
        FacilitatorCountText.text = "FACILITATORS (" + FacilitatorListingPanel.transform.childCount + "/4)";
        BlueCountText.text = "<color=#00FFFF>BLUE TEAM </color><color=#FFCC00>(" + RoomBlueTeamPanel.transform.childCount + "/18)</color>";
        RedCountText.text = "<color=#FB3D3D>RED TEAM </color><color=#FFCC00>(" + RoomRedTeamPanel.transform.childCount + "/18)</color>";

        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer.GetPhotonTeam() != null)
        {
            ToRedButton.SetInteractable(PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper() == "BLUE" && !isPlayerReady && RoomRedTeamPanel.transform.childCount < Constants.MAX_TEAM_PLAYERS);
            ToBlueButton.SetInteractable(PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper() == "RED" && !isPlayerReady && RoomBlueTeamPanel.transform.childCount < Constants.MAX_TEAM_PLAYERS);
        }

        // press Shift + L + F to enable room input
#if DEBUG_DEVENV
        RoomNameInput.gameObject.SetActive(true);
#else
        if (Input.GetKey(KeyCode.LeftShift))
        {
            if (Input.GetKey(KeyCode.L))
            {
                if (Input.GetKeyDown(KeyCode.F))
                {
                    RoomNameInput.gameObject.SetActive(true);
                }
            }
        }
#endif
    }

    #endregion

    #region PUN CALLBACKS

    public override void OnConnectedToMaster()
    {
        PhotonNetwork.JoinLobby();
        if (isAdmin)
        {
            this.SetActivePanel(AdminSelectionPanel.name);
        }
        else
        {
            this.SetActivePanel(SelectionPanel.name);
            // JoinRoomButton.interactable = cachedRoomList.Count > 0;
        }

        ForceJoinTeam("NEUTRAL");
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        CheckGameExists(
            (doesGameExist) =>
            {
                if (isAdmin)
                {
                    AdminJoinRoomButton.gameObject.SetActive(doesGameExist);
                    AdminJoinRoomButton.SetInteractable(doesGameExist);
                    AdminCreateRoomButton.gameObject.SetActive(!doesGameExist);
                    AdminCreateRoomButton.SetInteractable(!doesGameExist);
                }
                else
                {
                    JoinRoomButton.SetInteractable(doesGameExist);
                }
            });
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        SetActivePanel(LoginPanel.name);
        LogoutButton.UseNormalTextColor();
        AdminLogoutButton.UseNormalTextColor();
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.Log($"OnCreateRoomFailed:{message}");
        SetActivePanel(AdminSelectionPanel.name);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.Log("OnJoinRoomFailed: " + returnCode + ", message: " + message);
        if (returnCode == 32758)
        {
            if (isAdmin)
            {
                // game does not exist, meaning that room likely expired, need to create new room
                RoomOptions options = new RoomOptions { MaxPlayers = Constants.MAX_PLAYERS_IN_ROOM, PlayerTtl = 1000, EmptyRoomTtl = -1 };

                Debug.Log("creating room with name " + RoomNameToJoin);
                PhotonNetwork.CreateRoom(RoomNameToJoin, options, null);
            }
            else
            {
                ShowErrorPopup("Please wait for facilitator to start the game before joining.");
            }
        }
        else if (returnCode == 32746)
        {
            ShowErrorPopup("User is already in game. Please check with the facilitator that you are using the correct username.");
        }
        else if (returnCode == 32749)
        {
            Debug.Log("rejoining room");
            PhotonNetwork.RejoinRoom(RoomNameToJoin);
        }
        else
        {
            // some other error, send user back to the respective panel
            if (isAdmin)
            {
                SetActivePanel(AdminSelectionPanel.name);
            }
            else
            {
                SetActivePanel(SelectionPanel.name);
            }
        }
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        string roomName = "Room " + UnityEngine.Random.Range(1000, 10000);

        RoomOptions options = new RoomOptions { MaxPlayers = 8 };

        PhotonNetwork.CreateRoom(roomName, options, null);
    }

    public override void OnJoinedRoom()
    {
        Debug.Log("OnJoinedRoom");
        //if (GameDataManager.Instance.gameData != null && GameDataManager.Instance.gameData.started_at > 0)
        if (isGameStarted || isGameExists)
        {
            // game has already started, reconnect
            Debug.Log("Reconnecting");
            Debug.Log(PhotonNetwork.CurrentRoom.PlayerCount);

            if (PhotonNetwork.CurrentRoom.PlayerCount == 1)
            {
                // only player in room, need to load level again
                if (isAdmin)
                {
                    PhotonNetwork.LoadLevel("MainScene");
                }

                // non admin need to wait for admin to start up game again
            }
            else
            {
                // check if local player is in player data
                if (!isAdmin && GameDataManager.Instance.playerDict.ContainsKey(PhotonNetwork.LocalPlayer.NickName))
                {
                    PhotonNetwork.LocalPlayer.SwitchTeam(GameDataManager.Instance.playerDict[PhotonNetwork.LocalPlayer.NickName].team.ToString());
                }
                PhotonNetwork.IsMessageQueueRunning = false;
                SceneManager.LoadScene("MainScene");
            }

            return;
        }

        // skip all this to create game directly
        /*
        isPlayerReady = false;
        ReadyButtonText.text = "READY";

        SetActivePanel(InsideRoomPanel.name);

        if (playerListEntries == null)
        {
            playerListEntries = new Dictionary<int, GameObject>();
        }

        int redPlayerCount = 0;
        int bluePlayerCount = 0;

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            GameObject entry;

            object isPlayerAdmin;
            p.CustomProperties.TryGetValue(Constants.IS_ADMIN, out isPlayerAdmin);

            if ((bool)isPlayerAdmin)
            {
                entry = Instantiate(FacilitatorListingPrefab);
                entry.transform.SetParent(FacilitatorListingPanel.transform);
            }
            else
            {
                if (p == PhotonNetwork.LocalPlayer)
                {
                    continue;
                }

                Debug.Log(p.NickName);
                entry = Instantiate(PlayerListingPrefab);

                if (p.GetPhotonTeam().Name.ToUpper() == "RED")
                {
                    entry.transform.SetParent(RoomRedTeamPanel.transform);
                    redPlayerCount += 1;
                }
                else if (p.GetPhotonTeam().Name.ToUpper() == "BLUE")
                {
                    entry.transform.SetParent(RoomBlueTeamPanel.transform);
                    bluePlayerCount += 1;
                }

                object playerRole;
                if (p.CustomProperties.TryGetValue(Constants.PLAYER_ROLE, out playerRole))
                {
                    entry.GetComponent<PlayerListing>().SetPlayerRole((int)playerRole);
                }
            }

            entry.transform.localScale = Vector3.one;
            entry.GetComponent<PlayerListing>().Initialize(p.ActorNumber, p.NickName, p);

            object isPlayerReady;
            if (p.CustomProperties.TryGetValue(Constants.PLAYER_READY, out isPlayerReady))
            {
                entry.GetComponent<PlayerListing>().SetPlayerReady((bool)isPlayerReady);
            }

            playerListEntries.Add(p.ActorNumber, entry);
        }

        if (!isAdmin)
        {
            // default to team red
            // TODO: Check if team red is full, if yes put in team blue
            if (redPlayerCount < Constants.MAX_TEAM_PLAYERS)
            {
                // red team not full yet, can join
                ForceJoinTeam("RED");
            }
            else if (bluePlayerCount < Constants.MAX_TEAM_PLAYERS)
            {
                // blue team not full yet, can join
                ForceJoinTeam("BLUE");
            }
            else
            {
                // both full, kick player out
                PhotonNetwork.LeaveRoom();
            }
        }
        else
        {
            PhotonNetwork.LocalPlayer.SwitchTeam("NEUTRAL");
        }

        StartGameButton.gameObject.SetActive(isAdmin);
        StartGameButton.SetInteractable(CheckPlayersReady());
        ToRedButton.gameObject.SetActive(!isAdmin);
        ToBlueButton.gameObject.SetActive(!isAdmin);

        PhotonNetwork.AutomaticallySyncScene = true;

        Hashtable props = new Hashtable
            {
                {Constants.PLAYER_LOADED_LEVEL, false}
            };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        */

        if (isAdmin && !isGameExists)
        {
            PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.LoadLevel("MainScene");
            /*
            StartCoroutine(AddPlayersToDB(
                () =>
                {
                    PhotonNetwork.LoadLevel("MainScene");
                }));
            */
        }
        else
        {
            // do nothing
        }

    }

    public void OnPlayerJoinedTeam(Player player, PhotonTeam team)
    {
        Debug.Log("OnPlayerJoinedTeam");
        if (playerListEntries == null || playerListEntries.ContainsKey(player.ActorNumber))
        {
            return;
        }

        GameObject entry = Instantiate(PlayerListingPrefab);

        if (team.Name.ToUpper() == "RED")
        {
            entry.transform.SetParent(RoomRedTeamPanel.transform);
        }
        else if (team.Name.ToUpper() == "BLUE")
        {
            entry.transform.SetParent(RoomBlueTeamPanel.transform);
        }

        entry.transform.localScale = Vector3.one;
        entry.GetComponent<PlayerListing>().Initialize(player.ActorNumber, player.NickName, player);

        playerListEntries.Add(player.ActorNumber, entry);
    }

    public void OnPlayerLeftTeam(Player player, PhotonTeam team)
    {
        Debug.Log("OnPlayerLeftTeam");

        if (playerListEntries == null || !playerListEntries.ContainsKey(player.ActorNumber))
        {
            return;
        }

        Destroy(playerListEntries[player.ActorNumber].gameObject);
        playerListEntries.Remove(player.ActorNumber);
    }

    public override void OnLeftRoom()
    {
        SetActivePanel(SelectionPanel.name);

        if (playerListEntries != null)
        {
            foreach (GameObject entry in playerListEntries.Values)
            {
                Destroy(entry.gameObject);
            }

            playerListEntries.Clear();
            playerListEntries = null;
        }

        isPlayerReady = false;

        GameDataManager.Instance.ResetData();

        Hashtable prop = new Hashtable
        {
            {Constants.PLAYER_READY, false},
            {Constants.PLAYER_ROLE, -1 }
        };

        PhotonNetwork.LocalPlayer.SetCustomProperties(prop);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log("OnPlayerEnteredRoom");
        GameObject entry;

        // TOOD: Find another way to tell that player is admin
        if (newPlayer.NickName.Contains("admin"))
        {
            entry = Instantiate(FacilitatorListingPrefab);
            entry.transform.SetParent(FacilitatorListingPanel.transform);
            entry.transform.localScale = Vector3.one;
            entry.GetComponent<PlayerListing>().Initialize(newPlayer.ActorNumber, newPlayer.NickName, newPlayer);
        }
        else
        {
            return;
        }

        playerListEntries.Add(newPlayer.ActorNumber, entry);

        StartGameButton.SetInteractable(CheckPlayersReady());
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (!playerListEntries.ContainsKey(otherPlayer.ActorNumber))
        {
            return;
        }

        Destroy(playerListEntries[otherPlayer.ActorNumber].gameObject);
        playerListEntries.Remove(otherPlayer.ActorNumber);

        StartGameButton.SetInteractable(CheckPlayersReady());
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (PhotonNetwork.LocalPlayer.ActorNumber == newMasterClient.ActorNumber)
        {
            StartGameButton.SetInteractable(CheckPlayersReady());
        }
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        Debug.Log("OnPlayerPropertiesUpdate");

        if (playerListEntries == null)
        {
            playerListEntries = new Dictionary<int, GameObject>();
        }

        GameObject entry;
        if (playerListEntries.TryGetValue(targetPlayer.ActorNumber, out entry))
        {
            object isPlayerReady;
            if (changedProps.TryGetValue(Constants.PLAYER_READY, out isPlayerReady))
            {
                entry.GetComponent<PlayerListing>().SetPlayerReady((bool)isPlayerReady);
            }

            object playerRole;
            if (changedProps.TryGetValue(Constants.PLAYER_ROLE, out playerRole))
            {
                entry.GetComponent<PlayerListing>().SetPlayerRole((int)playerRole);
            }
        }

        StartGameButton.SetInteractable(CheckPlayersReady());
    }

    #endregion

    #region UI CALLBACKS

    public void OnBackButtonClicked()
    {
        if (PhotonNetwork.InLobby)
        {
            PhotonNetwork.LeaveLobby();
        }

        SetActivePanel(SelectionPanel.name);
    }

    public void OnCreateRoomButtonClicked()
    {
        // for now we skip the room creation screen
        /*
        string roomName = RoomNameInputField.text;
#if DEBUG_ROOM
        roomName = overrideRoomName;
#endif
        roomName = (roomName.Equals(string.Empty)) ? "Room " + Random.Range(1000, 10000) : roomName;
        */

        APIHelper.Instance.AddGame(RoomNameToJoin,
            (successString) =>
            {
                RoomOptions options = new RoomOptions { MaxPlayers = Constants.MAX_PLAYERS_IN_ROOM, PlayerTtl = 1000, EmptyRoomTtl = -1 };
                Debug.Log("creating room with name " + gameId);
                PhotonNetwork.CreateRoom(RoomNameToJoin, options, null);
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
    }

    public void OnLeaveGameButtonClicked()
    {
        PhotonNetwork.LocalPlayer.LeaveCurrentTeam();
        PhotonNetwork.LeaveRoom();
    }

    public void OnLoginButtonClicked()
    {
        string playerName = PlayerNameInput.text;

        if (!playerName.Equals(""))
        {
            PlayerPrefs.SetString(Constants.PLAYER_NAME_KEY, playerName);
            PlayerPrefs.SetString(Constants.ROOM_NAME_KEY, RoomNameInput.text);

            Hashtable props;

            if ((Constants.env == "dev" && playerName.IndexOf("admin")>-1) || PasswordInput.text == Constants.ADMIN_PASSWORD)
            {
                isAdmin = true;
                props = new Hashtable
                {
                    {Constants.IS_ADMIN, true}
                };
            }
            else if (Constants.env == "dev" || PasswordInput.text == Constants.TRAINEE_PASSWORD)
            {
                isAdmin = false;
                props = new Hashtable
                {
                    {Constants.IS_ADMIN, false}
                };
            }
            else
            {
                ShowErrorPopup("Password is invalid.");
                return;
            }

            PhotonNetwork.LocalPlayer.NickName = playerName;
            PhotonNetwork.AuthValues = new AuthenticationValues(playerName);
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
            PhotonNetwork.ConnectUsingSettings();

            // set buttons uninteractable to prevent accidental clicking before check game exists
            AdminJoinRoomButton.SetInteractable(false);
            AdminCreateRoomButton.SetInteractable(false);
            JoinRoomButton.SetInteractable(false);
        }
        else
        {
            Debug.LogError("Player Name is invalid.");
        }
    }

    public void OnRoomListButtonClicked()
    {
        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }

        SetActivePanel(RoomListPanel.name);
    }

    public void OnStartGameButtonClicked()
    {
        Debug.Log("OnStartGameButtonClicked");
#if ALLOW_EMPTY
#else
        if (RoomRedTeamPanel.transform.childCount == 0 && RoomBlueTeamPanel.transform.childCount == 0)
        {
            GameUtils.ShowSuccessPopup("Can't start a game without any player!", "Error");
            return;
        }
#endif
        if (isAdmin)
        {
            PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
        }

        PhotonNetwork.LoadLevel("MainScene");
        /*
        StartCoroutine(AddPlayersToDB(
            () =>
            {
                PhotonNetwork.LoadLevel("MainScene");
            }));
        */
    }

    public void OnJoinRoomButtonClicked()
    {
        if (!isAdmin && GameDataManager.Instance.playerDict != null && !GameDataManager.Instance.playerDict.ContainsKey(PlayerPrefs.GetString(Constants.PLAYER_NAME_KEY)))
        {
            ShowErrorPopup("Account does not belong to game!\nPlease login with a different account and try again.");
            return;
        }

        PhotonNetwork.JoinRoom(RoomNameToJoin);
    }

    public void OnReadyButtonClicked()
    {
        isPlayerReady = !isPlayerReady;
        Hashtable props = new Hashtable() { { Constants.PLAYER_READY, isPlayerReady } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);

        if (isPlayerReady)
        {
            ReadyButtonText.text = "UNREADY";
        }
        else
        {
            ReadyButtonText.text = "READY";
        }
    }

    public void OnLogoutButtonClicked()
    {
        PhotonNetwork.LeaveLobby();
        PhotonNetwork.Disconnect();
    }

    /// <summary>
    /// Switch player to RED or BLUE team.
    /// </summary>
    /// <param name="isRed"></param>
    public void SwitchTeam(bool isRed)
    {
        object isPlayerReady;
        if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(Constants.PLAYER_READY, out isPlayerReady))
        {
            // player should not be able to switch team when they are "ready"
            if ((bool)isPlayerReady)
            {
                return;
            }
        }

        if (isRed)
        {
            if (PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper() == "BLUE")
            {
                PhotonNetwork.LocalPlayer.SwitchTeam("RED");
                ToRedButton.SetText("joined");
                ToBlueButton.SetText("join");
                ToRedButton.SetInteractable(false);
                ToBlueButton.SetInteractable(true);
            }
        }
        else
        {
            if (PhotonNetwork.LocalPlayer.GetPhotonTeam().Name.ToUpper() == "RED")
            {
                PhotonNetwork.LocalPlayer.SwitchTeam("BLUE");
                ToRedButton.SetText("join");
                ToBlueButton.SetText("joined");
                ToRedButton.SetInteractable(true);
                ToBlueButton.SetInteractable(false);
            }
        }
    }

    #endregion


    /// <summary>
    /// Add player data of all players to database
    /// </summary>
    /// <param name="callback"></param>
    /// <returns></returns>
    IEnumerator AddPlayersToDB(Action callback)
    {
        int numPlayersAdded = 0;
        int numPlayersToAdd = (Constants.NUM_PLN_PER_TEAM + Constants.NUM_AD_PER_TEAM + Constants.NUM_CAO_PER_TEAM + Constants.NUM_BC_PER_TEAM + Constants.NUM_GC_PER_TEAM) * 2;

        // auto generate players instead
        /*
        for (int i = 0; i < RoomRedTeamPanel.transform.childCount; i++)
        {
            PlayerListing playerListing = RoomRedTeamPanel.transform.GetChild(i).GetComponent<PlayerListing>();
            APIHelper.Instance.AddPlayer(RoomNameToJoin, playerListing.PlayerName, 0, playerListing.Role,
                () =>
                {
                    Debug.Log("Red Player added");
                    numPlayersAdded += 1;
                },
                (failureString) =>
                {
                    Debug.Log(failureString);
                });
        }

        for (int i = 0; i < RoomBlueTeamPanel.transform.childCount; i++)
        {
            PlayerListing playerListing = RoomBlueTeamPanel.transform.GetChild(i).GetComponent<PlayerListing>();
            APIHelper.Instance.AddPlayer(RoomNameToJoin, playerListing.PlayerName, 1, playerListing.Role,
                () =>
                {
                    Debug.Log("Blue Player added");
                    numPlayersAdded += 1;
                },
                (failureString) =>
                {
                    Debug.Log(failureString);
                });
        }

        yield return new WaitUntil(() => numPlayersAdded == RoomBlueTeamPanel.transform.childCount + RoomRedTeamPanel.transform.childCount);
        */

        for (int i = 0; i < Constants.NUM_PLN_PER_TEAM; i++)
        {
            APIHelper.Instance.AddPlayer(RoomNameToJoin, "RED_PLN_" + (i + 1).ToString(), 0, PlayerRole.PLANNER,
            () =>
            {
                Debug.Log("Red Planner added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });

            APIHelper.Instance.AddPlayer(RoomNameToJoin, "BLU_PLN_" + (i + 1).ToString(), 1, PlayerRole.PLANNER,
            () =>
            {
                Debug.Log("Blue Planner added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
        }

        for (int i = 0; i < Constants.NUM_AD_PER_TEAM; i++)
        {
            APIHelper.Instance.AddPlayer(RoomNameToJoin, "RED_AD_" + (i + 1).ToString(), 0, PlayerRole.UNIT_COMMANDER,
            () =>
            {
                Debug.Log("Red AD added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });

            APIHelper.Instance.AddPlayer(RoomNameToJoin, "BLU_AD_" + (i + 1).ToString(), 1, PlayerRole.UNIT_COMMANDER,
            () =>
            {
                Debug.Log("Blue AD added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
        }

        for (int i = 0; i < Constants.NUM_CAO_PER_TEAM; i++)
        {
            APIHelper.Instance.AddPlayer(RoomNameToJoin, "RED_CAO_" + (i + 1).ToString(), 0, PlayerRole.UNIT_COMMANDER,
            () =>
            {
                Debug.Log("Red CAO added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });

            APIHelper.Instance.AddPlayer(RoomNameToJoin, "BLU_CAO_" + (i + 1).ToString(), 1, PlayerRole.UNIT_COMMANDER,
            () =>
            {
                Debug.Log("Blue CAO added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
        }

        for (int i = 0; i < Constants.NUM_BC_PER_TEAM; i++)
        {
            APIHelper.Instance.AddPlayer(RoomNameToJoin, "RED_BC_" + (i + 1).ToString(), 0, PlayerRole.BASE_COMMANDER,
            () =>
            {
                Debug.Log("Red BC added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });

            APIHelper.Instance.AddPlayer(RoomNameToJoin, "BLU_BC_" + (i + 1).ToString(), 1, PlayerRole.BASE_COMMANDER,
            () =>
            {
                Debug.Log("Blue BC added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
        }

        for (int i = 0; i < Constants.NUM_GC_PER_TEAM; i++)
        {
            APIHelper.Instance.AddPlayer(RoomNameToJoin, "RED_GC_" + (i + 1).ToString(), 0, PlayerRole.BASE_COMMANDER,
            () =>
            {
                Debug.Log("Red GC added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });

            APIHelper.Instance.AddPlayer(RoomNameToJoin, "BLU_GC_" + (i + 1).ToString(), 1, PlayerRole.BASE_COMMANDER,
            () =>
            {
                Debug.Log("Blue GC added");
                numPlayersAdded += 1;
            },
            (failureString) =>
            {
                Debug.Log(failureString);
            });
        }

        yield return new WaitUntil(() => numPlayersAdded == numPlayersToAdd);

        callback();
    }

    /// <summary>
    /// Checks if game with input room name exists in database, returns true or false in callback.
    /// </summary>
    /// <param name="callback"></param>
    public void CheckGameExists(Action<bool> callback)
    {
        APIHelper.Instance.GetGameInfoById(PlayerPrefs.GetString(Constants.ROOM_NAME_KEY), PhotonNetwork.LocalPlayer.NickName,
            (respString) =>
            {
                JObject resp = JObject.Parse(respString);
                if (resp.Count == 0)
                {
                    // there is no game
                    callback.Invoke(false);
                }
                else
                {
                    /*
                    JToken pData;
                    resp.TryGetValue("players", out pData);
                    GameDataManager.Instance.SetPlayerDict(pData);
                    */

                    isGameExists = true;

                    /*
                    // check if player exists
                    if (resp["has_player"] != null && resp["has_player"].ToObject<bool>() == true)
                    {
                        isPlayerExists = true;
                    }
                    else
                    {
                        isPlayerExists = false;
                    }
                    */

                    // check if game has started
                    if (resp["started_at"] != null && resp["started_at"].ToObject<long>() > 0)
                    {
                        isGameStarted = true;
                    }
                    else
                    {
                        isGameStarted = false;
                    }

                    callback.Invoke(true);
                }
            },
            (failureString) =>
            {
                callback.Invoke(false);
            });

        /*
        GameDataManager.Instance.DownloadGameData(RoomNameToJoin,
            () =>
            {
                callback.Invoke(true);
            },
            (failureString) =>
            {
                callback.Invoke(false);
            }
            );
        */
    }

    /// <summary>
    /// Check if all players in the room are ready for the game to start
    /// </summary>
    /// <returns>True if all players have Constants.PLAYER_READY set to true in custom properties, false otherwise.</returns>
    private bool CheckPlayersReady()
    {
        if (!isAdmin)
        {
            return false;
        }

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            object isPlayerReady;
            if (p.CustomProperties.TryGetValue(Constants.PLAYER_READY, out isPlayerReady))
            {
                if (!(bool)isPlayerReady)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Sets ready game button to be active or inactive.
    /// </summary>
    /// <param name="isActive"></param>
    public void SetReadyGameButtonActive(bool isActive)
    {
        if (isAdmin)
        {
            return;
        }

        ReadyButtonText.text = "ready";
        ReadyGameButton.SetInteractable(isActive);
    }

    /// <summary>
    /// Sets a panel active based on name, and sets every other panel inactive
    /// </summary>
    /// <param name="activePanel"></param>
    public void SetActivePanel(string activePanel)
    {
        LoginPanel.SetActive(activePanel.Equals(LoginPanel.name));
        SelectionPanel.SetActive(activePanel.Equals(SelectionPanel.name));
        AdminSelectionPanel.SetActive(activePanel.Equals(AdminSelectionPanel.name));
        CreateRoomPanel.SetActive(activePanel.Equals(CreateRoomPanel.name));
        RoomListPanel.SetActive(activePanel.Equals(RoomListPanel.name));    // UI should call OnRoomListButtonClicked() to activate this
        InsideRoomPanel.SetActive(activePanel.Equals(InsideRoomPanel.name));
    }

    /// <summary>
    /// Check a particular team to see if the planner role is taken already (based on Photon player custom properties)
    /// </summary>
    /// <param name="team">PhotonTeam to check</param>
    /// <returns>True if planner role is available in team, false otherwise.</returns>
    public bool CheckPlannerRoleAvailable(PhotonTeam team)
    {
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p == PhotonNetwork.LocalPlayer)
            {
                continue;
            }

            if (p.GetPhotonTeam() != team)
            {
                continue;
            }

            object playerRole;
            if (p.CustomProperties.TryGetValue(Constants.PLAYER_ROLE, out playerRole))
            {
                if ((PlayerRole)playerRole == PlayerRole.PLANNER)
                {
                    return false;
                }
            }
        }

        return true;
    }

    void ForceJoinTeam(string teamName)
    {
        if (PhotonNetwork.LocalPlayer.GetPhotonTeam() == null)
        {
            PhotonNetwork.LocalPlayer.JoinTeam(teamName);
        }
        else
        {
            PhotonNetwork.LocalPlayer.SwitchTeam(teamName);
        }
    }

    void ShowErrorPopup(string errorString = "")
    {
        UIPopup errorPopup = UIPopupManager.GetPopup(Constants.ERROR_POPUP_NAME);
        errorPopup.Data.Labels[1].GetComponent<TextMeshProUGUI>().text = errorString;
        errorPopup.HideOnAnyButton = true;
        UIPopupManager.AddToQueue(errorPopup);
    }
}

