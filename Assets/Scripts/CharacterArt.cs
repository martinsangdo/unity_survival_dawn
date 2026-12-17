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
        static readonly Dictionary<string, Sprite[][]> clips = new();
        public static Sprite[][] Get(string role) => clips[role];
        public static void Load(System.Func<int, Sprite> frame)
        {
            int slot = First;
            foreach (var sheet in Sheets)
            {
                var rows = new Sprite[sheet.counts.Length][];
                for (int r = 0; r < rows.Length; r++)
                {
                    rows[r] = new Sprite[sheet.counts[r]];
                    for (int i = 0; i < rows[r].Length; i++) rows[r][i] = frame(Slot(slot++));
                }
                clips[sheet.role] = rows;
            }
        }
    }
}
