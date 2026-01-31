using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ObjectPoolItem
{
    public string tag;
    public int amountToPool;
    public GameObject objectToPool;
    public bool shouldExpand;
}

/// <summary>
/// Simple script for object pooling, use this for prefabs that will be spawned and despawned frequently
/// </summary>
public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance;

    public Dictionary<string, List<GameObject>> pooledObjectsDict;
    public Dictionary<string, ObjectPoolItem> itemsDict;
    public List<ObjectPoolItem> itemsToPool;

    private void Awake()
    {
        Instance = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        pooledObjectsDict = new Dictionary<string, List<GameObject>>();
        itemsDict = new Dictionary<string, ObjectPoolItem>();
        foreach (ObjectPoolItem item in itemsToPool)
        {
            List<GameObject> pooledObjects = new List<GameObject>();
            itemsDict.Add(item.tag, item);
            for (int i = 0; i < item.amountToPool; i++)
            {
                GameObject obj = Instantiate(item.objectToPool, transform);
                obj.SetActive(false);
                pooledObjects.Add(obj);
            }
            pooledObjectsDict.Add(item.tag, pooledObjects);
        }
    }

    /// <summary>
    /// Sets an object in the pool to active and returns it
    /// If there are no objects in the pool and shouldExpand is set to true, another one is instantiated
    /// If not, returns null
    /// </summary>
    /// <param name="tag"></param>
    /// <returns></returns>
    public GameObject GetPooledObject(string tag)
    {
        if (!pooledObjectsDict.ContainsKey(tag))
        {
            return null;
        }

        List<GameObject> pooledObjects = pooledObjectsDict[tag];
        for (int i = 0; i < pooledObjects.Count; i++)
        {
            if (!pooledObjects[i].activeInHierarchy)
            {
                pooledObjects[i].SetActive(true);
                return pooledObjects[i];
            }
        }

        ObjectPoolItem item = itemsDict[tag];
        if (item.shouldExpand)
        {
            GameObject obj = Instantiate(item.objectToPool, transform);
            obj.SetActive(true);
            pooledObjects.Add(obj);
            return obj;
        }

        return null;
    }

    /// <summary>
    /// Sets a game object to a given scale (necessary due to autoscaling) and returns it to the pool
    /// </summary>
    /// <param name="go"></param>
    /// <param name="scale"></param>
    public void ReturnToPool(GameObject go, Vector3 scale)
    {
        go.transform.parent = transform;
        go.transform.localScale = scale;
        go.SetActive(false);
    }

    /// <summary>
    /// Removes all pooled objects
    /// </summary>
    public void ClearPooledObjects()
    {
        foreach (string key in pooledObjectsDict.Keys)
        {
            foreach (GameObject obj in pooledObjectsDict[key])
            {
                Destroy(obj);
            }
        }
    }

}
