using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private TankController tankController;
    [SerializeField] private Camera mainCamera;

    private void Awake()
    {
        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();

        if (tankController == null)
            tankController = GetComponentInChildren<TankController>();

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (inputHandler != null)
        {
            inputHandler.FirePerformed += HandleShoot;
            inputHandler.SecondaryFirePerformed += HandleSecondaryShoot;
            inputHandler.ReloadPerformed += HandleReload;
            inputHandler.SwitchWeaponPerformed += HandleSwitchWeapon;
        }
    }

    private void OnDisable()
    {
        if (inputHandler != null)
        {
            inputHandler.FirePerformed -= HandleShoot;
            inputHandler.SecondaryFirePerformed -= HandleSecondaryShoot;
            inputHandler.ReloadPerformed -= HandleReload;
            inputHandler.SwitchWeaponPerformed -= HandleSwitchWeapon;
        }
    }

    private void Update()
    {
        if (tankController == null || inputHandler == null)
            return;

        tankController.HandleTankMovement(inputHandler.MoveInput);
        tankController.HandleTurretRotation(GetMouseWorldPosition(inputHandler.LookInput));

        if (inputHandler.IsPrimaryFireHeld)
        {
            WeaponTurret active = tankController.ActiveWeapon;
            if (active != null && active.IsAutomatic)
            {
                active.Fire();
            }
        }

        if (inputHandler.IsSecondaryFireHeld)
        {
            WeaponTurret secondary = tankController.GetWeapon(1);
            if (secondary != null && secondary.IsAutomatic)
            {
                secondary.Fire();
            }
        }
    }

    public Vector2 GetMouseWorldPosition(Vector3 mouseScreenPosition)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return Vector2.zero;

        mouseScreenPosition.z = mainCamera.nearClipPlane;
        Vector2 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mouseScreenPosition);
        return mouseWorldPosition;
    }

    public void HandleShoot()
    {
        if (tankController != null)
        {
            tankController.FireActiveWeapon();
        }
    }

    public void HandleSecondaryShoot()
    {
        if (tankController != null)
        {
            tankController.FireWeapon(1);
        }
    }

    public void HandleReload()
    {
        if (tankController != null)
        {
            tankController.ReloadActiveWeapon();
        }
    }

    public void HandleSwitchWeapon()
    {
        if (tankController != null)
        {
            tankController.CycleWeapon();
        }
    }
}
