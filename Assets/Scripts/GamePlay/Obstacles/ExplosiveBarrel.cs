using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An explosive barrel that detonates when its health reaches zero (bullet hit)
/// or when rammed by a tank at speed, dealing AOE damage to players, enemies, and nearby barrels.
/// </summary>
[RequireComponent(typeof(Damageable))]
public class ExplosiveBarrel : MonoBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField] private int explosionDamage = 50;
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private LayerMask affectedLayers;
    [SerializeField] private GameObject explosionPrefab;

    [Header("Ramming / Impact Trigger")]
    [Tooltip("Minimum tank speed to trigger instantaneous detonation upon collision")]
    [SerializeField] private float rammingSpeedThreshold = 1.5f;

    [Header("Physics Impulse")]
    [SerializeField] private float explosionForce = 5f;

    private Damageable _damageable;
    private bool _hasDetonated = false;

    private void Awake()
    {
        _damageable = GetComponent<Damageable>();
        if (affectedLayers == 0)
        {
            // Default to Player, Enemy, and Hitable if not explicitly assigned
            affectedLayers = LayerMask.GetMask("Player", "Enemy", "Hitable", "Default");
        }
    }

    private void Start()
    {
        if (_damageable != null)
        {
            _damageable.OnDeath += Detonate;
        }
    }

    private void OnDestroy()
    {
        if (_damageable != null)
        {
            _damageable.OnDeath -= Detonate;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_hasDetonated)
            return;

        var tankMovement = collision.gameObject.GetComponentInParent<TankMovement>();
        if (tankMovement != null)
        {
            if (tankMovement.CurrentSpeed >= rammingSpeedThreshold)
            {
                Detonate();
            }
        }
    }

    public void Detonate()
    {
        if (_hasDetonated)
            return;

        _hasDetonated = true;

        Vector2 explosionPos = transform.position;

        // 1. Visual explosion feedback
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, explosionPos, Quaternion.identity);
        }

        // 2. Query all colliders within blast radius
        Collider2D[] colliders = Physics2D.OverlapCircleAll(explosionPos, explosionRadius, affectedLayers);
        HashSet<Damageable> hitDamageables = new HashSet<Damageable>();

        foreach (var col in colliders)
        {
            if (col == null || col.gameObject == gameObject)
                continue;

            // Apply damage (avoid double damaging child/parent colliders)
            var targetDamageable = col.GetComponentInParent<Damageable>();
            if (targetDamageable != null && !hitDamageables.Contains(targetDamageable))
            {
                hitDamageables.Add(targetDamageable);

                // Calculate falloff damage based on distance
                float distance = Vector2.Distance(explosionPos, targetDamageable.transform.position);
                float falloff = Mathf.Clamp01(1f - (distance / explosionRadius));
                int finalDamage = Mathf.RoundToInt(explosionDamage * Mathf.Max(0.4f, falloff));

                targetDamageable.TakeDamage(finalDamage);
            }

            // Apply knockback impulse
            var rb = col.attachedRigidbody;
            if (rb != null)
            {
                Vector2 dir = (rb.position - explosionPos).normalized;
                rb.AddForce(dir * explosionForce, ForceMode2D.Impulse);
            }
        }

        // 3. Destroy barrel
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
