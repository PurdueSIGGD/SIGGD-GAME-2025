using SIGGD.Goap;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ApexSpawnExternalEvent : ExternalEventTriggerer
{
    [Tooltip("Possible spawn locations for Apex")]
    [SerializeField] Transform[] possibleSpawnPoints;

    [Tooltip("Spawn points closer than this to the target location will be ignored. Indicated by magenta wire spheres")]
    [SerializeField] float minimumSpawnDistance = 30f;

    [Tooltip("How far a spawn point may be from the Apex NavMesh and still be used. Points placed in the air are first dropped to the ground below them")]
    [SerializeField] float spawnSnapRadius = 10f;

    [Tooltip("How far the target (player) position may be from the Apex NavMesh, e.g. when standing on a rock or ledge")]
    [SerializeField] float targetSnapRadius = 15f;

    [Tooltip("How far below a spawn point to look for the ground")]
    [SerializeField] float groundProbeDistance = 50f;

    [SerializeField] GameObject apexPrefab;
    [SerializeField] QuestEventBroadcaster questEventBroadcaster;

    Apex apexScript;
    GameObject spawnedApex = null;

    private static readonly string apexSpawnSound = "ApexOnSpawnPassiveGrow";

    public override void TriggerExternalEvent()
    {
        if (spawnedApex != null)
        {
            return;
        }

        if (possibleSpawnPoints == null || possibleSpawnPoints.Length == 0)
        {
            Debug.LogError("ApexSpawnExternalEvent: no spawn points provided - populate list of spawn points in editor");
            return;
        }

        // Each creature type has its own NavMesh. Every query here must use the Apex's, otherwise the spawn point
        // and the path check are tested against a NavMesh the Apex cannot walk on.
        NavMeshQueryFilter apexNavFilter = GetApexNavFilter();

        // TODO: replace with trigger event location
        Vector3 rawTargetPos = PlayerID.Instance.transform.position;
        Vector3 targetPos = rawTargetPos;
        bool targetOnNavMesh = NavMesh.SamplePosition(rawTargetPos, out NavMeshHit targetHit, targetSnapRadius, apexNavFilter);
        if (targetOnNavMesh)
        {
            targetPos = targetHit.position;
        }

        var orderedSpawns = possibleSpawnPoints
            .Where(sp => sp != null && Vector3.Distance(sp.position, targetPos) > minimumSpawnDistance)
            .OrderBy(sp => Vector3.Distance(sp.position, targetPos))
            .ToList();

        if (orderedSpawns.Count == 0)
        {
            Debug.LogError("ApexSpawnExternalEvent: no viable spawn points founds - spawn points too close to target location, adjust minimumSpawnDistance");
            return;
        }

        // Pick the spawn point with the shortest complete path to the target. If none has one, fall back to the
        // closest spawn point that is on the Apex NavMesh.
        Vector3 spawnPos = Pathfinding.ERR_VECTOR;
        Transform spawnPoint = null;
        float bestPathLength = float.PositiveInfinity;
        Vector3 fallbackPos = Pathfinding.ERR_VECTOR;
        Transform fallbackPoint = null;

        NavMeshPath path = new NavMeshPath();
        var report = new StringBuilder();
        report.Append($"ApexSpawnExternalEvent: target {rawTargetPos} -> {(targetOnNavMesh ? targetPos.ToString() : "NOT on Apex NavMesh")}\n");

        foreach (var sp in orderedSpawns)
        {
            float straightDistance = Vector3.Distance(sp.position, targetPos);

            if (!TrySnapSpawnPoint(sp.position, apexNavFilter, out Vector3 candidate))
            {
                report.Append($"  {sp.name} ({straightDistance:0} m): not on Apex NavMesh\n");
                continue;
            }

            if (fallbackPoint == null)
            {
                fallbackPos = candidate;
                fallbackPoint = sp;
            }

            if (!targetOnNavMesh)
            {
                report.Append($"  {sp.name} ({straightDistance:0} m): on NavMesh, path not checked\n");
                continue;
            }

            NavMesh.CalculatePath(candidate, targetPos, apexNavFilter, path);
            if (path.status != NavMeshPathStatus.PathComplete)
            {
                report.Append($"  {sp.name} ({straightDistance:0} m): {path.status}\n");
                continue;
            }

            float pathLength = GetPathLength(path);
            report.Append($"  {sp.name} ({straightDistance:0} m): PathComplete, {pathLength:0} m\n");
            if (pathLength < bestPathLength)
            {
                bestPathLength = pathLength;
                spawnPos = candidate;
                spawnPoint = sp;
            }
        }

        if (spawnPoint == null)
        {
            if (fallbackPoint == null)
            {
                Debug.LogError(report + "ApexSpawnExternalEvent: no viable spawn point found - none is on the Apex NavMesh");
                return;
            }
            spawnPos = fallbackPos;
            spawnPoint = fallbackPoint;
            report.Append($"No spawn point has a complete path to the target. Falling back to the closest one on the NavMesh: {spawnPoint.name}");
            Debug.LogWarning(report.ToString());
        }
        else
        {
            report.Append($"Chose {spawnPoint.name} (path {bestPathLength:0} m)");
            Debug.Log(report.ToString());
        }

        Debug.Log("ApexSpawnExternalEvent: Spawning apex at location: " + spawnPos);
        spawnedApex = Instantiate(apexPrefab, spawnPos, transform.rotation);
        apexScript = spawnedApex.GetComponent<Apex>();
        apexScript.InitializeApex(targetPos);

        Debug.Log("Spawned Apex. Playing audio.");
        AudioManager.Instance.PlayOneShotNoAsync(apexSpawnSound, spawnPos);

        // the timer broadcaster is optional: a scene can spawn the Apex some other way and leave it unassigned
        if (questEventBroadcaster != null && questEventBroadcaster.conditionStrategy is ApexSpawnConditionStrategy apexSpawnStrategy)
        {
            apexSpawnStrategy.SetSpawnedApex(spawnedApex);
        }
        else
        {
            Debug.Log("ApexSpawnExternalEvent: Apex Spawner not using Apex Spawn strategy");
        }
    }

    private NavMeshQueryFilter GetApexNavFilter()
    {
        var apexAgent = apexPrefab != null ? apexPrefab.GetComponent<NavMeshAgent>() : null;
        return new NavMeshQueryFilter
        {
            agentTypeID = apexAgent != null ? apexAgent.agentTypeID : 0,
            // same areas the Apex's own path queries use (NavSteering.AgentFilter)
            areaMask = apexAgent != null ? apexAgent.areaMask : NavMesh.AllAreas
        };
    }

    /// <summary>
    /// Finds the Apex NavMesh position for a spawn point. Spawn points are often placed a few metres in the air,
    /// so the ground directly below the point is tried first, then the closest NavMesh within spawnSnapRadius.
    /// </summary>
    private bool TrySnapSpawnPoint(Vector3 point, NavMeshQueryFilter filter, out Vector3 result)
    {
        if (Physics.Raycast(point + Vector3.up, Vector3.down, out RaycastHit groundHit, groundProbeDistance + 1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && NavMesh.SamplePosition(groundHit.point, out NavMeshHit groundNavHit, 2f, filter))
        {
            result = groundNavHit.position;
            return true;
        }

        if (NavMesh.SamplePosition(point, out NavMeshHit hit, spawnSnapRadius, filter))
        {
            result = hit.position;
            return true;
        }

        result = Pathfinding.ERR_VECTOR;
        return false;
    }

    private static float GetPathLength(NavMeshPath path)
    {
        float length = 0f;
        Vector3[] corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
        {
            length += Vector3.Distance(corners[i - 1], corners[i]);
        }
        return length;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (possibleSpawnPoints == null || possibleSpawnPoints.Length == 0) return;

        foreach (var sp in possibleSpawnPoints)
        {
            if (sp == null) continue;

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(sp.position, minimumSpawnDistance);

            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(sp.position, 1f);

            Handles.Label(sp.position + Vector3.up * 5f, "Apex Spawn Point");
        }
    }

    [Button]
    private void TestSpawn()
    {
        TriggerExternalEvent();
    }
#endif
}
