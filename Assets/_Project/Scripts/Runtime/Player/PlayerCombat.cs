using MetalSlugX.Core;
using MetalSlugX.Pickups;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Player
{
    /// <summary>Shooting / knife / grenade orchestration for the player.</summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerData data;
        [SerializeField] private WeaponData pistol;
        [SerializeField] private ThrowableData grenade;
        [SerializeField] private WeaponHolder weaponHolder;
        [SerializeField] private MeleeAttack melee;
        [SerializeField] private GrenadeThrower thrower;
        [SerializeField] private Transform muzzleForward, muzzleUp, muzzleDown, muzzleCrouch;
        [SerializeField] private IntEventChannel grenadesChanged;
        [SerializeField] private AmmoEventChannel ammoChanged;

        private PlayerController _controller;
        private AnimatorCharacterView _view;
        private IPlayerInput _input;
        private FireCooldown _cooldown;
        private float _grenadeLockout;

        public PlayerLoadout Loadout { get; private set; }

        private void Awake()
        {
            if (pistol == null || grenade == null || data == null || melee == null || weaponHolder == null || thrower == null)
            {
                Debug.LogError("PlayerCombat: data, pistol, grenade, melee, weaponHolder or thrower is not assigned.", this);
                enabled = false;
                return;
            }
            _controller = GetComponent<PlayerController>();
            _view = GetComponent<AnimatorCharacterView>();
            Loadout = new PlayerLoadout(pistol, grenade);
            _cooldown = new FireCooldown(pistol.FireRate);
            ServiceRegistry.Register(this);
        }

        private void OnEnable()
        {
            if (Loadout == null) return;
            Loadout.Weapons.Changed += OnWeaponChanged;
            Loadout.GrenadesChanged += OnGrenadesChanged;
        }

        private void OnDisable()
        {
            if (Loadout == null) return;
            Loadout.Weapons.Changed -= OnWeaponChanged;
            Loadout.GrenadesChanged -= OnGrenadesChanged;
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _input);
            OnWeaponChanged();
            OnGrenadesChanged(Loadout.Grenades);
        }

        private void OnDestroy() => ServiceRegistry.Unregister(this);

        private void OnWeaponChanged()
        {
            var inv = Loadout.Weapons;
            _cooldown.SetRate(inv.Current.FireRate);
            if (ammoChanged != null)
                ammoChanged.Raise(new AmmoState(inv.Current.DisplayName, inv.Ammo, inv.IsInfinite));
        }

        private void OnGrenadesChanged(int count)
        {
            if (grenadesChanged != null) grenadesChanged.Raise(count);
        }

        private void Update()
        {
            if (_input == null || _controller == null || !_controller.ControlEnabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused or hit-stopped: no shots, no ammo use
            if (_grenadeLockout > 0f) _grenadeLockout -= dt;

            int facing = _controller.Facing;
            bool pressed = _input.ConsumeFirePressed();
            bool held = _input.FireHeld;
            bool grenadePressed = _input.ConsumeGrenadePressed();

            if (grenadePressed && !melee.IsBusy && _grenadeLockout <= 0f && Loadout.TryUseGrenade())
            {
                _grenadeLockout = grenade.Lockout;
                if (_view != null) _view.PlayThrow();
                thrower.Throw(grenade, facing, Team.Player);
            }

            if (melee.IsBusy)
            {
                _cooldown.Tick(dt, false, false);
                return;
            }

            if ((pressed || held) && MeleeDecision.ShouldKnife(melee.HasTargetInRange(facing), melee.OnCooldown))
            {
                melee.Slash(facing, data.MeleeDamage, data.MeleeDuration);
                if (_view != null) _view.PlayMelee();
                return;
            }

            var aim = _controller.Aim;
            var origin = MuzzleFor(aim);
            var dir = AimResolver.ToVector(aim, facing);
            int fired = weaponHolder.TryFire(Loadout.Weapons, _cooldown, held, pressed, origin, dir, dt);
            if (fired > 0)
            {
                if (_view != null) _view.PlayAttack(0);
                var inv = Loadout.Weapons;
                if (ammoChanged != null)
                    ammoChanged.Raise(new AmmoState(inv.Current.DisplayName, inv.Ammo, inv.IsInfinite));
            }
        }

        private Vector2 MuzzleFor(AimDirection aim)
        {
            Transform t;
            switch (aim)
            {
                case AimDirection.Up: t = muzzleUp; break;
                case AimDirection.Down: t = muzzleDown; break;
                case AimDirection.CrouchForward: t = muzzleCrouch; break;
                default: t = muzzleForward; break;
            }
            return t != null ? (Vector2)t.position : (Vector2)transform.position;
        }
    }
}
