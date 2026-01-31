using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Visual identifier component attached to units
/// </summary>
public class VisualIdentifier : MonoBehaviour
{
    // Number of rays for detection. Use a bigger number to make it more sensitive.
    public int numRays;
    [SerializeField]
    RadarPart visualRadar;
    [SerializeField]
    Unit attachedUnit;

    bool isInitialized = false;
    float currRange;

    public List<Interactable> overlappedInteractables { get; protected set; }


    void Awake()
    {
        // Initialize();
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (!isInitialized)
        {
            return;
        }

        foreach (Interactable interactable in overlappedInteractables)
        {
            if (interactable is Unit)
            {
                Unit otherUnit = interactable as Unit;

                if (otherUnit == null)
                {
                    continue;
                }

                if (attachedUnit.elevation == Elevation.LOW && otherUnit.elevation == Elevation.HIGH)
                {
                    otherUnit.IsDetected(false);
                    otherUnit.IsIdentified(false);
                    continue;
                }

                // Air unit that is high can see everything that is high
                if (attachedUnit is AirUnit && attachedUnit.elevation == Elevation.HIGH && otherUnit.elevation == Elevation.HIGH)
                {
                    otherUnit.IsDetected(true);
                    otherUnit.IsIdentified(true);
                    continue;
                }

                // radar on mountain can see other units that are high and cannot see anything else
                if (attachedUnit.elevation == Elevation.HIGH && attachedUnit.isOnTerrain)
                {
                    if (otherUnit.elevation == Elevation.HIGH)
                    {
                        otherUnit.IsDetected(true);
                        otherUnit.IsIdentified(true);
                        continue;
                    }
                    else
                    {
                        otherUnit.IsDetected(false);
                        otherUnit.IsIdentified(false);
                        continue;
                    }
                }

                /*
                if (!IsInRange(attachedUnit.transform.localPosition, otherUnit.transform.localPosition))
                {
                    otherUnit.IsDetected(false);
                    otherUnit.IsIdentified(false);
                    continue;
                }
                */

                if (MapHeightChecker.Instance.CheckIsBlocked(attachedUnit.transform.localPosition, otherUnit.transform.localPosition))
                {
                    otherUnit.IsDetected(false);
                    otherUnit.IsIdentified(false);
                    continue;
                }
                else
                {
                    otherUnit.IsDetected(true);
                    otherUnit.IsIdentified(true);
                    continue;
                }

                // send a raycast from this to other, if it collides with elevation terrain first we know it is blocked
                /*
                RaycastHit hit;
                int mask = 1 << LayerMask.NameToLayer("Elevation");

                Physics.Raycast(attachedUnit.raycastPointLocation, otherUnit.raycastPointLocation - attachedUnit.raycastPointLocation, out hit, Vector3.Distance(transform.position, otherUnit.DetectionCollider.transform.position), mask);
                Debug.DrawRay(attachedUnit.raycastPointLocation, otherUnit.raycastPointLocation - attachedUnit.raycastPointLocation, Color.red, 0.05f);

                if (hit.collider != null && hit.collider.gameObject.layer == LayerMask.NameToLayer("Elevation"))
                {
                    // check if distance to other collider is larger than distance to elevation, if it is than it should not be detected
                    if (Vector3.Distance(attachedUnit.raycastPointLocation, hit.point) <= Vector3.Distance(otherUnit.raycastPointLocation, attachedUnit.raycastPointLocation))
                    {
                        otherUnit.IsDetected(false);
                        otherUnit.IsIdentified(false);
                        continue;
                    }
                }
                */

                // otherUnit.IsDetected(true);
                // otherUnit.IsIdentified(true);
            }
            else if (interactable is Building)
            {
                interactable.IsIdentified(true);
            }

        }
    }

    bool IsInRange(Vector3 startPos, Vector3 endPos)
    {
        float sqrDistance = Mathf.Pow(endPos.x - startPos.x, 2) + Mathf.Pow(endPos.z - startPos.z, 2);
        float distance = Mathf.Sqrt(sqrDistance);

        // Debug.Log("Distance is " + distance);
        return distance <= currRange / Constants.NM_PER_UNIT;
    }

    public void Initialize(float visualRange)
    {
        overlappedInteractables = new List<Interactable>();
        float angleIncrease = 360f / numRays;
        currRange = visualRange;
        visualRadar.DrawRadialMesh(0, Vector3.zero, numRays, angleIncrease, currRange, false, true, transparentLine: true);
        isInitialized = true;
    }

    public void UpdateRange(float newRange)
    {
        if (currRange != newRange)
        {
            float angleIncrease = 360f / numRays;
            visualRadar.DrawRadialMesh(0, Vector3.zero, numRays, angleIncrease, newRange, false, true, transparentLine:true);
            currRange = newRange;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isInitialized)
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

        // ignore everything other than interactables
        Interactable otherInteractable = other.transform.parent.GetComponent<Interactable>();
        if (otherInteractable == null)
        {
            return;
        }

        // no point detecting unit of same team
        if (otherInteractable.team == attachedUnit.team)
        {
            return;
        }


        if (!overlappedInteractables.Contains(otherInteractable))
        {
            overlappedInteractables.Add(otherInteractable);
        }

        /*
        if (otherInteractable is Unit)
        {
            var otherUnit = otherInteractable as Unit;
            otherUnit.IsDetected(true);
        }

        otherInteractable.IsIdentified(true);
        */
    }

    private void OnTriggerExit(Collider other)
    {
        if (!isInitialized)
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
        Interactable otherInteractable = other.transform.parent.GetComponent<Interactable>();
        if (otherInteractable == null)
        {
            return;
        }

        // no point detecting unit of same team
        if (otherInteractable.team == attachedUnit.team)
        {
            return;
        }

        /*
        // if unit is still being detected then its identity is remembered so it is still identified
        if (otherUnit.isDetected)
        {
            return;
        }
        */

        if (overlappedInteractables.Contains(otherInteractable))
        {
            overlappedInteractables.Remove(otherInteractable);
        }

        // otherUnit.IsIdentified(false);
        if (otherInteractable is Unit)
        {
            var otherUnit = otherInteractable as Unit;
            otherUnit.IsDetected(false);
        }
        else
        {
            otherInteractable.IsIdentified(false);
        }
    }
}
