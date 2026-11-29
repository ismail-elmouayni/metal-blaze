using UnityEngine;

namespace MetalSlugX.Enemies
{
    public interface IBossContext : IEnemyContext
    {
        float ArenaMinX { get; }
        float ArenaMaxX { get; }
        void SetContactDamage(bool on);
        void SetWeakSpotActive(bool active, float multiplier);
        void ShowShellMarker(Vector2 groundPoint, float seconds);
        void SummonRiflemen(int count);
        void SetInvulnerable(bool on);
    }
}
