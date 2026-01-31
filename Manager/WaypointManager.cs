using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Handles all waypoint lines and markers
/// </summary>
public class WaypointManager : MonoBehaviour
{
    public static WaypointManager Instance;

    [SerializeField]
    Transform planeParent;
    [SerializeField]
    GameObject waypointLinePrefab;
    [SerializeField]
    Transform redWaypointContainer;
    [SerializeField]
    Transform blueWaypointContainer;
    [SerializeField]
    Transform radarWaypointContainer;

    Dictionary<string, GameObject> waypointDict = new Dictionary<string, GameObject>();

    const string RADAR_KEY = "RADAR";

    private void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Creates a waypoint object for a unit and stores it in the dictionary
    /// </summary>
    /// <param name="name"></param>
    /// <param name="team"></param>
    void CreateNewWaypointObject(string name, UnitTeam team)
    {
        GameObject waypointLine = Instantiate(waypointLinePrefab, team == UnitTeam.RED ? redWaypointContainer : blueWaypointContainer);
        waypointLine.transform.localPosition = Vector3.zero;
        waypointLine.name = name;
        // LineRenderer lr = waypointLine.GetComponent<LineRenderer>();
        // lr.startWidth = 5;
        // lr.endWidth = 5;
        waypointDict.Add(name, waypointLine);
    }

    public void UpdateRadarWaypointObject(Vector3 radarPos, Vector3 newPos)
    {
        if (!waypointDict.ContainsKey(RADAR_KEY))
        {
            // create for radar
            GameObject radarWaypointLine = Instantiate(waypointLinePrefab, radarWaypointContainer);
            radarWaypointLine.transform.localPosition = Vector3.zero;
            radarWaypointLine.name = RADAR_KEY;
            waypointDict.Add(RADAR_KEY, radarWaypointLine);

            // draw line
            LineRenderer newLine = waypointDict[RADAR_KEY].GetComponent<LineRenderer>();
            newLine.positionCount = 2;

            newLine.SetPosition(0, radarPos);
            newLine.SetPosition(1, UnitManager.Instance.unitPlaneContainer.TransformPoint(newPos));
        }

        ShowRadarWaypointObject(true);

        // update line
        LineRenderer lr = waypointDict[RADAR_KEY].GetComponent<LineRenderer>();
        lr.SetPosition(0, radarPos);
        lr.SetPosition(1, UnitManager.Instance.unitPlaneContainer.TransformPoint(newPos));

        // clear prev endpoint
        for (int i = waypointDict[RADAR_KEY].transform.childCount - 1; i >= 0; i--)
        {
            ObjectPooler.Instance.ReturnToPool(waypointDict[RADAR_KEY].transform.GetChild(i).gameObject, new Vector3(2, 1, 2));
        }

        // create endpoint
        GameObject endpoint = ObjectPooler.Instance.GetPooledObject("Endpoint");
        endpoint.transform.SetParent(waypointDict[RADAR_KEY].transform);
        // Vector3 localNewPos = UnitManager.Instance.unitPlaneContainer.InverseTransformPoint(newPos);
        endpoint.transform.localPosition = new Vector3(newPos.x, Constants.AIRUNIT_POSY + 2f, newPos.z);
        endpoint.GetComponent<AutoScaler>().ChangeUnitScale();
        // endpoint.transform.localScale = Vector3.one;
    }

    public void ShowRadarWaypointObject(bool isShow)
    {
        if (!waypointDict.ContainsKey(RADAR_KEY))
        {
            return;
        }
        waypointDict[RADAR_KEY].SetActive(isShow);
    }

    /// <summary>
    /// Should be called in FixedUpdate of units
    /// Creates new line according to movement queue of unit and spawns/despawns/rearranges markers
    /// </summary>
    /// <param name="unit"></param>
    public void UpdateWaypoints(AirUnit unit)
    {
        if (!waypointDict.ContainsKey(unit.name))
        {
            CreateNewWaypointObject(unit.name, unit.team);
        }

        // draw line
        LineRenderer lr = waypointDict[unit.name].GetComponent<LineRenderer>();
        lr.positionCount = unit.movementQueue.Count + 1;

        lr.SetPosition(0, new Vector3(unit.transform.position.x, unit.transform.position.y + 2f, unit.transform.position.z));
        for (int i = 0; i < unit.movementQueue.Count; i++)
        {
            Vector3 dest = new Vector3(unit.movementQueue[i].target_x, Constants.AIRUNIT_POSY + 2f, unit.movementQueue[i].target_z);
            lr.SetPosition(i + 1, planeParent.TransformPoint(dest));
        }

        // spawn/update midpoints and endpoints
        if (waypointDict[unit.name].transform.childCount == unit.movementQueue.Count)
        {
            // here just need to update the position
            for (int i = 0; i < waypointDict[unit.name].transform.childCount; i++)
            {
                waypointDict[unit.name].transform.GetChild(i).localPosition = new Vector3(unit.movementQueue[i].target_x, Constants.AIRUNIT_POSY + 2f, unit.movementQueue[i].target_z);
            }
        }
        else
        {
            // if not need to spawn the mid/endpoints
            // first clear children
            for (int i = waypointDict[unit.name].transform.childCount - 1; i >= 0; i--)
            {
                ObjectPooler.Instance.ReturnToPool(waypointDict[unit.name].transform.GetChild(i).gameObject, new Vector3(2, 1, 2));
            }

            if (unit.movementQueue.Count < 1)
            {
                return;
            }

            // then spawn
            for (int i = 0; i < unit.movementQueue.Count; i++)
            {
                if (i == unit.movementQueue.Count - 1)
                {
                    // endpoint
                    GameObject endpoint = ObjectPooler.Instance.GetPooledObject("Endpoint");
                    endpoint.transform.parent = waypointDict[unit.name].transform;
                    endpoint.transform.localPosition = new Vector3(unit.movementQueue[i].target_x, Constants.AIRUNIT_POSY + 2f, unit.movementQueue[i].target_z);
                    endpoint.GetComponent<AutoScaler>().ChangeUnitScale();
                }
                else
                {
                    // midpoint
                    GameObject midpoint = ObjectPooler.Instance.GetPooledObject("Midpoint");
                    midpoint.transform.parent = waypointDict[unit.name].transform;
                    midpoint.transform.localPosition = new Vector3(unit.movementQueue[i].target_x, Constants.AIRUNIT_POSY + 2f, unit.movementQueue[i].target_z);
                    midpoint.GetComponent<AutoScaler>().ChangeUnitScale();
                }
            }
        }
    }

    /// <summary>
    /// Return all midpoints and endpoints to pool and destroy all waypoint objects in dictionary
    /// </summary>
    public void ClearWaypoints()
    {
        foreach (GameObject waypoint in waypointDict.Values)
        {
            // clear midpoints/endpoints
            for (int i = waypoint.transform.childCount - 1; i >= 0; i--)
            {
                ObjectPooler.Instance.ReturnToPool(waypoint.transform.GetChild(i).gameObject, new Vector3(2, 1, 2));
            }

            // destroy waypoint
            Destroy(waypoint);
        }

        waypointDict.Clear();
    }
}
