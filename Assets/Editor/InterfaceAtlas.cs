using System.IO;
using UnityEditor;
using UnityEngine;

// Source PNGs are from the same flattened CC0 Update 010 archive as TinySwordsAtlas.
public static class InterfaceAtlas
{
    public static void Bake()
    {
        const string path = "Assets/Resources/Interface.png";
        var atlas = new Texture2D(512, 512, TextureFormat.RGBA32, false);
        atlas.SetPixels32(new Color32[512 * 512]);
        var src = new Texture2D(2, 2);
        void Copy(int i, string file, int x, int y, int w, int h, int size = 96)
        {
            if (!src.LoadImage(File.ReadAllBytes("Logs/ts/" + file + ".png"))) throw new InvalidDataException(file);
            for (int a = 0; a < size; a++) for (int b = 0; b < size; b++)
                    atlas.SetPixel(i % 4 * 128 + a, i / 4 * 128 + b, src.GetPixel(x + a * w / size, src.height - y - h + b * h / size));
        }
        Copy(0, "Button_Hover", 6, 0, 52, 57);
        Copy(1, "Button_Blue", 6, 0, 52, 57);
        Copy(2, "Button_Red", 6, 0, 52, 57);
        Copy(3, "Carved_9Slides", 0, 0, 192, 192);
        Copy(4, "G_Idle", 42, 49, 54, 54);
        Copy(5, "W_Idle", 36, 58, 56, 56);
        Copy(6, "Fire", 18, 10, 92, 104);
        Copy(7, "Pawn_Blue", 62, 64, 68, 68);
        Copy(8, "Archer_Blue", 59, 56, 80, 80);
        Copy(9, "Warrior_Blue", 56, 44, 96, 96);
        Copy(10, "Regular_01", 12, 5, 40, 40);
        Copy(11, "Regular_02", 12, 5, 40, 40);
        // Matching 16px glyphs for commands missing from Update 010.
        void Glyph(int slot, string rows)
        {
            Color32[] colors = { new(29, 28, 44, 255), new(113, 59, 42, 255), new(191, 106, 54, 255), new(246, 179, 77, 255), new(255, 232, 145, 255), new(112, 144, 167, 255), new(199, 224, 231, 255), new(255, 255, 255, 255) };
            var lines = rows.Split('/');
            for (int j = 0; j < lines.Length; j++) for (int i = 0; i < lines[j].Length; i++)
                {
                    int k = "Kbrgyasw".IndexOf(lines[j][i]); if (k < 0) continue;
                    for (int x = 0; x < 6; x++) for (int y = 0; y < 6; y++)
                            atlas.SetPixel(slot % 4 * 128 + i * 6 + x, slot / 4 * 128 + 90 - j * 6 + y, colors[k]);
                }
        }
        Glyph(12, "....KKKKK......./...KsssssK....../..KswwssasK...../.KssssaKaasK..../.KssaKK.KaasK.../..KaK..KssaasK../...K..KrgKaaaK../.....KrgK.KaK.../....KrgK...K..../...KrgK........./..KrgK........../.KrgK.........../KrgK............/KrbK............/.KK.............");
        Glyph(13, "KK............KK/KswK........KwsK/KaswK......KwsaK/.KaswK....KwsaK./..KaswK..KwsaK../...KaswKKwsaK.../....KaswwsaK..../..KK.KassaK.KK../..KgK.KaaK.KgK../...KgKsaasKgK.../....KgK..KgK..../...KrKgKKgKrK.../..KrK.KKKK.KrK../.KgK........KgK./.KK..........KK.");
        Glyph(14, ".....KKKKKK...../....KrKKKKrK..../...KKKKKKKKKK.../..KgggggggggrK../.KgrrrrrrrrrrbK./.KrrggrrrrggrbK./.KrrggrrrrggrbK./.KbbKKbbbbKKbbK./KKrryyrrrryyrrKK/KbrbKKbbbbKKbrbK/KbrKggggggggKrbK/KbrKrrrrrrrrKrbK/KbbKrrrrrrrrKbbK/.KKKbbbbbbbbKKK./....KKKKKKKK....");
        Glyph(15, "......yyy......./....yygg......y./...yygg......yyy/..yygg........y./..ygg.........../.yygg.........../.yygg.........../.yygg.........../.yyggg........../..ygggg......yy./..yygggggggggyy./...yygggggggyy../....yyygggyyy.../......yyyyy.....");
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
