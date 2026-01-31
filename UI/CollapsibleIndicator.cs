using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollapsibleIndicator : MonoBehaviour
{
    public void Rotate180(float duration)
    {
        transform.DOBlendableLocalRotateBy(new Vector3(0, 0, 180f), duration, RotateMode.Fast);
    }
}
