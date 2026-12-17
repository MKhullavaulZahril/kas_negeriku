using UnityEngine;

/// <summary>
/// Zona api bertelegraf dari Pyromancer: lingkaran merah berdenyut di lantai, meledak setelah 'delay' detik.
/// Pemain harus keluar dari lingkaran sebelum meledak.
/// </summary>
public class FireZone : MonoBehaviour
{
    private float radius, delay, damage, t;
    private Renderer r;
    private Light l;
    private Transform player;
    private Health playerHealth;

    public static void Spawn(Vector3 pos, float radius, float delay, float damage)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "FireZone";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = new Vector3(pos.x, 0.05f, pos.z);
        go.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);

        var z = go.AddComponent<FireZone>();
        z.radius = radius; z.delay = delay; z.damage = damage;
        var pc = FindFirstObjectByType<PlayerController>();
        z.player = pc.transform;
        z.playerHealth = pc.GetComponent<Health>();
        z.r = go.GetComponent<Renderer>();
        z.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        z.l = go.AddComponent<Light>();
        z.l.color = new Color(1f, 0.3f, 0.05f);
        z.l.range = radius * 2.5f;
        z.l.shadows = LightShadows.None;
        AudioManager.Play(Sfx.Charge, pos, 0.8f);
    }

    /// <summary>Kilatan bola singkat (ledakan / efek teleport).</summary>
    public static void Flash(Vector3 pos, Color c, float diameter, float life = 0.25f)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.name = "Flash";
        Destroy(s.GetComponent<Collider>());
        s.transform.position = pos + Vector3.up * 0.8f;
        s.transform.localScale = Vector3.one * diameter;
        var rr = s.GetComponent<Renderer>();
        rr.material.color = c;
        rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lt = s.AddComponent<Light>();
        lt.color = c; lt.range = diameter * 2.5f; lt.intensity = 4f; lt.shadows = LightShadows.None;
        Destroy(s, life);
    }

    private void Update()
    {
        t += Time.deltaTime;
        float p = Mathf.Clamp01(t / delay);
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * (10f + 24f * p));
        r.material.color = Color.Lerp(new Color(0.35f, 0.04f, 0.02f), new Color(1f, 0.35f, 0.05f), pulse * 0.6f + p * 0.4f);
        l.intensity = 1f + 2.5f * p;

        if (t >= delay) Explode();
    }

    private void Explode()
    {
        if (playerHealth != null && !playerHealth.IsDead)
        {
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.magnitude <= radius + 0.3f) playerHealth.TakeDamage(damage);
        }
        AudioManager.Play(Sfx.Explosion, transform.position, 1f);
        if (player != null && Vector3.Distance(player.position, transform.position) < radius + 8f) CameraFollow.Shake(0.22f, 0.3f);
        Vfx.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.5f, 0.1f), 40, 6f, 0.3f, 0.7f, 0.5f);
        Flash(transform.position, new Color(1f, 0.5f, 0.1f), radius * 2f, 0.3f);
        Destroy(gameObject);
    }
}
