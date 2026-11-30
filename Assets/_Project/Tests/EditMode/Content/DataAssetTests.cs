using System.IO;
using MetalSlugX.Enemies;
using MetalSlugX.Level;
using MetalSlugX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetalSlugX.Tests.EditMode.Content
{
    public sealed class MedinaEnvironmentAssetTests
    {
        [TestCase("MedinaPanorama", false)]
        [TestCase("MedinaStoneTop", false)]
        [TestCase("MedinaStoneFill", true)]
        public void RepeatingArtwork_HasMatchingBoundaryPixels(string name, bool vertical)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Assert.That(image.LoadImage(File.ReadAllBytes(
                    "Assets/_Project/Art/Sprites/Environment/" + name + ".png")), Is.True);
                var pixels = image.GetPixels32();
                for (int y = 0; y < image.height; y++)
                    Assert.That(pixels[y * image.width],
                        Is.EqualTo(pixels[y * image.width + image.width - 1]), "Horizontal seam.");
                if (vertical)
                    for (int x = 0; x < image.width; x++)
                        Assert.That(pixels[x], Is.EqualTo(pixels[(image.height - 1) * image.width + x]), "Vertical seam.");
            }
            finally { Object.DestroyImmediate(image); }
        }

        [TestCase("Player/Player", 2f)]
        [TestCase("Enemies/ENM_Rifleman", 2f)]
        [TestCase("Enemies/ENM_Grenadier", 2f)]
        [TestCase("Level/Prisoner", 2f)]
        [TestCase("Enemies/ENM_GatlingCart", 1f)]
        [TestCase("Enemies/BOSS_ScarabCrusher", 1f)]
        public void CharacterSize_ScalesPhysicalBody_WithoutResizingVehicles(string path, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            var root = Object.Instantiate(prefab);
            try
            {
                root.transform.position = new Vector3(1000f, 1000f, 0f);
                root.SetActive(true);
                Physics2D.SyncTransforms();
                var box = root.GetComponent<BoxCollider2D>();
                var capsule = root.GetComponent<CapsuleCollider2D>();
                var collider = box != null ? (Collider2D)box : capsule;
                Assert.That(collider, Is.Not.Null);
                Vector2 size = box != null ? box.size : capsule.size;
                Assert.That(root.transform.lossyScale.x, Is.EqualTo(scale));
                Assert.That(root.transform.lossyScale.y, Is.EqualTo(scale));
                Assert.That(collider.bounds.size.x, Is.EqualTo(size.x * scale).Within(0.001f));
                Assert.That(collider.bounds.size.y, Is.EqualTo(size.y * scale).Within(0.001f));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    public sealed class PlayerVisualAssetTests
    {
        [TestCase(0f, true, "IdleUp")]
        [TestCase(5f, true, "RunUp")]
        [TestCase(0f, false, "JumpUp")]
        public void HeldUpAim_DoesNotAlternateWithForwardStates(float speed, bool grounded, string state)
        {
            var root = new GameObject("Held upward aim test");
            try
            {
                var animator = root.AddComponent<Animator>();
                root.AddComponent<SpriteRenderer>();
                var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                    "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
                animator.runtimeAnimatorController = data.VisualOverride;
                animator.Rebind();
                animator.Update(0f);
                animator.SetBool("Grounded", grounded);
                animator.SetFloat("Speed", speed);
                animator.SetInteger("Aim", 1);
                animator.Update(0.1f);
                for (int i = 0; i < 60; i++)
                {
                    if (i % 12 == 0) animator.SetTrigger("Fire");
                    animator.Update(0.02f);
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(state), Is.True,
                        "Held up aim must not return to a matching forward fallback.");
                }
                animator.SetInteger("Aim", 0);
                animator.Update(0.02f);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(state), Is.False,
                    "Releasing aim must still return to forward locomotion.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("Player_Idle", 2)]
        [TestCase("Player_AimUp", 1)]
        public void BreathingFrames_KeepFeetFixed_AndLimitSilhouetteHeightChange(string clipName, int tolerance)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Assert.That(image.LoadImage(File.ReadAllBytes(
                    "Assets/_Project/Art/Sprites/Characters/TacticalSoldier.png")), Is.True);
                var pixels = image.GetPixels32();
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    "Assets/_Project/Art/Animations/PixelSoldier/" + clipName + ".anim");
                var keys = AnimationUtility.GetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
                Assert.That(keys.Length, Is.GreaterThanOrEqualTo(9), "Eight timed frames plus the loop closure.");
                int minHeight = int.MaxValue, maxHeight = 0, footAnchor = -1;
                Color32[] feet = null;
                foreach (var key in keys)
                {
                    var rect = ((Sprite)key.value).rect;
                    int left = (int)rect.x, bottom = (int)rect.y;
                    int low = 180, high = -1;
                    var currentFeet = new Color32[160 * 12];
                    for (int y = 0; y < 180; y++)
                    {
                        for (int x = 0; x < 160; x++)
                        {
                            var pixel = pixels[(bottom + y) * image.width + left + x];
                            if (y < 12) currentFeet[y * 160 + x] = pixel;
                            if (pixel.a == 0) continue;
                            low = Mathf.Min(low, y);
                            high = Mathf.Max(high, y);
                        }
                    }
                    Assert.That(high, Is.GreaterThanOrEqualTo(low), "Frame cannot be empty.");
                    if (feet == null) { feet = currentFeet; footAnchor = low; }
                    Assert.That(currentFeet, Is.EqualTo(feet), "Breathing must not move or resize the feet.");
                    Assert.That(low, Is.EqualTo(footAnchor));
                    minHeight = Mathf.Min(minHeight, high - low + 1);
                    maxHeight = Mathf.Max(maxHeight, high - low + 1);
                }
                Assert.That(maxHeight - minHeight, Is.InRange(1, tolerance),
                    "Breathing must move subtly, not jump between differently sized drawings.");
            }
            finally { Object.DestroyImmediate(image); }
        }

        [Test]
        public void PlayerPrefab_VisualOverride_MatchesPlayerData()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab");
            var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
            Assert.That(player, Is.Not.Null);
            Assert.That(data, Is.Not.Null);
            Assert.That(data.VisualOverride, Is.Not.Null);
            Assert.That(player.GetComponentInChildren<Animator>(true).runtimeAnimatorController,
                Is.SameAs(data.VisualOverride));
            var view = new SerializedObject(player.GetComponent<MetalSlugX.Core.AnimatorCharacterView>());
            Assert.That(view.FindProperty("overrideController").objectReferenceValue, Is.SameAs(data.VisualOverride));
        }

        [Test]
        public void PlayerAnimations_AllVisualSlots_UseTacticalSoldierSheet()
        {
            var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Sprites/Characters/TacticalSoldier.png");
            Assert.That(data, Is.Not.Null);
            Assert.That(data.VisualOverride, Is.Not.Null);
            Assert.That(sheet, Is.Not.Null);
            var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            data.VisualOverride.GetOverrides(overrides);
            Assert.That(overrides, Is.Not.Empty);
            foreach (var slot in overrides)
            {
                Assert.That(slot.Value, Is.Not.Null, slot.Key.name);
                var frames = AnimationUtility.GetObjectReferenceCurve(slot.Value,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
                if (slot.Key.name == "Player_ShootKick")
                {
                    Assert.That(frames, Is.Null.Or.Empty, "Firing must not override locomotion sprites.");
                    continue;
                }
                Assert.That(frames, Is.Not.Null.And.Not.Empty, slot.Key.name);
                foreach (var frame in frames)
                {
                    Assert.That(frame.value, Is.TypeOf<Sprite>(), slot.Key.name);
                    Assert.That(((Sprite)frame.value).texture, Is.SameAs(sheet), slot.Key.name);
                }
            }

        }

        [TestCase("Player_Run")]
        [TestCase("Player_RunAimUp")]
        [TestCase("Player_Walk")]
        [TestCase("Player_WalkAimUp")]
        public void Locomotion_UsesDistinctStrideFrames_AndLoops(string clipName)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/_Project/Art/Animations/PixelSoldier/" + clipName + ".anim");
            Assert.That(clip, Is.Not.Null);
            Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.True);
            var frames = AnimationUtility.GetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            Assert.That(frames, Is.Not.Null.And.Not.Empty);
            var distinct = new System.Collections.Generic.HashSet<Object>();
            foreach (var frame in frames) distinct.Add(frame.value);
            Assert.That(distinct.Count, Is.GreaterThanOrEqualTo(5), "Movement cannot be a static pose.");
            Assert.That(frames[frames.Length - 1].value, Is.SameAs(frames[0].value));
        }

        [TestCase("Fire")]
        [TestCase("Throw")]
        public void Locomotion_AfterAction_ResumesStride(string trigger)
        {
            var root = new GameObject("Player animation test");
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                var animator = root.AddComponent<Animator>();
                var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                    "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
                animator.runtimeAnimatorController = data.VisualOverride;
                animator.Rebind();
                animator.Update(0f);
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", 5f);
                animator.Update(0.1f);
                animator.SetTrigger(trigger);
                for (int i = 0; i < 20; i++) animator.Update(0.1f);
                Assert.That(animator.GetLayerWeight(1), Is.Zero, "Finished action must release the sprite.");
                var frames = new System.Collections.Generic.HashSet<Sprite>();
                for (int i = 0; i < 12; i++)
                {
                    animator.Update(0.1f);
                    frames.Add(renderer.sprite);
                }
                Assert.That(frames.Count, Is.GreaterThanOrEqualTo(5), "Action must not freeze moving legs.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Landing_AirToGround_UsesLandingFramesWithoutTriggeringOnSpawn()
        {
            var root = new GameObject("Landing animation test");
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                var animator = root.AddComponent<Animator>();
                var view = root.AddComponent<MetalSlugX.Core.AnimatorCharacterView>();
                var settings = new SerializedObject(view);
                settings.FindProperty("animator").objectReferenceValue = animator;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                    "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
                view.ApplyOverride(data.VisualOverride);
                animator.Rebind();
                animator.Update(0f);
                view.SetLocomotion(0f, true, 0f);
                animator.Update(0.02f);
                Assert.That(animator.GetLayerWeight(1), Is.Zero, "Spawn must not trigger a landing.");
                view.SetLocomotion(0f, false, -1f);
                animator.Update(0.02f);
                view.SetLocomotion(0f, true, 0f);
                animator.Update(0.02f);
                animator.Update(0.02f);
                Assert.That(renderer.sprite.name, Is.EqualTo("tactical_35").Or.EqualTo("tactical_36"));
                for (int i = 0; i < 10; i++) animator.Update(0.1f);
                Assert.That(animator.GetLayerWeight(1), Is.Zero, "Landing must release locomotion.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(1f, 0, 5, 10, 6)]
        [TestCase(5f, 0, 11, 15, 5)]
        [TestCase(1f, 1, 70, 75, 6)]
        [TestCase(5f, 1, 76, 81, 6)]
        public void Locomotion_Speed_SelectsWalkOrRun(float speed, int aim, int first, int last, int expectedFrames)
        {
            var root = new GameObject("Tactical gait test");
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                var animator = root.AddComponent<Animator>();
                var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                    "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
                animator.runtimeAnimatorController = data.VisualOverride;
                animator.Rebind();
                animator.Update(0f);
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", speed);
                animator.SetInteger("Aim", aim);
                for (int i = 0; i < 4; i++) animator.Update(0.1f);
                var frames = new System.Collections.Generic.HashSet<string>();
                for (int i = 0; i < 24; i++)
                {
                    animator.Update(0.05f);
                    string name = renderer.sprite.name;
                    int index = int.Parse(name.Substring("tactical_".Length));
                    Assert.That(index, Is.InRange(first, last));
                    frames.Add(name);
                }
                Assert.That(frames.Count, Is.EqualTo(expectedFrames));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void StationaryFire_MovementAndDeath_ReleaseActionSpriteOwnership()
        {
            var root = new GameObject("Tactical action test");
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                var animator = root.AddComponent<Animator>();
                var data = AssetDatabase.LoadAssetAtPath<MetalSlugX.Player.PlayerData>(
                    "Assets/_Project/Data/Player/PlayerData_Rhea.asset");
                animator.runtimeAnimatorController = data.VisualOverride;
                animator.Rebind();
                animator.Update(0f);
                animator.SetBool("Grounded", true);
                animator.Update(0.02f);
                animator.SetTrigger("Fire");
                animator.Update(0.02f);
                animator.Update(0.02f);
                Assert.That(renderer.sprite.name, Is.EqualTo("tactical_23").Or.EqualTo("tactical_24"));
                animator.SetFloat("Speed", 5f);
                animator.Update(0.02f);
                animator.Update(0.02f);
                Assert.That(animator.GetLayerWeight(1), Is.Zero);
                for (int i = 0; i < 10; i++) animator.Update(0.1f);
                animator.SetTrigger("Melee");
                animator.Update(0.02f);
                animator.Update(0.02f);
                Assert.That(renderer.sprite.name, Is.EqualTo("tactical_45"));
                animator.SetBool("Dead", true);
                for (int i = 0; i < 30; i++) animator.Update(0.1f);
                Assert.That(animator.GetLayerWeight(1), Is.Zero);
                Assert.That(renderer.sprite.name, Is.EqualTo("tactical_44"));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    /// <summary>AC-9 / AC-10 data guards. Self-skip until the data assets exist (content step S3).</summary>
    public sealed class EnemyDataAssetTests
    {
        private static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Assert.Ignore("needs content S3: " + path + " not built yet");
            return a;
        }

        private static float F(Object o, string field) => new SerializedObject(o).FindProperty(field).floatValue;

        [Test] // AC-9
        public void Assets_HpAndScore_MatchTuningTable()
        {
            var pistol = Load<ProjectileData>("Assets/_Project/Data/Weapons/Projectiles/Proj_PistolBullet.asset");
            float pistolDamage = F(pistol, "damage");
            Assert.That(pistolDamage, Is.EqualTo(1f));

            var cases = new[]
            {
                ("Enemy_Rifleman", 1f, 100), ("Enemy_Grenadier", 2f, 200), ("Enemy_GatlingCart", 10f, 500),
            };
            foreach (var (name, hp, score) in cases)
            {
                var e = Load<EnemyData>($"Assets/_Project/Data/Enemies/{name}.asset");
                var so = new SerializedObject(e);
                Assert.That(so.FindProperty("maxHp").floatValue, Is.EqualTo(hp), name + " hp");
                Assert.That(so.FindProperty("score").intValue, Is.EqualTo(score), name + " score");
                Assert.That(Mathf.CeilToInt(hp / pistolDamage), Is.EqualTo((int)hp), name + " hits to kill with pistol");
            }
        }

        [Test] // AC-10
        public void AllTelegraphs_AtLeastHalfSecond()
        {
            foreach (var (name, field) in new[] { ("Enemy_Rifleman", "telegraph"), ("Enemy_Grenadier", "telegraph"), ("Enemy_GatlingCart", "telegraph") })
            {
                var e = Load<EnemyData>($"Assets/_Project/Data/Enemies/{name}.asset");
                var p = new SerializedObject(e).FindProperty(field);
                Assert.That(p, Is.Not.Null, $"{name} has no field {field} (spec/code name mismatch)");
                Assert.That(p.floatValue, Is.GreaterThanOrEqualTo(0.5f), name);
            }
        }

        [Test]
        public void Projectiles_WeaponTable_MatchesTuning()
        {
            var expected = new[] { ("Proj_PistolBullet", 18f, 14f), ("Proj_MGBullet", 22f, 16f), ("Proj_ShotgunPellet", 16f, 6f), ("Proj_Rocket", 12f, 20f), ("Proj_EnemyBullet", 7f, 20f), ("Proj_CartBullet", 6f, 20f) };
            foreach (var (n, speed, range) in expected)
            {
                var p = Load<ProjectileData>($"Assets/_Project/Data/Weapons/Projectiles/{n}.asset");
                Assert.That(F(p, "speed"), Is.EqualTo(speed), n + " speed");
                Assert.That(F(p, "maxRange"), Is.EqualTo(range), n + " range");
            }
        }

        [Test] // AC-5 / AC-6 data
        public void Explosions_RocketAndGrenade_DamageAndRadius()
        {
            var r = Load<ExplosionData>("Assets/_Project/Data/Weapons/Explosions/Expl_Rocket.asset");
            var g = Load<ExplosionData>("Assets/_Project/Data/Weapons/Explosions/Expl_Grenade.asset");
            Assert.That((F(r, "damage"), F(r, "radius")), Is.EqualTo((6f, 1.5f)));
            Assert.That((F(g, "damage"), F(g, "radius")), Is.EqualTo((5f, 2.0f)));
        }
    }

    public sealed class Stage1SceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Stage1_Medina.unity";

        [Test] // AC-14
        public void Scene_Has4Checkpoints_AndLockedEncountersInSections2456()
        {
            if (!File.Exists(ScenePath)) Assert.Ignore("needs content S6/S7: " + ScenePath + " not built yet");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var checkpoints = Object.FindObjectsByType<Checkpoint>();
                Assert.That(checkpoints.Length, Is.EqualTo(4));
                var expectedX = new[] { 2f, 141f, 216f, 291f };
                foreach (var c in checkpoints)
                {
                    int idx = new SerializedObject(c).FindProperty("index").intValue;
                    Assert.That(idx, Is.InRange(0, 3));
                    Assert.That(c.transform.position.x, Is.EqualTo(expectedX[idx]).Within(5f), "checkpoint " + idx);
                }

                var ranges = new[] { (60f, 140f), (215f, 290f), (290f, 340f), (340f, 380f) };
                var locked = new System.Collections.Generic.List<float>();
                foreach (var z in Object.FindObjectsByType<EncounterZone>())
                {
                    var so = new SerializedObject(z);
                    if (so.FindProperty("locksCamera").boolValue) locked.Add(so.FindProperty("arenaCenterX").floatValue);
                }
                Assert.That(locked.Count, Is.EqualTo(4), "locked encounters in sections 2, 4, 5, 6");
                foreach (var (lo, hi) in ranges)
                    Assert.That(locked.Exists(x => x >= lo && x <= hi), $"no locked arenaCenterX in [{lo},{hi}]");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
