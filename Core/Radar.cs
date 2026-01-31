using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Radar component attached to units
/// </summary>
public class Radar : MonoBehaviour
{
    // Number of rays for elevation detection. Use a bigger number to make it more sensitive.
    public int numRays;
    public float radarRange;
    [Range(0, 360)]
    public float radarAngle;

    public Material meshMat;
    public Material lineMat;

    [SerializeField]
    RadarPart rightRadarObj;
    [SerializeField]
    RadarPart leftRadarObj;

    public List<Unit> detectedUnits { get; protected set; }
    public List<Unit> overlappedUnits { get; protected set; }

    public Unit attachedUnit;
    public bool isOn { get; protected set; } = false;
    bool isInitialized = false;

    // FixedUpdate is used for Physics updates
    void FixedUpdate()
    {
        if (!isInitialized || !isOn || radarAngle <= 0 || radarRange <= 0)
        {
            return;
        }

        // no need to check radar if unit does not belong to player 
        if ((!GameManager.Instance.isAdmin && GameDataManager.Instance.GetLocalPlayerTeam() != attachedUnit.team) || (GameManager.Instance.isAdmin && UnitManager.Instance.SetUpTeam == UnitTeam.NEUTRAL))
        {
            return;
        }

        // foreach (Unit otherUnit in rightRadarObj.overlappedUnits.Concat(leftRadarObj.overlappedUnits))
        foreach (Unit otherUnit in UnitManager.Instance.allUnits.Values)
        {
            // no point detecting unit of same team
            if (otherUnit.team == attachedUnit.team)
            {
                continue;
            }

            // can never detect when both are landed
            if (otherUnit.elevation == Elevation.LANDED && attachedUnit.elevation == Elevation.LANDED)
            {
                continue;
            }

            // if other unit has radar turned off, ignore or remove from list if necessary
            if (!otherUnit.isRadarOn)
            {
                DetectUnit(otherUnit, false);
                continue;
            }

            // low air units cannot detect high units
            if (attachedUnit is AirUnit && attachedUnit.elevation == Elevation.LOW && otherUnit.elevation == Elevation.HIGH)
            {
                DetectUnit(otherUnit, false);
                continue;
            }

            // radar on mountain cannot detect units below
            if (attachedUnit is RadarUnit && attachedUnit.elevation == Elevation.HIGH && otherUnit is AirUnit && otherUnit.elevation == Elevation.LOW)
            {
                DetectUnit(otherUnit, false);
                continue;
            }

            // Air unit that is high can see everything that is high
            if (attachedUnit is AirUnit && attachedUnit.elevation == Elevation.HIGH && otherUnit.elevation == Elevation.HIGH)
            {
                DetectUnit(otherUnit, true);
                continue;
            }

            // radar on mountain can see other units that are high (With the exception of radar unit to radar unit)
            // and cannot see anything else
            if (attachedUnit.elevation == Elevation.HIGH && attachedUnit.isOnTerrain)
            {
                if (otherUnit.elevation == Elevation.HIGH)
                {
                    DetectUnit(otherUnit, true);
                    continue;
                }
                else
                {
                    DetectUnit(otherUnit, false);
                    continue;
                }
            }

            if (!IsInRange(attachedUnit.transform.localPosition, otherUnit.transform.localPosition))
            {
                DetectUnit(otherUnit, false);
                continue;
            }

            // check angle
            if (radarAngle < 360)
            {
                Vector3 direction = (otherUnit.transform.position - attachedUnit.transform.position).normalized;
                float angle = Vector3.Angle(direction, attachedUnit.transform.forward);

                if (angle > radarAngle / 2)
                {
                    DetectUnit(otherUnit, false);
                    continue;
                }
            }

            // Debug.Log("Detecting unit " + otherUnit.name);

            if (MapHeightChecker.Instance.CheckIsBlocked(attachedUnit.transform.localPosition, otherUnit.transform.localPosition))
            {
                DetectUnit(otherUnit, false);
                continue;
            }
            else
            {
                DetectUnit(otherUnit, true);
                continue;
            }

            // send a raycast from this to other, if it collides with elevation terrain first we know it is blocked
            /*
            RaycastHit hit;
            int mask = 1 << LayerMask.NameToLayer("Elevation");

            Physics.Raycast(attachedUnit.raycastPointLocation, otherUnit.raycastPointLocation - attachedUnit.raycastPointLocation, out hit, Vector3.Distance(transform.position, otherUnit.DetectionCollider.transform.position), mask);

            if (hit.collider != null && hit.collider.gameObject.layer == LayerMask.NameToLayer("Elevation"))
            {
                // check if distance to other collider is larger than distance to elevation, if it is than it should not be detected
                if (Vector3.Distance(attachedUnit.raycastPointLocation, hit.point) <= Vector3.Distance(otherUnit.raycastPointLocation, attachedUnit.raycastPointLocation))
                {
                    DetectUnit(otherUnit, false);
                    continue;
                }
            }
            */

            // DetectUnit(otherUnit, true);
        }
    }

