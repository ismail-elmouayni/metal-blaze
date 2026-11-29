// S1 project setup (idempotent). Run: unity command script run --file AgentScripts/ProjectSetup.cs --entry ProjectSetup.All
// Steps can be run alone: Layers, SortingLayers, CollisionMatrix, FixedTimestep, ProductName, Input, Tmp.
// Spec: docs/game-design/MetalBlitzVerticalSlice.md section 6 and 8.1.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;

public static class ProjectSetup
{
    static readonly string[] LayerNames = { "Ground", "Platform", "Player", "Enemy", "Pickup", "Prisoner", "Destructible", "LevelTrigger", "Body", "Projectile" }; // 6..15
    static readonly string[] SortingNames = { "Sky", "ParallaxFar", "ParallaxMid", "LevelBack", "Level", "Props", "Characters", "Projectiles", "VFX", "Foreground", "UIWorld" };
    const string InputPath = "Assets/Settings/InputSystem_Actions.inputactions";
    const string FontSrc = "Assets/ThirdParty/OFL_PressStart2P/PressStart2P-Regular.ttf";
    const string FontAssetPath = "Assets/_Project/UI/Fonts/PressStart2P SDF.asset";

    public static string All()
    {
        var sb = new StringBuilder();
        sb.AppendLine(Layers());
        sb.AppendLine(SortingLayers());
        sb.AppendLine(CollisionMatrix());
        sb.AppendLine(FixedTimestep());
        sb.AppendLine(ProductName());
        sb.AppendLine(Input());
        sb.AppendLine(Tmp());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ---------------------------------------------------------------- layers
    public static string Layers()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 0; i < LayerNames.Length; i++)
        {
            var p = layers.GetArrayElementAtIndex(6 + i);
            if (!string.IsNullOrEmpty(p.stringValue) && p.stringValue != LayerNames[i])
                throw new Exception($"Layer {6 + i} already used by '{p.stringValue}'");
            p.stringValue = LayerNames[i];
        }
        tm.ApplyModifiedPropertiesWithoutUndo();
        return "layers 6-15 set: " + string.Join(",", LayerNames);
    }

    static int Fnv(string s) { unchecked { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return (int)(h & 0x7fffffff); } }

    public static string SortingLayers()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var arr = tm.FindProperty("m_SortingLayers");
        var have = new HashSet<string>();
        for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
        foreach (var n in SortingNames)
        {
            if (have.Contains(n)) continue;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            var e = arr.GetArrayElementAtIndex(arr.arraySize - 1);
            e.FindPropertyRelative("name").stringValue = n;
            e.FindPropertyRelative("uniqueID").intValue = Fnv(n);
            e.FindPropertyRelative("locked").boolValue = false;
        }
        tm.ApplyModifiedPropertiesWithoutUndo();
        // verify order (Default first, then ours back-to-front)
        var order = new List<string>();
        foreach (var l in SortingLayer.layers) order.Add(l.name);
        return "sorting layers: " + string.Join(",", order);
    }

    // ---------------------------------------------------------------- 2D collision matrix
    public static string CollisionMatrix()
    {
        string[] names = LayerNames;
        var enabled = new HashSet<string>
        {
            "Player|Ground", "Player|Platform", "Player|Pickup", "Player|Prisoner", "Player|LevelTrigger",
            "Enemy|Ground", "Enemy|Platform", "Body|Ground", "Body|Platform"
        };
        int bad = 0;
        for (int a = 6; a <= 15; a++)
            for (int b = 0; b < 32; b++)
            {
                bool collide = false;
                if (b >= 6 && b <= 15)
                {
                    string na = LayerNames[a - 6], nb = LayerNames[b - 6];
                    collide = enabled.Contains(na + "|" + nb) || enabled.Contains(nb + "|" + na);
                }
                Physics2D.IgnoreLayerCollision(a, b, !collide);
            }
        // verify by re-reading
        for (int a = 6; a <= 15; a++)
            for (int b = 0; b < 32; b++)
            {
                bool collide = false;
                if (b >= 6 && b <= 15) { string na = LayerNames[a - 6], nb = LayerNames[b - 6]; collide = enabled.Contains(na + "|" + nb) || enabled.Contains(nb + "|" + na); }
                if (Physics2D.GetIgnoreLayerCollision(a, b) == collide) bad++;
            }
        AssetDatabase.SaveAssets();
        return "collision matrix applied, mismatches=" + bad;
    }

    // ---------------------------------------------------------------- time / product
    public static string FixedTimestep()
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
        // Unity 6 stores the step as a rational: seconds = m_Count / m_Rate (rate 141120000 ticks/s) -> 1/60 s = 2352000 ticks
        var p = so.FindProperty("Fixed Timestep");
        long rate = (long)p.FindPropertyRelative("m_Rate").FindPropertyRelative("m_Numerator").intValue;
        p.FindPropertyRelative("m_Count").longValue = rate / 60;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return "fixedDeltaTime=" + Time.fixedDeltaTime;
    }

    public static string ProductName()
    {
        PlayerSettings.productName = "Metal Blitz";
        return "productName=" + PlayerSettings.productName + " company=" + PlayerSettings.companyName;
    }

    // ---------------------------------------------------------------- input actions (D-3)
    static void EraseBinding(InputAction action, string path)
    {
        for (int i = action.bindings.Count - 1; i >= 0; i--)
            if (action.bindings[i].path == path) action.ChangeBinding(i).Erase();
    }

    static bool Has(InputAction action, string path)
    {
        foreach (var b in action.bindings) if (b.path == path) return true;
        return false;
    }

    static void Ensure(InputAction action, string path, string group)
    {
        if (!Has(action, path)) action.AddBinding(path, groups: group);
    }

    public static string Input()
    {
        var asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
        var player = asset.FindActionMap("Player", true);
        var attack = player.FindAction("Attack", true);
        var jump = player.FindAction("Jump", true);
        var crouch = player.FindAction("Crouch", true);

        EraseBinding(attack, "<Keyboard>/enter");
        Ensure(attack, "<Keyboard>/j", "Keyboard&Mouse");
        Ensure(jump, "<Keyboard>/k", "Keyboard&Mouse");
        EraseBinding(crouch, "<Gamepad>/buttonEast");

        var grenade = player.FindAction("Grenade") ?? player.AddAction("Grenade", InputActionType.Button);
        Ensure(grenade, "<Keyboard>/l", "Keyboard&Mouse");
        Ensure(grenade, "<Gamepad>/buttonEast", "Gamepad");

        var sys = asset.FindActionMap("System") ?? asset.AddActionMap("System");
        var start = sys.FindAction("Start") ?? sys.AddAction("Start", InputActionType.Button);
        Ensure(start, "<Keyboard>/enter", "Keyboard&Mouse");
        Ensure(start, "<Gamepad>/start", "Gamepad");
        var pause = sys.FindAction("Pause") ?? sys.AddAction("Pause", InputActionType.Button);
        Ensure(pause, "<Keyboard>/escape", "Keyboard&Mouse");
        Ensure(pause, "<Gamepad>/start", "Gamepad");

        File.WriteAllText(InputPath, asset.ToJson());
        AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);

        // report
        var sb = new StringBuilder("input: ");
        var re = InputActionAsset.FromJson(File.ReadAllText(InputPath));
        foreach (var (m, a) in new[] { ("Player", "Attack"), ("Player", "Jump"), ("Player", "Crouch"), ("Player", "Grenade"), ("System", "Start"), ("System", "Pause") })
        {
            sb.Append(m + "/" + a + "=[");
            foreach (var b in re.FindActionMap(m).FindAction(a).bindings) if (!b.isComposite && !b.isPartOfComposite) sb.Append(b.path + ";");
            sb.Append("] ");
        }
        return sb.ToString();
    }

    // ---------------------------------------------------------------- TMP
    public static string Tmp()
    {
        var sb = new StringBuilder();
        if (!Directory.Exists("Assets/TextMesh Pro"))
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            sb.Append("TMP essentials imported; ");
        }
        else sb.Append("TMP essentials already present; ");

        Directory.CreateDirectory("Assets/_Project/UI/Fonts");
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontSrc);
            if (font == null) return sb + "FONT NOT FOUND " + FontSrc;
            var fa = TMP_FontAsset.CreateFontAsset(font, 32, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = "PressStart2P SDF";
            AssetDatabase.CreateAsset(fa, FontAssetPath);
            fa.material.name = "PressStart2P SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            for (int i = 0; i < fa.atlasTextures.Length; i++) { fa.atlasTextures[i].name = "PressStart2P SDF Atlas" + (i == 0 ? "" : i.ToString()); AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa); }
            var ascii = new StringBuilder();
            for (char c = (char)32; c < 127; c++) ascii.Append(c);
            ascii.Append(" éèàç×•♥");
            fa.TryAddCharacters(ascii.ToString(), out string missing);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            existing = fa;
            sb.Append("font asset created (missing glyphs: '" + missing + "'); ");
        }
        // project-wide default TMP font
        var settings = TMP_Settings.instance;
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop != null) { prop.objectReferenceValue = existing; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); sb.Append("TMP default font = PressStart2P"); }
        }
        return sb.ToString();
    }
}
