using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    [CreateAssetMenu(menuName = "MetalSlugX/Weapons/Projectile Data")]
    public sealed class ProjectileData : ScriptableObject
    {
        [SerializeField] private Projectile prefab;
        [SerializeField, Min(0f)] private float damage = 1f;
        [SerializeField, Min(0f)] private float speed = 18f;
        [SerializeField, Min(0f)] private float maxRange = 14f;
        [SerializeField, Min(0.01f)] private float radius = 0.08f;
        [SerializeField] private float gravity;
        [SerializeField, Min(0)] private int pierceCount;
        [SerializeField, Min(0)] private int maxBounces;
        [SerializeField, Range(0f, 1f)] private float restitution = 0.45f;
        [SerializeField, Min(0f)] private float fuseAfterBounce = 0.6f;
        [SerializeField, Min(0f)] private float lifetime;
        [SerializeField] private LayerMask hitMask = (1 << Layers.Ground) | (1 << Layers.Enemy) | (1 << Layers.Destructible) | (1 << Layers.Prisoner);
        [SerializeField] private ExplosionData explosion;
        [SerializeField] private bool explodeOnTimeout;
        [SerializeField] private bool spin;
        [SerializeField] private PooledObject impactVfx;
        [SerializeField] private AudioCue impactCue;

        public Projectile Prefab => prefab;
        public float Damage => damage;
        public float Speed => speed;
        public float MaxRange => maxRange;
        public float Radius => radius;
        public float Gravity => gravity;
        public int PierceCount => pierceCount;
        public int MaxBounces => maxBounces;
        public float Restitution => restitution;
        public float FuseAfterBounce => fuseAfterBounce;
        public float Lifetime => lifetime;
        public LayerMask HitMask => hitMask;
        public ExplosionData Explosion => explosion;
        public bool ExplodeOnTimeout => explodeOnTimeout;
        public bool Spin => spin;
        public PooledObject ImpactVfx => impactVfx;
        public AudioCue ImpactCue => impactCue;
    }
}
