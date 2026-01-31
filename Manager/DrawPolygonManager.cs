using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class DrawPolygonManager : MonoBehaviour
{
    public static DrawPolygonManager Instance;

    public GameObject pointPrefab;
    public Transform parentTransform;
    public Material polyMat;
    public Material lineMat;
    public List<GameObject> pointObjs;

    private void Awake()
    {
        if (Instance)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
#if UNITY_EDITOR
#else
    Destroy(gameObject);
#endif
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            CreatePolygon();
        }
    }

    List<Vector3> vertices = new List<Vector3>();

    public void DrawPoint(Vector3 point)
    {
        Vector3 adjustedPoint = new Vector3(point.x, point.y - 10f, point.z);
        GameObject pointObj = Instantiate(pointPrefab, adjustedPoint, Quaternion.identity);
        pointObjs.Add(pointObj);
        vertices.Add(adjustedPoint);
    }

    public void CreatePolygon()
    {
        if (vertices.Count == 0)
        {
            return;
        }

        // add vertices above existing ones to make 3d polygon
        int vertexCount = vertices.Count;

        /*
        for (int i = 0; i < vertexCount; i++)
        {
            Vector3 vertex = vertices[i];
            vertices.Add(new Vector3(vertex.x, vertex.y + 20f, vertex.z));
        }
        */

        string timeString = System.DateTime.Now.ToString("ddMMyy-HHmmss");

        GameObject containerObj = new GameObject();
        containerObj.name = "ElevationMesh-" + timeString;
        containerObj.transform.parent = parentTransform;
        containerObj.transform.localPosition = Vector3.zero;
        containerObj.transform.localRotation = Quaternion.identity;

        GameObject polyObj = new GameObject();
        polyObj.name = "Mesh";
        polyObj.transform.parent = containerObj.transform;
        polyObj.layer = 13; // elevation layer
        MeshRenderer renderer = polyObj.AddComponent<MeshRenderer>();
        MeshFilter filter = polyObj.AddComponent<MeshFilter>();
        polyObj.AddComponent<ElevatedTerrainCollider>();

        List<Vector3> newVertices;
        Vector2[] uvs;
        int[] triangles;

        (newVertices, uvs, triangles) = GameUtils.SolidifyMesh(vertices, 20f);

        Mesh mesh = new Mesh();
        mesh.vertices = newVertices.ToArray();
        mesh.uv = uvs;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.Optimize();

        filter.mesh = mesh;
        renderer.material = polyMat;
        MeshCollider collider = polyObj.AddComponent<MeshCollider>();
        collider.convex = true;
        collider.isTrigger = true;

        // draw outline
        GameObject lineObj = new GameObject();
        lineObj.name = "Outline";
        lineObj.transform.parent = containerObj.transform;
        LineRenderer lineRenderer = lineObj.AddComponent<LineRenderer>();
        lineRenderer.positionCount = vertexCount;
        lineRenderer.SetPositions(newVertices.GetRange(vertexCount, vertexCount).ToArray());
        lineRenderer.loop = true;
        lineRenderer.material = lineMat;

        // remove points
        vertices.Clear();
        for(int i = pointObjs.Count - 1; i >= 0; i--)
        {
            Destroy(pointObjs[i]);
        }

        pointObjs.Clear();
        MouseController.Instance.SetSelectionMode(SelectionMode.DEFAULT);

#if UNITY_EDITOR
        // save mesh to disk
        var savePath = "Assets/Meshes/" + "SavedMesh-" + timeString + ".asset";
        Debug.Log("Saved Mesh to:" + savePath);
        AssetDatabase.CreateAsset(mesh, savePath);
#endif
    }
}
