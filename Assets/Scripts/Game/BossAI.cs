using System.Collections.Generic;
using BT;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// WARDEN - bos terakhir dengan 3 fase. Behaviour Tree-nya memilih serangan berdasarkan Phase:
///
/// Selector (Root)                                   [prioritas atas -> bawah]
///  ├ Sequence Transition : PhaseThreshold?          -> Transition (kebal 1,5 dtk + gelombang kejut, Phase++)
///  ├ Sequence Summon     : Phase>=3 , CanSee?       -> Cooldown( SummonAdds )
///  ├ Sequence Nova       : Phase>=2 , CanSee?       -> Cooldown( Nova )       cincin bola energi
///  ├ Sequence FireRain   : Phase>=2 , CanSee?       -> Cooldown( FireRain )   banyak zona api
///  ├ Sequence Smash      : !Dashing , InSmashRange? -> Cooldown( Smash )
///  ├ Sequence Brawl      : !Dashing , InSmashRange? -> HoldGround
///  ├ Sequence Charge     : CanSee?  , InChargeRange?-> Cooldown( Charge )
///  ├ Sequence Volley     : CanSee? , Far?           -> Cooldown( Volley )     3 bola membentuk kipas
///  ├ Sequence Chase      : CanSee?                  -> Chase
///  ├ Sequence Investigate
///  └ Patrol
/// </summary>
public class BossAI : EnemyBase
{
    [Header("Smash")]
    public float smashRange = 3.6f;
    public float smashDamage = 28f;
    public float smashWindup = 0.8f;
    public float smashCooldown = 2.8f;

    [Header("Charge")]
    public float chargeMinRange = 6f;
    public float chargeMaxRange = 16f;
    public float chargeWindup = 0.9f;
    public float chargeSpeed = 14f;
    public float chargeDamage = 32f;
    public float chargeCooldown = 8f;

    [Header("Ranged")]
    public float volleyCooldown = 3.5f;
    public float volleyDamage = 9f;
    public float orbSpeed = 11f;
    public float novaCooldown = 9f;
    public float novaDamage = 12f;
    public float novaSpeed = 9f;
    public int novaCount = 14;
    public float rainCooldown = 7f;
    public float rainRadius = 2.8f;
    public float rainDelay = 1.2f;
    public float rainDamage = 22f;
    public int rainCount = 3;

    [Header("Summon")]
    public float summonCooldown = 30f;
    public int summonCount = 2;
    public int maxMinions = 4;

    public int Phase { get; private set; } = 1;
    public bool Engaged { get; private set; }

    private readonly List<GameObject> minions = new List<GameObject>();
    private Vector3 playerVel, lastPlayerPos;
    private float baseAcceleration;
    private int smashTick, chargeTick, novaTick, rainTick, summonTick, transTick;
    private float smashTimer, chargeTimer, novaTimer, rainTimer, summonTimer, transTimer;
    private int chargePhase;
    private Vector3 chargeTarget;

    private bool Dashing { get { return chargePhase == 1 && Time.frameCount - chargeTick <= 1; } }

    protected override void Awake()
    {
        base.Awake();
        canFlee = false;
        baseAcceleration = agent.acceleration;
    }

    protected override void Start()
    {
        base.Start();
        lastPlayerPos = player.position;
        health.OnDamaged += _ => Engaged = true;
    }

    private void LateUpdate()
    {
        if (player == null) return;
        if (SeesPlayer) Engaged = true;

        float dt = Time.deltaTime;
        if (dt > 0.0001f) playerVel = Vector3.Lerp(playerVel, (player.position - lastPlayerPos) / dt, 0.2f);
        lastPlayerPos = player.position;

        if (chargePhase == 1 && Time.frameCount - chargeTick > 1) ResetCharge();   // dash terinterupsi
    }

