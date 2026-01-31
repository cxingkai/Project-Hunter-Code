using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using TMPro;
using Doozy.Engine.UI;
using Photon.Pun.UtilityScripts;
using System.Linq;
using UnityEngine.UI;
using Toggle = UnityEngine.UI.Toggle;
using UnityEngine.UIElements;

public class ChatManager : MonoBehaviour
{
    public static ChatManager Instance;
    public TMP_InputField messageInput;
    public UIButton sendMessageBtn;
    public GameObject chatMessagePrefab;
    public ToggleGroup playerChannelToggleGroup;
    public ToggleGroup adminChannelToggleGroup;
    public Transform playerScrollViewGroup;
    public Transform adminScrollViewGroup;
    public Transform playerTeamChatMessageContainer;
    public Transform playerCommonChatMessageContainer;
    public Transform adminRedlandChatMessageContainer;
    public Transform adminBaurasiaChatMessageContainer;
    public Transform adminCommonChatMessageContainer;

    [HideInInspector]
    public bool isTyping;

    bool isAdmin { get { return GameManager.Instance.isAdmin; } }
    readonly string[] COLOR_CODES = { "#ffcc00", "#18ff00", "#f623c7", "#1ec4fb", "#fb5616" };
    Dictionary<string, string> nicknameColorMap = new Dictionary<string, string>();
    PhotonView pv;
    void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        // DontDestroyOnLoad(gameObject);
        Instance = this;
    }

    void Start()
    {
        pv = GetComponent<PhotonView>();
        sendMessageBtn.Button.onClick.AddListener(() =>
        {
            SendMessage();
            //clear input
            messageInput.text = "";
        });

        messageInput.onSelect.AddListener((s) => { isTyping = true; });
        messageInput.onSubmit.AddListener((s) =>
        {
            SendMessage();
            //clear input
            messageInput.text = "";
        }); //on return
        messageInput.onDeselect.AddListener((s) => { isTyping = false; });

        #region hide transforms based on player/admin
        /*
        isAdmin = true;
        try
        {
            if (PhotonNetwork.LocalPlayer.GetPhotonTeam().Name != "NEUTRAL")
            {
                isAdmin = false;
            }
        }
        catch { } //if photon not initialized, treat as if admin (e.g. only testing main scene)
        */

        playerChannelToggleGroup.gameObject.SetActive(!isAdmin);
        adminChannelToggleGroup.gameObject.SetActive(isAdmin);
        playerScrollViewGroup.gameObject.SetActive(!isAdmin);
        adminScrollViewGroup.gameObject.SetActive(isAdmin);
        #endregion hide transforms based on player/admin

        #region setup tab groups
        Toggle[] togs;
        ScrollRect[] srs;
        if (isAdmin)
        {
            togs = adminChannelToggleGroup.GetComponentsInChildren<Toggle>();
            srs = adminScrollViewGroup.GetComponentsInChildren<ScrollRect>();
        }
        else
        {
            togs = playerChannelToggleGroup.GetComponentsInChildren<Toggle>();
            srs = playerScrollViewGroup.GetComponentsInChildren<ScrollRect>();
        }

        srs.ToList().ForEach(sr => { Debug.Log(sr.gameObject); });
            foreach (var (tog, idx) in togs.Select((tog, idx) => (tog, idx)))
            {
                // Access `value` and `i` directly here.
                tog.onValueChanged.AddListener((isOn) =>
                {
                    //Debug.Log(idx);
                    srs[idx].gameObject.SetActive(isOn);
                });
                srs[idx].gameObject.SetActive(tog.isOn);
            }
        #endregion
    }


    /// <summary>
    /// callback to the send button. send rpc to everyone
    /// </summary>
    public void SendMessage()
    {
        if (messageInput.wasCanceled)
            return;
        //Debug.Log("SendMessage");
        string content = messageInput.text;
        string sendToChannel = PhotonNetwork.LocalPlayer.GetPhotonTeam().Name;
        if (isAdmin)
        {
            string[] allTeams = { "RED", "BLUE", "NEUTRAL" };
            int idx = adminChannelToggleGroup.ActiveToggles().ToList().First().transform.GetSiblingIndex();
            sendToChannel = allTeams[idx];
        }
        else if (playerChannelToggleGroup.ActiveToggles().ToList().First().transform.GetSiblingIndex() == 1)
        {
            //is common channel
            sendToChannel = "NEUTRAL";
        }

        pv.RPC("ReceiveMessageRPC", RpcTarget.All, content, sendToChannel, PhotonNetwork.LocalPlayer.NickName, GameDataManager.Instance.GetLocalPlayerTeam().ToString());

        messageInput.Select(); //refocus the input
    }

    /// <summary>
    /// handles the incoming message and renders
    /// </summary>
    /// <param name="msg"></param>
    /// <param name="channel"></param>
    /// <param name="speaker"></param>
    /// <param name="speakerTeam"></param>
    [PunRPC]
    void ReceiveMessageRPC(string msg, string channel, string speaker, string speakerTeam)
    {
        Debug.Log($"ReceiveMessageRPC {channel} {speaker}-{speakerTeam} {msg}");
        if (PhotonNetwork.LocalPlayer.GetPhotonTeam().Name != channel && !isAdmin && channel != "NEUTRAL")
        {
            //Debug.LogWarning("ignore msg");
            return;
        }
        string colorCode = "";
        if (nicknameColorMap.ContainsKey(speaker))
        {
            colorCode = nicknameColorMap[speaker];
        }
        else
        {
            colorCode = AllocateNewSpeakerColor(speaker);
        }
        Debug.Log($"{speaker} has color code {colorCode}");

        Transform container = playerTeamChatMessageContainer;
        if (isAdmin)
        {
            string[] allTeams = { "RED", "BLUE", "NEUTRAL" };
            int idx = allTeams.ToList().IndexOf(channel);
            Transform[] tms = { adminRedlandChatMessageContainer, adminBaurasiaChatMessageContainer, adminCommonChatMessageContainer };
            container = tms[idx];
            //Debug.Log(idx);
        }
        else if (channel == "NEUTRAL")
        {
            container = playerCommonChatMessageContainer;
        }
        if (container == playerCommonChatMessageContainer || container == adminCommonChatMessageContainer)
        {
            speaker += $"({speakerTeam})";
        }
        GameObject go = Instantiate(chatMessagePrefab, container);
        go.GetComponent<ChatMessage>().Init(speaker, colorCode, msg);
    }


    /// <summary>
    /// get the color code of a new speaker and add it to <see cref="nicknameColorMap"/>
    /// </summary>
    /// <param name="nickname"></param>
    /// <returns></returns>
    string AllocateNewSpeakerColor(string nickname)
    {
        //Debug.Log("AllocateNewSpeakerColor");
        int idx = nicknameColorMap.Values.Count;
        string thisColor = COLOR_CODES[idx % COLOR_CODES.Length];
        nicknameColorMap.Add(nickname, thisColor);
        return thisColor;
    }
}
