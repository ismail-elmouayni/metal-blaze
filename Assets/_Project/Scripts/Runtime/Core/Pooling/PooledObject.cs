using System;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Base for everything spawned through <see cref="IPoolService"/>. Never Destroy a pooled object: call ReturnToPool.</summary>
    public abstract class PooledObject : MonoBehaviour, IPoolable
    {
        private Action<PooledObject> _release;

        public bool IsSpawned { get; private set; }

        internal void BindPool(Action<PooledObject> release) => _release = release;

        public void ReturnToPool()
        {
            if (!IsSpawned) return;
            if (_release != null) _release(this);
            else
            {
                IsSpawned = false;
                Destroy(gameObject);
            }
        }

        public virtual void OnSpawned() { IsSpawned = true; }

        public virtual void OnDespawned() { IsSpawned = false; }
    }
}
