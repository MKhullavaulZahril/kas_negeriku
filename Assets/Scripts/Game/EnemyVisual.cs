using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Visual 3D untuk semua musuh. Model dibangun LANGSUNG DI SCENE oleh builder (terlihat di Hierarchy / Scene view
/// dan bisa diedit); saat game jalan, model itu dipakai ulang. Untuk scene lama / Minion yang dipanggil Warden,
/// model dibangun saat game mulai. Animasi digerakkan dari CurrentAction Behaviour Tree.
/// </summary>
public class EnemyVisual : MonoBehaviour
{
    private EnemyBase ai;
    private NavMeshAgent agent;
    private Health health;
    private Transform player, holder;
    private HumanoidRig rig;
    private HumanoidAnimator anim;
    private Color lastBody;
    private string lastAction = "";
    private float nextMelee;
    private Coroutine flashing;

    // ----------------------------------------------------------------- gaya
    public static HumanoidStyle StyleFor(string name, out float attackDur)
    {
        attackDur = 0.38f;
        switch (name)
        {
            case "Archer":
                return new HumanoidStyle
                {
                    armor = new Color(0.17f, 0.34f, 0.20f), trim = new Color(0.58f, 0.48f, 0.30f), cloth = new Color(0.10f, 0.18f, 0.10f),
                    glow = new Color(0.5f, 1f, 0.55f), weapon = WeaponType.Bow, scale = 0.92f, cape = true
                };
            case "Brute":
                attackDur = 0.7f;
                return new HumanoidStyle
                {
                    armor = new Color(0.42f, 0.14f, 0.11f), trim = new Color(0.55f, 0.42f, 0.32f), cloth = new Color(0.20f, 0.09f, 0.07f),
                    glow = new Color(1f, 0.30f, 0.10f), weapon = WeaponType.Club, scale = 1.45f, width = 1.3f, cape = false, horns = true
                };
            case "Assassin":
                attackDur = 0.26f;
                return new HumanoidStyle
                {
                    armor = new Color(0.17f, 0.09f, 0.24f), trim = new Color(0.50f, 0.30f, 0.62f), cloth = new Color(0.09f, 0.04f, 0.13f),
                    glow = new Color(1f, 0.2f, 0.8f), weapon = WeaponType.Dagger, offhand = WeaponType.Dagger, scale = 0.9f, cape = true
                };
            case "Minion":
                attackDur = 0.26f;
                return new HumanoidStyle
                {
                    armor = new Color(0.30f, 0.10f, 0.40f), trim = new Color(0.60f, 0.35f, 0.75f), cloth = new Color(0.14f, 0.05f, 0.20f),
                    glow = new Color(0.9f, 0.3f, 1f), weapon = WeaponType.Dagger, scale = 0.78f, cape = false
                };
            case "Pyromancer":
                return new HumanoidStyle
                {
                    armor = new Color(0.55f, 0.18f, 0.06f), trim = new Color(0.90f, 0.60f, 0.20f), cloth = new Color(0.30f, 0.08f, 0.04f),
                    glow = new Color(1f, 0.5f, 0.1f), weapon = WeaponType.Staff, scale = 0.95f, cape = true
                };
            case "Warden":
                attackDur = 0.8f;
                return new HumanoidStyle
                {
                    armor = new Color(0.26f, 0.08f, 0.36f), trim = new Color(0.92f, 0.76f, 0.30f), cloth = new Color(0.10f, 0.03f, 0.16f),
                    glow = new Color(0.8f, 0.3f, 1f), weapon = WeaponType.Club, scale = 2.0f, width = 1.2f, cape = true, crown = true
                };
            default: // Guard
                return new HumanoidStyle
                {
                    armor = new Color(0.30f, 0.34f, 0.44f), trim = new Color(0.72f, 0.74f, 0.82f), cloth = new Color(0.20f, 0.20f, 0.28f),
                    glow = new Color(1f, 0.75f, 0.3f), weapon = WeaponType.Sword, scale = 0.95f, cape = false
                };
        }
    }

    /// <summary>
    /// Membangun model 3D di bawah 'root' (anak "Model"). Dipanggil oleh builder (edit-time, bake = true)
    /// maupun saat game mulai untuk scene lama / Minion (bake = false).
    /// </summary>
    public static void BuildModel(Transform root, EnemyBase enemy, Material template, bool bake)
    {
        var holder = new GameObject("Model").transform;
        holder.SetParent(root, false);
        Vector3 ls = root.lossyScale;                                   // batalkan skala non-seragam kapsul induk
        holder.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
        holder.localPosition = new Vector3(0f, -1f, 0f);                // dasar kapsul = kaki

        if (enemy.displayName == "Sentry")
        {
            enemy.indicator = BuildTotem(holder, template);             // warna mata = status NPC
            return;
        }

        float atk;
        var style = StyleFor(enemy.displayName, out atk);
        var rig = HumanoidRig.Build(holder, style, template);
        rig.baked = bake;

        var anim = root.GetComponent<HumanoidAnimator>();
        if (anim == null) anim = root.gameObject.AddComponent<HumanoidAnimator>();
        anim.rig = rig;
        anim.attackDuration = atk;
        anim.runSpeed = 6f;
    }

    // ---------------------------------------------------------------- setup
    private void Start()
    {
        ai = GetComponent<EnemyBase>();
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;

        Transform existing = transform.Find("Model");
        if (existing == null)
        {
            // belum ada model di scene (scene lama / Minion): sembunyikan kapsul + senjata primitif lalu bangun sekarang
            var baseRend = GetComponent<Renderer>();
            Material template = baseRend != null ? baseRend.sharedMaterial : new Material(Shader.Find("Standard"));
            bool sentry = ai.displayName == "Sentry";
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r != ai.indicator || sentry) r.enabled = false;
            BuildModel(transform, ai, template, false);
            existing = transform.Find("Model");
        }

        holder = existing;
        rig = holder != null ? holder.GetComponentInChildren<HumanoidRig>() : null;
        anim = GetComponent<HumanoidAnimator>();
        if (anim != null)
        {
            anim.onStep = () =>
            {
                if (player != null && (player.position - transform.position).sqrMagnitude < 22f * 22f)
                    AudioManager.Play(Sfx.Footstep, transform.position, 0.45f, 0.15f);
            };
        }

        lastBody = ai.bodyColor;
        health.OnDamaged += OnDamaged;
    }

    // ---------------------------------------------------------------- totem
    private static Transform P(PrimitiveType t, string n, Transform parent, Vector3 lp, Vector3 ls, Material m, Vector3 euler = default(Vector3))
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lp;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = ls;
        go.AddComponent<MeshFilter>().sharedMesh = HumanoidRig.MeshOf(t);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        return go.transform;
    }

    private static Renderer BuildTotem(Transform parent, Material tpl)
    {
        var stone = HumanoidRig.CreateMat(tpl, new Color(0.22f, 0.18f, 0.30f), 0.45f, 0.3f);
        var trim = HumanoidRig.CreateMat(tpl, new Color(0.62f, 0.55f, 0.78f), 0.7f, 0.6f);
        var dark = HumanoidRig.CreateMat(tpl, new Color(0.06f, 0.05f, 0.09f), 0.3f, 0.2f);
        var glow = HumanoidRig.CreateMat(tpl, new Color(0.7f, 0.4f, 1f), 0.6f, 0f, new Color(1.4f, 0.6f, 2.4f));
        var eyeMat = HumanoidRig.CreateMat(tpl, new Color(0.3f, 0.9f, 0.8f), 0.8f, 0f, new Color(0.4f, 1.4f, 1.2f));

        P(PrimitiveType.Cylinder, "Base", parent, new Vector3(0f, 0.12f, 0f), new Vector3(1.3f, 0.12f, 1.3f), dark);
        P(PrimitiveType.Cylinder, "Column", parent, new Vector3(0f, 1.2f, 0f), new Vector3(0.72f, 1.0f, 0.72f), stone);
        P(PrimitiveType.Cylinder, "Collar", parent, new Vector3(0f, 2.25f, 0f), new Vector3(1.0f, 0.07f, 1.0f), trim);
        for (int i = 0; i < 4; i++)   // rune menyala di tiang
            P(PrimitiveType.Cube, "Rune" + i, parent, new Vector3(0f, 0.8f + i * 0.35f, 0.36f), new Vector3(0.18f, 0.06f, 0.03f), glow);
        P(PrimitiveType.Sphere, "Housing", parent, new Vector3(0f, 2.6f, 0f), new Vector3(0.95f, 0.95f, 0.95f), stone);

        var eye = P(PrimitiveType.Sphere, "Eye", parent, new Vector3(0f, 2.6f, 0.36f), new Vector3(0.55f, 0.55f, 0.36f), eyeMat);

        MakeRing(parent, "RingA", 0.95f, 12, new Vector3(0f, 2.6f, 0f), new Vector3(0f, 55f, 0f), trim);
        MakeRing(parent, "RingB", 0.72f, 9, new Vector3(0f, 2.6f, 0f), new Vector3(0f, -90f, 0f), glow);
        return eye.GetComponent<Renderer>();
    }

    private static void MakeRing(Transform parent, string name, float radius, int count, Vector3 pos, Vector3 spin, Material m)
    {
        var ring = new GameObject(name).transform;
        ring.SetParent(parent, false);
        ring.localPosition = pos;
        ring.gameObject.AddComponent<Rotator>().degreesPerSecond = spin;
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            P(PrimitiveType.Cube, "Seg", ring, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius),
              new Vector3(0.16f, 0.05f, 0.1f), m, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
        }
    }

    // --------------------------------------------------------------- update
    private void Update()
    {
        if (holder == null || health == null) return;

        // jarak jauh: model dimatikan (hemat CPU/GPU, kabut sudah menutupi)
        if (player != null && !health.IsDead)
        {
            float d = (player.position - transform.position).sqrMagnitude;
            bool near = d < 52f * 52f;
            if (holder.gameObject.activeSelf != near) holder.gameObject.SetActive(near);
        }
        if (anim == null || health.IsDead) return;

        Vector3 v = agent.velocity; v.y = 0f;
        float spd = v.magnitude;
        string act = ai.CurrentAction;

        anim.speed = spd;
        anim.running = spd > 3.6f;
        anim.crouching = act == "Charge Windup";
        anim.casting = act == "Cast" || act == "Shoot" || act == "Volley" || act == "Nova" || act == "Rain"
                    || act == "Summon" || act == "Alarm" || act == "Enrage" || act == "Track";

        bool melee = act == "Attack" || act == "Strike" || act == "Smash";
        if (melee && (act != lastAction || Time.time >= nextMelee))
        {
            anim.Attack();
            AudioManager.Play(Sfx.Swing, transform.position, 0.6f);
            nextMelee = Time.time + Mathf.Max(0.9f, anim.attackDuration + 0.35f);
        }
        lastAction = act;

        // bos berganti fase -> warna armor ikut berubah
        if (rig != null && ai.bodyColor != lastBody)
        {
            lastBody = ai.bodyColor;
            rig.SetPrimaryColor(lastBody * 0.85f);
        }
    }

    private void OnDamaged(float amount)
    {
        AudioManager.Play(Sfx.HitEnemy, transform.position, 0.9f);
        Vfx.Burst(transform.position + Vector3.up * 0.2f, new Color(1f, 0.85f, 0.45f), 10, 3f);
        if (anim != null) anim.Hit();
        if (rig != null)
        {
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash());
        }
    }

    private IEnumerator Flash()
    {
        rig.SetTint(new Color(1f, 0.85f, 0.85f));
        yield return new WaitForSeconds(0.09f);
        rig.ResetTint();
    }

    /// <summary>Dipanggil EnemyBase saat musuh tewas: tumbang, tidak bisa disentuh lagi.</summary>
    public void PlayDeath()
    {
        AudioManager.Play(Sfx.Death, transform.position, 1f);
        Vfx.Burst(transform.position, new Color(1f, 0.7f, 0.4f), 30, 5f, 0.25f, 0.7f, 0.6f);
        if (holder != null) holder.gameObject.SetActive(true);
        if (anim != null) { anim.casting = false; anim.dead = true; }
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
        if (agent != null && agent.isOnNavMesh) { agent.isStopped = true; agent.velocity = Vector3.zero; }
        if (ai != null && ai.indicator != null && rig != null) ai.indicator.enabled = false;
    }
}
