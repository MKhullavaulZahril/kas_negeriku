using BT;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Assassin: cepat, rapuh, licik. Menyerang dari belakang saat pemain tidak menghadapnya,
/// berputar-putar kalau pemain menghadapnya, lalu hit-and-run.
///
/// Selector (Root)
///  ├ Sequence Flee        : IsRecovering?                          -> Flee
///  ├ Sequence HitAndRun   : JustStruck?                            -> Disengage
///  ├ Sequence Strike      : InStrikeRange?                         -> Cooldown( Strike )
///  ├ Sequence Ambush      : CanSee? , Inverter( PlayerFacingMe? )  -> Rush
///  ├ Sequence Stalk       : CanSee?                                -> Circle
///  ├ Sequence Investigate : HasSuspicion?                          -> Investigate
///  └ Patrol
/// </summary>
public class AssassinAI : EnemyBase
{
    [Header("Assassin")]
    public float strikeRange = 1.8f;
    public float strikeDamage = 18f;
    public float backstabMultiplier = 1.5f;
    public float strikeCooldown = 1.4f;
    public float rushSpeed = 7.5f;
    public float circleSpeed = 3.5f;
    public float circleRadius = 7f;
    public float disengageTime = 1.6f;
    public float disengageSpeed = 6.5f;
    public float facingAngle = 70f;

    private float lastStrikeTime = -99f;
    private float circleDir = 1f;
    private float circleSwitchAt;

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Flee",
                new ConditionNode("IsRecovering?", () => isRecovering),
                new ActionNode("Flee", Flee)),

            new Sequence("HitAndRun",
                new ConditionNode("JustStruck?", () => Time.time - lastStrikeTime < disengageTime),
                new ActionNode("Disengage", Disengage)),

            new Sequence("Strike",
                new ConditionNode("InStrikeRange?", () => FlatDistToPlayer() <= strikeRange),
                new Cooldown("StrikeCooldown", strikeCooldown,
                    new ActionNode("Strike", Strike))),

            new Sequence("Ambush",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Inverter("NotFacingMe",
                    new ConditionNode("PlayerFacingMe?", PlayerFacingMe)),
                new ActionNode("Rush", Rush)),

            new Sequence("Stalk",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Circle", Circle)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    /// <summary>True jika pemain sedang menghadap ke arah assassin (tidak bisa di-backstab).</summary>
    private bool PlayerFacingMe()
    {
        Vector3 toMe = transform.position - player.position; toMe.y = 0f;
        if (toMe.sqrMagnitude < 0.01f) return true;
        return Vector3.Angle(player.forward, toMe) < facingAngle;
    }

    private NodeState Rush()
    {
        CurrentAction = "Rush";
        MoveTo(player.position, rushSpeed);
        return NodeState.Running;
    }

    private NodeState Circle()
    {
        CurrentAction = "Circle";
        if (Time.time >= circleSwitchAt)
        {
            circleDir = Random.value < 0.5f ? -1f : 1f;
            circleSwitchAt = Time.time + Random.Range(2f, 4f);
        }

        Vector3 off = transform.position - player.position; off.y = 0f;
        if (off.sqrMagnitude < 0.01f) off = -transform.forward;
        off.Normalize();

        Vector3 target = player.position + Quaternion.Euler(0f, 30f * circleDir, 0f) * off * circleRadius;
        if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas))
            MoveTo(hit.position, circleSpeed);
        else
        {
            circleDir = -circleDir;
            agent.isStopped = true;
        }
        FaceTarget(player.position);
        return NodeState.Running;
    }

    private NodeState Strike()
    {
        CurrentAction = "Strike";
        agent.isStopped = true;
        FaceTarget(player.position);
        if (!IsFacing(player.position, 35f)) return NodeState.Running;

        float dmg = PlayerFacingMe() ? strikeDamage : strikeDamage * backstabMultiplier;
        playerHealth.TakeDamage(dmg);
        lastStrikeTime = Time.time;
        return NodeState.Success;
    }

    private NodeState Disengage()
    {
        CurrentAction = "Disengage";
        Vector3 away = transform.position - player.position; away.y = 0f; away.Normalize();
        for (int i = 0; i < 5; i++)
        {
            float angle = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 30f;
            Vector3 target = transform.position + Quaternion.Euler(0f, angle, 0f) * away * 7f;
            if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas))
            {
                MoveTo(hit.position, disengageSpeed);
                return NodeState.Running;
            }
        }
        return NodeState.Failure;
    }
}
