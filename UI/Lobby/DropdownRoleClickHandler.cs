using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Passes OnPointerEnter and OnPointerClick events to player listing
/// </summary>
public class DropdownRoleClickHandler : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [SerializeField]
    PlayerListing playerListing;

    public void OnPointerEnter(PointerEventData eventData)
    {
        playerListing.RefreshDropdownOptions();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        playerListing.OnDropdownClick();
    }
}
