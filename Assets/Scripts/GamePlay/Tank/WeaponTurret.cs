using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ObjectPool))]
public class WeaponTurret : MonoBehaviour
{
    private TankController tankController;
    private AmmoInventory ammoInventory;
    private Collider2D[] tankColliders;
    private ObjectPool bulletPool;

    [SerializeField] private List<Transform> turretBarrels;
    [SerializeField] private TurretData turretData;
    [SerializeField] private int bulletPoolCount = 10;

    private int currentAmmo = 0;
    private float fireCooldownTimer = 0f;
    private float reloadTimer = 0f;
    private bool isReloading = false;
    private int nextBarrelIndex = 0;

    public IReadOnlyList<Transform> TurretBarrels => turretBarrels;
    public TurretData TurretData
    {
        get => turretData;
        set => turretData = value;
    }

    public bool CanShoot => !isReloading && fireCooldownTimer <= 0f && currentAmmo > 0;
    public bool IsReloading => isReloading;
    public bool IsAutomatic => turretData != null && turretData.AutomaticFiring;
    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => turretData != null ? turretData.MagazineSize : 0;
    public int ReserveAmmo => GetReserveAmmo();
    public bool InfiniteReserve => turretData != null && turretData.InfiniteReserve;
    public float CurrentReloadDelay => fireCooldownTimer;
    public float ReloadProgress => (isReloading && turretData != null && turretData.ReloadTime > 0f)
        ? 1f - Mathf.Clamp01(reloadTimer / turretData.ReloadTime)
        : 0f;

    public event Action OnShoot, OnCanShoot;
    public event Action<Transform> OnBarrelFired;
    public event Action OnReloadStarted, OnReloadFinished, OnAmmoExhausted;
    public event Action<float> OnReloading;
    public event Action<int, int, int, bool> OnAmmoChanged;

    private void Awake()
    {
        tankColliders = GetComponentsInParent<Collider2D>();
        bulletPool = GetComponent<ObjectPool>();
        tankController = GetComponentInParent<TankController>();
        ammoInventory = GetComponentInParent<AmmoInventory>();

        if (ammoInventory == null)
        {
            GameObject owner = tankController != null ? tankController.gameObject : transform.root.gameObject;
            ammoInventory = owner.GetComponent<AmmoInventory>();
            if (ammoInventory == null)
            {
                ammoInventory = owner.AddComponent<AmmoInventory>();
            }
        }

        if (turretData == null || turretData.BulletPrefab == null)
        {
            Debug.LogError($"[{nameof(WeaponTurret)}] TurretData or BulletPrefab is not assigned on '{gameObject.name}'.", this);
            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        if (ammoInventory != null)
        {
            ammoInventory.OnReserveChanged += HandleReserveChanged;
        }
    }

    private void Start()
    {
        if (turretData != null)
        {
            bulletPool.Initialize(turretData.BulletPrefab, bulletPoolCount, bulletPool.MaxPoolSize);
            ammoInventory.EnsureCategoryInitialized(turretData.WeaponCategory, turretData.StartingReserveAmmo);
        }

        ResetWeaponState();
    }

    private void OnDisable()
    {
        if (ammoInventory != null)
        {
            ammoInventory.OnReserveChanged -= HandleReserveChanged;
        }

        // Cancel active reload on disable/destruction without transferring reserve ammo.
        if (isReloading)
        {
            isReloading = false;
            reloadTimer = 0f;
            OnReloading?.Invoke(0f);
            OnReloadFinished?.Invoke();
        }
    }

    private void Update()
    {
        if (fireCooldownTimer > 0f)
        {
            fireCooldownTimer -= Time.deltaTime;
            if (fireCooldownTimer < 0f)
            {
                fireCooldownTimer = 0f;
            }
        }

        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;
            float totalReloadTime = turretData != null ? turretData.ReloadTime : 1f;
            float progress = totalReloadTime > 0f ? 1f - Mathf.Clamp01(reloadTimer / totalReloadTime) : 1f;
            OnReloading?.Invoke(progress);

            if (reloadTimer <= 0f)
            {
                CompleteReload();
            }
        }
    }

    public void ResetWeaponState()
    {
        fireCooldownTimer = 0f;
        reloadTimer = 0f;
        isReloading = false;
        nextBarrelIndex = 0;
        currentAmmo = turretData != null ? turretData.MagazineSize : 0;

        OnReloading?.Invoke(0f);
        NotifyAmmoChanged();
    }

