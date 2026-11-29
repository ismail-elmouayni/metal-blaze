using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    [CreateAssetMenu(menuName = "MetalSlugX/Weapons/Explosion Data")]
    public sealed class ExplosionData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float damage = 5f;
        [SerializeField, Min(0.1f)] private float radius = 2f;
        [SerializeField] private LayerMask damageMask = (1 << Layers.Enemy) | (1 << Layers.Destructible);
        [SerializeField] private Vector2 shake = new Vector2(0.15f, 0.1f);
        [SerializeField, Min(0f)] private float hitStop;
        [SerializeField] private Explosion vfxPrefab;
        [SerializeField, Min(0.05f)] private float vfxDuration = 0.5f;
        [SerializeField] private AudioCue cue;

        public float Damage => damage;
        public float Radius => radius;
        public LayerMask DamageMask => damageMask;
        public Vector2 Shake => shake;
        public float HitStop => hitStop;
        public Explosion VfxPrefab => vfxPrefab;
        public float VfxDuration => vfxDuration;
        public AudioCue Cue => cue;
    }
}
