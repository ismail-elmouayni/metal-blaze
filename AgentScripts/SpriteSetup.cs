// S2: import settings + slicing for placeholder art (Sprite Editor data via ISpriteEditorDataProvider, no .meta hand edits).
// Run: unity command script run --file AgentScripts/SpriteSetup.cs --entry SpriteSetup.Run
// Inputs: AgentScripts/PlaceholderArt/slices.tsv (made by make_slices_tsv.py from the generator JSONs).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SpriteSetup
{
    [Serializable] public class Slice { public string name; public int x, y, w, h; public float px, py; }
    [Serializable] public class Sheet { public string sheet; public int ppu; public List<Slice> sprites; }
    [Serializable] public class SheetList { public List<Sheet> sheets; }

    const string SpriteRoot = "Assets/_Project/Art/Sprites";

    public static string Run()
    {
        AssetDatabase.Refresh();
        int single = 0, sliced = 0, sprites = 0;
        // 1) Single-sprite PNGs: pixel-art import settings, per-folder pivots.
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/Characters/")) continue; // sliced below
            ConfigureSingle(path);
            single++;
        }
        // 2) Sliced sheets.
        Sheet cur = null;
        var sheets = new List<Sheet>();
        foreach (string line in File.ReadAllLines("AgentScripts/PlaceholderArt/slices.tsv"))
        {
            var f = line.Split('	');
            if (f[0] == "S") { cur = new Sheet { sheet = f[1], ppu = 32, sprites = new List<Slice>() }; sheets.Add(cur); }
            else if (f[0] == "R")
                cur.sprites.Add(new Slice { name = f[1], x = int.Parse(f[2]), y = int.Parse(f[3]), w = int.Parse(f[4]), h = int.Parse(f[5]),
                    px = float.Parse(f[6], System.Globalization.CultureInfo.InvariantCulture), py = float.Parse(f[7], System.Globalization.CultureInfo.InvariantCulture) });
        }
        foreach (var sh in sheets) { sprites += ApplySlices(sh); sliced++; }
        AssetDatabase.SaveAssets();
        return $"single={single} slicedSheets={sliced} sprites={sprites}";
    }

    static TextureImporter Pixelize(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = 32;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 4096;
        return imp;
    }

    static Vector2 PivotFor(string path)
    {
        string n = Path.GetFileNameWithoutExtension(path);
        if (path.Contains("/Parallax/")) return n == "Sky_Dusk" ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
        if (n.StartsWith("Lantern") || n.StartsWith("Carpet")) return new Vector2(0.5f, 1f);          // hang from the top
        if (n.StartsWith("Stall") || n.StartsWith("Crate")) return new Vector2(0.5f, 0f);             // stand on the ground
        return new Vector2(0.5f, 0.5f);                                                              // tiles, icons
    }

    static void ConfigureSingle(string path)
    {
        var imp = Pixelize(path);
        imp.spriteImportMode = SpriteImportMode.Single;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;     // tiled/pixel-exact quads, required for SpriteRenderer.drawMode Tiled
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = PivotFor(path);
        imp.SetTextureSettings(s);
        imp.wrapMode = path.Contains("/Parallax/") || path.Contains("/Environment/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.SaveAndReimport();
    }

    static int ApplySlices(Sheet sh)
    {
        AssetDatabase.ImportAsset(sh.sheet, ImportAssetOptions.ForceSynchronousImport);
        var imp = Pixelize(sh.sheet);
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(sh.sheet);
        int texH = tex.height;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();

        // keep stable sprite IDs across re-runs
        var existing = new Dictionary<string, GUID>();
        foreach (var r in dp.GetSpriteRects()) existing[r.name] = r.spriteID;

        var rects = new List<SpriteRect>();
        foreach (var sl in sh.sprites)
        {
            var r = new SpriteRect
            {
                name = sl.name,
                rect = new Rect(sl.x, texH - sl.y - sl.h, sl.w, sl.h),   // JSON is top-left origin
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(sl.px, sl.py),
                spriteID = existing.TryGetValue(sl.name, out var id) ? id : GUID.Generate()
            };
            rects.Add(r);
        }
        dp.SetSpriteRects(rects.ToArray());

        var idProvider = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (idProvider != null)
        {
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            idProvider.SetNameFileIdPairs(pairs);
        }
        dp.Apply();
        imp.SaveAndReimport();
        return rects.Count;
    }
}
