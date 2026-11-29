using MetalSlugX.Weapons;

namespace MetalSlugX.Pickups
{
    public interface IPickupReceiver
    {
        void ReceiveWeapon(WeaponData w, int ammo);
        void ReceiveGrenades(int n);
    }
}
