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
            new[] { "493869", "806396", "251636", "9861CE" }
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
