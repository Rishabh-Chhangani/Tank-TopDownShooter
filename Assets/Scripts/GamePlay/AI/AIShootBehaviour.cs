using UnityEngine;

public class AIShootBehaviour : AIBehaviour
{
    [Range(1f, 180f)]
    [SerializeField] private float fieldOfVisionForShooting = 60f;

    public float FieldOfVisionForShooting => fieldOfVisionForShooting;

    public override void PerformAction(
        TankController tank,
        AIDetector aiDetector)
    {
        if (tank == null ||
            aiDetector == null ||
            aiDetector.Target == null ||
            tank.AimTurret == null)
        {
            return;
        }

        if (!aiDetector.IsTargetInShootingRange(tank.transform))
            return;

        if (!aiDetector.TargetVisible)
            return;

        tank.HandleTurretRotation(aiDetector.Target.position);

        if (!TargetInFOV(tank, aiDetector))
            return;

        // WeaponTurret.FireRate is the single source of truth for shot timing and reload state.
        tank.HandleShoot();
    }

    private bool TargetInFOV(
        TankController tank,
        AIDetector aiDetector)
    {
        if (aiDetector == null ||
            aiDetector.Target == null ||
            tank == null ||
            tank.AimTurret == null)
        {
            return false;
        }

        Vector2 direction =
            aiDetector.Target.position -
            tank.AimTurret.transform.position;

        float angle =
            Vector2.Angle(
                -tank.AimTurret.transform.up,
                direction);

        return angle < fieldOfVisionForShooting / 2f;
    }
}
