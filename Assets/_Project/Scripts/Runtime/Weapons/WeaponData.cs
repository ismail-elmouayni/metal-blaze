using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    [CreateAssetMenu(menuName = "MetalSlugX/Weapons/Weapon Data")]
    public sealed class WeaponData : ScriptableObject
    {
        [SerializeField] private string displayName = "PISTOL";
        [SerializeField] private AudioCue announcerCue;
        [SerializeField] private Sprite hudIcon;
        [SerializeField] private ProjectileData projectile;
        [SerializeField, Min(0.1f)] private float fireRate = 4f;
        [SerializeField, Min(1)] private int pelletCount = 1;
        [SerializeField, Min(0f)] private float spreadDegrees;
        [SerializeField] private SpreadMode spreadMode = SpreadMode.None;
        [SerializeField] private bool infiniteAmmo;
        [SerializeField, Min(0)] private int pickupAmmo = 100;
        [SerializeField, Min(0)] private int maxAmmo = 200;
        [SerializeField] private AudioCue fireCue;
        [SerializeField] private PooledObject muzzleFlashPrefab;
        [SerializeField] private bool ejectsCasing = true;
        [SerializeField] private PooledObject casingPrefab;

        public string DisplayName => displayName;
        public AudioCue AnnouncerCue => announcerCue;
        public Sprite HudIcon => hudIcon;
        public ProjectileData Projectile => projectile;
        public float FireRate => fireRate;
        public int PelletCount => pelletCount;
        public float SpreadDegrees => spreadDegrees;
        public SpreadMode SpreadMode => spreadMode;
        public bool InfiniteAmmo => infiniteAmmo;
        public int PickupAmmo => pickupAmmo;
        public int MaxAmmo => maxAmmo;
        public AudioCue FireCue => fireCue;
        public PooledObject MuzzleFlashPrefab => muzzleFlashPrefab;
        public bool EjectsCasing => ejectsCasing;
        public PooledObject CasingPrefab => casingPrefab;

        /// <summary>Runtime/test helper: builds an unsaved WeaponData without an asset.</summary>
        public static WeaponData CreateRuntime(string name, float fireRate, int pelletCount, float spreadDegrees,
            SpreadMode mode, bool infinite, int pickupAmmo, int maxAmmo, ProjectileData projectile = null)
        {
            var w = CreateInstance<WeaponData>();
            w.name = name;
            w.displayName = name;
            w.fireRate = fireRate;
            w.pelletCount = pelletCount;
            w.spreadDegrees = spreadDegrees;
            w.spreadMode = mode;
            w.infiniteAmmo = infinite;
            w.pickupAmmo = pickupAmmo;
            w.maxAmmo = maxAmmo;
            w.projectile = projectile;
            return w;
        }
    }
}
