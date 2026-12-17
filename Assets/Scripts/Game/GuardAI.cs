using BT;
using UnityEngine;

/// <summary>
/// Penjaga jarak dekat. Bisa memanggil bantuan (alarm) saat melihat pemain.
///
/// Selector (Root)
///  ├ Sequence Flee         : IsRecovering?  -> Flee
///  ├ Sequence Attack       : InMeleeRange?  -> Attack
///  ├ Sequence Alarm        : CanSeePlayer?  -> Cooldown( RaiseAlarm )
///  ├ Sequence Chase        : CanSeePlayer?  -> Chase
///  ├ Sequence Investigate  : HasSuspicion?  -> Investigate
///  └ Patrol
/// </summary>
public class GuardAI : EnemyBase
{
    [Header("Guard")]
    public float attackRange = 1.9f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.2f;

    private float nextAttack;

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Flee",
                new ConditionNode("IsRecovering?", () => isRecovering),
                new ActionNode("Flee", Flee)),

            new Sequence("Attack",
                new ConditionNode("InMeleeRange?", () => FlatDistToPlayer() <= attackRange),
                new ActionNode("Attack", Attack)),

            new Sequence("Alarm",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("AlarmCooldown", alarmCooldown,
                    new ActionNode("RaiseAlarm", RaiseAlarm))),

            new Sequence("Chase",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Chase", Chase)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    private NodeState Attack()
    {
        CurrentAction = "Attack";
        agent.isStopped = true;
        FaceTarget(player.position);
        if (Time.time >= nextAttack)
        {
            nextAttack = Time.time + attackCooldown;
            playerHealth.TakeDamage(attackDamage);
        }
        return NodeState.Running;
    }
}
