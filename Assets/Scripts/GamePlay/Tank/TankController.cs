using System;
using System.Collections.Generic;
using UnityEngine;

public class TankController : MonoBehaviour
{
    [SerializeField] private TankMovement tankMovement;
    [SerializeField] private AimTurret aimTurret;
    [SerializeField] private WeaponTurret[] weapon;
    [SerializeField] private AmmoInventory ammoInventory;
    [SerializeField] private int activeWeaponIndex = 0;

    public TankMovement TankMovement => tankMovement;
    public AimTurret AimTurret => aimTurret;
    public IReadOnlyList<WeaponTurret> Weapon => weapon;
    public AmmoInventory AmmoInventory => ammoInventory;
    public int ActiveWeaponIndex => activeWeaponIndex;
    public WeaponTurret ActiveWeapon => GetWeapon(activeWeaponIndex);

    public event Action<WeaponTurret> OnActiveWeaponChanged;

    private void Awake()
    {
        if (tankMovement == null) tankMovement = GetComponent<TankMovement>();
        if (aimTurret == null) aimTurret = GetComponentInChildren<AimTurret>();
        if (weapon == null || weapon.Length == 0) weapon = GetComponentsInChildren<WeaponTurret>();
        if (ammoInventory == null) ammoInventory = GetComponentInChildren<AmmoInventory>();

        ClampActiveWeaponIndex();
    }

    public WeaponTurret GetWeapon(int slotIndex)
    {
        if (weapon == null || slotIndex < 0 || slotIndex >= weapon.Length)
            return null;

        return weapon[slotIndex];
    }

    public void SwitchWeapon(int slotIndex)
    {
        if (weapon == null || slotIndex < 0 || slotIndex >= weapon.Length)
            return;

        if (activeWeaponIndex == slotIndex)
            return;

        activeWeaponIndex = slotIndex;
        OnActiveWeaponChanged?.Invoke(ActiveWeapon);
    }

    public void CycleWeapon(int step = 1)
    {
        if (weapon == null || weapon.Length <= 1)
            return;

        int nextIndex = ((activeWeaponIndex + step) % weapon.Length + weapon.Length) % weapon.Length;
        SwitchWeapon(nextIndex);
    }

    public void HandleTankMovement(Vector2 movementVector)
    {
        if (tankMovement == null)
            return;

        tankMovement.MoveTank(movementVector);
    }

    public void HandleTurretRotation(Vector2 targetPosition)
    {
        if (aimTurret == null)
            return;

        aimTurret.RotateTurret(targetPosition);
    }

    public void HandleShoot()
    {
        if (weapon == null)
            return;

        foreach (var w in weapon)
        {
            if (w != null)
            {
                w.Fire();
            }
        }
    }

    public void FireActiveWeapon()
    {
        ActiveWeapon?.Fire();
    }

    public void FireWeapon(int slotIndex)
    {
        GetWeapon(slotIndex)?.Fire();
    }

    public void ReloadActiveWeapon()
    {
        ActiveWeapon?.StartReload();
    }

    public void ReloadWeapon(int slotIndex)
    {
        GetWeapon(slotIndex)?.StartReload();
    }

    public void ResetAllWeapons()
    {
        ammoInventory?.ResetToDefaults();

        if (weapon == null)
            return;

        foreach (var w in weapon)
        {
            if (w != null)
            {
                w.ResetWeaponState();
            }
        }
    }

    private void ClampActiveWeaponIndex()
    {
        if (weapon == null || weapon.Length == 0)
        {
            activeWeaponIndex = 0;
            return;
        }

        activeWeaponIndex = Mathf.Clamp(activeWeaponIndex, 0, weapon.Length - 1);
    }
}
