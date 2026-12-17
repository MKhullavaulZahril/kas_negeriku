using UnityEngine;

/// <summary>
/// Semburan api di lantai (siklus: aman -> peringatan -> api menyembur -> aman).
/// Bisa dipadamkan sementara lewat Valve (SuppressUntil); saat padam pelat berwarna hijau.
/// Struktur anak: "Fire", "Warn", "Safe", "Glow" (Light).
/// </summary>
public class FlameJet : MonoBehaviour
{
    public static float SuppressUntil;

    public float period = 4f;
    public float activeTime = 1.4f;
    public float warnTime = 0.7f;
    public float damage = 18f;
    public float halfSize = 1.8f;
    public float phase;

    private Transform fire, warn, safe, player;
    private Light glow;
    private Health playerHealth;
    private float nextHit;
    private bool wasActive;

    private void Start()
    {
        fire = transform.Find("Fire");
        warn = transform.Find("Warn");
        safe = transform.Find("Safe");
        var gl = transform.Find("Glow");
        if (gl) glow = gl.GetComponent<Light>();

        var pc = FindFirstObjectByType<PlayerController>();
        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
    }

    private void SetState(bool fireOn, bool warnOn, bool safeOn)
    {
        if (fire) fire.gameObject.SetActive(fireOn);
        if (warn) warn.gameObject.SetActive(warnOn);
        if (safe) safe.gameObject.SetActive(safeOn);
        if (glow) glow.enabled = fireOn;
    }

    private void Update()
    {
        if (Time.time < SuppressUntil) { SetState(false, false, true); return; }

        float t = (Time.time + phase) % period;
        bool active = t >= period - activeTime;
        bool warning = !active && t >= period - activeTime - warnTime;
        if (active && !wasActive) AudioManager.Play(Sfx.Fire, transform.position, 0.9f);
        wasActive = active;
        SetState(active, warning, false);

        if (!active || Time.time < nextHit || playerHealth == null || playerHealth.IsDead) return;
        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.x) < halfSize && Mathf.Abs(d.z) < halfSize && d.y < 1.9f)
        {
            playerHealth.TakeDamage(damage);
            nextHit = Time.time + 0.6f;
        }
    }
}
