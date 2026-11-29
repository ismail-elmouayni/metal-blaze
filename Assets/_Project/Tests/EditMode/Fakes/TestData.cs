using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using MetalSlugX.Game;
using MetalSlugX.Level;
using MetalSlugX.Player;
using MetalSlugX.Weapons;

namespace MetalSlugX.Tests.EditMode.Fakes
{
    /// <summary>Builds ScriptableObject instances in memory and sets their private serialized fields by name (spec section 4).</summary>
    public static class MbxData
    {
        public static T Make<T>(params (string field, object value)[] fields) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            Set(so, fields);
            return so;
        }

        public static void Set(UnityEngine.Object target, params (string field, object value)[] fields)
        {
            var ser = new SerializedObject(target);
            foreach (var (field, value) in fields)
            {
                var p = ser.FindProperty(field);
                Assert.That(p, Is.Not.Null, $"{target.GetType().Name} has no serialized field '{field}' (spec/code name mismatch)");
                switch (value)
                {
                    case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
                    case float f: p.floatValue = f; break;
                    case bool b: p.boolValue = b; break;
                    case string s: p.stringValue = s; break;
                    case Vector2 v: p.vector2Value = v; break;
                    case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                    case UnityEngine.Object o: p.objectReferenceValue = o; break;
                    default: Assert.Fail("unsupported value type " + value.GetType()); break;
                }
            }
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        public static PlayerData Player() => Make<PlayerData>(
            ("runSpeed", 5f), ("jumpVelocity", 14f), ("gravity", 35f), ("jumpCutMultiplier", 0.5f),
            ("coyoteTime", 0.10f), ("jumpBuffer", 0.12f), ("maxFallSpeed", 20f),
            ("startGrenades", 10), ("grenadeCap", 20));

        public static WeaponData Weapon(string name, bool infinite, int pickupAmmo, int maxAmmo, float rate = 4f) => Make<WeaponData>(
            ("displayName", name), ("infiniteAmmo", infinite), ("pickupAmmo", pickupAmmo), ("maxAmmo", maxAmmo), ("fireRate", rate));

        public static ThrowableData Grenade() => Make<ThrowableData>(("startCount", 10), ("cap", 20));

        public static GameRules Rules() => Make<GameRules>(
            ("startLives", 3), ("continues", 3), ("continueSeconds", 10f), ("maxLiveEnemies", 8), ("minSpawnDistance", 3f),
            ("offscreenMargin", 1f), ("missionBanner", 2.5f), ("goBanner", 0.8f), ("bossDefeatFreeze", 1.5f),
            ("missionCompleteBanner", 2f), ("tallyLineInterval", 0.6f), ("highScoreCapacity", 5), ("highScoreShowSeconds", 6f),
            ("pauseDuck", 0.3f), ("gameOverSeconds", 3f));

        public static ScoringRules Scoring() => Make<ScoringRules>(
            ("extraLifeFirst", 20000), ("extraLifeEvery", 50000), ("prisonerTally", 1000), ("knifeBonus", 100),
            ("accuracyPerPercent", 50), ("accuracyMax", 5000), ("timePar", 240), ("timePerSecond", 25), ("grenadeBonus", 100));

        public static MissionData Mission() => Make<MissionData>(
            ("displayName", "MISSION 1 - MEDINA"), ("sceneName", "Stage1_Medina"), ("stageMinX", 0f), ("stageMaxX", 380f));
    }
}
