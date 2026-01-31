using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AdminAmmoButton : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI nameText;
    [SerializeField]
    TextMeshProUGUI qtyText;
    [SerializeField]
    TextMeshProUGUI checkmarkNameText;
    [SerializeField]
    TextMeshProUGUI checkmarkQtyText;

    public void SetText(string name, int qty)
    {
        nameText.text = name;
        qtyText.text = qty.ToString();
        if (checkmarkNameText != null)
        {
            checkmarkNameText.text = name;
        }

        if (checkmarkQtyText != null)
        {
            checkmarkQtyText.text = qty.ToString();
        }
    }
}
