
using System;
using UnityEngine;

/**
 * Timer that spawns the Apex. The first spawn comes a random time between minSpawnDelay and maxSpawnDelay
 * after the scene loads. While an Apex is alive the timer is paused; once it despawns, a new random delay is
 * picked and the timer starts again from zero.
 */
[Serializable]
public class ApexSpawnConditionStrategy : TimerConditionStrategy
{
    [Tooltip("Shortest wait before an Apex spawns, in seconds. Counts from scene load, then from each despawn.")]
    public float minSpawnDelay = 240f;
    [Tooltip("Longest wait before an Apex spawns, in seconds. Counts from scene load, then from each despawn.")]
    public float maxSpawnDelay = 360f;

    private GameObject spawnedApex;
    private bool apexWasAlive;

    protected override void OnInitialize()
    {
        base.OnInitialize();
        spawnedApex = null;
        apexWasAlive = false;
        PickSpawnDelay();
    }

    protected override void OnUpdate()
    {
        if (spawnedApex != null)
        {
            apexWasAlive = true;
            Pause();
            ResetTimer();
        }
        else
        {
            // The Apex just despawned (or died): wait a fresh random delay before the next one.
            if (apexWasAlive)
            {
                apexWasAlive = false;
                PickSpawnDelay();
                ResetTimer();
            }
            IsRunning = true;
        }

        base.OnUpdate();
    }

    public void SetSpawnedApex(GameObject apex)
    {
        spawnedApex = apex;
    }

    private void PickSpawnDelay()
    {
        duration = UnityEngine.Random.Range(minSpawnDelay, Mathf.Max(minSpawnDelay, maxSpawnDelay));
    }

    public override string ToString()
    {
        return $"Apex Spawn Strategy";
    }
}
