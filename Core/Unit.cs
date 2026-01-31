using DG.Tweening;
using Doozy.Engine;
using Newtonsoft.Json;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;

[System.Serializable]
public enum UnitTeam
{
    RED = 0,
    BLUE = 1,
    NEUTRAL = 2
}


/// <summary>
/// Base class for spawnables, such as radar, gbad and planes
/// </summary>
public abstract class Unit : Interactable, IPunInstantiateMagicCallback
{
    public string id;
    public float dodgeChance; //this of radar unit is zero

    /// <summary>
    /// deprecated
    /// </summary>
    public SpriteRenderer rangeIndicator;
    public LineRenderer rangeCircleRenderer;
    // Number of rays for elevation detection. Use a bigger number to make it more sensitive.
    int numRays = 90;

    // protected Radar radar;
    [SerializeField]
    protected Radar radar;
    [SerializeField]
    protected VisualIdentifier visualIdentifier;

    public Radar Radar { get { return radar; } }
    public VisualIdentifier VisualIdentifier { get { return visualIdentifier; } }
    float visualRange;

    [SerializeField]
    public TMP_Text unitInfoField;
    [SerializeField]
    public SpriteRenderer missImage;

    [SerializeField]
    GameObject identifiedObj, unidentifiedObj;
    public Vector3 raycastPointLocation { get { return transform.parent.TransformPoint(transform.localPosition + new Vector3(0, -35f, 0)); } }

    public bool isRadarOn { get { return radar.isOn; } }
    public bool isOnTerrain { get; protected set; }

    public bool isInitialized = false;

    public bool isDetected { get; protected set; } = false;

    // protected List<int> possibleElevations;
    protected List<ElevatedTerrainCollider> overlappingTerrains; // in case there are multiple overlapping terrain

    Sequence missSequence;
    UnitTeam markedTeam = UnitTeam.NEUTRAL;
    List<Vector3> vertices = new List<Vector3>();

    public bool IsSelected { get => MouseController.Instance.SelectedUnits.Contains(this); }

    [SerializeField]
    CapsuleCollider detectionCollider;
    [SerializeField]
    Transform elevationRaycastTransform;

    public CapsuleCollider DetectionCollider { get { return detectionCollider; } }

    [SerializeField]
    public Elevation Elevation;

    int frameIdx = 10;
    bool setYPosition = false;

    /// <summary>
    /// intantiated photon network objects needs to only implement OnEnable() and OnDisable() https://doc.photonengine.com/en-us/pun/current/gameplay/instantiation
    /// </summary>
    void OnEnable()
    {
        //Debug.Log("Unit.OnEnable");
        if (UnitManager.Instance != null)
        {
            transform.SetParent(UnitManager.Instance.unitPlaneContainer);
        }
        rangeCircleRenderer.gameObject.SetActive(false);
        targetIndicator.gameObject.SetActive(false);
        overlappingTerrains = new List<ElevatedTerrainCollider>();

        onIntegrityChanged += EvaluateSelfDestruction;
    }

    protected virtual void Start()
    {
        //turn off radar indicator and become invisible if enemy
        if (!GameManager.Instance.isAdmin)
        {
            if (team != GameDataManager.Instance.GetLocalPlayerTeam())
            {
                radar.gameObject.SetActive(false);
                visualIdentifier.gameObject.SetActive(false);
                // BecomeVisible(false);
            }
        }
        // containedUnits = new List<ContainedUnitData>();
    }

    /// <summary>
    /// called after <see cref="OnEnable"/> , before <see cref="Start"/>
    /// </summary>
    /// <param name="info"></param>
    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        //transfer ownership to masterclient
        if (PhotonNetwork.IsMasterClient)
        {
            pv.TransferOwnership(PhotonNetwork.LocalPlayer);
        }
        object[] instantiationData = info.photonView.InstantiationData;
        id = (string)instantiationData[0];
        name = (string)instantiationData[1];
        team = (UnitTeam)instantiationData[2];
        float posX = (float)instantiationData[3];
        float posZ = (float)instantiationData[4];
        transform.localPosition = new Vector3(posX, Constants.AIRUNIT_POSY, posZ);
        float fuel = (float)instantiationData[5];
        float fuel_ts = (float)instantiationData[6];
        if (fuel > 0 && this is AirUnit)
        {
            ((AirUnit)this).prevFuelValue = fuel;
            ((AirUnit)this).prevFuelTime = fuel_ts;
        }

        Debug.Log("Unit.OnPhotonInstantiate " + name + " y=" + transform.localPosition.z);

