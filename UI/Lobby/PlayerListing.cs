using ExitGames.Client.Photon;
using UnityEngine;
using UnityEngine.UI;

using Photon.Realtime;
using Photon.Pun.UtilityScripts;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Handles Player Listing UI
/// </summary>
public class PlayerListing : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI PlayerNameText;

    public Image PlayerColorImage;
    public Image PlayerReadyImage;
    public TextMeshProUGUI roleText;
    public TMP_Dropdown roleDropdown;
    public TextMeshProUGUI roleDropdownLabel;
    public Image roleIcon;
    public Image highlightImage;

    [Header("Role sprites")]
    public Sprite UnitCommanderSprite;
    public Sprite BaseCommanderSprite;
    public Sprite PlannerSprite;

    [Header("Text materials")]
    public Material normalTextMaterial;
    public Material yellowTextMaterial;

    [Header("Colors")]
    public Color redTeamColor;
    public Color blueTeamColor;

    private int ownerId;
    private bool isPlayerReady;
    private Player player;

    public string PlayerName { get; protected set; }
    public PlayerRole Role { get; protected set; }

    public void OnEnable()
    {
        
    }

    public void Start()
    {
        if (PhotonNetwork.LocalPlayer.ActorNumber != ownerId)
        {
            // PlayerReadyButton.gameObject.SetActive(false);
        }
        else
        {
            Hashtable initialProps = new Hashtable() { { Constants.PLAYER_READY, isPlayerReady }};
            PhotonNetwork.LocalPlayer.SetCustomProperties(initialProps);
            PhotonNetwork.LocalPlayer.SetScore(0);

            /*
            PlayerReadyButton.onClick.AddListener(() =>
            {
                isPlayerReady = !isPlayerReady;
                SetPlayerReady(isPlayerReady);
                LobbyScript.Instance.ToRedButton.interactable = !isPlayerReady;
                LobbyScript.Instance.ToBlueButton.interactable = !isPlayerReady;

                Hashtable props = new Hashtable() { { Constants.PLAYER_READY, isPlayerReady } };
                PhotonNetwork.LocalPlayer.SetCustomProperties(props);

                if (PhotonNetwork.IsMasterClient)
                {
                    LobbyScript.Instance.LocalPlayerPropertiesUpdated();
                }
            });
            */

            if (roleDropdown == null)
            {
                return;
            }

            roleDropdown.onValueChanged.AddListener((newValue) =>
            {
                Hashtable props = new Hashtable() { { Constants.PLAYER_ROLE, newValue } };
                PhotonNetwork.LocalPlayer.SetCustomProperties(props);
            });
        }
    }

    public void OnDisable()
    {
        
    }

    public void Initialize(int playerId, string playerName, Player player)
    {
        ownerId = playerId;
        PlayerNameText.text = playerName;
        PlayerName = playerName;
        this.player = player;
        // PlayerColorImage.color = Constants.GetColor(player.GetPlayerNumber());

        if (roleText == null || roleDropdown == null)
        {
            return;
        }

        if (player == PhotonNetwork.LocalPlayer)
        {
            roleText.gameObject.SetActive(true);
            roleText.text = "Choose a role";
            roleText.fontMaterial = yellowTextMaterial;
            roleDropdown.gameObject.SetActive(true);
            roleDropdownLabel.gameObject.SetActive(false);
            highlightImage.enabled = true;
            LobbyScript.Instance.SetReadyGameButtonActive(false);
        }
        else
        {
            roleText.fontMaterial = normalTextMaterial;
            roleText.gameObject.SetActive(true);
            roleDropdown.gameObject.SetActive(false);
            highlightImage.enabled = false;
        }

        PlayerNameText.color = player.GetPhotonTeam().Name.ToUpper() == "RED" ? redTeamColor :
            (player.GetPhotonTeam().Name.ToUpper() == "BLUE" ? blueTeamColor : Color.white);
    }

    /// <summary>
    /// Defaults dropdown to first option (unit commander) when it is clicked for the first time
    /// </summary>
    public void OnDropdownClick()
    {
        roleText.gameObject.SetActive(false);
        roleDropdownLabel.gameObject.SetActive(true);
        if (roleIcon.enabled == false)
        {
            roleIcon.enabled = true;
            roleIcon.sprite = UnitCommanderSprite;
            roleDropdown.value = 0;
            roleDropdown.onValueChanged.Invoke(0);
        }
    }

    /// <summary>
    /// Changes UI to show that player is ready or not ready
    /// </summary>
    /// <param name="playerReady"></param>
    public void SetPlayerReady(bool playerReady)
    {
        // PlayerReadyButton.GetComponentInChildren<Text>().text = playerReady ? "Ready!" : "Ready?";
        PlayerReadyImage.enabled = playerReady;
        if (roleDropdown != null)
        {
            roleDropdown.interactable = !playerReady;
        }
    }

    /// <summary>
    /// Sets player role text and sprite based on role
    /// </summary>
    /// <param name="newRole"></param>
    public void SetPlayerRole(int newRole)
    {
        if (newRole < 0)
        {
            roleText.text = "Choosing...";
            roleIcon.sprite = null;

        }
        else
        {
            roleText.text = roleDropdown.options[newRole].text;

            switch ((PlayerRole)newRole)
            {
                case PlayerRole.UNIT_COMMANDER:
                    roleIcon.sprite = UnitCommanderSprite;
                    break;
                case PlayerRole.BASE_COMMANDER:
                    roleIcon.sprite = BaseCommanderSprite;
                    break;
                case PlayerRole.PLANNER:
                    roleIcon.sprite = PlannerSprite;
                    break;
                default:
                    roleIcon.sprite = null;
                    throw new System.Exception("No such role!");
            }

            Role = (PlayerRole)newRole;
        }

        LobbyScript.Instance.SetReadyGameButtonActive(newRole >= 0);
        roleIcon.enabled = newRole >= 0;
    }

    /// <summary>
    /// Removes or adds Planner to dropdown options depending on whether it is available
    /// </summary>
    public void RefreshDropdownOptions()
    {
        if (roleDropdown == null)
        {
            return;
        }

        int originalVal = roleDropdown.value;

        if (LobbyScript.Instance.CheckPlannerRoleAvailable(this.player.GetPhotonTeam()))
        {
            Debug.Log("Planner role available");
            roleDropdown.ClearOptions();
            roleDropdown.AddOptions(new List<string>() { "Unit Commander", "Base Commander", "Planner" });
            roleDropdown.SetValueWithoutNotify(originalVal);
        }
        else
        {
            Debug.Log("Planner role unavailable");
            roleDropdown.ClearOptions();
            roleDropdown.AddOptions(new List<string>() { "Unit Commander", "Base Commander"});
            roleDropdown.SetValueWithoutNotify(originalVal);
        }
    }
}

public enum PlayerRole
{
    UNIT_COMMANDER,
    BASE_COMMANDER,
    PLANNER
}
