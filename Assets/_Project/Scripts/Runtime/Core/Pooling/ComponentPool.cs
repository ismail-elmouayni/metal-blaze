using UnityEngine;
using UnityEngine.Pool;

namespace MetalSlugX.Core
{
    /// <summary>Thin wrapper over <see cref="ObjectPool{T}"/> for prefab components. See docs/game-design/README.md "Pooling".</summary>
    public sealed class ComponentPool<T> where T : Component, IPoolable
    {
        private readonly ObjectPool<T> _pool;
        private readonly T _prefab;
        private readonly Transform _parent;

        public ComponentPool(T prefab, Transform parent, int prewarm = 16, int max = 256)
        {
            _prefab = prefab;
            _parent = parent;
            _pool = new ObjectPool<T>(
                createFunc: Create,
                actionOnGet: x => { x.gameObject.SetActive(true); x.OnSpawned(); },
                actionOnRelease: x => { x.OnDespawned(); x.gameObject.SetActive(false); },
                actionOnDestroy: x => { if (x != null) Object.Destroy(x.gameObject); },
                collectionCheck: false, defaultCapacity: prewarm, maxSize: max);
            Prewarm(prewarm);
        }

        public int CountActive => _pool.CountActive;
        public int CountInactive => _pool.CountInactive;

        public T Get(Vector3 position, Quaternion rotation)
        {
            var item = _pool.Get();
            item.transform.SetPositionAndRotation(position, rotation);
            return item;
        }

        public void Release(T item) => _pool.Release(item);

        public void Clear() => _pool.Clear();

        private T Create()
        {
            var item = Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(false);
            return item;
        }

        private void Prewarm(int count)
        {
            if (count <= 0) return;
            var buffer = new T[count];
            for (int i = 0; i < count; i++) buffer[i] = _pool.Get();
            for (int i = 0; i < count; i++) _pool.Release(buffer[i]);
        }
    }
}
