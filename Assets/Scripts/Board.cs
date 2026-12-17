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
        int size;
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
        public void Generate(NightData.Night n)
        {
            size = n.size;
            ground.ClearAllTiles(); blocks.ClearAllTiles();
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].color = i < 2 && n.visibility < 1 ? new Color(.65f, .8f, .92f) : Color.white;
            for (int j = 0; j < size; j++) for (int i = 0; i < size; i++)
                {
                    int x = i - size / 2, y = j - size / 2;
                    bool gap = Mathf.Abs(y) == 3;
                    int id = gap ? 3 : x == 0 ? 2 : (Random.Range(0, 10) < 8 ? 0 : 1);
                    if (n.river && Mathf.Abs(x) == 6) id = gap ? 5 : 4;
                    if (n.cliffs && Mathf.Abs(x) == 5 && Mathf.Abs(y) < 13 && !gap) id = 6;
                    bool solid = wall[i + j * 40] = id == 4 || id == 6;
                    var map = solid ? blocks : ground;
                    var cell = new Vector3Int(x, y, 0);
                    map.SetTile(cell, tiles[id]);
                    map.SetTransformMatrix(cell, Matrix4x4.Translate(new Vector3(-.5f, -.5f)) * Matrix4x4.Scale(Vector3.one * 1.001f));
                }
        }
        int Index(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt(p.x) + size / 2, 0, size - 1) + 40 * Mathf.Clamp(Mathf.RoundToInt(p.y) + size / 2, 0, size - 1);
        Vector2 Pos(int i) => new Vector2(i % 40 - size / 2, i / 40 - size / 2);
        public bool Open(Vector2 p) => !wall[Index(p)] && (Pos(Index(p)) - p).sqrMagnitude <= .501f;
        // Only search when a solid column separates the unit and destination.
        public Vector2 Step(Vector2 from, Vector2 to)
        {
            int a = Index(from), b = Index(to);
            if (a == b) return to;
            for (int x = Mathf.Min(a % 40, b % 40); x <= Mathf.Max(a % 40, b % 40); x++)
            {
                if (!wall[x + size / 2 * 40]) continue;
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
            return to;
        }
    }
}
