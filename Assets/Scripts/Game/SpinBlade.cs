using UnityEngine;

/// <summary>Bilah berputar: lengan panjang yang menyapu area. Kena = damage.</summary>
public class SpinBlade : MonoBehaviour
{
    public float degPerSec = 80f;
    public float halfLength = 3.5f;
    public float damage = 15f;
    public float cooldown = 0.8f;

    private Transform player;
    private Health playerHealth;
    private float nextHit;

    private void Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
    }

    private void Update()
    {
        transform.Rotate(0f, degPerSec * Time.deltaTime, 0f, Space.World);

        if (Time.time < nextHit || playerHealth == null || playerHealth.IsDead) return;
        Vector3 lp = transform.InverseTransformPoint(player.position);
        if (Mathf.Abs(lp.x) < halfLength && Mathf.Abs(lp.z) < 0.7f && Mathf.Abs(player.position.y - transform.position.y) < 1.7f)
        {
            playerHealth.TakeDamage(damage);
            AudioManager.Play(Sfx.Blade, player.position, 0.9f);
            nextHit = Time.time + cooldown;
        }
    }
}
