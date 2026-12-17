using System.Collections.Generic;
using UnityEngine;

public enum WeaponType { None, Sword, Dagger, Staff, Club, Bow }

/// <summary>Gaya visual sebuah humanoid (warna, senjata, skala).</summary>
[System.Serializable]
public class HumanoidStyle
{
    public Color armor = new Color(0.14f, 0.18f, 0.30f);
    public Color trim = new Color(0.62f, 0.68f, 0.80f);
    public Color cloth = new Color(0.08f, 0.10f, 0.20f);
    public Color glow = new Color(0.30f, 0.90f, 1.00f);
    public WeaponType weapon = WeaponType.Sword;
    public WeaponType offhand = WeaponType.None;
    public float scale = 0.92f;
    public float width = 1f;      // pelebaran badan (Brute / bos)
    public bool cape = true;
    public bool horns;
    public bool crown;
}

/// <summary>
/// Humanoid 3D berhierarki (pinggul, tulang belakang, kepala, lengan 2 segmen, kaki 2 segmen, jubah 2 segmen)
/// yang dibangun dari mesh primitif tanpa collider. Digerakkan oleh HumanoidAnimator.
/// Hanya ~45 renderer dan ~8 material -> ringan untuk 60 FPS (SRP Batcher).
/// </summary>
public class HumanoidRig : MonoBehaviour
{
    public Transform model, hips, spine, chest, head;
    public Transform shoulderL, shoulderR, elbowL, elbowR, hipL, hipR, kneeL, kneeR, capeTop, capeLow;
    public float hipsBaseY;
    public TrailRenderer trail;
    public Transform handR;
    public HumanoidStyle style;
    [HideInInspector] public bool baked;                                   // model dibangun di edit-time (tersimpan di scene)
    public static System.Func<Material, Material> MaterialPostProcess;     // dipakai builder (editor): simpan material sebagai aset

    [SerializeField] private List<Material> tintMats = new List<Material>();
    [SerializeField] private List<Color> tintBase = new List<Color>();
    private static readonly Dictionary<PrimitiveType, Mesh> meshCache = new Dictionary<PrimitiveType, Mesh>();