    public void Fire()
    {
        if (turretData == null)
            return;

        if (isReloading || fireCooldownTimer > 0f)
        {
            OnCanShoot?.Invoke();
            return;
        }

        if (currentAmmo <= 0)
        {
            if (CanReload())
            {
                StartReload();
            }
            else
            {
                OnAmmoExhausted?.Invoke();
                OnCanShoot?.Invoke();
            }
            return;
        }

        List<Transform> validBarrels = CollectValidBarrels();
        if (validBarrels.Count == 0)
            return;

        int shotsToFire = turretData.SimultaneousBarrels
            ? Mathf.Min(validBarrels.Count, currentAmmo)
            : 1;

        for (int i = 0; i < shotsToFire; i++)
        {
            int barrelIndex = nextBarrelIndex % validBarrels.Count;
            Transform barrel = validBarrels[barrelIndex];
            nextBarrelIndex = (barrelIndex + 1) % validBarrels.Count;

            SpawnProjectileFromBarrel(barrel);
            currentAmmo--;
            OnBarrelFired?.Invoke(barrel);
        }

        fireCooldownTimer = turretData.FireInterval;
        OnShoot?.Invoke();
        NotifyAmmoChanged();

        if (currentAmmo <= 0)
        {
            if (CanReload())
            {
                StartReload();
            }
            else
            {
                OnAmmoExhausted?.Invoke();
            }
        }
    }

    public bool StartReload()
    {
        if (turretData == null || isReloading || currentAmmo >= turretData.MagazineSize || !CanReload())
            return false;

        if (turretData.ReloadTime <= 0f)
        {
            CompleteReload();
            return true;
        }

        isReloading = true;
        reloadTimer = turretData.ReloadTime;
        OnReloadStarted?.Invoke();
        OnReloading?.Invoke(0f);
        return true;
    }

    public bool CanReload()
    {
        if (turretData == null || currentAmmo >= turretData.MagazineSize)
            return false;

        return turretData.InfiniteReserve || GetReserveAmmo() > 0;
    }

    public void NotifyAmmoChanged()
    {
        OnAmmoChanged?.Invoke(currentAmmo, MagazineSize, GetReserveAmmo(), InfiniteReserve);
    }

    private int GetReserveAmmo()
    {
        if (turretData == null || turretData.InfiniteReserve || ammoInventory == null)
            return 0;

        return ammoInventory.GetReserve(turretData.WeaponCategory);
    }

    private void CompleteReload()
    {
        if (turretData != null)
        {
            int needed = Mathf.Max(0, turretData.MagazineSize - currentAmmo);
            if (turretData.InfiniteReserve)
            {
                currentAmmo = turretData.MagazineSize;
            }
            else if (ammoInventory != null && needed > 0)
            {
                currentAmmo += ammoInventory.ConsumeReserve(turretData.WeaponCategory, needed);
            }
        }

        isReloading = false;
        reloadTimer = 0f;
        OnReloading?.Invoke(0f);
        OnReloadFinished?.Invoke();
        NotifyAmmoChanged();
    }

    private void HandleReserveChanged(WeaponCategory category, int _)
    {
        if (turretData != null && turretData.WeaponCategory == category)
        {
            NotifyAmmoChanged();
        }
    }

    private List<Transform> CollectValidBarrels()
    {
        var result = new List<Transform>();
        if (turretBarrels == null)
            return result;

        foreach (var barrel in turretBarrels)
        {
            if (barrel != null)
            {
                result.Add(barrel);
            }
        }
        return result;
    }

    private void SpawnProjectileFromBarrel(Transform barrel)
    {
        GameObject bulletObj = bulletPool.CreateObject();
        if (bulletObj == null)
            return;

        bulletObj.transform.position = barrel.position;
        bulletObj.transform.rotation = barrel.rotation;

        GameObject owner = tankController != null ? tankController.gameObject : transform.root.gameObject;
        Bullet bullet = bulletObj.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.Initialize(owner, turretData.BulletData);
        }

        Collider2D bulletCollider = bulletObj.GetComponent<Collider2D>();
        if (bulletCollider != null && tankColliders != null)
        {
            foreach (var col in tankColliders)
            {
                if (col != null)
                {
                    Physics2D.IgnoreCollision(bulletCollider, col);
                }
            }
        }
    }
}
