using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// util to set particle system to automatically destroy itself when it is done playing
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class AutoDestroyPS : MonoBehaviour
{
    [SerializeField]
    bool toAutoDestroy = false;

    ParticleSystem ps;

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
    }

    void FixedUpdate()
    {
        if (toAutoDestroy && ps && ps.isStopped)
        {
            Destroy(gameObject);
        }
    }

    public void SetAutoDestroy(bool toAutoDestroy)
    {
        this.toAutoDestroy = toAutoDestroy;
    }
}