    bool IsInRange(Vector3 startPos, Vector3 endPos)
    {
        float sqrDistance = Mathf.Pow(endPos.x - startPos.x, 2) + Mathf.Pow(endPos.z - startPos.z, 2);
        float distance = Mathf.Sqrt(sqrDistance);

        // Debug.Log("Distance is " + distance);

        return distance <= radarRange / Constants.NM_PER_UNIT;
    }

    public void DetectUnit(Unit unit, bool isDetect)
    {
        if (isDetect)
        {
            if (!detectedUnits.Contains(unit))
            {
                detectedUnits.Add(unit);
            }
            unit.IsDetected(true);
        }
        else
        {
            if (detectedUnits.Contains(unit))
            {
                detectedUnits.Remove(unit);
            }
            // unit.IsDetected(false);
        }
    }

    /// <summary>
    /// Set radar values and team
    /// </summary>
    /// <param name="range">Radar range as defined in data sheet</param>
    /// <param name="angle">Radar angle as defined in data sheet</param>
    /// <param name="team">Team the radar belongs to</param>
    public void Initialize(float range, float angle, Unit unit)
    {
        radarRange = range;
        radarAngle = angle;
        attachedUnit = unit;

        if (attachedUnit.team == GameDataManager.Instance.GetLocalPlayerTeam())
        {
            DetectionManager.Instance.allFriendlyRadars.Add(this);
        }
        isInitialized = true;

        detectedUnits = new List<Unit>();
        overlappedUnits = new List<Unit>();

        DrawRadialMesh();
        TurnOnRadar();
    }

    /// <summary>
    /// Generate radar mesh
    /// </summary>
    void DrawRadialMesh()
    {
        Vector3 newAngle = new Vector3(0, -90 - radarAngle / 2);
        float angleIncrease = radarAngle / numRays;
        leftRadarObj.Initialize(this, 0, newAngle, numRays / 2, angleIncrease, radarRange, false, isHalfCircle:radarAngle == 360f);
        rightRadarObj.Initialize(this, -angleIncrease * numRays / 2, newAngle, numRays / 2, angleIncrease, radarRange, true, isHalfCircle:radarAngle == 360f);
    }

