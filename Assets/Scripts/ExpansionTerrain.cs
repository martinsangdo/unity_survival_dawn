using UnityEngine;
using Terrain = Torchlight.NightData.Terrain;

namespace Torchlight
{
    internal static class ExpansionTerrain
    {
        // Keep both roads, the camp corridor and the outer spawn lanes connected.
        public static int TileId(Terrain terrain, int x, int y, NightPlan plan, int floor)
        {
            int a = Mathf.Abs(x);
            if (a < 6 || a > 16 || Mathf.Abs(y) > 17) return floor;
            bool road = y == plan.upper || y == plan.lower;
            int gate = x < 0 ? plan.upper : plan.lower;
            int dy = y - gate;
            int ridge = a - 10;
            if ((int)terrain >= 6)
            {
                // Each bank has open lanes on both sides. Bends form a single
                // blocked interval per row, or separate posts with open aisles.
                if (road) return floor;
                int d = Mathf.Abs(dy);
                int u = a - 11;
                int v = Mathf.Abs(u);
                int r = d % 10;
                int z = Mathf.Abs(r - 5);
                int bend = Mathf.RoundToInt(3 * Mathf.Sin(.38f * dy));
                bool solid = ((int)terrain - 6) switch
                {
                    0 => a % 3 == 0 && (d + a) % 7 < 5, // Bamboo stands
                    1 => v + z <= 4,
                    2 => Mathf.Abs(u - bend) <= (r < 3 ? 2 : 0),
                    3 => u > bend - 2 && r != 7,
                    4 => u >= z && u <= 4,
                    5 => Mathf.Abs(u + bend) <= 2 && r < 8,
                    6 => r < 2 && a < 15 || a == 14 && r < 6,
                    7 => v <= r / 2 && r < 9,
                    8 => v <= 3 && z <= 3,
                    9 => a % 2 == 0 && (d + a) % 5 < 2,
                    10 => u * u + z * z <= 10 && r != 4,
                    11 => u <= 2 - z && z < 5,
                    12 => r == 1 || r == 7 || v == 4 && r > 1 && r < 6,
                    13 => Mathf.Abs(u - z + 2) <= 1,
                    14 => a % 4 == 0 && (d + a) % 9 < 7,
                    15 => Mathf.Abs(u - r + 5) <= 1,
                    16 => Mathf.Abs(u + z - 2) <= 2 && r != 0,
                    17 => d % 6 == 1 && v <= 4,
                    18 => u * u + z * z <= 17,
                    19 => z < 3 && Mathf.Abs(u + bend) <= 1,
                    20 => Mathf.Abs(u + bend) <= (d % 4 == 0 ? 2 : 1),
                    21 => u * u + z * z <= 21 && r > 2,
                    22 => v <= 2 && d % 7 != 3,
                    23 => (a == 7 || a == 13) && (d + a) % 8 < 5,
                    24 => (v == 2 || v == 5) && r % 3 != 0,
                    25 => v == 4 && r < 6 || v <= 4 && r == 6,
                    26 => v <= 1 && z <= 3 || v <= 3 && r == 3,
                    27 => v + z > 4 && r != 0,
                    28 => v <= 1 + z / 2,
                    29 => v + z <= 5 && r != 5,
                    _ => false
                };
                if (!solid) return floor;
                return ((int)terrain - 6) switch
                {
                    2 or 3 or 5 or 8 or 10 or 15 or 18 or 20 or 21 or 22 or 27 or 28 => 4,
                    _ => 6
                };
            }
            switch (terrain)
            {
                case Terrain.Frozen:
                    // A broad glacial lake and a smaller satellite lake.
                    int ice = Mathf.Abs(dy) - 6;
                    if (ridge * ridge + ice * ice <= 16) return road ? 5 : 4;
                    break;
                case Terrain.Desert:
                    // Staggered sandstone shelves and oasis pools.
                    if (!road && Mathf.Abs(dy) % 9 <= 1 && a <= 12) return 6;
                    if (!road && Mathf.Abs(dy) % 9 == 5 && a >= 13 && a <= 15) return 4;
                    break;
                case Terrain.Volcanic:
                    int bend = Mathf.RoundToInt(3 * Mathf.Sin(.38f * dy));
                    if (Mathf.Abs(ridge - bend) <= 1) return road ? 5 : 4;
                    break;
                case Terrain.Kingdom:
                    // Open courtyards, with doors facing the central avenue.
                    int row = (dy + 32) % 8;
                    if (!road && ((row < 6 && a == 15) ||
                        ((row == 0 || row == 5) && a >= 8) ||
                        (a == 8 && (row == 1 || row == 4)))) return 6;
                    break;
                case Terrain.Darkness:
                    int radius = Mathf.Abs(dy) % 12;
                    int shard = Mathf.Abs(a - (radius < 6 ? 9 : 13));
                    if (!road && shard + Mathf.Abs(radius % 6 - 3) <= 2) return radius < 6 ? 6 : 4;
                    break;
            }
            return floor;
        }

