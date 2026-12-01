using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Newtonsoft.Json;

public static class ImportGeminiSoldier
{
    private const string Sheet = "Assets/_Project/Art/Sprites/Characters/GeminiSoldierSheet.png";
    private const string Metadata = "Assets/_Project/Art/Sprites/Characters/GeminiSoldierSheet.json";

    [Serializable] private class Frame
    {
        public string name;
        public int x, y, width, height, durationMs;
    }
    [Serializable] private class SheetData
    {
        public Frame[] frames;
    }

    public static string Run()
        => Slice(Sheet, Metadata, 3f);

    public static string Poses()
        => Slice(Sheet.Replace("Sheet.png", "Poses.png"), Metadata.Replace("Sheet.json", "Poses.json"), 10f);

    private static string Slice(string sheet, string metadata, float groundInset)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before slicing.");
        AssetDatabase.ImportAsset(sheet, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(metadata, ImportAssetOptions.ForceSynchronousImport);
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>(metadata);
        if (text == null) throw new InvalidOperationException("Generate the GIF sheet and timing JSON first.");
        var data = JsonConvert.DeserializeObject<SheetData>(text.text);
        if (data == null || data.frames == null || data.frames.Length == 0)
            throw new InvalidOperationException("No frames in GIF metadata.");
        var importer = AssetImporter.GetAtPath(sheet) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Generated sheet missing.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 220f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheet);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var ids = new Dictionary<string, GUID>();
        foreach (var rect in provider.GetSpriteRects()) ids.Add(rect.name, rect.spriteID);
        var rects = new List<SpriteRect>();
        var pairs = new List<SpriteNameFileIdPair>();
        foreach (var frame in data.frames)
        {
            if (string.IsNullOrEmpty(frame.name) || frame.width <= 0 || frame.height <= 0 ||
                frame.x < 0 || frame.y < 0 || frame.x + frame.width > texture.width ||
                frame.y + frame.height > texture.height || frame.durationMs <= 0)
                throw new InvalidOperationException("Invalid GIF frame metadata: " + frame.name);
            var id = ids.TryGetValue(frame.name, out var existing) ? existing : GUID.Generate();
            rects.Add(new SpriteRect
            {
                name = frame.name,
                rect = new Rect(frame.x, texture.height - frame.y - frame.height, frame.width, frame.height),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, groundInset / frame.height),
                spriteID = id
            });
            pairs.Add(new SpriteNameFileIdPair(frame.name, id));
        }
        provider.SetSpriteRects(rects.ToArray());
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names == null) throw new InvalidOperationException("Sprite name provider unavailable.");
        names.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
        int count = 0;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(sheet))
            if (asset is Sprite) count++;
        if (count != data.frames.Length) throw new InvalidOperationException("Imported sprite count differs from GIF.");
        return $"Sliced {count} GIF frames. Current game character and animation controllers unchanged.";
    }
}
