using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Class for generating left/right part of radar mesh
/// </summary>
public class RadarPart : MonoBehaviour
{
    Mesh mesh;
    MeshCollider meshCollider;
    MeshRenderer meshRenderer;
    LineRenderer lineRenderer;

    Vector3 origin = Vector3.zero;
    List<Vector3> vertices;
    bool isRight = false;
    bool meshInitialized = false;

    bool isFullCircle = false;
    bool isHalfCircle = false;

    public List<Unit> overlappedUnits { get; protected set; }
    public bool isOn { get; protected set; } = false;
    bool isInitialized = false;

    public Unit attachedUnit;
    Radar parentRadar;

    public void Initialize(Radar parentRadar, float startAngle, Vector3 angleOffset, int numRays, float angleIncrease, float radarRange, bool isRight, bool isFullCircle = false, bool isHalfCircle = false)
    {
        DrawRadialMesh(startAngle, angleOffset, numRays, angleIncrease, radarRange, isRight, isFullCircle, isHalfCircle);
        isInitialized = true;
        this.parentRadar = parentRadar;
        overlappedUnits = new List<Unit>();
        attachedUnit = parentRadar.attachedUnit;
    }

    /// <summary>
    /// Generate radar mesh
    /// </summary>
    /// <param name="startAngle"></param>
    /// <param name="angleOffset"></param>
    /// <param name="numRays"></param>
    /// <param name="angleIncrease"></param>
    /// <param name="radarRange"></param>
    /// <param name="parent"></param>
    public void DrawRadialMesh(float startAngle, Vector3 angleOffset, int numRays, float angleIncrease, float radarRange, bool isRight, bool isFullCircle = false, bool isHalfCircle = false, bool transparentLine = false)
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;
        meshCollider = GetComponent<MeshCollider>();
        meshRenderer = GetComponent<MeshRenderer>();
        lineRenderer = GetComponentInChildren<LineRenderer>();

        vertices = new List<Vector3>();

        // first point is always the starting point of the radar
        vertices.Add(origin);

        float angle = startAngle;
        // Split angle into multiple segments and raycast along each line
        for (int i = 0; i <= numRays; i++)
        {
            Vector3 vertex;

            vertex = origin + GetVectorFromAngle(angle - angleOffset.y) * (radarRange / Constants.NM_PER_UNIT);

            // Add vertex to list of vertices
            vertices.Add(vertex);

            angle -= angleIncrease;
        }

        // At this point vertices can form a 2D mesh that goes around the elevation terrain but we want a 3D convex mesh collider

        List<Vector3> newVertices;
        Vector2[] uv;
        int[] triangles;

        (newVertices, uv, triangles) = GameUtils.SolidifyMesh(vertices, -1f);

        // Set 3D mesh values
        mesh.Clear();
        mesh.vertices = newVertices.ToArray();
        mesh.uv = uv;
        mesh.triangles = triangles;

        // Set newly generated mesh to mesh collider
        meshCollider.sharedMesh = null;
        meshCollider.sharedMesh = mesh;

        this.isRight = isRight;
        this.isFullCircle = isFullCircle;
        this.isHalfCircle = isHalfCircle;
        meshInitialized = true;

        // draw radar outline
        // generate positions for line renderer
        List<Vector3> localVertices = new List<Vector3>();

        for (int i = 0; i < vertices.Count; i++)
        {
            if (vertices[i] == Vector3.zero && isFullCircle)
            {
                continue;
            }

            // line renderer uses world positions
            Vector3 worldPosition = transform.TransformPoint(vertices[i]);
            float yPos = worldPosition.y + (worldPosition.z - transform.position.z) * Mathf.Tan(5f / 180f * Mathf.PI) + 10f;
            worldPosition = new Vector3(worldPosition.x, yPos, worldPosition.z);
            localVertices.Add(transform.InverseTransformPoint(worldPosition));
        }

        if (isHalfCircle)
        {
            localVertices.RemoveAt(0);
        }
        else if (isRight)
        {
            Vector3 v = localVertices[0];
            localVertices.RemoveAt(0);
            localVertices.Add(v);
        }

        lineRenderer.positionCount = localVertices.Count;
        lineRenderer.SetPositions(localVertices.ToArray());
        float alpha = transparentLine? 0f: 1.0f;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(alpha, 0.0f), new GradientAlphaKey(alpha, 1.0f) }
        );
        lineRenderer.colorGradient = gradient;
    }

    /// <summary>
    /// Get world space vector given angle on the XZ plane, taking into account elevation on Y axis.
    /// </summary>
    /// <param name="angle">Angle on XZ plane in degrees</param>
    /// <param name="elevation">Elevation angle on Y axis in degrees </param>
    /// <returns></returns>
    Vector3 GetVectorFromAngle(float angle, float elevation = 0f)
    {
        float angleRad = angle * (Mathf.PI / 180f);

        return new Vector3(
            Mathf.Cos(angleRad),
            Mathf.Tan(Mathf.Sin(angleRad) * elevation * Mathf.PI / 180f),
            Mathf.Sin(angleRad)
        );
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
            parentRadar.DetectUnit(otherUnit, false);
        }
    }

    public void TurnOnRadar()
    {
        // meshRenderer.enabled = true;
        lineRenderer.enabled = true;
        // meshCollider.enabled = true;
        isOn = true;
    }

    public void TurnOffRadar()
    {
        // meshRenderer.enabled = false;
        lineRenderer.enabled = false;
        meshCollider.enabled = false;
        isOn = false;
    }
}
