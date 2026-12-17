using BT;
using UnityEngine;

/// <summary>
/// Brute: lambat tapi sangat kuat. Punya serangan banting (windup) dan tackle (charge),
/// dan mengamuk (enrage) ketika HP < 50%.
///
/// Selector (Root)
///  ├ Sequence Enrage      : HP<50% && !enraged?               -> Enrage
///  ├ Sequence Smash       : InSmashRange?                     -> Cooldown( Smash )
///  ├ Sequence Brawl       : InSmashRange?                     -> HoldGround (menunggu cooldown)
///  ├ Sequence Charge      : CanSee? , InChargeRange?          -> Cooldown( Charge )
///  ├ Sequence Chase       : CanSee?                           -> Chase
///  ├ Sequence Investigate : HasSuspicion?                     -> Investigate
///  └ Patrol
/// </summary>
public class BruteAI : EnemyBase
{
    [Header("Smash")]
    public float smashRange = 2.8f;
    public float smashDamage = 25f;
    public float smashWindup = 0.7f;
    public float smashCooldown = 2.5f;

    [Header("Charge")]
    public float chargeMinRange = 4.5f;
    public float chargeMaxRange = 12f;
    public float chargeWindup = 0.8f;
    public float chargeSpeed = 13f;
    public float chargeDamage = 30f;
    public float chargeCooldown = 7f;

    [Header("Enrage")]
    public float enrageSpeedMultiplier = 1.5f;

    private bool enraged;
    private int smashTick, chargeTick;
    private float smashTimer, chargeTimer;
    private int chargePhase;
    private Vector3 chargeTarget;
    private float baseAcceleration;

    /// <summary>True selama fase dash sedang aktif (dipakai agar Smash tidak memotong Charge).</summary>
    private bool Dashing => chargePhase == 1 && Time.frameCount - chargeTick <= 1;

    private void LateUpdate()
    {
        // jika dash terinterupsi node lain, kembalikan akselerasi normal
        if (chargePhase == 1 && Time.frameCount - chargeTick > 1) ResetCharge();
    }

    protected override void Awake()
    {
        base.Awake();
        canFlee = false;
        baseAcceleration = agent.acceleration;
    }

    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Enrage",
                new ConditionNode("HP<50% & !Enraged?", () => !enraged && health.Percent < 0.5f),
                new ActionNode("Enrage", Enrage)),

            new Sequence("Smash",
                new ConditionNode("InSmashRange?", () => !Dashing && FlatDistToPlayer() <= smashRange),
                new Cooldown("SmashCooldown", smashCooldown,
                    new ActionNode("Smash", Smash))),

            new Sequence("Brawl",
                new ConditionNode("InSmashRange?", () => !Dashing && FlatDistToPlayer() <= smashRange),
                new ActionNode("HoldGround", HoldGround)),

            new Sequence("Charge",
                new ConditionNode("CanSeePlayer?", () => Dashing || SeesPlayer),
                new ConditionNode("InChargeRange?", () => Dashing || (DistToPlayer() >= chargeMinRange && DistToPlayer() <= chargeMaxRange)),
                new Cooldown("ChargeCooldown", chargeCooldown,
                    new ActionNode("Charge", Charge))),

            new Sequence("Chase",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Chase", Chase)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    private NodeState Enrage()
    {
        CurrentAction = "Enrage";
        enraged = true;
        chaseSpeed *= enrageSpeedMultiplier;
        patrolSpeed *= enrageSpeedMultiplier;
        smashCooldown *= 0.6f;
        bodyColor = new Color(0.9f, 0.1f, 0.05f);
        if (rend) rend.material.color = bodyColor;
        return NodeState.Success;
    }

    private NodeState HoldGround()
    {
        CurrentAction = "Attack";
        agent.isStopped = true;
        FaceTarget(player.position);
        return NodeState.Running;
    }

    private NodeState Smash()
    {
        CurrentAction = "Smash";
        if (FreshTick(ref smashTick)) smashTimer = 0f;
        agent.isStopped = true;
        FaceTarget(player.position);

        smashTimer += Time.deltaTime;
        if (smashTimer < smashWindup) return NodeState.Running; // telegraph: pemain bisa menghindar

        if (FlatDistToPlayer() <= smashRange + 0.6f) playerHealth.TakeDamage(smashDamage);
        AudioManager.Play(Sfx.Explosion, transform.position, 0.6f);
        CameraFollow.Shake(0.2f, 0.25f);
        smashTimer = 0f;
        return NodeState.Success;
    }

    private NodeState Charge()
    {
        if (FreshTick(ref chargeTick)) ResetCharge();

        if (chargePhase == 0) // windup
        {
            CurrentAction = "Charge Windup";
            agent.isStopped = true;
            FaceTarget(player.position);
            chargeTimer += Time.deltaTime;
            if (chargeTimer < chargeWindup) return NodeState.Running;

            chargeTarget = player.position;
            chargePhase = 1;
            chargeTimer = 0f;
            agent.acceleration = 60f;
        }

        CurrentAction = "Charge";
        chargeTimer += Time.deltaTime;
        MoveTo(chargeTarget, chargeSpeed);

        if (FlatDistToPlayer() <= 1.9f)
        {
            playerHealth.TakeDamage(chargeDamage);
            ResetCharge();
            return NodeState.Success;
        }

        bool arrived = !agent.pathPending && agent.remainingDistance <= 0.8f;
        if (arrived || chargeTimer > 1.2f)
        {
            ResetCharge();
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    private void ResetCharge()
    {
        chargePhase = 0;
        chargeTimer = 0f;
        agent.acceleration = baseAcceleration;
    }
}
