using UnityEngine;

namespace MetalSlugX.Core
{
    public interface IPoolService
    {
        T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : PooledObject;
        void Prewarm(PooledObject prefab, int count, int max);
        void ReleaseAll();
    }
}
