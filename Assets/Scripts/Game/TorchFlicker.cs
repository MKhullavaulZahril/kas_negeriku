using UnityEngine;

/// <summary>Cahaya obor berkedip + api yang berdenyut.</summary>
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    public Transform flame;
    private Light l;
    private float baseIntensity, seed, cullTimer;
    private ParticleSystem fx;
    private Transform player;

    private void Start()
    {
        l = GetComponent<Light>();
        baseIntensity = l.intensity;
        seed = Random.value * 100f;
        if (flame != null)
        {
            fx = Vfx.Flame(flame, l.color);
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
    }

    private void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * 3f);
        l.intensity = baseIntensity * (0.8f + 0.4f * n);
        if (flame) flame.localScale = Vector3.one * (0.45f + 0.18f * n);

        if (fx != null && player != null)     // api jauh dari pemain dimatikan (hemat performa)
        {
            cullTimer -= Time.deltaTime;
            if (cullTimer <= 0f)
            {
                cullTimer = 0.5f;
                var em = fx.emission;
                em.enabled = (player.position - transform.position).sqrMagnitude < 45f * 45f;
            }
        }
    }
}
