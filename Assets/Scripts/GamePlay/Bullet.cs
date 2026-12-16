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
        if (((Vector2)transform.position - startPosition).sqrMagnitude >= maxDistanceSqr)
        {
            DisableBullet();
        }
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

    public void Initialize(GameObject owner = null)
    {
        ownerRoot = owner;
        startPosition = transform.position;
        maxDistanceSqr = bulletData != null ? bulletData.MaxDistance * bulletData.MaxDistance : 0f;
        rb2d.velocity = transform.up * (bulletData != null ? bulletData.Speed : 0f);

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.isTrigger)
            return;

        if (ownerRoot != null && (collision.gameObject == ownerRoot || collision.transform.IsChildOf(ownerRoot.transform)))
            return;

        Damageable damageable = collision.gameObject.GetComponent<Damageable>();
        OnHit?.Invoke();
        if (damageable != null && bulletData != null)
        {
            damageable.TakeDamage(bulletData.Damage);
        }
        DisableBullet();
    }
}