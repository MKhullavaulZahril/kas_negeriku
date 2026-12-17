using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Membangun level secara otomatis dari layout ASCII (Level1Data / Level2Data).
/// Menu: Tools > Guard Arena > Build Level N
/// Butuh paket "AI Navigation" (Package Manager > Unity Registry).
/// </summary>
public static class GuardArenaBuilder
{
    private const float Cell = 4f;
    private const float WallH = 5f;

    private static LevelDef def;
    private static bool decorOnly;   // true = hanya dekorasi (Main Menu): tanpa LockedDoor / Valve
    private static string[] map;
    private static int rows, cols;
    private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    // ================================================================ menu
    [MenuItem("Tools/Guard Arena/Build ALL (Main Menu + Level 1-4)", false, 0)]
    public static void BuildAll()
    {
        if (!Build(Def1())) return;
        if (!Build(Def2())) return;
        if (!Build(Def3())) return;
        if (!Build(Def4())) return;
        CreateMenuScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        PlayFromMenu.Apply();
        EditorUtility.DisplayDialog("Selesai",
            "Main Menu dan Level 1-4 sudah dibangun dan saling terhubung.\n\nTekan Play: game dimulai dari Main Menu.", "OK");
    }

    [MenuItem("Tools/Guard Arena/Build Main Menu", false, 20)]
    public static void BuildMainMenu()
    {
        CreateMenuScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        PlayFromMenu.Apply();
    }

    [MenuItem("Tools/Guard Arena/Build Level 1", false, 21)]
    public static void BuildLevel1() { Build(Def1()); }

    [MenuItem("Tools/Guard Arena/Build Level 2", false, 22)]
    public static void BuildLevel2() { Build(Def2()); }

    [MenuItem("Tools/Guard Arena/Build Level 3", false, 23)]
    public static void BuildLevel3() { Build(Def3()); }

    [MenuItem("Tools/Guard Arena/Build Level 4", false, 24)]
    public static void BuildLevel4() { Build(Def4()); }

    private static LevelDef Def1()
    {
        return new LevelDef
        {
            number = 1,
            name = "LEVEL 1 - DUNGEON KEEP",
            intro = "Temukan KUNCI di ruang harta (timur laut), lalu buka gerbang di selatan.",
            map = Level1Data.Map,
            enemies = Level1Data.Enemies,
            theme = new LevelTheme
            {
                floorA = new Color(0.24f, 0.23f, 0.26f), floorB = new Color(0.19f, 0.18f, 0.21f),
                wallA = new Color(0.31f, 0.29f, 0.31f), wallB = new Color(0.26f, 0.25f, 0.29f), wallC = new Color(0.34f, 0.31f, 0.29f),
                cap = new Color(0.18f, 0.17f, 0.19f), pillar = new Color(0.52f, 0.49f, 0.46f), carpet = new Color(0.45f, 0.06f, 0.09f),
                torch = new Color(1f, 0.62f, 0.28f), flameEmit = new Color(3f, 1.3f, 0.2f),
                fog = new Color(0.04f, 0.04f, 0.07f), ambient = new Color(0.20f, 0.21f, 0.30f), moon = new Color(0.55f, 0.65f, 1f),
                fogDensity = 0.014f, torchIntensity = 2.2f, moonIntensity = 0.55f
            }
        };
    }

    private static LevelDef Def2()
    {
        return new LevelDef
        {
            number = 2,
            name = "LEVEL 2 - CRYPT OF ECHOES",
            intro = "Cari KUNCI PERAK (barat laut) dan KUNCI EMAS (tenggara), lalu buka gerbang di timur laut. Awas duri & mata pengawas!",
            map = Level2Data.Map,
            enemies = Level2Data.Enemies,
            theme = new LevelTheme
            {
                floorA = new Color(0.19f, 0.23f, 0.25f), floorB = new Color(0.15f, 0.18f, 0.20f),
                wallA = new Color(0.20f, 0.27f, 0.29f), wallB = new Color(0.17f, 0.23f, 0.27f), wallC = new Color(0.24f, 0.28f, 0.27f),
                cap = new Color(0.10f, 0.14f, 0.16f), pillar = new Color(0.46f, 0.52f, 0.52f), carpet = new Color(0.24f, 0.08f, 0.34f),
                torch = new Color(0.35f, 0.95f, 0.72f), flameEmit = new Color(0.4f, 2.6f, 1.6f),
                fog = new Color(0.02f, 0.05f, 0.06f), ambient = new Color(0.10f, 0.17f, 0.21f), moon = new Color(0.5f, 0.85f, 0.95f),
                fogDensity = 0.02f, torchIntensity = 2.6f, moonIntensity = 0.4f
            }
        };
    }

    private static LevelDef Def3()
    {
        return new LevelDef
        {
            number = 3,
            name = "LEVEL 3 - EMBER FOUNDRY",
            intro = "Nyalakan kembali 3 INTI API (barat, timur laut, tenggara), lalu buka gerbang di barat laut. Kawat = mengendap (C), api = putar katup (E)!",
            keyLabel = "INTI API",
            map = Level3Data.Map,
            enemies = Level3Data.Enemies,
            theme = new LevelTheme
            {
                floorA = new Color(0.20f, 0.17f, 0.16f), floorB = new Color(0.16f, 0.13f, 0.13f),
                wallA = new Color(0.27f, 0.17f, 0.14f), wallB = new Color(0.22f, 0.15f, 0.13f), wallC = new Color(0.29f, 0.20f, 0.16f),
                cap = new Color(0.10f, 0.07f, 0.06f), pillar = new Color(0.32f, 0.30f, 0.32f), carpet = new Color(0.34f, 0.11f, 0.05f),
                torch = new Color(1f, 0.45f, 0.15f), flameEmit = new Color(3.5f, 1.1f, 0.1f),
                fog = new Color(0.08f, 0.03f, 0.02f), ambient = new Color(0.20f, 0.12f, 0.10f), moon = new Color(1f, 0.55f, 0.4f),
                fogDensity = 0.018f, torchIntensity = 3f, moonIntensity = 0.3f
            }
        };
    }

