using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Physics layer indices (must match ProjectSetupBuilder) and common masks.</summary>
    public static class Layers
    {
        public const int Ground = 6, Platform = 7, Player = 8, Enemy = 9, Pickup = 10, Prisoner = 11,
                         Destructible = 12, LevelTrigger = 13, Body = 14, Projectile = 15;

        public static readonly LayerMask PlayerShotMask = Bit(Ground) | Bit(Enemy) | Bit(Destructible) | Bit(Prisoner);
        public static readonly LayerMask PlayerBlastMask = Bit(Enemy) | Bit(Destructible);
        public static readonly LayerMask PlayerMeleeMask = Bit(Enemy) | Bit(Destructible) | Bit(Prisoner);
        public static readonly LayerMask EnemyShotMask = Bit(Ground) | Bit(Player);
        public static readonly LayerMask EnemyBlastMask = Bit(Player);
        public static readonly LayerMask GroundMask = Bit(Ground) | Bit(Platform);

        private static int Bit(int layer) => 1 << layer;

        public static ContactFilter2D Filter(LayerMask mask, bool useTriggers = true)
        {
            var filter = new ContactFilter2D();
            filter.useLayerMask = true;
            filter.layerMask = mask;
            filter.useTriggers = useTriggers;
            return filter;
        }
    }
}
