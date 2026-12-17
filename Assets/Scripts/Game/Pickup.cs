using UnityEngine;

public enum PickupType { Key, Potion, Gem }

/// <summary>Item yang bisa diambil: kunci gerbang, ramuan penyembuh, permata (skor).</summary>
public class Pickup : MonoBehaviour
{
    public PickupType type;
    public float healAmount = 35f;
    public Transform visual;

    private float baseY;

    private void Start()
    {
        var c = GetComponent<Collider>();
        if (c) c.isTrigger = true;
        if (visual) baseY = visual.localPosition.y;
        Vfx.Sparkle(transform, PickColor());
    }

    private Color PickColor()
    {
        switch (type)
        {
            case PickupType.Potion: return new Color(1f, 0.3f, 0.35f);
            case PickupType.Gem: return new Color(0.35f, 0.65f, 1f);
            default: return name.Contains("Seal") ? new Color(0.75f, 0.4f, 1f) : (name.Contains("Core") ? new Color(1f, 0.55f, 0.15f) : new Color(1f, 0.85f, 0.3f));
        }
    }

    private void Update()
    {
        if (!visual) return;
        visual.Rotate(0f, 100f * Time.deltaTime, 0f, Space.World);
        var p = visual.localPosition;
        p.y = baseY + Mathf.Sin(Time.time * 2.2f) * 0.15f;
        visual.localPosition = p;
    }

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        switch (type)
        {
            case PickupType.Key: GameManager.Instance.CollectKey(gameObject.name); break;
            case PickupType.Gem: GameManager.Instance.CollectGem(); break;
            case PickupType.Potion:
                player.GetComponent<Health>().Heal(healAmount);
                GameManager.Instance.Toast("Ramuan: +" + healAmount.ToString("0") + " HP");
                break;
        }
        AudioManager.Play(type == PickupType.Key ? Sfx.Key : (type == PickupType.Gem ? Sfx.Gem : Sfx.Potion), transform.position, 1f);
        Vfx.Burst(transform.position, PickColor(), 26, 4f, 0.16f, 0.6f, 0.4f);
        Destroy(gameObject);
    }
}
