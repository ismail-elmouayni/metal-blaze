using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    public interface IProjectileFactory
    {
        Projectile Fire(ProjectileData data, Vector2 origin, Vector2 direction, Team team, GameObject owner, bool countsForAccuracy);
        Projectile Lob(ProjectileData data, Vector2 origin, Vector2 velocity, Team team, GameObject owner);
        Explosion Explode(ExplosionData data, Vector2 position, Team team, GameObject owner, bool countsForAccuracy = false, Projectile source = null);
        void SpawnVfx(PooledObject prefab, Vector2 position, int facing = 1);
    }
}
