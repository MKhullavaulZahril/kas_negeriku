using BT;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Pemanah: menjaga jarak, menembak sambil bergerak menyamping.
///
/// Selector (Root)
///  ├ Sequence Flee      : IsRecovering?                       -> Flee
///  ├ Sequence Retreat   : CanSee? , TooClose?                 -> Retreat
///  ├ Sequence Alarm     : CanSee?                             -> Cooldown( RaiseAlarm )
///  ├ Sequence Engage    : CanSee? , InShootRange?             -> Parallel( Strafe , Cooldown( Shoot ) )
///  ├ Sequence Chase     : CanSee?                             -> Chase (mendekat sampai dalam jangkauan)
///  ├ Sequence Investigate
///  └ Patrol
/// </summary>
public class ArcherAI : EnemyBase
{
    [Header("Archer")]
    public float shootRange = 16f;
    public float minRange = 6f;
    public float shootCooldown = 1.6f;
    public float arrowDamage = 8f;
    public float arrowSpeed = 16f;
    public float strafeSpeed = 3f;

    private float strafeDir = 1f;
    private float strafeSwitchAt;

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Flee",
                new ConditionNode("IsRecovering?", () => isRecovering),
                new ActionNode("Flee", Flee)),

            new Sequence("Retreat",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("TooClose?", () => DistToPlayer() < minRange),
                new ActionNode("Retreat", Retreat)),

            new Sequence("Alarm",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("AlarmCooldown", alarmCooldown,
                    new ActionNode("RaiseAlarm", RaiseAlarm))),

            new Sequence("Engage",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("InShootRange?", () => DistToPlayer() <= shootRange),
                new Parallel("StrafeAndShoot", ParallelPolicy.RequireOne,
                    new ActionNode("Strafe", Strafe),
                    new Cooldown("ShootCooldown", shootCooldown,
                        new ActionNode("Shoot", Shoot)))),

            new Sequence("Chase",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Chase", Chase)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    private NodeState Retreat()
    {
        CurrentAction = "Retreat";
        Vector3 away = transform.position - player.position; away.y = 0f; away.Normalize();
        for (int i = 0; i < 5; i++)
        {
            float angle = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 30f;
            Vector3 target = transform.position + Quaternion.Euler(0f, angle, 0f) * away * 6f;
            if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas))
            {
                MoveTo(hit.position, fleeSpeed * 0.9f);
                return NodeState.Running;
            }
        }
        return NodeState.Failure; // terpojok -> biarkan node lain (Engage) mengambil alih
    }

    private NodeState Strafe()
    {
        CurrentAction = "Strafe";
        if (Time.time >= strafeSwitchAt)
        {
            strafeDir = -strafeDir;
            strafeSwitchAt = Time.time + Random.Range(1.5f, 3f);
        }

        Vector3 toPlayer = player.position - transform.position; toPlayer.y = 0f;
        Vector3 side = Vector3.Cross(Vector3.up, toPlayer.normalized) * strafeDir;
        if (NavMesh.SamplePosition(transform.position + side * 3f, out var hit, 1.5f, NavMesh.AllAreas))
            MoveTo(hit.position, strafeSpeed);
        else
        {
            strafeDir = -strafeDir;
            agent.isStopped = true;
        }
        FaceTarget(player.position);
        return NodeState.Running;
    }

    private NodeState Shoot()
    {
        CurrentAction = "Shoot";
        FaceTarget(player.position);
        if (!IsFacing(player.position, 12f)) return NodeState.Failure; // belum membidik -> cooldown belum mulai

        Vector3 origin = transform.position + transform.forward * 0.9f + Vector3.up * 0.2f;
        Vector3 dir = (player.position - origin).normalized;
        Projectile.Spawn(origin, dir, arrowDamage, arrowSpeed);
        return NodeState.Success;
    }
}
