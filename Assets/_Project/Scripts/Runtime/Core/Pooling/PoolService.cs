using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Per-stage pool registry keyed by prefab. Lives in the stage scene.</summary>
    // Order -200: registers IPoolService in Awake before scene consumers resolve it in Start.
    [DefaultExecutionOrder(-200)]
    public sealed class PoolService : MonoBehaviour, IPoolService
    {
        private sealed class Entry
        {
            public ComponentPool<PooledObject> Pool;
            public Action<PooledObject> Release;
            public Transform Root;
        }

        [SerializeField] private PoolPrewarmData prewarm;

        private readonly Dictionary<PooledObject, Entry> _pools = new Dictionary<PooledObject, Entry>();

        private void Awake()
        {
            ServiceRegistry.Register<IPoolService>(this);
            if (prewarm == null) return;
            var entries = prewarm.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].prefab != null) Prewarm(entries[i].prefab, entries[i].prewarm, entries[i].max);
            }
        }

        private void OnDestroy() => ServiceRegistry.Unregister<IPoolService>(this);

        public void Prewarm(PooledObject prefab, int count, int max)
        {
            if (prefab == null || _pools.ContainsKey(prefab)) return;
            CreateEntry(prefab, count, max);
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : PooledObject
        {
            if (prefab == null) return null;
            if (!_pools.TryGetValue(prefab, out var entry))
            {
                Debug.LogWarning($"PoolService: '{prefab.name}' was not prewarmed; creating a default pool.", this);
                entry = CreateEntry(prefab, 4, 64);
            }
            var item = entry.Pool.Get(position, rotation);
            item.BindPool(entry.Release);
            return (T)item;
        }

        public void ReleaseAll()
        {
            foreach (var kv in _pools)
            {
                var root = kv.Value.Root;
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    var po = root.GetChild(i).GetComponent<PooledObject>();
                    if (po != null && po.IsSpawned) po.ReturnToPool();
                }
            }
        }

        private Entry CreateEntry(PooledObject prefab, int count, int max)
        {
            var rootGo = new GameObject("Pool_" + prefab.name);
            rootGo.transform.SetParent(transform, false);
            var entry = new Entry { Root = rootGo.transform };
            entry.Pool = new ComponentPool<PooledObject>(prefab, entry.Root, Mathf.Max(0, count), Mathf.Max(1, max));
            entry.Release = entry.Pool.Release;
            _pools[prefab] = entry;
            return entry;
        }
    }
}
