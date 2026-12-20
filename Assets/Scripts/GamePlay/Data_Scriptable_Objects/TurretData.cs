using UnityEngine;

public enum WeaponCategory
{
    MachineGun,
    LightCannon,
    HeavyCannon
}

[CreateAssetMenu(fileName = "NewTurretData", menuName = "Data/TurretData")]
public class TurretData : ScriptableObject
{
    [Header("Projectile")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private BulletData bulletData;

    [Header("Weapon Classification")]
    [SerializeField] private WeaponCategory weaponCategory = WeaponCategory.LightCannon;

    [Header("Firing & Ammunition")]
    [Tooltip("Shots per second (higher = faster).")]
    [SerializeField, Min(0.01f)] private float fireRate = 2.5f;
    [SerializeField, Min(1)] private int magazineSize = 10;
    [SerializeField, Min(0)] private int startingReserveAmmo = 30;
    [SerializeField, Min(0f)] private float reloadTime = 1.5f;
    [SerializeField] private bool infiniteReserve = false;

    [Header("Firing Behaviour")]
    [SerializeField] private bool automaticFiring = false;
    [SerializeField] private bool simultaneousBarrels = false;

    public GameObject BulletPrefab => bulletPrefab;
    public BulletData BulletData => bulletData;
    public WeaponCategory WeaponCategory => weaponCategory;
    public float FireRate => fireRate;
    public float FireInterval => fireRate > 0f ? 1f / fireRate : 0f;
    public float ReloadDelay => FireInterval;
    public int MagazineSize => magazineSize;
    public int StartingReserveAmmo => startingReserveAmmo;
    public float ReloadTime => reloadTime;
    public bool InfiniteReserve => infiniteReserve;
    public bool AutomaticFiring => automaticFiring;
    public bool SimultaneousBarrels => simultaneousBarrels;
}