    private static LevelDef Def4()
    {
        return new LevelDef
        {
            number = 4,
            name = "LEVEL 4 - OBSIDIAN CITADEL",
            intro = "Pecahkan 3 SEGEL (barat, timur, menara barat laut), buka gerbang di utara, kalahkan WARDEN, lalu masuki portal. Awas bilah berputar & kawat!",
            keyLabel = "SEGEL",
            coreName = "Seal",
            map = Level4Data.Map,
            enemies = Level4Data.Enemies,
            theme = new LevelTheme
            {
                floorA = new Color(0.14f, 0.12f, 0.18f), floorB = new Color(0.11f, 0.09f, 0.15f),
                wallA = new Color(0.16f, 0.13f, 0.22f), wallB = new Color(0.13f, 0.11f, 0.19f), wallC = new Color(0.18f, 0.14f, 0.20f),
                cap = new Color(0.07f, 0.05f, 0.10f), pillar = new Color(0.35f, 0.30f, 0.45f), carpet = new Color(0.30f, 0.08f, 0.35f),
                torch = new Color(0.7f, 0.4f, 1f), flameEmit = new Color(1.6f, 0.6f, 3.2f),
                fog = new Color(0.05f, 0.03f, 0.08f), ambient = new Color(0.14f, 0.10f, 0.22f), moon = new Color(0.65f, 0.5f, 1f),
                fogDensity = 0.02f, torchIntensity = 3f, moonIntensity = 0.35f,
                coreColor = new Color(0.6f, 0.3f, 1f), coreEmit = new Color(1.8f, 0.6f, 3.5f)
            }
        };
    }

    private static string ScenePath { get { return "Assets/Scenes/Level" + def.number + ".unity"; } }
    private static string NavPath { get { return "Assets/Scenes/Level" + def.number + "_NavMesh.asset"; } }

    private static bool Build(LevelDef levelDef)
    {
        def = levelDef;
        map = def.map;
        rows = map.Length;
        cols = map[0].Length;
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Materials");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateMaterials();
        SetupAtmosphere();

        // ---- geometri statis (di-bake ke NavMesh) ----
        var env = new GameObject("Environment");
        BuildTerrain(env.transform);
        BuildStaticProps(env.transform);

        if (!BakeNavMesh(env))
        {
            EditorUtility.DisplayDialog("AI Navigation tidak ditemukan",
                "Install paket 'AI Navigation' lewat Window > Package Manager (Unity Registry), " +
                "lalu jalankan menu Build lagi.", "OK");
            return false;
        }

        // ---- objek dinamis (dibuat SETELAH bake) ----
        var player = BuildPlayer();
        BuildCamera(player.transform);
        BuildEnemies();
        BuildPickups();
        BuildTraps();
        BuildExit();

        var gm = new GameObject("GameManager");
        var gmc = gm.AddComponent<GameManager>();
        gmc.levelName = def.name;
        gmc.introText = def.intro;
        gmc.keyLabel = def.keyLabel;
        gm.AddComponent<BTDebugOverlay>();
        var mapSys = gm.AddComponent<MapSystem>();   // minimap + peta penuh + kompas
        mapSys.layout = def.map;
        mapSys.cellSize = Cell;

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterScenesInBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Level " + def.number + " siap!");
        return true;
    }

