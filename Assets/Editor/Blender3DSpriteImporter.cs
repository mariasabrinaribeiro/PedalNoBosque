using UnityEditor;
using UnityEngine;

/// <summary>
/// Garante padrão técnico uniforme para os sprites estilizados gerados no Blender 5.3
/// em Assets/CandyRefinado/Art/Blender3D/ (Sprite, Bilinear, PPU 128, pivô na base e ASTC 4x4).
/// </summary>
public class Blender3DSpriteImporter : AssetPostprocessor
{
    private const string BlenderArtPrefix = "Assets/CandyRefinado/Art/Blender3D/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BlenderArtPrefix)) return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128f;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        bool isIcon = assetPath.Contains("Cone_");
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = isIcon ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.15f);
        importer.SetTextureSettings(settings);

        TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.ASTC_4x4;
        android.compressionQuality = (int)TextureCompressionQuality.Best;
        importer.SetPlatformTextureSettings(android);
    }

    [MenuItem("Girl Power/Reimportar Sprites Blender 3D")]
    public static void ReimportAllBlenderSprites()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/CandyRefinado/Art/Blender3D" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Blender3DSpriteImporter] {guids.Length} sprites reimportados com padrão uniforme.");
    }
}
