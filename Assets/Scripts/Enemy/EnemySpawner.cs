using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class EnemySpawner
{
    // Gives each room except the start and exit rooms a chance to spawn this floor's enemy.
    public static void SpawnInRooms(
        GameObject[] floorEnemies,
        int floor,
        Dictionary<int, GameObject> rooms,
        int startCell,
        int exitCell,
        float spawnChance,
        bool useNavMesh)
    {
        if (floorEnemies == null || floorEnemies.Length == 0) return;

        // One enemy type per floor; the last entry is reused if the list is shorter than the floor number
        GameObject prefab = floorEnemies[Mathf.Min(floor - 1, floorEnemies.Length - 1)];

        if (prefab == null) return;

        int missed = 0;

        foreach (KeyValuePair<int, GameObject> pair in rooms)
        {
            GameObject room = pair.Value;

            if (pair.Key == startCell || pair.Key == exitCell || room == null) continue;

            // Rolls separately for each room whether an enemy spawns there
            if (spawnChance <= 0f || Random.value > spawnChance) continue;

            Renderer[] renderers = room.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;

            Bounds bounds = renderers[0].bounds;
            for (int r = 1; r < renderers.Length; r++)
            {
                bounds.Encapsulate(renderers[r].bounds);
            }

            float floorY = room.transform.position.y;
            bool found = false;
            Vector3 spawnPos = Vector3.zero;

            // Pick a random spot in the middle of the room that is on the NavMesh
            for (int attempt = 0; attempt < 10 && !found; attempt++)
            {
                Vector3 candidate = new Vector3(
                    bounds.center.x + Random.Range(-bounds.extents.x, bounds.extents.x) * 0.6f,
                    floorY,
                    bounds.center.z + Random.Range(-bounds.extents.z, bounds.extents.z) * 0.6f);

                if (useNavMesh)
                {
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    {
                        spawnPos = hit.position;
                        found = true;
                    }
                }
                else
                {
                    spawnPos = candidate + Vector3.up * 0.5f;
                    found = true;
                }
            }

            if (!found)
            {
                missed++;
                continue;
            }

            Object.Instantiate(prefab, spawnPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), room.transform);
        }

        if (missed > 0)
        {
            Debug.LogWarning("EnemySpawner: " + missed + " rooms had no spot on the NavMesh, so no enemy was spawned there.");
        }
    }
}
