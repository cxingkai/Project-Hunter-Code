using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Override class for StandaloneInputModule that comes with EventSystem GameObject.
/// Used to get GameObject under cursor, which is necessary to avoid clicking over UI in <see cref="SelectBuildingToRestore"/>
/// </summary>
public class StandaloneInputModuleV2 : StandaloneInputModule
{
    public GameObject GameObjectUnderPointer(int pointerId)
    {
        var lastPointer = GetLastPointerEventData(pointerId);
        if (lastPointer != null)
            return lastPointer.pointerCurrentRaycast.gameObject;
        return null;
    }

    /// <summary>
    /// Returns GameObject under cursor.
    /// </summary>
    /// <returns></returns>
    public GameObject GameObjectUnderPointer()
    {
        return GameObjectUnderPointer(PointerInputModule.kMouseLeftId);
    }
}
