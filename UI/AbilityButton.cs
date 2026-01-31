using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AbilityButton : MonoBehaviour
{
    public Button Button { get; protected set; }
    TextMeshProUGUI buttonText;

    void OnEnable()
    {
        Button = GetComponent<Button>();
        buttonText = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Start()
    {
        Button = GetComponent<Button>();
        buttonText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void SetInteractable(bool interactable)
    {
        Button.interactable = interactable;
        buttonText.color = interactable ? GameManager.Instance.activeButtonColor : GameManager.Instance.disabledButtonColor;
    }
}
