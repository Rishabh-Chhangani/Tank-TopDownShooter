using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool IsPrimaryFireHeld { get; private set; }
    public bool IsSecondaryFireHeld { get; private set; }

    public event Action FirePerformed;
    public event Action SecondaryFirePerformed;
    public event Action ReloadPerformed;
    public event Action SwitchWeaponPerformed;
    public event Action PausePerformed;

    public void OnMove(InputValue value)
    {
        MoveInput = value.Get<Vector2>();
    }

    public void OnLook(InputValue value)
    {
        LookInput = value.Get<Vector2>();
    }

    public void OnFire(InputValue value)
    {
        IsPrimaryFireHeld = value.isPressed;
        if (value.isPressed)
            FirePerformed?.Invoke();
    }

    public void OnSecondaryFire(InputValue value)
    {
        IsSecondaryFireHeld = value.isPressed;
        if (value.isPressed)
            SecondaryFirePerformed?.Invoke();
    }

    public void OnReload(InputValue value)
    {
        if (value.isPressed)
            ReloadPerformed?.Invoke();
    }

    public void OnSwitchWeapon(InputValue value)
    {
        if (value.isPressed)
            SwitchWeaponPerformed?.Invoke();
    }

    public void OnPause(InputValue value)
    {
        if (value.isPressed)
            PausePerformed?.Invoke();
    }
}
