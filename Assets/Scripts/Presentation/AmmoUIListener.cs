using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Basic event-driven HUD listener for weapon magazine, reserve ammo, and reload status.
/// Can track either a fixed weapon slot (e.g. 0 = primary, 1 = secondary) or follow TankController.ActiveWeapon.
/// </summary>
public class AmmoUIListener : MonoBehaviour
{
    [Header("Target Binding")]
    [SerializeField] private TankController tankController;
    [SerializeField] private bool followActiveWeapon = true;
    [SerializeField, Min(0)] private int weaponSlotIndex = 0;

    [Header("UI Elements (Optional)")]
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Slider reloadSlider;

    [Header("Text Formats")]
    [SerializeField] private string ammoFormat = "{0} / {1} | {2}";
    [SerializeField] private string infiniteSymbol = "∞";
    [SerializeField] private string reloadingLabel = "Reloading...";
    [SerializeField] private string emptyLabel = "Empty";

    private WeaponTurret boundWeapon;

    private void Awake()
    {
        ResolveTankController();
    }

    private void OnEnable()
    {
        if (tankController == null)
        {
            ResolveTankController();
        }

        if (tankController != null && followActiveWeapon)
        {
            tankController.OnActiveWeaponChanged += HandleActiveWeaponChanged;
        }

        BindTargetWeapon();
    }

    private void Start()
    {
        if (boundWeapon == null)
        {
            ResolveTankController();
            BindTargetWeapon();
        }
    }

    private void OnDisable()
    {
        if (tankController != null)
        {
            tankController.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
        }

        UnbindCurrentWeapon();
    }

    private void ResolveTankController()
    {
        if (tankController != null)
            return;

        tankController = GetComponentInParent<TankController>();
        if (tankController != null)
            return;

        if (GameManager.Instance != null && GameManager.Instance.Player != null)
        {
            tankController = GameManager.Instance.Player.GetComponentInChildren<TankController>();
            if (tankController != null)
                return;
        }

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            tankController = player.GetComponentInChildren<TankController>();
        }
    }

    private void BindTargetWeapon()
    {
        if (tankController == null)
            return;

        WeaponTurret target = followActiveWeapon
            ? tankController.ActiveWeapon
            : tankController.GetWeapon(weaponSlotIndex);

        HandleActiveWeaponChanged(target);
    }

    private void HandleActiveWeaponChanged(WeaponTurret newWeapon)
    {
        if (boundWeapon == newWeapon && newWeapon != null)
        {
            RefreshFromWeapon(newWeapon);
            return;
        }

        UnbindCurrentWeapon();
        boundWeapon = newWeapon;

        if (boundWeapon != null)
        {
            boundWeapon.OnAmmoChanged += HandleAmmoChanged;
            boundWeapon.OnReloadStarted += HandleReloadStarted;
            boundWeapon.OnReloading += HandleReloading;
            boundWeapon.OnReloadFinished += HandleReloadFinished;
            boundWeapon.OnAmmoExhausted += HandleAmmoExhausted;

            RefreshFromWeapon(boundWeapon);
        }
        else
        {
            if (ammoText != null) ammoText.text = string.Empty;
            if (statusText != null) statusText.text = string.Empty;
            if (reloadSlider != null) reloadSlider.value = 0f;
        }
    }

    private void UnbindCurrentWeapon()
    {
        if (boundWeapon == null)
            return;

        boundWeapon.OnAmmoChanged -= HandleAmmoChanged;
        boundWeapon.OnReloadStarted -= HandleReloadStarted;
        boundWeapon.OnReloading -= HandleReloading;
        boundWeapon.OnReloadFinished -= HandleReloadFinished;
        boundWeapon.OnAmmoExhausted -= HandleAmmoExhausted;
        boundWeapon = null;
    }

    private void RefreshFromWeapon(WeaponTurret weapon)
    {
        HandleAmmoChanged(weapon.CurrentAmmo, weapon.MagazineSize, weapon.ReserveAmmo, weapon.InfiniteReserve);

        if (weapon.IsReloading)
        {
            HandleReloadStarted();
            HandleReloading(weapon.ReloadProgress);
        }
        else if (weapon.CurrentAmmo <= 0 && !weapon.InfiniteReserve && weapon.ReserveAmmo <= 0)
        {
            HandleAmmoExhausted();
        }
        else
        {
            HandleReloadFinished();
        }
    }

    private void HandleAmmoChanged(int currentAmmo, int magazineSize, int reserveAmmo, bool infiniteReserve)
    {
        if (ammoText != null)
        {
            string reserveDisplay = infiniteReserve ? infiniteSymbol : reserveAmmo.ToString();
            ammoText.text = string.Format(ammoFormat, currentAmmo, magazineSize, reserveDisplay);
        }

        if (statusText != null && boundWeapon != null && !boundWeapon.IsReloading)
        {
            bool isCompletelyEmpty = currentAmmo <= 0 && !infiniteReserve && reserveAmmo <= 0;
            statusText.text = isCompletelyEmpty ? emptyLabel : string.Empty;
        }
    }

    private void HandleReloadStarted()
    {
        if (statusText != null)
        {
            statusText.text = reloadingLabel;
        }
    }

    private void HandleReloading(float progress)
    {
        if (reloadSlider != null)
        {
            reloadSlider.value = progress;
        }
    }

    private void HandleReloadFinished()
    {
        if (reloadSlider != null)
        {
            reloadSlider.value = 0f;
        }

        if (statusText != null && boundWeapon != null)
        {
            bool isCompletelyEmpty = boundWeapon.CurrentAmmo <= 0 && !boundWeapon.InfiniteReserve && boundWeapon.ReserveAmmo <= 0;
            statusText.text = isCompletelyEmpty ? emptyLabel : string.Empty;
        }
    }

    private void HandleAmmoExhausted()
    {
        if (statusText != null)
        {
            statusText.text = emptyLabel;
        }
    }
}
