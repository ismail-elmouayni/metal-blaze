using MetalSlugX.Core;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Everything an enemy state may read or do. EnemyActor implements it; tests fake it.</summary>
    public interface IEnemyContext
    {
        Vector2 Position { get; }
        int Facing { get; }
        bool IsGrounded { get; }
        Vector2 PlayerPosition { get; }
        bool PlayerAlive { get; }
        bool IsOnScreen(float margin);
        void MoveHorizontal(float speed);
        void Face(int sign);
        void FireProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 direction);
        void LobProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 velocity);
        ICharacterView View { get; }
        float Gravity { get; }
    }
}
