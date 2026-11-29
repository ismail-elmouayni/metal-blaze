using System;
using MetalSlugX.Pickups;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Player
{
    /// <summary>Owns the weapon inventory and grenade count; receives pickups.</summary>
    public sealed class PlayerLoadout : IPickupReceiver
    {
        private readonly ThrowableData _grenade;

        public PlayerLoadout(WeaponData pistol, ThrowableData grenade)
        {
            _grenade = grenade;
            Weapons = new WeaponInventory(pistol);
            Grenades = grenade.StartCount;
        }

        public WeaponInventory Weapons { get; }
        public int Grenades { get; private set; }

        public event Action<int> GrenadesChanged;

        public bool TryUseGrenade()
        {
            if (Grenades <= 0) return false;
            Grenades--;
            GrenadesChanged?.Invoke(Grenades);
            return true;
        }

        public void AddGrenades(int n)
        {
            Grenades = Mathf.Min(_grenade.Cap, Grenades + n);
            GrenadesChanged?.Invoke(Grenades);
        }

        public void ResetForRespawn()
        {
            Weapons.ResetToPistol();
            Grenades = _grenade.StartCount;
            GrenadesChanged?.Invoke(Grenades);
        }

        public void ReceiveWeapon(WeaponData w, int ammo) => Weapons.Pickup(w, ammo);
        public void ReceiveGrenades(int n) => AddGrenades(n);
    }
}
