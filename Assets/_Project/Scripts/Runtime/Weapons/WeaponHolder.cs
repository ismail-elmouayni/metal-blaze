using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Fires the current weapon: spread, projectile spawn, muzzle flash, casing, sound.</summary>
    public sealed class WeaponHolder : MonoBehaviour
    {
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private PooledObject casingPrefab;

        private readonly Vector2[] _dirs = new Vector2[16];
        private readonly System.Random _rng = new System.Random();
        private IProjectileFactory _factory;

        /// <summary>Returns the number of projectiles spawned this call.</summary>
        public int TryFire(WeaponInventory inv, FireCooldown cd, bool held, bool pressed, Vector2 origin, Vector2 dir, float dt)
        {
            int shots = cd.Tick(dt, held, pressed);
            if (shots <= 0) return 0;
            if (_factory == null && !ServiceRegistry.TryGet(out _factory)) return 0;

            int facing = dir.x < 0f ? -1 : 1;
            int spawned = 0;
            for (int s = 0; s < shots; s++)
            {
                var weapon = inv.Current;
                if (!inv.TryConsume()) break;
                int count = SpreadPattern.Fill(dir, weapon.PelletCount, weapon.SpreadDegrees, weapon.SpreadMode, _rng, _dirs);
                for (int i = 0; i < count; i++)
                {
                    if (_factory.Fire(weapon.Projectile, origin, _dirs[i], Team.Player, gameObject, true) != null) spawned++;
                }
                if (weapon.MuzzleFlashPrefab != null) _factory.SpawnVfx(weapon.MuzzleFlashPrefab, origin, facing);
                var casing = weapon.CasingPrefab != null ? weapon.CasingPrefab : casingPrefab;
                if (weapon.EjectsCasing && casing != null) _factory.SpawnVfx(casing, origin, facing);
                if (sfx != null) sfx.Play(weapon.FireCue, origin);
            }
            return spawned;
        }
    }
}