    private static void CreateMenuScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cgo = new GameObject("Main Camera");
        cgo.tag = "MainCamera";
        var cam = cgo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
        cgo.AddComponent<AudioListener>();
        new GameObject("MainMenu").AddComponent<MainMenu>();
        BuildMenuBackdrop();
        BuildMenuShowcase(cam);

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        RegisterScenesInBuildSettings();
    }

    private static void RegisterScenesInBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        const string menuPath = "Assets/Scenes/MainMenu.unity";
        if (File.Exists(menuPath)) list.Add(new EditorBuildSettingsScene(menuPath, true));
        for (int n = 1; n <= 9; n++)
        {
            string path = "Assets/Scenes/Level" + n + ".unity";
            if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = list.ToArray(); // MainMenu, Level1, Level2, ... berurutan
    }

    // ================================================================ util
    private static Vector3 CellPos(int c, int r)
    {
        return new Vector3((c - cols / 2f + 0.5f) * Cell, 0f, (rows / 2f - r - 0.5f) * Cell);
    }

    private static char At(int c, int r)
    {
        return (c < 0 || r < 0 || c >= cols || r >= rows) ? '#' : map[r][c];
    }

    private static bool IsFloor(char ch) { return ch != '#'; }

    private static bool NearFloor(int c, int r)
    {
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
                if (IsFloor(At(c + dc, r + dr))) return true;
        return false;
    }

    private static int Hash(int c, int r)
    {
        unchecked { return (c * 73856093 ^ r * 19349663) & 0x7fffffff; }
    }

    private static GameObject Prim(PrimitiveType t, string name, Vector3 worldPos, Vector3 scale, Material m,
                                   Transform parent, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject Child(PrimitiveType t, string name, Transform parent, Vector3 localPos, Vector3 localScale,
                                    Material m, bool collider = false, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject Group(string name, Vector3 pos, Transform parent)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        return g;
    }

    // ========================================================== materials
    private static Material M(string name, Color c, float smooth = 0.15f, Color? emission = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        string assetName = "L" + def.number + "_" + name; // per-level: level lain tidak ikut berubah
        var m = new Material(shader) { name = assetName };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        string path = "Assets/Materials/" + assetName + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        mats[name] = m;
        return m;
    }

    private static void CreateMaterials()
    {
        mats.Clear();
        var t = def.theme;
        M("grout", new Color(0.05f, 0.05f, 0.06f));
        M("floorA", t.floorA, 0.25f);
        M("floorB", t.floorB, 0.25f);
        M("wallA", t.wallA);
        M("wallB", t.wallB);
        M("wallC", t.wallC);
        M("cap", t.cap);
        M("pillar", t.pillar, 0.3f);
        M("carpet", t.carpet, 0.05f);
        M("flame", new Color(1f, 0.5f, 0.1f), 0.1f, t.flameEmit);
        M("stone", new Color(0.42f, 0.40f, 0.40f), 0.2f);
        M("wood", new Color(0.36f, 0.22f, 0.11f));
        M("woodDark", new Color(0.24f, 0.14f, 0.07f));
        M("iron", new Color(0.10f, 0.10f, 0.12f), 0.5f);
        M("steel", new Color(0.65f, 0.67f, 0.72f), 0.6f);
        M("dark", new Color(0.06f, 0.06f, 0.07f));
        M("trap", new Color(0.11f, 0.11f, 0.13f), 0.5f);
        M("warn", new Color(1f, 0.1f, 0.05f), 0.1f, new Color(2.2f, 0.15f, 0.05f));
        M("doorMetal", new Color(0.20f, 0.20f, 0.25f), 0.55f);
        M("char", new Color(0.9f, 0.9f, 0.9f), 0.3f);
        M("gold", new Color(0.95f, 0.75f, 0.2f), 0.6f, new Color(0.7f, 0.45f, 0.05f));
        M("silver", new Color(0.8f, 0.86f, 0.95f), 0.7f, new Color(0.35f, 0.55f, 0.9f));
        M("exitPad", new Color(0.08f, 0.30f, 0.38f), 0.5f, new Color(0f, 0.55f, 0.75f));
        M("portal", new Color(0.3f, 0.9f, 1f), 0.5f, new Color(0f, 2.2f, 3f));
        M("gem", new Color(0.25f, 0.55f, 1f), 0.8f, new Color(0.1f, 0.4f, 1.6f));
        M("potion", new Color(0.9f, 0.1f, 0.15f), 0.8f, new Color(1.5f, 0.1f, 0.15f));
        M("visor", new Color(0.3f, 0.9f, 1f), 0.5f, new Color(0f, 1.5f, 2f));
        M("slash", new Color(1f, 1f, 1f), 0.1f, new Color(2f, 2f, 2f));
        M("core", def.theme.coreColor, 0.7f, def.theme.coreEmit);
        M("fire", new Color(1f, 0.45f, 0.05f), 0.1f, new Color(4f, 1.6f, 0.2f));
        M("safe", new Color(0.2f, 0.9f, 0.4f), 0.2f, new Color(0.2f, 1.6f, 0.5f));
        M("laser", new Color(1f, 0.1f, 0.1f), 0.1f, new Color(3f, 0.2f, 0.2f));
        M("vat", new Color(0.14f, 0.12f, 0.12f), 0.3f);
        M("lava", new Color(1f, 0.4f, 0.05f), 0.1f, new Color(3.2f, 1.1f, 0.1f));
    }

    // ========================================================== atmosphere
    private static void SetupAtmosphere()
    {
        var t = def.theme;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = t.ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = t.fog;
        RenderSettings.fogDensity = t.fogDensity;
        RenderSettings.skybox = null;

        var moon = new GameObject("Moonlight");
        var l = moon.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = t.moon;
        l.intensity = t.moonIntensity;
        l.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
    }

    // ============================================================ terrain
    private static void BuildTerrain(Transform env)
    {
        var floorP = new GameObject("Floor").transform; floorP.SetParent(env, false);
        var wallP = new GameObject("Walls").transform; wallP.SetParent(env, false);

        Prim(PrimitiveType.Cube, "FloorBase", new Vector3(0f, -0.62f, 0f),
             new Vector3(cols * Cell, 1f, rows * Cell), mats["grout"], floorP);

        Material[] walls = { mats["wallA"], mats["wallB"], mats["wallC"] };

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                char ch = map[r][c];
                Vector3 p = CellPos(c, r);

                if (IsFloor(ch))
                {
                    Material m;
                    if (ch == 'r' || ch == 'K' || ch == 'k' || ch == 'c') m = mats["carpet"];
                    else if (ch == 'X') m = mats["exitPad"];
                    else if (ch == 'Z' || ch == 'F') m = mats["trap"];
                    else m = ((c + r) % 2 == 0) ? mats["floorA"] : mats["floorB"];
                    Prim(PrimitiveType.Cube, "Tile_" + c + "_" + r, p + Vector3.down * 0.1f,
                         new Vector3(Cell - 0.08f, 0.2f, Cell - 0.08f), m, floorP);
                }
                else if (NearFloor(c, r))
                {
                    int h = Hash(c, r);
                    float wh = WallH + (h % 3) * 0.3f;
                    Prim(PrimitiveType.Cube, "Wall_" + c + "_" + r, p + Vector3.up * (wh / 2f),
                         new Vector3(Cell, wh, Cell), walls[(h / 3) % 3], wallP);
                    Prim(PrimitiveType.Cube, "Cap", p + Vector3.up * (wh + 0.15f),
                         new Vector3(Cell, 0.3f, Cell), mats["cap"], wallP, false);
                }
            }
        }
    }

    private static void BuildStaticProps(Transform env)
    {
        var props = new GameObject("Props").transform; props.SetParent(env, false);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Vector3 p = CellPos(c, r);
                switch (map[r][c])
                {
                    case 'I': Pillar(p, props); break;
                    case 'O': Crate(p, props, Hash(c, r)); break;
                    case 'S': Sarcophagus(p, props, Hash(c, r)); break;
                    case 't': Brazier(p, props); break;
                    case 'D': Gate(p, props, IsFloor(At(c - 1, r)) && IsFloor(At(c + 1, r))); break;
                    case 'K': Altar(p, props, mats["gold"]); break;
                    case 'k': Altar(p, props, mats["silver"]); break;
                    case 'c': Altar(p, props, mats["core"]); break;
                    case 'L': Vat(p, props); break;
                    case 'B': BladeHub(p, props); break;
                    case 'V': ValveProp(p, props); break;
                }
            }
        }
    }

    private static void Pillar(Vector3 p, Transform parent)
    {
        var g = Group("Pillar", p, parent).transform;
        Child(PrimitiveType.Cube, "Base", g, new Vector3(0, 0.2f, 0), new Vector3(1.8f, 0.4f, 1.8f), mats["pillar"], true);
        Child(PrimitiveType.Cylinder, "Shaft", g, new Vector3(0, 2.6f, 0), new Vector3(1.1f, 2.2f, 1.1f), mats["pillar"], true);
        Child(PrimitiveType.Cube, "Capital", g, new Vector3(0, 5.0f, 0), new Vector3(1.8f, 0.4f, 1.8f), mats["pillar"], true);
    }

    private static void Crate(Vector3 p, Transform parent, int h)
    {
        var g = Group("Crate", p, parent).transform;
        g.rotation = Quaternion.Euler(0f, (h % 40) - 20f, 0f);
        Child(PrimitiveType.Cube, "Box", g, new Vector3(0, 0.8f, 0), Vector3.one * 1.6f, mats["wood"], true);
        Child(PrimitiveType.Cube, "Band", g, new Vector3(0, 0.8f, 0), new Vector3(1.65f, 0.15f, 1.65f), mats["woodDark"], false);
        if (h % 2 == 0)
            Child(PrimitiveType.Cube, "BoxTop", g, new Vector3(0.2f, 2.1f, 0.1f), Vector3.one * 1.0f, mats["woodDark"], true, new Vector3(0, 25f, 0));
    }

    private static void Sarcophagus(Vector3 p, Transform parent, int h)
    {
        var g = Group("Sarcophagus", p, parent).transform;
        g.rotation = Quaternion.Euler(0f, (h % 2) * 90f, 0f);
        Child(PrimitiveType.Cube, "Base", g, new Vector3(0, 0.45f, 0), new Vector3(1.5f, 0.9f, 3.2f), mats["stone"], true);
        Child(PrimitiveType.Cube, "Lid", g, new Vector3(0, 1.0f, 0), new Vector3(1.7f, 0.25f, 3.4f), mats["pillar"], true);
        Child(PrimitiveType.Cube, "Crest", g, new Vector3(0, 1.2f, 0.3f), new Vector3(0.5f, 0.15f, 1.2f), mats["pillar"], false);
    }

    private static void Brazier(Vector3 p, Transform parent)
    {
        var g = Group("Brazier", p, parent).transform;
        Child(PrimitiveType.Cylinder, "Base", g, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.6f, 0.9f), mats["stone"], true);
        Child(PrimitiveType.Cylinder, "Bowl", g, new Vector3(0, 1.25f, 0), new Vector3(1.3f, 0.1f, 1.3f), mats["iron"], false);
        var flame = Child(PrimitiveType.Sphere, "Flame", g, new Vector3(0, 1.65f, 0), Vector3.one * 0.5f, mats["flame"], false);

        var lg = new GameObject("Light");
        lg.transform.SetParent(g, false);
        lg.transform.localPosition = new Vector3(0, 2.2f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = def.theme.torch;
        l.range = 15f;
        l.intensity = def.theme.torchIntensity;
        l.shadows = LightShadows.None;
        lg.AddComponent<TorchFlicker>().flame = flame.transform;
    }

    private static void Gate(Vector3 p, Transform parent, bool passageAlongX)
    {
        var g = Group("Gate", p, parent);
        if (passageAlongX) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // lorong timur-barat -> gerbang diputar

        var bc = g.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 2.4f, 0);
        bc.size = new Vector3(Cell, 4.8f, 1f);

        for (int i = 0; i < 7; i++)
            Child(PrimitiveType.Cube, "Bar", g.transform, new Vector3(-1.8f + i * 0.6f, 2.4f, 0),
                  new Vector3(0.14f, 4.8f, 0.3f), mats["doorMetal"], false);
        Child(PrimitiveType.Cube, "RailLow", g.transform, new Vector3(0, 1.0f, 0), new Vector3(Cell, 0.25f, 0.4f), mats["iron"], false);
        Child(PrimitiveType.Cube, "RailHigh", g.transform, new Vector3(0, 3.8f, 0), new Vector3(Cell, 0.25f, 0.4f), mats["iron"], false);
        Child(PrimitiveType.Cube, "Lock", g.transform, new Vector3(0, 2.4f, 0.25f), new Vector3(0.5f, 0.6f, 0.2f), mats["gold"], false);
        if (!decorOnly) g.AddComponent<LockedDoor>();
    }

    private static void Altar(Vector3 p, Transform parent, Material topMat)
    {
        var g = Group("Altar", p, parent).transform;
        Child(PrimitiveType.Cylinder, "Pedestal", g, new Vector3(0, 0.5f, 0), new Vector3(1.2f, 0.5f, 1.2f), mats["stone"], true);
        Child(PrimitiveType.Cylinder, "Top", g, new Vector3(0, 1.0f, 0), new Vector3(1.5f, 0.06f, 1.5f), topMat, false);
    }

    // ============================================================ navmesh
    private static bool BakeNavMesh(GameObject host)
    {
        // reflection: script tetap compile walau paket AI Navigation belum terpasang
        var type = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (type == null) return false;

        var surface = host.AddComponent(type);
        type.GetMethod("BuildNavMesh").Invoke(surface, null);

        var data = type.GetProperty("navMeshData").GetValue(surface) as UnityEngine.Object;
        if (data != null)
        {
            AssetDatabase.DeleteAsset(NavPath);
            AssetDatabase.CreateAsset(data, NavPath);
            AssetDatabase.SaveAssets();
        }
        return true;
    }

    // ============================================================= player
    private static GameObject BuildPlayer()
    {
        Vector3 start = Vector3.zero;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (map[r][c] == 'P') start = CellPos(c, r);

        var go = new GameObject("Player");
        go.tag = "Player";
        go.transform.position = start + Vector3.up * 1.1f;
        var pc = go.AddComponent<PlayerController>(); // + CharacterController + Health

        var cc = go.GetComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.45f; cc.center = Vector3.zero; cc.stepOffset = 0.3f;

        // model 3D humanoid dibangun LANGSUNG di scene (terlihat di Hierarchy / Scene view, bisa diedit)
        var model = new GameObject("Model");
        model.transform.SetParent(go.transform, false);
        model.transform.localPosition = new Vector3(0f, -1f, 0f);
        var pRig = BakeRig(model.transform, new HumanoidStyle(), mats["char"]);
        var pAnim = go.AddComponent<HumanoidAnimator>();
        pAnim.rig = pRig;
        pAnim.runSpeed = pc.runSpeed;
        go.AddComponent<PlayerVisual>();
        var slash = Child(PrimitiveType.Cube, "Slash", go.transform, new Vector3(0, 0.2f, 1.5f), new Vector3(2.0f, 0.05f, 0.9f), mats["slash"], false);
        slash.SetActive(false);

        var lg = new GameObject("Lantern");
        lg.transform.SetParent(go.transform, false);
        lg.transform.localPosition = new Vector3(0, 1.6f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.75f, 0.85f, 1f);
        l.range = 9f;
        l.intensity = 1.1f;
        l.shadows = LightShadows.None;

        pc.slashVisual = slash;
        return go;
    }

    private static void BuildCamera(Transform target)
    {
        var cgo = new GameObject("Main Camera");
        cgo.tag = "MainCamera";
        var cam = cgo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 200f;
        cam.fieldOfView = 60f;
        cgo.AddComponent<AudioListener>();
        cgo.AddComponent<CameraFollow>().target = target;
        cgo.transform.position = target.position + new Vector3(0, 5f, -7f);
        cgo.transform.LookAt(target.position);
    }

    private static readonly Dictionary<string, Material> charMats = new Dictionary<string, Material>();

    /// <summary>Menyimpan material karakter sebagai aset (dedupe per warna/properti) agar model tersimpan permanen di scene.</summary>
    private static Material SaveCharMat(Material m)
    {
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
        Color e = (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")) ? m.GetColor("_EmissionColor") : Color.black;
        float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : (m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0f);
        float mt = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        string key = ColorUtility.ToHtmlStringRGBA(c) + "|" + ColorUtility.ToHtmlStringRGBA(e) + "|" + sm.ToString("0.00") + "|" + mt.ToString("0.00") + "|" + m.shader.name;

        Material saved;
        if (charMats.TryGetValue(key, out saved) && saved != null) { UnityEngine.Object.DestroyImmediate(m); return saved; }

        uint h = 2166136261u;
        unchecked { foreach (char ch in key) { h ^= ch; h *= 16777619u; } }
        Directory.CreateDirectory("Assets/Materials/Characters");
        string path = "Assets/Materials/Characters/C_" + h.ToString("x8") + ".mat";

        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { UnityEngine.Object.DestroyImmediate(m); charMats[key] = existing; return existing; }

        m.name = "C_" + h.ToString("x8");
        AssetDatabase.CreateAsset(m, path);
        charMats[key] = m;
        return m;
    }

    private static HumanoidRig BakeRig(Transform parent, HumanoidStyle style, Material template)
    {
        HumanoidRig.MaterialPostProcess = SaveCharMat;
        try
        {
            var rig = HumanoidRig.Build(parent, style, template);
            rig.baked = true;
            return rig;
        }
        finally { HumanoidRig.MaterialPostProcess = null; }
    }

    private static Material MenuMat(string name, Color c, float smooth, Color? emission)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        string path = "Assets/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// <summary>Latar Main Menu: seluruh dungeon Level 1 sebagai dekorasi (tanpa NavMesh / musuh / logika game).</summary>
    private static void BuildMenuBackdrop()
    {
        Directory.CreateDirectory("Assets/Materials");
        var d = Def1();
        d.number = 0;                         // awalan material "L0_" agar material Level 1 tidak tertimpa
        def = d;
        map = d.map;
        rows = map.Length;
        cols = map[0].Length;

        CreateMaterials();
        SetupAtmosphere();                    // kabut, cahaya bulan, warna ambient sesuai tema Level 1

        decorOnly = true;
        var env = new GameObject("DungeonBackdrop");
        BuildTerrain(env.transform);
        BuildStaticProps(env.transform);
        decorOnly = false;
    }

    private static void AddShowModel(Transform parent, string name, HumanoidStyle st, Material tpl, Vector3 pos, float yaw, bool casting)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
        var rig = BakeRig(root, st, tpl);
        var anim = root.gameObject.AddComponent<HumanoidAnimator>();
        anim.rig = rig;
        anim.casting = casting;
    }

    /// <summary>Panggung 3D di Main Menu: pahlawan di depan, musuh-musuh berbaris di belakang (animasi napas / merapal).</summary>
    private static void BuildMenuShowcase(Camera cam)
    {
        var tpl = MenuMat("MenuChar", new Color(0.9f, 0.9f, 0.9f), 0.3f, null);
        var floor = MenuMat("MenuFloor", new Color(0.07f, 0.07f, 0.10f), 0.6f, null);
        var ring = MenuMat("MenuRing", new Color(0.3f, 0.9f, 1f), 0.5f, new Color(0f, 1.6f, 2.2f));

        var stage = new GameObject("Showcase").transform;
        Prim(PrimitiveType.Cylinder, "Ring", new Vector3(0f, 0.004f, 0.4f), new Vector3(4.6f, 0.01f, 4.6f), ring, stage, false);

        float atk;
        AddShowModel(stage, "Hero", new HumanoidStyle(), tpl, new Vector3(0f, 0f, 0.4f), 192f, false);
        AddShowModel(stage, "Guard", EnemyVisual.StyleFor("Guard", out atk), tpl, new Vector3(-2.9f, 0f, 2.2f), 188f, false);
        AddShowModel(stage, "Archer", EnemyVisual.StyleFor("Archer", out atk), tpl, new Vector3(2.9f, 0f, 2.0f), 172f, true);
        AddShowModel(stage, "Assassin", EnemyVisual.StyleFor("Assassin", out atk), tpl, new Vector3(1.7f, 0f, -0.9f), 205f, false);
        AddShowModel(stage, "Brute", EnemyVisual.StyleFor("Brute", out atk), tpl, new Vector3(-4.8f, 0f, 4.0f), 186f, false);
        AddShowModel(stage, "Pyromancer", EnemyVisual.StyleFor("Pyromancer", out atk), tpl, new Vector3(4.7f, 0f, 3.8f), 176f, true);
        AddShowModel(stage, "Warden", EnemyVisual.StyleFor("Warden", out atk), tpl, new Vector3(0f, 0f, 6.4f), 180f, false);

        // cahaya
        var key = new GameObject("KeyLight").AddComponent<Light>();
        key.transform.position = new Vector3(-3f, 4.2f, -3.5f);
        key.type = LightType.Point; key.color = new Color(1f, 0.82f, 0.62f); key.range = 18f; key.intensity = 4f;
        var rim = new GameObject("RimLight").AddComponent<Light>();
        rim.transform.position = new Vector3(4.5f, 3.5f, 7f);
        rim.type = LightType.Point; rim.color = new Color(0.45f, 0.8f, 1f); rim.range = 18f; rim.intensity = 5f;

        // kamera menghadap sedikit ke kiri agar panggung tampil di sisi kanan layar (menu ada di kiri)
        cam.transform.position = new Vector3(-3.4f, 1.9f, -8.2f);
        cam.transform.LookAt(new Vector3(0.9f, 1.5f, 2.6f));
        cam.fieldOfView = 42f;
    }

    // ============================================================ enemies
    private static void BuildEnemies()
    {
        var root = new GameObject("Enemies").transform;
        var wpRoot = new GameObject("Waypoints").transform;
        int idx = 0;

        foreach (var s in def.enemies)
        {
            idx++;
            float sy, sxz, radius, hp;
            Color col; string disp; Type aiType;
            PrimitiveType shape = PrimitiveType.Capsule;
            switch (s.type)
            {
                case "Archer": sy = 0.9f; sxz = 0.85f; radius = 0.4f; hp = 60f; col = new Color(0.25f, 0.6f, 0.3f); disp = "Archer"; aiType = typeof(ArcherAI); break;
                case "Brute": sy = 1.5f; sxz = 1.6f; radius = 0.75f; hp = 220f; col = new Color(0.45f, 0.12f, 0.12f); disp = "Brute"; aiType = typeof(BruteAI); break;
                case "Sentry": sy = 1.4f; sxz = 0.9f; radius = 0.45f; hp = 120f; col = new Color(0.35f, 0.25f, 0.5f); disp = "Sentry"; aiType = typeof(SentryAI); shape = PrimitiveType.Cylinder; break;
                case "Warden": sy = 2.2f; sxz = 2.0f; radius = 1.1f; hp = 500f; col = new Color(0.35f, 0.10f, 0.45f); disp = "Warden"; aiType = typeof(BossAI); break;
                case "Pyromancer": sy = 1f; sxz = 0.9f; radius = 0.45f; hp = 70f; col = new Color(0.85f, 0.3f, 0.1f); disp = "Pyromancer"; aiType = typeof(PyromancerAI); break;
                case "Assassin": sy = 0.95f; sxz = 0.8f; radius = 0.4f; hp = 50f; col = new Color(0.30f, 0.10f, 0.40f); disp = "Assassin"; aiType = typeof(AssassinAI); break;
                default: sy = 1f; sxz = 1f; radius = 0.5f; hp = 100f; col = new Color(0.5f, 0.55f, 0.68f); disp = "Guard"; aiType = typeof(GuardAI); break;
            }

            var go = GameObject.CreatePrimitive(shape);
            go.name = s.type + "_" + idx;
            go.transform.SetParent(root, false);
            go.transform.position = CellPos(s.col, s.row) + Vector3.up * sy;
            go.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
            go.transform.localScale = new Vector3(sxz, sy, sxz);
            go.GetComponent<Renderer>().sharedMaterial = mats["char"];

            var ai = (EnemyBase)go.AddComponent(aiType); // + NavMeshAgent + Health
            ai.displayName = disp;
            ai.bodyColor = col;
            go.GetComponent<Health>().maxHealth = hp;

            var agent = go.GetComponent<NavMeshAgent>();
            agent.baseOffset = sy;
            agent.height = 2f * sy;
            agent.radius = radius;
            agent.stoppingDistance = 0.5f;
            agent.acceleration = 14f;
            agent.angularSpeed = 360f;

            if (s.type == "Archer") { ai.sightRange = 18f; ai.patrolSpeed = 1.8f; ai.chaseSpeed = 4f; }
            if (s.type == "Brute") { ai.sightRange = 12f; ai.patrolSpeed = 1.6f; ai.chaseSpeed = 3.4f; ai.hearingRange = 7f; }
            if (s.type == "Sentry") { ai.sightRange = 22f; ai.fieldOfView = 70f; ai.hearingRange = 0f; ai.alarmRadius = 30f; agent.speed = 0f; }
            if (s.type == "Warden") { ai.sightRange = 34f; ai.fieldOfView = 360f; ai.hearingRange = 20f; ai.chaseSpeed = 3.6f; ai.patrolSpeed = 0f; agent.acceleration = 10f; agent.angularSpeed = 240f; }
            if (s.type == "Pyromancer") { ai.sightRange = 18f; ai.patrolSpeed = 1.8f; ai.chaseSpeed = 4f; ai.hearingRange = 8f; }
            if (s.type == "Assassin") { ai.sightRange = 13f; ai.fieldOfView = 120f; ai.hearingRange = 10f; ai.patrolSpeed = 2.4f; ai.chaseSpeed = 5f; ai.lowHealthPercent = 0.25f; }

            // ---- visual: model 3D dibangun langsung di scene ----
            go.GetComponent<Renderer>().enabled = false;               // kapsul induk disembunyikan (collider tetap dipakai)
            if (s.type != "Sentry")
            {
                var ind = Child(PrimitiveType.Sphere, "Indicator", go.transform, new Vector3(0, 1.45f, 0), Vector3.one * 0.35f, mats["char"], false);
                ai.indicator = ind.GetComponent<Renderer>();           // bola status Behaviour Tree di atas kepala
            }
            HumanoidRig.MaterialPostProcess = SaveCharMat;
            try { EnemyVisual.BuildModel(go.transform, ai, mats["char"], true); }
            finally { HumanoidRig.MaterialPostProcess = null; }
            go.AddComponent<EnemyVisual>();

            // ---- waypoint patroli ----
            var wp = new GameObject("Waypoints_" + go.name).transform;
            wp.SetParent(wpRoot, false);
            int n = s.route == null ? 0 : s.route.Length / 2;
            ai.waypoints = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var w = new GameObject("WP_" + (i + 1)).transform;
                w.SetParent(wp, false);
                w.position = CellPos(s.route[i * 2], s.route[i * 2 + 1]);
                ai.waypoints[i] = w;
            }
        }
    }

    // ============================================================ pickups
    private static GameObject MakePickup(string name, Vector3 pos, PickupType type, Transform parent, Color lightColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sc = go.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 1.2f;
        var pk = go.AddComponent<Pickup>();
        pk.type = type;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform, false);
        pk.visual = visual.transform;

        var lg = new GameObject("Glow");
        lg.transform.SetParent(go.transform, false);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = lightColor; l.range = 5f; l.intensity = 1.2f; l.shadows = LightShadows.None;
        return go;
    }

    private static void KeyVisual(Transform v, Material m)
    {
        Child(PrimitiveType.Cube, "Head", v, Vector3.zero, new Vector3(0.45f, 0.45f, 0.12f), m, false);
        Child(PrimitiveType.Cube, "Shaft", v, new Vector3(0, -0.45f, 0), new Vector3(0.1f, 0.6f, 0.1f), m, false);
        Child(PrimitiveType.Cube, "Teeth", v, new Vector3(0.1f, -0.62f, 0), new Vector3(0.2f, 0.1f, 0.1f), m, false);
    }

    private static void BuildPickups()
    {
        var root = new GameObject("Pickups").transform;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Vector3 p = CellPos(c, r);
                switch (map[r][c])
                {
                    case 'K':
                    {
                        var go = MakePickup("KeyGold", p + Vector3.up * 1.9f, PickupType.Key, root, new Color(1f, 0.8f, 0.3f));
                        KeyVisual(go.GetComponent<Pickup>().visual, mats["gold"]);
                        break;
                    }
                    case 'k':
                    {
                        var go = MakePickup("KeySilver", p + Vector3.up * 1.9f, PickupType.Key, root, new Color(0.6f, 0.8f, 1f));
                        KeyVisual(go.GetComponent<Pickup>().visual, mats["silver"]);
                        break;
                    }
                    case 'c':
                    {
                        var go = MakePickup(def.coreName, p + Vector3.up * 1.9f, PickupType.Key, root, def.theme.coreColor);
                        var v = go.GetComponent<Pickup>().visual;
                        Child(PrimitiveType.Sphere, "Orb", v, Vector3.zero, Vector3.one * 0.5f, mats["core"], false);
                        Child(PrimitiveType.Cube, "RingA", v, Vector3.zero, new Vector3(0.95f, 0.05f, 0.05f), mats["gold"], false);
                        Child(PrimitiveType.Cube, "RingB", v, Vector3.zero, new Vector3(0.05f, 0.95f, 0.05f), mats["gold"], false);
                        break;
                    }
                    case 'H':
                    {
                        var go = MakePickup("Potion", p + Vector3.up * 0.9f, PickupType.Potion, root, new Color(1f, 0.2f, 0.25f));
                        var v = go.GetComponent<Pickup>().visual;
                        Child(PrimitiveType.Sphere, "Flask", v, Vector3.zero, Vector3.one * 0.5f, mats["potion"], false);
                        Child(PrimitiveType.Cylinder, "Neck", v, new Vector3(0, 0.32f, 0), new Vector3(0.15f, 0.12f, 0.15f), mats["steel"], false);
                        break;
                    }
                    case 'M':
                    {
                        var go = MakePickup("Gem", p + Vector3.up * 1.0f, PickupType.Gem, root, new Color(0.3f, 0.6f, 1f));
                        var v = go.GetComponent<Pickup>().visual;
                        Child(PrimitiveType.Cube, "Crystal", v, Vector3.zero, Vector3.one * 0.45f, mats["gem"], false, new Vector3(45f, 0f, 45f));
                        break;
                    }
                }
            }
        }
    }

    // ============================================================== traps
    private static void BuildTraps()
    {
        var root = new GameObject("Traps").transform;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                char tc = map[r][c];
                if (tc == 'F') { MakeFlameJet(c, r, root); continue; }
                if (tc == 'W') { MakeTripWire(c, r, root); continue; }
                if (tc == 'B') { MakeBladeArm(c, r, root); continue; }
                if (tc != 'Z') continue;

                var g = Group("SpikeTrap_" + c + "_" + r, CellPos(c, r), root);
                var trap = g.AddComponent<SpikeTrap>();
                trap.phase = ((c / 4 + r / 4) % 4) * 0.85f; // sel berdekatan berdenyut serempak

                var spikes = new GameObject("Spikes").transform;
                spikes.SetParent(g.transform, false);
                spikes.localPosition = new Vector3(0, -1.1f, 0);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        Child(PrimitiveType.Cylinder, "Spike", spikes, new Vector3(i * 1.0f, 0.5f, j * 1.0f),
                              new Vector3(0.14f, 0.5f, 0.14f), mats["steel"], false);

                var warn = Child(PrimitiveType.Cube, "Warn", g.transform, new Vector3(0, 0.02f, 0),
                                 new Vector3(3.5f, 0.03f, 3.5f), mats["warn"], false);
                warn.SetActive(false);
            }
        }
    }

    private static void BladeHub(Vector3 p, Transform parent)
    {
        var g = Group("BladeHub", p, parent).transform;
        Child(PrimitiveType.Cylinder, "Hub", g, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.45f, 0.9f), mats["iron"], true);
    }

    private static void MakeBladeArm(int c, int r, Transform root)
    {
        var g = Group("SpinBlade_" + c + "_" + r, CellPos(c, r) + Vector3.up * 0.8f, root);
        var sb = g.AddComponent<SpinBlade>();
        sb.degPerSec = ((c + r) % 2 == 0) ? 75f : -75f;

        Child(PrimitiveType.Cube, "Arm", g.transform, Vector3.zero, new Vector3(7f, 0.16f, 0.32f), mats["steel"], false);
        Child(PrimitiveType.Cube, "EdgeA", g.transform, new Vector3(3.3f, 0f, 0f), new Vector3(0.5f, 0.3f, 0.5f), mats["warn"], false);
        Child(PrimitiveType.Cube, "EdgeB", g.transform, new Vector3(-3.3f, 0f, 0f), new Vector3(0.5f, 0.3f, 0.5f), mats["warn"], false);
    }

    private static void MakeFlameJet(int c, int r, Transform root)
    {
        var g = Group("FlameJet_" + c + "_" + r, CellPos(c, r), root);
        g.AddComponent<FlameJet>();

        Child(PrimitiveType.Cylinder, "Fire", g.transform, new Vector3(0, 1.5f, 0), new Vector3(2.6f, 1.5f, 2.6f), mats["fire"], false).SetActive(false);
        Child(PrimitiveType.Cube, "Warn", g.transform, new Vector3(0, 0.02f, 0), new Vector3(3.5f, 0.03f, 3.5f), mats["warn"], false).SetActive(false);
        Child(PrimitiveType.Cube, "Safe", g.transform, new Vector3(0, 0.02f, 0), new Vector3(3.5f, 0.03f, 3.5f), mats["safe"], false).SetActive(false);

        var glow = new GameObject("Glow");
        glow.transform.SetParent(g.transform, false);
        glow.transform.localPosition = new Vector3(0, 2f, 0);
        var l = glow.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.1f); l.range = 9f; l.intensity = 3.5f; l.shadows = LightShadows.None;
        l.enabled = false;
    }

    private static void MakeTripWire(int c, int r, Transform root)
    {
        var g = Group("TripWire_" + c + "_" + r, CellPos(c, r), root);
        g.AddComponent<TripWire>();
        Child(PrimitiveType.Cube, "LaserX1", g.transform, new Vector3(0, 0.35f, 0), new Vector3(3.6f, 0.04f, 0.04f), mats["laser"], false);
        Child(PrimitiveType.Cube, "LaserX2", g.transform, new Vector3(0, 0.9f, 0), new Vector3(3.6f, 0.04f, 0.04f), mats["laser"], false);
        Child(PrimitiveType.Cube, "LaserZ", g.transform, new Vector3(0, 0.62f, 0), new Vector3(0.04f, 0.04f, 3.6f), mats["laser"], false);
    }

    private static void Vat(Vector3 p, Transform parent)
    {
        var g = Group("Vat", p, parent).transform;
        Child(PrimitiveType.Cube, "Body", g, new Vector3(0, 0.55f, 0), new Vector3(3.6f, 1.1f, 3.6f), mats["vat"], true);
        Child(PrimitiveType.Cube, "Lava", g, new Vector3(0, 1.12f, 0), new Vector3(3.0f, 0.06f, 3.0f), mats["lava"], false);

        var lg = new GameObject("Light");
        lg.transform.SetParent(g, false);
        lg.transform.localPosition = new Vector3(0, 2f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.1f); l.range = 10f; l.intensity = 2.2f; l.shadows = LightShadows.None;
        lg.AddComponent<TorchFlicker>();
    }

    private static void ValveProp(Vector3 p, Transform parent)
    {
        var g = Group("Valve", p, parent);
        Child(PrimitiveType.Cylinder, "Pedestal", g.transform, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.6f, 0.9f), mats["iron"], true);

        var wheel = new GameObject("Wheel");
        wheel.transform.SetParent(g.transform, false);
        wheel.transform.localPosition = new Vector3(0, 1.35f, 0);
        Child(PrimitiveType.Cylinder, "Rim", wheel.transform, Vector3.zero, new Vector3(1.3f, 0.04f, 1.3f), mats["steel"], false);
        Child(PrimitiveType.Cube, "SpokeA", wheel.transform, new Vector3(0, 0.06f, 0), new Vector3(1.3f, 0.05f, 0.12f), mats["steel"], false);
        Child(PrimitiveType.Cube, "SpokeB", wheel.transform, new Vector3(0, 0.06f, 0), new Vector3(0.12f, 0.05f, 1.3f), mats["steel"], false);
        Child(PrimitiveType.Cube, "Handle", wheel.transform, new Vector3(0.5f, 0.2f, 0), new Vector3(0.12f, 0.3f, 0.12f), mats["gold"], false);

        var lg = new GameObject("Glow");
        lg.transform.SetParent(g.transform, false);
        lg.transform.localPosition = new Vector3(0, 2.2f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.4f, 1f, 0.55f); l.range = 7f; l.intensity = 1.6f; l.shadows = LightShadows.None;

        if (!decorOnly) g.AddComponent<Valve>();
    }

    // ============================================================== exit
    private static void BuildExit()
    {
        Vector3 sum = Vector3.zero; int n = 0;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (map[r][c] == 'X') { sum += CellPos(c, r); n++; }
        if (n == 0) return;
        Vector3 center = sum / n;

        var ex = new GameObject("ExitPortal");
        ex.transform.position = center;
        var bc = ex.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0, 1.5f, 0);
        bc.size = new Vector3(12f, 3f, 5f);
        ex.AddComponent<ExitZone>();

        MakeRing(ex.transform, "OuterRing", 2.4f, 12, 2.6f, 50f);
        MakeRing(ex.transform, "InnerRing", 1.3f, 8, 1.6f, -80f);

        var lg = new GameObject("PortalLight");
        lg.transform.SetParent(ex.transform, false);
        lg.transform.localPosition = new Vector3(0, 2f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.3f, 0.9f, 1f); l.range = 14f; l.intensity = 3f; l.shadows = LightShadows.None;
    }

    private static void MakeRing(Transform parent, string name, float radius, int count, float height, float spin)
    {
        var ring = new GameObject(name);
        ring.transform.SetParent(parent, false);
        ring.AddComponent<Rotator>().degreesPerSecond = new Vector3(0, spin, 0);
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            Child(PrimitiveType.Cube, "Beam", ring.transform,
                  new Vector3(Mathf.Cos(a) * radius, height / 2f + 0.1f, Mathf.Sin(a) * radius),
                  new Vector3(0.18f, height, 0.18f), mats["portal"], false);
        }
    }
}
