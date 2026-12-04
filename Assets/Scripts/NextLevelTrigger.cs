using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class NextLevelTrigger : MonoBehaviour
{
    [Tooltip("Optional. If empty, the DungeonGenerator in the scene is found automatically.")]
    public DungeonGenerator dungeon;

    [Tooltip("Seconds before this can trigger again. The player has several colliders, so this stops it firing more than once.")]
    public float cooldown = 2f;

    [Tooltip("Fires when the player enters, just before the next level is generated.")]
    public UnityEvent onExitReached;

    private float nextUseTime;

    void Awake()
    {
        Collider col = GetComponent<Collider>();

        // A trigger mesh collider has to be convex
        if (col is MeshCollider meshCollider)
        {
            meshCollider.convex = true;
        }

        col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextUseTime) return;

        if (dungeon == null)
        {
            dungeon = FindFirstObjectByType<DungeonGenerator>();
        }

        if (dungeon == null)
        {
            Debug.LogError("NextLevelTrigger: no DungeonGenerator found in the scene.", this);
            return;
        }

        nextUseTime = Time.time + cooldown;

        onExitReached.Invoke();
        dungeon.NextRun();
    }
}

