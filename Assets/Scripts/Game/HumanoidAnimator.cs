using UnityEngine;

/// <summary>
/// Animasi prosedural untuk HumanoidRig: idle (napas), jalan, lari, mengendap, tebasan, kena hit, mati, ayunan jubah.
/// Input diisi oleh pemilik (PlayerVisual / nanti EnemyVisual). Konvensi sudut: rotasi X positif = anggota badan
/// yang menggantung berayun KE BELAKANG, negatif = KE DEPAN.
/// </summary>
public class HumanoidAnimator : MonoBehaviour
{
    public HumanoidRig rig;

    [Header("Input (diisi pemilik)")]
    public float speed;            // m/dtk (horizontal)
    public float runSpeed = 8f;
    public bool running;
    public bool crouching;
    public bool dead;
    public System.Action onStep;   // dipanggil tiap kaki menapak
    public bool casting;           // kedua lengan terangkat ke depan (sihir / membidik)

    [Header("Tuning")]
    public float attackDuration = 0.38f;

    private float rollT = -1f, rollDur = 0.5f;
    private float lastSign = 1f;
    private float phase, moveBlend, crouchBlend, deadBlend, hitT, castBlend;
    private float attackT = -1f;

    public void Attack() { attackT = 0f; }
    public void Roll(float duration) { rollT = 0f; rollDur = Mathf.Max(0.1f, duration); }
    public void Hit() { hitT = 1f; }

    private static float Ease(float k) { return 1f - (1f - k) * (1f - k); }

