using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ItemNumberDisplay : MonoBehaviour
{
    [SerializeField]
    TMP_Text itemNameField;
    [SerializeField]
    TMP_Text NumberField1;
    [SerializeField]
    TMP_Text NumberField2;
    [SerializeField]
    Transform div1, div2;

    public bool isHeader;
    // Start is called before the first frame update
    void Start()
    {
        if (GameDataManager.Instance.GetLocalPlayerTeam() == UnitTeam.RED) {
            div2.gameObject.SetActive(false);
            NumberField2.gameObject.SetActive(false);
        }else if (GameDataManager.Instance.GetLocalPlayerTeam() == UnitTeam.BLUE)
        {
            div1.gameObject.SetActive(false);
            NumberField1.gameObject.SetActive(false);
        }

    }

    public void SetData(string itemName, string num1, string num2, UnitTeam team = UnitTeam.NEUTRAL)
    {
        itemNameField.text = itemName;
        NumberField1.text = num1;
        NumberField2.text = num2;

        if (team != UnitTeam.NEUTRAL) {
            NumberField1.gameObject.SetActive(team == UnitTeam.RED);
            div1.gameObject.SetActive(team == UnitTeam.RED);
            NumberField2.gameObject.SetActive(team == UnitTeam.BLUE);
            div2.gameObject.SetActive(team == UnitTeam.BLUE);
        }

    }
}