    // Called during FixedUpdate when another collider is passing through the mesh collider
    private void OnTriggerEnter(Collider other)
    {
        if (!isOn || !isInitialized)
        {
            return;
        }

        if (other.gameObject.layer != LayerMask.NameToLayer("Detection"))
        {
            return;
        }

        // ignore if detecting the collider belonging to the same unit
        if (other.transform.parent == this.transform.parent)
        {
            return;
        }

        // ignore everything other than units
        Unit otherUnit = other.transform.parent.GetComponent<Unit>();
        if (otherUnit == null)
        {
            return;
        }

        // no point detecting unit of same team
        if (otherUnit.team == attachedUnit.team)
        {
            return;
        }

        // landed planes should not be able to detect anything and should not be detected
        if (otherUnit.elevation == Elevation.LANDED || attachedUnit.elevation == Elevation.LANDED)
        {
            return;
        }

        // radar units should not detect each other
        if (attachedUnit is RadarUnit && otherUnit is RadarUnit)
        {
            return;
        }

        if (!overlappedUnits.Contains(otherUnit))
        {
            overlappedUnits.Add(otherUnit);
        }

        /*
        // if other unit has radar turned off, ignore or remove from list if necessary
        if (!otherUnit.isRadarOn)
        {
            if (overlappedUnits.Contains(otherUnit))
            {
                overlappedUnits.Remove(otherUnit);
                otherUnit.IsDetected(false);
            }
            return;
        }

        // low air units cannot detect high units
        if (attachedUnit is AirUnit && attachedUnit.elevation == Elevation.LOW && otherUnit.elevation == Elevation.HIGH)
        {
            if (overlappedUnits.Contains(otherUnit))
            {
                overlappedUnits.Remove(otherUnit);
                otherUnit.IsDetected(false);
            }
            return;
        }

        // radar on mountain cannot detect units below
        if (attachedUnit is RadarUnit && attachedUnit.elevation == Elevation.HIGH && otherUnit is AirUnit && otherUnit.elevation == Elevation.LOW)
        {
            if (overlappedUnits.Contains(otherUnit))
            {
                overlappedUnits.Remove(otherUnit);
                otherUnit.IsDetected(false);
            }
            return;
        }

        // radar on mountain can see other units that are high (With the exception of radar unit to radar unit)
        // and cannot see anything else
        if (attachedUnit.elevation == Elevation.HIGH && attachedUnit.isOnTerrain)
        {
            if (otherUnit.elevation == Elevation.HIGH)
            {
                if (!overlappedUnits.Contains(otherUnit))
                {
                    overlappedUnits.Add(otherUnit);
                }
                otherUnit.IsDetected(true);
                return;
            }
            else
            {
                if (overlappedUnits.Contains(otherUnit))
                {
                    overlappedUnits.Remove(otherUnit);
                    otherUnit.IsDetected(false);
                }
                return;
            }
        }

        // send a raycast from this to other, if it collides with elevation terrain first we know it is blocked

        RaycastHit hit;
        int mask = 1 << LayerMask.NameToLayer("Elevation");

        Physics.Raycast(attachedUnit.raycastPointLocation, otherUnit.raycastPointLocation - attachedUnit.raycastPointLocation, out hit, Vector3.Distance(transform.position, other.transform.position), mask);

        if (hit.collider != null && hit.collider.gameObject.layer == LayerMask.NameToLayer("Elevation"))
        {
            // check if distance to other collider is larger than distance to elevation, if it is than it should not be detected
            if (Vector3.Distance(attachedUnit.raycastPointLocation, hit.point) <= Vector3.Distance(otherUnit.raycastPointLocation, attachedUnit.raycastPointLocation))
            {
                if (overlappedUnits.Contains(otherUnit))
                {
                    overlappedUnits.Remove(otherUnit);
                    otherUnit.IsDetected(false);
                }
                return;
            }
        }

        if (!overlappedUnits.Contains(otherUnit))
        {
            overlappedUnits.Add(otherUnit);
        }

        otherUnit.IsDetected(true);
        */
    }

    // Called when another collider exits the mesh collider
    private void OnTriggerExit(Collider other)
    {
        if (!isOn || !isInitialized)
        {
            return;
        }

        if (other.gameObject.layer != LayerMask.NameToLayer("Detection"))
        {
            return;
        }

        // ignore if detecting the collider belonging to the same unit
        if (other.transform.parent == this.transform.parent)
        {
            return;
        }

        // ignore everything other than units that have their radar on
        Unit otherUnit = other.transform.parent.GetComponent<Unit>();
        if (otherUnit == null)
        {
            return;
        }

        // no point detecting unit of same team
        if (otherUnit.team == attachedUnit.team)
        {
            return;
        }

        // can never detect when both are landed
        if (otherUnit.elevation == Elevation.LANDED && attachedUnit.elevation == Elevation.LANDED)
        {
            return;
        }

        if (overlappedUnits.Contains(otherUnit))
        {
            overlappedUnits.Remove(otherUnit);
            DetectUnit(otherUnit, false);
        }
    }

    /// <summary>
    /// Turns on radar collider and renderer.
    /// </summary>
    public void TurnOnRadar()
    {
        // ignore if there is no radar to turn on or if radar is already turned on
        if (radarAngle == 0 || radarRange == 0 || isOn)
        {
            return;
        }

        rightRadarObj.TurnOnRadar();
        leftRadarObj.TurnOnRadar();
        isOn = true;

        if (attachedUnit is RadarUnit) 
        {
            ((RadarUnit)attachedUnit).display?.SetDirty();
        }
    }

    /// <summary>
    /// Turns off radar collider and renderer, resets overlapped unit list
    /// </summary>
    public void TurnOffRadar()
    {
        // ignore if there is no radar to turn on or if radar is already turned off
        if (radarAngle == 0 || radarRange == 0 || !isOn)
        {
            return;
        }

        foreach (Unit unit in detectedUnits)
        {
            unit.IsDetected(false);
        }
        detectedUnits = new List<Unit>();
        overlappedUnits = new List<Unit>();

        rightRadarObj.TurnOffRadar();
        leftRadarObj.TurnOffRadar();
        isOn = false;
        if (attachedUnit is RadarUnit)
        {
            ((RadarUnit)attachedUnit).display?.SetDirty();
        }
    }

    /// <summary>
    /// Toggles radar on or off.
    /// </summary>
    public void ToggleRadar(bool isRadarOn)
    {
        if (isRadarOn)
        {
            TurnOnRadar();
        }
        else
        {
            TurnOffRadar();
        }
    }
}
