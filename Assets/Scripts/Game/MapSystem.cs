using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Peta level: minimap (berputar mengikuti kamera), peta layar penuh (tombol M), kompas, dan petunjuk tujuan.
/// Layout dibaca dari data level (diisi oleh builder). Area yang sudah dijelajahi tampil terang.
/// Arah: Utara = +Z, Timur = +X.
/// </summary>
public class MapSystem : MonoBehaviour
{
    public static MapSystem Instance { get; private set; }
    public static bool FullMapOpen { get { return Instance != null && Instance.fullMap; } }
    public static void CloseFull() { if (Instance != null && Instance.fullMap) Instance.SetFull(false); }

    public string[] layout;
    public float cellSize = 4f;

    private const int Px = 8;                       // piksel per sel pada tekstur peta
    private static readonly string[] Short8 = { "U", "TL", "T", "TG", "S", "BD", "B", "BL" };
    private static readonly string[] Long8 = { "Utara", "Timur Laut", "Timur", "Tenggara", "Selatan", "Barat Daya", "Barat", "Barat Laut" };

    private int rows, cols;
    private Texture2D tex, arrowTex, dotTex;
    private Color32[] pixels;
    private bool[,] explored;
    private int lastCx = -999, lastCy = -999;

    private Transform player, exitT;
    private BossAI boss;
    private Camera cam;
    private readonly List<Pickup> pickups = new List<Pickup>();
    private readonly List<LockedDoor> doors = new List<LockedDoor>();

    private bool fullMap;
    private GUIStyle small, center, title;

    // ------------------------------------------------------------ setup
    private void Start()
    {
        Instance = this;
        if (layout == null || layout.Length == 0) { enabled = false; return; }
        rows = layout.Length;
        cols = layout[0].Length;

        player = FindFirstObjectByType<PlayerController>().transform;
        pickups.AddRange(FindObjectsByType<Pickup>(FindObjectsSortMode.None));
        doors.AddRange(FindObjectsByType<LockedDoor>(FindObjectsSortMode.None));
        boss = FindFirstObjectByType<BossAI>();
        var ex = FindFirstObjectByType<ExitZone>();
        if (ex != null) exitT = ex.transform;

        explored = new bool[cols, rows];
        tex = new Texture2D(cols * Px, rows * Px, TextureFormat.RGBA32, false)
        { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[cols * Px * rows * Px];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++) PaintCell(c, r);
        tex.SetPixels32(pixels);
        tex.Apply();

        arrowTex = MakeArrow();
        dotTex = MakeDot();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (tex) Destroy(tex);
        if (arrowTex) Destroy(arrowTex);
        if (dotTex) Destroy(dotTex);
    }

    private char At(int c, int r) { return (c < 0 || r < 0 || c >= cols || r >= rows) ? '#' : layout[r][c]; }

    private Vector2 W2M(Vector3 w) { return new Vector2(w.x / cellSize + cols / 2f, rows / 2f - w.z / cellSize); }

    private bool IsExplored(Vector2 m)
    {
        int c = (int)m.x, r = (int)m.y;
        return c >= 0 && r >= 0 && c < cols && r < rows && explored[c, r];
    }