    // ----------------------------------------------------------------- tree
    protected override Node BuildTree()
    {
        return new Selector("Root",
            new Sequence("Transition",
                new ConditionNode("PhaseThreshold?", NeedsTransition),
                new ActionNode("Transition", Transition)),

            new Sequence("Summon",
                new ConditionNode("Phase>=3?", () => Phase >= 3),
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("SummonCooldown", summonCooldown, new ActionNode("SummonAdds", SummonAdds))),

            new Sequence("Nova",
                new ConditionNode("Phase>=2?", () => Phase >= 2),
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("NovaCooldown", novaCooldown, new ActionNode("Nova", Nova))),

            new Sequence("FireRain",
                new ConditionNode("Phase>=2?", () => Phase >= 2),
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new Cooldown("RainCooldown", rainCooldown, new ActionNode("FireRain", FireRain))),

            new Sequence("Smash",
                new ConditionNode("InSmashRange?", () => !Dashing && FlatDistToPlayer() <= smashRange),
                new Cooldown("SmashCooldown", smashCooldown, new ActionNode("Smash", Smash))),

            new Sequence("Brawl",
                new ConditionNode("InSmashRange?", () => !Dashing && FlatDistToPlayer() <= smashRange),
                new ActionNode("HoldGround", HoldGround)),

            new Sequence("Charge",
                new ConditionNode("CanSeePlayer?", () => Dashing || SeesPlayer),
                new ConditionNode("InChargeRange?", () => Dashing || (DistToPlayer() >= chargeMinRange && DistToPlayer() <= chargeMaxRange)),
                new Cooldown("ChargeCooldown", chargeCooldown, new ActionNode("Charge", Charge))),

            new Sequence("Volley",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ConditionNode("Far?", () => DistToPlayer() > smashRange + 1f),
                new Cooldown("VolleyCooldown", volleyCooldown, new ActionNode("Volley", Volley))),

            new Sequence("Chase",
                new ConditionNode("CanSeePlayer?", () => SeesPlayer),
                new ActionNode("Chase", Chase)),

            new Sequence("Investigate",
                new ConditionNode("HasSuspicion?", () => HasSuspicion),
                new ActionNode("Investigate", Investigate)),

            new ActionNode("Patrol", Patrol));
    }

    // ---------------------------------------------------------------- phases
    private bool NeedsTransition()
    {
        return (Phase == 1 && health.Percent <= 0.66f) || (Phase == 2 && health.Percent <= 0.33f);
    }

    private NodeState Transition()
    {
        CurrentAction = "Enrage";
        if (FreshTick(ref transTick)) transTimer = 0f;
        agent.isStopped = true;
        health.Invulnerable = true;
        FaceTarget(player.position);

        transTimer += Time.deltaTime;
        if (transTimer < 1.5f) return NodeState.Running;

        transTimer = 0f;
        Phase++;
        health.Invulnerable = false;

        if (Phase == 2)
        {
            chaseSpeed *= 1.15f; smashCooldown *= 0.85f;
            bodyColor = new Color(0.55f, 0.12f, 0.7f);
        }
        else
        {
            chaseSpeed *= 1.2f; smashCooldown *= 0.8f; chargeCooldown = 6f;
            bodyColor = new Color(0.95f, 0.1f, 0.15f);
        }
        if (rend) rend.material.color = bodyColor;

        FireZone.Flash(transform.position, new Color(0.8f, 0.4f, 1f), 12f, 0.5f);
        if (FlatDistToPlayer() < 9f) playerHealth.TakeDamage(15f);   // gelombang kejut
        GameManager.Instance.Toast("WARDEN memasuki FASE " + Phase + "!", 4f);
        AudioManager.Play(Sfx.Roar, transform.position, 1.2f);
        CameraFollow.Shake(0.5f, 0.6f);
        return NodeState.Success;
    }

    // --------------------------------------------------------------- melee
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
        if (smashTimer < smashWindup) return NodeState.Running;

