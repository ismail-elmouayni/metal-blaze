using MetalSlugX.Audio;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    [CreateAssetMenu(menuName = "MetalSlugX/Weapons/Throwable Data")]
    public sealed class ThrowableData : ScriptableObject
    {
        [SerializeField] private ProjectileData projectile;
        [SerializeField, Min(0f)] private float throwSpeed = 9f;
        [SerializeField, Range(0f, 89f)] private float throwAngleDeg = 50f;
        [SerializeField, Min(0f)] private float lockout = 0.3f;
        [SerializeField, Min(0)] private int startCount = 10;
        [SerializeField, Min(1)] private int cap = 20;
        [SerializeField] private AudioCue throwCue;

        public ProjectileData Projectile => projectile;
        public float ThrowSpeed => throwSpeed;
        public float ThrowAngleDeg => throwAngleDeg;
        public float Lockout => lockout;
        public int StartCount => startCount;
        public int Cap => cap;
        public AudioCue ThrowCue => throwCue;
    }
}
