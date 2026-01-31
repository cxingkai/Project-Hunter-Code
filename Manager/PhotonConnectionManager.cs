using Doozy.Engine.UI;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using Photon.Realtime;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles photon callbacks in MainScene
/// </summary>
public class PhotonConnectionManager : MonoBehaviourPunCallbacks
{
    void Start()
    {
        PhotonNetwork.EnableCloseConnection = true; //allow masterclient to kickout other players
    }

    void Update()
    {
        /*
        if (!PhotonNetwork.IsConnected) 
        {
            GameManager.Instance.ShowHardErrorPopup("You have been disconnected!\nPlease login with the same username and try again.");
        }
        else if(PhotonNetwork.CurrentRoom == null || 
            (PhotonNetwork.IsMasterClient && !GameManager.Instance.isAdmin))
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
        }
        */
    }

    void OnApplicationQuit()
    {
        Debug.Log("OnApplicationQuit: pass master client to next admin or kick out everyone else in the room");
        RemoveAllOtherFromRoom();
        // PassMasterClient();
    }

    void OnApplicationPause()
    {
        Debug.Log("OnApplicationPause: pass master client to next admin or kick out everyone else in the room");
        RemoveAllOtherFromRoom();
        // PassMasterClient();
    }

    /// <summary>
    /// Pass master client to another admin, or kick everyone else in the room if there are no more admins
    /// </summary>
    void PassMasterClient()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        bool foundOtherAdmin = false;
        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            object isPlayerAdmin;
            p.CustomProperties.TryGetValue(Constants.IS_ADMIN, out isPlayerAdmin);

            if ((bool)isPlayerAdmin)
            {
                PhotonNetwork.SetMasterClient(p);
                foundOtherAdmin = true;
                break;
            }
            else
            {
                continue;
            }
        }

        if (!foundOtherAdmin)
        {
            RemoveAllOtherFromRoom();
        }
    }

    static void RemoveAllOtherFromRoom()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.IsOpen = false;
            foreach (Player player in PhotonNetwork.PlayerListOthers)
            {
                // Debug.Log(player.NickName);
                // this doesn't always work
                PhotonNetwork.CloseConnection(player);
                PhotonNetwork.SendAllOutgoingCommands();
            }
        }
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log("OnDisconnected:" + cause.ToString());
    }

    public override void OnLeftRoom()
    {
        Debug.Log("OnLeftRoom");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log("OnMasterClientSwitched " + newMasterClient.NickName);
    }

    public override void OnConnectedToMaster()
    { 
        Debug.Log("OnConnectedToMaster ");
    }
}