        if (FlatDistToPlayer() <= smashRange + 0.7f) playerHealth.TakeDamage(smashDamage);
        AudioManager.Play(Sfx.Explosion, transform.position, 0.8f);
        CameraFollow.Shake(0.3f, 0.3f);
        FireZone.Flash(transform.position + transform.forward * 1.5f, new Color(1f, 0.6f, 0.3f), 2.5f, 0.2f);
        smashTimer = 0f;
        return NodeState.Success;
    }

    private NodeState Charge()
    {
        if (FreshTick(ref chargeTick)) ResetCharge();

        if (chargePhase == 0)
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

        if (FlatDistToPlayer() <= 2.4f)
        {
            playerHealth.TakeDamage(chargeDamage);
            CameraFollow.Shake(0.35f, 0.4f);
            ResetCharge();
            return NodeState.Success;
        }
        bool arrived = !agent.pathPending && agent.remainingDistance <= 0.8f;
        if (arrived || chargeTimer > 1.4f) { ResetCharge(); return NodeState.Success; }
        return NodeState.Running;
    }

    private void ResetCharge()
    {
        chargePhase = 0;
        chargeTimer = 0f;
        agent.acceleration = baseAcceleration;
    }

    // -------------------------------------------------------------- ranged
    private NodeState Volley()
    {
        CurrentAction = "Volley";
        FaceTarget(player.position);
        if (!IsFacing(player.position, 15f)) return NodeState.Failure;

        Vector3 origin = transform.position + transform.forward * 1.8f; origin.y = 1.1f;
        Vector3 baseDir = player.position - origin; baseDir.y = 0f; baseDir.Normalize();
        for (int i = -1; i <= 1; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 12f, 0f) * baseDir;
            Projectile.Spawn(origin, d, volleyDamage, orbSpeed, new Color(0.8f, 0.3f, 1f));
        }
        return NodeState.Success;
    }

    private NodeState Nova()
    {
        CurrentAction = "Nova";
        if (FreshTick(ref novaTick)) novaTimer = 0f;
        agent.isStopped = true;

        novaTimer += Time.deltaTime;
        if (novaTimer < 0.8f) return NodeState.Running;       // windup: pemain bersiap
        novaTimer = 0f;

        AudioManager.Play(Sfx.Roar, transform.position, 0.7f);
        int n = Phase >= 3 ? novaCount + 6 : novaCount;
        float offset = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, offset + i * 360f / n, 0f) * Vector3.forward;
            Vector3 origin = transform.position + dir * 1.8f; origin.y = 1.0f;
            Projectile.Spawn(origin, dir, novaDamage, novaSpeed, new Color(0.7f, 0.3f, 1f), false);
        }
        return NodeState.Success;
    }

    private NodeState FireRain()
    {
        CurrentAction = "Rain";
        if (FreshTick(ref rainTick)) rainTimer = 0f;
        agent.isStopped = true;
        FaceTarget(player.position);

        rainTimer += Time.deltaTime;
        if (rainTimer < 0.5f) return NodeState.Running;
        rainTimer = 0f;

        int n = Phase >= 3 ? rainCount + 2 : rainCount;
        for (int i = 0; i < n; i++)
        {
            Vector3 pos = i == 0
                ? player.position + playerVel * (rainDelay * 0.8f)   // satu zona ke posisi prediksi
                : player.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(3f, 7f);
            FireZone.Spawn(pos, rainRadius, rainDelay, rainDamage);
        }
        return NodeState.Success;
    }

    // -------------------------------------------------------------- summon
    private NodeState SummonAdds()
    {
        CurrentAction = "Summon";
        if (FreshTick(ref summonTick)) summonTimer = 0f;
        agent.isStopped = true;

        summonTimer += Time.deltaTime;
        if (summonTimer < 1f) return NodeState.Running;
        summonTimer = 0f;

        minions.RemoveAll(m => m == null);
        int toSpawn = Mathf.Min(summonCount, maxMinions - minions.Count);
        for (int i = 0; i < toSpawn; i++) SpawnMinion();
        FireZone.Flash(transform.position, new Color(1f, 0.3f, 1f), 6f, 0.4f);
        return NodeState.Success;
    }

    private void SpawnMinion()
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 cand = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(4f, 7f);
            if (!NavMesh.SamplePosition(cand, out var hit, 2f, NavMesh.AllAreas)) continue;

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Minion";
            go.transform.position = hit.position + Vector3.up * 0.95f;
            go.transform.localScale = new Vector3(0.8f, 0.95f, 0.8f);

            var ai = go.AddComponent<AssassinAI>();      // + NavMeshAgent + Health
            ai.displayName = "Minion";
            ai.bodyColor = new Color(0.4f, 0.1f, 0.5f);
            ai.countsForScore = false;
            ai.sightRange = 40f; ai.fieldOfView = 360f; ai.hearingRange = 30f;
            ai.patrolSpeed = 3f; ai.chaseSpeed = 5f;
            go.GetComponent<Health>().maxHealth = 40f;

            var agent2 = go.GetComponent<NavMeshAgent>();
            agent2.baseOffset = 0.95f; agent2.height = 1.9f; agent2.radius = 0.4f;
            agent2.stoppingDistance = 0.5f; agent2.acceleration = 14f; agent2.angularSpeed = 360f;

            var ind = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ind.GetComponent<Collider>());
            ind.transform.SetParent(go.transform, false);
            ind.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            ind.transform.localScale = Vector3.one * 0.35f;
            ai.indicator = ind.GetComponent<Renderer>();

            ai.Alert(player.position);                   // langsung memburu pemain
            minions.Add(go);
            return;
        }
    }

    // ----------------------------------------------------------------- death
    protected override void Die()
    {
        foreach (var m in minions)
            if (m != null) m.GetComponent<Health>().TakeDamage(9999f);
        FireZone.Flash(transform.position, new Color(1f, 0.9f, 0.4f), 12f, 0.6f);
        if (GameManager.Instance != null) GameManager.Instance.BossDefeated();
        base.Die();
    }
}
