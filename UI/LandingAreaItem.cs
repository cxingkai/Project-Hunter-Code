using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Doozy.Engine.UI;

public class LandingAreaItem : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI nameText, baseText, hpText;
    [SerializeField]
    Image planeImage1, planeImage2;
    [SerializeField]
    Image overlayImageField;
    public Toggle button;
    /// <summary>
    /// this can be <see cref="Building"/> or <see cref="AirUnit"/>
    /// </summary>
    public Interactable interactable { get; protected set; }

    SelectLandingAreaUI selectLandingAreaUI;

    void Start()
    {
        button.onValueChanged.AddListener((isOn) =>
        {
            if (isOn)
            {
                selectLandingAreaUI.targetInteractable = this.interactable;
            }

        });
    }

    public void Initialize(Interactable interactableIn, SelectLandingAreaUI selectLandingAreaUI)
    {
        interactable = interactableIn;
        this.selectLandingAreaUI = selectLandingAreaUI;
        nameText.text = interactable is Building ? ((Building)interactable).interactableDataKey: interactable.name;
        hpText.text = $"<color=#ffcc00>{interactable.Integrity}</color> / {interactable.Data.integrity}";
        if (interactable is Building)
        {
            Building building = interactable as Building;
            baseText.text = building.BaseName;
        }

        planeImage1.sprite = null;
        planeImage2.sprite = null;

        if (interactable.containedUnits.Count > 0)
        {
            InteractableData data = GameDataManager.Instance.allInteractableData[interactable.containedUnits[0].unit_type];
            planeImage1.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(data.spriteName);
        }

        if (interactable.containedUnits.Count > 1)
        {
            InteractableData data = GameDataManager.Instance.allInteractableData[interactable.containedUnits[0].unit_type];
            planeImage2.sprite = UnitManager.Instance.UnitSpriteAtlas.GetSprite(data.spriteName);
        }

        // air unit can only hold one other air unit 
        if (interactable is AirUnit)
        {
            planeImage2.transform.parent.gameObject.SetActive(false);
        }
        else
        {
            planeImage2.transform.parent.gameObject.SetActive(true);
        }
    }
}
