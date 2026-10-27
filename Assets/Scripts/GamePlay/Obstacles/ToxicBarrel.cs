using UnityEngine;

/// <summary>
/// A toxic hazard barrel that shatters on death or tank impact, dealing contact damage
/// and spawning a hazardous sludge puddle that slows and damages anything inside.
/// </summary>
[RequireComponent(typeof(Damageable))]
public class ToxicBarrel : MonoBehaviour
{
    [Header("Toxic Impact Settings")]
    [SerializeField] private int contactDamage = 10;
    [SerializeField] private GameObject hazardPuddlePrefab;
    [SerializeField] private GameObject shatterEffectPrefab;

    [Header("Ramming / Impact Trigger")]
    [SerializeField] private float rammingSpeedThreshold = 1.0f;

    private Damageable _damageable;
    private bool _hasShattered = false;

    private void Awake()
    {
        _damageable = GetComponent<Damageable>();
    }

    private void Start()
    {
        if (_damageable != null)
        {
            _damageable.OnDeath += Shatter;
        }
    }

    private void OnDestroy()
    {
        if (_damageable != null)
        {
            _damageable.OnDeath -= Shatter;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_hasShattered)
            return;

        var tankMovement = collision.gameObject.GetComponentInParent<TankMovement>();
        if (tankMovement != null)
        {
            // Deal contact damage to ramming tank
            var tankDamageable = collision.gameObject.GetComponentInParent<Damageable>();
            if (tankDamageable != null)
            {
                tankDamageable.TakeDamage(contactDamage);
            }

            if (tankMovement.CurrentSpeed >= rammingSpeedThreshold)
            {
                Shatter();
            }
        }
    }

    public void Shatter()
    {
        if (_hasShattered)
            return;

        _hasShattered = true;

        Vector3 spawnPos = transform.position;

        // 1. Spawn shatter visual feedback
        if (shatterEffectPrefab != null)
        {
            Instantiate(shatterEffectPrefab, spawnPos, Quaternion.identity);
        }

        // 2. Spawn Hazard Puddle (toxic slow/damage ground hazard)
        if (hazardPuddlePrefab != null)
        {
            Instantiate(hazardPuddlePrefab, spawnPos, Quaternion.identity);
        }

        // 3. Destroy barrel
        Destroy(gameObject);
    }
}
