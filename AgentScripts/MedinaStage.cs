using System;
using System.Collections.Generic;
using MetalSlugX.Core;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class MedinaStage
{
    private const string Art = "Assets/_Project/Art/Sprites/Environment/";
    private const string Stage = "Assets/_Project/Scenes/Stage1_Medina.unity";
    private static readonly string[] Characters =
    {
        "Assets/_Project/Prefabs/Player/Player.prefab",
        "Assets/_Project/Prefabs/Enemies/ENM_Rifleman.prefab",
        "Assets/_Project/Prefabs/Enemies/ENM_Grenadier.prefab",
        "Assets/_Project/Prefabs/Level/Prisoner.prefab"
    };

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the current scene before applying the Medina art.");
        var sprites = new Dictionary<string, Sprite>();
        foreach (string name in new[] { "Panorama", "StoneTop", "StoneFill", "Arch", "Palm", "Fountain", "Crate", "Stall" })
            sprites.Add(name, Import("Medina" + name));

        foreach (string path in Characters)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = new Vector3(2f, 2f, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var scene = EditorSceneManager.OpenScene(Stage, OpenSceneMode.Single);
        var level = GameObject.Find("Level");
        if (level == null) throw new InvalidOperationException("Stage Level root missing.");
        int terrain = 0;
        foreach (Transform block in level.transform)
        {
            var collider = block.GetComponent<BoxCollider2D>();
            if (collider == null || collider.isTrigger ||
                (block.gameObject.layer != Layers.Ground && block.gameObject.layer != Layers.Platform)) continue;
            var old = block.Find("Art");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var original = block.GetComponent<SpriteRenderer>();
            if (original != null)
            {
                Undo.RecordObject(original, "Replace terrain artwork");
                original.enabled = false;
            }
            var art = New("Art", block);
            float width = collider.size.x, height = collider.size.y;
            float cap = Mathf.Min(height, 0.5f);
            Put(art, "StoneTop", sprites["StoneTop"], "Level", 2,
                new Vector2(0f, height * 0.5f - cap * 0.5f), new Vector2(width, cap));
            if (height > cap)
                Put(art, "StoneFill", sprites["StoneFill"], "Level", 1,
                    new Vector2(0f, -cap * 0.5f), new Vector2(width, height - cap));
            terrain++;
        }
        if (terrain == 0) throw new InvalidOperationException("No stage terrain was replaced.");
        Remove("Parallax");
        Remove("Dressing");
        var parallax = New("Parallax", null);
        Put(parallax, "MedinaPanorama", sprites["Panorama"], "ParallaxFar", 0,
            new Vector2(190f, sprites["Panorama"].bounds.size.y * 0.5f),
            new Vector2(820f, sprites["Panorama"].bounds.size.y));
        var motion = parallax.gameObject.AddComponent<ParallaxLayer>();
        var settings = new SerializedObject(motion);
        settings.FindProperty("factor").floatValue = 0.85f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var dressing = New("Dressing", null);
        foreach (float x in new[] { 12f, 38f, 86f, 124f, 223f, 278f, 326f, 374f })
            Put(dressing, "Palm", sprites["Palm"], "LevelBack", 0,
                new Vector2(x, sprites["Palm"].bounds.size.y * 0.5f), Vector2.zero);
        foreach (float x in new[] { 50f, 291f })
            Put(dressing, "Arch", sprites["Arch"], "LevelBack", 1,
                new Vector2(x, sprites["Arch"].bounds.size.y * 0.5f), Vector2.zero);
        foreach (float x in new[] { 28f, 29f, 220f, 232f, 259f, 260f, 264.5f, 276f, 284f })
            Put(dressing, "Crate", sprites["Crate"], "Props", 1,
                new Vector2(x, sprites["Crate"].bounds.size.y * 0.5f), Vector2.zero);
        Put(dressing, "Fountain", sprites["Fountain"], "LevelBack", 2,
            new Vector2(362f, sprites["Fountain"].bounds.size.y * 0.5f), Vector2.zero);
        foreach (var stall in UnityEngine.Object.FindObjectsByType<Destructible>(FindObjectsInactive.Include))
        {
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(stall.gameObject) !=
                "Assets/_Project/Prefabs/Level/Stall.prefab") continue;
            foreach (var renderer in stall.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Undo.RecordObject(renderer, "Replace market stall artwork");
                renderer.sprite = sprites[renderer.name == "Intact" ? "Stall" : "Crate"];
                renderer.color = Color.white;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }
        foreach (var root in scene.GetRootGameObjects())
            foreach (var view in root.GetComponentsInChildren<AnimatorCharacterView>(true))
            {
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(view.gameObject);
                if (Array.IndexOf(Characters, path) < 0) continue;
                Undo.RecordObject(view.transform, "Double character size");
                view.transform.localScale = new Vector3(2f, 2f, 1f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
            }
        var global = GameObject.Find("Global Light 2D");
        if (global != null)
        {
            var light = global.GetComponent<Light2D>();
            Undo.RecordObject(light, "Use daylight lighting");
            light.color = Color.white;
            light.intensity = 1f;
        }
        foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            Undo.RecordObject(camera, "Match Medina sky");
            camera.backgroundColor = new Color32(97, 156, 244, 255);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"Medina scenery saved; {terrain} terrain visuals replaced; 4 on-foot prefabs doubled. Terrain colliders and encounters untouched.";
    }

    private static Sprite Import(string name)
    {
        string path = Art + name + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Run PrepareMedinaTiles.py first: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 40f;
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
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException("Medina sprite import failed: " + path);
        return sprite;
    }

    private static Transform New(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Build Medina scenery");
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void Remove(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) Undo.DestroyObjectImmediate(go);
    }

    private static void Put(Transform parent, string name, Sprite sprite, string layer, int order,
        Vector2 position, Vector2 size)
    {
        var go = New(name, parent);
        go.localPosition = position;
        var renderer = go.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        if (size != Vector2.zero)
        {
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size;
        }
    }
}
