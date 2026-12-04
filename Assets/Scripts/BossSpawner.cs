using UnityEngine;
using UnityEngine.AI;

// When the arena is created, the boss is spawned at this object's position.
public class BossSpawner : MonoBehaviour
{
    [Tooltip("The boss prefab (the one with the Boss script on it). It must be a prefab in your Assets folder.")]
    public GameObject bossPrefab;

    [Tooltip("Extra height above this object, in case the boss sinks into the floor.")]
    public float heightOffset = 0f;

    private bool spawned;

    // Start (not Awake) so the arena's NavMesh has already been built when the boss appears
    void Start()
    {
        SpawnBoss();
    }

    void SpawnBoss()
    {
        if (spawned) return;

        if (bossPrefab == null)
        {
            Debug.LogError("BossSpawner: no Boss Prefab assigned.", this);
            return;
        }

        spawned = true;

        Vector3 position = transform.position + Vector3.up * heightOffset;

        // If the boss walks using the NavMesh, snap the spawn point onto it
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            position = hit.position;
        }

        // Made a child of this object, so it is removed together with the arena
        Instantiate(bossPrefab, position, transform.rotation, transform);
    }

    // Shows where the boss will appear when this object is selected in the editor
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * heightOffset, 0.5f);
    }
}
