using System.Collections;
using BT;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Dasar semua NPC: sensor (mata + telinga), blackboard, navigasi, dan aksi-aksi umum
/// (Patrol, Investigate, Chase, Flee, RaiseAlarm). Subclass menyusun Behaviour Tree-nya sendiri.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Identitas")]
    public string displayName = "Enemy";
    [HideInInspector] public bool countsForScore = true;
    public Color bodyColor = Color.gray;
    public Renderer indicator;

    [Header("Patroli")]
    public Transform[] waypoints;
    public float patrolSpeed = 2f;
    public float waitAtWaypoint = 1.5f;

    [Header("Indra")]
    public float sightRange = 14f;
    [Range(10f, 360f)] public float fieldOfView = 110f;
    public float hearingRange = 9f;

    [Header("Gerak")]
    public float chaseSpeed = 4.5f;

    [Header("Kabur (HP rendah)")]
    public bool canFlee = true;
    public float fleeSpeed = 5.5f;
    [Range(0.05f, 0.9f)] public float lowHealthPercent = 0.3f;
    [Range(0.1f, 1f)] public float recoverHealthPercent = 0.6f;
    public float regenPerSecond = 8f;
    public float safeDistance = 16f;

    [Header("Investigasi & Alarm")]
    public float searchDuration = 3f;
    public float alarmRadius = 22f;
    public float alarmCooldown = 10f;

    public string CurrentAction { get; protected set; } = "Idle";
    public Node Root { get; private set; }
    public bool IsDead => health != null && health.IsDead;
    public Health HealthComp => health;
    public bool SeesPlayerNow => SeesPlayer;

    protected NavMeshAgent agent;
    protected Health health;
    protected Renderer rend;
    protected Transform player;
    protected PlayerController playerCtrl;
    protected Health playerHealth;
    protected readonly Blackboard bb = new Blackboard();
    protected bool isRecovering;

    private float searchTimer;
    private int wpIndex;
    private bool waiting;
    private float waitTimer;
    private int alarmTick;
    private float alarmTimer;
    private bool facedThisFrame;
    private static GUIStyle labelStyle;

    protected abstract Node BuildTree();

    // ---------------------------------------------------------- lifecycle
    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        rend = GetComponent<Renderer>();
        agent.updateRotation = false; // rotasi diatur manual (FaceTarget / arah gerak)
        health.ScaleMax(GameSettings.EnemyHealthMultiplier);   // kesulitan
    }

    private void OnEnable() { AlarmSystem.Register(this); }
    private void OnDisable() { AlarmSystem.Unregister(this); }

    protected virtual void Start()
    {
        playerCtrl = FindFirstObjectByType<PlayerController>();
        player = playerCtrl.transform;
        playerHealth = player.GetComponent<Health>();

        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        health.OnDeath += Die;
        health.OnDamaged += OnDamaged;
        if (rend) rend.material.color = bodyColor;
        Root = BuildTree();
        if (GetComponent<EnemyVisual>() == null) gameObject.AddComponent<EnemyVisual>();   // model 3D humanoid
    }

    private void Update()
    {
        if (Root == null || health.IsDead || !agent.isOnNavMesh) return;
        facedThisFrame = false;

        bool gameOver = GameManager.Instance != null && GameManager.Instance.State != GameState.Playing;
        if (gameOver || playerHealth.IsDead)
        {
            agent.isStopped = true;
            CurrentAction = "Idle";
            UpdateIndicator();
            return;
        }

        Sense();
        UpdateRecovery();
        Root.Tick();
        UpdateIndicator();

        if (!facedThisFrame && agent.velocity.sqrMagnitude > 0.2f)
        {
            Vector3 v = agent.velocity; v.y = 0f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 540f * Time.deltaTime);
        }
    }

    // ------------------------------------------------------------ sensing
    protected bool SeesPlayer => bb.Get<bool>(BB.SeesPlayer);
    protected bool HasSuspicion => bb.Get<bool>(BB.HasLastKnown);

    private void Sense()
    {
        bool sees = CanSee();
        bb.Set(BB.SeesPlayer, sees);
        float dist = Vector3.Distance(transform.position, player.position);
        if (sees || (playerCtrl.IsNoisy && dist <= hearingRange)) SetLastKnown(player.position);
    }

    private void SetLastKnown(Vector3 pos)
    {
        bb.Set(BB.LastKnown, pos);
        bb.Set(BB.HasLastKnown, true);
        searchTimer = 0f;
    }

    /// <summary>Dipakai saat pemain respawn: musuh melupakan posisi pemain.</summary>
    public void ForgetPlayer()
    {
        bb.Set(BB.HasLastKnown, false);
        bb.Set(BB.SeesPlayer, false);
        searchTimer = 0f;
    }

    /// <summary>Dipanggil NPC lain lewat AlarmSystem.</summary>
    public void Alert(Vector3 pos)
    {
        if (health.IsDead) return;
        SetLastKnown(pos);
    }

    private bool CanSee()
    {
        float range = sightRange * playerCtrl.VisibilityMultiplier;
        Vector3 eye = transform.position + Vector3.up * 0.6f;
        Vector3 dir = player.position - eye;
        float dist = dir.magnitude;
        if (dist > range) return false;

        Vector3 flat = new Vector3(dir.x, 0f, dir.z);
        if (flat.sqrMagnitude > 0.001f && Vector3.Angle(transform.forward, flat) > fieldOfView * 0.5f) return false;

        if (Physics.Raycast(eye, dir.normalized, out RaycastHit hit, dist + 0.1f, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<PlayerController>() != null;
        return false;
    }

    private void UpdateRecovery()
    {
        if (!canFlee) return;
        if (!isRecovering && health.Percent <= lowHealthPercent) isRecovering = true;
        if (isRecovering && health.Percent >= recoverHealthPercent) isRecovering = false;
        if (isRecovering && DistToPlayer() > safeDistance * 0.7f)
            health.Heal(regenPerSecond * Time.deltaTime);
    }

    // ------------------------------------------------------------ helpers
    protected float DistToPlayer() { return Vector3.Distance(transform.position, player.position); }

    protected float FlatDistToPlayer()
    {
        Vector3 a = transform.position; a.y = 0f;
        Vector3 b = player.position; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    protected void MoveTo(Vector3 pos, float speed)
    {
        if (!agent.isOnNavMesh) return;
        agent.isStopped = false;
        agent.speed = speed;
        agent.SetDestination(pos);
    }

    protected void FaceTarget(Vector3 pos)
    {
        facedThisFrame = true;
        Vector3 d = pos - transform.position; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 540f * Time.deltaTime);
    }

    protected bool IsFacing(Vector3 pos, float tolerance)
    {
        Vector3 d = pos - transform.position; d.y = 0f;
        return d.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, d) <= tolerance;
    }

    /// <summary>True jika node aksi ini baru mulai (tidak di-tick pada frame sebelumnya) -> reset state internal.</summary>
    protected bool FreshTick(ref int lastTick)
    {
        bool fresh = Time.frameCount - lastTick > 1;
        lastTick = Time.frameCount;
        return fresh;
    }

    // ------------------------------------------------------- shared actions
    protected NodeState Flee()
    {
        CurrentAction = "Flee";
        if (DistToPlayer() >= safeDistance) { agent.isStopped = true; return NodeState.Running; } // aman -> istirahat

        Vector3 dest;
        if (waypoints != null && waypoints.Length > 0)
        {
            Transform best = waypoints[0];
            float bestDist = -1f;
            foreach (var w in waypoints)
            {
                float d = Vector3.Distance(w.position, player.position);
                if (d > bestDist) { bestDist = d; best = w; }
            }
            dest = best.position;
        }
        else dest = transform.position + (transform.position - player.position).normalized * 10f;

        MoveTo(dest, fleeSpeed);
        return NodeState.Running;
    }

    protected NodeState Chase()
    {
        CurrentAction = "Chase";
        MoveTo(player.position, chaseSpeed);
        return NodeState.Running;
    }

    protected NodeState Investigate()
    {
        CurrentAction = "Investigate";
        Vector3 lk = bb.Get<Vector3>(BB.LastKnown);
        Vector3 a = transform.position; a.y = 0f;
        Vector3 b = lk; b.y = 0f;

        if (Vector3.Distance(a, b) > 1.3f)
        {
            MoveTo(lk, chaseSpeed * 0.7f);
            return NodeState.Running;
        }

        // sudah tiba: celingak-celinguk
        agent.isStopped = true;
        facedThisFrame = true;
        transform.Rotate(0f, 100f * Time.deltaTime, 0f);
        searchTimer += Time.deltaTime;
        if (searchTimer >= searchDuration)
        {
            bb.Set(BB.HasLastKnown, false);
            searchTimer = 0f;
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    protected NodeState Patrol()
    {
        CurrentAction = "Patrol";
        if (waypoints == null || waypoints.Length == 0) { agent.isStopped = true; return NodeState.Running; }

        if (waiting)
        {
            agent.isStopped = true;
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f) { waiting = false; wpIndex = (wpIndex + 1) % waypoints.Length; }
            return NodeState.Running;
        }

        MoveTo(waypoints[wpIndex].position, patrolSpeed);
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            waiting = true;
            waitTimer = waitAtWaypoint;
        }
        return NodeState.Running;
    }

    /// <summary>Berteriak memanggil NPC lain (butuh 0.5 dtk). Dipakai di dalam decorator Cooldown.</summary>
    protected NodeState RaiseAlarm()
    {
        CurrentAction = "Alarm";
        if (FreshTick(ref alarmTick)) alarmTimer = 0f;
        agent.isStopped = true;
        FaceTarget(player.position);
        alarmTimer += Time.deltaTime;
        if (alarmTimer < 0.5f) return NodeState.Running;

        AlarmSystem.Raise(this, player.position, alarmRadius);
        alarmTimer = 0f;
        return NodeState.Success;
    }

    // ------------------------------------------------------------- feedback
    private void OnDamaged(float amount)
    {
        StartCoroutine(Flash());
        SetLastKnown(player.position); // kalau dipukul, NPC tahu posisi pemain
    }

    private IEnumerator Flash()
    {
        if (!rend) yield break;
        rend.material.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (rend) rend.material.color = bodyColor;
    }

    protected virtual void Die()
    {
        if (countsForScore && GameManager.Instance != null) GameManager.Instance.EnemyDefeated();
        var vis = GetComponent<EnemyVisual>();
        if (vis != null) { vis.PlayDeath(); Destroy(gameObject, 2.5f); }   // biarkan animasi tumbang selesai
        else Destroy(gameObject, 0.05f);
    }

    private void UpdateIndicator()
    {
        if (!indicator) return;
        Color c;
        switch (CurrentAction)
        {
            case "Patrol": c = new Color(0.2f, 0.9f, 0.3f); break;
            case "Investigate": c = new Color(1f, 0.9f, 0.1f); break;
            case "Chase": c = new Color(1f, 0.5f, 0.05f); break;
            case "Attack": case "Smash": case "Shoot": c = new Color(1f, 0.1f, 0.1f); break;
            case "Strafe": c = new Color(1f, 0.3f, 0.3f); break;
            case "Flee": c = new Color(0.3f, 0.5f, 1f); break;
            case "Retreat": c = new Color(0.2f, 0.9f, 0.9f); break;
            case "Alarm": c = new Color(1f, 0.2f, 1f); break;
            case "Scan": c = new Color(0.3f, 0.9f, 0.8f); break;
            case "Cast": c = new Color(1f, 0.4f, 0.1f); break;
            case "Blink": c = new Color(0.8f, 0.5f, 1f); break;
            case "Nova": case "Volley": c = new Color(0.75f, 0.3f, 1f); break;
            case "Rain": c = new Color(1f, 0.45f, 0.1f); break;
            case "Summon": c = new Color(1f, 0.2f, 1f); break;
            case "Track": case "Strike": c = new Color(1f, 0.1f, 0.1f); break;
            case "Rush": c = new Color(1f, 0.55f, 0.1f); break;
            case "Circle": c = new Color(0.95f, 0.8f, 0.2f); break;
            case "Disengage": c = new Color(0.3f, 0.5f, 1f); break;
            case "Charge": case "Charge Windup": case "Enrage": c = new Color(0.7f, 0.2f, 1f); break;
            default: c = Color.gray; break;
        }
        indicator.material.color = c;
    }

    private void OnGUI()
    {
        if (Camera.main == null || health == null || health.IsDead) return;
        Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (2.4f * transform.localScale.y));
        if (sp.z <= 0f || sp.z > 40f) return;

        labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
        labelStyle.normal.textColor = Color.white;
        float x = sp.x, y = Screen.height - sp.y;

        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x - 30f, y + 14f, 60f, 6f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, health.Percent);
        GUI.DrawTexture(new Rect(x - 29f, y + 15f, 58f * health.Percent, 4f), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(x - 70f, y - 4f, 140f, 18f), $"{displayName}: {CurrentAction}", labelStyle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, hearingRange);
        Vector3 l = Quaternion.Euler(0, -fieldOfView * 0.5f, 0) * transform.forward * sightRange;
        Vector3 r = Quaternion.Euler(0, fieldOfView * 0.5f, 0) * transform.forward * sightRange;
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, l);
        Gizmos.DrawRay(transform.position, r);
    }
}
