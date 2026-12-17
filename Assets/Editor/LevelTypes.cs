using UnityEngine;

/// <summary>Satu spawn musuh. route = pasangan (col,row) waypoint; yaw = arah hadap awal (derajat, 0 = utara/+Z).</summary>
public struct EnemySpawn
{
    public string type;
    public int col, row;
    public int[] route;
    public float yaw;
}

/// <summary>Warna & suasana level.</summary>
public class LevelTheme
{
    public Color floorA, floorB, wallA, wallB, wallC, cap, pillar, carpet;
    public Color torch, flameEmit, fog, ambient, moon;
    public float fogDensity = 0.015f, torchIntensity = 2.2f, moonIntensity = 0.5f;
    public Color coreColor = new Color(1f, 0.5f, 0.1f), coreEmit = new Color(3f, 1.2f, 0.1f);
}

public class LevelDef
{
    public int number;
    public string name;
    public string intro;
    public string keyLabel = "KUNCI";
    public string coreName = "Core";
    public string[] map;
    public EnemySpawn[] enemies;
    public LevelTheme theme;
}