    // ------------------------------------------------------ texture paint
    private void PaintCell(int c, int r)
    {
        char ch = layout[r][c];
        bool floor = ch != '#';
        byte a = (byte)(explored[c, r] ? 255 : 70);
        bool alongX = At(c - 1, r) != '#' && At(c + 1, r) != '#';

        for (int py = 0; py < Px; py++)
        {
            for (int px = 0; px < Px; px++)
            {
                Color32 col = new Color32(0, 0, 0, 0);
                if (floor)
                {
                    bool inner = px >= 2 && px <= 5 && py >= 2 && py <= 5;
                    col = new Color32(92, 102, 120, a);
                    switch (ch)
                    {
                        case 'I': if (inner) col = new Color32(205, 210, 218, a); break;
                        case 'O': if (inner) col = new Color32(150, 105, 60, a); break;
                        case 'S': if (px >= 2 && px <= 5 && py >= 1 && py <= 6) col = new Color32(135, 140, 148, a); break;
                        case 't': if (px >= 3 && px <= 4 && py >= 3 && py <= 4) col = new Color32(255, 165, 60, a); break;
                        case 'Z': if (px == py || px == Px - 1 - py) col = new Color32(225, 60, 50, a); break;
                        case 'D':
                            if (alongX ? (px >= 3 && px <= 4) : (py >= 3 && py <= 4)) col = new Color32(250, 205, 70, a);
                            break;
                        case 'X': col = new Color32(40, 200, 225, a); break;
                        case 'F': if (px == 3 || px == 4 || py == 3 || py == 4) col = new Color32(255, 140, 40, a); break;
                        case 'B': col = inner ? new Color32(235, 90, 90, a) : col; break;
                        case 'W': if ((py == 3 || py == 4) && px % 3 != 2) col = new Color32(255, 60, 60, a); break;
                        case 'V': col = inner ? new Color32(80, 225, 120, a) : col; break;
                        case 'L': col = inner ? new Color32(255, 140, 40, a) : new Color32(150, 60, 25, a); break;
                        case 'c': col = inner ? new Color32(255, 150, 50, a) : new Color32(112, 60, 138, a); break;
                        case 'r': col = new Color32(112, 60, 138, a); break;
                        case 'K': case 'k':
                            col = inner ? new Color32(190, 170, 90, a) : new Color32(112, 60, 138, a); break;
                    }
                }
                int x = c * Px + px;
                int y = (rows - 1 - r) * Px + (Px - 1 - py);   // baris 0 (utara) di bagian atas
                pixels[y * cols * Px + x] = col;
            }
        }
    }

    private void RevealAroundPlayer()
    {
        Vector2 m = W2M(player.position);
        int cx = (int)m.x, cy = (int)m.y;
        if (cx == lastCx && cy == lastCy) return;
        lastCx = cx; lastCy = cy;

        bool changed = false;
        for (int dr = -3; dr <= 3; dr++)
        {
            for (int dc = -3; dc <= 3; dc++)
            {
                if (dc * dc + dr * dr > 8) continue;
                int c = cx + dc, r = cy + dr;
                if (c < 0 || r < 0 || c >= cols || r >= rows || explored[c, r]) continue;
                explored[c, r] = true;
                PaintCell(c, r);
                changed = true;
            }
        }
        if (changed) { tex.SetPixels32(pixels); tex.Apply(); }
    }

    private Texture2D MakeArrow()
    {
        var t = new Texture2D(16, 18, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 18; y++)
            for (int x = 0; x < 16; x++)
            {
                float fromTop = 17 - y;                       // 0 di ujung atas
                bool inside = Mathf.Abs(x - 7.5f) <= (fromTop / 17f) * 7.5f;
                t.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
            }
        t.Apply();
        return t;
    }

