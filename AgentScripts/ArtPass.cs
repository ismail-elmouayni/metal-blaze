// S8 art pass: wires real art, animation clips, flash material, pixel font, audio clips and the Medina dressing into the
// content produced by the programmer's builders. RUN ORDER: Build.All (AgentScripts/Build.cs) -> ArtPass.All.
// The builders overwrite prefabs/scenes in place, so after every Build.Prefabs / Build.Scenes re-run ArtPass.Prefabs/Stage/Title
// (or simply ArtPass.All; every step is idempotent).
//   unity command script run --file AgentScripts/ArtPass.cs --entry ArtPass.All
// Prerequisite art: python AgentScripts/PlaceholderArt/gen_art2.py (original pixel art), AgentScripts/SpriteSetup.cs (S2).
using System;
using System.Collections.Generic;
using System.IO;
using MetalSlugX.Core;
using MetalSlugX.Pickups;
using MetalSlugX.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static MetalSlugX.EditorTools.BuilderUtil;

public static class ArtPass
{
    const string Art = "Assets/_Project/Art/Sprites/";
    const string AnimFolder = "Assets/_Project/Art/Animations";
    const string ClipFolder = AnimFolder + "/Clips";
    const string MatFolder = "Assets/_Project/Art/Materials";
    const string FontPath = "Assets/_Project/UI/Fonts/PressStart2P SDF.asset";
    const string Heroine = Art + "Characters/Heroine.png";
    const string Grunt = Art + "Characters/Grunt_Legion.png";
    const string Mech = Art + "Characters/Mech_Legion.png";
    const string Tank = Art + "Characters/Tank_Legion.png";
    const string Prisoner = Art + "Characters/Prisoner.png";
    const string Adobe = "Assets/ThirdParty/OGA_LPCAdobeTown/adobe-2.png";
    const string Prefabs = "Assets/_Project/Prefabs/";
    const string Data = "Assets/_Project/Data/";

    public static int All()
    {
        ResetErrors();
        Import();
        Materials();
        Animations();
        Prefab();
        Ui();
        Audio();
        Stage();
        Title();
        AssetDatabase.SaveAssets();
        Log($"ArtPass done, errors: {Errors}");
        return Errors;
    }

