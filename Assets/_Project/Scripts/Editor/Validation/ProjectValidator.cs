using System.Collections.Generic;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using MetalSlugX.Weapons;
using UnityEditor;
using UnityEngine;

namespace MetalSlugX.EditorTools
{
    /// <summary>Checks data assets, telegraph minimums, prefab data references and required scene objects.</summary>
    public static class ProjectValidator
    {
        private static int _errors;

        [MenuItem("MetalBlitz/Validate")]
        public static void ValidateMenu() => Debug.Log($"[MetalBlitz] Validate: {Run()} error(s)");

        public static int Run()
        {
            _errors = 0;
            CheckAll<PlayerData>("t:PlayerData", 1);
            CheckAll<WeaponData>("t:WeaponData", 4, w => Need(w.Projectile, w, "projectile"));
            CheckAll<ProjectileData>("t:ProjectileData", 10, p => { Need(p.Prefab, p, "prefab"); });
            CheckAll<ExplosionData>("t:ExplosionData", 6);
            CheckAll<ThrowableData>("t:ThrowableData", 1, t => Need(t.Projectile, t, "projectile"));
            CheckAll<PickupData>("t:PickupData", 9);
            CheckAll<PrisonerData>("t:PrisonerData", 5, p => Need(p.Drop, p, "drop"));
            CheckAll<DestructibleData>("t:DestructibleData", 1, d => Need(d.Drop, d, "drop"));
            CheckAll<GameRules>("t:GameRules", 1);
            CheckAll<ScoringRules>("t:ScoringRules", 1);
            CheckAll<MissionData>("t:MissionData", 1);

            CheckAll<EnemyData>("t:EnemyData", 3, e =>
            {
                Need(e.Prefab, e, "prefab");
                if (e.Telegraph < 0.5f) Fail($"{e.name}: telegraph {e.Telegraph}s is below the 0.5 s minimum", e);
            });
            CheckAll<BossData>("t:BossData", 1, b =>
            {
                for (int i = 0; i < b.Phases.Length; i++)
                    if (b.Phases[i].telegraph < 0.6f) Fail($"{b.name}: phase {i + 1} telegraph {b.Phases[i].telegraph}s is below 0.6 s", b);
            });

            CheckPrefabs();
            Debug.Log($"[MetalBlitz] ProjectValidator finished with {_errors} error(s).");
            return _errors;
        }

        private static void CheckAll<T>(string filter, int minimum, System.Action<T> each = null) where T : Object
        {
            var guids = AssetDatabase.FindAssets(filter, new[] { "Assets/_Project/Data" });
            if (guids.Length < minimum) Fail($"expected at least {minimum} {typeof(T).Name} asset(s), found {guids.Length}", null);
            foreach (var guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) each?.Invoke(asset);
            }
        }

        private static void Need(Object value, Object owner, string field)
        {
            if (value == null) Fail($"{owner.name}.{field} is not assigned", owner);
        }

        private static void CheckPrefabs()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs", "Assets/_Project/Resources" });
            var missing = new List<string>();
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Component>(true))
                    if (c == null) missing.Add(path);
            }
            foreach (var p in missing) Fail("missing script on prefab " + p, null);
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Systems.prefab") == null)
                Fail("Resources/Systems.prefab is missing (run Build.Prefabs)", null);
        }

        private static void Fail(string message, Object context)
        {
            _errors++;
            Debug.LogError("[MetalBlitz] VALIDATE: " + message, context);
        }
    }
}
