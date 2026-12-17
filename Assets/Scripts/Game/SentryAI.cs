using BT;
using UnityEngine;

/// <summary>
/// Sentry: totem pengawas yang tidak bergerak. Memindai dengan kerucut pandang sempit,
/// memanggil alarm, dan menembakkan bola energi ke pemain.
///
/// Selector (Root)
///  ├ Sequence Alarm      : CanSee?                      -> Cooldown( RaiseAlarm )
///  ├ Sequence Engage     : CanSee? , InRange?           -> Parallel( Track , Cooldown( Shoot ) )
///  ├ Sequence Suspicious : HasSuspicion?                -> LookAround
///  └ Scan
/// </summary>
public class SentryAI : EnemyBase
{
    [Header("Sentry")]
    public float scanArc = 120f;
    public float scanFrequency = 0.7f;   // rad/dtk (kecepatan ayun)
    public float turnSpeed = 140f;
    public float shootRange = 22f;
    public float shootCooldown = 2.2f;
    public float orbDamage = 10f;
    public float orbSpeed = 11f;

    private float baseYaw;
    private float alertTimer;
    private int alertTick;

    protected override void Awake()
    {
        base.Awake();
        canFlee = false;
    }

    protected override void Start()
    {
        base.Start();
        baseYaw = transform.eulerAngles.y;
    }

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Alarm",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("AlarmCooldown", alarmCooldown,
                    new ActionNode("RaiseAlarm", RaiseAlarm))),

            new Sequence("Engage",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("InRange?", () => DistToPlayer() <= shootRange),
                new Parallel("TrackAndShoot", ParallelPolicy.RequireOne,
                    new ActionNode("Track", Track),
                    new Cooldown("ShootCooldown", shootCooldown,
                        new ActionNode("Shoot", Shoot)))),

            new Sequence("Suspicious",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("LookAround", LookAround)),

            new ActionNode("Scan", Scan));
    }

    private NodeState Track()
    {
        CurrentAction = "Track";
        agent.isStopped = true;
        FaceTarget(player.position);
        return NodeState.Running;
    }

    private NodeState Shoot()
    {
        CurrentAction = "Shoot";
        FaceTarget(player.position);
        if (!IsFacing(player.position, 10f)) return NodeState.Failure;

        Vector3 origin = transform.position + transform.forward * 0.8f + Vector3.up * 0.5f;
        Vector3 dir = (player.position - origin).normalized;
        Projectile.Spawn(origin, dir, orbDamage, orbSpeed, new Color(0.65f, 0.3f, 1f));
        return NodeState.Success;
    }

    private NodeState LookAround()
    {
        CurrentAction = "Investigate";
        if (FreshTick(ref alertTick)) alertTimer = 0f;
        agent.isStopped = true;
        FaceTarget(bb.Get<Vector3>(BB.LastKnown));

        alertTimer += Time.deltaTime;
        if (alertTimer >= searchDuration)
        {
            alertTimer = 0f;
            bb.Set(BB.HasLastKnown, false);
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    private NodeState Scan()
    {
        CurrentAction = "Scan";
        agent.isStopped = true;
        float yaw = baseYaw + Mathf.Sin(Time.time * scanFrequency) * scanArc * 0.5f;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), turnSpeed * Time.deltaTime);
        return NodeState.Running;
    }
}
