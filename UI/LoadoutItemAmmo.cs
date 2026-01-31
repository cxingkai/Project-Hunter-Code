using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadoutItemAmmo : MonoBehaviour
{
    [SerializeField]
    Image lowAmmoImage;
    [SerializeField]
    TextMeshProUGUI ammoText, ammoQtyText;

    public void SetAmmo(string ammoName, int ammoReq, int ammoQty, bool isLowAmmo)
    {
        ammoText.text = $"{ammoName}\n({ammoReq})";
        ammoQtyText.text = ammoQty.ToString();
        lowAmmoImage.gameObject.SetActive(isLowAmmo);
    }
}
