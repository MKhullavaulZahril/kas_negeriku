using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(Health))]
public class PlayerController : MonoBehaviour
{
    [Header("Gerak")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float turnSpeed = 720f;
    public float gravity = -20f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float sprintCost = 25f;
    public float staminaRegen = 18f;
    public float regenDelay = 0.8f;

    [Header("Serangan")]
    public float attackDamage = 25f;
    public float attackReach = 1.4f;
    public float attackRadius = 1.6f;
    public float attackCooldown = 0.5f;

    [Header("Visual")]
    public Transform body;
    public Renderer bodyRenderer;
    public GameObject slashVisual;

    /// <summary>Berlari menimbulkan suara yang bisa didengar NPC.</summary>
    public bool IsNoisy { get; private set; }
    /// <summary>Menunduk membuat pemain lebih sulit terlihat.</summary>
    public bool IsCrouching { get; private set; }
    public float Stamina { get; private set; }
    public float VisibilityMultiplier => IsCrouching ? 0.45f : (IsNoisy ? 1.2f : 1f);

    private CharacterController cc;
    private Health health;
    private Transform cam;
    private readonly Color baseColor = new Color(0.2f, 0.55f, 1f);
    [Header("Guling (dodge roll)")]
    public float rollSpeed = 11f;
    public float rollDuration = 0.5f;
    public float rollCost = 25f;
    public float rollCooldown = 0.9f;
    public float iFrames = 0.35f;
    public bool IsRolling { get { return rolling; } }

    private bool rolling;
    private float rollTimer, nextRoll;
    private Vector3 rollDir;
    private PlayerVisual visual;
    private float verticalVelocity, nextAttack, regenAt, crouchBlend;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        health.isPlayer = true;
        Stamina = maxStamina;
        visual = GetComponent<PlayerVisual>();
        if (visual == null) visual = gameObject.AddComponent<PlayerVisual>();   // model 3D (juga untuk scene lama)
    }

    private void Start()
    {
        cam = Camera.main.transform;
        if (bodyRenderer) bodyRenderer.material.color = baseColor;
        health.OnDamaged += _ => StartCoroutine(Flash());
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;   // game dijeda (peta penuh terbuka)
        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
        if (health.IsDead || !playing) { IsNoisy = false; return; }

        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")).normalized;
        Vector3 fwd = cam.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 right = cam.right; right.y = 0f; right.Normalize();
        Vector3 move = fwd * input.z + right * input.x;
        bool moving = move.sqrMagnitude > 0.01f;

        // ---- guling menghindar: kebal sesaat, cepat, menguras stamina ----
        if (rolling)
        {
            rollTimer -= Time.deltaTime;
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            cc.Move((rollDir * rollSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(rollDir);
            IsNoisy = true;
            if (rollTimer <= 0f) rolling = false;
            return;
        }
        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= nextRoll && Stamina >= rollCost)
        {
            Vector3 dir = moving ? move.normalized : transform.forward;
            dir.y = 0f;
            rollDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            rolling = true;
            rollTimer = rollDuration;
            nextRoll = Time.time + rollCooldown;
            Stamina -= rollCost;
            regenAt = Time.time + regenDelay;
            health.InvulnUntil = Time.time + iFrames;
            if (visual != null) visual.Roll(rollDuration);
            AudioManager.Play(Sfx.Swing, transform.position, 0.5f, 0.2f);
            Vfx.Burst(transform.position + Vector3.down * 0.9f, new Color(0.75f, 0.72f, 0.65f, 0.8f), 10, 2.2f, 0.3f, 0.5f, -0.1f);
            return;
        }

        IsCrouching = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        bool wantsRun = moving && !IsCrouching && Input.GetKey(KeyCode.LeftShift) && Stamina > 1f;
        IsNoisy = wantsRun;

        if (wantsRun) { Stamina -= sprintCost * Time.deltaTime; regenAt = Time.time + regenDelay; }
        else if (Time.time >= regenAt) Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);
        Stamina = Mathf.Max(0f, Stamina);

        float speed = IsCrouching ? crouchSpeed : (wantsRun ? runSpeed : walkSpeed);
        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        cc.Move((move * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (moving)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // animasi menunduk (skala badan)
        crouchBlend = Mathf.MoveTowards(crouchBlend, IsCrouching ? 1f : 0f, 6f * Time.deltaTime);
        if (body)
        {
            body.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.6f, crouchBlend), 1f);
            body.localPosition = new Vector3(0f, Mathf.Lerp(0f, -0.4f, crouchBlend), 0f);
        }

        if (Input.GetMouseButtonDown(0) && Time.time >= nextAttack) Attack();
    }

    private void Attack()
    {
        nextAttack = Time.time + attackCooldown;
        if (visual != null) visual.Attack();
        AudioManager.Play(Sfx.Swing, transform.position, 0.8f);
        StartCoroutine(SlashFx());

        Vector3 center = transform.position + transform.forward * attackReach;
        var hitEnemies = new HashSet<EnemyBase>();
        foreach (var c in Physics.OverlapSphere(center, attackRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            var enemy = c.GetComponentInParent<EnemyBase>();
            if (enemy != null && hitEnemies.Add(enemy)) enemy.HealthComp.TakeDamage(attackDamage);
        }
    }

    private IEnumerator SlashFx()
    {
        if (!slashVisual) yield break;
        slashVisual.SetActive(true);
        yield return new WaitForSeconds(0.1f);
        slashVisual.SetActive(false);
    }

    private IEnumerator Flash()
    {
        if (!bodyRenderer) yield break;
        bodyRenderer.material.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        bodyRenderer.material.color = baseColor;
    }
}
