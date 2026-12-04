using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Lava : MonoBehaviour
{
    [Tooltip("How close to the lava counts as touching it.")]
    public float reach = 0.2f;

    private Collider lavaCollider;
    private PlayerHealth player;

    void Start()
    {
        lavaCollider = GetComponent<Collider>();
        Debug.Log("Lava active on: " + name + " size: " + lavaCollider.bounds.size);
    }

    void Update()
    {
        // The player may not exist yet when the room is generated
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player == null) return;
        }

        if (player.currentHealth <= 0) return;

        CharacterController body = player.GetComponent<CharacterController>();
        if (body == null) return;

        Bounds area = lavaCollider.bounds;
        area.Expand(reach * 2f);

        if (area.Intersects(body.bounds))
        {
            Debug.Log("Player hit lava: " + name);
            player.TakeDamage(player.currentHealth);
        }
    }
}