using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Pintasan menu untuk membuka scene game: Tools > Guard Arena > Buka Scene > ...</summary>
public static class SceneShortcuts
{
    [MenuItem("Tools/Guard Arena/Buka Scene/Main Menu", false, 100)] private static void OpenMenu() { Open("MainMenu"); }
    [MenuItem("Tools/Guard Arena/Buka Scene/Level 1 - Dungeon Keep", false, 101)] private static void OpenL1() { Open("Level1"); }
    [MenuItem("Tools/Guard Arena/Buka Scene/Level 2 - Crypt of Echoes", false, 102)] private static void OpenL2() { Open("Level2"); }
    [MenuItem("Tools/Guard Arena/Buka Scene/Level 3 - Ember Foundry", false, 103)] private static void OpenL3() { Open("Level3"); }
    [MenuItem("Tools/Guard Arena/Buka Scene/Level 4 - Obsidian Citadel", false, 104)] private static void OpenL4() { Open("Level4"); }

    private static void Open(string sceneName)
    {
        string path = "Assets/Scenes/" + sceneName + ".unity";
        if (!File.Exists(path))
        {
            EditorUtility.DisplayDialog("Scene belum ada",
                "Scene '" + sceneName + "' belum dibangun.\n\nJalankan Tools > Guard Arena > Build ALL terlebih dahulu.", "OK");
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }
}
