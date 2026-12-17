using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public string levelName = "LEVEL 1 - DUNGEON KEEP";
    public string keyLabel = "KUNCI";
    public string introText = "Temukan KUNCI di ruang harta (timur laut), lalu buka gerbang di selatan.";

    public GameState State { get; private set; } = GameState.Playing;
    public int Keys { get; private set; }
    public int TotalKeys { get; private set; }
    /// <summary>True jika SEMUA kunci level ini sudah terkumpul (gerbang boleh dibuka).</summary>
    public bool HasKey => TotalKeys > 0 && Keys >= TotalKeys;

    private int gems, totalGems, enemiesDefeated, totalEnemies;
    private float elapsed, toastUntil, damageFlash;
    private string toast = "";
    private string nextScene = "";
    private bool hasNext;
    private int levelNumber, deaths;
    private Vector3 safePos;
    private bool hasSafe;
    private float safeTimer, trackTimer, lastDamageTime;
    private CharacterController playerCC;
    private BossAI boss;
    private bool hasBoss, bossDefeated;
    private PlayerController player;
    private Health playerHealth;
    private GUIStyle center, small, title, btn;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        FlameJet.SuppressUntil = 0f;
        TripWire.HintShown = false;
    }

    private void Start()
    {
        foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
        {
            if (p.type == PickupType.Gem) totalGems++;
            if (p.type == PickupType.Key) TotalKeys++;
        }
        boss = FindFirstObjectByType<BossAI>();
        hasBoss = boss != null;
        totalEnemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length - (hasBoss ? 1 : 0);

        player = FindFirstObjectByType<PlayerController>();
        playerHealth = player.GetComponent<Health>();
        playerHealth.OnDeath += () => EndGame(GameState.Lost);
        playerHealth.OnDamaged += _ => { damageFlash = 0.5f; lastDamageTime = Time.time; };
        playerCC = player.GetComponent<CharacterController>();
        safePos = player.transform.position;      // checkpoint awal = titik mulai
        hasSafe = true;
        if (FindFirstObjectByType<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>();

        // level berikutnya: scene "LevelN" -> "LevelN+1" (jika ada di Build Settings)
        var m = Regex.Match(SceneManager.GetActiveScene().name, @"^Level(\d+)$");
        if (m.Success)
        {
            levelNumber = int.Parse(m.Groups[1].Value);
            nextScene = "Level" + (levelNumber + 1);
            hasNext = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + nextScene + ".unity") >= 0;
        }

        Toast(introText, 7f);
    }

    // ---------------------------------------------------------- events
    public void CollectKey(string source = "")
    {
        Keys++;
        string nm = source.Contains("Seal") ? "Segel" : source.Contains("Core") ? "Inti api" : (source.Contains("Silver") ? "Kunci perak" : (source.Contains("Gold") ? "Kunci emas" : "Kunci"));
        if (HasKey) Toast("Semua " + keyLabel.ToLower() + " terkumpul! Menuju gerbang.", 5f);
        else Toast(nm + " didapat! (" + Keys + "/" + TotalKeys + ")", 4f);
    }

    public void CollectGem() { gems++; Toast("Permata " + gems + "/" + totalGems); }
    public void EnemyDefeated() { enemiesDefeated++; }
    public bool BossAlive { get { return hasBoss && !bossDefeated; } }

    public void BossDefeated()
    {
        bossDefeated = true;
        Toast("WARDEN TUMBANG! Portal exit sudah aktif.", 6f);
    }

    public void ReachExit()
    {
        if (!HasKey) return;
        if (BossAlive) { Toast("Portal tersegel! Kalahkan WARDEN dulu.", 3f); return; }
        EndGame(GameState.Won);
    }
    public void Toast(string msg, float seconds = 2.5f) { toast = msg; toastUntil = Time.time + seconds; }

    private void EndGame(GameState result)
    {
        if (State != GameState.Playing) return;
        State = result;
        AudioManager.Play(result == GameState.Won ? Sfx.Win : Sfx.Lose);
        if (result == GameState.Won && levelNumber > 0) SaveData.Complete(levelNumber, Score());
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private bool MenuExists() { return SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/MainMenu.unity") >= 0; }
    private void GoToMenu() { if (MenuExists()) SceneManager.LoadScene("MainMenu"); }

    private int Score()
    {
        int s = gems * 100 + enemiesDefeated * 50 + Mathf.Max(0, 600 - Mathf.RoundToInt(elapsed)) - deaths * 150;
        return Mathf.Max(0, s);
    }

    // ------------------------------------------- checkpoint & respawn
    private bool NoEnemyWithin(float radius)
    {
        float r2 = radius * radius;
        foreach (var e in AlarmSystem.All)
        {
            if (e == null || e.IsDead) continue;
            if ((e.transform.position - player.transform.position).sqrMagnitude < r2) return false;
        }
        return true;
    }

    /// <summary>Checkpoint otomatis: posisi terakhir tempat pemain 4 detik tidak terlihat / tidak diserang / jauh dari musuh.</summary>
    private void TrackSafeSpot()
    {
        trackTimer -= Time.deltaTime;
        if (trackTimer > 0f || playerHealth == null || playerHealth.IsDead) return;
        trackTimer = 0.5f;

        bool calm = AlarmSystem.CountSeeingPlayer() == 0 && Time.time - lastDamageTime > 4f
                    && NoEnemyWithin(12f) && playerCC != null && playerCC.isGrounded;
        safeTimer = calm ? safeTimer + 0.5f : 0f;
        if (safeTimer >= 4f) { safePos = player.transform.position; hasSafe = true; }
    }

    public void Respawn()
    {
        if (State != GameState.Lost || !hasSafe) return;
        deaths++;

        playerCC.enabled = false;
        player.transform.position = safePos + Vector3.up * 0.05f;
        playerCC.enabled = true;

        playerHealth.Revive(0.7f);
        foreach (var e in AlarmSystem.All)
            if (e != null && !e.IsDead) e.ForgetPlayer();

        State = GameState.Playing;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        playerHealth.InvulnUntil = Time.time + 3f;      // kebal 3 detik setelah respawn
        lastDamageTime = Time.time;
        safeTimer = 0f;
        Toast("Dilanjutkan dari checkpoint terakhir. (Skor -150)", 4f);
    }

    private void Update()
    {
        if (State == GameState.Playing) { elapsed += Time.deltaTime; TrackSafeSpot(); }
        damageFlash = Mathf.Max(0f, damageFlash - Time.deltaTime);

        if (State != GameState.Playing && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        if (State == GameState.Won && hasNext && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            SceneManager.LoadScene(nextScene);

        if (State == GameState.Lost && Input.GetKeyDown(KeyCode.C)) Respawn();
        if (State != GameState.Playing && Input.GetKeyDown(KeyCode.T)) GoToMenu();

    }

    // ------------------------------------------------------------- HUD
    private void InitStyles()
    {
        if (center != null) return;
        center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true };
        title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 40, fontStyle = FontStyle.Bold };
        btn = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
    }

    private void Box(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void Bar(Rect r, float pct, Color fill, string label)
    {
        Box(r, new Color(0f, 0f, 0f, 0.65f));
        Box(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(pct), r.height - 4), fill);
        center.normal.textColor = Color.white;
        GUI.Label(r, label, center);
    }

    private void OnGUI()
    {
        if (playerHealth == null) return;
        InitStyles();

        if (damageFlash > 0f) Box(new Rect(0, 0, Screen.width, Screen.height), new Color(1f, 0f, 0f, damageFlash * 0.35f));

        Bar(new Rect(20, 20, 260, 24), playerHealth.Percent, new Color(0.85f, 0.15f, 0.15f),
            "HP " + playerHealth.Current.ToString("0") + " / " + playerHealth.maxHealth.ToString("0"));
        Bar(new Rect(20, 48, 260, 16), player.Stamina / player.maxStamina, new Color(0.9f, 0.75f, 0.15f), "STAMINA");

        small.normal.textColor = Color.white;
        string keyTxt = HasKey ? "<color=#ffd24a>" + keyLabel + " " + Keys + "/" + TotalKeys + "</color>" : keyLabel + " " + Keys + "/" + TotalKeys;
        GUI.Label(new Rect(20, 70, 500, 20), keyTxt + "   Permata " + gems + "/" + totalGems + "   Musuh " + enemiesDefeated + "/" + totalEnemies);
        GUI.Label(new Rect(20, 88, 300, 20), "Waktu " + Mathf.FloorToInt(elapsed / 60f).ToString("00") + ":" + Mathf.FloorToInt(elapsed % 60f).ToString("00") + (deaths > 0 ? "   Gugur " + deaths : ""));

        // judul level + tujuan
        Box(new Rect(Screen.width / 2f - 260, 12, 520, 46), new Color(0f, 0f, 0f, 0.55f));
        center.fontSize = 12; center.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(new Rect(Screen.width / 2f - 260, 12, 520, 20), levelName, center);
        center.normal.textColor = Color.white;
        string goal = HasKey ? (BossAlive ? "Tujuan: kalahkan WARDEN di arena" : "Tujuan: buka gerbang dan masuki portal")
                             : "Tujuan: kumpulkan " + keyLabel.ToLower() + " (" + Keys + "/" + TotalKeys + ")";
        GUI.Label(new Rect(Screen.width / 2f - 260, 32, 520, 22), goal, center);
        center.fontSize = 13;

        // bar HP bos
        if (boss != null && !bossDefeated && boss.Engaged && boss.HealthComp != null)
            Bar(new Rect(Screen.width / 2f - 260, 116, 520, 22), boss.HealthComp.Percent, new Color(0.7f, 0.2f, 0.9f),
                "WARDEN  -  Fase " + boss.Phase + "  -  " + boss.HealthComp.Current.ToString("0") + " HP");

        // status stealth
        int seen = AlarmSystem.CountSeeingPlayer();
        string status = seen > 0 ? "TERDETEKSI!" : (player.IsCrouching ? "Mengendap (sulit terlihat)" : (player.IsNoisy ? "Berisik!" : "Tersembunyi"));
        Color sc = seen > 0 ? new Color(1f, 0.25f, 0.25f) : (player.IsNoisy ? new Color(1f, 0.75f, 0.2f) : new Color(0.5f, 1f, 0.6f));
        Box(new Rect(Screen.width / 2f - 130, Screen.height - 120, 260, 26), new Color(0f, 0f, 0f, 0.55f));
        center.normal.textColor = sc;
        GUI.Label(new Rect(Screen.width / 2f - 130, Screen.height - 120, 260, 26), status, center);

        if (Time.time < toastUntil)
        {
            center.normal.textColor = Color.white;
            Box(new Rect(Screen.width / 2f - 360, Screen.height - 82, 720, 30), new Color(0f, 0f, 0f, 0.6f));
            GUI.Label(new Rect(Screen.width / 2f - 360, Screen.height - 82, 720, 30), toast, center);
        }

        small.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        GUI.Label(new Rect(20, Screen.height - 30, 900, 20),
            "WASD gerak | Shift lari | Space guling | C mengendap | Klik kiri serang | M peta | Esc jeda | F1 BT");

        // layar akhir
        if (State != GameState.Playing)
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
            title.normal.textColor = State == GameState.Won ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.3f, 0.3f);
            string head = State == GameState.Lost ? "KAMU GUGUR" : (hasNext ? "LEVEL SELESAI!" : "TAMAT - SEMUA LEVEL SELESAI!");
            GUI.Label(new Rect(0, Screen.height / 2f - 90, Screen.width, 60), head, title);

            center.fontSize = 18; center.normal.textColor = Color.white;
            if (State == GameState.Won)
                GUI.Label(new Rect(0, Screen.height / 2f - 20, Screen.width, 30),
                    "Skor " + Score() + "   |   Permata " + gems + "/" + totalGems + "   |   Musuh " + enemiesDefeated + "/" + totalEnemies, center);

            float bw = 300f, bh = 40f, bx = Screen.width / 2f - bw / 2f, by = Screen.height / 2f + 30f;
            if (State == GameState.Won && hasNext)
            {
                if (GUI.Button(new Rect(bx, by, bw, bh), "Lanjut ke " + nextScene.Replace("Level", "Level ") + "  [ENTER]", btn))
                    SceneManager.LoadScene(nextScene);
                by += bh + 10f;
            }
            if (State == GameState.Lost && hasSafe)
            {
                if (GUI.Button(new Rect(bx, by, bw, bh), "Lanjut dari checkpoint  [C]", btn)) Respawn();
                by += bh + 10f;
            }
            if (GUI.Button(new Rect(bx, by, bw, bh), "Ulangi level ini  [R]", btn))
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            by += bh + 10f;
            if (MenuExists() && GUI.Button(new Rect(bx, by, bw, bh), "Menu utama  [T]", btn)) GoToMenu();
            center.fontSize = 13;
        }
    }
}
