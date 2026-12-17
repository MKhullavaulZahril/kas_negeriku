using UnityEngine;

/// <summary>Panah/bola energi pemanah. Bergerak lurus, SphereCast untuk deteksi tabrakan.</summary>
public class Projectile : MonoBehaviour
{
    private Vector3 dir;
    private float speed, damage, life = 4f;

    public static void Spawn(Vector3 origin, Vector3 direction, float damage, float speed, Color? color = null, bool withLight = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Arrow";
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * 0.3f;
        Object.Destroy(go.GetComponent<Collider>());

        var r = go.GetComponent<Renderer>();
        Color c = color ?? new Color(1f, 0.45f, 0.1f);
        r.material.color = c;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        if (withLight)
        {
            var l = go.AddComponent<Light>();
            l.color = c;
            l.range = 5f; l.intensity = 1.5f;
        }

        if (withLight) AudioManager.Play(Sfx.Shoot, origin, 0.7f);
        var p = go.AddComponent<Projectile>();
        p.dir = direction; p.speed = speed; p.damage = damage;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        if (Physics.SphereCast(transform.position, 0.2f, dir, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore))
        {
            var pc = hit.collider.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                pc.GetComponent<Health>().TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
            if (hit.collider.GetComponentInParent<EnemyBase>() == null) { Destroy(gameObject); return; }
        }

        transform.position += dir * step;
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}
