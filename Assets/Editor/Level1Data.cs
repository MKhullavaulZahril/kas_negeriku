// AUTO-GENERATED level layout. Legend:
// # wall  . floor  r carpet  P player  K key altar  H potion  M gem
// I pillar  O crate  t brazier  D locked gate  X exit pad

public static class Level1Data
{
    public static readonly string[] Map = new string[]
    {
        "########################################",
        "########################################",
        "############t..............t###t......t#",
        "############H..I..I...I..I......IrrrrI.#",
        "############.....................rrrr..#",
        "############t.O............t###..rrKr.M#",
        "###################..##########..rrrr..#",
        "###################..##########..rrrr..#",
        "##t......M#########..##########.IrrrrI.#",
        "##........####O..........O#####t......t#",
        "##..I..I..####............########..####",
        "##...............I....I...########..####",
        "##..I..I..................########..####",
        "##........####............###t.......t##",
        "##.H.....t####...I.tt.I...###.OO......##",
        "#####..#######............###.........##",
        "#####..#######..................I..I..##",
        "#####..#######...I....I..............H##",
        "##........####............###.........##",
        "##.t....t................O###...I..I..##",
        "##..............O.......O.###.M.....OO##",
        "##........##########DD#######t.......t##",
        "##...P....######t........t##############",
        "##.OO....O######...XXXX...##############",
        "##.......M######t..XXXX..t##############",
        "########################################",
    };

    public static readonly EnemySpawn[] Enemies = new EnemySpawn[]
    {
        new EnemySpawn { type = "Guard", col = 5, row = 11, route = new[] { 3,9,8,9,8,13,3,13 } },
        new EnemySpawn { type = "Guard", col = 15, row = 10, route = new[] { 15,10,24,10,24,18,15,18 } },
        new EnemySpawn { type = "Guard", col = 31, row = 17, route = new[] { 30,16,36,14,36,18,31,20 } },
        new EnemySpawn { type = "Archer", col = 13, row = 4, route = new[] { 13,4,19,4 } },
        new EnemySpawn { type = "Archer", col = 26, row = 4, route = new[] { 26,4,21,4 } },
        new EnemySpawn { type = "Brute", col = 34, row = 6, route = new[] { 33,4,36,4,36,7,33,7 } },
    };
}