    // =====================================================================================================
    // helpers
    // =====================================================================================================
    static Sprite S(string path, string name = null)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp && (name == null || sp.name == name)) return sp;
        Error($"sprite not found: {path} {name}");
        return null;
    }

    static Sprite[] Frames(string path, string prefix, int from, int to, string suffix = "")
    {
        var list = new List<Sprite>();
        for (int i = from; i <= to; i++) list.Add(S(path, prefix + i + suffix));
        return list.ToArray();
    }

    static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

    static TextureImporter Pixelize(string path, int ppu = 32, FilterMode filter = FilterMode.Point)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = filter;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 4096;
        return imp;
    }

    // =====================================================================================================
    // 1. import + slicing of the new art
    // =====================================================================================================
    public static int Import()
    {
        AssetDatabase.Refresh();
        var C = new Vector2(0.5f, 0.5f);
        foreach (var f in new[]
        {
            "Projectiles/Bullet_Player", "Projectiles/Bullet_Enemy", "Projectiles/Pellet", "Projectiles/Rocket", "Projectiles/Grenade_Player",
            "Projectiles/Grenade_Enemy", "Projectiles/Shell_Boss", "VFX/ShellMarker", "VFX/Casing", "UI/Icon_Prisoner", "UI/Icon_Life",
            "Pickups/Icon_HeavyMG", "Pickups/Icon_Shotgun", "Pickups/Icon_Rocket", "Pickups/Icon_Grenades", "Pickups/Icon_Fruit",
            "Pickups/Icon_Saffron", "Pickups/Icon_GoldLantern", "Pickups/Icon_Medal", "Pickups/Icon_1Up"
        })
            Single(Art + f + ".png", C);

        Grid(Art + "VFX/MuzzleFlash.png", 24, 16, 3, 1, "muzzle", new Vector2(0f, 0.5f));
        Grid(Art + "VFX/HitSpark.png", 16, 16, 3, 1, "spark", C);
        Grid(Art + "VFX/Dust.png", 24, 24, 5, 1, "dust", new Vector2(0.5f, 0f));
        Grid(Art + "VFX/SpiceCloud.png", 32, 32, 5, 1, "spice", new Vector2(0.5f, 0f));
        Grid(Art + "VFX/Explosion.png", 100, 100, 10, 5, "expl", new Vector2(0.5f, 0.3f), 40, FilterMode.Bilinear);
        Grid(Art + "Characters/Prisoner.png", 32, 44, 4, 2, "prisoner", new Vector2(0.5f, 0f));
        Grid(Tank, 32, 32, 11, 1, "tank", new Vector2(0.5f, 0f));
        AssetDatabase.SaveAssets();
        Log("ArtPass.Import done");
        return Errors;
    }

    static void Single(string path, Vector2 pivot)
    {
        var imp = Pixelize(path);
        imp.spriteImportMode = SpriteImportMode.Single;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        imp.SetTextureSettings(s);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
    }

    static void Grid(string path, int cw, int ch, int cols, int rows, string prefix, Vector2 pivot, int ppu = 32, FilterMode filter = FilterMode.Point)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = Pixelize(path, ppu, filter);
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        var tex = Load<Texture2D>(path);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var existing = new Dictionary<string, GUID>();
        foreach (var r in dp.GetSpriteRects()) existing[r.name] = r.spriteID;
        var rects = new List<SpriteRect>();
        for (int i = 0; i < cols * rows; i++)
        {
            int c = i % cols, r = i / cols;
            string n = prefix + "_" + i;
            rects.Add(new SpriteRect
            {
                name = n,
                rect = new Rect(c * cw, tex.height - (r + 1) * ch, cw, ch),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = existing.TryGetValue(n, out var id) ? id : GUID.Generate()
            });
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
    }

    // =====================================================================================================
    // 2. flash material
    // =====================================================================================================
    static Material _flash;

    public static int Materials()
    {
        EnsureFolder(MatFolder);
        AssetDatabase.ImportAsset(MatFolder + "/SpriteFlash.shader", ImportAssetOptions.ForceSynchronousImport);
        var shader = Shader.Find("MetalBlitz/SpriteFlash");
        if (shader == null) { Error("shader MetalBlitz/SpriteFlash not found (check console for shader compile errors)"); return Errors; }
        string path = MatFolder + "/SpriteFlash.mat";
        var m = Load<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetColor("_FlashColor", Color.white);
        EditorUtility.SetDirty(m);
        _flash = m;
        Log("ArtPass.Materials done");
        return Errors;
    }

    // =====================================================================================================
    // 3. animation clips + controllers
    // =====================================================================================================
    struct Curve { public string Path; public Type Type; public string Prop; public AnimationCurve C; }

    static Curve Cv(string prop, Type type, params (float t, float v)[] keys)
    {
        var c = new AnimationCurve();
        foreach (var k in keys) c.AddKey(new Keyframe(k.t, k.v) { inTangent = 0, outTangent = 0 });
        return new Curve { Path = "", Type = type, Prop = prop, C = c };
    }

    static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop, params Curve[] extra)
    {
        EnsureFolder(ClipFolder);
        string p = $"{ClipFolder}/{name}.anim";
        var clip = Load<AnimationClip>(p);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, p); }
        else
        {
            clip.ClearCurves();
            foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip)) AnimationUtility.SetObjectReferenceCurve(clip, b, null);
        }
        clip.frameRate = 60f;
        if (frames != null && frames.Length > 0)
        {
            var kfs = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) kfs[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            kfs[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = loop ? frames[0] : frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), kfs);
        }
        foreach (var e in extra)
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(e.Path, e.Type, e.Prop), e.C);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.loopBlendPositionXZ = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController Controller(string name, bool resetLayers = true)
    {
        EnsureFolder(AnimFolder);
        string path = $"{AnimFolder}/{name}.controller";
        var c = Load<AnimatorController>(path);
        if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(path);
        if (resetLayers)
        {
            while (c.layers.Length > 1) c.RemoveLayer(c.layers.Length - 1);
            var sm = c.layers[0].stateMachine;
            foreach (var s in sm.states) sm.RemoveState(s.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (var t in sm.entryTransitions) sm.RemoveEntryTransition(t);
        }
        return c;
    }

    static void Param(AnimatorController c, string n, AnimatorControllerParameterType t)
    {
        foreach (var p in c.parameters) if (p.name == n) return;
        c.AddParameter(n, t);
    }

    static AnimatorState St(AnimatorStateMachine sm, string name, Motion motion, int x, int y, bool writeDefaults = true)
    {
        var s = sm.AddState(name, new Vector3(x * 200, y * 60, 0));
        s.motion = motion;
        s.writeDefaultValues = writeDefaults;
        return s;
    }

    static AnimatorStateTransition Any(AnimatorStateMachine sm, AnimatorState to, params (AnimatorConditionMode m, float v, string p)[] conds)
    {
        var t = sm.AddAnyStateTransition(to);
        t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
        foreach (var c in conds) t.AddCondition(c.m, c.v, c.p);
        return t;
    }

    static AnimatorStateTransition Go(AnimatorState from, AnimatorState to, bool exit, float exitTime, params (AnimatorConditionMode m, float v, string p)[] conds)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = exit; t.exitTime = exitTime; t.duration = 0f;
        foreach (var c in conds) t.AddCondition(c.m, c.v, c.p);
        return t;
    }

    const AnimatorConditionMode IF = AnimatorConditionMode.If, IFNOT = AnimatorConditionMode.IfNot,
        GT = AnimatorConditionMode.Greater, LT = AnimatorConditionMode.Less, EQ = AnimatorConditionMode.Equals;

    /// <summary>Action layer (override, write defaults off): Empty + one-shot clips fired by triggers. Does not touch layer 0.</summary>
    static void ActionLayer(AnimatorController c, params (string state, AnimationClip clip, string[] triggers)[] actions)
    {
        c.AddLayer("Action");
        var layers = c.layers;
        layers[layers.Length - 1].defaultWeight = 1f;
        c.layers = layers;
        var sm = c.layers[c.layers.Length - 1].stateMachine;
        var empty = St(sm, "Empty", null, 0, 0, false);
        sm.defaultState = empty;
        int i = 1;
        foreach (var a in actions)
        {
            var s = St(sm, a.state, a.clip, 2, i++, false);
            foreach (var trig in a.triggers) Go(empty, s, false, 0f, (IF, 0, trig));
            Go(s, empty, true, 1f);
        }
    }

    static AnimationClip _playerDeath;

    public static int Animations()
    {
        EnsureFolder(ClipFolder);
        string[] hero = { Heroine };

        // ---------------- player (heroine) ----------------
        var idle = Clip("Player_Idle", new[] { S(Heroine, "heroine_stand_r") }, 1, true);
        var run = Clip("Player_Run", Frames(Heroine, "heroine_run_r_", 0, 7), 14, true);
        var jump = Clip("Player_Jump", new[] { S(Heroine, "heroine_jump_r") }, 1, true);
        var crouch = Clip("Player_Crouch", new[] { S(Heroine, "heroine_crouch_r") }, 1, true);
        var idleUp = Clip("Player_AimUp", new[] { S(Heroine, "heroine_aimstand_a_2") }, 1, true);
        var runUp = Clip("Player_RunAimUp", Frames(Heroine, "heroine_runaim_a1_", 0, 7), 14, true);
        var jumpUp = Clip("Player_JumpAimUp", new[] { S(Heroine, "heroine_aimstand_a_3") }, 1, true);
        var jumpDown = Clip("Player_JumpAimDown", new[] { S(Heroine, "heroine_aimstand_b_1") }, 1, true);
        // death: knockback hop + flicker (no dedicated death frames in the sheet); only the sprite changes, so Rebind is always safe
        var death = Clip("Player_Death", new[] { S(Heroine, "heroine_hurt_r"), S(Heroine, "heroine_hurt_r"), S(Heroine, "heroine_crouch_r"), S(Heroine, "heroine_crouch_r") }, 6, false,
            Cv("m_Color.a", typeof(SpriteRenderer), (0f, 1f), (0.08f, 0.3f), (0.16f, 1f), (0.24f, 0.3f), (0.32f, 1f), (0.4f, 0.3f), (0.48f, 1f), (0.56f, 0.3f), (0.64f, 1f)),
            Cv("m_LocalPosition.y", typeof(Transform), (0f, 0f), (0.12f, 0.45f), (0.3f, 0f), (0.38f, 0.12f), (0.46f, 0f)),
            Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.12f, -0.3f), (0.3f, -0.6f), (0.46f, -0.7f)));
        _playerDeath = death;
        var shoot = Clip("Player_ShootKick", null, 1, false, Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.03f, -0.07f), (0.10f, 0f)));
        var knife = Clip("Player_Knife", new[] { S(Heroine, "heroine_aimstand_b_0"), S(Heroine, "heroine_aimstand_b_0"), S(Heroine, "heroine_stand_r") }, 14, false,
            Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.07f, 0.28f), (0.2f, 0f)));
        var thr = Clip("Player_Throw", new[] { S(Heroine, "heroine_aimstand_a_1"), S(Heroine, "heroine_aimstand_a_0"), S(Heroine, "heroine_stand_r") }, 12, false);

        var ac = Controller("AC_Player");
        foreach (var p in new[] { ("Speed", AnimatorControllerParameterType.Float), ("Grounded", AnimatorControllerParameterType.Bool), ("VelocityY", AnimatorControllerParameterType.Float),
            ("Crouch", AnimatorControllerParameterType.Bool), ("Aim", AnimatorControllerParameterType.Int), ("Fire", AnimatorControllerParameterType.Trigger),
            ("Melee", AnimatorControllerParameterType.Trigger), ("Throw", AnimatorControllerParameterType.Trigger), ("Dead", AnimatorControllerParameterType.Bool) })
            Param(ac, p.Item1, p.Item2);
        var sm = ac.layers[0].stateMachine;
        var sIdle = St(sm, "Idle", idle, 0, 0); var sRun = St(sm, "Run", run, 1, 0); var sJump = St(sm, "Jump", jump, 2, 0);
        var sCrouch = St(sm, "Crouch", crouch, 0, 1); var sIdleUp = St(sm, "IdleUp", idleUp, 1, 1); var sRunUp = St(sm, "RunUp", runUp, 2, 1);
        var sJumpUp = St(sm, "JumpUp", jumpUp, 0, 2); var sJumpDown = St(sm, "JumpDown", jumpDown, 1, 2); var sDeath = St(sm, "Death", death, 2, 2);
        sm.defaultState = sIdle;
        Any(sm, sDeath, (IF, 0, "Dead"));
        Any(sm, sCrouch, (IFNOT, 0, "Dead"), (IF, 0, "Grounded"), (IF, 0, "Crouch"));
        Any(sm, sJumpUp, (IFNOT, 0, "Dead"), (IFNOT, 0, "Grounded"), (EQ, 1, "Aim"));
        Any(sm, sJumpDown, (IFNOT, 0, "Dead"), (IFNOT, 0, "Grounded"), (EQ, 2, "Aim"));
        Any(sm, sJump, (IFNOT, 0, "Dead"), (IFNOT, 0, "Grounded"));
        Any(sm, sRunUp, (IFNOT, 0, "Dead"), (IF, 0, "Grounded"), (IFNOT, 0, "Crouch"), (GT, 0.1f, "Speed"), (EQ, 1, "Aim"));
        Any(sm, sIdleUp, (IFNOT, 0, "Dead"), (IF, 0, "Grounded"), (IFNOT, 0, "Crouch"), (LT, 0.1f, "Speed"), (EQ, 1, "Aim"));
        Any(sm, sRun, (IFNOT, 0, "Dead"), (IF, 0, "Grounded"), (IFNOT, 0, "Crouch"), (GT, 0.1f, "Speed"));
        Any(sm, sIdle, (IFNOT, 0, "Dead"), (IF, 0, "Grounded"), (IFNOT, 0, "Crouch"), (LT, 0.1f, "Speed"));
        ActionLayer(ac, ("Shoot", shoot, new[] { "Fire" }), ("Knife", knife, new[] { "Melee" }), ("Throw", thr, new[] { "Throw" }));
        EditorUtility.SetDirty(ac);

        // ---------------- legion grunt (rifleman + grenadier) ----------------
        var eIdle = Clip("Enemy_Idle", new[] { S(Grunt, "grunt_stand_r") }, 1, true);
        var eRun = Clip("Enemy_Run", Frames(Grunt, "grunt_run_r_", 0, 7), 12, true);
        var eTele = Clip("Enemy_Telegraph", new[] { S(Grunt, "grunt_stand_r"), S(Grunt, "grunt_crouch_r") }, 10, true);
        var eShoot = Clip("Enemy_Shoot", null, 1, false, Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.03f, -0.1f), (0.14f, 0f)));
        var eThrow = Clip("Enemy_Throw", new[] { S(Grunt, "grunt_jump_r"), S(Grunt, "grunt_crouch_r"), S(Grunt, "grunt_stand_r") }, 9, false);
        var eDeathA = Clip("Enemy_Death_A", new[] { S(Grunt, "grunt_hurt_r"), S(Grunt, "grunt_hurt_r"), S(Grunt, "grunt_crouch_r"), S(Grunt, "grunt_crouch_r") }, 7, false,
            Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.15f, -0.35f), (0.45f, -0.5f)),
            Cv("m_LocalPosition.y", typeof(Transform), (0f, 0f), (0.1f, 0.35f), (0.25f, 0f)),
            Cv("m_Color.a", typeof(SpriteRenderer), (0f, 1f), (0.4f, 1f), (0.5f, 0.35f), (0.6f, 1f), (0.7f, 0.35f), (0.8f, 1f)));
        var eDeathB = Clip("Enemy_Death_B", new[] { S(Grunt, "grunt_jump_r"), S(Grunt, "grunt_hurt_r"), S(Grunt, "grunt_hurt_r"), S(Grunt, "grunt_crouch_r") }, 6, false,
            Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.2f, -0.55f), (0.5f, -0.7f)),
            Cv("m_LocalPosition.y", typeof(Transform), (0f, 0f), (0.12f, 0.6f), (0.3f, 0f)),
            Cv("m_Color.a", typeof(SpriteRenderer), (0f, 1f), (0.45f, 1f), (0.55f, 0.35f), (0.65f, 1f), (0.75f, 0.35f), (0.85f, 1f)));
        BuildEnemyController("AC_Enemy", eIdle, eRun, eTele, eShoot, eThrow, eDeathA, eDeathB);

        // ---------------- gatling cart (override of AC_Enemy) ----------------
        var cIdle = Clip("Cart_Idle", Frames(Tank, "tank_", 0, 3), 4, true);
        var cRun = Clip("Cart_Roll", Frames(Tank, "tank_", 0, 3), 10, true);
        var cTele = Clip("Cart_Telegraph", new[] { S(Tank, "tank_0"), S(Tank, "tank_4"), S(Tank, "tank_0"), S(Tank, "tank_4") }, 10, true);
        var cShoot = Clip("Cart_Fire", Frames(Tank, "tank_", 4, 10), 24, false, Cv("m_LocalPosition.x", typeof(Transform), (0f, 0f), (0.03f, -0.08f), (0.12f, 0f)));
        var cDeath = Clip("Cart_Death", new[] { S(Tank, "tank_7"), S(Tank, "tank_8"), S(Tank, "tank_9"), S(Tank, "tank_10") }, 8, false,
            Cv("m_Color.a", typeof(SpriteRenderer), (0f, 1f), (0.3f, 0.5f), (0.4f, 1f), (0.6f, 0.5f), (0.75f, 1f)));
        var aocCart = Override("AC_Enemy_Cart", "AC_Enemy", new Dictionary<AnimationClip, AnimationClip>
        {
            { eIdle, cIdle }, { eRun, cRun }, { eTele, cTele }, { eShoot, cShoot }, { eThrow, cShoot }, { eDeathA, cDeath }, { eDeathB, cDeath }
        });

        // ---------------- boss (scarab crusher on the legion mech) ----------------
        var bIdle = Clip("Boss_Idle", new[] { S(Mech, "mechlegion_stand_r") }, 1, true);
        var bRun = Clip("Boss_Charge", new[] { S(Mech, "mechlegion_stand_r"), S(Mech, "mechlegion_jump_r") }, 8, true);
        var bTele = Clip("Boss_Telegraph", new[] { S(Mech, "mechlegion_stand_r"), S(Mech, "mechlegion_shoot_r0") }, 10, true,
            Cv("m_Color.g", typeof(SpriteRenderer), (0f, 1f), (0.1f, 0.6f), (0.2f, 1f)));
        var bAttack = Clip("Boss_Attack", new[] { S(Mech, "mechlegion_shoot_r0"), S(Mech, "mechlegion_shoot_r1"), S(Mech, "mechlegion_shoot_r0"), S(Mech, "mechlegion_shoot_r1") }, 16, false);
        var bDeath = Clip("Boss_Death", new[] { S(Mech, "mechlegion_jump_r"), S(Mech, "mechlegion_stand_r"), S(Mech, "mechlegion_jump_r"), S(Mech, "mechlegion_stand_r"), S(Mech, "mechlegion_jump_r") }, 8, false,
            Cv("m_Color.a", typeof(SpriteRenderer), (0f, 1f), (0.1f, 0.4f), (0.2f, 1f), (0.3f, 0.4f), (0.4f, 1f), (0.5f, 0.4f), (0.6f, 1f)));
        var bc = Controller("AC_Boss");
        foreach (var p in new[] { ("Speed", AnimatorControllerParameterType.Float), ("Telegraph", AnimatorControllerParameterType.Bool), ("Attack", AnimatorControllerParameterType.Trigger),
            ("AttackId", AnimatorControllerParameterType.Int), ("Dead", AnimatorControllerParameterType.Bool), ("Phase", AnimatorControllerParameterType.Int), ("Panic", AnimatorControllerParameterType.Bool) })
            Param(bc, p.Item1, p.Item2);
        var bsm = bc.layers[0].stateMachine;
        var bsIdle = St(bsm, "Idle", bIdle, 0, 0); var bsRun = St(bsm, "Run", bRun, 1, 0); var bsTele = St(bsm, "Telegraph", bTele, 2, 0); var bsDeath = St(bsm, "Death", bDeath, 3, 0);
        bsm.defaultState = bsIdle;
        Any(bsm, bsDeath, (IF, 0, "Dead"));
        Any(bsm, bsTele, (IFNOT, 0, "Dead"), (IF, 0, "Telegraph"));
        Any(bsm, bsRun, (IFNOT, 0, "Dead"), (IFNOT, 0, "Telegraph"), (GT, 0.5f, "Speed"));
        Any(bsm, bsIdle, (IFNOT, 0, "Dead"), (IFNOT, 0, "Telegraph"), (LT, 0.5f, "Speed"));
        ActionLayer(bc, ("Attack", bAttack, new[] { "Attack" }));
        EditorUtility.SetDirty(bc);

        // ---------------- prisoner ----------------
        var pBound = Clip("Prisoner_Bound", Frames(Prisoner, "prisoner_", 0, 1), 2, true);
        var pFreed = Clip("Prisoner_Freed", Frames(Prisoner, "prisoner_", 2, 3), 6, true);
        var pRun = Clip("Prisoner_Run", Frames(Prisoner, "prisoner_", 4, 7), 10, true, Cv("m_LocalScale.x", typeof(Transform), (0f, -1f)));
        var pc = Controller("AC_Prisoner");
        foreach (var p in new[] { ("Dead", AnimatorControllerParameterType.Bool), ("Speed", AnimatorControllerParameterType.Float) }) Param(pc, p.Item1, p.Item2);
        var psm = pc.layers[0].stateMachine;
        var psBound = St(psm, "Bound", pBound, 0, 0); var psFreed = St(psm, "Freed", pFreed, 1, 0); var psRun = St(psm, "Run", pRun, 2, 0);
        psm.defaultState = psBound;
        Go(psBound, psFreed, false, 0f, (IF, 0, "Dead"));
        Go(psFreed, psRun, true, 2f);
        EditorUtility.SetDirty(pc);

        // ---------------- title heroine ----------------
        var tIdle = Clip("Title_HeroineIdle", new[] { S(Heroine, "heroine_stand_r"), S(Heroine, "heroine_stand_r"), S(Heroine, "heroine_aimstand_b_0"), S(Heroine, "heroine_stand_r") }, 2.5f, true);
        var tc = Controller("AC_TitleHero");
        St(tc.layers[0].stateMachine, "Idle", tIdle, 0, 0);
        tc.layers[0].stateMachine.defaultState = tc.layers[0].stateMachine.states[0].state;
        EditorUtility.SetDirty(tc);

        // ---------------- VFX ----------------
        VfxController("AC_VFX_MuzzleFlash", Clip("VFX_MuzzleFlash", Frames(Art + "VFX/MuzzleFlash.png", "muzzle_", 0, 2), 45, false));
        VfxController("AC_VFX_HitSpark", Clip("VFX_HitSpark", Frames(Art + "VFX/HitSpark.png", "spark_", 0, 2), 22, false));
        VfxController("AC_VFX_Dust", Clip("VFX_Dust", Frames(Art + "VFX/Dust.png", "dust_", 0, 4), 10, false));
        VfxController("AC_VFX_SpiceCloud", Clip("VFX_SpiceCloud", Frames(Art + "VFX/SpiceCloud.png", "spice_", 0, 4), 6.5f, false));
        VfxController("AC_VFX_Explosion", Clip("VFX_Explosion", Frames(Art + "VFX/Explosion.png", "expl_", 1, 40), 80, false));

        AssetDatabase.SaveAssets();
        Log("ArtPass.Animations done");
        return Errors;
    }

    static void BuildEnemyController(string name, AnimationClip idle, AnimationClip run, AnimationClip tele, AnimationClip shoot, AnimationClip thr, AnimationClip deathA, AnimationClip deathB)
    {
        var c = Controller(name);
        foreach (var p in new[] { ("Speed", AnimatorControllerParameterType.Float), ("Telegraph", AnimatorControllerParameterType.Bool), ("Attack", AnimatorControllerParameterType.Trigger),
            ("Fire", AnimatorControllerParameterType.Trigger), ("Throw", AnimatorControllerParameterType.Trigger), ("AttackId", AnimatorControllerParameterType.Int),
            ("Dead", AnimatorControllerParameterType.Bool), ("DeathVariant", AnimatorControllerParameterType.Int) })
            Param(c, p.Item1, p.Item2);
        var sm = c.layers[0].stateMachine;
        var sIdle = St(sm, "Idle", idle, 0, 0); var sRun = St(sm, "Run", run, 1, 0); var sTele = St(sm, "Telegraph", tele, 2, 0);
        var sDeath = St(sm, "Death", deathA, 0, 1); var sDeathB = St(sm, "Death_B", deathB, 1, 1);
        sm.defaultState = sIdle;
        Any(sm, sDeathB, (IF, 0, "Dead"), (EQ, 1, "DeathVariant"));
        Any(sm, sDeath, (IF, 0, "Dead"));
        Any(sm, sTele, (IFNOT, 0, "Dead"), (IF, 0, "Telegraph"));
        Any(sm, sRun, (IFNOT, 0, "Dead"), (IFNOT, 0, "Telegraph"), (GT, 0.1f, "Speed"));
        Any(sm, sIdle, (IFNOT, 0, "Dead"), (IFNOT, 0, "Telegraph"), (LT, 0.1f, "Speed"));
        ActionLayer(c, ("Shoot", shoot, new[] { "Fire", "Attack" }), ("Throw", thr, new[] { "Throw" }));
        EditorUtility.SetDirty(c);
    }

    static AnimatorOverrideController Override(string name, string baseName, Dictionary<AnimationClip, AnimationClip> map)
    {
        string path = $"{AnimFolder}/{name}.overrideController";
        var baseCtl = Load<AnimatorController>($"{AnimFolder}/{baseName}.controller");
        var aoc = Load<AnimatorOverrideController>(path);
        if (aoc == null) { aoc = new AnimatorOverrideController(baseCtl); AssetDatabase.CreateAsset(aoc, path); }
        aoc.runtimeAnimatorController = baseCtl;
        var list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        aoc.GetOverrides(list);
        for (int i = 0; i < list.Count; i++)
            if (list[i].Key != null && map.TryGetValue(list[i].Key, out var v)) list[i] = new KeyValuePair<AnimationClip, AnimationClip>(list[i].Key, v);
        aoc.ApplyOverrides(list);
        EditorUtility.SetDirty(aoc);
        return aoc;
    }

    static void VfxController(string name, AnimationClip clip)
    {
        var c = Controller(name);
        var sm = c.layers[0].stateMachine;
        var s = St(sm, "Play", clip, 0, 0);
        sm.defaultState = s;
        EditorUtility.SetDirty(c);
    }

    // =====================================================================================================
    // 4. prefabs
    // =====================================================================================================
    static Sprite Icon(string n) => S(Art + n);

    static void WithPrefab(string rel, Action<GameObject> edit)
    {
        string path = rel.StartsWith("Assets/") ? rel : Prefabs + rel + ".prefab";
        if (Load<GameObject>(path) == null) { Error("missing prefab " + path); return; }
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        catch (Exception e) { Error($"prefab {rel}: {e}"); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static SpriteRenderer Sr(GameObject root, string path)
    {
        var t = root.transform.Find(path);
        if (t == null) { Error($"{root.name}: child {path} not found"); return null; }
        return t.GetComponent<SpriteRenderer>();
    }

    static void Fit(SpriteRenderer sr, Sprite sprite, Vector3? pos = null, float scale = 1f, Color? color = null, string layer = null, int order = 0)
    {
        if (sr == null) return;
        sr.sprite = sprite;
        sr.color = color ?? Color.white;
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        if (pos.HasValue) sr.transform.localPosition = pos.Value;
        if (layer != null) sr.sortingLayerName = layer;
        sr.sortingOrder = order;
    }

    static void Flash(GameObject root)
    {
        var hf = root.GetComponent<HitFlash>();
        if (hf != null && _flash != null) SetRef(hf, "flashMaterial", _flash);
    }

    static void AnimateSprite(SpriteRenderer sr, string controller)
    {
        var anim = sr.GetComponent<Animator>();
        if (anim == null) anim = sr.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = Load<AnimatorController>($"{AnimFolder}/{controller}.controller");
    }

    static void AddDriver(GameObject root)
    {
        if (root.GetComponent<AnimatorVelocityDriver>() == null) root.AddComponent<AnimatorVelocityDriver>();
    }

    public static int Prefab()
    {
        if (_flash == null) Materials();
        // projectiles
        foreach (var (name, sprite) in new[]
        {
            ("PRJ_PlayerBullet", "Projectiles/Bullet_Player.png"), ("PRJ_ShotgunPellet", "Projectiles/Pellet.png"), ("PRJ_Rocket", "Projectiles/Rocket.png"),
            ("PRJ_PlayerGrenade", "Projectiles/Grenade_Player.png"), ("PRJ_EnemyBullet", "Projectiles/Bullet_Enemy.png"),
            ("PRJ_EnemyGrenade", "Projectiles/Grenade_Enemy.png"), ("PRJ_BossShell", "Projectiles/Shell_Boss.png")
        })
            WithPrefab("Projectiles/" + name, r => Fit(Sr(r, "Sprite"), Icon(sprite), Vector3.zero, 1f, null, "Projectiles"));

        // vfx
        WithPrefab("VFX/VFX_MuzzleFlash", r => { var s = Sr(r, "Sprite"); Fit(s, S(Art + "VFX/MuzzleFlash.png", "muzzle_0"), Vector3.zero, 1f, null, "VFX"); AnimateSprite(s, "AC_VFX_MuzzleFlash"); });
        WithPrefab("VFX/VFX_HitSpark", r => { var s = Sr(r, "Sprite"); Fit(s, S(Art + "VFX/HitSpark.png", "spark_0"), Vector3.zero, 1f, null, "VFX"); AnimateSprite(s, "AC_VFX_HitSpark"); });
        WithPrefab("VFX/VFX_Dust", r => { var s = Sr(r, "Sprite"); Fit(s, S(Art + "VFX/Dust.png", "dust_0"), Vector3.zero, 1f, null, "VFX"); AnimateSprite(s, "AC_VFX_Dust"); });
        WithPrefab("VFX/VFX_SpiceCloud", r => { var s = Sr(r, "Sprite"); Fit(s, S(Art + "VFX/SpiceCloud.png", "spice_0"), Vector3.zero, 1f, null, "VFX"); AnimateSprite(s, "AC_VFX_SpiceCloud"); });
        WithPrefab("VFX/VFX_Casing", r => Fit(Sr(r, "Sprite"), Icon("VFX/Casing.png"), Vector3.zero, 1f, null, "VFX"));
        WithPrefab("VFX/VFX_ShellMarker", r => Fit(Sr(r, "Sprite"), Icon("VFX/ShellMarker.png"), Vector3.zero, 1.2f, null, "VFX"));
        WithPrefab("VFX/VFX_ExplosionSmall", r => { var s = Sr(r, "Flash"); Fit(s, S(Art + "VFX/Explosion.png", "expl_10"), Vector3.zero, 1f, null, "VFX"); AnimateSprite(s, "AC_VFX_Explosion"); });
        WithPrefab("VFX/VFX_ExplosionLarge", r => { var s = Sr(r, "Flash"); Fit(s, S(Art + "VFX/Explosion.png", "expl_10"), Vector3.zero, 1.8f, null, "VFX"); AnimateSprite(s, "AC_VFX_Explosion"); });

        // pickups (sprite is assigned from PickupData at runtime; prefab just gets neutral colour/scale)
        WithPrefab("Pickups/Pickup", r => Fit(Sr(r, "Sprite"), Icon("Pickups/Icon_Medal.png"), Vector3.zero, 1f, null, "Props", 5));
        foreach (var (asset, icon) in new[]
        {
            ("Pickup_HeavyMG", "Icon_HeavyMG"), ("Pickup_Shotgun", "Icon_Shotgun"), ("Pickup_Rocket", "Icon_Rocket"), ("Pickup_GrenadeBox", "Icon_Grenades"),
            ("Pickup_Fruit", "Icon_Fruit"), ("Pickup_Saffron", "Icon_Saffron"), ("Pickup_GoldLantern", "Icon_GoldLantern"), ("Pickup_Medal", "Icon_Medal"), ("Pickup_1Up", "Icon_1Up")
        })
        {
            var d = Load<PickupData>($"{Data}Pickups/{asset}.asset");
            if (d == null) { Error("missing pickup data " + asset); continue; }
            SetRef(d, "sprite", Icon("Pickups/" + icon + ".png"));
        }

        // level
        WithPrefab("Level/Prisoner", r =>
        {
            var s = Sr(r, "Rig/Sprite");
            Fit(s, S(Prisoner, "prisoner_0"), Vector3.zero, 1f, null, "Characters", 2);
            AnimateSprite(s, "AC_Prisoner");
            AddDriver(r);
        });
        WithPrefab("Level/Stall", r =>
        {
            Fit(Sr(r, "Intact"), S(Art + "Props/Stall_Intact.png"), Vector3.zero, 1f, null, "Props", 1);
            Fit(Sr(r, "Broken"), S(Art + "Props/Stall_Broken.png"), Vector3.zero, 1f, null, "Props", 1);
        });
        WithPrefab("Level/Checkpoint", r =>
        {
            var l = Sr(r, "Lantern");
            Fit(l, S(Art + "Props/Lantern_Red.png"), new Vector3(0, 3.2f, 0), 1f, new Color(0.75f, 0.75f, 0.75f), "Props", 3);
            // lantern pole
            var pole = r.transform.Find("Pole");
            if (pole == null)
            {
                var go = new GameObject("Pole");
                go.transform.SetParent(r.transform, false);
                go.transform.localPosition = new Vector3(0, 1.6f, 0);
                go.transform.localScale = new Vector3(0.12f, 3.2f, 1f);
                var ps = go.AddComponent<SpriteRenderer>();
                ps.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                ps.color = new Color(0.25f, 0.18f, 0.14f);
                ps.sortingLayerName = "Props"; ps.sortingOrder = 2;
            }
        });

        // characters
        WithPrefab("Player/Player", r =>
        {
            var s = Sr(r, "Rig/Sprite");
            Fit(s, S(Heroine, "heroine_stand_r"), Vector3.zero, 1f, null, "Characters", 10);
            AnimateSprite(s, "AC_Player");
            Flash(r);
        });
        foreach (var (name, tint) in new[] { ("ENM_Rifleman", Color.white), ("ENM_Grenadier", new Color(1f, 0.8f, 0.62f)) })
            WithPrefab("Enemies/" + name, r =>
            {
                var s = Sr(r, "Rig/Sprite");
                Fit(s, S(Grunt, "grunt_stand_r"), Vector3.zero, 1f, tint, "Characters", 3);
                AnimateSprite(s, "AC_Enemy");
                AddDriver(r);
                Flash(r);
            });
        WithPrefab("Enemies/ENM_GatlingCart", r =>
        {
            var s = Sr(r, "Rig/Sprite");
            Fit(s, S(Tank, "tank_0"), Vector3.zero, 2f, null, "Characters", 3);
            AnimateSprite(s, "AC_Enemy");
            var view = r.GetComponent<AnimatorCharacterView>();
            SetRef(view, "overrideController", Load<AnimatorOverrideController>($"{AnimFolder}/AC_Enemy_Cart.overrideController"));
            AddDriver(r);
            Flash(r);
        });
        WithPrefab("Enemies/BOSS_ScarabCrusher", r =>
        {
            var s = Sr(r, "Rig/Sprite");
            Fit(s, S(Mech, "mechlegion_stand_r"), Vector3.zero, 1f, new Color(1f, 0.82f, 0.76f), "Characters", 3);
            AnimateSprite(s, "AC_Boss");
            AddDriver(r);
            Flash(r);
            var pivot = r.transform.Find("KraneEjectPivot");
            if (pivot != null) pivot.localPosition = new Vector3(0, 2.55f, 0);
            var krane = r.transform.Find("KraneEjectPivot/Krane");
            if (krane == null) krane = r.transform.Find("Rig/Krane");
            if (krane != null) Fit(krane.GetComponent<SpriteRenderer>(), S(Grunt, "grunt_crouch_r"), Vector3.zero, 1f, new Color(0.95f, 0.65f, 1f), "Characters", 4);
        });
        AssetDatabase.SaveAssets();
        Log("ArtPass.Prefab done");
        return Errors;
    }

    // =====================================================================================================
    // 5. UI font / HUD / title text
    // =====================================================================================================
    static TMP_FontAsset _font;
    static Material _fontMat;

    static void FontAssets()
    {
        _font = Load<TMP_FontAsset>(FontPath);
        if (_font == null) { Error("pixel font missing " + FontPath); return; }
        string mp = "Assets/_Project/UI/Fonts/PressStart2P SDF Outline.mat";
        _fontMat = Load<Material>(mp);
        if (_fontMat == null) { _fontMat = new Material(_font.material); AssetDatabase.CreateAsset(_fontMat, mp); }
        _fontMat.shader = _font.material.shader;
        _fontMat.mainTexture = _font.atlasTexture;
        _fontMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        _fontMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
        _fontMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.08f, 0.05f, 0.08f, 1f));
        EditorUtility.SetDirty(_fontMat);
    }

    static void StyleTexts(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            t.font = _font;
            t.fontSharedMaterial = _fontMat;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            EditorUtility.SetDirty(t);
        }
    }

    public static int Ui()
    {
        FontAssets();
        if (_font == null) return Errors;
        WithPrefab("UI/HUD", r =>
        {
            StyleTexts(r);
            // prisoner icons + life icon
            foreach (var img in r.GetComponentsInChildren<Image>(true))
                if (img.name.StartsWith("Prisoner")) { img.sprite = Icon("UI/Icon_Prisoner.png"); img.color = Color.white; img.preserveAspect = true; }
            var lives = r.transform.Find("Lives");
            if (lives != null)
            {
                var rt = (RectTransform)lives;
                rt.anchoredPosition = new Vector2(26, -30);
                var icon = r.transform.Find("LifeIcon");
                if (icon == null)
                {
                    var go = new GameObject("LifeIcon", typeof(RectTransform), typeof(Image));
                    go.layer = 5;
                    go.transform.SetParent(r.transform, false);
                    icon = go.transform;
                }
                var irt = (RectTransform)icon;
                irt.anchorMin = irt.anchorMax = new Vector2(0, 1);
                irt.pivot = new Vector2(0, 1);
                irt.anchoredPosition = new Vector2(8, -28);
                irt.sizeDelta = new Vector2(12, 12);
                var im = icon.GetComponent<Image>();
                im.sprite = Icon("UI/Icon_Life.png");
                im.raycastTarget = false;
            }
            var score = r.transform.Find("Score");
            if (score != null) ((TMP_Text)score.GetComponent<TMP_Text>()).color = new Color(1f, 0.93f, 0.55f);
        });
        WithPrefab("UI/UI_ScorePopup", StyleTexts);
        WithPrefab("Assets/_Project/Resources/Systems.prefab", StyleTexts);
        Log("ArtPass.Ui done");
        return Errors;
    }

    // =====================================================================================================
    // 6. audio clips
    // =====================================================================================================
    static AudioClip Aud(string path)
    {
        var c = Load<AudioClip>(path);
        if (c == null) Debug.LogWarning("[MetalBlitz] audio clip missing: " + path);
        return c;
    }

    static void Cue(string cue, params string[] clips)
    {
        var asset = Load<ScriptableObject>($"{Data}Audio/Cues/{cue}.asset");
        if (asset == null) { Error("missing cue " + cue); return; }
        var list = new List<UnityEngine.Object>();
        foreach (var c in clips) { var a = Aud(c); if (a != null) list.Add(a); }
        SetRefArray(asset, "clips", list);
    }

    static void SetCueVolume(string cue, float volume, float pitchMin = 0.95f, float pitchMax = 1.05f)
    {
        var asset = Load<ScriptableObject>($"{Data}Audio/Cues/{cue}.asset");
        if (asset == null) return;
        SetFloat(asset, "volume", volume);
        SetVector2(asset, "pitchRange", new Vector2(pitchMin, pitchMax));
    }

    public static int Audio()
    {
        const string G = "Assets/ThirdParty/OGA_ImpactsGunsFX/", B = "Assets/ThirdParty/OGA_Bang25/", C = "Assets/ThirdParty/OGA_100CC0SFX/",
            SF = "Assets/ThirdParty/Kenney_sci-fi-sounds/Audio/", UI = "Assets/ThirdParty/Kenney_interface-sounds/Audio/",
            DG = "Assets/ThirdParty/Kenney_digital-audio/Audio/", IM = "Assets/ThirdParty/Kenney_impact-sounds/Audio/", R = "Assets/ThirdParty/OGA_Residue/";
        Cue("SFX_Pistol", G + "Pistol 1.wav", G + "Pistol 2.wav", G + "Pistol 3.wav");
        Cue("SFX_HeavyMG", G + "Gunshot 5.wav", G + "Gunshot 6.wav", G + "Gunshot 7.wav");
        Cue("SFX_Shotgun", G + "Shotgun 1.wav", G + "Shotgun 2.wav", G + "Shotgun 3.wav");
        Cue("SFX_Rocket", B + "cannon_02.ogg", B + "cannon_03.ogg");
        Cue("SFX_GrenadeThrow", C + "plop_01.ogg", C + "plop_02.ogg");
        Cue("SFX_ExplosionSmall", B + "bang_01.ogg", B + "bang_02.ogg", B + "bang_03.ogg");
        Cue("SFX_ExplosionLarge", SF + "explosionCrunch_000.ogg", SF + "explosionCrunch_001.ogg", SF + "lowFrequency_explosion_000.ogg", C + "explosion.ogg");
        Cue("SFX_Knife", IM + "impactMetal_light_000.ogg", IM + "impactMetal_light_001.ogg");
        Cue("SFX_EnemyHit", C + "hit_01.ogg", C + "hit_02.ogg", C + "hit_03.ogg");
        Cue("SFX_EnemyDeath", G + "Impact Gun 2.wav", G + "Impact Gun 3.wav", G + "Impact Gun 4.wav");
        Cue("SFX_PlayerDeath", DG + "lowDown.ogg", DG + "phaserDown2.ogg");
        Cue("SFX_Telegraph", UI + "bong_001.ogg");
        Cue("SFX_SpinUp", SF + "spaceEngineLow_000.ogg");
        Cue("SFX_BossRev", SF + "spaceEngineLarge_000.ogg", SF + "spaceEngineLarge_001.ogg");
        Cue("SFX_Pickup", R + "ammopickup.ogg");
        Cue("SFX_Coin", R + "points.ogg");
        Cue("SFX_OneUp", DG + "powerUp5.ogg", DG + "powerUp7.ogg");
        Cue("SFX_Checkpoint", C + "bell_01.ogg", C + "bell_02.ogg");
        Cue("SFX_RescueJingle", DG + "threeTone1.ogg", DG + "powerUp11.ogg");
        Cue("SFX_StallBreak", C + "dishes_01.ogg", C + "dishes_02.ogg", C + "glass_01.ogg");
        Cue("SFX_UIMove", UI + "click_001.ogg");
        Cue("SFX_UIConfirm", UI + "confirmation_001.ogg");
        SetCueVolume("SFX_Pistol", 0.55f); SetCueVolume("SFX_HeavyMG", 0.45f, 0.9f, 1.1f); SetCueVolume("SFX_Shotgun", 0.7f);
        SetCueVolume("SFX_Rocket", 0.7f); SetCueVolume("SFX_ExplosionSmall", 0.75f); SetCueVolume("SFX_ExplosionLarge", 0.9f, 0.9f, 1f);
        SetCueVolume("SFX_EnemyHit", 0.5f); SetCueVolume("SFX_EnemyDeath", 0.6f); SetCueVolume("SFX_BossRev", 0.6f); SetCueVolume("SFX_SpinUp", 0.5f);

        // music: streaming + loop cues
        foreach (var m in new[] { "Assets/ThirdParty/OGA_DesertLoop/desert_loop.mp3", "Assets/ThirdParty/OGA_EasternArcticDubstep/EasternArcticDubstep.mp3" })
        {
            var imp = AssetImporter.GetAtPath(m) as AudioImporter;
            if (imp == null) continue;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }
        Cue("Music_Medina", "Assets/ThirdParty/OGA_DesertLoop/desert_loop.mp3");
        Cue("Music_Title", "Assets/ThirdParty/OGA_DesertLoop/desert_loop.mp3");
        Cue("Music_Results", "Assets/ThirdParty/OGA_DesertLoop/desert_loop.mp3");
        Cue("Music_Boss", "Assets/ThirdParty/OGA_EasternArcticDubstep/EasternArcticDubstep.mp3");
        SetCueVolume("Music_Medina", 0.45f, 1f, 1f); SetCueVolume("Music_Title", 0.5f, 1f, 1f);
        SetCueVolume("Music_Results", 0.45f, 1f, 1f); SetCueVolume("Music_Boss", 0.5f, 1f, 1f);
        AssetDatabase.SaveAssets();
        Log("ArtPass.Audio done (VO_* cues stay empty: no voice assets)");
        return Errors;
    }

    // =====================================================================================================
    // 7. Stage1_Medina dressing
    // =====================================================================================================
    static SpriteRenderer Put(Transform parent, string name, Sprite s, string layer, int order, float x, float y, float w = 0, float h = 0, Color? tint = null, bool flipX = false, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.color = tint ?? Color.white;
        sr.flipX = flipX;
        if (w > 0 && h > 0) { sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous; sr.size = new Vector2(w, h); }
        else if (scale != 1f) go.transform.localScale = new Vector3(scale, scale, 1f);
        return sr;
    }

    static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void Lamp(Transform parent, float x, float y, Color color, float radius, float intensity)
    {
        var go = new GameObject("Glow");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = 0.3f;
    }

    static void DestroyNamed(string name)
    {
        foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            if (go != null && go.name == name && go.transform.parent == null) UnityEngine.Object.DestroyImmediate(go);
    }

    public static int Stage()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Stage1_Medina.unity", OpenSceneMode.Single);
        DestroyNamed("Parallax");
        DestroyNamed("Dressing");
        var level = GameObject.Find("Level");
        if (level == null) { Error("Level root missing; run Build.Scenes first"); return Errors; }

        var sand = S(Art + "Environment/Wall_Sand.png");
        var blue = S(Art + "Environment/Wall_Chefchaouen.png");
        var blueDark = S(Art + "Environment/Wall_ChefchaouenDark.png");
        var top = S(Art + "Environment/Ground_Top.png");
        var fill = S(Art + "Environment/Ground_Fill.png");
        var wood = S(Art + "Environment/Platform_Wood.png");
        var band = S(Art + "Environment/Zellige_Band.png");
        var ztile = S(Art + "Environment/Zellige_Tile.png");

        // ---- greybox -> art: keep the colliders, replace the visuals ----
        foreach (Transform child in level.transform)
        {
            var sr = child.GetComponent<SpriteRenderer>();
            var col = child.GetComponent<BoxCollider2D>();
            if (sr == null || col == null || child.name == "Wall_Left" && false) continue;
            if (sr.drawMode != SpriteDrawMode.Sliced) continue;
            var old = child.Find("Art");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            sr.enabled = false;
            float w = col.size.x, thick = col.size.y;
            var art = new GameObject("Art").transform;
            art.SetParent(child, false);
            bool oneWay = child.gameObject.layer == 7;
            if (oneWay)
            {
                Put(art, "Plank", wood, "Level", 1, 0, thick * 0.5f - 0.25f, w, 0.5f);
                continue;
            }
            bool roof = child.name.StartsWith("Roof") || child.name.StartsWith("Step");
            bool wallBlock = child.name.StartsWith("Wall_");
            float topY = child.position.y + thick * 0.5f;
            if (wallBlock)
            {
                Put(art, "Wall", sand, "Level", 0, 0, 0, Mathf.Max(1f, w), thick, new Color(0.85f, 0.8f, 0.75f));
                continue;
            }
            float extra = (roof && topY > 0.5f) ? topY + 1.2f - thick : 0f;   // roofs: carry the facade down to below the camera edge
            Put(art, "Top", top, "Level", 2, 0, thick * 0.5f - 0.5f, w, 1f);
            float fh = thick - 1f + extra;
            Put(art, "Fill", roof ? sand : fill, "Level", 1, 0, -0.5f - extra * 0.5f, w, fh, roof ? new Color(0.9f, 0.8f, 0.7f) : Color.white);
            if (roof) Put(art, "Cornice", band, "Level", 3, 0, thick * 0.5f - 1.25f, w, 0.5f);
        }

        // ---- parallax ----
        var par = new GameObject("Parallax").transform;
        void Layer(string name, Sprite s, float factor, string layer, int order, float y, float height, Color? tint, bool tiled = true, float scaleX = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(par, false);
            go.transform.position = new Vector3(10f, y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingLayerName = layer; sr.sortingOrder = order; sr.color = tint ?? Color.white;
            if (tiled)
            {
                sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(2f * (factor * 380f + 14f), height);
            }
            else go.transform.localScale = new Vector3(scaleX, scaleX, 1f);
            SetFloat(go.AddComponent<MetalSlugX.Level.ParallaxLayer>(), "factor", factor);
        }
        Layer("Sky_Dusk", S(Art + "Parallax/Sky_Dusk.png"), 0f, "Sky", 0, 5.0f, 0, null, false, 1.2f);
        Layer("Far_Skyline", S(Art + "Parallax/Far_Skyline.png"), 0.25f, "ParallaxFar", 0, 1.0f, 6.25f, new Color(0.9f, 0.88f, 1f));
        Layer("Mid_Medina", S(Art + "Parallax/Mid_Medina.png"), 0.55f, "ParallaxMid", 0, -0.2f, 8.125f, null);
        // landmark layer: minarets + palms
        var lm = new GameObject("Landmarks").transform;
        lm.SetParent(par, false);
        lm.position = new Vector3(10f, 0f, 0f);
        SetFloat(lm.gameObject.AddComponent<MetalSlugX.Level.ParallaxLayer>(), "factor", 0.8f);
        var minaret = S(Art + "Parallax/Minaret_Silhouette.png");
        var palm = S(Art + "Parallax/Palm_Silhouette.png");
        for (int i = 0; i < 12; i++)
        {
            float camX = 20f + i * 32f;
            float wx = (camX - 10f) * 0.8f + 4f;                     // local x such that the object is on screen when the camera is at camX
            if (i % 3 == 0) Put(lm, "Minaret" + i, minaret, "ParallaxMid", 2, wx, 0f, 0, 0, new Color(0.75f, 0.78f, 0.95f), false, 1.5f);
            else Put(lm, "Palm" + i, palm, "ParallaxMid", 3, wx, 0f, 0, 0, new Color(0.7f, 0.75f, 0.9f), i % 2 == 0, 1.5f);
        }

        // ---- facade backdrop per section ----
        var dr = new GameObject("Dressing").transform;
        var walls = Group(dr, "Walls");
        var props = Group(dr, "Props");
        var lights = Group(dr, "Lights");
        (float x0, float x1, float h, Sprite s, Color tint, int order)[] segs =
        {
            (-2f, 60f, 5.5f, sand, Color.white, 0), (60f, 142f, 6.5f, sand, new Color(1f, 0.93f, 0.85f), 0),
            (142f, 215f, 8f, sand, new Color(0.74f, 0.66f, 0.74f), -1), (215f, 290f, 8.5f, blue, Color.white, 0),
            (290f, 340f, 5.5f, sand, new Color(1f, 0.95f, 0.88f), 0), (340f, 384f, 4.5f, sand, new Color(0.95f, 0.88f, 0.8f), 0)
        };
        foreach (var sg in segs)
        {
            float w = sg.x1 - sg.x0;
            float cx = (sg.x0 + sg.x1) * 0.5f;
            Put(walls, "Wall_" + sg.x0, sg.s, "LevelBack", sg.order, cx, sg.h * 0.5f, w, sg.h, sg.tint);
            Put(walls, "Cap_" + sg.x0, band, "LevelBack", sg.order + 1, cx, sg.h - 0.25f, w, 0.5f);
        }
        Put(walls, "BlueDado", blueDark, "LevelBack", 1, 252.5f, 0.75f, 75f, 1.5f);
        Put(walls, "BlueBand", ztile, "LevelBack", 1, 252.5f, 3.5f, 75f, 1f, new Color(1f, 1f, 1f, 0.9f));

        // arched windows on the sandy facades; shutters in the blue lane
        var archWin = S(Adobe, "adobe_arch_a");
        var shutters = S(Adobe, "adobe_window_shutters_a");
        var door = S(Adobe, "adobe_doorway");
        for (float x = 6f; x < 380f; x += 7f)
        {
            if (x > 142f && x < 215f) continue;            // rooftops: windows sit on the house row
            if (x > 215f && x < 290f) Put(props, "Shutters", shutters, "LevelBack", 3, x, 5.0f, 0, 0, null, false);
            else if (x < 46f || x > 56f) Put(props, "ArchWindow", archWin, "LevelBack", 3, x, 2.8f, 0, 0, new Color(1f, 0.95f, 0.9f), false);
        }
        foreach (float x in new[] { 22f, 40f, 105f, 130f, 248f, 258f, 303f, 335f })
            Put(props, "Door", door, "LevelBack", 4, x, 0f);
        // rooftop houses (backdrop row behind the roofs)
        var wallTall = S(Adobe, "adobe_wall_cream_tall");
        var wallWin = S(Adobe, "adobe_wall_windows");
        for (float x = 146f; x < 214f; x += 3f)
            Put(props, "House", (Mathf.RoundToInt(x) % 2 == 0) ? wallTall : wallWin, "LevelBack", 2, x, 3f, 0, 0, new Color(0.88f, 0.8f, 0.78f));
        Put(props, "Dome", S(Adobe, "adobe_dome"), "LevelBack", 4, 160f, 3f);
        Put(props, "Dome2", S(Adobe, "adobe_dome"), "LevelBack", 4, 193f, 3f);

        // Bab gate (platform walkway at y 4, x 47-53)
        for (int i = 0; i < 3; i++) Put(props, "GateArch", S(Adobe, "adobe_arch_brick"), "LevelBack", 5, 48f + i * 2f, 2f);
        Put(props, "GatePillarL", wallTall, "LevelBack", 5, 45.5f, 0f);
        Put(props, "GatePillarR", wallTall, "LevelBack", 5, 54.5f, 0f);
        Put(props, "GateBand", band, "LevelBack", 6, 50f, 4.25f, 6f, 0.5f);

        // zellige archway (CP3) and fountain square
        foreach (float x in new[] { 289.4f, 292.6f }) Put(props, "ZelligeColumn", ztile, "Level", 4, x, 2.5f, 1f, 5f);
        Put(props, "ZelligeLintel", band, "Level", 5, 291f, 5.25f, 4.2f, 0.5f);
        for (int i = 0; i < 2; i++) Put(props, "ZelligeArch", S(Adobe, "adobe_arch_low_a"), "Level", 5, 290.2f + i * 1.6f, 4.0f - 0.02f, 0, 0, null, false);
        Put(props, "FountainBase", ztile, "Props", 1, 362f, 0.5f, 4f, 1f);
        Put(props, "FountainPillar", sand, "Props", 0, 362f, 1.5f, 1f, 1.2f, new Color(0.95f, 0.88f, 0.8f));
        Put(props, "FountainBowl", band, "Props", 1, 362f, 2.3f, 3f, 0.5f);
        Put(props, "FountainSpout", S(Art + "Props/Lantern_Teal.png"), "Props", 2, 362f, 3.0f, 0, 0, null, false);
        Put(props, "BossDome", S(Adobe, "adobe_dome"), "LevelBack", 4, 372f, 0f);
        Put(props, "BossDome2", S(Adobe, "adobe_dome"), "LevelBack", 4, 350f, 0f, 0, 0, null, true);

        // minaret at the rooftop end (CP2)
        Put(props, "Minaret", minaret, "LevelBack", 0, 216f, 0f, 0, 0, new Color(0.55f, 0.58f, 0.78f), false, 2f);

        // souk: carpets + awnings; props near stalls
        var carpets = new[] { "Carpet_Blue", "Carpet_Red", "Carpet_Green" };
        int ci = 0;
        foreach (float x in new[] { 64f, 74f, 84f, 96f, 106f, 116f, 122f, 132f })
            Put(props, carpets[ci++ % 3], S(Art + "Props/" + carpets[(ci - 1) % 3] + ".png"), "LevelBack", 6, x, 5.7f);
        foreach (float x in new[] { 73f, 98f, 128f }) Put(props, "Pergola", S(Adobe, "adobe_stall_awning_a"), "LevelBack", 5, x, 0f, 0, 0, new Color(1f, 0.92f, 0.85f));
        // crates (P1 cover at 30) and barricade at 262
        var crate = S(Art + "Props/Crate_Wood.png");
        Put(props, "Crate", crate, "Props", 1, 29.0f, 0.5f);
        Put(props, "Crate", crate, "Props", 1, 29.0f, 1.5f);
        Put(props, "Crate", crate, "Props", 1, 28.0f, 0.5f);
        foreach (var p in new[] { (259f, 0.5f), (259f, 1.5f), (260f, 0.5f), (264.5f, 0.5f), (264.5f, 1.5f) }) Put(props, "Barricade", crate, "Props", 1, p.Item1, p.Item2);
        foreach (float x in new[] { 220f, 232f, 276f, 284f }) Put(props, "Crate", crate, "Props", 1, x, 0.5f);

        // laundry line (platform at 176.5-179.5, y 6): clothes hang from it
        for (int i = 0; i < 3; i++) Put(props, "Laundry", S(Art + "Props/" + carpets[i] + ".png"), "Props", 1, 177f + i * 1.1f, 5.85f, 0, 0, new Color(0.95f, 0.95f, 1f));
        Put(props, "LaundryRope", S(Art + "Environment/Platform_Wood.png"), "Props", 0, 178f, 6.12f, 4f, 0.06f, new Color(0.2f, 0.15f, 0.12f));

        // lanterns (+ warm lights) hanging over the lanes
        var lants = new[] { "Lantern_Amber", "Lantern_Red", "Lantern_Teal" };
        int li = 0;
        for (float x = 8f; x < 380f; x += 9f)
        {
            if (x > 150f && x < 212f) continue;
            float y = 7.4f - ((li % 2) * 0.6f);
            var n = lants[li % 3];
            Put(props, n, S(Art + "Props/" + n + ".png"), "LevelBack", 8, x, y);
            if (li % 2 == 0) Lamp(lights, x, y - 0.5f, li % 3 == 1 ? new Color(1f, 0.45f, 0.3f) : (li % 3 == 2 ? new Color(0.4f, 0.9f, 0.9f) : new Color(1f, 0.75f, 0.35f)), 4.5f, 0.55f);
            li++;
        }
        foreach (float x in new[] { 195f, 275f, 50f }) Lamp(lights, x, 6f, new Color(1f, 0.8f, 0.4f), 5f, 0.45f);

        // global light: warm dusk
        var gl = GameObject.Find("Global Light 2D");
        if (gl != null)
        {
            var l = gl.GetComponent<Light2D>();
            l.color = new Color(1f, 0.93f, 0.85f);
            l.intensity = 0.95f;
        }

        // pixel perfect camera check
        var ppc = UnityEngine.Object.FindAnyObjectByType<PixelPerfectCamera>();
        if (ppc == null) Error("PixelPerfectCamera missing on the stage camera");
        else { ppc.assetsPPU = 32; ppc.refResolutionX = 640; ppc.refResolutionY = 360; }
        var cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
        if (cam != null) cam.backgroundColor = new Color(0.12f, 0.10f, 0.16f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("ArtPass.Stage done");
        return Errors;
    }

    // =====================================================================================================
    // 8. title scene
    // =====================================================================================================
    public static int Title()
    {
        FontAssets();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Title.unity", OpenSceneMode.Single);
        DestroyNamed("Backdrop"); DestroyNamed("Heroine"); DestroyNamed("TitleArt");
        var root = new GameObject("TitleArt").transform;
        Put(root, "Sky", S(Art + "Parallax/Sky_Dusk.png"), "Sky", 0, 10f, 5.0f, 0, 0, null, false, 1.2f);
        Put(root, "Far", S(Art + "Parallax/Far_Skyline.png"), "ParallaxFar", 0, 10f, 1.4f, 24f, 6.25f, new Color(0.9f, 0.88f, 1f));
        Put(root, "Mid", S(Art + "Parallax/Mid_Medina.png"), "ParallaxMid", 0, 10f, 0.9f, 24f, 8.125f);
        var top = S(Art + "Environment/Ground_Top.png");
        var fill = S(Art + "Environment/Ground_Fill.png");
        Put(root, "GroundTop", top, "Level", 2, 10f, 0.5f, 24f, 1f);
        Put(root, "GroundFill", fill, "Level", 1, 10f, -1.0f, 24f, 2f);
        Put(root, "Minaret", S(Art + "Parallax/Minaret_Silhouette.png"), "ParallaxMid", 2, 16.5f, 1f, 0, 0, new Color(0.7f, 0.74f, 0.95f), false, 1.5f);
        var hero = Put(root, "Heroine", S(Heroine, "heroine_stand_r"), "Characters", 5, 4.8f, 1f, 0, 0, null, false, 3f);
        var anim = hero.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = Load<AnimatorController>($"{AnimFolder}/AC_TitleHero.controller");
        Put(root, "Lantern", S(Art + "Props/Lantern_Amber.png"), "LevelBack", 5, 15.5f, 8.5f, 0, 0, null, false, 2f);
        Lamp(root, 15.5f, 7.6f, new Color(1f, 0.75f, 0.35f), 6f, 0.6f);
        var gl = GameObject.Find("Global Light 2D");
        if (gl != null) { var l = gl.GetComponent<Light2D>(); l.color = new Color(1f, 0.93f, 0.85f); l.intensity = 0.95f; }

        var canvas = GameObject.Find("TitleCanvas");
        if (canvas != null)
        {
            StyleTexts(canvas);
            var logo = canvas.transform.Find("Logo");
            if (logo != null)
            {
                var t = logo.GetComponent<TMP_Text>();
                t.fontSize = 40;
                t.color = new Color(1f, 0.82f, 0.25f);
                ((RectTransform)logo).sizeDelta = new Vector2(620, 60);
                ((RectTransform)logo).anchoredPosition = new Vector2(0, 110);
                var sh = canvas.transform.Find("LogoShadow");
                if (sh == null)
                {
                    var go = UnityEngine.Object.Instantiate(logo.gameObject, canvas.transform);
                    go.name = "LogoShadow";
                    sh = go.transform;
                }
                var st = sh.GetComponent<TMP_Text>();
                st.text = "METAL BLITZ";
                st.color = new Color(0.65f, 0.12f, 0.1f);
                var srt = (RectTransform)sh;
                srt.anchoredPosition = new Vector2(3, 107);
                srt.sizeDelta = new Vector2(620, 60);
                sh.SetSiblingIndex(logo.GetSiblingIndex());          // shadow drawn behind the logo
                var sub = canvas.transform.Find("Tagline");
                if (sub == null)
                {
                    var go = UnityEngine.Object.Instantiate(logo.gameObject, canvas.transform);
                    go.name = "Tagline";
                    sub = go.transform;
                }
                var tg = sub.GetComponent<TMP_Text>();
                tg.text = "A RUN AND GUN FROM THE MEDINA";
                tg.fontSize = 8;
                tg.color = new Color(1f, 0.95f, 0.8f);
                ((RectTransform)sub).anchoredPosition = new Vector2(0, 74);
                ((RectTransform)sub).sizeDelta = new Vector2(620, 14);
            }
            var press = canvas.transform.Find("PressStart");
            if (press != null) press.GetComponent<TMP_Text>().color = new Color(1f, 0.95f, 0.7f);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("ArtPass.Title done");
        return Errors;
    }
}
