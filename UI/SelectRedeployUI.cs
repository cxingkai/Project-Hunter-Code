using Doozy.Engine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SelectRedeployUI : MonoBehaviour
{
    [SerializeField]
    GameObject selectionScreen, confirmationScreen;
    [SerializeField]
    CustomizedButton confirmButton;
    [SerializeField]
    Button cancelButton, yesButton, noButton;
    [SerializeField]
    TextMeshProUGUI confirmationText;

    RadarUnit selectedRadarUnit;
    Vector3 locationToMove;
    bool hasSelectedLocation = false;

    // Start is called before the first frame update
    void Start()
    {
        confirmButton.SetInteractable(hasSelectedLocation && selectedRadarUnit != null);
        confirmButton.btn.Button.onClick.AddListener(() =>
        {
            ShowScreen(confirmationScreen);
            float castTime = GetDistance() / Constants.GROUND_SPEED; // Vector3.Distance(selectedRadarUnit.transform.position, locationToMove);
            float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
            confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
                $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";
        });

        cancelButton.onClick.AddListener(() =>
        {
            hasSelectedLocation = false;
            WaypointManager.Instance.ShowRadarWaypointObject(false);
            MouseController.Instance.SetSelectionMode(SelectionMode.DEFAULT);
        });

        yesButton.onClick.AddListener(() =>
        {
            if (selectedRadarUnit == null)
            {
                return;
            }

            Dictionary<string, string> parameters = new Dictionary<string, string>();
            // Vector3 localPos = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(locationToMove);
            float castTime = GetDistance() / Constants.GROUND_SPEED; // Vector3.Distance(selectedRadarUnit.transform.position, locationToMove);
            Debug.Log($"distance is {castTime} nm");
            float endTime = GameManager.Instance.currTime + castTime;
            parameters["loc_x"] = locationToMove.x.ToString();
            parameters["loc_z"] = locationToMove.z.ToString();
            parameters["end_time"] = endTime.ToString();
            selectedRadarUnit.StartCastAbility(Constants.REDEPLOY_NAME_KEY, GameManager.Instance.currTime, parameters);

            GameEventMessage.SendEvent(Constants.REDEPLOY_LOCATION_SELECTED_EV);
            WaypointManager.Instance.ShowRadarWaypointObject(false);
            MouseController.Instance.SetSelectionMode(SelectionMode.DEFAULT);
        });

        noButton.onClick.AddListener(() =>
        {
            ShowScreen(selectionScreen);
        });
    }

    void FixedUpdate()
    {
        confirmButton.SetInteractable(hasSelectedLocation && selectedRadarUnit != null);
    }

    public void SetRadarUnit(RadarUnit radarUnit)
    {
        selectedRadarUnit = radarUnit;
        hasSelectedLocation = false;

        ShowScreen(selectionScreen);
    }

    void ShowScreen(GameObject screen)
    {
        selectionScreen.SetActive(false);
        confirmationScreen.SetActive(false);

        screen.SetActive(true);
    }

    public void SelectNewLocation(Vector3 newLocation)
    {
        if (selectedRadarUnit == null)
        {
            return;
        }

        locationToMove = newLocation;
        hasSelectedLocation = true;

        // spawn waypoint
        WaypointManager.Instance.UpdateRadarWaypointObject(selectedRadarUnit.transform.position, newLocation);
    }

    /// <summary>
    /// Returns distance from selected radar unit to selected redeploy location in nm
    /// </summary>
    /// <returns></returns>
    public float GetDistance()
    {
        if (!hasSelectedLocation || selectedRadarUnit == null)
        {
            return 0;
        }

        // Vector3 localPos = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(locationToMove);
        return Mathf.Sqrt(Mathf.Pow(selectedRadarUnit.transform.localPosition.x - locationToMove.x, 2) + Mathf.Pow(selectedRadarUnit.transform.localPosition.z - locationToMove.z, 2)) * Constants.NM_PER_UNIT;
    }
}
