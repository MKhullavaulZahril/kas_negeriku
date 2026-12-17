using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Membuat tombol Play di Unity SELALU memulai dari scene MainMenu
/// (bukan scene yang sedang terbuka), sehingga alur Menu -> Level 1 -> Level 2 selalu benar.
/// Bisa dimatikan lewat menu: Tools > Guard Arena > Mulai Play dari Main Menu.
/// </summary>
[InitializeOnLoad]
public static class PlayFromMenu
{
    private const string Key = "GuardArena_PlayFromMenu";
    private const string MenuPath = "Tools/Guard Arena/Mulai Play dari Main Menu";
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    static PlayFromMenu()
    {
        EditorApplication.delayCall += Apply;
    }

    public static void Apply()
    {
        bool on = EditorPrefs.GetBool(Key, true);
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorSceneManager.playModeStartScene = (on && scene != null) ? scene : null;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        EditorPrefs.SetBool(Key, !EditorPrefs.GetBool(Key, true));
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(Key, true));
        return true;
    }
}
