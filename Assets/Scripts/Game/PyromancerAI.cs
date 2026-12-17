using BT;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Pyromancer: penyihir api. Menembakkan zona api bertelegraf ke posisi PREDIKSI pemain,
/// dan berteleportasi (Blink) bila pemain terlalu dekat.
///
/// Selector (Root)
///  ├ Sequence Flee    : IsRecovering?                       -> Flee
///  ├ Sequence Blink   : CanSee? , TooClose?                 -> Cooldown( Blink )
///  ├ Sequence Alarm   : CanSee?                             -> Cooldown( RaiseAlarm )
///  ├ Sequence Cast    : CanSee? , InCastRange?              -> Parallel( HoldPosition , Cooldown( CastFireZone ) )
///  ├ Sequence Chase   : CanSee?                             -> Chase
///  ├ Sequence Investigate
///  └ Patrol
/// </summary>
public class PyromancerAI : EnemyBase
{
    [Header("Pyromancer")]
    public float castRange = 18f;
    public float minRange = 5f;
    public float castCooldown = 3.2f;
    public float zoneRadius = 3.2f;
    public float zoneDelay = 1.1f;
    public float zoneDamage = 22f;
    public float blinkCooldown = 7f;
    public float blinkDistance = 10f;

    private Vector3 playerVel, lastPlayerPos;

    protected override void Start()
    {
        base.Start();
        lastPlayerPos = player.position;
    }

    private void LateUpdate()
    {
        if (player == null) return;
        float dt = Time.deltaTime;
        if (dt > 0.0001f)
            playerVel = Vector3.Lerp(playerVel, (player.position - lastPlayerPos) / dt, 0.2f);
        lastPlayerPos = player.position;
    }

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Flee",
                new ConditionNode("IsRecovering?", () => isRecovering),
                new ActionNode("Flee", Flee)),

            new Sequence("Blink",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("TooClose?", () => DistToPlayer() < minRange),
                new Cooldown("BlinkCooldown", blinkCooldown,
                    new ActionNode("Blink", Blink))),

            new Sequence("Alarm",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("AlarmCooldown", alarmCooldown,
                    new ActionNode("RaiseAlarm", RaiseAlarm))),

            new Sequence("Cast",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("InCastRange?", () => DistToPlayer() <= castRange),
                new Parallel("CastAndHold", ParallelPolicy.RequireOne,
                    new ActionNode("HoldPosition", Hold),
                    new Cooldown("CastCooldown", castCooldown,
                        new ActionNode("CastFireZone", CastFireZone)))),

            new Sequence("Chase",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Chase", Chase)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    private NodeState Hold()
    {
        CurrentAction = "Cast";
        agent.isStopped = true;
        FaceTarget(player.position);
        return NodeState.Running;
    }

    private NodeState CastFireZone()
    {
        CurrentAction = "Cast";
        Vector3 target = player.position + playerVel * (zoneDelay * 0.8f);   // tembak ke posisi prediksi
        FireZone.Spawn(target, zoneRadius, zoneDelay, zoneDamage);
        return NodeState.Success;
    }

    private NodeState Blink()
    {
        CurrentAction = "Blink";
        for (int i = 0; i < 10; i++)
        {
            Vector3 cand = player.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * blinkDistance;
            if (NavMesh.SamplePosition(cand, out var hit, 2f, NavMesh.AllAreas) &&
                Vector3.Distance(hit.position, player.position) >= minRange + 2f)
            {
                AudioManager.Play(Sfx.Teleport, transform.position, 0.8f);
                FireZone.Flash(transform.position, new Color(0.8f, 0.5f, 1f), 1.6f);
                agent.Warp(hit.position);
                FireZone.Flash(hit.position, new Color(0.8f, 0.5f, 1f), 1.6f);
                return NodeState.Success;
            }
        }
        return NodeState.Failure;
    }
}
