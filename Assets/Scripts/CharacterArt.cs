using UnityEngine;
using System.Collections.Generic;

namespace Torchlight
{
    // Source row order doubles as the atlas manifest. Editor and player use the same layout.
    public static class CharacterArt
    {
        public const int Columns = 16;
        // The environment occupies slots 6–31. Use the six former character slots first.
        public const int First = 0;
        public static int Slot(int index) => index < 6 ? index : index + 26;
        public class Sheet
        {
            public readonly string file, role;
            public readonly int[] counts;
            public readonly int cell;

            public Sheet(string name, string source, int size, params int[] lengths)
            {
                role = name; file = source; cell = size; counts = lengths;
            }
        }
        public static readonly Sheet[] Sheets ={
            new Sheet("pawn","Pawn_Blue",192,6,6,6,0,0,6),
            new Sheet("knight","Warrior_Blue",192,6,6,6,6,6,6,6,6),
            new Sheet("archer","Archer_Blue",192,6,6,8,8,8,8,8),
            new Sheet("goblin","Torch_Red",192,7,6,6,6,6),
            new Sheet("scout","Torch_Purple",192,7,6,6,6,6),
            new Sheet("sapper","TNT_Red",192,6,6,7),
            new Sheet("death","Dead",128,7,7),
            new Sheet("blast","Explosions",192,9)
        };
        public static readonly Sheet[] Reinforcements = {
            new Sheet("guardian","Warrior_Yellow",192,6,6,6,6,6,6,6,6),
            new Sheet("healer","Pawn_Yellow",192,6,6,6),
            new Sheet("ranger","Archer_Yellow",192,6,6,8,8,8,8,8),
            new Sheet("marksman","Archer_Red",192,6,6,8,8,8,8,8),
            new Sheet("armored","Warrior_Red",192,6,6,6,6,6,6,6,6),
            new Sheet("barrel","Barrel_Red",128,1,6,3),
            new Sheet("shaman","Pawn_Purple",192,6,6,6)
        };
        // Only retain the current map's sheets. Side poses use the existing
        // combat clock. North and south each have a walk and an action row.
        public sealed class BossSprites
        {
            public readonly Sprite[,] side, vertical;
            public readonly Sprite[][] death;
            public BossSprites(int index)
            {
                string path = $"Bosses/Boss{index + 1:00}";
                side = Slice(path, 4, 1);
                vertical = Slice(path + "Vertical", 4, index < verticalScale.Length ? verticalScale[index] : 1f);
                var defeat = Slice(path + "Death", 2, 1);
                death = new[] { new Sprite[4], new Sprite[4] };
                for (int i = 0; i < 8; i++) death[i / 4][i % 4] = defeat[i / 4, i % 4];
            }
            // Match silhouette height to the side view while keeping the feet planted.
            static readonly float[] verticalScale = { 1.2f, 1.1f, 1f, 1.12f, 1.05f, 1.2f, 1.18f, 1.15f, 1f, 1.1f };

            static Sprite[,] Slice(string path, int rows, float scale)
            {
                var atlas = Resources.Load<Texture2D>(path);
                int size = atlas ? atlas.width / 4 : 0;
                if ((size != 384 && size != 192) || atlas.width != size * 4 || atlas.height != size * rows)
                    throw new System.InvalidOperationException("Invalid boss atlas " + path);
                var frames = new Sprite[rows, 4];
                var pivot = new Vector2(.5f, .19f + .23f / scale);
                for (int row = 0; row < rows; row++)
                    for (int col = 0; col < 4; col++)
                        frames[row, col] = Sprite.Create(atlas,
                            new Rect(col * size, (rows - 1 - row) * size, size, size),
                            pivot, size * .69f / scale, 0, SpriteMeshType.FullRect);
                return frames;
            }
        }
        static BossSprites bossFrames;
        static int currentBoss = -1;
        public static BossSprites Boss(int index)
        {
            if (index == currentBoss && bossFrames != null && bossFrames.side[0, 0]) return bossFrames;
            bossFrames = new BossSprites(index);
            currentBoss = index;
            return bossFrames;
        }

        static readonly Dictionary<string, Sprite[][]> clips = new();
        public static Sprite[][] Get(string role) => clips[role];
        public static void Load(System.Func<int, Sprite> frame)
        {
            LoadSheets(Sheets, i => frame(Slot(i)));
            clips["brute"] = clips["goblin"];
            var atlas = Resources.Load<Texture2D>("Reinforcements");
            LoadSheets(Reinforcements, i => Sprite.Create(atlas,
                new Rect(i % Columns * 128, i / Columns * 128, 128, 128),
                Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect));
        }
        static void LoadSheets(Sheet[] sheets, System.Func<int, Sprite> frame)
        {
            int slot = First;
            foreach (var sheet in sheets)
            {
                var rows = new Sprite[sheet.counts.Length][];
                for (int r = 0; r < rows.Length; r++)
                {
                    rows[r] = new Sprite[sheet.counts[r]];
                    for (int i = 0; i < rows[r].Length; i++) rows[r][i] = frame(slot++);
                }
                clips[sheet.role] = rows;
            }
        }
    }
}
