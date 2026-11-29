using System;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Stage-scene spawner for projectiles, explosions and small VFX (all pooled).</summary>
    public sealed class ProjectileFactory : MonoBehaviour, IProjectileFactory
    {
        [SerializeField] private VoidEventChannel playerShotFired;
        [SerializeField] private VoidEventChannel playerShotHit;
        [SerializeField] private CameraShakeEventChannel shakeChannel;
        [SerializeField] private FloatEventChannel hitStopChannel;
        [SerializeField] private AudioCueEventChannel sfxChannel;

        private IPoolService _pool;

        private void Awake() => ServiceRegistry.Register<IProjectileFactory>(this);

        private void OnDestroy() => ServiceRegistry.Unregister<IProjectileFactory>(this);

        private IPoolService Pool
        {
            get
            {
                if (_pool == null) ServiceRegistry.TryGet(out _pool);
                return _pool;
            }
        }

        public Projectile Fire(ProjectileData data, Vector2 origin, Vector2 direction, Team team, GameObject owner, bool countsForAccuracy)
        {
            if (data == null) return null;
            var p = Spawn(data, origin);
            if (p == null) return null;
            p.Launch(data, origin, direction.normalized * data.Speed, team, owner, countsForAccuracy);
            if (countsForAccuracy && playerShotFired != null) playerShotFired.Raise();
            return p;
        }

        public Projectile Lob(ProjectileData data, Vector2 origin, Vector2 velocity, Team team, GameObject owner)
        {
            if (data == null) return null;
            var p = Spawn(data, origin);
            if (p == null) return null;
            p.Launch(data, origin, velocity, team, owner, false);
            return p;
        }

        public Explosion Explode(ExplosionData data, Vector2 position, Team team, GameObject owner, bool countsForAccuracy = false, Projectile source = null)
        {
            if (data == null) return null;
            Action onHit = source != null ? (Action)source.CountHit : null;
            var pool = Pool;
            if (data.VfxPrefab != null && pool != null)
            {
                var e = pool.Spawn(data.VfxPrefab, position, Quaternion.identity);
                e.Detonate(data, team, owner, countsForAccuracy, onHit);
                return e;
            }
            // No VFX prefab: still apply damage and feedback.
            Explosion.ApplyDamage(data, position, team, owner, countsForAccuracy ? onHit : null);
            Explosion.Raise(data, position, shakeChannel, hitStopChannel, sfxChannel);
            return null;
        }

        public void SpawnVfx(PooledObject prefab, Vector2 position, int facing = 1)
        {
            var pool = Pool;
            if (prefab == null || pool == null) return;
            var v = pool.Spawn(prefab, position, Quaternion.identity);
            if (v == null) return;
            var s = v.transform.localScale;
            s.x = Mathf.Abs(s.x) * (facing < 0 ? -1f : 1f);
            v.transform.localScale = s;
        }

        private Projectile Spawn(ProjectileData data, Vector2 origin)
        {
            var pool = Pool;
            if (pool == null || data.Prefab == null)
            {
                Debug.LogError("ProjectileFactory: missing pool service or projectile prefab on " + (data != null ? data.name : "null"), this);
                return null;
            }
            var p = pool.Spawn(data.Prefab, origin, Quaternion.identity);
            p.BindAccuracyChannel(playerShotHit);
            return p;
        }
    }
}