    private void LateUpdate()
    {
        if (rig == null || rig.hips == null) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        if (rollT >= 0f) { rollT += dt; if (rollT >= rollDur) rollT = -1f; }

        // ---- blend state ----
        bool moving = speed > 0.25f && !dead;
        moveBlend = Mathf.MoveTowards(moveBlend, moving ? 1f : 0f, dt * 7f);
        crouchBlend = Mathf.MoveTowards(crouchBlend, crouching && !dead ? 1f : 0f, dt * 6f);
        deadBlend = Mathf.MoveTowards(deadBlend, dead ? 1f : 0f, dt * 1.6f);
        hitT = Mathf.MoveTowards(hitT, 0f, dt * 4f);
        castBlend = Mathf.MoveTowards(castBlend, casting && !dead ? 1f : 0f, dt * 6f);

        phase += speed * (crouching ? 1.9f : 1.45f) * dt;
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
        float sg = s >= 0f ? 1f : -1f;
        if (sg != lastSign)
        {
            lastSign = sg;
            if (moveBlend > 0.6f && speed > 0.8f && !dead && onStep != null) onStep();
        }

        float amp = (running ? 55f : (crouching ? 24f : 38f)) * Mathf.Clamp01(speed / 3f) * moveBlend;
        float armAmp = amp * 0.9f;

        // ---- kaki ----
        float thighL = -s * amp, thighR = s * amp;
        float kneeLa = Mathf.Max(0f, c) * amp * 1.15f;
        float kneeRa = Mathf.Max(0f, -c) * amp * 1.15f;
        float cb = rollT >= 0f ? 1f : crouchBlend;       // meringkuk saat guling
        thighL -= 62f * cb; thighR -= 62f * cb;
        kneeLa += 98f * cb; kneeRa += 98f * cb;

        rig.hipL.localRotation = Quaternion.Euler(thighL, 0f, -2f);
        rig.hipR.localRotation = Quaternion.Euler(thighR, 0f, 2f);
        rig.kneeL.localRotation = Quaternion.Euler(kneeLa, 0f, 0f);
        rig.kneeR.localRotation = Quaternion.Euler(kneeRa, 0f, 0f);

        // ---- pinggul: bobbing + turun saat mengendap ----
        float bob = Mathf.Abs(s) * 0.045f * moveBlend * (running ? 1.3f : 1f);
        float sway = c * 0.012f * moveBlend;
        rig.hips.localPosition = new Vector3(sway, rig.hipsBaseY + bob - 0.30f * cb, 0f);
        rig.hips.localRotation = Quaternion.Euler(rollT >= 0f ? 360f * Ease(Mathf.Clamp01(rollT / rollDur)) : 0f, 0f, 0f);

        // ---- badan ----
        float lean = (running ? 13f : 4f) * moveBlend + 26f * cb - 18f * hitT;
        float twist = c * 7f * moveBlend;
        float breathe = 1f + 0.012f * Mathf.Sin(t * 2.1f);

        // ---- lengan ----
        float idleSway = Mathf.Sin(t * 1.4f) * 2f * (1f - moveBlend);
        float armLx = s * armAmp + idleSway;
        float armRx = -s * armAmp - idleSway;
        float elbowBase = -(14f + 30f * moveBlend * (running ? 1f : 0.35f) + 25f * cb);
        float elbowR = elbowBase;
        float elbowLa = elbowBase;
        float atkTwist = 0f;

        if (castBlend > 0f)   // pose merapal: lengan terangkat ke depan
        {
            armLx = Mathf.Lerp(armLx, -78f, castBlend);
            armRx = Mathf.Lerp(armRx, -88f, castBlend);
            elbowLa = Mathf.Lerp(elbowLa, -18f, castBlend);
            elbowR = Mathf.Lerp(elbowR, -12f, castBlend);
            lean -= 6f * castBlend;
        }

        bool slashing = false;
        if (attackT >= 0f)
        {
            attackT += dt;
            float a = attackT / attackDuration;
            if (a >= 1f) attackT = -1f;
            else
            {
                slashing = a >= 0.28f && a < 0.70f;
                float k;
                if (a < 0.30f)           // windup: angkat pedang ke belakang
                {
                    k = Ease(a / 0.30f);
                    armRx = Mathf.Lerp(armRx, 118f, k);
                    atkTwist = Mathf.Lerp(0f, -28f, k);
                    elbowR = Mathf.Lerp(elbowR, -35f, k);
                }
                else if (a < 0.62f)      // tebas ke depan
                {
                    k = (a - 0.30f) / 0.32f;
                    armRx = Mathf.Lerp(118f, -105f, k * k);
                    atkTwist = Mathf.Lerp(-28f, 34f, k);
                    elbowR = -8f;
                }
                else                     // pulih
                {
                    k = (a - 0.62f) / 0.38f;
                    armRx = Mathf.Lerp(-105f, armRx, k);
                    atkTwist = Mathf.Lerp(34f, 0f, k);
                    elbowR = Mathf.Lerp(-8f, elbowBase, k);
                }
            }
        }

        if (rig.trail != null) rig.trail.emitting = slashing;
        rig.spine.localRotation = Quaternion.Euler(lean, twist + atkTwist, 0f);
        rig.chest.localScale = new Vector3(breathe, breathe, breathe);
        rig.head.localRotation = Quaternion.Euler(-lean * 0.55f + Mathf.Sin(t * 0.8f) * 1.5f, -(twist + atkTwist) * 0.5f, hitT * 6f * Mathf.Sin(t * 40f));

        rig.shoulderL.localRotation = Quaternion.Euler(armLx, 0f, -5f);
        rig.shoulderR.localRotation = Quaternion.Euler(armRx, 0f, 5f);
        rig.elbowL.localRotation = Quaternion.Euler(elbowLa, 0f, 0f);
        rig.elbowR.localRotation = Quaternion.Euler(elbowR, 0f, 0f);

        // ---- jubah: tertiup saat bergerak ----
        if (rig.capeTop != null)
        {
            float flow = (running ? 52f : 26f) * moveBlend;
            rig.capeTop.localRotation = Quaternion.Euler(8f + flow + Mathf.Sin(t * 3f + phase) * 4f + 20f * cb, 0f, Mathf.Sin(t * 1.7f) * 2f);
            rig.capeLow.localRotation = Quaternion.Euler(10f + flow * 0.5f + Mathf.Sin(t * 4.5f + 1f) * 7f, 0f, Mathf.Sin(t * 2.3f) * 3f);
        }

        // ---- mati: tumbang ke belakang ----
        float fall = Ease(deadBlend);
        rig.model.localRotation = Quaternion.Euler(-88f * fall, 0f, 0f);
        rig.model.localPosition = new Vector3(0f, 0.12f * fall, 0f);
    }
}
