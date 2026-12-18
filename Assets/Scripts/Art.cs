using UnityEngine;
namespace Torchlight
{
    using System.Collections.Generic;
    public static class Art
    {
        static readonly Dictionary<string, Sprite> sprites = new();
        public static Sprite Get(string name) => sprites[name];
        public static readonly Sprite[] Flames = new Sprite[7], Torches = new Sprite[7];
        public static void Build()
        {
            sprites.Clear();
            var atlas = Resources.Load<Texture2D>("TinySwords");
            Sprite Frame(int slot, int size = 128)
            {
                int inset = (128 - size) / 2;
                var rect = new Rect(slot % CharacterArt.Columns * 128 + inset, slot / CharacterArt.Columns * 128 + inset, size, size);
                return Sprite.Create(atlas, rect, Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);
            }
            string[] names = { "pawn", "knight", "archer", "goblin", "scout", "sapper", "tree", "mine", "tower", "log", "arrow" };
            CharacterArt.Load(slot => Frame(slot));
            for (int i = 0; i < names.Length; i++) sprites[names[i]] = i < 6 ? CharacterArt.Get(names[i])[0][0] : Frame(i);
            for (int i = 0; i < 7; i++)
            {
                Flames[i] = Frame(11 + i);
                Torches[i] = Frame(18 + i);
                sprites["tile" + i] = Frame(25 + i, 64);
            }
            sprites["fire"] = Flames[0];
            sprites["beacon"] = Torches[0];
            // Procedural utility textures are only used for combat text, sparks and light masks.
            var sheet = new Texture2D(1024, 512, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            sheet.SetPixels32(new Color32[1024 * 512]);
            int next = 0;
            void Draw(string name, string pattern)
            {
                int n = next++, x = n % 16 * 64, y = n / 16 * 64;
                var rows = pattern.Split('/');
                for (int j = 0; j < rows.Length; j++)
                    for (int i = 0; i < rows[j].Length; i++)
                    {
                        if (rows[j][i] != 'w') continue;
                        int u = x + 2 * (16 - rows[j].Length) + 4 * i, v = y + 2 * (16 + rows.Length) - 4 * j - 4;
                        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) sheet.SetPixel(u + a, v + b, Color.white);
                    }
                sprites[name] = Sprite.Create(sheet, new Rect(x, y, 64, 64), Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);
            }
            Draw("white", string.Join("/", System.Array.ConvertAll(new int[16], _ => new string('w', 16))));
            // Nine-pixel emblems for the finale bosses, in campaign order.
            string[] emblems = {
                "....w..../.w..w..w./.ww.w.ww./..wwwww../....w..../..wwwww../.ww.w.ww./....w..../...www...",
                "........./...wwww../..ww..ww./.ww...w../.ww....../..www...w/w..wwwww./.wwwwww../.........",
                "........./..wwwww../.w..w..w./wwwwwwwww/.w..w..w./..w.w.w../...www.../....w..../.........",
                "....w..../...www.../...www.../..wwwww../.www.www./.www..ww./.wwwwwww./..wwwww../.........",
                ".ww...ww./..ww.ww../...www.../....w..../...www.../..ww.ww../.ww...ww./w.......w/.........",
                "....w..../.w..w..w./..w.w.w../...www.../wwwwwwwww/...www.../..w.w.w../.w..w..w./....w....",
                "..wwwww../.ww...ww./.ww.w.w../..wwww.../....www../.w....ww./.ww...ww./..wwwww../.........",
                "....w..../....ww.../..w.www../.ww.wwww./.wwwwwww./www..wwww/.ww..www./..wwwww../.........",
                "....w..../w..www..w/ww.wwwwww/wwwwwwwww/.ww.w.ww./.wwwwwww./........./.wwwwwww./.........",
                "........./..wwwww../.ww...ww./ww..w..ww/w..www..w/ww..w..ww/.ww...ww./..wwwww../........."
            };
            for (int i = 0; i < emblems.Length; i++) Draw("crest" + i, emblems[i]);
            string[] digits = { "75557", "26227", "71747", "71717", "55711", "74717", "74757", "71111", "75757", "75717" };
            for (int i = 0; i < 100; i++)
            {
                string p = "";
                for (int row = 0; row < 5; row++)
                {
                    if (row > 0) p += "/";
                    for (int d = i >= 10 ? 10 : 1; d > 0; d /= 10)
                    {
                        for (int bit = 4; bit > 0; bit /= 2) p += ((digits[i / d % 10][row] - 48) & bit) > 0 ? "w" : ".";
                        p += ".";
                    }
                }
                Draw(i.ToString(), p);
            }
            sheet.Apply(false, true);
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int j = 0; j < 128; j++) for (int i = 0; i < 128; i++)
                    tex.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01((64 - Vector2.Distance(new Vector2(i, j), Vector2.one * 63.5f)) / 4)));
            tex.Apply();
            sprites["circle"] = Sprite.Create(tex, new Rect(0, 0, 128, 128), Vector2.one * .5f, 128, 0, SpriteMeshType.FullRect);
        }
    }
}
