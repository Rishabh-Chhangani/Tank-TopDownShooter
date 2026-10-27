using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A temporary hazardous ground puddle (e.g. toxic sludge or oil) that applies
/// a speed reduction to tanks and deals periodic damage to entities inside it.
/// </summary>
public class HazardPuddle : MonoBehaviour
{
    [Header("Puddle Duration & Visuals")]
    [SerializeField] private float lifetime = 6f;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Hazard Effects")]
    [Tooltip("Movement speed multiplier applied to tanks inside the puddle (0.5 = 50% speed)")]
    [Range(0.1f, 1f)]
    [SerializeField] private float slowMultiplier = 0.5f;

    [SerializeField] private int periodicDamage = 2;
    [SerializeField] private float damageInterval = 1f;

    private readonly HashSet<TankMovement> _affectedTanks = new HashSet<TankMovement>();
    private readonly HashSet<Damageable> _affectedDamageables = new HashSet<Damageable>();

    private Coroutine _damageCoroutine;
    private SpriteRenderer _spriteRenderer;
    private bool _isFading = false;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        StartCoroutine(LifecycleRoutine());
        _damageCoroutine = StartCoroutine(PeriodicDamageRoutine());
    }

    private void OnDisable()
    {
        CleanupAffectedTanks();
    }

    private void OnDestroy()
    {
        CleanupAffectedTanks();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var tankMovement = other.GetComponentInParent<TankMovement>();
        if (tankMovement != null && !_affectedTanks.Contains(tankMovement))
        {
            _affectedTanks.Add(tankMovement);
            tankMovement.SpeedMultiplier = slowMultiplier;
        }

        var damageable = other.GetComponentInParent<Damageable>();
        if (damageable != null && !_affectedDamageables.Contains(damageable))
        {
            _affectedDamageables.Add(damageable);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var tankMovement = other.GetComponentInParent<TankMovement>();
        if (tankMovement != null && _affectedTanks.Contains(tankMovement))
        {
            tankMovement.SpeedMultiplier = 1f;
            _affectedTanks.Remove(tankMovement);
        }

        var damageable = other.GetComponentInParent<Damageable>();
        if (damageable != null && _affectedDamageables.Contains(damageable))
        {
            _affectedDamageables.Remove(damageable);
        }
    }

    private IEnumerator PeriodicDamageRoutine()
    {
        var waitInterval = new WaitForSeconds(damageInterval);

        while (!_isFading)
        {
            yield return waitInterval;

            if (periodicDamage <= 0)
                continue;

            // Copy to avoid modification during iteration
            var targets = new List<Damageable>(_affectedDamageables);
            foreach (var target in targets)
            {
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(periodicDamage);
                }
            }
        }
    }

    private IEnumerator LifecycleRoutine()
    {
        yield return new WaitForSeconds(lifetime - fadeDuration);

        _isFading = true;

        if (_spriteRenderer != null)
        {
            float elapsed = 0f;
            Color startColor = _spriteRenderer.color;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / fadeDuration);
                _spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                yield return null;
            }
        }

        CleanupAffectedTanks();
        Destroy(gameObject);
    }

    private void CleanupAffectedTanks()
    {
        foreach (var tank in _affectedTanks)
        {
            if (tank != null)
            {
                tank.SpeedMultiplier = 1f;
            }
        }
        _affectedTanks.Clear();
        _affectedDamageables.Clear();
    }
}
