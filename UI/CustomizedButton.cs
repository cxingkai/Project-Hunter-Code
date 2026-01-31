using Doozy.Engine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// controls the color of text label
/// </summary>
[RequireComponent(typeof(UIButton))]
public class CustomizedButton : MonoBehaviour
{
    public UIButton btn;
    public TMP_Text text;
    public Button textBtn;
    public Material normalColorMat;
    public Material pressedColorMat;
    public Material disabledColorMat;

    private void Start()
    {
        if (disabledColorMat != null)
        {
            text.fontMaterial = btn.Button.interactable ? normalColorMat : disabledColorMat;
        }
    }

    /// <summary>
    /// unity event to pointer out. use color/material
    /// </summary>
    public void UseNormalTextColor()
    {
        text.fontMaterial = normalColorMat;

    }

    /// <summary>
    /// unity event to pointer in. use accent color/material
    /// </summary>
    public void UsePressedTextColor()
    {
        text.fontMaterial = pressedColorMat;
    }

    public void SetInteractable(bool isInteractable)
    {
        btn.Button.interactable = isInteractable;
        text.fontMaterial = isInteractable? normalColorMat : disabledColorMat;
        textBtn.interactable = isInteractable;
    }
    
    public void SetText(string newText)
    {
        text.text = newText;
    }
}
