using UnityEditor;

/// <summary>
/// Saat menekan Play: otomatis pindah ke tab Game (bukan tetap di tab Scene) dan memastikan suara editor tidak dibisukan.
/// </summary>
[InitializeOnLoad]
public static class PlayModeHelper
{
    static PlayModeHelper()
    {
        EditorApplication.playModeStateChanged += OnState;
    }

    private static void OnState(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;

        EditorUtility.audioMasterMute = false;                 // pastikan suara editor tidak dibisukan
        try { EditorApplication.ExecuteMenuItem("Window/General/Game"); }   // buka / fokus tab Game
        catch { /* abaikan jika menu tidak tersedia di versi ini */ }
    }
}
