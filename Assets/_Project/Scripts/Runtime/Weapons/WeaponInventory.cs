using System;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>One special-weapon slot plus the infinite pistol.</summary>
    public sealed class WeaponInventory
    {
        private readonly WeaponData _pistol;

        public WeaponInventory(WeaponData pistol)
        {
            _pistol = pistol;
            Current = pistol;
        }

        public WeaponData Current { get; private set; }
        public int Ammo { get; private set; }
        public bool IsInfinite => Current == _pistol || (Current != null && Current.InfiniteAmmo);

        public event Action Changed;

        public void Pickup(WeaponData weapon, int amount)
        {
            if (weapon == null || weapon == _pistol) return;
            int cap = weapon.MaxAmmo > 0 ? weapon.MaxAmmo : int.MaxValue;
            if (weapon == Current) Ammo = Mathf.Min(cap, Ammo + amount);
            else
            {
                Current = weapon;
                Ammo = Mathf.Min(cap, amount);
            }
            Changed?.Invoke();
        }

        public bool TryConsume()
        {
            if (IsInfinite) return true;
            if (Ammo <= 0)
            {
                ResetToPistol();
                return false;
            }
            Ammo--;
            if (Ammo <= 0) ResetToPistol();
            else Changed?.Invoke();
            return true;
        }

        public void ResetToPistol()
        {
            Current = _pistol;
            Ammo = 0;
            Changed?.Invoke();
        }
    }
}