    private Texture2D MakeDot()
    {
        var t = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(8f - d)));
            }
        t.Apply();
        return t;
    }

    // ------------------------------------------------------------ update
    private void Update()
    {
        if (tex == null || player == null) return;
        RevealAroundPlayer();

        var gm = GameManager.Instance;
        bool playing = gm == null || gm.State == GameState.Playing;
        if (!playing && fullMap) SetFull(false);
        if (playing && !PauseMenu.Paused && Input.GetKeyDown(KeyCode.M)) SetFull(!fullMap);
    }

    private void SetFull(bool v)
    {
        fullMap = v;
        Time.timeScale = v ? 0f : 1f;   // game dijeda saat membaca peta
    }

    // --------------------------------------------------------------- GUI
    private void InitStyles()
    {
        if (small != null) return;
        small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
        center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
        title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
    }

    private void Box(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void Dot(Vector2 c, float size, Color col)
    {
        GUI.color = col;
        GUI.DrawTexture(new Rect(c.x - size / 2f, c.y - size / 2f, size, size), dotTex);
        GUI.color = Color.white;
    }

    private void Diamond(Vector2 c, float size, Color col)
    {
        Matrix4x4 old = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, c);
        GUI.color = col;
        GUI.DrawTexture(new Rect(c.x - size / 2f, c.y - size / 2f, size, size), Texture2D.whiteTexture);
        GUI.matrix = old;
        GUI.color = Color.white;
    }

    private void Arrow(Vector2 c, float angle, float k)
    {
        Matrix4x4 old = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, c);
        GUI.color = new Color(0.3f, 0.9f, 1f);
        GUI.DrawTexture(new Rect(c.x - 8f * k, c.y - 9f * k, 16f * k, 18f * k), arrowTex);
        GUI.matrix = old;
        GUI.color = Color.white;
    }

    private void OnGUI()
    {
        if (tex == null || player == null) return;
        if (Event.current.type != EventType.Repaint) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        InitStyles();

        GUI.depth = fullMap ? -100 : 0;
        DrawCompass();
        DrawObjectiveHint();
        if (fullMap) DrawFull(); else DrawMini();
    }

    /// <summary>Menggambar tekstur peta + ikon. origin = posisi layar titik (0,0) peta.</summary>
    private void DrawContent(Vector2 origin, float scale, bool full)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(origin.x, origin.y, cols * scale, rows * scale), tex);
        float k = Mathf.Clamp(scale / 11f, 1f, 2.4f);

        foreach (var p in pickups)
        {
            if (p == null) continue;
            Vector2 m = W2M(p.transform.position);
            Vector2 s = origin + m * scale;
            switch (p.type)
            {
                case PickupType.Key:
                    Color kc = p.name.Contains("Silver") ? new Color(0.8f, 0.92f, 1f)
                             : (p.name.Contains("Core") ? new Color(1f, 0.55f, 0.15f)
                             : (p.name.Contains("Seal") ? new Color(0.75f, 0.4f, 1f) : new Color(1f, 0.85f, 0.2f)));
                    Diamond(s, 11f * k, kc);
                    break;
                case PickupType.Gem: if (IsExplored(m)) Diamond(s, 7f * k, new Color(0.3f, 0.6f, 1f)); break;
                case PickupType.Potion: if (IsExplored(m)) Dot(s, 8f * k, new Color(1f, 0.25f, 0.3f)); break;
            }
        }

        if (exitT != null)
        {
            Vector2 s = origin + W2M(exitT.position) * scale;
            Diamond(s, 13f * k, new Color(0.3f, 1f, 1f));
        }

        foreach (var e in AlarmSystem.All)
        {
            if (e == null || e.IsDead) continue;
            bool sees = e.SeesPlayerNow;
            Vector3 d = e.transform.position - player.position; d.y = 0f;
            bool show = full ? sees : (sees || d.magnitude <= 22f);
            if (!show) continue;

            Color col = sees ? new Color(1f, 0.15f, 0.15f)
                             : (e.displayName == "Sentry" ? new Color(0.7f, 0.4f, 1f)
                             : (e.displayName == "Warden" ? new Color(1f, 0.2f, 0.9f) : new Color(1f, 0.6f, 0.2f)));
            Vector2 s = origin + W2M(e.transform.position) * scale;
            Dot(s, (sees ? 11f : 8f) * k, col);
        }
    }

    private void DrawMini()
    {
        const float size = 200f, viewCells = 9f;
        var r = new Rect(Screen.width - size - 20f, 20f, size, size);
        Box(new Rect(r.x - 3, r.y - 3, size + 6, size + 6), new Color(0.9f, 0.8f, 0.4f, 0.9f));
        Box(r, new Color(0.02f, 0.03f, 0.05f, 0.9f));

        GUI.BeginGroup(r);
        float scale = size / (2f * viewCells);
        Vector2 ctr = new Vector2(size / 2f, size / 2f);
        Vector2 pm = W2M(player.position);
        float camYaw = cam.transform.eulerAngles.y;

        Matrix4x4 old = GUI.matrix;
        GUIUtility.RotateAroundPivot(-camYaw, ctr);              // atas peta = arah kamera
        DrawContent(ctr - pm * scale, scale, false);
        GUI.matrix = old;

        Arrow(ctr, player.eulerAngles.y - camYaw, 1f);

        for (int i = 0; i < 4; i++)                              // huruf arah di tepi: U T S B
        {
            float a = (i * 90f - camYaw) * Mathf.Deg2Rad;
            Vector2 p = ctr + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (size / 2f - 12f);
            Box(new Rect(p.x - 9, p.y - 9, 18, 18), new Color(0f, 0f, 0f, 0.75f));
            small.normal.textColor = i == 0 ? new Color(1f, 0.4f, 0.4f) : Color.white;
            GUI.Label(new Rect(p.x - 12, p.y - 10, 24, 20), Short8[i * 2], small);
        }
        GUI.EndGroup();

        small.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
        GUI.Label(new Rect(r.x, r.yMax + 2, size, 18), "[M] peta penuh", small);
    }

    private void DrawFull()
    {
        Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.88f));

        float scale = Mathf.Min((Screen.width - 160f) / cols, (Screen.height - 220f) / rows);
        float w = cols * scale, h = rows * scale;
        Vector2 origin = new Vector2((Screen.width - w) / 2f, 75f);

        center.normal.textColor = new Color(1f, 0.85f, 0.4f);
        string lvl = GameManager.Instance != null ? GameManager.Instance.levelName : "";
        GUI.Label(new Rect(0, 18, Screen.width, 34), "PETA  -  " + lvl, title);

        Box(new Rect(origin.x - 4, origin.y - 4, w + 8, h + 8), new Color(0.9f, 0.8f, 0.4f, 0.9f));
        Box(new Rect(origin.x, origin.y, w, h), new Color(0.03f, 0.04f, 0.06f, 1f));
        DrawContent(origin, scale, true);
        Arrow(origin + W2M(player.position) * scale, player.eulerAngles.y, Mathf.Clamp(scale / 14f, 1f, 2f));

        // mawar angin (peta selalu Utara di atas)
        small.fontSize = 16;
        small.normal.textColor = new Color(1f, 0.4f, 0.4f);
        GUI.Label(new Rect(origin.x + w / 2f - 20, origin.y - 28, 40, 22), "U", small);
        small.normal.textColor = Color.white;
        GUI.Label(new Rect(origin.x + w / 2f - 20, origin.y + h + 6, 40, 22), "S", small);
        GUI.Label(new Rect(origin.x - 34, origin.y + h / 2f - 11, 30, 22), "B", small);
        GUI.Label(new Rect(origin.x + w + 4, origin.y + h / 2f - 11, 30, 22), "T", small);
        small.fontSize = 11;

        // legenda
        float ly = origin.y + h + 34f;
        float lx = Screen.width / 2f - 400f;
        LegendDiamond(ref lx, ly, new Color(1f, 0.85f, 0.2f), "Kunci emas");
        LegendDiamond(ref lx, ly, new Color(0.8f, 0.92f, 1f), "Kunci perak");
        LegendDiamond(ref lx, ly, new Color(0.3f, 1f, 1f), "Portal exit");
        LegendDiamond(ref lx, ly, new Color(0.3f, 0.6f, 1f), "Permata");
        LegendDot(ref lx, ly, new Color(1f, 0.25f, 0.3f), "Ramuan");
        LegendDot(ref lx, ly, new Color(1f, 0.15f, 0.15f), "Musuh melihatmu");
        LegendBox(ref lx, ly, new Color(0.88f, 0.24f, 0.2f), "Jebakan duri");
        LegendBox(ref lx, ly, new Color(0.98f, 0.8f, 0.27f), "Gerbang");

        float lx2 = Screen.width / 2f - 480f, ly2 = ly + 22f;
        LegendDiamond(ref lx2, ly2, new Color(1f, 0.55f, 0.15f), "Inti api");
        LegendBox(ref lx2, ly2, new Color(1f, 0.55f, 0.15f), "Semburan api");
        LegendBox(ref lx2, ly2, new Color(1f, 0.24f, 0.24f), "Kawat jebakan");
        LegendBox(ref lx2, ly2, new Color(0.31f, 0.88f, 0.47f), "Katup (E)");
        LegendBox(ref lx2, ly2, new Color(0.6f, 0.25f, 0.1f), "Tungku");
        LegendDiamond(ref lx2, ly2, new Color(0.75f, 0.4f, 1f), "Segel");
        LegendBox(ref lx2, ly2, new Color(0.92f, 0.35f, 0.35f), "Bilah berputar");

        small.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        GUI.Label(new Rect(0, Screen.height - 38, Screen.width, 20),
            "Area redup = belum dijelajahi  |  Panah biru = kamu  |  Tekan M untuk menutup", small);
    }

    private void LegendDiamond(ref float x, float y, Color c, string t) { Diamond(new Vector2(x + 7, y + 10), 10f, c); LegendText(ref x, y, t); }
    private void LegendDot(ref float x, float y, Color c, string t) { Dot(new Vector2(x + 7, y + 10), 11f, c); LegendText(ref x, y, t); }
    private void LegendBox(ref float x, float y, Color c, string t) { Box(new Rect(x + 1, y + 4, 12, 12), c); LegendText(ref x, y, t); }

    private void LegendText(ref float x, float y, string t)
    {
        small.alignment = TextAnchor.MiddleLeft;
        small.normal.textColor = Color.white;
        float w = 18f + t.Length * 6.8f;
        GUI.Label(new Rect(x + 18, y, w, 20), t, small);
        small.alignment = TextAnchor.MiddleCenter;
        x += w + 14f;
    }

    // ------------------------------------------------------------ kompas
    private void DrawCompass()
    {
        const float w = 380f, h = 24f;
        var r = new Rect(Screen.width / 2f - w / 2f, 62f, w, h);
        Box(r, new Color(0f, 0f, 0f, 0.55f));

        GUI.BeginGroup(r);
        float heading = cam.transform.eulerAngles.y;
        for (int a = 0; a < 360; a += 15)
        {
            float diff = Mathf.DeltaAngle(heading, a);
            if (Mathf.Abs(diff) > 90f) continue;
            float x = w / 2f + diff / 90f * (w / 2f);
            if (a % 45 == 0)
            {
                small.normal.textColor = a == 0 ? new Color(1f, 0.4f, 0.4f) : Color.white;
                GUI.Label(new Rect(x - 18, 2, 36, 20), Short8[a / 45], small);
            }
            else Box(new Rect(x - 0.5f, 9, 1, 6), new Color(1f, 1f, 1f, 0.5f));
        }
        Box(new Rect(w / 2f - 1f, 0, 2f, h), new Color(1f, 0.85f, 0.3f, 0.9f));
        GUI.EndGroup();
    }

    private bool FindTarget(out string label, out Vector3 pos)
    {
        label = ""; pos = Vector3.zero;
        var gm = GameManager.Instance;
        if (gm == null) return false;

        float best = float.MaxValue;
        if (!gm.HasKey)
        {
            foreach (var p in pickups)
            {
                if (p == null || p.type != PickupType.Key) continue;
                float d = (p.transform.position - player.position).sqrMagnitude;
                if (d < best) { best = d; pos = p.transform.position; label = p.name.Contains("Silver") ? "Kunci perak" : (p.name.Contains("Gold") ? "Kunci emas" : (p.name.Contains("Core") ? "Inti api" : (p.name.Contains("Seal") ? "Segel" : "Kunci"))); }
            }
            return best < float.MaxValue;
        }

        foreach (var dr in doors)
        {
            if (dr == null || dr.IsOpen) continue;
            float d = (dr.transform.position - player.position).sqrMagnitude;
            if (d < best) { best = d; pos = dr.transform.position; label = "Gerbang"; }
        }
        if (best < float.MaxValue) return true;

        if (gm.BossAlive && boss != null) { pos = boss.transform.position; label = "Warden"; return true; }
        if (exitT != null) { pos = exitT.position; label = "Portal exit"; return true; }
        return false;
    }

    private void DrawObjectiveHint()
    {
        string label; Vector3 pos;
        if (!FindTarget(out label, out pos)) return;

        Vector3 d = pos - player.position; d.y = 0f;
        float deg = (Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 360f) % 360f;
        string dir = Long8[Mathf.RoundToInt(deg / 45f) % 8];

        var r = new Rect(Screen.width / 2f - 210f, 90f, 420f, 22f);
        Box(r, new Color(0f, 0f, 0f, 0.5f));
        center.normal.textColor = new Color(1f, 0.9f, 0.5f);
        GUI.Label(r, label + ": " + d.magnitude.ToString("0") + " m ke arah " + dir, center);
    }
}
