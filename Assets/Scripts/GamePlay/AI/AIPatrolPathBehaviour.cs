using UnityEngine;

public class AIPatrolPathBehaviour : AIBehaviour
{
    [SerializeField]
    private PatrolPath patrolPath;

    [Range(0.1f, 2f)]
    [SerializeField]
    private float arriveDistance = 1f;

    [SerializeField]
    private float waitTime = 0.5f;

    [Header("Smooth Steering")]
    [Tooltip("Heading error (degrees) within which steering snaps to zero to avoid wobble.")]
    [SerializeField]
    private float angleDeadzone = 2f;

    [Tooltip("Heading error (degrees) at which full turn rate is applied.")]
    [SerializeField]
    private float smoothTurnAngle = 30f;

    [Tooltip("Heading error (degrees) above which the tank pivots in place before driving forward.")]
    [SerializeField]
    private float pivotAngleThreshold = 60f;

    [Range(0f, 1f)]
    [SerializeField]
    private float minTurnThrottle = 0.35f;

    [SerializeField]
    private bool isWaiting = false;

    private float currentWaitTimer = 0f;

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
            InitializePatrolTarget(currentPos, tankForward);
        }

        if (isWaiting)
        {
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
        if ((currentPos - currentPatrolTarget).sqrMagnitude <= sqrArriveDistance)
        {
            if (waitTime > 0f)
            {
                tank.HandleTankMovement(Vector2.zero);
                isWaiting = true;
                currentWaitTimer = waitTime;
                return;
            }

            AdvanceToNextWaypoint();
        }

        Vector2 directionToGo = currentPatrolTarget - currentPos;
        if (directionToGo.sqrMagnitude <= 0.001f)
        {
            tank.HandleTankMovement(Vector2.zero);
            return;
        }

        // Positive signedAngle = target is counter-clockwise (left) of tankForward.
        // TankMovement negates MoveTank input, so negative X turns CCW (left) and positive X turns CW (right).
        float signedAngle = Vector2.SignedAngle(tankForward, directionToGo);
        float absAngle = Mathf.Abs(signedAngle);

        float turnInput = absAngle <= angleDeadzone
            ? 0f
            : Mathf.Clamp(-signedAngle / Mathf.Max(1f, smoothTurnAngle), -1f, 1f);

        float forwardInput = absAngle >= pivotAngleThreshold
            ? 0f
            : Mathf.Lerp(1f, minTurnThrottle, absAngle / Mathf.Max(1f, pivotAngleThreshold));

        tank.HandleTankMovement(new Vector2(turnInput, forwardInput));
    }

    private void InitializePatrolTarget(Vector2 currentPos, Vector2 tankForward)
    {
        PatrolPath.PathPoint closest = patrolPath.GetClosestPathPoint(currentPos);
        PatrolPath.PathPoint chosen = closest;

        if (closest.Index >= 0)
        {
            PatrolPath.PathPoint next = patrolPath.GetNextPathPoint(closest.Index);
            Vector2 toClosest = closest.Position - currentPos;
            Vector2 toNext = next.Position - currentPos;

            bool alreadyAtClosest = toClosest.sqrMagnitude <= arriveDistance * arriveDistance;
            bool closestBehindNextAhead =
                toClosest.sqrMagnitude > 0.001f &&
                toNext.sqrMagnitude > 0.001f &&
                Vector2.Dot(tankForward, toClosest.normalized) < 0f &&
                Vector2.Dot(tankForward, toNext.normalized) > 0f;

            if ((alreadyAtClosest || closestBehindNextAhead) && next.Index >= 0)
            {
                chosen = next;
            }
        }

        currentIndex = chosen.Index;
        currentPatrolTarget = chosen.Position;
        isInitialized = true;
    }

    private void AdvanceToNextWaypoint()
    {
        PatrolPath.PathPoint nextPathPoint = patrolPath.GetNextPathPoint(currentIndex);
        currentPatrolTarget = nextPathPoint.Position;
        currentIndex = nextPathPoint.Index;
    }
}