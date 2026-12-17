using UnityEngine;

/// <summary>
/// Efek partikel prosedural (tanpa prefab / aset): ledakan percikan, api obor, kilau item, pusaran portal,
/// dan material jejak senjata. Memakai shader "Sprites/Default" (tersedia di Built-in & URP) dengan tekstur lingkaran lembut.
/// </summary>
public static class Vfx
{
    private static Material mat, trailMat;
    private static Texture2D tex;

    private static Texture2D SoftTex()
    {
        if (tex != null) return tex;
        tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 16f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    private static Shader FindShader()
    {
        string[] names = { "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended", "Unlit/Transparent" };
        foreach (var n in names) { var s = Shader.Find(n); if (s != null) return s; }
        return Shader.Find("Standard");
    }

    public static Material ParticleMat()
    {
        if (mat != null) return mat;
        mat = new Material(FindShader());
        mat.mainTexture = SoftTex();
        return mat;
    }

    public static Material TrailMat()
    {
        if (trailMat != null) return trailMat;
        trailMat = new Material(FindShader());
        return trailMat;
    }

    private static ParticleSystem NewPS(string name, Vector3 worldPos, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMat();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static void FadeOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static void Shrink(ParticleSystem ps, float end = 0.1f)
    {
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, end)));
    }

    /// <summary>Ledakan percikan sekali pakai (hit, kematian, ledakan, pickup).</summary>
    public static void Burst(Vector3 pos, Color color, int count = 16, float speed = 4f, float size = 0.18f, float life = 0.45f, float gravity = 1f)
    {
        var ps = NewPS("VfxBurst", pos, null);
        var main = ps.main;
        main.loop = false;
        main.duration = 0.2f;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count + 8;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;

        FadeOut(ps);
        Shrink(ps);
        ps.Play();
        Object.Destroy(ps.gameObject, life + 0.7f);
    }

    /// <summary>Api yang naik (obor / brazier). Mengikuti 'parent'.</summary>
    public static ParticleSystem Flame(Transform parent, Color color)
    {
        var ps = NewPS("FlameFx", parent.position, parent);
        ps.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);     // kerucut menghadap ke atas

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.40f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, 0.55f), color);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var em = ps.emission;
        em.rateOverTime = 22f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = 0.1f;

        FadeOut(ps);
        Shrink(ps, 0.2f);
        ps.Play();
        return ps;
    }

    /// <summary>Kilau lembut di sekitar item yang bisa diambil.</summary>
    public static ParticleSystem Sparkle(Transform parent, Color color)
    {
        var ps = NewPS("SparkleFx", parent.position, parent);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, 0.6f), color);
        main.gravityModifier = -0.03f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 20;

        var em = ps.emission;
        em.rateOverTime = 7f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.6f;

        FadeOut(ps);
        ps.Play();
        return ps;
    }

    /// <summary>Pusaran partikel naik di portal exit.</summary>
    public static ParticleSystem Portal(Transform parent, Vector3 worldPos, Color color)
    {
        var ps = NewPS("PortalFx", worldPos + Vector3.up * 0.2f, parent);
        ps.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, 0.5f), color);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;

        var em = ps.emission;
        em.rateOverTime = 28f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 2.2f;
        sh.radiusThickness = 0.3f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        // Unity mewajibkan ketiga sumbu memakai mode kurva yang SAMA (semua TwoConstants)
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        FadeOut(ps);
        ps.Play();
        return ps;
    }
}
