using MetalSlugX.Game;

namespace MetalSlugX.Pickups
{
    /// <summary>Pure routing of a pickup to the player loadout or the game session.</summary>
    public static class PickupApplier
    {
        public static void Apply(PickupData data, IPickupReceiver player, IGameSession session)
        {
            if (data == null) return;
            switch (data.Kind)
            {
                case PickupKind.Weapon: player?.ReceiveWeapon(data.Weapon, data.Amount); break;
                case PickupKind.Grenades: player?.ReceiveGrenades(data.Amount); break;
                case PickupKind.Score: session?.AddScore(data.Points); break;
                case PickupKind.ExtraLife: session?.AddLife(); break;
            }
        }
    }
}
