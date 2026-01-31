using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Doozy.Engine.UI;


/// <summary>
/// script that handle the endgame screen
/// </summary>
public class EndScreen : MonoBehaviour
{
    [SerializeField]
    GameObject itemNumDisplayPrefab, ORBATBaseInfoDisplay, endResult, warning;
    [SerializeField]
    VerticalLayoutGroup airUnitInfoContainer, groundUnitInfoContainer, navalInfoContainer, baseInfoContainer, munitionInfoContainer;
    [SerializeField]
    ItemNumberDisplay fuelItemDisplay;

    PhotonView photonView;

    void Start()
    {
        photonView = GetComponent<PhotonView>();
    }

    /// <summary>
    /// display gamestate when game ended
    /// </summary>
    public void DisplayEndgameState()
    {
        photonView.RPC("DisplayEndgameStateRPC", RpcTarget.All);
        APIHelper.Instance.DelGameById(PhotonNetwork.CurrentRoom.Name);
    }

    /// <summary>
    /// RPC version of DisplayEndgameState()
    /// </summary>
    [PunRPC]
    public void DisplayEndgameStateRPC()
    {
        UIView.ShowView("End Screen");
        endResult.SetActive(true);
        warning.SetActive(false);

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
        foreach (BuildingGroup bg in GameManager.Instance.Allbasess.Values)
        {
            // admin sees all bases, player seens own bases
            if (GameDataManager.Instance.GetLocalPlayerTeam() == UnitTeam.NEUTRAL || GameDataManager.Instance.GetLocalPlayerTeam() == bg.Team)
            {
                BaseInfoOrbat orbatBase = Instantiate(ORBATBaseInfoDisplay, baseInfoContainer.transform).GetComponent<BaseInfoOrbat>();
                orbatBase.InitData(bg);
            }
        }
        #endregion

        // delete all storms
        UnitManager.Instance.DeleteAllStorms();
    }

    /// <summary>
    /// disconnect the photon and return to lobby scene
    /// </summary>
    public void LoadLobby()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }

        SceneManager.LoadScene("LobbyScene");
    }

}
