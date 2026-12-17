using UnityEngine;

/// <summary>Kamera orang ketiga dengan orbit mouse dan deteksi tabrakan dinding.</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float distance = 8f;
    public float height = 1.6f;
    public float sensitivity = 3f;

    private static float shakeMag, shakeTime, shakeDur;
    private float yaw;
    private float pitch = 35f;

    /// <summary>Getarkan kamera (kena hit, ledakan, bos). Aman dipanggil dari mana saja.</summary>
    public static void Shake(float magnitude, float duration)
    {
        if (shakeTime <= 0f || magnitude >= shakeMag * shakeTime / Mathf.Max(0.01f, shakeDur))
        {
            shakeMag = magnitude;
            shakeDur = duration;
            shakeTime = duration;
        }
    }

    private void Start()
    {
        distance = Mathf.Min(distance, 6.5f);
        height = Mathf.Min(height, 0.9f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) target = pc.transform;
        }
        if (target == null || Time.timeScale == 0f) return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity * GameSettings.MouseSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity * GameSettings.MouseSensitivity, 10f, 70f);
        }

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * height;
        Vector3 dir = -(rot * Vector3.forward);
        float dist = distance;

        // jangan tembus dinding
        foreach (var h in Physics.RaycastAll(pivot, dir, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(target)) continue;
            if (h.collider.GetComponentInParent<EnemyBase>() != null) continue;
            dist = Mathf.Min(dist, h.distance - 0.3f);
        }

        transform.position = pivot + dir * Mathf.Max(1.2f, dist);
        transform.LookAt(pivot);

        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            transform.position += Random.insideUnitSphere * shakeMag * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur));
        }
    }
}
