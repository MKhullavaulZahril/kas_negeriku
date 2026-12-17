using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Visual karakter pemain: membangun humanoid 3D + animasi prosedural, menggantikan kapsul lama.
/// Opsional: isi 'customModelPrefab' dengan model FBX (mis. dari Mixamo / Asset Store) -> dipakai sebagai gantinya
/// dan Animator-nya diberi parameter (jika ada): Speed(float), Crouch(bool), Run(bool), Attack(trigger), Hit(trigger), Dead(bool).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerVisual : MonoBehaviour
{
    public GameObject customModelPrefab;
    public HumanoidStyle style = new HumanoidStyle();

    private PlayerController pc;
    private CharacterController cc;
    private Health health;
    private HumanoidRig rig;
    private HumanoidAnimator anim;
    private Animator customAnimator;
    private readonly HashSet<string> animParams = new HashSet<string>();
    private Coroutine flashing;

    private void Start()
    {
        pc = GetComponent<PlayerController>();
        cc = GetComponent<CharacterController>();
        health = GetComponent<Health>();

        // sembunyikan kapsul + visor lama, matikan "Slash" datar lama
        Material template = null;
        if (pc.bodyRenderer != null) template = pc.bodyRenderer.sharedMaterial;
        if (pc.body != null)
            foreach (var r in pc.body.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        if (pc.slashVisual != null) { pc.slashVisual.SetActive(false); pc.slashVisual = null; }
        if (template == null) template = new Material(Shader.Find("Standard"));

        Transform baked = transform.Find("Model");
        bool useBaked = baked != null && customModelPrefab == null && baked.GetComponentInChildren<HumanoidRig>() != null;
        Transform holder = useBaked ? baked : new GameObject("Model").transform;
        if (!useBaked)
        {
            holder.SetParent(transform, false);
            holder.localPosition = new Vector3(0f, -cc.height * 0.5f, 0f);   // kaki tepat di dasar collider
        }

        if (customModelPrefab != null)
        {
            var m = Instantiate(customModelPrefab, holder.transform);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            customAnimator = m.GetComponentInChildren<Animator>();
            if (customAnimator != null)
                foreach (var p in customAnimator.parameters) animParams.Add(p.name);
        }
        else
        {
            rig = useBaked ? baked.GetComponentInChildren<HumanoidRig>() : HumanoidRig.Build(holder.transform, style, template);
            anim = GetComponent<HumanoidAnimator>();
            if (anim == null) anim = gameObject.AddComponent<HumanoidAnimator>();
            anim.rig = rig;
            anim.runSpeed = pc.runSpeed;
            anim.onStep = () => AudioManager.Play(Sfx.Footstep, transform.position, pc.IsCrouching ? 0.15f : (pc.IsNoisy ? 0.7f : 0.4f), 0.15f);
        }

        health.OnDamaged += OnDamaged;
        health.OnDeath += OnDeath;
        health.OnRevive += () => { if (anim != null) anim.dead = false; };
    }

    private void Update()
    {
        Vector3 v = cc.velocity; v.y = 0f;
        float spd = v.magnitude;

        if (anim != null)
        {
            anim.speed = spd;
            anim.running = pc.IsNoisy;
            anim.crouching = pc.IsCrouching;
        }
        if (customAnimator != null)
        {
            SetF("Speed", spd);
            SetB("Crouch", pc.IsCrouching);
            SetB("Run", pc.IsNoisy);
        }
    }

    public void Roll(float duration)
    {
        if (anim != null) anim.Roll(duration);
        if (customAnimator != null) SetT("Roll");
    }

    public void Attack()
    {
        if (anim != null) anim.Attack();
        if (customAnimator != null) SetT("Attack");
    }

    private void OnDamaged(float amount)
    {
        AudioManager.Play(Sfx.PlayerHurt, transform.position, 0.9f);
        CameraFollow.Shake(Mathf.Clamp(0.1f + amount * 0.006f, 0.1f, 0.4f), 0.25f);
        Vfx.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.25f, 0.25f), 14, 3.5f);
        if (anim != null) anim.Hit();
        if (customAnimator != null) SetT("Hit");
        if (rig != null)
        {
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash());
        }
    }

    private void OnDeath()
    {
        AudioManager.Play(Sfx.Death, transform.position, 1f);
        if (anim != null) anim.dead = true;
        if (customAnimator != null) SetB("Dead", true);
    }

    private IEnumerator Flash()
    {
        rig.SetTint(new Color(1f, 0.25f, 0.25f));
        yield return new WaitForSeconds(0.12f);
        rig.ResetTint();
    }

    private void SetF(string n, float v) { if (animParams.Contains(n)) customAnimator.SetFloat(n, v); }
    private void SetB(string n, bool v) { if (animParams.Contains(n)) customAnimator.SetBool(n, v); }
    private void SetT(string n) { if (animParams.Contains(n)) customAnimator.SetTrigger(n); }
}
