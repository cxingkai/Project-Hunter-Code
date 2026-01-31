using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BaseInfoDisplay : MonoBehaviour
{
    [SerializeField]
    Image allegianceImgField;
    [SerializeField]
    TMP_Text baseNameTextField;
    [SerializeField]
    GameObject rowPrefab, dividorPrefab, itemPrefab;
    [SerializeField]
    Transform container;
    [SerializeField]
    GameObject CPDestroyedTag;

    //internal data field of last display
    BuildingGroup buildingGroup;
    UnitTeam MyTeam { get => GameDataManager.Instance.GetLocalPlayerTeam(); }

    bool isDirty;

    void Update()
    {
        if (isDirty && buildingGroup != null)
        {
            Init(buildingGroup);
            isDirty = false;
        }
    }
    public void SetDirty()
    {
        isDirty = true;
    }

    /// <summary>
    /// initialize the display. called for first time and subsequently only when needs update
    /// </summary>
    /// <param name="bpIn"></param>
    public void Init(BuildingGroup bpIn)
    {
        Debug.Log($"BaseInfoDisplay.Init {bpIn.Name} {bpIn.Team}");
        baseNameTextField.text = bpIn.Name;
        allegianceImgField.color = bpIn.Team == UnitTeam.RED ? Constants.REDLAND_COLOR : (
                                                    bpIn.Team == UnitTeam.BLUE ? Constants.BAUSAURIA_COLOR : Constants.GOLDLAND_COLOR);
        if (buildingGroup == null || isDirty) //for first time init, or there was a team change
        {
            foreach (Transform child in container)
            {
                Destroy(child.gameObject);
            }
            Transform row = transform;
            int idx = 0;
            bpIn.buildings.ForEach((bd) =>
            {
                if (idx % 2 == 0)
                {
                    row = Instantiate(rowPrefab, container).transform;
                }
                else
                {
                    Instantiate(dividorPrefab, row);
                }
                var display = Instantiate(itemPrefab, row).GetComponent<BaseCommanderItem>();
                display.Init(bd);
                bd.display = display;
                idx++;
            });
        }
        buildingGroup = bpIn;
        //show destroy tag if cp exist, destroyed and belongs to own team
        CPDestroyedTag.SetActive(
            buildingGroup.cpBuilding != null &&
            buildingGroup.cpBuilding.Integrity <= 0 &&
            buildingGroup.team == MyTeam
        );
    }
}
