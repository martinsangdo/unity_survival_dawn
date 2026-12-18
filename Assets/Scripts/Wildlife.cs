using UnityEngine;

namespace Torchlight
{
    // Pure scenery. Each animal stays on its own pair of adjacent meadow tiles.
    sealed class Wildlife
    {
        sealed class Animal
        {
            public SpriteRenderer view;
            public Vector2 from, to;
            public float clock;
            public bool bird;
        }

        readonly Animal[] animals = new Animal[5];
        readonly System.Random random = new();
        readonly Sprite[] poses = BuildPoses();

        public Wildlife(Transform parent)
        {
            var root = new GameObject("Wildlife").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < animals.Length; i++)
            {
                var view = new GameObject("Critter").AddComponent<SpriteRenderer>();
                view.transform.SetParent(root, false);
                view.sortingLayerName = "Ground";
                view.sortingOrder = 1;
                animals[i] = new Animal { view = view };
            }
        }

        public void Scatter(int radius, System.Predicate<Vector2> clear)
        {
            bool birdFirst = random.Next(2) == 0;
            for (int i = 0; i < animals.Length; i++)
            {
                var a = animals[i];
                a.view.enabled = false;
                a.bird = (i % 2 == 0) == birdFirst;
                // Try the firelight first for the opening pair, then widen the search.
                for (int attempt = 0; attempt < 256; attempt++)
                {
                    bool near = i < 2 && attempt < 192;
                    int edge = near ? 5 : radius;
                    var p = new Vector2(random.Next(-edge, edge + 1), random.Next(-edge, edge + 1));
                    var q = p + (p.x > 0 ? Vector2.left : Vector2.right);
                    if (p.x == 0 || (near && p.sqrMagnitude > 25) ||
                        q.sqrMagnitude < (i < 2 ? 9 : 36) || !clear(p) || !clear(q)) continue;
                    if (!Spaced(p, i) || !Spaced(q, i)) continue;
                    a.from = p;
                    a.to = q;
                    a.clock = -(float)random.NextDouble() * 1.6f;
                    a.view.enabled = true;
                    break;
                }
            }
            Tick(0);
        }

        bool Spaced(Vector2 p, int count)
        {
            for (int j = 0; j < count; j++)
            {
                var other = animals[j];
                if (other.view.enabled && ((p - other.from).sqrMagnitude < 9 ||
                    (p - other.to).sqrMagnitude < 9)) return false;
            }
            return true;
        }

        public void Tick(float dt)
        {
            foreach (var a in animals)
            {
                if (!a.view.enabled) continue;
                a.clock += dt;
                float duration = a.bird ? .85f : .5f;
                if (a.clock >= duration)
                {
                    (a.from, a.to) = (a.to, a.from);
                    a.clock = -1.4f - (float)random.NextDouble() * 3;
                }
                float t = Mathf.Clamp01(a.clock / duration);
                float lift = 4 * t * (1 - t) * (a.bird ? .65f : .32f);
                a.view.transform.position = Vector2.Lerp(a.from, a.to, t) + Vector2.up * lift;
                a.view.flipX = a.to.x < a.from.x;
                bool extended = t > 0 && (!a.bird || (int)(t * 8) % 2 == 0);
                a.view.sprite = poses[(a.bird ? 2 : 0) + (extended ? 1 : 0)];
            }
        }

        static Sprite[] BuildPoses()
        {
            var sheet = new Texture2D(64, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            sheet.SetPixels32(new Color32[64 * 16]);
            var frames = new Sprite[4];
            Color32 ink = new(48, 39, 51, 255), cream = new(255, 234, 192, 255);
            Color32 fur = new(196, 148, 107, 255), blue = new(94, 160, 175, 255);
            Color32 gold = new(245, 166, 80, 255), shade = new(58, 84, 111, 255);
            void Draw(int index, params string[] rows)
            {
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        char c = rows[y][x];
                        if (c == '.') continue;
                        sheet.SetPixel(index * 16 + x, 2 + rows.Length - y, c switch
                        {
                            'w' => cream, 'f' => fur, 'b' => blue, 'g' => gold, 's' => shade, _ => ink
                        });
                    }
                frames[index] = Sprite.Create(sheet, new Rect(index * 16, 0, 16, 16),
                    new Vector2(.5f, .25f), 22, 0, SpriteMeshType.FullRect);
            }
            Draw(0, ".......##.##", ".......#w#fw#", ".......#f#fw#", ".......#ffw#",
                "....####fff##", "...#wwfffffw#", "..#wffffff#w#", ".##fffwfffww#",
                "#ww#fffwfww##", ".###fffwww#", "...#www##ww#", "....###..##");
            Draw(1, "....###.###", "....#ww#fww#", ".....#fffww##", "...###ffffffw#",
                ".##wwfffffff#w#", "#wwfffffffwwww#", ".##fffwwwwww##", "..#fw#####fww#",
                ".#ww#.....####", "..##");
            Draw(2, "........###", ".......#bbb#", "......#bbw##", "..##..#sbbbg#",
                "..#s##ssbww#", "...#sbbssgw#", "....#sssgw#", ".....#####", "......#.#");
            Draw(3, "...##", "...#b##", "...#sbb#..###", "....#sbb##bbb#", ".##.#ssbb#bw##",
                ".#s##sssssbbbg#", "..#ssbbbbbww#", "...##ssggww#", ".....######");
            sheet.Apply(false, true);
            return frames;
        }
    }
}
