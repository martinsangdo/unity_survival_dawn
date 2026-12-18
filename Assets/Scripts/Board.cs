using UnityEngine;
namespace Torchlight
{
    using UnityEngine.Tilemaps;
    public class Board
    {
        public Tilemap ground, blocks;
        readonly Tile[] tiles = new Tile[7];
        readonly bool[] wall = new bool[1600];
        readonly int[] queue = new int[1600], parent = new int[1600];
        static readonly int[] offsets = { 1, -1, 40, -40 };
        readonly ulong[] blockedRows = new ulong[40];
        int size;
        int upperRoad, lowerRoad;
        public int CrossingRow(bool upper) => upper ? upperRoad : lowerRoad;

        public Board()
        {
            var grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap Layer(string name)
            {
                var obj = new GameObject(name);
                obj.transform.SetParent(grid.transform, false);
                var map = obj.AddComponent<Tilemap>();
                obj.AddComponent<TilemapRenderer>().sortingLayerName = "Ground";
                return map;
            }
            ground = Layer("Ground_Tilemap"); blocks = Layer("Colliders_Tilemap");
            blocks.gameObject.AddComponent<TilemapCollider2D>();
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i] = ScriptableObject.CreateInstance<Tile>();
                t.sprite = Art.Get("tile" + i); t.flags = TileFlags.None;
                t.colliderType = Tile.ColliderType.Grid;
            }
        }
        public void Generate(NightData.Night n, NightPlan plan)
        {
            size = n.size;
            upperRoad = plan.upper;
            lowerRoad = plan.lower;
            float westPhase = Random.Range(0f, 6.28f), eastPhase = Random.Range(0f, 6.28f);
            int westHeight = Random.Range(10, 16), eastHeight = Random.Range(10, 16);
            bool westUpper = Random.value < .5f;
            System.Array.Clear(blockedRows, 0, blockedRows.Length);
            int northTrail = Random.Range(-4, 5), southTrail = Random.Range(-4, 5);
            ground.ClearAllTiles(); blocks.ClearAllTiles();
            var art = n.terrain == NightData.Terrain.Original ? null : ExpansionTerrain.Tiles(n.terrain);
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].sprite = art == null ? Art.Get("tile" + i) : art[i];
                tiles[i].color = art == null && i < 2 && n.visibility < 1 ? new Color(.65f, .8f, .92f) : Color.white;
            }
            for (int j = 0; j < size; j++)
            {
                int y = j - size / 2;
                var west = TerrainRow(y, CrossingRow(westUpper), westPhase, westHeight, n);
                var east = TerrainRow(y, CrossingRow(!westUpper), eastPhase, eastHeight, n);
                for (int i = 0; i < size; i++)
                {
                    int x = i - size / 2;
                    bool gap = y == upperRoad || y == lowerRoad;
                    // The trail turns along the two cross roads and passes through camp.
                    int trail = y > upperRoad ? northTrail : y < lowerRoad ? southTrail : 0;
                    var band = x < 0 ? west : east;
                    int distance = Mathf.Abs(Mathf.Abs(x) - band.center);
                    bool barrier = distance <= band.width && distance > band.island;
                    int id = gap ? 3 : x == trail ? 2 : (Random.Range(0, 10) < 8 ? 0 : 1);
                    if (n.river && barrier) id = gap ? 5 : 4;
                    if (art == null && n.cliffs && barrier && !gap) id = 6;
                    // Leave the central trail, both cross roads and the perimeter open.
                    // Offset the two banks so each approach has its own cover.
                    if (art != null) id = ExpansionTerrain.TileId(n.terrain, x, y, plan, id);
                    else if (!n.river && !n.cliffs && !gap && Mathf.Abs(x) >= 6 && Mathf.Abs(x) <= 13)
                    {
                        int gate = x < 0 ? upperRoad : lowerRoad;
                        int offset = Mathf.Abs(x) - 9;
                        if (n.visibility < 1)
                        {
                            int dy = (Mathf.Abs(y - gate) % 10) - 5;
                            if (offset * offset + dy * dy <= 10) id = 4;
                        }
                        else if (n.towers)
                        {
                            if (Mathf.Abs(y) <= 13 && (Mathf.Abs(offset) <= 1 ||
                                (Mathf.Abs(y) == 13 && offset > 0))) id = 6;
                        }
                        else if (plan != NightPlan.For(1))
                        {
                            int dy = y + gate;
                            if (offset * offset + dy * dy <= 8) id = 6;
                        }
                    }
                    bool solid = wall[i + j * 40] = id == 4 || id == 6;
                    if (solid) blockedRows[j] |= 1UL << i;
                    var map = solid ? blocks : ground;
                    var cell = new Vector3Int(x, y, 0);
                    map.SetTile(cell, tiles[id]);
                    map.SetTransformMatrix(cell, Matrix4x4.Translate(new Vector3(-.5f, -.5f)) * Matrix4x4.Scale(Vector3.one * 1.001f));
                }
            }
        }

        // Distances are measured outward from camp on each bank. Negative widths
        // disable a band or its island. Keep the inner four tiles clear for camp.
        static (int center, int width, int island) TerrainRow(int y, int crossing, float phase, int height, NightData.Night n)
        {
            if (n.river)
            {
                // Widen around one crossing, splitting the river into two channels.
                int d = Mathf.Abs(y - crossing);
                int bend = Mathf.RoundToInt(2 * Mathf.Sin(y * .33f + phase));
                int center = 9 + Mathf.Clamp(bend, -Mathf.Max(0, d - 3), Mathf.Max(0, d - 3));
                return (center, Mathf.Max(1, 4 - d), d <= 2 ? 2 - d : -1);
            }
            if (n.cliffs && Mathf.Abs(y) < height)
            {
                int ridge = 9 + Mathf.RoundToInt(2 * Mathf.Sin(y * .41f + phase));
                int width = Mathf.RoundToInt(1 + Mathf.Cos(y * 1.15f + phase));
                return (ridge, Mathf.Min(width, height - 1 - Mathf.Abs(y)), -1);
            }
            return (0, -1, -1);
        }

        int Index(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt(p.x) + size / 2, 0, size - 1) + 40 * Mathf.Clamp(Mathf.RoundToInt(p.y) + size / 2, 0, size - 1);
        Vector2 Pos(int i) => new Vector2(i % 40 - size / 2, i / 40 - size / 2);
        internal bool Meadow(Vector2 p)
        {
            var tile = ground.GetTile(new Vector3Int((int)p.x, (int)p.y, 0));
            return tile == tiles[0] || tile == tiles[1];
        }

        public bool Open(Vector2 p) => !wall[Index(p)] && (Pos(Index(p)) - p).sqrMagnitude <= .501f;
        // A clear bounding rectangle guarantees a straight walk, even for
        // fractional positions. Otherwise route through adjacent open cells.
        bool Clear(int a, int b)
        {
            int left = Mathf.Min(a % 40, b % 40), right = Mathf.Max(a % 40, b % 40);
            ulong mask = ((1UL << (right - left + 1)) - 1) << left;
            int last = Mathf.Max(a / 40, b / 40);
            for (int row = Mathf.Min(a / 40, b / 40); row <= last; row++)
                if ((blockedRows[row] & mask) != 0) return false;
            return true;
        }

        public Vector2 Step(Vector2 from, Vector2 to)
        {
            int a = Index(from), b = Index(to);
            if (a == b || Clear(a, b)) return to;
            System.Array.Fill(parent, -1);
            parent[a] = a; queue[0] = a;
            int end = 1;
            for (int j = 0; j < end; j++)
            {
                int current = queue[j];
                foreach (int delta in offsets)
                {
                    int k = current + delta;
                    if (k < 0 || k >= size * 40 || k % 40 >= size || Mathf.Abs(k % 40 - current % 40) > 1 || wall[k] || parent[k] != -1) continue;
                    parent[k] = current; queue[end++] = k;
                    if (k != b) continue;
                    while (parent[k] != a) k = parent[k];
                    return Pos(k);
                }
            }
            return from;
        }
    }
}