        // Ground, path, liquid, masonry. Each biome uses a single point-filtered atlas.
        static readonly string[][] palettes =
        {
            new[] { "CCE7F3", "91B9D1", "459AC6", "587CA3" },
            new[] { "EAC078", "C99251", "39B6AC", "B76038" },
            new[] { "66515B", "95716B", "FF541B", "442F41" },
            new[] { "909A76", "BEAC88", "446B74", "696378" },
            new[] { "493869", "806396", "251636", "9861CE" },
            new[] { "548954", "C9B46D", "448882", "285540" } /* Bamboo Grove */,
            new[] { "665B92", "9785AD", "58D2ED", "35345E" } /* Crystal Caves */,
            new[] { "8AB1A2", "CBCA9D", "4585AF", "58787A" } /* Mistfall Creek */,
            new[] { "E5CA89", "AE8053", "228F9C", "634532" } /* Pirate Coast */,
            new[] { "879654", "DABB88", "447D86", "936347" } /* Otterbank Bluffs */,
            new[] { "B39057", "E7CB8A", "5D827D", "805342" } /* Prospector Bend */,
            new[] { "6D594D", "B39670", "DE9347", "403939" } /* Lantern Mine */,
            new[] { "596F70", "C18754", "48AA95", "804339" } /* Copperdeep Caverns */,
            new[] { "657C8E", "A6A594", "324F72", "444862" } /* Drowned Quarry */,
            new[] { "666D51", "9E9279", "697C80", "424258" } /* Haunted Cemetery */,
            new[] { "426357", "887790", "75DB90", "393254" } /* Witchlight Bog */,
            new[] { "8A7869", "D2BA8A", "7B464C", "4D3D40" } /* Skullgate Pass */,
            new[] { "717983", "B7B0A0", "476278", "434350" } /* Ironwatch Keep */,
            new[] { "8BA3B1", "C8BD9C", "507393", "5B6473" } /* Howling Ridge */,
            new[] { "92B7AE", "DAD7BF", "507D93", "265868" } /* Frostpine Vale */,
            new[] { "B0D6EC", "F0FAFF", "336F9D", "5D92B7" } /* Shattered Glacier */,
            new[] { "D5A782", "F2DDAC", "759FB2", "9C5D49" } /* Saltwind Canyon */,
            new[] { "DFCE9C", "FCE7C5", "8FBBC0", "C08C5E" } /* Sunbleached Flats */,
            new[] { "CCAB6F", "FFE3A6", "47BCBA", "AC7557" } /* Mirage Basin */,
            new[] { "766271", "C49568", "593D72", "282134" } /* Blackglass Dunes */,
            new[] { "8A5144", "C68560", "FF7C2D", "4A3135" } /* Cinder Gorge */,
            new[] { "746B6B", "B69883", "DD623D", "443842" } /* Ashfall Crater */,
            new[] { "764253", "BA8262", "FFAD32", "3F303C" } /* Emberstone Bridge */,
            new[] { "8D7867", "D1AA73", "6E525B", "504346" } /* Fallen Ramparts */,
            new[] { "616784", "A8A3BC", "574873", "3B354E" } /* Hollow Cathedral */,
            new[] { "6C7771", "D9BA80", "743E65", "55455B" } /* Crownless Court */,
            new[] { "7B675F", "C4A562", "474952", "40343A" } /* Tomb of Kings */,
            new[] { "819EC5", "D8C9AB", "463F74", "66588D" } /* Floating Islands */,
            new[] { "373956", "676997", "171A38", "574AA4" } /* Moonless Abyss */,
            new[] { "5E4974", "C99271", "2D264B", "964C69" } /* The Last Lantern */
        };
        // Seven-pixel landmarks on scattered ground tiles, one per new map.
        static readonly string[] motifs =
        {
            "..#.#...##.#....#.##...#.#...##.#....#.##...#.#..",
            "...#.....###....#.#...##.##..#...#...#.#.....#...",
            "..#.#....#.#....#.#....#.#...#.#.#.#.....#..###..",
            "...#.....###.....#....#####....#...#..#..#.#####.",
            ".#...#....#...#.....#..###...#####..#####........",
            "..####..#..#.##..#.....#.....#.....#.............",
            "..###....#.#...#####..#.#.#..#.#.#..#####....#...",
            "..###...#...#..#.#.#..#...#...###.....#....#####.",
            ".#####..#...#..#####.........##..###..##.........",
            "...#.....###.....#.....###...#...#..#...#.#######",
            "...#.....#......#.#...#.#.#..#...#...###.........",
            "..###...#####.##.#.####.#.##.##.##...###....#.#..",
            "#..#..########.#...#..#.#.#..#...#..##.##.###.###",
            "....##.......#######.........####.......#....##..",
            "...#.....###.....#....#####...###..#######...#...",
            "....#.....#.....#......###.....#.....#.....#.....",
            "#.....#.#...#..#...#...#.#....#.#.....#......#...",
            "...#....#...#...###..#.#.#.#..###...#...#....#...",
            "...#.....###..........##..###..##...##..###..##..",
            ".....#.....##..#..##..##.##..####....##......#...",
            "..#.......#....#.#.....#..#....#....#...#...###..",
            "..#..#.....#...#........#...........##.##.#..#..#",
            "#.....########..###...#...#.#.....##.....##.....#",
            "#.#....###...#..#..##.##..#..#..##.##.###.#######",
            "...#.....#.#...#...#..#.#.#..#####..#.#.#..#####.",
            "#..#..###.#.###.###.#.#...#..#####.........#####.",
            "..###...#...#..#####..##.##..#.#.#...#.#....###..",
            "..##....#..##.#.....########.#..#....##......#...",
            "..###...#.....#......#.......#....#..####........",
            "...#....#.#.#...###..##.#.##..###...#.#.#....#..."
        };
        static readonly Sprite[][] sheets = new Sprite[palettes.Length][];
        public static Sprite[] Tiles(Terrain terrain)
        {
            int index = (int)terrain - 1;
            if (sheets[index] != null && sheets[index][0]) return sheets[index];
            var colors = new Color[4];
            for (int i = 0; i < 4; i++) ColorUtility.TryParseHtmlString("#" + palettes[index][i], out colors[i]);
            var atlas = new Texture2D(112, 16, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var sprites = sheets[index] = new Sprite[7];
            for (int id = 0; id < sprites.Length; id++)
            {
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int noise = (x * 37 + y * 71 + x * y * 3 + id * 17) % 101;
                    Color c = colors[0];
                    float shade = noise < 8 ? .94f : 1;
                    if (id == 1 && y == 7 && x >= 6 && x <= 9) shade = 1.13f;
                    if (id == 1 && index >= 5 && x >= 4 && x < 11 && y >= 4 && y < 11)
                    {
                        bool mark = motifs[index - 5][(10 - y) * 7 + x - 4] == '#';
                        shade = mark ? .75f : 1;
                    }
                    if (id == 2 || id == 3)
                    {
                        int across = id == 2 ? x : y;
                        if (across >= 2 && across <= 13) c = colors[1];
                    }
                    if (id == 4)
                    {
                        c = colors[2];
                        int wave = (y + (x / 4 % 2)) % 8;
                        shade = wave == 0 ? .84f : wave == 1 && x % 8 < 5 ? 1.27f : 1;
                        if (terrain == Terrain.Volcanic && wave == 1) c = new Color(1, .76f, .21f);
                    }
                    if (id == 5 || id == 6)
                    {
                        c = id == 5 ? colors[1] : colors[3];
                        int seam = (x + y / 8 * 8) % (id == 5 ? 4 : 16);
                        shade = seam == 0 || y % 8 == 0 ? .65f : y % 8 == 7 ? 1.22f : 1;
                        if (id == 5 && (y == 1 || y == 14)) shade = 1.35f;
                        if (terrain == Terrain.Darkness && id == 6)
                        {
                            int d = Mathf.Abs(x - 8) * 2 + Mathf.Abs(y - 8);
                            shade = d < 8 ? (x < 8 ? 1.65f : 1.1f) : .55f;
                        }
                    }
                    atlas.SetPixel(id * 16 + x, y, new Color(c.r * shade, c.g * shade, c.b * shade));
                }
            }
            atlas.Apply(false, true);
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Sprite.Create(atlas, new Rect(i * 16, 0, 16, 16), Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
            return sprites;
        }
    }
}
