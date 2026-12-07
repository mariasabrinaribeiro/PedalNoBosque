using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures Blender-rendered RGBA UI sprites under Assets/GirlPower/Orla3D/Resources/UI/
/// with clean alpha transparency, crisp filtering, and deterministic 9-Slice borders.
/// </summary>
public sealed class Orla3DUISpriteImporter : AssetPostprocessor
{
    private const string UIResourcesPrefix = "Assets/GirlPower/Orla3D/Resources/UI/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(UIResourcesPrefix)) return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;

        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (file == "ui_card_panel")
            importer.spriteBorder = new Vector4(48f, 48f, 48f, 48f);
        else if (file == "ui_pill_primary" || file == "ui_pill_secondary")
            importer.spriteBorder = new Vector4(40f, 36f, 40f, 36f);
        else
            importer.spriteBorder = Vector4.zero;

        importer.SetTextureSettings(settings);
    }

    [MenuItem("Girl Power/Orla 3D/Reimportar Sprites de UI (9-Slice)")]
    public static void ReimportAllOrlaUISprites()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/GirlPower/Orla3D/Resources/UI" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Orla3D] Reimportados {guids.Length} sprites RGBA de UI com 9-Slice.");
    }
}
