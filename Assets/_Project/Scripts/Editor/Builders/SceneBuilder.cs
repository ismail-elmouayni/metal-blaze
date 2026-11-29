using System.Collections.Generic;
using MetalSlugX.Cameras;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using MetalSlugX.UI;
using MetalSlugX.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MetalSlugX.EditorTools.BuilderUtil;
using static MetalSlugX.EditorTools.PrefabKit;

namespace MetalSlugX.EditorTools
{
    /// <summary>Builds Title.unity and the Stage1_Medina greybox from the layout table in spec section 8.4.</summary>
    public static class SceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes/";

        private struct Entry
        {
            public string Enemy;
            public SpawnPoint Point;
            public float Delay;
        }

        private static SpawnPoint _rightPoint, _leftPoint;
        private static Transform _levelRoot;

        public static int Run()
        {
            ResetErrors();
            if (Prefab<PlayerController>("Player/Player") == null) { Error("Run Build.Prefabs first."); return Errors; }
            EnsureFolder(ScenesFolder.TrimEnd('/'));
            BuildTitle();
            BuildStage();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesFolder + "Title.unity", true),
                new EditorBuildSettingsScene(ScenesFolder + "Stage1_Medina.unity", true)
            };
            Log($"SceneBuilder done, errors: {Errors}");
            return Errors;
        }

        // ---- shared --------------------------------------------------------------------------------------
        private static GameObject Inst(string rel, Vector3 pos, Transform parent = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + rel + ".prefab");
            if (asset == null) { Error("missing prefab " + rel); return new GameObject("MISSING_" + rel); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = pos;
            return go;
        }

        private static GameObject CameraSetup(bool withRig, out CameraRig rig)
        {
            rig = null;
            var root = new GameObject(withRig ? "CameraRig" : "CameraRoot");
            root.transform.position = new Vector3(10f, 5f, -10f);
            var shake = new GameObject("ShakeOffset");
            shake.transform.SetParent(root.transform, false);
            var cam = shake.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            shake.tag = "MainCamera";
            shake.AddComponent<AudioListener>();
            var ppc = shake.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            if (withRig)
            {
                var sh = shake.AddComponent<ScreenShake>();
                SetRef(sh, "shakeChannel", Ev<CameraShakeEventChannel>("CameraShake"));
                rig = root.AddComponent<CameraRig>();
                SetRef(rig, "data", Asset<MetalSlugX.Cameras.CameraData>("Rules/CameraData"));
                SetRef(rig, "mission", Asset<MissionData>("Level/Mission_Stage1_Medina"));
                SetRef(rig, "cam", cam);
                SetRef(rig, "shake", sh);
                SetRef(rig, "encounterCleared", Ev<VoidEventChannel>("EncounterCleared"));
            }
            return root;
        }

        private static void GlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Global;
            l.intensity = 1f;
        }

        // ---- title ---------------------------------------------------------------------------------------
        private static void BuildTitle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CameraSetup(false, out _);
            GlobalLight();
            SpriteChild(new GameObject("Backdrop"), "Sky", Spr("Parallax/Sky_Dusk.png"), new Color(0.35f, 0.25f, 0.4f), new Vector2(24, 14), "Sky");
            var hero = SpriteChild(new GameObject("Heroine"), "Sprite", Spr("Characters/Heroine.png"), new Color(0.4f, 0.55f, 0.3f), new Vector2(1.2f, 2f), "Characters", new Vector3(-6f, -2f, 0));

            var canvas = UiKit.Canvas("TitleCanvas", 0);
            var logo = UiKit.Text(canvas, "Logo", "METAL BLITZ", 40, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(600, 70));
            var press = UiKit.Text(canvas, "PressStart", "PRESS START", 18, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(400, 30));
            var credits = UiKit.Text(canvas, "Credits", "CREDITS 03", 12, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(300, 20));
            var menu = UiKit.Rect(canvas, "Menu").gameObject;
            UiKit.Stretch((RectTransform)menu.transform);
            var start = UiKit.Button(menu, "Start", "START", new Vector2(0, 20));
            var options = UiKit.Button(menu, "Options", "OPTIONS", new Vector2(0, -10));
            var scores = UiKit.Button(menu, "HighScores", "HIGH SCORES", new Vector2(0, -40));
            var quit = UiKit.Button(menu, "Quit", "QUIT", new Vector2(0, -70));
            var title = canvas.AddComponent<TitleScreenView>();
            SetRef(title, "pressStartText", press);
            SetRef(title, "creditsText", credits);
            SetRef(title, "menuRoot", menu);
            SetRef(title, "startButton", start);
            SetRef(title, "optionsButton", options);
            SetRef(title, "highScoresButton", scores);
            SetRef(title, "quitButton", quit);
            SetRef(title, "sfx", Ev<MetalSlugX.Audio.AudioCueEventChannel>("Sfx"));
            SetRef(title, "coinCue", Cue<MetalSlugX.Audio.AudioCue>("SFX_Coin"));
            if (hero == null) Error("title heroine missing");
            EditorSceneManager.SaveScene(scene, ScenesFolder + "Title.unity");
        }

        // ---- stage ---------------------------------------------------------------------------------------
        private static void BuildStage()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraRoot = CameraSetup(true, out var rig);
            GlobalLight();

            // Services
            var services = new GameObject("Services");
            var pool = new GameObject("Pool", typeof(PoolService)); pool.transform.SetParent(services.transform);
            SetRef(pool.GetComponent<PoolService>(), "prewarm", Asset<PoolPrewarmData>("Rules/PoolPrewarm_Stage1"));
            var factory = new GameObject("ProjectileFactory", typeof(ProjectileFactory)); factory.transform.SetParent(services.transform);
            var pf = factory.GetComponent<ProjectileFactory>();
            SetRef(pf, "playerShotFired", Ev<VoidEventChannel>("PlayerShotFired"));
            SetRef(pf, "playerShotHit", Ev<VoidEventChannel>("PlayerShotHit"));
            SetRef(pf, "shakeChannel", Ev<CameraShakeEventChannel>("CameraShake"));
            SetRef(pf, "hitStopChannel", Ev<FloatEventChannel>("HitStop"));
            SetRef(pf, "sfxChannel", Ev<MetalSlugX.Audio.AudioCueEventChannel>("Sfx"));
            var spawner = new GameObject("EnemySpawner", typeof(EnemySpawner)); spawner.transform.SetParent(services.transform);
            SetRef(spawner.GetComponent<EnemySpawner>(), "rules", Asset<GameRules>("Rules/GameRules"));
            var popups = new GameObject("ScorePopups", typeof(ScorePopupSpawner)); popups.transform.SetParent(services.transform);
            var ps = popups.GetComponent<ScorePopupSpawner>();
            SetRef(ps, "popupPrefab", Prefab<ScorePopup>("UI/UI_ScorePopup"));
            SetRef(ps, "enemyKilled", Ev<EnemyKilledEventChannel>("EnemyKilled"));
            SetRef(ps, "scoreAward", Ev<ScoreAwardEventChannel>("ScoreAward"));
            SetRef(ps, "prisonerRescued", Ev<PrisonerRescuedEventChannel>("PrisonerRescued"));

            _levelRoot = new GameObject("Level").transform;
            Parallax();
            Greybox();

            // Spawn point templates (re-used by every wave)
            var points = new GameObject("SpawnPoints").transform;
            _rightPoint = MakePoint(points, "Spawn_Right", SpawnKind.OffScreen, 1, new Vector3(0, 0, 0));
            _leftPoint = MakePoint(points, "Spawn_Left", SpawnKind.OffScreen, -1, new Vector3(0, 0, 0));

            var playerGo = Inst("Player/Player", new Vector3(2f, 1f, 0f));
            SetRef(rig, "target", playerGo.transform);
            var lifecycle = playerGo.GetComponent<PlayerLifecycle>();
            Inst("UI/HUD", Vector3.zero);

            var checkpoints = new List<Checkpoint>();
            float[] cpx = { 2f, 141f, 216f, 291f };
            for (int i = 0; i < cpx.Length; i++)
            {
                var cp = Inst("Level/Checkpoint", new Vector3(cpx[i], 0f, 0f), _levelRoot);
                cp.name = "Checkpoint" + i;
                SetInt(cp.GetComponent<Checkpoint>(), "index", i);
                checkpoints.Add(cp.GetComponent<Checkpoint>());
            }

            var markers = SafeMarkers();
            var prisoners = Prisoners();
            Stalls();
            PlacedPickups();
            var zones = Encounters(points);
            var killZone = Inst("Level/KillZone", new Vector3(177.5f, -3f, 0f), _levelRoot);
            killZone.transform.localScale = new Vector3(76f, 1f, 1f);

            var director = new GameObject("StageDirector").AddComponent<StageDirector>();
            SetRef(director, "mission", Asset<MissionData>("Level/Mission_Stage1_Medina"));
            SetRef(director, "player", lifecycle);
            SetRefArray(director, "checkpoints", checkpoints.ToArray());
            SetRefArray(director, "safeMarkers", markers);
            SetRefArray(director, "encounters", zones);
            SetRef(director, "finalPrisoner", prisoners[4]);
            SetRef(director, "playerDied", Ev<VoidEventChannel>("PlayerDied"));
            SetRef(director, "bossDefeated", Ev<VoidEventChannel>("BossDefeated"));
            SetRef(director, "missionStarted", Ev<VoidEventChannel>("MissionStarted"));

            if (cameraRoot == null) Error("camera missing");
            EditorSceneManager.SaveScene(scene, ScenesFolder + "Stage1_Medina.unity");
        }

        private static SpawnPoint MakePoint(Transform parent, string name, SpawnKind kind, int side, Vector3 pos)
        {
            var go = Inst("Level/SpawnPoint", pos, parent);
            go.name = name;
            var sp = go.GetComponent<SpawnPoint>();
            SetEnum(sp, "kind", (int)kind);
            SetInt(sp, "side", side);
            return sp;
        }

        // ---- geometry ------------------------------------------------------------------------------------
        private static void Block(string name, float x0, float x1, float topY, float thickness, int layer, Color color, bool oneWay = false)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(_levelRoot, false);
            float w = x1 - x0;
            go.transform.position = new Vector3((x0 + x1) * 0.5f, topY - thickness * 0.5f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Box();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(w, thickness);
            sr.color = color;
            sr.sortingLayerName = "Level";
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, thickness);
            if (oneWay)
            {
                col.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
            }
        }

        private static void Greybox()
        {
            var sand = new Color(0.78f, 0.62f, 0.42f);
            var roof = new Color(0.7f, 0.45f, 0.35f);
            var wood = new Color(0.45f, 0.3f, 0.18f);
            int g = Layers.Ground, pl = Layers.Platform;
            Block("Wall_Left", -1f, 0f, 12f, 16f, g, sand);
            Block("Ground_1", 0f, 140f, 0f, 4f, g, sand);
            Block("Step1", 140f, 141f, 1f, 3f, g, roof);
            Block("Step2", 141f, 142f, 2f, 4f, g, roof);
            Block("Roof1", 142f, 165f, 3f, 3f, g, roof);
            Block("Roof2", 166.5f, 185f, 3f, 3f, g, roof);
            Block("Roof3", 186.5f, 200f, 3f, 3f, g, roof);
            Block("Roof4", 201.5f, 212f, 3f, 3f, g, roof);
            Block("StepDown1", 212f, 213f, 2f, 3f, g, roof);
            Block("StepDown2", 213f, 214f, 1f, 3f, g, roof);
            Block("Ground_2", 214f, 380f, 0f, 4f, g, sand);
            Block("Wall_Right", 380f, 381f, 12f, 16f, g, sand);
            // one-way platforms
            Block("Arch_Bab", 47f, 53f, 4f, 0.4f, pl, wood, true);
            Block("Awning", 90f, 94f, 3.2f, 0.4f, pl, wood, true);
            Block("Balcony_S2", 104f, 110f, 4f, 0.4f, pl, wood, true);
            Block("LaundryLine", 176.5f, 179.5f, 6f, 0.3f, pl, wood, true);
            Block("Balcony_S4", 270f, 276f, 4f, 0.4f, pl, wood, true);
        }

        private static void Parallax()
        {
            var root = new GameObject("Parallax").transform;
            (string sprite, float factor, string layer, float y, Color tint)[] layers =
            {
                ("Parallax/Sky_Dusk.png", 0.1f, "Sky", 5f, new Color(0.55f, 0.7f, 0.85f)),
                ("Parallax/Far_Skyline.png", 0.3f, "ParallaxFar", 4f, new Color(0.7f, 0.6f, 0.55f)),
                ("Parallax/Mid_Medina.png", 0.6f, "ParallaxMid", 3.5f, new Color(0.65f, 0.5f, 0.4f)),
                ("Parallax/Minaret_Silhouette.png", 1.2f, "LevelBack", 3f, new Color(0.3f, 0.25f, 0.3f))
            };
            foreach (var l in layers)
            {
                var sprite = Spr(l.sprite);
                if (sprite == null) continue;
                var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(l.sprite));
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(10f, l.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = l.layer;
                var pl = go.AddComponent<ParallaxLayer>();
                SetFloat(pl, "factor", l.factor);
            }
        }

        private static SafeSpawnMarker[] SafeMarkers()
        {
            var root = new GameObject("SafeSpawnMarkers").transform;
            var list = new List<SafeSpawnMarker>();
            void Add(float x, float y)
            {
                var m = Inst("Level/SafeSpawnMarker", new Vector3(x, y, 0f), root);
                list.Add(m.GetComponent<SafeSpawnMarker>());
            }
            for (float x = 4f; x < 140f; x += 10f) Add(x, 0f);
            foreach (float x in new[] { 146f, 167.5f, 187.5f, 202.5f }) Add(x, 3f);
            for (float x = 216f; x < 380f; x += 10f) Add(x, 0f);
            return list.ToArray();
        }

        private static MetalSlugX.Pickups.Prisoner[] Prisoners()
        {
            (string data, float x, float y)[] defs =
            {
                ("Prisoner_P1", 30f, 0f), ("Prisoner_P2", 92f, 3.2f), ("Prisoner_P3", 178f, 6f),
                ("Prisoner_P4", 228f, 0f), ("Prisoner_P5", 362f, 0f)
            };
            var result = new MetalSlugX.Pickups.Prisoner[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var go = Inst("Level/Prisoner", new Vector3(defs[i].x, defs[i].y, 0f), _levelRoot);
                go.name = defs[i].data;
                var p = go.GetComponent<MetalSlugX.Pickups.Prisoner>();
                SetRef(p, "data", Asset<PrisonerData>("Prisoners/" + defs[i].data));
                if (i == 4)
                {
                    SetBool(p, "startHidden", true);
                    go.SetActive(false);
                }
                result[i] = p;
            }
            return result;
        }

        private static void Stalls()
        {
            foreach (float x in new[] { 70f, 78f, 92f, 110f, 125f })
            {
                var s = Inst("Level/Stall", new Vector3(x, 0f, 0f), _levelRoot);
                s.name = "Stall_" + x;
            }
        }

        private static void PlacedPickups()
        {
            void Place(string data, float x, float y)
            {
                var go = Inst("Pickups/Pickup", new Vector3(x, y, 0f), _levelRoot);
                go.name = "Placed_" + data;
                SetRef(go.GetComponent<MetalSlugX.Pickups.Pickup>(), "placedData", Asset<PickupData>("Pickups/" + data));
            }
            Place("Pickup_GoldLantern", 50f, 4.5f);
            Place("Pickup_GoldLantern", 195f, 7.5f);
            Place("Pickup_GoldLantern", 275f, 5f);
            Place("Pickup_1Up", 281f, 6.5f);
            Place("Pickup_GrenadeBox", 302f, 0.6f);
            Place("Pickup_GrenadeBox", 310f, 0.6f);
            Place("Pickup_HeavyMG", 352f, 0.6f);
            Place("Pickup_Rocket", 368f, 0.6f);
        }

        // ---- encounters ----------------------------------------------------------------------------------
        private static SpawnPoint Door(Transform parent, string name, float x, float y, SpawnKind kind = SpawnKind.Door) =>
            MakePoint(parent, name, kind, 1, new Vector3(x, y, 0f));

        private static Entry E(string enemy, SpawnPoint point, float delay = 0f) => new Entry { Enemy = enemy, Point = point, Delay = delay };

        private static EncounterZone[] Encounters(Transform points)
        {
            var zones = new List<EncounterZone>();
            const string R = "Enemy_Rifleman", G = "Enemy_Grenadier", C = "Enemy_GatlingCart";

            Zone(zones, "E1a", 15f, false, 0f, new[] { new[] { E(R, _rightPoint), E(R, _rightPoint, 1.5f) } });
            Zone(zones, "E1b", 35f, false, 0f, new[] { new[] { E(R, _rightPoint) } });
            Zone(zones, "E2", 82f, true, 100f, new[]
            {
                new[] { E(R, _rightPoint), E(R, _rightPoint, 1.5f), E(G, Door(points, "Door_Balcony", 107f, 4f), 1f) },
                new[] { E(R, _rightPoint), E(R, _leftPoint, 0.5f) }
            });
            var roofRight = MakePoint(points, "Spawn_RoofRight", SpawnKind.OffScreen, 1, new Vector3(0, 3.2f, 0));
            Zone(zones, "E3a", 150f, false, 0f, new[]
            {
                new[] { E(R, roofRight), E(R, roofRight, 1.5f), E(G, Door(points, "Door_Roof172", 172f, 3f), 1f), E(G, Door(points, "Door_Roof192", 192f, 3f), 2f) }
            });
            Zone(zones, "E3b", 180f, false, 0f, new[]
            {
                new[] { E(R, roofRight), E(R, roofRight, 1.5f), E(G, Door(points, "Door_Roof207", 207f, 3f), 1f) }
            });
            Zone(zones, "E4", 238f, true, 255f, new[]
            {
                new[] { E(C, Door(points, "Cart_262", 262f, 0f, SpawnKind.Placed)), E(R, Door(points, "Door_248", 248f, 0f), 1f),
                        E(R, Door(points, "Door_258", 258f, 0f), 2f), E(G, Door(points, "Door_Balcony4", 273f, 4f), 1.5f) },
                new[] { E(R, _rightPoint), E(R, _rightPoint, 1f), E(R, _rightPoint, 2f) }
            });
            Zone(zones, "E5", 300f, true, 318f, new[]
            {
                new[] { E(C, Door(points, "Cart_322", 322f, 0f, SpawnKind.Placed)), E(C, Door(points, "Cart_327", 327f, 0f, SpawnKind.Placed), 0.5f) },
                new[] { E(R, _rightPoint), E(R, _rightPoint, 1f), E(R, _leftPoint, 0.5f), E(R, _leftPoint, 1.5f) }
            });

            // Boss arena
            var boss = Inst("Enemies/BOSS_ScarabCrusher", new Vector3(377f, 0f, 0f), _levelRoot);
            boss.SetActive(false);
            var bz = Inst("Level/EncounterZone", new Vector3(345f, 0f, 0f), _levelRoot);
            bz.name = "E6_Boss";
            var z = bz.GetComponent<EncounterZone>();
            SetBool(z, "locksCamera", true);
            SetFloat(z, "arenaCenterX", 360f);
            SetBool(z, "isBossArena", true);
            SetRef(z, "boss", boss.GetComponent<ScarabCrusherBrain>());
            SetRefArray(z, "summonPoints", new Object[] { Door(points, "Summon_351", 351f, 0f), Door(points, "Summon_369", 369f, 0f) });
            zones.Add(z);
            return zones.ToArray();
        }

        private static void Zone(List<EncounterZone> list, string name, float x, bool locks, float center, Entry[][] waves)
        {
            var go = Inst("Level/EncounterZone", new Vector3(x, 0f, 0f), _levelRoot);
            go.name = name;
            var z = go.GetComponent<EncounterZone>();
            SetBool(z, "locksCamera", locks);
            SetFloat(z, "arenaCenterX", center);
            Apply(z, "waves", p =>
            {
                p.arraySize = waves.Length;
                for (int w = 0; w < waves.Length; w++)
                {
                    var entries = p.GetArrayElementAtIndex(w).FindPropertyRelative("entries");
                    entries.arraySize = waves[w].Length;
                    for (int e = 0; e < waves[w].Length; e++)
                    {
                        var el = entries.GetArrayElementAtIndex(e);
                        el.FindPropertyRelative("enemy").objectReferenceValue = Asset<EnemyData>("Enemies/" + waves[w][e].Enemy);
                        el.FindPropertyRelative("point").objectReferenceValue = waves[w][e].Point;
                        el.FindPropertyRelative("delay").floatValue = waves[w][e].Delay;
                    }
                }
            });
            list.Add(z);
        }
    }
}
