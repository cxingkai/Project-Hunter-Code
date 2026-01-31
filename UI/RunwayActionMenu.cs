using Doozy.Engine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Script to handle runway actions
/// </summary>
public class RunwayActionMenu : MonoBehaviour
{
    public Building selectedRunway { get; protected set; }
    public Building selectedCP;

    [SerializeField]
    AbilityButton repairRunwayButton;
    [SerializeField]
    Button cancelSelectButton, confirmationYesButton, confirmationNoButton;
    [SerializeField]
    GameObject mainScreen, selectionScreen, confirmationScreen;
    [SerializeField]
    TextMeshProUGUI confirmationText;


    // Start is called before the first frame update
    void Start()
    {
        repairRunwayButton.Button.onClick.AddListener(() =>
        {
            ShowScreen(selectionScreen);
            MouseController.Instance.SetSelectionMode(SelectionMode.SELECT_RUNWAY_TO_REPAIR);
            selectedCP.Group.SetRunwaySelectionMode(true);
            GameEventMessage.SendEvent(Constants.REPAIR_RUNWAY_ONCLICK_EV);
            /*
            if (selectedRunway == null)
            {
                return;
            }

            selectedRunway.StartCastAbility(Constants.REPAIR_RUNWAY_KEY, GameManager.Instance.currTime, new Dictionary<string, string>());
            */
        });

        cancelSelectButton.onClick.AddListener(() => 
        { 
            ShowScreen(mainScreen);
            MouseController.Instance.SetSelectionMode(SelectionMode.DEFAULT);
            selectedCP.Group.SetRunwaySelectionMode(false);
            GameEventMessage.SendEvent(Constants.TO_RUNWAY_MAIN_EV);
        });

        confirmationNoButton.onClick.AddListener(() => 
        { 
            ShowScreen(selectionScreen);
            MouseController.Instance.SetSelectionMode(SelectionMode.SELECT_RUNWAY_TO_REPAIR);
            selectedCP.Group.SetRunwaySelectionMode(true);
            GameEventMessage.SendEvent(Constants.REPAIR_RUNWAY_ONCLICK_EV);
        });

        confirmationYesButton.onClick.AddListener(() =>
        {
            if (selectedRunway == null)
            {
                return;
            }

            ShowScreen(mainScreen);
            Dictionary<string, string> parameters = new Dictionary<string, string>();
            parameters["runway_name"] = selectedRunway.name;
            selectedCP.StartCastAbility(Constants.REPAIR_RUNWAY_KEY, GameManager.Instance.currTime, parameters);
            MouseController.Instance.SetSelectionMode(SelectionMode.DEFAULT);
            selectedCP.Group.SetRunwaySelectionMode(false);
        });
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (selectedCP == null)
        {
            return;
        }

        repairRunwayButton.SetInteractable(selectedCP.Integrity > 0 && selectedCP.castingAbilities.Count == 0);
    }

    /// <summary>
    /// Select a runway to repair and show confirmation popup
    /// </summary>
    /// <param name="runway"></param>
    public void SetRunway(Building runway)
    {
        if (selectedCP.Group != runway.Group)
        {
            return;
        }

        selectedRunway = runway;

        float castTime = GameDataManager.Instance.allAbilityData[Constants.REPAIR_RUNWAY_KEY].castTime;
        float endTime = GameDataManager.Instance.gameData.started_at + GameManager.Instance.currTime + castTime;
        confirmationText.text = $"The task will be completed in {GameUtils.SecondsToTimeLeft((long)castTime)} " +
            $"on <color=white>{GameUtils.DtToDisplayString(GameUtils.UnixTimeStampToDateTime(endTime))}</color>. Continue?";

        ShowScreen(confirmationScreen);
        GameEventMessage.SendEvent("ToRunwayMain");
    }

    /// <summary>
    /// Designate a CP to this menu
    /// </summary>
    /// <param name="CP"></param>
    public void SetCP(Building CP)
    {
        selectedCP = CP;
        ShowScreen(mainScreen);
    }

    /// <summary>
    /// Set a screen active, set all other screens inactive
    /// </summary>
    /// <param name="screen"></param>
    void ShowScreen(GameObject screen)
    {
        mainScreen.SetActive(false);
        selectionScreen.SetActive(false);
        confirmationScreen.SetActive(false);

        screen.SetActive(true);
    }
}
