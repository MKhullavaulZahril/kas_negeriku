using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;
    public bool Invulnerable;
    public float InvulnUntil;     // kebal sementara (guling / respawn)
    public bool isPlayer;         // pemain terkena pengali kesulitan

    public float Current { get; private set; }
    public bool IsDead => Current <= 0f;
    public float Percent => Current / maxHealth;

    public event Action<float> OnDamaged;
    public event Action OnDeath;
    public event Action OnRevive;

    private void Awake() { Current = maxHealth; }

    public void TakeDamage(float amount)
    {
        if (IsDead || Invulnerable || Time.time < InvulnUntil) return;
        if (isPlayer) amount *= GameSettings.PlayerDamageTaken;
        Current = Mathf.Max(0f, Current - amount);
        OnDamaged?.Invoke(amount);
        if (IsDead) OnDeath?.Invoke();
    }

    /// <summary>Menghidupkan kembali (respawn) dengan sebagian HP.</summary>
    public void Revive(float fraction)
    {
        Current = Mathf.Max(1f, maxHealth * fraction);
        Invulnerable = false;
        OnRevive?.Invoke();
    }

    /// <summary>Skala HP maksimum (kesulitan) - menjaga rasio HP saat ini.</summary>
    public void ScaleMax(float factor)
    {
        maxHealth *= factor;
        Current *= factor;
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
    }
}
