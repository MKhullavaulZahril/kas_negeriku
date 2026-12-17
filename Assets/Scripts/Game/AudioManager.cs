using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum Sfx
{
    Swing, Hit, HitEnemy, PlayerHurt, Footstep, Key, Potion, Gem, Door, Alarm, Explosion,
    Charge, Shoot, Fire, Roar, Win, Lose, Click, Death, Teleport, Blade, Spike
}

/// <summary>
/// Semua suara dibuat lewat kode (sintesis) - tanpa file audio. Terdiri dari:
///  - SFX 3D/2D dengan pool AudioSource,
///  - musik ambient per level (pad + lonceng arpeggio) yang berulang,
///  - lapisan "tegang" (detak jantung) yang menyala saat pemain terlihat musuh atau saat melawan bos.
/// Dibuat otomatis saat game mulai dan dipertahankan antar-scene.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private static float musicVol = -1f, sfxVol = -1f;     // dibaca malas (lazy) dari PlayerPrefs
    public static float MusicVolume
    {
        get { if (musicVol < 0f) musicVol = PlayerPrefs.GetFloat("vol_music", 0.6f); return musicVol; }
        set { musicVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_music", musicVol); }
    }
    public static float SfxVolume
    {
        get { if (sfxVol < 0f) sfxVol = PlayerPrefs.GetFloat("vol_sfx", 0.8f); return sfxVol; }
        set { sfxVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_sfx", sfxVol); }
    }

    private const int SR = 22050;
    private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    private readonly Dictionary<int, AudioClip> musicClips = new Dictionary<int, AudioClip>();
    private AudioSource[] pool;
    private int nextSrc;
    private AudioSource music, tension;
    private float tensionLevel, musicLevel = 1f;
    private BossAI boss;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    // ------------------------------------------------------------- API
    public static void Play(Sfx id, Vector3? pos = null, float volume = 1f, float pitchVar = 0.08f)
    {
        if (Instance != null) Instance.PlayInternal(id, pos, volume, pitchVar);
    }

    private void PlayInternal(Sfx id, Vector3? pos, float volume, float pitchVar)
    {
        AudioClip c;
        if (!clips.TryGetValue(id, out c) || pool == null) return;
        var src = pool[nextSrc];
        nextSrc = (nextSrc + 1) % pool.Length;
        src.transform.position = pos.HasValue ? pos.Value : Vector3.zero;
        src.spatialBlend = pos.HasValue ? 1f : 0f;
        src.pitch = 1f + UnityEngine.Random.Range(-pitchVar, pitchVar);
        src.clip = c;
        src.volume = Mathf.Clamp01(volume * SfxVolume);
        src.Play();
    }

    // ------------------------------------------------------------ setup
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        pool = new AudioSource[20];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Sfx" + i);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 3f;
            s.maxDistance = 38f;
            s.dopplerLevel = 0f;
            pool[i] = s;
        }

        music = MakeLoopSource("Music");
        tension = MakeLoopSource("Tension");
        try { tension.clip = MakeTension(); } catch (Exception e) { Debug.LogWarning("Tension gagal: " + e.Message); }
        tension.volume = 0f;
        if (tension.clip != null) tension.Play();

        try { GenerateSfx(); } catch (Exception e) { Debug.LogWarning("SFX gagal dibuat: " + e.Message); }
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private AudioSource MakeLoopSource(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        return s;
    }

    private void OnDestroy() { if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded; }

    private Coroutine musicRoutine;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;      // pengaman: level selalu dimulai dalam keadaan tidak terjeda

        int level = 0;
        var m = Regex.Match(scene.name, @"^Level(\d+)$");
        if (m.Success) level = int.Parse(m.Groups[1].Value);
        boss = FindFirstObjectByType<BossAI>();

        AudioClip clip;
        if (musicClips.TryGetValue(level, out clip)) { SwitchMusic(clip); return; }

        if (musicRoutine != null) StopCoroutine(musicRoutine);
        musicRoutine = StartCoroutine(BuildMusic(level));     // dibuat bertahap agar game tidak membeku
    }

    private void SwitchMusic(AudioClip clip)
    {
        if (clip == null || music == null) return;
        if (music.clip != clip) { music.clip = clip; music.Play(); }
    }

    // ---------------------------------------------------------- runtime
    private void Update()
    {
        var gm = GameManager.Instance;
        bool playing = gm == null || gm.State == GameState.Playing;

        bool seen = AlarmSystem.CountSeeingPlayer() > 0;
        bool bossFight = boss != null && boss.Engaged && !boss.IsDead;
        float target = !playing ? 0f : (bossFight ? 0.7f : (seen ? 0.5f : 0f));
        float dt = Time.unscaledDeltaTime;

        tensionLevel = Mathf.MoveTowards(tensionLevel, target, dt * 0.9f);
        musicLevel = Mathf.MoveTowards(musicLevel, playing ? 1f : 0.35f, dt * 0.6f);
        tension.volume = tensionLevel * MusicVolume;
        music.volume = MusicVolume * 0.55f * musicLevel * (1f - 0.35f * tensionLevel);
    }

    // ------------------------------------------------------- sintesis
    private static float N() { return UnityEngine.Random.value * 2f - 1f; }
    private static float Sin(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }

    private static AudioClip Make(string name, float dur, Func<float, float> f, float gain = 0.9f)
    {
        int n = (int)(dur * SR);
        var d = new float[n];
        float peak = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            float v = f(i / (float)SR);
            d[i] = v;
            float a = Mathf.Abs(v);
            if (a > peak) peak = a;
        }
        float k = gain / peak;
        int fade = Mathf.Min(n, (int)(0.006f * SR));
        for (int i = 0; i < n; i++)
        {
            d[i] *= k;
            if (i >= n - fade) d[i] *= (n - 1 - i) / (float)fade;
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    private void GenerateSfx()
    {
        const float TAU = 2f * Mathf.PI;

        { float y = 0f; clips[Sfx.Footstep] = Make("step", 0.12f, t => { y += 0.25f * (N() - y); return y * 1.8f * Mathf.Exp(-t * 38f) + Sin(85f, t) * Mathf.Exp(-t * 30f) * 0.8f; }, 0.5f); }

        { float y = 0f; clips[Sfx.Swing] = Make("swing", 0.30f, t => {
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.30f)); env *= env;
            y += Mathf.Lerp(0.04f, 0.55f, env) * (N() - y);
            return y * env * 2.2f; }, 0.8f); }

        { float ph = 0f; clips[Sfx.Hit] = Make("hit", 0.2f, t => {
            ph += TAU * (150f * Mathf.Exp(-t * 7f) + 40f) / SR;
            return N() * Mathf.Exp(-t * 30f) * 0.8f + Mathf.Sin(ph) * Mathf.Exp(-t * 14f); }, 0.9f); }

        { float ph = 0f; clips[Sfx.HitEnemy] = Make("hitE", 0.22f, t => {
            ph += TAU * (170f * Mathf.Exp(-t * 8f) + 50f) / SR;
            return N() * Mathf.Exp(-t * 40f) * 0.6f + Mathf.Sin(ph) * Mathf.Exp(-t * 16f) * 0.7f
                 + Sin(620f, t) * Mathf.Exp(-t * 26f) * 0.4f + Sin(930f, t) * Mathf.Exp(-t * 30f) * 0.25f; }, 0.9f); }

        { float ph = 0f; clips[Sfx.PlayerHurt] = Make("hurt", 0.32f, t => {
            ph += TAU * (330f * Mathf.Exp(-t * 3.5f) + 110f) / SR;
            return (Mathf.Sin(ph) + 0.4f * Mathf.Sin(2f * ph)) * Mathf.Exp(-t * 7f) + N() * Mathf.Exp(-t * 20f) * 0.3f; }, 0.9f); }

        clips[Sfx.Key] = Make("key", 1.0f, t => {
            float v = 0f; float[] fr = { 880f, 1318.5f, 1760f, 2637f };
            for (int k = 0; k < fr.Length; k++) { float tt = t - k * 0.07f; if (tt < 0f) continue; v += Sin(fr[k], tt) * Mathf.Exp(-tt * 3f) * (0.6f / (k + 1)); }
            return v; }, 0.8f);

        { float ph = 0f; clips[Sfx.Potion] = Make("potion", 0.4f, t => {
            ph += TAU * (380f + 1100f * t + 30f * Mathf.Sin(TAU * 20f * t)) / SR;
            return Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f)); }, 0.7f); }

        clips[Sfx.Gem] = Make("gem", 0.6f, t =>
            Sin(1760f, t) * Mathf.Exp(-t * 5f) + Sin(2349f, t) * Mathf.Exp(-t * 6f) * 0.6f + Sin(3520f, t) * Mathf.Exp(-t * 8f) * 0.3f, 0.7f);

        { float y = 0f; clips[Sfx.Door] = Make("door", 1.4f, t => {
            float env = Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.4f)));
            y += 0.03f * (N() - y);
            return y * 3f * env + Sin(46f + 6f * Mathf.Sin(TAU * 3f * t), t) * 0.6f * env; }, 0.9f); }

        { float ph = 0f; clips[Sfx.Alarm] = Make("alarm", 1.0f, t => {
            float f = ((int)(t / 0.16f) % 2 == 0) ? 760f : 560f;
            ph += TAU * f / SR;
            return (Mathf.Sin(ph) + 0.35f * Mathf.Sin(3f * ph)) * (t < 0.97f ? 1f : 0f); }, 0.55f); }

        { float y = 0f; float ph = 0f; clips[Sfx.Explosion] = Make("boom", 0.8f, t => {
            y += 0.12f * (N() - y);
            ph += TAU * (55f * Mathf.Exp(-t * 2f) + 25f) / SR;
            return y * Mathf.Exp(-t * 5f) * 2.2f + Mathf.Sin(ph) * Mathf.Exp(-t * 4f); }, 0.95f); }

        { float ph = 0f; clips[Sfx.Charge] = Make("charge", 0.7f, t => {
            float k = t / 0.7f;
            ph += TAU * (180f + 720f * k * k) / SR;
            return Mathf.Sin(ph) * (1f + 0.4f * Mathf.Sin(TAU * 18f * t)) * Mathf.Min(1f, k * 3f); }, 0.6f); }

        { float ph = 0f; clips[Sfx.Shoot] = Make("shoot", 0.16f, t => {
            ph += TAU * (1100f * Mathf.Exp(-t * 9f) + 250f) / SR;
            return Mathf.Sin(ph) * Mathf.Exp(-t * 14f); }, 0.6f); }

        { float y = 0f; clips[Sfx.Fire] = Make("fire", 0.6f, t => {
            float n = N(); y += 0.2f * (n - y);
            return (n - y) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f)); }, 0.6f); }

        { float ph = 0f; float y = 0f; clips[Sfx.Roar] = Make("roar", 1.2f, t => {
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.2f));
            ph += TAU * (75f - 25f * t) / SR;
            float saw = 2f * (ph / TAU - Mathf.Floor(ph / TAU)) - 1f;
            y += 0.1f * (N() - y);
            return (saw * 0.8f + y * 2f) * env * (1f + 0.35f * Mathf.Sin(TAU * 12f * t)); }, 0.9f); }

        clips[Sfx.Win] = Make("win", 1.6f, t => {
            float v = 0f; float[] fr = { 523.3f, 659.3f, 784f, 1046.5f };
            for (int k = 0; k < fr.Length; k++) { float tt = t - k * 0.18f; if (tt < 0f) continue; v += (Sin(fr[k], tt) + 0.3f * Sin(fr[k] * 2f, tt)) * Mathf.Exp(-tt * 2.2f); }
            return v; }, 0.8f);

        clips[Sfx.Lose] = Make("lose", 1.8f, t => {
            float v = 0f; float[] fr = { 392f, 349f, 311f, 262f };
            for (int k = 0; k < fr.Length; k++) { float tt = t - k * 0.38f; if (tt < 0f) continue; v += (Sin(fr[k], tt) + 0.4f * Sin(fr[k] * 0.5f, tt)) * Mathf.Exp(-tt * 1.8f); }
            return v; }, 0.8f);

        clips[Sfx.Click] = Make("click", 0.06f, t => Sin(1400f, t) * Mathf.Exp(-t * 90f) + N() * Mathf.Exp(-t * 200f) * 0.3f, 0.5f);

        { float ph = 0f; clips[Sfx.Death] = Make("death", 0.6f, t => {
            ph += TAU * (320f * Mathf.Exp(-t * 5f) + 40f) / SR;
            return (Mathf.Sin(ph) + N() * 0.25f) * Mathf.Exp(-t * 5f); }, 0.9f); }

        { float ph = 0f; clips[Sfx.Teleport] = Make("tele", 0.35f, t => {
            ph += TAU * (300f + 1500f * (t / 0.35f)) / SR;
            return Mathf.Sin(ph) * (1f + 0.5f * Mathf.Sin(TAU * 40f * t)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.35f)); }, 0.6f); }

        { float y = 0f; clips[Sfx.Blade] = Make("blade", 0.15f, t => {
            float n = N(); y += 0.3f * (n - y);
            return ((n - y) + Sin(900f, t) * 0.3f) * Mathf.Exp(-t * 20f); }, 0.7f); }

        clips[Sfx.Spike] = Make("spike", 0.28f, t =>
            N() * Mathf.Exp(-t * 35f) * 0.5f + Sin(2300f, t) * Mathf.Exp(-t * 14f) * 0.5f + Sin(3100f, t) * Mathf.Exp(-t * 18f) * 0.3f, 0.8f);
    }

    // ---------------------------------------------------------- musik
    private const int MSR = 11025;      // musik memakai sample rate rendah (cukup untuk pad lembut, jauh lebih ringan)

    private static bool Safe(Action a)
    {
        try { a(); return true; }
        catch (Exception e) { Debug.LogWarning("Musik gagal dibuat (game tetap jalan tanpa musik): " + e.Message); return false; }
    }

    private IEnumerator BuildMusic(int level)
    {
        float[] roots = { 130.8f, 110f, 98f, 82.4f, 87.3f };       // Menu, L1..L4
        float root = roots[Mathf.Clamp(level, 0, roots.Length - 1)];
        int[][] chords = { new[] { 0, 3, 7 }, new[] { 8, 12, 15 }, new[] { 3, 7, 10 }, new[] { 10, 14, 17 } };   // i - VI - III - VII

        int len = MSR * 16;
        var d = new float[len];
        bool ok = true;

        for (int ci = 0; ci < 4 && ok; ci++)
        {
            int c = ci;
            ok = Safe(() => AddChord(d, root, chords, c));
            yield return null;                                       // satu chord per frame
        }
        if (ok) { ok = Safe(() => AddDroneAndBells(d, root, chords, level)); yield return null; }
        if (ok) ok = Safe(() => Normalize(d));
        if (!ok) { musicRoutine = null; yield break; }

        var clip = AudioClip.Create("music" + level, len, 1, MSR, false);
        clip.SetData(d, 0);
        musicClips[level] = clip;
        SwitchMusic(clip);
        musicRoutine = null;
    }

    private static void AddChord(float[] d, float root, int[][] chords, int ci)
    {
        const float TAU = 2f * Mathf.PI;
        int len = d.Length, n = 4 * MSR;
        var f = new float[3];
        for (int k = 0; k < 3; k++) f[k] = root * 2f * Mathf.Pow(2f, chords[ci][k] / 12f);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)MSR;
            float env = Mathf.Clamp01(t / 1.3f) * Mathf.Clamp01((4f - t) / 1.3f);
            float tt = ci * 4f + t, v = 0f;
            for (int k = 0; k < 3; k++)
            {
                float ph = TAU * f[k] * tt;
                v += Mathf.Sin(ph) * 0.5f + Mathf.Sin(ph * 1.004f) * 0.3f + Mathf.Sin(ph * 2f) * 0.1f;
            }
            d[(ci * n + i) % len] += v * env * 0.10f;
        }
    }

    private static void AddDroneAndBells(float[] d, float root, int[][] chords, int level)
    {
        const float TAU = 2f * Mathf.PI;
        int len = d.Length;
        for (int i = 0; i < len; i++) d[i] += Mathf.Sin(TAU * root * 0.5f * (i / (float)MSR)) * 0.07f;

        var rng = new System.Random(level * 97 + 3);
        for (int k = 0; k < 32; k++)
        {
            if (rng.Next(4) == 0) continue;
            int ci = k / 8;
            float f = root * 4f * Mathf.Pow(2f, (chords[ci][rng.Next(3)] + 12 * rng.Next(2)) / 12f);
            int start = (int)(k * 0.5f * MSR);
            int n = (int)(1.4f * MSR);
            for (int i = 0; i < n; i++)
            {
                float tt = i / (float)MSR;
                d[(start + i) % len] += Mathf.Sin(TAU * f * tt) * Mathf.Exp(-tt * 3.2f) * 0.05f;
            }
        }
    }

    private static void Normalize(float[] d)
    {
        float peak = 0.001f;
        for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        for (int i = 0; i < d.Length; i++) d[i] = d[i] / peak * 0.7f;
    }

    private AudioClip MakeTension()
    {
        const float TAU = 2f * Mathf.PI;
        int len = (int)(4.8f * SR);
        var d = new float[len];
        for (int b = 0; b < 8; b++)      // detak jantung 100 bpm (dua pukulan per ketukan)
        {
            int start = (int)(b * 0.6f * SR);
            for (int i = 0; i < (int)(0.45f * SR); i++)
            {
                float t = i / (float)SR;
                float v = Mathf.Sin(TAU * (50f + 45f * Mathf.Exp(-t * 25f)) * t) * Mathf.Exp(-t * 9f);
                d[(start + i) % len] += v * 0.9f;
                float t2 = t - 0.18f;
                if (t2 > 0f) d[(start + i) % len] += Mathf.Sin(TAU * 55f * t2) * Mathf.Exp(-t2 * 10f) * 0.6f;
            }
        }
        float peak = 0.001f;
        for (int i = 0; i < len; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        for (int i = 0; i < len; i++) d[i] = d[i] / peak * 0.8f;
        var c = AudioClip.Create("tension", len, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }
}
