// Builds a temporary preview scene of the placeholder art and renders it to a PNG.
// Run: unity command script run --file AgentScripts/PreviewArt.cs --entry PreviewArt.Build --args '["<output png path>"]'
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class PreviewArt
{
    const string Art = "Assets/_Project/Art/Sprites/";
    const string ScenePath = "Assets/_Project/Scenes/_Preview/PreviewArt.unity";
    static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    static Sprite S(string path, string name = null)
    {
        string key = path + "#" + name;
        if (Cache.TryGetValue(key, out var c)) return c;
        Sprite found = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp && (name == null || sp.name == name)) { found = sp; break; }
        if (found == null) Debug.LogError("PreviewArt: sprite not found " + path + " " + name);
        return Cache[key] = found;
    }

    static SpriteRenderer Put(Sprite sp, string layer, int order, float x, float y, string name, float sx = 1f, bool flipX = false)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.sortingLayerName = layer; sr.sortingOrder = order; sr.flipX = flipX;
        go.transform.position = new Vector3(x, y, 0);
        go.transform.localScale = new Vector3(sx, sx, 1);
        return sr;
    }

    public static string Build(string outPng)
    {
        Directory.CreateDirectory("Assets/_Project/Scenes/_Preview");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        float gy = 2f; // ground surface height (world units)
        // lighting + camera (30 x 16.9 world units view)
        var lightGo = new GameObject("Global Light 2D");
        var l2d = lightGo.AddComponent<Light2D>(); l2d.lightType = Light2D.LightType.Global; l2d.intensity = 1f;
        var camGo = new GameObject("PreviewCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 8.4375f; cam.transform.position = new Vector3(15f, 8.4375f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;

        // parallax
        Put(S(Art + "Parallax/Sky_Dusk.png"), "Sky", 0, 15f, 8.4375f, "Sky", 1.5f);
        foreach (float cx in new[] { 10f, 30f }) Put(S(Art + "Parallax/Far_Skyline.png"), "ParallaxFar", 0, cx, 3.2f, "FarSkyline");
        foreach (float cx in new[] { 10f, 30f }) Put(S(Art + "Parallax/Mid_Medina.png"), "ParallaxMid", 0, cx, 1.2f, "MidMedina");
        // ground
        for (int i = 0; i < 31; i++)
        {
            Put(S(Art + "Environment/Ground_Top.png"), "Level", 0, i + 0.5f, gy - 0.5f, "GroundTop" + i);
            Put(S(Art + "Environment/Ground_Fill.png"), "Level", 0, i + 0.5f, gy - 1.5f, "GroundFill" + i);
        }
        // placeholder props (Props layer)
        Put(S(Art + "Props/Stall_Intact.png"), "Props", 0, 2.5f, gy, "Stall_Intact");
        Put(S(Art + "Props/Stall_Broken.png"), "Props", 0, 5.5f, gy, "Stall_Broken");
        Put(S(Art + "Props/Crate_Wood.png"), "Props", 0, 7.5f, gy, "Crate");
        Put(S(Art + "Props/Crate_Wood.png"), "Props", 0, 7.5f, gy + 1f, "Crate2");
        Put(S(Art + "Parallax/Minaret_Silhouette.png"), "ParallaxMid", 5, 28.5f, gy, "Minaret");
        Put(S(Art + "Parallax/Palm_Silhouette.png"), "ParallaxMid", 5, 1.2f, gy, "Palm");
        // adobe (third-party sliced)
        string adobe = "Assets/ThirdParty/OGA_LPCAdobeTown/adobe-2.png";
        Put(S(adobe, "adobe_dome"), "LevelBack", 0, 25f, gy, "adobe_dome");
        Put(S(adobe, "adobe_stall_awning_a"), "Props", 1, 21.5f, gy, "adobe_stall_awning_a");
        Put(S(adobe, "adobe_arch_brick"), "LevelBack", 0, 17f, gy, "adobe_arch");
        Put(S(adobe, "adobe_arch_a"), "LevelBack", 0, 19f, gy, "adobe_arch2");
        Put(S(adobe, "adobe_colonnade"), "Props", 0, 28.2f, gy + 0.0f, "adobe_colonnade");
        // wall / tile swatches on an upper shelf
        for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++)
        {
            Put(S(Art + "Environment/Zellige_Tile.png"), "LevelBack", 0, 11f + i + 0.5f, 6f + j + 0.5f, "Zellige");
            Put(S(Art + "Environment/Wall_Chefchaouen.png"), "LevelBack", 0, 16f + i + 0.5f, 6f + j + 0.5f, "WallBlue");
            Put(S(Art + "Environment/Wall_Sand.png"), "LevelBack", 0, 21f + i + 0.5f, 6f + j + 0.5f, "WallSand");
        }
        for (int i = 0; i < 4; i++) Put(S(Art + "Environment/Zellige_Band.png"), "Level", 0, 11f + i + 0.5f, 5.5f, "ZelligeBand");
        for (int i = 0; i < 14; i++) Put(S(Art + "Environment/Platform_Wood.png"), "Level", 1, 10f + i + 0.5f, 5.0f, "BalconyWood");
        Put(S(Art + "Props/Lantern_Amber.png"), "Props", 2, 11.5f, 8.4f, "LanternA");
        Put(S(Art + "Props/Lantern_Red.png"), "Props", 2, 13f, 8.4f, "LanternR");
        Put(S(Art + "Props/Lantern_Teal.png"), "Props", 2, 14.5f, 8.4f, "LanternT");
        Put(S(Art + "Props/Carpet_Red.png"), "Props", 2, 17.5f, 8.5f, "CarpetR");
        Put(S(Art + "Props/Carpet_Blue.png"), "Props", 2, 19f, 8.5f, "CarpetB");
        Put(S(Art + "Props/Carpet_Green.png"), "Props", 2, 20.5f, 8.5f, "CarpetG");
        // characters
        string heroine = Art + "Characters/Heroine.png";
        Put(S(heroine, "heroine_stand_r"), "Characters", 5, 9.5f, gy, "Heroine");
        for (int i = 0; i < 4; i++) Put(S(heroine, "heroine_run_r_" + (i * 2)), "Characters", 5, 11f + i * 1.2f, gy, "HeroineRun" + i);
        string grunt = Art + "Characters/Grunt_Legion.png";
        for (int i = 0; i < 3; i++) Put(S(grunt, "grunt_run_l_" + (i * 2)), "Characters", 4, 17.5f + i * 1.3f, gy, "Grunt" + i);
        Put(S(Art + "Characters/Mech_Heroine.png", "mechhero_stand_r"), "Characters", 3, 5f + 0.0f, gy + 3.1f + 0f, "MechHero");
        Put(S(Art + "Characters/Mech_Legion.png", "mechlegion_stand_l"), "Characters", 3, 23.5f, gy + 3.1f, "MechLegion");
        Put(S(Art + "UI/Icon_Alert.png"), "VFX", 0, 17.5f, gy + 1.9f, "Alert");
        // fix mech pivots: mech cells have bottom-aligned pivots; lift them onto the ground instead
        foreach (var n in new[] { "MechHero", "MechLegion" }) { var t = GameObject.Find(n).transform; t.position = new Vector3(t.position.x, gy, 0); }

        // render
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        cam.targetTexture = rt; cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = prev; cam.targetTexture = null;
        Directory.CreateDirectory(Path.GetDirectoryName(outPng));
        File.WriteAllBytes(outPng, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        return "preview rendered: " + outPng;
    }
}
