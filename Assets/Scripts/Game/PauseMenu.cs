using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Menu jeda (Esc): Lanjutkan, Pengaturan, Ulangi Level, Menu Utama. Dipasang otomatis oleh GameManager.</summary>
public class PauseMenu : MonoBehaviour
{
    public static bool Paused { get; private set; }

    private enum Page { Main, Settings }
    private Page page = Page.Main;
    private GUIStyle title, btn, hint;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        if (!Paused && MapSystem.FullMapOpen) { MapSystem.CloseFull(); return; }   // Esc menutup peta penuh dulu
        SetPaused(!Paused);
    }

    private void OnDestroy()
    {
        if (Paused) { Paused = false; Time.timeScale = 1f; }
    }

    private void SetPaused(bool value)
    {
        Paused = value;
        page = Page.Main;
        Time.timeScale = value ? 0f : 1f;
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
        AudioManager.Play(Sfx.Click);
    }

    private void Box(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private bool Button(float x, float y, float w, float h, string text)
    {
        bool clicked = GUI.Button(new Rect(x, y, w, h), text, btn);
        if (clicked) AudioManager.Play(Sfx.Click);
        return clicked;
    }

    private void OnGUI()
    {
        if (!Paused) return;
        GUI.depth = -200;

        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 38, fontStyle = FontStyle.Bold };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
        }

        Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.7f));
        float cx = Screen.width / 2f;
        float bw = 340f, bh = 46f, gap = 12f;
        float x = cx - bw / 2f;
        float y = Screen.height * 0.22f;

        title.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(new Rect(0, y - 70f, Screen.width, 50f), "DIJEDA", title);

        if (page == Page.Main)
        {
            if (Button(x, y, bw, bh, "LANJUTKAN  [Esc]")) SetPaused(false);
            y += bh + gap;
            if (Button(x, y, bw, bh, "PENGATURAN")) page = Page.Settings;
            y += bh + gap;
            if (Button(x, y, bw, bh, "ULANGI LEVEL"))
            {
                SetPaused(false);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            y += bh + gap;
            if (SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/MainMenu.unity") >= 0 && Button(x, y, bw, bh, "MENU UTAMA"))
            {
                SetPaused(false);
                SceneManager.LoadScene("MainMenu");
            }

            hint.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            GUI.Label(new Rect(0, Screen.height - 70f, Screen.width, 22f),
                "WASD gerak | Shift lari | Space guling | C mengendap | Klik kiri serang | M peta | E interaksi", hint);
        }
        else
        {
            float after = SettingsPanel.Draw(cx, y, false);
            if (Button(x, after, bw, bh, "< KEMBALI")) page = Page.Main;
        }
    }
}
