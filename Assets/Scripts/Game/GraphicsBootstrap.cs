using UnityEngine;

/// <summary>
/// Dijalankan otomatis saat game mulai: target 60 FPS, anti-aliasing 4x, bayangan lembut beresolusi tinggi,
/// dan (jika memakai URP) menaikkan kualitas render. Juga membuat penghitung FPS (F2 untuk sembunyikan).
/// </summary>
public static class GraphicsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 50f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.skinWeights = SkinWeights.FourBones;

        ConfigureUrp();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => PostFx.Apply();

        var go = new GameObject("FpsCounter");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<FpsCounter>();
    }

    private static void ConfigureUrp()
    {
        var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        if (asset == null) return;

        // lewat reflection agar tetap compile tanpa paket URP
        Set(asset, "msaaSampleCount", 4);
        Set(asset, "renderScale", 1f);
        Set(asset, "supportsHDR", true);
        Set(asset, "shadowDistance", 50f);
    }

    private static void Set(object target, string property, object value)
    {
        try
        {
            var p = target.GetType().GetProperty(property);
            if (p != null && p.CanWrite) p.SetValue(target, value);
        }
        catch { /* abaikan: properti tidak tersedia di versi ini */ }
    }
}

/// <summary>Penghitung FPS kecil di pojok kiri bawah (F2 untuk tampil/sembunyi).</summary>
public class FpsCounter : MonoBehaviour
{
    private float smooth = 60f;
    private bool visible = true;
    private GUIStyle style;

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0f) smooth = Mathf.Lerp(smooth, 1f / dt, 0.05f);
        if (Input.GetKeyDown(KeyCode.F2)) GameSettings.ShowFps = !GameSettings.ShowFps;
    }

    private void OnGUI()
    {
        if (!GameSettings.ShowFps || Event.current.type != EventType.Repaint) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
        style.normal.textColor = smooth >= 55f ? new Color(0.5f, 1f, 0.6f) : (smooth >= 40f ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.4f));
        GUI.Label(new Rect(20, Screen.height - 54, 200, 20), smooth.ToString("0") + " FPS  (F2)", style);
    }
}
