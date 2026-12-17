using System.Collections.Generic;
using UnityEngine;

/// <summary>Komunikasi antar-NPC: satu NPC berteriak, NPC lain di sekitarnya ikut waspada.</summary>
public static class AlarmSystem
{
    private static readonly List<EnemyBase> enemies = new List<EnemyBase>();
    public static IReadOnlyList<EnemyBase> All => enemies;

    public static void Register(EnemyBase e) { if (!enemies.Contains(e)) enemies.Add(e); }
    public static void Unregister(EnemyBase e) { enemies.Remove(e); }

    public static void Raise(EnemyBase source, Vector3 playerPos, float radius)
    {
        AudioManager.Play(Sfx.Alarm, source.transform.position, 1f, 0.02f);
        foreach (var e in enemies)
        {
            if (e == null || e == source || e.IsDead) continue;
            if (Vector3.Distance(e.transform.position, source.transform.position) <= radius)
                e.Alert(playerPos);
        }
    }

    /// <summary>Alarm dari benda (mis. kawat jebakan): semua NPC dekat 'origin' menuju 'point'.</summary>
    public static void RaiseAt(Vector3 point, Vector3 origin, float radius)
    {
        AudioManager.Play(Sfx.Alarm, origin, 1f, 0.02f);
        foreach (var e in enemies)
        {
            if (e == null || e.IsDead) continue;
            if (Vector3.Distance(e.transform.position, origin) <= radius) e.Alert(point);
        }
    }

    public static int CountSeeingPlayer()
    {
        int n = 0;
        foreach (var e in enemies) if (e != null && !e.IsDead && e.SeesPlayerNow) n++;
        return n;
    }
}
