
using System;
using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]

public class TankMovement : MonoBehaviour
{
    private Rigidbody2D rb;
  
   

    private Vector2 movementVector;
    [SerializeField] private TankMovementData movementData;

    [SerializeField] private float currentSpeed = 0f;
    private float currentDriveDirection = 1f;

    public TankMovementData MovementData
    {
        get => movementData;
        set => movementData = value;
    }

    public float CurrentSpeed => currentSpeed;
    public float CurrentDriveDirection => currentDriveDirection;
    public float SpeedMultiplier { get; set; } = 1f;

    public event Action<float> OnSpeedChange;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            Debug.LogError("Rigidbody2D not found.");
            enabled = false;
            return;
        }

    }

    public void MoveTank(Vector2 movementVector) => this.movementVector = -movementVector;

    private void UpdateSpeed(Vector2 movementInput)
    {
        if (movementData == null)
            return;

        float verticalInput = movementInput.y;

        if (Mathf.Abs(verticalInput) > 0.01f)
        {
            currentSpeed += movementData.Acceleration * Time.fixedDeltaTime;
            currentSpeed = Mathf.Clamp(currentSpeed, 0f, movementData.MaxSpeed);

            currentDriveDirection = Mathf.Sign(verticalInput);
        }
        else
        {
            currentSpeed -= movementData.Deceleration * Time.fixedDeltaTime;
            currentSpeed = Mathf.Clamp(currentSpeed, 0f, movementData.MaxSpeed);
        }

        OnSpeedChange?.Invoke(currentSpeed);
    }

    private void RotateTank(Vector2 movementInput)
    {
        if (movementData != null)
        {
            rb.MoveRotation(rb.rotation + movementInput.x * movementData.RotationSpeed * Time.fixedDeltaTime);
        }
    }
    

    private void FixedUpdate()
    {
       
        UpdateSpeed(movementVector);
        RotateTank(movementVector);
        Vector2 velocity = (Vector2)transform.up * (currentSpeed * SpeedMultiplier) * currentDriveDirection;
      

        rb.velocity = velocity;
    }


    
}
