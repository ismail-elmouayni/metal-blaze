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
