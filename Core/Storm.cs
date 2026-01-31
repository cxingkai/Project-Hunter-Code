
using Newtonsoft.Json.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Storm : MonoBehaviour
{
    public long spawnTime { get; protected set; } = -1;
    [SerializeField]
    Collider collider;
    List<Interactable> stormedInteractables;

    public void Initialize(long spawnTime)
    {
        this.spawnTime = spawnTime;
        stormedInteractables = new List<Interactable>();
    }

    // Called during FixedUpdate when another collider is passing through the mesh collider
    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Detection"))
        {
            return;
        }

        // ignore everything other than units
        Interactable otherInteractable = other.transform.parent.GetComponent<Interactable>();
        if (otherInteractable == null)
        {
            return;
        }

        otherInteractable.IsStormed(true);
        if (!stormedInteractables.Contains(otherInteractable))
        {
            stormedInteractables.Add(otherInteractable);
        }
    }

    // Called when another collider exits the mesh collider
    private void OnTriggerExit(Collider other)
    {
        // Debug.Log("Stormn On trigger exit");

        if (other.gameObject.layer != LayerMask.NameToLayer("Detection"))
        {
            return;
        }

        // ignore everything other than units that have their radar on
        Interactable otherInteractable = other.transform.parent.GetComponent<Interactable>();
        if (otherInteractable == null)
        {
            return;
        }

        otherInteractable.IsStormed(false);
        if (stormedInteractables.Contains(otherInteractable))
        {
            stormedInteractables.Remove(otherInteractable);
        }
    }

    private void OnDestroy()
    {
        collider.enabled = false;
        foreach (Interactable interactable in stormedInteractables)
        {
            interactable.IsStormed(false);
        }
    }

    public JObject ToSerializedJObject()
    {
        JObject copy = new JObject();
        copy.Add(new JProperty("created_at", spawnTime));
        copy.Add(new JProperty("pos_x", transform.localPosition.x.ToString("0.00")));
        copy.Add(new JProperty("pos_z", transform.localPosition.z.ToString("0.00")));
        return copy;
    }
}
