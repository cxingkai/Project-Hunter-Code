using Newtonsoft.Json.Linq;
using Photon.Pun;
using System;
using System.Linq;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Class for projectiles in the scene
/// </summary>
public class Munition : MonoBehaviour
{
    [HideInInspector]
    public string id;
    public MunitionData data;
    [SerializeField]
    SpriteRenderer munitionSprite;

    TMP_Text infoField;

    /// <summary>
    /// localposition of the attacker when this munition is launched
    /// </summary>
    Vector3 origin;
    string targetUnitId;
    Interactable target;
    string launchedBy;
    float launchTime;
    float impactTime;
    Vector3 dest;
    UnitTeam team;
    float threshold = 0.1f;
    int frameIdx = 10;

    protected PhotonView pv;

    float CurrTime { get => GameManager.Instance.currTime; }


    void OnEnable()
    {
        if (UnitManager.Instance != null)
        {
            transform.SetParent(UnitManager.Instance.unitPlaneContainer);
        }
        pv = GetComponent<PhotonView>();
        infoField = GetComponentInChildren<TMP_Text>();
    }

    void FixedUpdate()
    {
        frameIdx++;

        // if the target unit disappears or has 0 hp, or if target is radar unit and is redeploying, destroy self
        if (target == null || target.Integrity == 0 ||
            (target is Unit && !UnitManager.Instance.allUnits.ContainsKey(targetUnitId)) ||
            (target is Building && !UnitManager.Instance.allBuildings.ContainsKey(targetUnitId)) || 
            (target is RadarUnit && ((RadarUnit)target).IsRedeploying))
        {
            if (PhotonNetwork.IsMasterClient)
            {
                APIHelper.Instance.DeleteMunition(PhotonNetwork.CurrentRoom.Name, id);
            }
            Destroy(gameObject);
            UnitManager.Instance.allMunition.Remove(this.id);
        }
        else
        {
            //get destination 
            if (target is Building)
            {
                // do nothing
            }
            else
            {
                dest = target.transform.localPosition;

                if (frameIdx >= 10)
                {
                    transform.localEulerAngles = new Vector3(0, -Mathf.Atan2(dest.z - transform.localPosition.z, dest.x - transform.localPosition.x) * 180f / Mathf.PI + 90f);
                    frameIdx = 0;
                }

            }

            transform.localPosition = origin + (dest - origin) / (impactTime - launchTime) * (CurrTime - launchTime);
            transform.localPosition = new Vector3(transform.localPosition.x, Constants.AIRUNIT_POSY, transform.localPosition.z);

            // make info text always follow below the unit regardless of scale and position
            infoField.gameObject.transform.eulerAngles = new Vector3(90, 0, 0);
            infoField.gameObject.transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.7f * infoField.transform.parent.localScale.z);

            //evaluate impact
            if (impactTime <= CurrTime)
            {   //munitio reached target
                #region master client calculate if hit and tell peers to take damage
                if (PhotonNetwork.IsMasterClient) { 
                
                    float dodgeChance = 0f;
                    Unit targetUnit = target as Unit;
                    if (targetUnit != null)
                    {
                        dodgeChance = targetUnit.Data.dodgeChance;
                        //check if CM is charged
                        if (targetUnit.TriggerCM(data.guiding)) {
                            dodgeChance += 0.1f; //https://docs.google.com/spreadsheets/d/16ML_MYsbLTi83-Kdsxj7odjWDXbgUfFrCkMCkSp2XCM/edit#gid=611856860&range=H4
                        }
                    }
                    float finalHitChance = data.hitChance - dodgeChance;
                    if (Random.Range(0, 1.0f) < finalHitChance)
                    {
                        //hit
                        Debug.Log("HIT " + infoField.text + $"\nFinal hit chance was {finalHitChance}");
                        target.TakeDamage(data.dmg, GameManager.Instance.currTime);
                    }
                    else
                    {
                        Debug.Log("MISSED HIT " + $"\nFinal hit chance was {finalHitChance}");
                        target.MissHit();
                    }
                }
                #endregion master client calculate if hit and tell peers to take damage
                if (PhotonNetwork.IsMasterClient)
                {
                    APIHelper.Instance.DeleteMunition(PhotonNetwork.CurrentRoom.Name, id);
                }
                Destroy(gameObject); //destroy munition self
                UnitManager.Instance.allMunition.Remove(this.id);
            }

        }
    }


    /// <summary>
    /// Set munition target and speed. Called after <see cref="OnEnable"/>
    /// </summary>
    /// <param name="target">Unit targeted by munition</param>
    /// <param name="speed">Speed that munition is flying at</param>
    public void Initialize(string thisId, string munitionType, string attackerId, string targetId, UnitTeam team, float originX, float originZ, float launchTime, float impactTime)
    {
        this.id = thisId;
        this.data = GameDataManager.Instance.allMunitionData[munitionType];
        this.targetUnitId = targetId;
        this.target = UnitManager.Instance.AllInteractables.ContainsKey(targetUnitId) ? UnitManager.Instance.AllInteractables[targetUnitId] : null;
        this.origin = new Vector3(originX, Constants.AIRUNIT_POSY, originZ);
        this.transform.localPosition = origin;
        this.launchedBy = attackerId;
        this.launchTime = launchTime;
        this.impactTime = impactTime;
        this.team = team;

        if (this.target == null)
        {
            Destroy(this.gameObject);
        }

        if (target is Building)
        {
            dest = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(target.transform.position);
            transform.localEulerAngles = new Vector3(0, -Mathf.Atan2(dest.z - transform.localPosition.z, dest.x - transform.localPosition.x) * 180f / Mathf.PI + 90f);
        }

        UpdateInfoDisplay();

        if (UnitManager.Instance.AllInteractables.ContainsKey(attackerId))
        {
            Unit attacker = UnitManager.Instance.AllInteractables[attackerId] as Unit;
            // harpy will destroy attacker too
            if (attacker.Data.name == "Harpy" && data.name == "Harpy")
            {
                //harpy will lose all of its health
                attacker.TakeDamage(attacker.Integrity, GameManager.Instance.currTime);
            }
        }

        munitionSprite.color = team == UnitTeam.RED ? UnitManager.Instance.redTeamColor : UnitManager.Instance.blueTeamColor;

        UnitManager.Instance.allMunition.Add(this.id, this);
    }

    public JObject ToSerializedJObject()
    {
        JObject copy = new JObject();
        copy.Add(new JProperty("id", id));
        copy.Add(new JProperty("origin_x", origin.x.ToString("0.00")));
        copy.Add(new JProperty("origin_z", origin.z.ToString("0.00")));
        copy.Add(new JProperty("target_unit_id", targetUnitId));
        copy.Add(new JProperty("launchTime", launchTime));
        copy.Add(new JProperty("launchBy", launchedBy));
        copy.Add(new JProperty("impactTime", impactTime));
        copy.Add(new JProperty("team", (int)team));
        copy.Add(new JProperty("munitionType", data.name));
        // Debug.Log(copy);
        return copy;
    }

    void UpdateInfoDisplay()
    {
#if DEBUG_INFO
        infoField.text = $"{data.name}, {data.speed} knots, target: {targetUnitId}\nETA: {Math.Round(impactTime)}";
#else
        infoField.text = $"{data.name}";
#endif
    }


    /// <summary>
    /// PRC version of <see cref="Initialize(Unit, float)"/>
    /// </summary>
    /// <param name="target">Unit targeted by munition</param>
    /// <param name="speed">Speed that munition is flying at</param>
    [PunRPC]
    public void InitializeRPC(string id,
        string munitionDataKey,
        float originX,
        float originY,
        float originZ,
        string targetUnitId,
        string launchedBy,
        float launcheTime,
        float impactTime
    )
    {
        Debug.Log($"{id} {munitionDataKey} {originX} {originY} {originZ} {targetUnitId} {launchedBy} {launcheTime} {impactTime}");
        this.transform.localPosition = UnitManager.Instance.AllInteractables[launchedBy].transform.localPosition;
        this.id = id;
        data = GameDataManager.Instance.allMunitionData[munitionDataKey];
        origin = new Vector3(originX, originY, originZ);
        this.targetUnitId = targetUnitId;
        this.launchedBy = launchedBy;
        this.launchTime = launcheTime;
        this.impactTime = impactTime;
        UpdateInfoDisplay();
    }
 

}

[System.Serializable]
public class MunitionData
{
    public string name;
    public string description;
    public string munitionClass;
    public float hitChance;
    public float speed;
    public float range; // radius
    public int dmg;
    public GuidingType guiding;
    public bool isCountermeasure;
}

public enum GuidingType
{
    NONE = 0,
    RADAR = 1,
    IR = 2,
}
