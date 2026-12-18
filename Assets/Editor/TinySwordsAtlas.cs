using Torchlight;
using UnityEngine;
using UnityEditor;
using System.IO;

// Rebuild from the CC0 Update 010 source PNGs in Logs/ts. Coordinates use top-left origins.
public static class TinySwordsAtlas
{
    const string PathName = "Assets/Resources/TinySwords.png";
    public static void BakeReinforcements()
    {
        const string path = "Assets/Resources/Reinforcements.png";
        var atlas = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
        atlas.SetPixels32(new Color32[2048 * 2048]);
        var source = new Texture2D(2, 2);
        int slot = 0;
        foreach (var sheet in CharacterArt.Reinforcements)
        {
            if (!source.LoadImage(File.ReadAllBytes("Logs/ts/" + sheet.file + ".png")))
                throw new InvalidDataException(sheet.file);
            for (int row = 0; row < sheet.counts.Length; row++)
            for (int col = 0; col < sheet.counts[row]; col++, slot++)
            {
                if (slot >= 256) throw new InvalidDataException("Reinforcement atlas full");
                int src = sheet.role == "barrel" ? new[] { 2, 3, 5 }[row] : row;
                int size = sheet.cell;
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    atlas.SetPixel(slot % 16 * 128 + x, slot / 16 * 128 + y,
                        source.GetPixel(col * size + x * size / 128, source.height - (src + 1) * size + y * size / 128));
            }
        }
        Save(atlas, path);
    }

    public static void Bake()
    {
        var atlas = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
        atlas.SetPixels32(new Color32[2048 * 2048]);
        var source = new Texture2D(2, 2);
        string loaded = null;
        void Stamp(int slot, string file, int x, int y, int w, int h, int width, int height, int dx = 0, int dy = 0)
        {
            if (loaded != file && !source.LoadImage(File.ReadAllBytes("Logs/ts/" + file + ".png"))) throw new InvalidDataException(file);
            loaded = file;
            int left = slot % CharacterArt.Columns * 128 + 64 - width / 2 + dx, bottom = slot / CharacterArt.Columns * 128 + 64 - height / 2 + dy;
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++)
                {
                    var c = source.GetPixel(x + i * w / width, source.height - y - h + j * h / height);
                    if (c.a > 0) atlas.SetPixel(left + i, bottom + j, c);
                }
        }
        Stamp(6, "Tree", 32, 0, 128, 192, 84, 126);
        Stamp(7, "GoldMine_Active", 0, 0, 192, 128, 126, 84);
        Stamp(8, "Wood_Tower_Red", 56, 8, 144, 168, 108, 126);
        Stamp(9, "W_Idle", 32, 64, 64, 48, 46, 34);
        Stamp(10, "Arrow", 0, 20, 64, 32, 48, 24);
        for (int f = 0; f < 7; f++)
        {
            Stamp(11 + f, "W_Idle", 32, 64, 64, 48, 76, 54, 0, -17);
            Stamp(11 + f, "Fire", 128 * f + 24, 8, 80, 112, 54, 76, 0, 12);
            Stamp(18 + f, "Tree", 72, 528, 48, 34, 54, 42, 0, -11);
            Stamp(18 + f, "Fire", 128 * f + 24, 8, 80, 112, 36, 50, 0, 14);
        }
        for (int i = 25; i < 29; i++) Stamp(i, "Tilemap_Flat", 64, 64, 64, 64, 64, 64);
        Stamp(26, "10", 0, 0, 64, 64, 48, 48, -6);
        Stamp(27, "Tilemap_Flat", 512, 64, 64, 64, 58, 64);
        Stamp(28, "Tilemap_Flat", 384, 192, 64, 64, 64, 58);
        Stamp(29, "Water", 0, 0, 64, 64, 64, 64);
        Stamp(30, "Water", 0, 0, 64, 64, 64, 64);
        Stamp(30, "Bridge_All", 16, 0, 160, 64, 64, 64);
        Stamp(31, "Tilemap_Elevation", 64, 128, 64, 128, 64, 64);
        int slot = CharacterArt.First;
        foreach (var sheet in CharacterArt.Sheets)
            for (int row = 0; row < sheet.counts.Length; row++)
                for (int col = 0; col < sheet.counts[row]; col++)
                {
                    if (CharacterArt.Slot(slot) >= CharacterArt.Columns * CharacterArt.Columns) throw new InvalidDataException("Atlas full");
                    int size = sheet.cell;
                    Stamp(CharacterArt.Slot(slot++), sheet.file, col * size, row * size, size, size, 128, 128);
                }
        Save(atlas, PathName);
    }
    static void Save(Texture2D atlas, string path)
    {
        File.WriteAllBytes(path, atlas.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}