        Data = GameDataManager.Instance.allInteractableData[id];
        // possibleElevations = new List<int>(Data.elevations);
        // elevation = possibleElevations.Contains(1) ? Elevation.LOW : Elevation.LANDED; //TODO check if correct with newest detection matrix
        elevation = Elevation.LOW;
        overlappingTerrains = new List<ElevatedTerrainCollider>();
        // meshRenderer.material = defaultMat;
        unitRenderer.color = defaultColor;
        if (this is RadarUnit)
        {
            unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color = team == UnitTeam.RED ? UnitManager.Instance.redTeamColor : UnitManager.Instance.blueTeamColor;
            //Debug.Log(unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color.ToString());
        }
        selectedBox?.SetActive(false);

        if (Data.spriteName != "")
        {
            unitRenderer.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(Data.spriteName);
        }

        AirUnitData adata = Data as AirUnitData;
        if (adata != null)
        {
            string es = elevation == Elevation.LANDED ? "Landed" : (
                elevation == Elevation.LOW ? "Airborne-Low" : "Airborne-High"
            );
#if DEBUG_INFO

            unitInfoField.text = $"{name}({Data.name})";
#else
            unitInfoField.text = Data.name;
#endif
            LoadSprite();
            //unitInfoField.text = $"{name}({Data.name}), {adata.speed} knots, {es}";
        }
        else
        {
            string es = elevation == Elevation.LOW ? "Ground" : "On Mountain";
#if DEBUG_INFO
            unitInfoField.text = $"{name}({Data.name}), {Data.unitClass}, {es}";
#else
            unitInfoField.text = Data.name;
#endif
        }

        if (!UnitManager.Instance.allUnits.ContainsKey(name))
        {
            UnitManager.Instance.allUnits.Add(name, this);
        }

        if (Data.HasRadar)
        {
            radar.Initialize(Data.radarRange, Data.radarAngle, this);
        }

        visualRange = this is AirUnit ? adata.visualRange : Constants.VISUAL_IDENTIFICATION_RANGE;
        visualIdentifier.Initialize(visualRange);

        bool isNewUnit = (bool)instantiationData[7];
        bool isLoadGame = (bool)instantiationData[8];

        missSequence = DOTween.Sequence();
        if (PhotonNetwork.IsMasterClient || isNewUnit || isLoadGame)
        {
            InitializeData(isNewUnit, isLoadGame);
        }

        // not sure if this works
        if (instantiationData[9] != null) 
        {
            munitionUsage = (Dictionary<string, int>)instantiationData[9];
        }

        // turn off radar for new units
        if (isNewUnit && Data.abilityNames.Contains(Constants.RADAR_TOGGLE_KEY))
        {
            TurnOffRadarRPC();
        }

