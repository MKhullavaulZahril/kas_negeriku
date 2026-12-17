using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Menu utama: Lanjutkan / Game Baru, Pilih Level (dengan skor terbaik & level terkunci), Pengaturan, Kontrol.</summary>
public class MainMenu : MonoBehaviour
{
    private enum Page { Main, Levels, Settings, Controls }
    private static readonly string[] LevelNames = { "", "Dungeon Keep", "Crypt of Echoes", "Ember Foundry", "Obsidian Citadel" };

    private Page page = Page.Main;
    private GUIStyle title, sub, btn, body;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private bool LevelExists(int n)
    {
        return SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Level" + n + ".unity") >= 0;
    }

    private int HighestLevel()
    {
        int h = 1;
        for (int n = 1; n <= 9; n++) if (LevelExists(n)) h = n;
        return h;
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
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 60, fontStyle = FontStyle.Bold };
            sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            body = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true, wordWrap = true };
        }

        // latar 3D (model di scene) tetap terlihat; menu digeser ke kiri di atas panel setengah transparan
        GUI.matrix = Matrix4x4.TRS(new Vector3(-Screen.width * 0.2f, 0f, 0f), Quaternion.identity, Vector3.one);
        Box(new Rect(Screen.width * 0.2f, 0, Screen.width * 0.6f, Screen.height), new Color(0f, 0f, 0f, 0.55f));

        title.normal.textColor = new Color(1f, 0.82f, 0.35f);
        GUI.Label(new Rect(0, Screen.height * 0.07f, Screen.width, 80), "GUARD ARENA", title);
        sub.normal.textColor = new Color(0.75f, 0.8f, 0.9f);
        GUI.Label(new Rect(0, Screen.height * 0.07f + 76, Screen.width, 28), "Stealth dungeon - NPC cerdas dengan Behaviour Tree", sub);

        float bw = 400f, bh = 46f, gap = 12f;
        float cx = Screen.width / 2f;
        float x = cx - bw / 2f;
        float y = Screen.height * 0.28f;

        switch (page)
        {
            case Page.Main:
            {
                int cont = Mathf.Min(SaveData.Unlocked, HighestLevel());
                if (cont > 1)
                {
                    if (Button(x, y, bw, bh, "LANJUTKAN  (Level " + cont + ")")) SceneManager.LoadScene("Level" + cont);
                    y += bh + gap;
                }
                if (Button(x, y, bw, bh, cont > 1 ? "GAME BARU  (Level 1)" : "MULAI GAME  (Level 1)")) SceneManager.LoadScene("Level1");
                y += bh + gap;
                if (Button(x, y, bw, bh, "PILIH LEVEL")) page = Page.Levels;
                y += bh + gap;
                if (Button(x, y, bw, bh, "PENGATURAN")) page = Page.Settings;
                y += bh + gap;
                if (Button(x, y, bw, bh, "KONTROL & CARA BERMAIN")) page = Page.Controls;
                y += bh + gap;
                if (Button(x, y, bw, bh, "KELUAR"))
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
                break;
            }

            case Page.Levels:
                for (int n = 1; n <= 9; n++)
                {
                    if (!LevelExists(n)) continue;
                    string nm = n < LevelNames.Length ? LevelNames[n] : "";
                    bool open = SaveData.IsUnlocked(n);
                    int best = SaveData.BestScore(n);
                    string text = "Level " + n + (nm.Length > 0 ? "  -  " + nm : "") + (open ? (best > 0 ? "   [skor " + best + "]" : "") : "   [terkunci]");
                    GUI.enabled = open;
                    if (Button(x, y, bw, bh, text)) SceneManager.LoadScene("Level" + n);
                    GUI.enabled = true;
                    y += bh + gap;
                }
                if (Button(x, y + 10, bw, bh, "< KEMBALI")) page = Page.Main;
                break;

            case Page.Settings:
            {
                float after = SettingsPanel.Draw(cx, y, true);
                if (Button(x, after, bw, bh, "< KEMBALI")) page = Page.Main;
                break;
            }

            case Page.Controls:
            {
                float bx = cx - 360f;
                Box(new Rect(bx, y - 10, 720, 360), new Color(0f, 0f, 0f, 0.55f));
                body.normal.textColor = Color.white;
                GUI.Label(new Rect(bx + 20, y, 680, 340),
                    "<b>KONTROL</b>\n" +
                    "WASD  gerak      Shift  lari (berisik, menguras stamina)      Space  guling menghindar (kebal sesaat)\n" +
                    "C / Ctrl  mengendap (lebih sulit terlihat)      Klik kiri  serang\n" +
                    "Mouse  putar kamera      M  peta penuh      E  interaksi (katup)      Esc  menu jeda      F1  Behaviour Tree NPC\n\n" +
                    "<b>CARA BERMAIN</b>\n" +
                    "Kumpulkan semua kunci / inti / segel, buka gerbang, lalu masuki portal. Level 4: kalahkan bos Warden.\n" +
                    "Musuh melihat lewat kerucut pandang dan mendengar langkah saat kamu berlari. Penjaga yang melihatmu memanggil rekannya.\n" +
                    "Minimap: titik oranye = musuh, merah = musuh yang melihatmu. Huruf U / T / S / B = Utara / Timur / Selatan / Barat.\n" +
                    "Jika gugur, kamu bisa lanjut dari <b>checkpoint</b> (tempat aman terakhir) tanpa mengulang level, dengan penalti skor.", body);
                if (Button(x, y + 370f, bw, bh, "< KEMBALI")) page = Page.Main;
                break;
            }
        }
    }
}
