using System;
using System.Collections.Generic;
using MetalSlugX.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ImportPixelSoldier
{
    private const string Sheet = "Assets/_Project/Art/Sprites/Characters/TacticalSoldier.png";
    private const string Folder = "Assets/_Project/Art/Animations/PixelSoldier";
    private const string Prefab = "Assets/_Project/Prefabs/Player/Player.prefab";
    private const string Data = "Assets/_Project/Data/Player/PlayerData_Rhea.asset";
    private const string Override = Folder + "/PixelSoldier.overrideController";

    public static string Run()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play mode before importing the character.");

        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Run PrepareTacticalSoldier.py first.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 92;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var ids = new Dictionary<string, GUID>();
        foreach (var rect in provider.GetSpriteRects()) ids[rect.name] = rect.spriteID;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
        var rects = new SpriteRect[82];
        var pairs = new List<SpriteNameFileIdPair>();
        for (int i = 0; i < rects.Length; i++)
        {
            string name = "tactical_" + i.ToString("D2");
            rects[i] = new SpriteRect
            {
                name = name,
                rect = new Rect(i % 8 * 160, texture.height - (i / 8 + 1) * 180, 160, 180),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 6f / 180f),
                spriteID = ids.TryGetValue(name, out var id) ? id : GUID.Generate()
            };
            pairs.Add(new SpriteNameFileIdPair(name, rects[i].spriteID));
        }
        provider.SetSpriteRects(rects);
        var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameProvider == null) throw new InvalidOperationException("Sprite name provider unavailable.");
        nameProvider.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.SaveAndReimport();

        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Sheet))
            if (asset is Sprite sprite) sprites.Add(sprite.name, sprite);
        if (sprites.Count != 82) throw new InvalidOperationException("Expected exactly 82 tactical sprite frames.");

        EnsureFolder(Folder);
        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (prefabAsset == null) throw new InvalidOperationException("Player prefab missing.");
        var animator = prefabAsset.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.runtimeAnimatorController == null)
            throw new InvalidOperationException("Player animator/controller missing.");
        const string controllerPath = Folder + "/PixelSoldier.controller";
        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (source == null)
        {
            if (!AssetDatabase.CopyAsset("Assets/_Project/Art/Animations/AC_Player.controller", controllerPath))
                throw new InvalidOperationException("Could not copy the player controller.");
            source = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        }
        ConfigureLocomotion(source);
        ConfigureAimTransitions(source);
        ConfigureActions(source);
        var layers = source.layers;
        if (layers.Length != 2) throw new InvalidOperationException("Expected player locomotion and action layers.");
        layers[1].defaultWeight = 0f;
        source.layers = layers;
        foreach (var child in layers[1].stateMachine.states)
        {
            var state = child.state;
            ActionLayerWeight behaviour = null;
            foreach (var existing in state.behaviours)
                if (existing is ActionLayerWeight weight) behaviour = weight;
            if (behaviour == null) behaviour = state.AddStateMachineBehaviour<ActionLayerWeight>();
            var settings = new SerializedObject(behaviour);
            settings.FindProperty("_weight").floatValue = state.name == "Empty" || state.name == "Shoot" ? 0f : 1f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(source);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Override);
        if (controller == null)
        {
            controller = new AnimatorOverrideController(source);
            AssetDatabase.CreateAsset(controller, Override);
        }
        else controller.runtimeAnimatorController = source;

        var slots = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(slots);
        for (int i = 0; i < slots.Count; i++)
        {
            var original = slots[i].Key;
            int[] frames;
            switch (original.name)
            {
                case "Player_Idle": frames = new[] { 54, 55, 56, 57, 58, 59, 60, 61 }; break;
                case "Player_Walk": frames = new[] { 5, 6, 7, 8, 9, 10 }; break;
                case "Player_Run": frames = new[] { 11, 12, 13, 14, 15 }; break;
                case "Player_WalkAimUp": frames = new[] { 70, 71, 72, 73, 74, 75 }; break;
                case "Player_RunAimUp": frames = new[] { 76, 77, 78, 79, 80, 81 }; break;
                case "Player_Jump": frames = new[] { 31, 32, 33, 34 }; break;
                case "Player_JumpAimUp": frames = new[] { 62 }; break;
                case "Player_JumpAimDown": frames = new[] { 19 }; break;
                case "Player_Crouch": frames = new[] { 27, 28, 29, 30 }; break;
                case "Player_AimUp": frames = new[] { 62, 63, 64, 65, 66, 67, 68, 69 }; break;
                case "Player_Death": frames = new[] { 40, 42, 43, 44 }; break;
                case "Player_ShootKick": frames = null; break;
                case "Player_Fire": frames = new[] { 23, 24 }; break;
                case "Player_Land": frames = new[] { 35, 36 }; break;
                case "Player_Knife": frames = new[] { 45, 46, 47 }; break;
                case "Player_Throw": frames = new[] { 48, 49, 50, 51, 52, 53 }; break;
                default: throw new InvalidOperationException("Unmapped player animation: " + original.name);
            }
            var clip = CreateClip(original, frames, sprites);
            slots[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, clip);
        }
        controller.ApplyOverrides(slots);
        EditorUtility.SetDirty(controller);

        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Data);
        if (data == null) throw new InvalidOperationException("PlayerData missing.");
        Undo.RecordObject(data, "Assign pixel soldier visuals");
        var serialized = new SerializedObject(data);
        serialized.FindProperty("visualOverride").objectReferenceValue = controller;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);

        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var view = root.GetComponent<AnimatorCharacterView>();
            if (view == null) throw new InvalidOperationException("Player view missing.");
            var viewData = new SerializedObject(view);
            viewData.FindProperty("overrideController").objectReferenceValue = controller;
            viewData.ApplyModifiedPropertiesWithoutUndo();
            var rigAnimator = root.GetComponentInChildren<Animator>(true);
            rigAnimator.runtimeAnimatorController = controller;
            rigAnimator.GetComponent<SpriteRenderer>().sprite = sprites["tactical_54"];
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "Imported 82 tactical sprites; replaced " + slots.Count + " player animation slots. Physics unchanged.";
    }

    private static AnimationClip CreateClip(AnimationClip original, int[] frames,
        Dictionary<string, Sprite> sprites)
    {
        string path = Folder + "/" + original.name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        EditorUtility.CopySerialized(original, clip);
        clip.name = original.name;
        if (frames == null)
        {
            // Keep firing as recoil only, so its action layer cannot freeze the legs.
            EditorUtility.SetDirty(clip);
            return clip;
        }
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        bool locomotion = original.name == "Player_Run" || original.name == "Player_RunAimUp" ||
            original.name == "Player_Walk" || original.name == "Player_WalkAimUp";
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        bool loop = locomotion || original.name == "Player_Idle" || original.name == "Player_AimUp";
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        float duration = locomotion ? frames.Length / (original.name == "Player_RunAimUp" ? 12f : 10f) :
            original.name == "Player_Idle" || original.name == "Player_AimUp" ? 1.2f :
            original.name == "Player_Land" ? 0.18f :
            original.name == "Player_Fire" ? 0.2f : Mathf.Max(original.length, 0.18f);
        if (original.name == "Player_Death")
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                AnimationUtility.SetEditorCurve(clip, binding, null);
        }
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i * duration / frames.Length,
                value = sprites["tactical_" + frames[i].ToString("D2")]
            };
        keys[frames.Length] = new ObjectReferenceKeyframe
        {
            time = duration, value = loop ? keys[0].value : keys[frames.Length - 1].value
        };
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip SourceClip(string name)
    {
        string path = Folder + "/Source_" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.name = name;
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void ConfigureLocomotion(AnimatorController controller)
    {
        var machine = controller.layers[0].stateMachine;
        var walk = SourceClip("Player_Walk");
        var walkUp = SourceClip("Player_WalkAimUp");
        int states = 0;
        foreach (var entry in machine.states)
        {
            bool up = entry.state.name == "RunUp";
            if (entry.state.name != "Run" && !up) continue;
            states++;
            if (entry.state.motion is BlendTree) continue;
            var tree = new BlendTree
            {
                name = up ? "TacticalAimLocomotion" : "TacticalLocomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(up ? walkUp : walk, 1f);
            tree.AddChild(entry.state.motion, 5f);
            entry.state.motion = tree;
        }
        if (states != 2) throw new InvalidOperationException("Player Run/RunUp states missing.");
    }

    private static void ConfigureAimTransitions(AnimatorController controller)
    {
        foreach (var transition in controller.layers[0].stateMachine.anyStateTransitions)
        {
            string target = transition.destinationState.name;
            if (target != "Idle" && target != "Run" && target != "Jump") continue;
            AddAimExclusion(transition, 1);
            if (target == "Jump") AddAimExclusion(transition, 2);
        }
    }

    private static void AddAimExclusion(AnimatorStateTransition transition, int aim)
    {
        foreach (var condition in transition.conditions)
            if (condition.parameter == "Aim" && condition.mode == AnimatorConditionMode.NotEqual &&
                condition.threshold == aim) return;
        transition.AddCondition(AnimatorConditionMode.NotEqual, aim, "Aim");
    }

    private static void ConfigureActions(AnimatorController controller)
    {
        var machine = controller.layers[1].stateMachine;
        AnimatorState empty = null, shoot = null, fire = null, land = null;
        foreach (var entry in machine.states)
        {
            switch (entry.state.name)
            {
                case "Empty": empty = entry.state; break;
                case "Shoot": shoot = entry.state; break;
                case "ShootIdle": fire = entry.state; break;
                case "Land": land = entry.state; break;
            }
        }
        if (empty == null || shoot == null) throw new InvalidOperationException("Player action states missing.");
        if (fire == null)
        {
            fire = machine.AddState("ShootIdle");
            fire.writeDefaultValues = false;
            fire.motion = SourceClip("Player_Fire");
            var start = empty.AddTransition(fire);
            start.hasExitTime = false;
            start.duration = 0f;
            start.AddCondition(AnimatorConditionMode.If, 0f, "Fire");
            start.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            start.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            start.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
            start.AddCondition(AnimatorConditionMode.Equals, 0f, "Aim");
            var ordered = new List<AnimatorStateTransition>(empty.transitions);
            ordered.Remove(start);
            ordered.Insert(0, start);
            empty.transitions = ordered.ToArray();
            var moving = fire.AddTransition(shoot);
            moving.hasExitTime = false;
            moving.duration = 0f;
            moving.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var finish = fire.AddTransition(empty);
            finish.hasExitTime = true;
            finish.exitTime = 1f;
            finish.duration = 0f;
        }
        if (land == null)
        {
            controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);
            land = machine.AddState("Land");
            land.writeDefaultValues = false;
            land.motion = SourceClip("Player_Land");
            var start = empty.AddTransition(land);
            start.hasExitTime = false;
            start.duration = 0f;
            start.AddCondition(AnimatorConditionMode.If, 0f, "Land");
            start.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            var finish = land.AddTransition(empty);
            finish.hasExitTime = true;
            finish.exitTime = 1f;
            finish.duration = 0f;
        }
        fire.motion = SourceClip("Player_Fire");
        land.motion = SourceClip("Player_Land");
        foreach (var entry in machine.states)
        {
            if (entry.state == empty) continue;
            bool exists = false;
            foreach (var transition in entry.state.transitions)
                foreach (var condition in transition.conditions)
                    if (condition.parameter == "Dead") exists = true;
            if (exists) continue;
            var dead = entry.state.AddTransition(empty);
            dead.hasExitTime = false;
            dead.duration = 0f;
            dead.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/');
        string parent = path.Substring(0, split);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
    }
}