        StartCoroutine(WaitInitialize());
        // Destroy(this.gameObject);
    }

    // for setting position/hp of unit upon reconnecting
    public virtual void InitializeData(bool isNewUnit = false, bool isLoadGame = false)
    {
        if (GameDataManager.Instance.unitDict != null)
        {
            if (GameDataManager.Instance.unitDict.ContainsKey(name))
            {
                UnitData ud = GameDataManager.Instance.unitDict[name];
                Debug.Log("InitializeData " + GameDataManager.Instance.unitDict.Count + " " + name + " " + ud.coord_x + " " + ud.coord_y);
                Integrity = ud.integrity;
                transform.localPosition = new Vector3(ud.coord_x, Constants.AIRUNIT_POSY, ud.coord_y);
                elevation = ud.elevation;
                ToggleRadarRPC(ud.is_radar_on);

                MarkTeamRPC((int)ud.marked_team);

                if (ud.munition_use != null)
                {
                    munitionUsage = new Dictionary<string, int>(ud.munition_use);
                }

                if (ud.casts != null)
                {
                    castingAbilities = new List<ActiveAbilityData>(ud.casts);

                    if (castingAbilities.Find(x => x.ability_name == Constants.REDEPLOY_NAME_KEY) != null)
                    {
                        // this.gameObject.SetActive(false);
                        this.transform.localPosition = new Vector3(99999, 99999, 99999);
                    }
                }
                
                containedUnits = new List<ContainedUnitData>();
                
                if (ud.contained_units != null)
                {
                    containedUnits = new List<ContainedUnitData>(ud.contained_units);
                    Debug.Log(containedUnits.Count);

                    foreach (ContainedUnitData containedUnitData in containedUnits)
                    {
                        float maxFuel = ((AirUnitData)GameDataManager.Instance.allInteractableData[containedUnitData.unit_type]).maxFuel;
                        if (containedUnitData.fuel >= maxFuel)
                        {
                            containedUnitData.refuel_at = -1;
                            containedUnitData.fuel = maxFuel;
                        }

                        containedUnitData.container_id = this.name;
                        containedUnitData.container_is_building = true;
                    }
                }
                
                
            }
            else if (!isNewUnit && !isLoadGame)
            {
                Debug.Log("Destroy");
                // unit dict does not contain unit so destroy
                Destroy(gameObject);
            }
        }

        // StartCoroutine(WaitInitialize());
        if (Time.timeScale == 0)
        {
            StartCoroutine(GameManager.Instance.SimulatePhysics());
        }

        if (elevation != Elevation.HIGH)
        {
            RefreshElevation();
        }
    }

    IEnumerator WaitInitialize()
    {
        yield return new WaitForFixedUpdate();
        isInitialized = true;
    }

    void OnDisable()
    {
        onIntegrityChanged -= EvaluateSelfDestruction;
    }

    protected override void FixedUpdate()
    {
        frameIdx++;

        if (!setYPosition)
        {
            // because photon somehow instantiates at wrong y position
            transform.localPosition = new Vector3(transform.localPosition.x, Constants.AIRUNIT_POSY, transform.localPosition.z);
            setYPosition = true;
        }

        if (frameIdx >= 2)
        {
            // make unit info text always follow below the unit regardless of scale and position
            unitInfoField.gameObject.transform.eulerAngles = new Vector3(90, 0, 0);
            unitInfoField.gameObject.transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z - 2f * unitInfoField.transform.parent.localScale.z);
            if (missImage != null)
            {
                missImage.gameObject.transform.eulerAngles = new Vector3(90, 0, 0);
                missImage.gameObject.transform.position = new Vector3(
                    transform.position.x,
                    transform.position.y + 5f * missImage.transform.parent.localScale.y,
                    transform.position.z + 0.275f * missImage.transform.parent.localScale.z
                    );
            }
            UpdateOwnershipText();
            frameIdx = 0;
        }

        UpdateVisibility();
        RefreshElevation();

        if (isStormed)
        {
            visualIdentifier.UpdateRange(visualRange / 2);
        }
        else
        {
            visualIdentifier.UpdateRange(visualRange);
        }

        base.FixedUpdate();
        Elevation = elevation;
        isDetected = false;
    }

    void UpdateOwnershipText()
    {
        if (pv.Owner == PhotonNetwork.MasterClient)
        {
            unitInfoField.text = Data.name;
        }
        else
        {
            unitInfoField.text = $"{Data.name}\n(Occupied by: {pv.Owner.NickName})";
        }
    }

    /// <summary>
    /// Show or hide sprites depending on whether unit is identified or detected
    /// </summary>
    void UpdateVisibility()
    {
        if (GameManager.Instance.isAdmin || team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            identifiedObj.SetActive(true);
            return;
        }

        // because unit is not detected in the first fixed update
        if (!isInitialized)
        {
            return;
        }

        // only master client should call API to reset marked team in backend
        if (this is AirUnit && PhotonNetwork.IsMasterClient && markedTeam != UnitTeam.NEUTRAL && !isDetected)
        {
            APIHelper.Instance.RemoveMarkUnit(PhotonNetwork.CurrentRoom.Name, name);
        }

        if (isDetected)
        {
            if (isIdentified)
            {
                identifiedObj.SetActive(true);
                unidentifiedObj.SetActive(false);
            }
            else
            {
                identifiedObj.SetActive(false);
                unidentifiedObj.SetActive(true);
            }
        }
        else
        {
            isIdentified = false;
            identifiedObj.SetActive(false);
            unidentifiedObj.SetActive(false);

            if (this is AirUnit)
            {
                MarkTeamRPC((int)UnitTeam.NEUTRAL);
            }

            // markedTeam = UnitTeam.NEUTRAL;
            // unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color = UnitManager.Instance.neutralPlaneColor;
        }
    }

    /// <summary>
    /// Visual change to the unit when mouse hovers over it
    /// </summary>
    public void OnMouseOver()
    {
        if (MouseController.Instance.mode == SelectionMode.ATTACK && !MouseController.Instance.SelectedUnits.Contains(this))
        {
            // meshRenderer.material = MouseController.Instance.IsTargetInRange(transform.position) ? selectedMat : defaultMat;
            // unitRenderer.color = MouseController.Instance.IsTargetInRange(transform.position) ? selectedColor : defaultColor;
            selectedBox?.SetActive(MouseController.Instance.IsTargetInRange(transform.position));
        }
        else if (MouseController.Instance.mode == SelectionMode.ABILITY_TARGET && !MouseController.Instance.SelectedUnits.Contains(this))
        {
            // meshRenderer.material = selectedMat;
            // unitRenderer.color = selectedColor;
            selectedBox?.SetActive(true);
        }
    }

    /// <summary>
    /// Visual change to the unit when mouse stops hovering over it
    /// </summary>
    public void OnMouseExit()
    {
        if (MouseController.Instance.mode == SelectionMode.ATTACK && !MouseController.Instance.SelectedUnits.Contains(this))
        {
            // meshRenderer.material = defaultMat;
            // unitRenderer.color = defaultColor;
            selectedBox?.SetActive(false);
        }
        else if (MouseController.Instance.mode == SelectionMode.ABILITY_TARGET && !MouseController.Instance.SelectedUnits.Contains(this))
        {
            // meshRenderer.material = defaultMat;
            // unitRenderer.color = defaultColor;
            selectedBox?.SetActive(false);
        }
    }

    /// <summary>
    /// Called when user attempts to select unit. If unit belongs to master client, 
    /// this means that no one is currently selecting it and ownership transfer to the user.
    /// If not, someone else is currently selecting the unit so the user cannot select it.
    /// </summary>
    /// <returns>True if user was able to get ownership of the unit, false otherwise.</returns>
    public bool RequestPhotonOwnership()
    {
        // This will only work properly when the room is created by a facilitator
        // When the object belongs to master client (facilitator) anyone can select it, if not it cannot be selected by other player
        if (pv.Owner == PhotonNetwork.MasterClient)
        {
            pv.TransferOwnership(PhotonNetwork.LocalPlayer);
            return true;
        }
        else if (pv.Owner == PhotonNetwork.LocalPlayer)
        {
            // already owned by player, do nothing
            return true;
        }
        else
        {
            return false;
        }
    }

    /// <summary>
    /// Reset ownership of the object to the master client, called when unit is deselected
    /// </summary>
    public void ResetPhotonOwnership()
    {
        pv.TransferOwnership(PhotonNetwork.MasterClient);
    }

    /// <summary>
    /// the units uses a munition to attack an interactable 
    /// </summary>
    /// <param name="mData">the Munition used</param>
    /// <param name="target">the target</param>
    public void Attack(MunitionData mData, Interactable target) { }

    /// <summary>
    /// the RPC version of <see cref="Attack(MunitionData, Interactable)"/>
    /// </summary>
    /// <param name="munitionName">unique name of the munition <see cref="MunitionData.name"/></param>
    /// <param name="targetId">id of the target. get the target ref via <see cref="GameManager.AllBuildings"/> and <see cref="GameManager.AllUnits"/> </param>
    public void AttackRPC(string munitionName, string targetId) { }

    /*
    /// <summary>
    /// initialize the interactable
    /// </summary>
    /// <param name="data"></param>
    /// <param name="team"></param>
    public void Initialize(InteractableData data, UnitTeam team, string unitName)
    {
        if (isInitialized)
        {
            return;
        }

        Data = data;
        this.team = team;
        this.name = unitName;
        possibleElevations = new List<int>(data.elevations);
        elevation = possibleElevations.Contains(1) ? Elevation.LOW : Elevation.LANDED;
        overlappingTerrains = new List<ElevatedTerrainCollider>();
        pv.RPC("InitializeRPC", RpcTarget.Others, data.name, (int)team, unitName);
        // meshRenderer.material = defaultMat;
        unitRenderer.color = defaultColor;

        if (data.spriteName != "")
        {
            unitRenderer.sprite = spriteAtlas.GetSprite(data.spriteName);
        }

        AirUnitData adata = data as AirUnitData;
        if (adata != null)
        {
            string es = elevation == Elevation.LANDED ? "Landed" : (
                elevation == Elevation.LOW ? "Airborne-Low" : "Airborne-High"
            );
            unitInfoField.text = $"{name}({data.name}), {adata.speed} knots, {es}";
        }
        else
        {
            string es = elevation == Elevation.LANDED ? "Ground" : "On Mountain";
            unitInfoField.text = $"{name}({data.name}), {data.unitClass}, {es}";
        }
        UnitManager.Instance.allUnits.Add(name, this);
        if (Data.HasRadar)
        {
            radar.Initialize(Data.radarRange, Data.radarAngle, this);
        }

        isInitialized = true;
    }


    /// <summary>
    /// the RPC version of <see cref="Initialize(InteractableData, UnitTeam)"/>
    /// </summary>
    /// <param name="interactableName"></param>
    /// <param name="unitTeam"></param>
    protected void InitializeRPC(string interactableName, int unitTeam, string unitName)
    {
        Debug.Log($"InitializeRPC({interactableName}, {unitTeam}, {unitName})");
        team = (UnitTeam)unitTeam;
        name = unitName;
        Data = GameManager.Instance.allInteractableData[interactableName];
        possibleElevations = new List<int>(Data.elevations);
        elevation = possibleElevations.Contains(1) ? Elevation.LOW : Elevation.LANDED;
        overlappingTerrains = new List<ElevatedTerrainCollider>();
        // meshRenderer.material = defaultMat;
        unitRenderer.color = defaultColor;

        if (Data.spriteName != "")
        {
            unitRenderer.sprite = spriteAtlas.GetSprite(Data.spriteName);
        }

        AirUnitData adata = Data as AirUnitData;
        if (adata != null)
        {
            string es = elevation == Elevation.LANDED ? "Landed" : (
                elevation == Elevation.LOW ? "Airborne-Low" : "Airborne-High"
            );
            unitInfoField.text = $"{name}({Data.name})";
            LoadSprite();
            //unitInfoField.text = $"{name}({Data.name}), {adata.speed} knots, {es}";
        }
        else
        {
            string es = elevation == Elevation.LANDED ? "Ground" : "On Mountain";
            unitInfoField.text = $"{name}({Data.name}), {Data.unitClass}, {es}";
        }
        UnitManager.Instance.allUnits.Add(name, this);
        if (Data.HasRadar)
        {
            radar.Initialize(Data.radarRange, Data.radarAngle, this);
        }

        isInitialized = true;
    }
    */

    protected void LoadSprite()
    {

    }

    /// <summary>
    /// show radar range indicator when the unit is in active selection. called by <see cref="MouseController.SelectUnit(Unit)"/>
    /// </summary>
    public new void OnSelected()
    {
        Debug.Log("Unit: OnSelected");
        base.OnSelected();
        // rangeIndicator.size = new Vector2(Data.radarRange * 2, Data.radarRange * 2);//TODO angle
        rangeCircleRenderer.gameObject.SetActive(false);

        TurnOnCommanderSelection(true);
    }

    /// <summary>
    /// true on or off unit commander's selection 
    /// </summary>
    /// <param name="on"></param>
    private void TurnOnCommanderSelection(bool on)
    {
        AirUnit aUnit = this as AirUnit;

        if (aUnit)
        {
            if (aUnit.UnitCommanderItem)
            {
                aUnit.UnitCommanderItem.overlayImageField.enabled = on;
            }
        }
        else
        {
            RadarUnit rUnit = this as RadarUnit;
            if (rUnit.display) { 
                rUnit.display.overlayImageField.enabled = on;
            }
        }


    }

    /// <summary>
    /// when the unit is no longer in selection. called by <see cref="MouseController.DeselectUnit(Unit)"/>
    /// </summary>
    public new void OnDeselected()
    {
        rangeCircleRenderer.gameObject.SetActive(false);
        base.OnDeselected();

        TurnOnCommanderSelection(false);
    }

    public void PlannerSelect(bool select)
    {
        selectedBox.SetActive(select);
    }

    /// <summary>
    /// trigger deployment of CM given a incoming munition type. return true if actually deployed
    /// </summary>
    /// <param name="munitionGuidingType"></param>
    /// <returns></returns>
    public bool TriggerCM(GuidingType munitionGuidingType)
    {
        Debug.Log("TriggerCM");

        if (munitionGuidingType == GuidingType.NONE)
        {
            return false;
        }

        string CMName = (munitionGuidingType == GuidingType.RADAR) ? Constants.CM_CHAFF_KEY : Constants.CM_FLARES_KEY;
        int used = 0;
        munitionUsage.TryGetValue(CMName, out used);
        if (Data.loadouts.ContainsKey(CMName) && (Data.loadouts[CMName] - used > 0))
        { //this unit has CM and it still has charges
            Debug.Log(Data.loadouts[CMName] - used > 0);
            if (!munitionUsage.ContainsKey(CMName))
            {
                munitionUsage[CMName] = 0;
            }
            munitionUsage[CMName] += 1;
            AirAttackManager.Instance.RefreshDisplay(); //in case the context menu was showing
            Debug.Log(JsonConvert.SerializeObject(munitionUsage));

            if (flareEffect != null)
            {
                flareEffect.Clear(true);
                flareEffect.Play(true);
            }

            pv.RPC("UseCMRPC", RpcTarget.Others, CMName);

            APIHelper.Instance.UpdateMunitionUsage(PhotonNetwork.CurrentRoom.Name, name, CMName, munitionUsage[CMName],
                (successString) =>
                {
                    Debug.Log("Unit::FireAtRPC::UpdateMunitionUsage - " + successString);
                },
                (failureString) =>
                {
                    Debug.LogError("Unit::FireAtRPC::UpdateMunitionUsage - " + failureString);
                });

            return true;
        }
        return false;
    }
    ///// <summary>
    ///// based on <see cref="munitionToFire"/>, iterate over all units and present possible targets
    ///// </summary>
    //public void ShowAvailableTargets(MunitionData munitionToFire)
    //{
    //    this.munitionToFire = munitionToFire;
    //}

    //public void HideAllTargets()
    //{
    //    this.munitionToFire = null;
    //}


    /// <summary>
    /// spend a <see cref="munitionToFire"/> at target
    /// </summary>
    /// <param name="otherInteractable">target unit</param>
    public void FireAt(Interactable otherInteractable)
    {
        MunitionData munitionToFire = AirAttackManager.Instance.MunitionToFire;
        Debug.Log($"{name} firing at {otherInteractable.name} with {munitionToFire.name}");
        //subtract munition
        int munitionUsed = 0;
        if (munitionUsage.ContainsKey(munitionToFire.name))
        {
            munitionUsed = munitionUsage[munitionToFire.name];
        }
        else
        {
            munitionUsage[munitionToFire.name] = 0;
        }
        if (Data.loadouts.ContainsKey(munitionToFire.name) && Data.loadouts[munitionToFire.name] > munitionUsed)
        { //can fire this munition and has this type of munition left

            munitionUsage[munitionToFire.name]++;
            pv.RPC("FireAtRPC", RpcTarget.Others, otherInteractable.name, munitionToFire.name);
            munitionToFire = null;
        }
        else
        {
            Debug.LogError($"Not enought {munitionToFire.name} munition"); //TODO error popup
            return;
        }
    }

    /// <summary>
    /// save the unit in db.
    /// </summary>
    public void SaveUnit()
    {

    }

    /// <summary>
    /// RPC version of <see cref="FireAt(Unit)"/>. subtract the munition from attacker
    /// </summary>
    /// <param name="otherUnitName"></param>
    /// <param name="munitionName"></param>
    protected void FireAtRPC(string otherUnitName, string munitionName)
    {
        Debug.Log($"{Data.name} firing at {otherUnitName} with {munitionName}");
        //subtract munition
        if (munitionUsage.ContainsKey(munitionName))
        {
            munitionUsage[munitionName]++;
        }
        else
        {
            munitionUsage[munitionName] = 1;
        }

        if (PhotonNetwork.IsMasterClient && munitionName != "Harpy")
        {
            APIHelper.Instance.UpdateMunitionUsage(PhotonNetwork.CurrentRoom.Name, name, munitionName, munitionUsage[munitionName],
                (successString) =>
                {
                    Debug.Log("Unit::FireAtRPC::UpdateMunitionUsage - " + successString);
                },
                (failureString) =>
                {
                    Debug.LogError("Unit::FireAtRPC::UpdateMunitionUsage - " + failureString);
                });
}

    }

    /// <summary>
    /// Called when munition hits unit
    /// </summary>
    public override void TakeDamage(int dmg, float time)
    {
        if (hitEffect != null)
        {
            if (Integrity - dmg <= 0)
            {
                // because unit will get destroyed
                hitEffect.transform.parent = UnitManager.Instance.unitPlaneContainer;

                if (flareEffect != null)
                {
                    flareEffect.transform.parent = UnitManager.Instance.unitPlaneContainer;
                    flareEffect.GetComponent<AutoDestroyPS>().SetAutoDestroy(true);
                    flareEffect.GetComponent<AutoDestroyPS>().enabled = true;
                }
            }

            hitEffect.Clear(true);
            hitEffect.Play(true);
        }

        pv.RPC("TakeDamageRPC", RpcTarget.Others, dmg, time);

        Integrity -= dmg;

        Debug.Log("Hit by munition, take damage. remaining HP:" + (this.Integrity));
    }

    /// <summary>
    /// Called when munition hits unit
    /// </summary>
    public override void TakeDamageRPC(int dmg, float time)
    {
        Integrity -= dmg;

        Debug.Log("Hit by munition, take damage");

        if (hitEffect != null)
        {
            if (Integrity - dmg <= 0)
            {
                // because unit will get destroyed
                hitEffect.transform.parent = UnitManager.Instance.unitPlaneContainer;

                if (flareEffect != null)
                {
                    flareEffect.transform.parent = UnitManager.Instance.unitPlaneContainer;
                    flareEffect.GetComponent<AutoDestroyPS>().SetAutoDestroy(true);
                    flareEffect.GetComponent<AutoDestroyPS>().enabled = true;
                }
            }

            hitEffect.Clear(true);
            hitEffect.Play(true);
        }
    }

    /// <summary>
    /// destroy self if base <see cref="Interactable.Integrity"/> <= 0
    /// </summary>
    protected virtual void EvaluateSelfDestruction()
    {
        Debug.Log("EvaluateSelfDestruction");
        if (Integrity <= 0)
        {
            Debug.Log($"Destroying {name}({Data.name})");

            UnitManager.Instance.allUnits.Remove(name);
            if (PhotonNetwork.IsMasterClient)
            {
                // launch contained units if destroyed
                if (containedUnits.Count > 0)
                {
                    UnitManager.Instance.LaunchUnit(containedUnits[0], null, transform.localPosition.x, transform.localPosition.z, team);
                    // might get conditional check failure due to container unit being deleted but it doesn't cause problems
                    LaunchUnit(containedUnits[0].unit_id, GameManager.Instance.currTime);
                }

                APIHelper.Instance.DeleteUnit(PhotonNetwork.CurrentRoom.Name, name, (successString) =>
                {
                    Debug.Log(successString);
                },
                (failureString) =>
                {
                    Debug.LogError(failureString);
                });
            }
            //refresh selected units
            if (MouseController.Instance.SelectedUnits.Contains(this))
            {
                MouseController.Instance.SelectedUnits.Remove(this);
                AirAttackManager.Instance.RefreshDisplay();
            }

            radar.TurnOffRadar();

            Destroy(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        UnitManager.Instance.AllInteractables.Remove(name);
        UnitManager.Instance.allUnits.Remove(name);
        if (team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            UnitManager.Instance.allFriendlyUnits.Remove(this);
        }

        if (IsSelected)
        {
            GameEventMessage.SendEvent("UnitDeselected");
        }
    }

    public override void MissHit()
    {
        Debug.Log("Miss hit");
        pv.RPC("MissHitRPC", RpcTarget.All);
    }

    public override void MissHitRPC()
    {
        Debug.Log("Miss hit RPC");

        missSequence.Kill();
        missImage.color = new Color(1, 1, 1, 0);
        missSequence = DOTween.Sequence();

        missSequence
            .Append(missImage.DOColor(new Color(1, 1, 1, 1), 0.5f))
            .AppendInterval(5f)
            .Append(missImage.DOColor(new Color(1, 1, 1, 0), 0.5f));

        missSequence.Play();
    }

    public void RefreshElevation()
    {
        // overlappingTerrains.Clear();
        Ray ray = new Ray(elevationRaycastTransform.position, Vector3.Normalize(new Vector3(0, -1, Mathf.Tan(5f * Mathf.PI / 180f))));
        // Debug.DrawRay(this.transform.position, Vector3.Normalize(new Vector3(0, -1, Mathf.Tan(5f * Mathf.PI / 180f))) * 1000f, Color.red, 60f);
        int layerMask = 1 << 13; // only hit elevation layer
        RaycastHit hit;
        Elevation newElevation = Elevation.LOW;
        isOnTerrain = false;
        
        /*
        if (Physics.Raycast(ray, out hit, 1000f, layerMask))
        {
            if (hit.transform.GetComponent<ElevatedTerrainCollider>() != null)
            {
                newElevation = Elevation.HIGH;
                isOnTerrain = true;
            }
        }
        */

        if (MapHeightChecker.Instance.IsOnTerrain(transform.localPosition))
        {
            newElevation = Elevation.HIGH;
            isOnTerrain = true;
        }

        if (elevation != newElevation)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                // update backend
                APIHelper.Instance.UpdateAirunitElevation(PhotonNetwork.CurrentRoom.Name, name, newElevation,
                    (successString) =>
                    {
                        Debug.Log("RefreshElevation::UpdateAirUnitElevation - " + successString);
                    },
                    (failureString) =>
                    {
                        Debug.LogError("RefreshElevation::UpdateAirUnitElevation - " + failureString);
                    });
            }


            elevation = newElevation;

            if (IsSelected && MouseController.Instance.SelectedInteractables.Count == 1)
            {
                AirAttackManager.Instance.RefreshDisplay();
            }
        }
    }

    public void TurnOnRadar()
    {
        pv.RPC("TurnOnRadarRPC", RpcTarget.All);
    }

    [PunRPC]
    protected void TurnOnRadarRPC()
    {
        radar.TurnOnRadar();
    }

    public void TurnOffRadar()
    {
        pv.RPC("TurnOffRadarRPC", RpcTarget.All);
    }

    [PunRPC]
    protected void TurnOffRadarRPC()
    {
        radar.TurnOffRadar();
    }

    public virtual void ToggleRadar()
    {
        APIHelper.Instance.ToggleRadar(PhotonNetwork.CurrentRoom.Name, name, !isRadarOn);
        pv.RPC("ToggleRadarRPC", RpcTarget.All, !isRadarOn);
    }

    [PunRPC]
    protected virtual void ToggleRadarRPC(bool isOn)
    {
        radar.ToggleRadar(isOn);
    }

    public void IsDetected(bool detected)
    {
        // should not be able to detect own team units
        if (team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            return;
        }

        // unitRenderer.color = detected ? detectedColor : defaultColor;
        isDetected = detected;
        // BecomeVisible(detected);
    }

    /// <summary>
    /// toggle the alpha of unit sprite <see cref="unitRenderer"/> and text <see cref="unitInfoField"/> between 1 and 0
    /// </summary>
    /// <param name="isVisible"></param>
    public void BecomeVisible(bool isVisible)
    {
        if (GameManager.Instance.isAdmin || team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            return;
        }
        //sprite
        Color ogColor = unitRenderer.color;
        Color newColor = new Color(ogColor.r, ogColor.g, ogColor.b, isVisible ? 1 : 0);
        unitRenderer.color = newColor;
        //info field
        ogColor = unitInfoField.color;
        newColor = new Color(ogColor.r, ogColor.g, ogColor.b, isVisible ? 1 : 0);
        unitInfoField.color = newColor;

    }

    /// <summary>
    /// Mark unit as belonging to a team (for planner only)
    /// </summary>
    /// <param name="predictedTeam"></param>
    public void MarkTeam(UnitTeam predictedTeam)
    {
        // TODO: Change attribute in backend
        APIHelper.Instance.MarkUnit(PhotonNetwork.CurrentRoom.Name, name, predictedTeam, (successString) =>
        {
            Debug.Log(successString);
        },
        (failureString) =>
        {
            Debug.LogError(failureString);
        });
        pv.RPC("MarkTeamRPC", RpcTarget.All, (int)predictedTeam);
    }

    [PunRPC]
    public void MarkTeamRPC(int predictedTeam)
    {
        if ((UnitTeam)predictedTeam == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            return;
        }

        // radar units should not be able to be marked
        if (this is RadarUnit)
        {
            return;
        }

        markedTeam = (UnitTeam)predictedTeam;

        // update unidentified sprite color
        switch (markedTeam)
        {
            case UnitTeam.RED:
                unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color = UnitManager.Instance.redTeamColor;
                break;
            case UnitTeam.BLUE:
                unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color = UnitManager.Instance.blueTeamColor;
                break;
            case UnitTeam.NEUTRAL:
                unidentifiedObj.GetComponentInChildren<SpriteRenderer>().color = UnitManager.Instance.neutralPlaneColor;
                break;
        }
    }

    /// <summary>
    /// Admin function of moving unit to given location
    /// </summary>
    /// <param name="newLoc"></param>
    public void AdminMove(Vector3 newLoc)
    {
        float fuel = 0;
        float fuel_ts = 0;

        var airUnit = this as AirUnit;
        if (airUnit != null)
        {
            fuel = airUnit.prevFuelValue;
            fuel_ts = airUnit.prevFuelTime;
        }

        // TODO: Change this to specific function to update location
        APIHelper.Instance.UpdateUnit(PhotonNetwork.CurrentRoom.Name, newLoc.x, newLoc.z, name, id, Integrity, team, fuel, fuel_ts, isRadarOn,
            (successString) =>
            {
                Debug.Log(successString);
            },
            (failureString) =>
            {
                Debug.LogError(failureString);
            });

        // TODO: Combine clearing movement queue with update location function
        APIHelper.Instance.AddMovementToUnit(PhotonNetwork.CurrentRoom.Name, name, new MovementCommand(newLoc.x, newLoc.z, newLoc.x, newLoc.z, 0, 0), true);

        pv.RPC("AdminMoveRPC", RpcTarget.All, newLoc);
    }

    [PunRPC]
    protected virtual void AdminMoveRPC(Vector3 newLoc)
    {
        transform.localPosition = new Vector3(newLoc.x, Constants.AIRUNIT_POSY, newLoc.z);

        // deselect unit if any player is selecting it
        if (MouseController.Instance.SelectedUnits.Contains(this))
        {
            MouseController.Instance.DeselectUnit(this);
        }

        if (Time.timeScale == 0)
        {
            StartCoroutine(GameManager.Instance.SimulatePhysics());
        }

        RefreshElevation();
    }

    /*
    [PunRPC]
    public new void StartCastAbilityRPC(string name, float startTime, string parameters)
    {
        base.StartCastAbilityRPC(name, startTime, parameters);
    }
    */

    [PunRPC]
    public override void LaunchUnitRPC(string unit_id, float launchTime)
    {
        base.LaunchUnitRPC(unit_id, launchTime);
    }

    /// <summary>
    /// draws the missile Range Indicator 
    /// </summary>
    /// <param name="radius"></param>
    public void DrawMissileRangeIndicator(float radius)
    {
        Debug.LogWarning("DrawMissileRangeIndicator");
        rangeCircleRenderer.positionCount = numRays ;
        vertices.Clear();
        var origin = Vector3.zero;
        // first point is always the starting point of the radar
        vertices.Add(origin);

        float angle = 0f;
        // Split angle into multiple segments and raycast along each line
        for (int i = 0; i <= numRays; i++)
        {
            Vector3 vertex;

            vertex = origin + GameUtils.GetVectorFromAngle(angle) * radius / Constants.NM_PER_UNIT;

            // Add vertex to list of vertices
            vertices.Add(vertex);

            angle -= (360 / numRays);
        }

        // generate positions for line renderer
        // List<Vector3> worldVertices = new List<Vector3>();

        /*
        for (int i = 1; i < vertices.Count; i++) //remove first one
        {
            // line renderer uses world positions
            Vector3 worldPosition = transform.TransformPoint(vertices[i]);
            float yPos = worldPosition.y + (worldPosition.z - transform.position.z) * Mathf.Tan(5f / 180f * Mathf.PI) + 10f;
            worldVertices.Add(new Vector3(worldPosition.x, yPos, worldPosition.z));
        }
        */

        vertices.RemoveAt(0);

        rangeCircleRenderer.positionCount = vertices.Count;
        rangeCircleRenderer.SetPositions(vertices.ToArray());
    }

}

