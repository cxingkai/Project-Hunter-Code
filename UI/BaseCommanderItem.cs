using Doozy.Engine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BaseCommanderItem : MonoBehaviour
{

    [SerializeField]
    TMP_Text unitNameTextField, statusTextField, hpTextField;
    [SerializeField]
    GameObject hpContainer, rightPanel;
    [SerializeField]
    Transform munitionContainer;
    [SerializeField]
    public Image overlayImageField, planeImage1, planeImage2;
    [SerializeField]
    UIButton button;

    UnitTeam MyTeam { get => GameDataManager.Instance.GetLocalPlayerTeam(); }
    /// <summary>
    /// this can be <see cref="Building"/> or <see cref="RadarUnit"/>
    /// </summary>
    public Interactable unit;

    bool isDirty; //for refreshing display for buildings

    void Update()
    {
        if (isDirty && unit != null)
        {
            Init(unit);
            isDirty = false;
        }
    }
    public void SetDirty()
    {
        isDirty = true;
    }

    /// <summary>
    /// called when the item is first initialized, or whenever <see cref="isDirty"/> is true. 
    /// </summary>
    /// <param name="interactableIn"></param>
    public void Init(Interactable interactableIn)
    {
        Debug.Log($"BaseCommanderItem Init {interactableIn.Data.name}");
        string title, subtitle, hp;
        hp = $"<color=#ffcc00>1</color>/1";
        title = interactableIn.Data.name;

        if (interactableIn is Building)
        {
            Building bd = interactableIn as Building;
            subtitle = bd.BaseName;
            //show hp if self team
            hpContainer.SetActive(bd.team == MyTeam); 
            if (bd.team == MyTeam)
            {
                hp = $"<color=#ffcc00>{bd.Integrity}</color>/{bd.Data.integrity}";
            }

            if (bd.team == MyTeam && bd.containedUnits.Count > 0)
            {
                planeImage1.gameObject.SetActive(true);
                planeImage1.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(GameDataManager.Instance.allInteractableData[bd.containedUnits[0].unit_type].spriteName);
            }
            if (bd.team == MyTeam && bd.containedUnits.Count > 1)
            {
                planeImage2.gameObject.SetActive(true);
                planeImage2.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(GameDataManager.Instance.allInteractableData[bd.containedUnits[1].unit_type].spriteName);
            }

            rightPanel.SetActive(bd.team == MyTeam);
        }
        else if (((RadarUnit)interactableIn).IsGBAD)
        { //gbad or naval
            subtitle = (interactableIn.Data.unitClass == "Naval Vessal") ? "Naval" : "GBAD";
            //GBAD always have 1 type of ammo
            RadarUnit gbad = interactableIn as RadarUnit;
            string key = gbad.Data.loadouts.Keys.ToList()[0];
            int totalUse = gbad.Data.loadouts[key];
            int usedNum = 0;
            if (gbad.munitionUsage.ContainsKey(key))
            {
                usedNum = gbad.munitionUsage[key];
            }
            int leftNum = totalUse - usedNum;
            munitionContainer.GetComponentInChildren<TMP_Text>().text = $"{key}\n{leftNum}/{totalUse}";
        }
        else
        {
            //is radar
            subtitle = "Radar";
            rightPanel.SetActive(false);
        }

        //on off indicator of radar and gbad
        if (interactableIn is RadarUnit)
        {
            RadarUnit rUnit = interactableIn as RadarUnit;
            title += rUnit.isRadarOn ? "<color=#01DD11><b>• ON </b></color>" : "<color=#BE0001><b>• OFF </b></color>";
        }


        unitNameTextField.text = title;
        statusTextField.text = subtitle;
        hpTextField.text = hp;

        //onclick callback
        if (unit == null)
        {
            Building asBd = interactableIn as Building;
            Unit asUnit = interactableIn as Unit;
            //overlay
            if (asUnit != null)
            { //is unit
                overlayImageField.enabled = (asUnit.IsSelected);
            }
            else
            {// is buidling
                overlayImageField.enabled = (asBd == MouseController.Instance.SelectedBuilding);
            }

            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() =>
            {
                if (asUnit is RadarUnit && ((RadarUnit)asUnit).IsRedeploying)
                {
                    return;
                }

                MouseController.Instance.DeselectEverything();
                if (asUnit != null)
                {
                    MouseController.Instance.SelectUnit(asUnit);
                }
                else
                {
                    MouseController.Instance.SelectBuilding(asBd);
                }
                AirAttackManager.Instance.RefreshDisplay();
            });
        }


        //set reference
        unit = interactableIn;

    }
}
