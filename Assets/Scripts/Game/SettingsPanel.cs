using UnityEngine;

/// <summary>Panel pengaturan (OnGUI) yang dipakai bersama oleh Menu Utama dan Menu Jeda.</summary>
public static class SettingsPanel
{
    private static GUIStyle label, title;

    private static void Init()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
    }

    private static void Box(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static float Slider(float x, float y, float w, string name, float value, float min, float max, bool percent)
    {
        label.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y, 200, 26), name, label);
        float v = GUI.HorizontalSlider(new Rect(x + 210, y + 8, w - 290, 16), value, min, max);
        GUI.Label(new Rect(x + w - 70, y, 70, 26), percent ? Mathf.RoundToInt(v * 100f) + "%" : v.ToString("0.0") + "x", label);
        return v;
    }

    /// <summary>Menggambar panel di tengah (cx). Mengembalikan posisi y di bawah panel.</summary>
    public static float Draw(float cx, float y, bool showReset)
    {
        Init();
        const float w = 540f;
        float x = cx - w / 2f;
        float height = showReset ? 392f : 352f;
        Box(new Rect(x - 18, y - 14, w + 36, height), new Color(0f, 0f, 0f, 0.72f));

        title.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(new Rect(x, y, w, 30), "PENGATURAN", title);
        y += 42f;

        AudioManager.MusicVolume = Slider(x, y, w, "Volume Musik", AudioManager.MusicVolume, 0f, 1f, true); y += 34f;
        AudioManager.SfxVolume = Slider(x, y, w, "Volume Efek", AudioManager.SfxVolume, 0f, 1f, true); y += 34f;
        GameSettings.MouseSensitivity = Slider(x, y, w, "Sensitivitas Mouse", GameSettings.MouseSensitivity, 0.3f, 2.5f, false); y += 38f;

        label.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y, 200, 30), "Kesulitan", label);
        string[] names = { "Mudah", "Normal", "Sulit" };
        for (int i = 0; i < 3; i++)
        {
            var old = GUI.color;
            if (GameSettings.Difficulty == i) GUI.color = new Color(1f, 0.85f, 0.3f);
            if (GUI.Button(new Rect(x + 210 + i * 106, y, 100, 30), names[i])) { GameSettings.Difficulty = i; AudioManager.Play(Sfx.Click); }
            GUI.color = old;
        }
        y += 40f;

        label.fontSize = 12;
        label.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        GUI.Label(new Rect(x + 210, y - 6, w - 210, 22), "Mudah: damage 60% | Sulit: damage 140%, musuh +25% HP (berlaku saat level dimulai)", label);
        label.fontSize = 15;
        y += 22f;

        label.normal.textColor = Color.white;
        GameSettings.ShowFps = GUI.Toggle(new Rect(x, y, w, 26), GameSettings.ShowFps, "  Tampilkan FPS  (F2)"); y += 30f;
        GameSettings.UnlockAll = GUI.Toggle(new Rect(x, y, w, 26), GameSettings.UnlockAll, "  Buka semua level (demo / pengujian)"); y += 34f;

        if (showReset && GUI.Button(new Rect(x, y, 230, 28), "Hapus progres tersimpan"))
        {
            SaveData.Reset();
            AudioManager.Play(Sfx.Click);
        }
        return y + 34f;
    }
}