    private void Awake()
    {
        if (!baked || !Application.isPlaying) return;

        // model yang tersimpan di scene memakai material aset -> buat salinan runtime agar kilat 'kena hit'
        // tidak mengubah aset
        var map = new Dictionary<Material, Material>();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null) continue;
            Material inst;
            if (!map.TryGetValue(m, out inst)) { inst = new Material(m); map[m] = inst; }
            r.sharedMaterial = inst;
        }
        for (int i = 0; i < tintMats.Count; i++)
        {
            Material inst;
            if (tintMats[i] != null && map.TryGetValue(tintMats[i], out inst)) tintMats[i] = inst;
        }
        if (trail == null && style != null) MakeTrail(handR, style);
    }

    // ------------------------------------------------------------ helpers
    public static Mesh MeshOf(PrimitiveType t)
    {
        Mesh m;
        if (meshCache.TryGetValue(t, out m) && m != null) return m;
        var tmp = GameObject.CreatePrimitive(t);
        tmp.transform.position = new Vector3(0f, -10000f, 0f);
        m = tmp.GetComponent<MeshFilter>().sharedMesh;
        if (Application.isPlaying) Destroy(tmp); else DestroyImmediate(tmp);
        meshCache[t] = m;
        return m;
    }

    public static Material CreateMat(Material template, Color c, float smooth, float metal, Color? emission = null)
    {
        var m = new Material(template);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
        }
        return MaterialPostProcess != null ? MaterialPostProcess(m) : m;
    }

    private Material Mat(Material template, Color c, float smooth, float metal, Color? emission = null)
    {
        var m = CreateMat(template, c, smooth, metal, emission);
        if (!emission.HasValue) { tintMats.Add(m); tintBase.Add(c); }   // hanya material non-emisif yang berkedip saat kena hit
        return m;
    }

    private Transform Part(PrimitiveType t, string name, Transform parent, Vector3 lp, Vector3 ls, Material m, Vector3 euler = default(Vector3))
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lp;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = ls;
        go.AddComponent<MeshFilter>().sharedMesh = MeshOf(t);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        bool big = ls.x * ls.y * ls.z > 0.0035f;   // bagian kecil tidak membuat bayangan (hemat GPU)
        mr.shadowCastingMode = big ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;
        return go.transform;
    }

    private Transform Pivot(string name, Transform parent, Vector3 lp)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lp;
        return go.transform;
    }

    // ------------------------------------------------------------- tint
    public void SetTint(Color c) { for (int i = 0; i < tintMats.Count; i++) tintMats[i].color = c; }
    /// <summary>Ganti warna armor utama (mis. bos berubah fase).</summary>
    public void SetPrimaryColor(Color c)
    {
        if (tintMats.Count == 0) return;
        tintMats[0].color = c;
        tintBase[0] = c;
    }

    public void ResetTint() { for (int i = 0; i < tintMats.Count; i++) tintMats[i].color = tintBase[i]; }

    // ------------------------------------------------------------- build
    public static HumanoidRig Build(Transform parent, HumanoidStyle st, Material template)
    {
        var go = new GameObject("HumanoidRig");
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(st.scale * st.width, st.scale, st.scale * st.width);
        var r = go.AddComponent<HumanoidRig>();
        r.model = go.transform;
        r.Construct(st, template);
        return r;
    }

    private void Construct(HumanoidStyle st, Material tpl)
    {
        var armor = Mat(tpl, st.armor, 0.55f, 0.35f);
        var trim = Mat(tpl, st.trim, 0.70f, 0.55f);
        var cloth = Mat(tpl, st.cloth, 0.10f, 0f);
        var dark = Mat(tpl, new Color(0.05f, 0.05f, 0.07f), 0.30f, 0.2f);
        var steel = Mat(tpl, new Color(0.78f, 0.82f, 0.90f), 0.85f, 0.8f);
        var wood = Mat(tpl, new Color(0.30f, 0.18f, 0.09f), 0.15f, 0f);
        var glow = Mat(tpl, st.glow, 0.5f, 0f, st.glow * 2.2f);

        // ---- pinggul & tulang belakang ----
        hipsBaseY = 0.96f;
        hips = Pivot("Hips", model, new Vector3(0f, hipsBaseY, 0f));
        Part(PrimitiveType.Sphere, "Pelvis", hips, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.22f, 0.27f), armor);
        Part(PrimitiveType.Cylinder, "Belt", hips, new Vector3(0f, 0.09f, 0f), new Vector3(0.38f, 0.035f, 0.29f), dark);
        Part(PrimitiveType.Cube, "Buckle", hips, new Vector3(0f, 0.09f, 0.145f), new Vector3(0.07f, 0.06f, 0.02f), trim);

        spine = Pivot("Spine", hips, new Vector3(0f, 0.08f, 0f));
        chest = Pivot("Chest", spine, Vector3.zero);
        Part(PrimitiveType.Capsule, "Torso", chest, new Vector3(0f, 0.30f, 0f), new Vector3(0.48f, 0.31f, 0.33f), armor);
        Part(PrimitiveType.Cube, "ChestPlate", chest, new Vector3(0f, 0.36f, 0.115f), new Vector3(0.38f, 0.30f, 0.12f), trim, new Vector3(-6f, 0f, 0f));
        Part(PrimitiveType.Cube, "CoreGem", chest, new Vector3(0f, 0.40f, 0.182f), new Vector3(0.08f, 0.08f, 0.03f), glow, new Vector3(0f, 0f, 45f));
        Part(PrimitiveType.Cube, "Backplate", chest, new Vector3(0f, 0.33f, -0.14f), new Vector3(0.34f, 0.34f, 0.07f), cloth);

        // ---- kepala ----
        head = Pivot("Head", chest, new Vector3(0f, 0.70f, 0f));
        Part(PrimitiveType.Cylinder, "Neck", head, new Vector3(0f, -0.02f, 0f), new Vector3(0.12f, 0.06f, 0.12f), cloth);
        Part(PrimitiveType.Sphere, "Helmet", head, new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.36f, 0.37f), armor);
        Part(PrimitiveType.Cube, "Visor", head, new Vector3(0f, 0.14f, 0.165f), new Vector3(0.27f, 0.065f, 0.05f), glow);
        Part(PrimitiveType.Cube, "Crest", head, new Vector3(0f, 0.31f, -0.02f), new Vector3(0.04f, 0.10f, 0.24f), trim);
        Part(PrimitiveType.Sphere, "EarL", head, new Vector3(-0.175f, 0.13f, 0f), new Vector3(0.09f, 0.12f, 0.12f), trim);
        Part(PrimitiveType.Sphere, "EarR", head, new Vector3(0.175f, 0.13f, 0f), new Vector3(0.09f, 0.12f, 0.12f), trim);
        Part(PrimitiveType.Cube, "Scarf", chest, new Vector3(0f, 0.66f, 0.02f), new Vector3(0.32f, 0.07f, 0.28f), glow);
        if (st.horns)
        {
            Part(PrimitiveType.Cylinder, "HornL", head, new Vector3(-0.17f, 0.30f, 0f), new Vector3(0.05f, 0.14f, 0.05f), trim, new Vector3(0f, 0f, 35f));
            Part(PrimitiveType.Cylinder, "HornR", head, new Vector3(0.17f, 0.30f, 0f), new Vector3(0.05f, 0.14f, 0.05f), trim, new Vector3(0f, 0f, -35f));
        }
        if (st.crown)
        {
            Part(PrimitiveType.Cylinder, "CrownRing", head, new Vector3(0f, 0.33f, 0f), new Vector3(0.30f, 0.03f, 0.30f), trim);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Part(PrimitiveType.Cube, "CrownSpike" + i, head, new Vector3(Mathf.Cos(a) * 0.13f, 0.40f, Mathf.Sin(a) * 0.13f), new Vector3(0.04f, 0.12f, 0.04f), trim);
            }
        }

        // ---- lengan ----
        Transform handL, handR;
        BuildArm(chest, true, armor, trim, dark, out shoulderL, out elbowL, out handL);
        BuildArm(chest, false, armor, trim, dark, out shoulderR, out elbowR, out handR);
        AttachWeapon(handR, st.weapon, steel, wood, trim, glow);
        this.handR = handR;
        this.style = st;
        if (Application.isPlaying) MakeTrail(handR, st);
        AttachWeapon(handL, st.offhand, steel, wood, trim, glow);

        // ---- kaki ----
        BuildLeg(true, armor, trim, dark, out hipL, out kneeL);
        BuildLeg(false, armor, trim, dark, out hipR, out kneeR);

        // ---- jubah 2 segmen ----
        if (st.cape)
        {
            capeTop = Pivot("CapeTop", chest, new Vector3(0f, 0.62f, -0.17f));
            Part(PrimitiveType.Cube, "CapeUpper", capeTop, new Vector3(0f, -0.28f, 0f), new Vector3(0.46f, 0.56f, 0.025f), cloth);
            capeLow = Pivot("CapeLow", capeTop, new Vector3(0f, -0.56f, 0f));
            Part(PrimitiveType.Cube, "CapeLower", capeLow, new Vector3(0f, -0.20f, 0f), new Vector3(0.50f, 0.40f, 0.025f), cloth);
            Part(PrimitiveType.Cube, "CapeTrim", capeLow, new Vector3(0f, -0.40f, 0f), new Vector3(0.50f, 0.025f, 0.03f), glow);
        }
    }

    private void BuildArm(Transform chestT, bool left, Material armor, Material trim, Material dark,
                          out Transform shoulder, out Transform elbow, out Transform hand)
    {
        float sx = left ? -1f : 1f;
        string n = left ? "L" : "R";
        shoulder = Pivot("Shoulder" + n, chestT, new Vector3(0.30f * sx, 0.58f, 0f));
        Part(PrimitiveType.Sphere, "Pauldron" + n, shoulder, new Vector3(0.02f * sx, 0.02f, 0f), new Vector3(0.22f, 0.18f, 0.22f), trim);
        Part(PrimitiveType.Capsule, "UpperArm" + n, shoulder, new Vector3(0f, -0.16f, 0f), new Vector3(0.115f, 0.17f, 0.115f), armor);
        elbow = Pivot("Elbow" + n, shoulder, new Vector3(0f, -0.32f, 0f));
        Part(PrimitiveType.Sphere, "ElbowPad" + n, elbow, Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), trim);
        Part(PrimitiveType.Capsule, "Forearm" + n, elbow, new Vector3(0f, -0.15f, 0f), new Vector3(0.10f, 0.16f, 0.10f), armor);
        Part(PrimitiveType.Cylinder, "Gauntlet" + n, elbow, new Vector3(0f, -0.25f, 0f), new Vector3(0.12f, 0.05f, 0.12f), trim);
        hand = Pivot("Hand" + n, elbow, new Vector3(0f, -0.32f, 0f));
        Part(PrimitiveType.Sphere, "Fist" + n, hand, Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f), dark);
    }

    private void BuildLeg(bool left, Material armor, Material trim, Material dark, out Transform hip, out Transform knee)
    {
        float sx = left ? -1f : 1f;
        string n = left ? "L" : "R";
        hip = Pivot("Hip" + n, hips, new Vector3(0.12f * sx, -0.04f, 0f));
        Part(PrimitiveType.Capsule, "Thigh" + n, hip, new Vector3(0f, -0.22f, 0f), new Vector3(0.155f, 0.23f, 0.155f), armor);
        knee = Pivot("Knee" + n, hip, new Vector3(0f, -0.44f, 0f));
        Part(PrimitiveType.Sphere, "KneePad" + n, knee, new Vector3(0f, 0f, 0.05f), new Vector3(0.14f, 0.14f, 0.14f), trim);
        Part(PrimitiveType.Capsule, "Shin" + n, knee, new Vector3(0f, -0.21f, 0f), new Vector3(0.125f, 0.22f, 0.125f), armor);
        Part(PrimitiveType.Cube, "Greave" + n, knee, new Vector3(0f, -0.19f, 0.07f), new Vector3(0.10f, 0.26f, 0.03f), trim);
        Part(PrimitiveType.Cube, "Boot" + n, knee, new Vector3(0f, -0.455f, 0.055f), new Vector3(0.15f, 0.10f, 0.30f), dark);
    }

    private void MakeTrail(Transform hand, HumanoidStyle st)
    {
        float tipY;
        switch (st.weapon)
        {
            case WeaponType.Sword: tipY = 1.08f; break;
            case WeaponType.Dagger: tipY = 0.52f; break;
            case WeaponType.Club: tipY = 0.95f; break;
            case WeaponType.Staff: tipY = 1.2f; break;
            default: return;
        }
        if (hand == null) return;
        var w = hand.Find("Weapon");
        if (w == null) return;
        var tip = Pivot("TrailTip", w, new Vector3(0f, tipY, 0f));
        var tr = tip.gameObject.AddComponent<TrailRenderer>();
        tr.time = 0.16f;
        tr.minVertexDistance = 0.04f;
        tr.startWidth = 0.12f;
        tr.endWidth = 0f;
        tr.material = Vfx.TrailMat();
        tr.startColor = st.glow;
        tr.endColor = new Color(st.glow.r, st.glow.g, st.glow.b, 0f);
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.emitting = false;
        trail = tr;
    }

    private void AttachWeapon(Transform hand, WeaponType type, Material steel, Material wood, Material trim, Material glow)
    {
        if (type == WeaponType.None) return;
        var w = Pivot("Weapon", hand, Vector3.zero);
        w.localEulerAngles = new Vector3(155f, 0f, 0f);   // bilah searah lengan, sedikit condong ke depan

        switch (type)
        {
            case WeaponType.Sword:
                Part(PrimitiveType.Cylinder, "Grip", w, new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.10f, 0.04f), wood);
                Part(PrimitiveType.Cube, "Guard", w, new Vector3(0f, 0.13f, 0f), new Vector3(0.24f, 0.035f, 0.06f), trim);
                Part(PrimitiveType.Cube, "Blade", w, new Vector3(0f, 0.60f, 0f), new Vector3(0.07f, 0.92f, 0.018f), steel);
                Part(PrimitiveType.Cube, "BladeGlow", w, new Vector3(0f, 0.60f, 0f), new Vector3(0.012f, 0.90f, 0.022f), glow);
                Part(PrimitiveType.Sphere, "Pommel", w, new Vector3(0f, -0.04f, 0f), new Vector3(0.06f, 0.06f, 0.06f), trim);
                break;
            case WeaponType.Dagger:
                Part(PrimitiveType.Cylinder, "Grip", w, new Vector3(0f, 0.02f, 0f), new Vector3(0.035f, 0.07f, 0.035f), wood);
                Part(PrimitiveType.Cube, "Guard", w, new Vector3(0f, 0.10f, 0f), new Vector3(0.14f, 0.03f, 0.05f), trim);
                Part(PrimitiveType.Cube, "Blade", w, new Vector3(0f, 0.32f, 0f), new Vector3(0.05f, 0.40f, 0.015f), steel);
                break;
            case WeaponType.Staff:
                Part(PrimitiveType.Cylinder, "Shaft", w, new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.62f, 0.05f), wood);
                Part(PrimitiveType.Sphere, "Orb", w, new Vector3(0f, 1.12f, 0f), new Vector3(0.18f, 0.18f, 0.18f), glow);
                Part(PrimitiveType.Cube, "Claw", w, new Vector3(0f, 1.0f, 0f), new Vector3(0.16f, 0.03f, 0.03f), trim);
                break;
            case WeaponType.Bow:
                Part(PrimitiveType.Cube, "BowMid", w, new Vector3(0f, 0.40f, 0f), new Vector3(0.045f, 0.34f, 0.05f), wood);
                Part(PrimitiveType.Cube, "BowUpper", w, new Vector3(0.07f, 0.68f, 0f), new Vector3(0.04f, 0.30f, 0.045f), wood, new Vector3(0f, 0f, -25f));
                Part(PrimitiveType.Cube, "BowLower", w, new Vector3(0.07f, 0.12f, 0f), new Vector3(0.04f, 0.30f, 0.045f), wood, new Vector3(0f, 0f, 25f));
                Part(PrimitiveType.Cube, "String", w, new Vector3(0.16f, 0.40f, 0f), new Vector3(0.008f, 0.66f, 0.008f), steel);
                Part(PrimitiveType.Cube, "ArrowGlow", w, new Vector3(0.10f, 0.40f, 0f), new Vector3(0.015f, 0.015f, 0.34f), glow);
                break;
            case WeaponType.Club:
                Part(PrimitiveType.Cylinder, "Handle", w, new Vector3(0f, 0.25f, 0f), new Vector3(0.06f, 0.30f, 0.06f), wood);
                Part(PrimitiveType.Cylinder, "Head", w, new Vector3(0f, 0.68f, 0f), new Vector3(0.20f, 0.30f, 0.20f), wood);
                Part(PrimitiveType.Cube, "Spike", w, new Vector3(0f, 0.85f, 0f), new Vector3(0.05f, 0.08f, 0.05f), trim);
                break;
        }
    }
}
