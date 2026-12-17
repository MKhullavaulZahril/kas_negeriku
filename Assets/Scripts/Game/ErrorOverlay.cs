using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menampilkan error/exception terbaru langsung di layar (merah) selama 20 detik, supaya penyebab masalah terlihat
/// tanpa membuka Console. F3 = tampilkan terus, F4 = salin teks error ke clipboard (lalu tempel ke pengembang).
/// </summary>
public class ErrorOverlay : MonoBehaviour
{
    private static ErrorOverlay instance;
    private readonly List<string> lines = new List<string>();
    private float showUntil, copiedUntil;
    private bool pinned;
    private GUIStyle style;
    private string lastMsg = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("ErrorOverlay");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ErrorOverlay>();
    }

    private void OnEnable() { Application.logMessageReceived += OnLog; }
    private void OnDisable() { Application.logMessageReceived -= OnLog; }

    private void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (message == lastMsg) return;                       // abaikan error beruntun yang sama
        lastMsg = message;

        string first = "";
        if (!string.IsNullOrEmpty(stack))
        {
            var parts = stack.Split('\n');
            if (parts.Length > 0) first = parts[0];
        }
        if (message.Length > 230) message = message.Substring(0, 230) + "...";
        lines.Add(message + (first.Length > 0 ? "\n   di: " + first : ""));
        while (lines.Count > 5) lines.RemoveAt(0);
        showUntil = Time.unscaledTime + 20f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3)) pinned = !pinned;
        if (Input.GetKeyDown(KeyCode.F4) && lines.Count > 0)
        {
            GUIUtility.systemCopyBuffer = string.Join("\n\n", lines.ToArray());
            copiedUntil = Time.unscaledTime + 3f;
        }
    }

    private void OnGUI()
    {
        if (lines.Count == 0 || Event.current.type != EventType.Repaint) return;
        if (!pinned && Time.unscaledTime > showUntil) return;
        GUI.depth = -1000;

        style ??= new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
        float w = Mathf.Min(Screen.width - 40f, 900f);
        string text = "ERROR TERDETEKSI  (F4 = salin teks, F3 = tampil terus)\n" + string.Join("\n", lines.ToArray());
        float h = style.CalcHeight(new GUIContent(text), w - 20f) + 14f;

        var old = GUI.color;
        GUI.color = new Color(0.35f, 0f, 0f, 0.88f);
        GUI.DrawTexture(new Rect(20, 20, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(30, 26, w - 20f, h), text, style);
        if (Time.unscaledTime < copiedUntil) GUI.Label(new Rect(30, 26 + h, 300, 22), "Tersalin ke clipboard!", style);
    }
}
