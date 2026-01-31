using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MapGrid : MonoBehaviour
{
    Material material;
    public float factor = 500f;
    public float m_scale = 1f;

    // Start is called before the first frame update
    void Start()
    {
        material = GetComponent<Renderer>().material;
        material.SetFloat("_GraduationScale", 2);
    }

    // Update is called once per frame
    void Update()
    {
        #region zoom the scale based on how far away camera is from the game object
        Plane plane = new Plane();
        plane.SetNormalAndPosition(Vector3.up, this.transform.position);
        float dist = Camera.main.orthographicSize;
        float scale = 1;
        float alpha = 1;

        if (dist > 282)
        {
            scale = 5;
            if (dist - 282 <= 25)
            {
                alpha = Mathf.Min(dist - 282, 25) / 25;
            }
        }
        else if (dist > 140)
        {
            scale = 25;
            if (dist - 140 <= 25)
            {
                alpha = Mathf.Min(dist - 140, 25) / 25;
            }
            else
            {
                alpha = Mathf.Min(282 - dist, 25) / 25;
            }
        }
        else
        {
            scale = 125;
            alpha = Mathf.Min(140 - dist, 25) / 25;
        }

        //Color color = new Color(1, 1, 1, alpha);
        material.SetFloat("_Scale", scale);
        //material.SetColor("_SecondaryColor", color);
        material.SetFloat("_Thickness", dist / 400000);
        // material.SetFloat("_Scale", m_scale);
        #endregion region zoom the scale based on how far away camera is from the game object    

    }
}