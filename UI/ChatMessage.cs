using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ChatMessage : MonoBehaviour
{

    TMP_Text messageField;    
    

    /// <summary>
    /// 
    /// </summary>
    /// <param name="speaker"></param>
    /// <param name="content"></param>
    public void Init(string speaker, string speakerColor,string content)
    {
        messageField = GetComponent<TMP_Text>();
        messageField.text = $"<font=\"Montserrat-Bold SDF\"><color={speakerColor}>{speaker}:</font></color> <color=#919191>{content}";
    }
}
