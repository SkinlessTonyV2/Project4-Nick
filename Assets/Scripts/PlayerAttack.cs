using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    public float attackRange = 2f;
    public int attackDamage = 1;

    [Header("Block Settings")]
    [Tooltip("True while the right mouse button is held.")]
    public bool isBlocking;

    [Header("Block Knockback")]
    public float blockRange = 1.5f;
    public float knockbackForce = 0.2f;
    public float knockbackCooldown = 0.3f;

    // Damage bought from upgrade stations, added on top of the base attack damage
    public static int extraDamagePurchased = 0;

    private float nextKnockbackTime;

    void Update()
    {
        if (Mouse.current == null) return;

        // Hold right click to block
        isBlocking = Mouse.current.rightButton.isPressed;

        if (isBlocking)
        {
            // Push nearby enemies away while blocking
            BounceEnemies();
        }
        else if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            // Left click to attack (can't attack while blocking)
            Attack();
        }
    }

    void Attack()
    {
        // Includes trigger colliders, which some enemies use as their only collider
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, attackRange, ~0, QueryTriggerInteraction.Collide);

        // Hit the closest enemy in range, not just whichever Unity lists first
        Hazard closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider hitCollider in hitColliders)
        {
            // Also finds a Hazard that sits on a parent of the collider
            Hazard hazard = hitCollider.GetComponentInParent<Hazard>();
            if (hazard == null) continue;

            float distance = (hazard.transform.position - transform.position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = hazard;
            }
        }

        // Damages only the closest target
        if (closest != null)
        {
            int totalDamage = attackDamage + extraDamagePurchased;
            closest.TakeDamage(totalDamage);
            Debug.Log("PlayerAttack: hit " + closest.name + " for " + totalDamage + ", health left " + closest.health);
        }
        else
        {
            Debug.Log("PlayerAttack: no enemy within range " + attackRange);
        }
    }

    void BounceEnemies()
    {
        if (Time.time < nextKnockbackTime) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, blockRange);
        bool pushedAny = false;

        foreach (Collider hit in hits)
        {
            if (!hit.CompareTag("Enemy")) continue;

            Rigidbody rb = hit.attachedRigidbody;
            if (rb == null) continue;

            // Push horizontally, directly away from the player
            Vector3 dir = hit.transform.position - transform.position;
            dir.y = 0f;
            dir.Normalize();

            rb.AddForce(dir * knockbackForce, ForceMode.Impulse);
            pushedAny = true;
        }

        if (pushedAny) nextKnockbackTime = Time.time + knockbackCooldown;
    }

    // Draw ranges in the editor: yellow = attack, cyan = block knockback
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, blockRange);
    }
}

