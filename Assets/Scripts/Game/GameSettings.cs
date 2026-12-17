using UnityEngine;

/// <summary>Pengaturan pemain yang disimpan di PlayerPrefs (dibaca malas / lazy).</summary>
public static class GameSettings
{
    private static float mouse = -1f;
    private static int diff = -1, showFps = -1, unlockAll = -1;

    /// <summary>Pengali sensitivitas mouse (1.0 = normal).</summary>
    public static float MouseSensitivity
    {
        get { if (mouse < 0f) mouse = PlayerPrefs.GetFloat("mouse", 1f); return mouse; }
        set { mouse = Mathf.Clamp(value, 0.3f, 2.5f); PlayerPrefs.SetFloat("mouse", mouse); }
    }

    /// <summary>0 = Mudah, 1 = Normal, 2 = Sulit.</summary>
    public static int Difficulty
    {
        get { if (diff < 0) diff = PlayerPrefs.GetInt("difficulty", 1); return diff; }
        set { diff = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("difficulty", diff); }
    }

    public static bool ShowFps
    {
        get { if (showFps < 0) showFps = PlayerPrefs.GetInt("showfps", 1); return showFps == 1; }
        set { showFps = value ? 1 : 0; PlayerPrefs.SetInt("showfps", showFps); }
    }

    /// <summary>Membuka semua level (untuk demo / pengujian).</summary>
    public static bool UnlockAll
    {
        get { if (unlockAll < 0) unlockAll = PlayerPrefs.GetInt("unlockall", 0); return unlockAll == 1; }
        set { unlockAll = value ? 1 : 0; PlayerPrefs.SetInt("unlockall", unlockAll); }
    }

    public static float PlayerDamageTaken { get { return Difficulty == 0 ? 0.6f : (Difficulty == 2 ? 1.4f : 1f); } }
    public static float EnemyHealthMultiplier { get { return Difficulty == 0 ? 0.8f : (Difficulty == 2 ? 1.25f : 1f); } }
}

/// <summary>Progres permainan: level yang terbuka & skor terbaik per level.</summary>
public static class SaveData
{
    public static int Unlocked { get { return PlayerPrefs.GetInt("unlocked", 1); } }
    public static int BestScore(int level) { return PlayerPrefs.GetInt("best_" + level, 0); }
    public static bool IsUnlocked(int level) { return level <= Unlocked || GameSettings.UnlockAll; }

    public static void Complete(int level, int score)
    {
        if (score > BestScore(level)) PlayerPrefs.SetInt("best_" + level, score);
        if (level + 1 > Unlocked) PlayerPrefs.SetInt("unlocked", level + 1);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey("unlocked");
        for (int i = 1; i <= 9; i++) PlayerPrefs.DeleteKey("best_" + i);
        PlayerPrefs.Save();
    }
}
