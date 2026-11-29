using UnityEditor;
using UnityEngine;

public static class ImportThirdPartyArt
{
    public static int Run()
    {
        AssetDatabase.Refresh();
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ThirdParty" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            bool smooth = path.Contains("Kenney_smoke-particles");
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 32;
            imp.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 4096;
            imp.SaveAndReimport();
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }
}
