using System;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    private Rigidbody2D rb2d;
    private TrailRenderer trailRenderer;

    [SerializeField] private BulletData bulletData;

    public BulletData BulletData
    {
        get => bulletData;
        set => bulletData = value;
    }

    private Vector2 startPosition;
    private float maxDistanceSqr = 0f;
    private float elapsedTime = 0f;
    private float falloffStartTime = 0f;
    private bool hasPassedMaxDistance = false;
    private GameObject ownerRoot;

    public event Action OnHit;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        trailRenderer = GetComponent<TrailRenderer>();
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
        }
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;

        if (!hasPassedMaxDistance && ((Vector2)transform.position - startPosition).sqrMagnitude >= maxDistanceSqr)
        {
            hasPassedMaxDistance = true;
            falloffStartTime = elapsedTime;
        }

        if (bulletData != null && bulletData.LifeTime > 0f && elapsedTime >= bulletData.LifeTime)
        {
            ExplodeAndDisable();
        }
    }

    private void ExplodeAndDisable()
    {
        OnHit?.Invoke();
        DisableBullet();
    }

    private void DisableBullet()
    {
        rb2d.velocity = Vector2.zero;
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            trailRenderer.Clear();
        }
        gameObject.SetActive(false);
    }

    public void Initialize(GameObject owner = null, BulletData overrideData = null)
    {
        if (overrideData != null)
        {
            bulletData = overrideData;
        }

        ownerRoot = owner;
        startPosition = transform.position;
        elapsedTime = 0f;
        falloffStartTime = 0f;
        hasPassedMaxDistance = false;
        maxDistanceSqr = bulletData != null ? bulletData.MaxDistance * bulletData.MaxDistance : 0f;
        rb2d.velocity = transform.up * (bulletData != null ? bulletData.Speed : 0f);

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }
    }

    private int CalculateDamage()
    {
        if (bulletData == null || bulletData.Damage <= 0)
            return 0;

        if (!hasPassedMaxDistance)
            return bulletData.Damage;

        float multiplier;
        if (bulletData.LifeTime <= falloffStartTime)
        {
            multiplier = bulletData.MinDamageMultiplier;
        }
        else
        {
            float t = Mathf.Clamp01((elapsedTime - falloffStartTime) / (bulletData.LifeTime - falloffStartTime));
            multiplier = Mathf.Lerp(1f, bulletData.MinDamageMultiplier, t);
        }

        return Mathf.Max(1, Mathf.RoundToInt(bulletData.Damage * multiplier));
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.isTrigger)
            return;

        if (ownerRoot != null && (collision.gameObject == ownerRoot || collision.transform.IsChildOf(ownerRoot.transform)))
            return;

        Damageable damageable = collision.gameObject.GetComponentInParent<Damageable>();
        if (damageable != null && bulletData != null)
        {
            damageable.TakeDamage(CalculateDamage());
        }
        ExplodeAndDisable();
    }
}
