using UnityEngine;

/// <summary>
/// Kawat jebakan: menginjaknya sambil berdiri/berjalan biasa membunyikan alarm yang memanggil
/// semua NPC di sekitarnya ke posisi pemain. Mengendap (C / Ctrl) membuatnya aman dilewati.
/// </summary>
public class TripWire : MonoBehaviour
{
    public static bool HintShown;

    public float alarmRadius = 28f;
    public float halfSize = 1.8f;
    public float cooldown = 8f;

    private Transform player;
    private PlayerController pc;
    private float nextTrigger;

    private void Start()
    {
        pc = FindFirstObjectByType<PlayerController>();
        player = pc.transform;
    }

    private void Update()
    {
        Vector3 d = player.position - transform.position; d.y = 0f;

        if (!HintShown && d.magnitude < 8f)
        {
            HintShown = true;
            GameManager.Instance.Toast("Ada KAWAT JEBAKAN di depan! Tekan C / Ctrl untuk mengendap saat melewatinya.", 6f);
        }

        if (Time.time < nextTrigger || pc.IsCrouching) return;
        if (Mathf.Abs(d.x) < halfSize && Mathf.Abs(d.z) < halfSize)
        {
            nextTrigger = Time.time + cooldown;
            AlarmSystem.RaiseAt(player.position, transform.position, alarmRadius);
            GameManager.Instance.Toast("ALARM! Kawat jebakan terinjak - musuh menuju posisimu!", 4f);
        }
    }
}
