using UnityEngine;

/// <summary>
/// Jebakan duri di lantai: siklus aman -> peringatan (lantai merah) -> duri keluar (damage) -> aman.
/// Struktur anak: "Spikes" (grup duri, naik/turun) dan "Warn" (pelat merah peringatan).
/// </summary>
public class SpikeTrap : MonoBehaviour
{
    public float period = 3.4f;
    public float activeTime = 1.0f;
    public float warnTime = 0.6f;
    public float damage = 15f;
    public float halfSize = 1.8f;
    public float phase;

    private Transform spikes, warn, player;
    private Health playerHealth;
    private float nextHit;
    private bool wasActive;

    private void Start()
    {
        spikes = transform.Find("Spikes");
        warn = transform.Find("Warn");
        var pc = FindFirstObjectByType<PlayerController>();
        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
        if (warn) warn.gameObject.SetActive(false);
    }

    private void Update()
    {
        float t = (Time.time + phase) % period;
        bool active = t >= period - activeTime;
        bool warning = !active && t >= period - activeTime - warnTime;

        if (active && !wasActive) AudioManager.Play(Sfx.Spike, transform.position, 0.7f);
        wasActive = active;
        if (warn) warn.gameObject.SetActive(warning || active);
        if (spikes)
        {
            Vector3 target = new Vector3(0f, active ? 0f : -1.1f, 0f);
            spikes.localPosition = Vector3.MoveTowards(spikes.localPosition, target, 14f * Time.deltaTime);
        }

        if (!active || Time.time < nextHit || playerHealth == null || playerHealth.IsDead) return;
        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.x) < halfSize && Mathf.Abs(d.z) < halfSize && d.y < 1.9f)
        {
            playerHealth.TakeDamage(damage);
            nextHit = Time.time + 0.8f;
        }
    }
}
