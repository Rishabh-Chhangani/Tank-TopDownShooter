using UnityEngine;

public class AIPatrolPathBehaviour : AIBehaviour
{
    [SerializeField]
    private PatrolPath patrolPath;

    [Range(0.1f, 2f)]
    [SerializeField]
    private float arriveDistance = 1f;

    [SerializeField]
    private float waitTime = 0f;

    [Header("Smooth Steering")]
    [Tooltip("Distance before a waypoint where steering begins blending smoothly toward the next waypoint (only when waitTime <= 0).")]
    [SerializeField]
    private float cornerBlendDistance = 2.0f;

    [Tooltip("Heading error (degrees) within which steering snaps to zero to avoid wobble.")]
    [SerializeField]
    private float angleDeadzone = 2f;

    [Tooltip("Heading error (degrees) at which full turn rate is applied.")]
    [SerializeField]
    private float smoothTurnAngle = 35f;

    [Tooltip("How quickly steering input ramps up/down for smooth direction transitions.")]
    [SerializeField]
    private float turnSmoothingSpeed = 6f;

    [Tooltip("Heading error (degrees) above which the tank pivots in place before driving forward.")]
    [SerializeField]
    private float pivotAngleThreshold = 110f;

    [Range(0f, 1f)]
    [SerializeField]
    private float minTurnThrottle = 0.35f;

    [SerializeField]
    private bool isWaiting = false;

    private float currentWaitTimer = 0f;
    private float currentTurnInput = 0f;

    [SerializeField]
    private Vector2 currentPatrolTarget = Vector2.zero;

    private bool isInitialized = false;

    private int currentIndex = -1;

    private void Awake()
    {
        if (patrolPath == null)
        {
            patrolPath = GetComponentInChildren<PatrolPath>();
        }
    }

    public override void PerformAction(
        TankController tank,
        AIDetector aiDetector)
    {
        if (tank == null || patrolPath == null || patrolPath.Length < 2)
            return;

        Transform tankTransform = tank.TankMovement != null
            ? tank.TankMovement.transform
            : tank.transform;

        Vector2 currentPos = tankTransform.position;
        Vector2 tankForward = -tankTransform.up;

        if (!isInitialized)
        {
            InitializePatrolTarget();
        }

        if (currentIndex < 0)
        {
            tank.HandleTankMovement(Vector2.zero);
            return;
        }

        if (isWaiting)
        {
            currentTurnInput = 0f;
            tank.HandleTankMovement(Vector2.zero);
            currentWaitTimer -= Time.deltaTime;
            if (currentWaitTimer <= 0f)
            {
                AdvanceToNextWaypoint();
                isWaiting = false;
            }
            return;
        }

        float sqrArriveDistance = arriveDistance * arriveDistance;
        float sqrDistanceToTarget = (currentPos - currentPatrolTarget).sqrMagnitude;
        if (sqrDistanceToTarget <= sqrArriveDistance)
        {
            if (waitTime > 0f)
            {
                currentTurnInput = 0f;
                tank.HandleTankMovement(Vector2.zero);
                isWaiting = true;
                currentWaitTimer = waitTime;
                return;
            }

            int advanceCount = 0;
            while (sqrDistanceToTarget <= sqrArriveDistance && advanceCount < patrolPath.Length)
            {
                AdvanceToNextWaypoint();
                sqrDistanceToTarget = (currentPos - currentPatrolTarget).sqrMagnitude;
                advanceCount++;
            }
        }

        Vector2 steerTarget = currentPatrolTarget;
        if (waitTime <= 0f && cornerBlendDistance > arriveDistance)
        {
            float distanceToTarget = Mathf.Sqrt(sqrDistanceToTarget);
            if (distanceToTarget < cornerBlendDistance)
            {
                PatrolPath.PathPoint nextPoint = patrolPath.GetNextPathPoint(currentIndex);
                if (nextPoint.Index >= 0)
                {
                    float blendT = 1f - Mathf.Clamp01(
                        (distanceToTarget - arriveDistance) / (cornerBlendDistance - arriveDistance));
                    steerTarget = Vector2.Lerp(currentPatrolTarget, nextPoint.Position, blendT * 0.5f);
                }
            }
        }

        Vector2 directionToGo = steerTarget - currentPos;
        if (directionToGo.sqrMagnitude <= 0.001f)
        {
            currentTurnInput = 0f;
            tank.HandleTankMovement(Vector2.zero);
            return;
        }

        // Positive signedAngle = target is counter-clockwise (left) of tankForward.
        // TankMovement negates MoveTank input, so negative X turns CCW (left) and positive X turns CW (right).
        float signedAngle = Vector2.SignedAngle(tankForward, directionToGo);
        float absAngle = Mathf.Abs(signedAngle);

        float targetTurnInput = absAngle <= angleDeadzone
            ? 0f
            : Mathf.Clamp(-signedAngle / Mathf.Max(1f, smoothTurnAngle), -1f, 1f);

        currentTurnInput = Mathf.MoveTowards(
            currentTurnInput,
            targetTurnInput,
            Mathf.Max(0.1f, turnSmoothingSpeed) * Time.deltaTime);

        float forwardInput = absAngle >= pivotAngleThreshold
            ? 0f
            : Mathf.Lerp(1f, minTurnThrottle, absAngle / Mathf.Max(1f, pivotAngleThreshold));

        tank.HandleTankMovement(new Vector2(currentTurnInput, forwardInput));
    }

    private void InitializePatrolTarget()
    {
        PatrolPath.PathPoint firstPoint = patrolPath.GetFirstPathPoint();
        currentIndex = firstPoint.Index;
        currentPatrolTarget = firstPoint.Position;
        isInitialized = currentIndex >= 0;
    }

    private void AdvanceToNextWaypoint()
    {
        PatrolPath.PathPoint nextPathPoint = patrolPath.GetNextPathPoint(currentIndex);
        currentPatrolTarget = nextPathPoint.Position;
        currentIndex = nextPathPoint.Index;
    }
}