using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// for toggles with complex checkbox hierachy
/// </summary>
[RequireComponent(typeof(Toggle))]
public class ToggleWithCheckmark : MonoBehaviour
{
    public GameObject checkmark;

    // Start is called before the first frame update
    void Awake()
    {
        GetComponent<Toggle>().onValueChanged.AddListener((isOn)=> 
        {
            checkmark.SetActive(isOn);
        });
        checkmark.SetActive(GetComponent<Toggle>().isOn);
    }

}
