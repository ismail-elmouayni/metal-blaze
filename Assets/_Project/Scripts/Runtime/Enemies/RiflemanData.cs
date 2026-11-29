using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    [CreateAssetMenu(menuName = "MetalSlugX/Enemies/Rifleman Data")]
    public sealed class RiflemanData : EnemyData
    {
        [SerializeField, Min(1f)] private float stopDistance = 7f;
        [SerializeField] private ProjectileData bullet;
        [SerializeField] private Vector2 muzzle = new Vector2(0.5f, 0.9f);
        [SerializeField, Min(0f)] private float doorTelegraph = 0.5f;

        public RiflemanData() => SetBase("Rifleman", 1f, 2.5f, 100, 3, 0.5f, 2f, 0f);

        public float StopDistance => stopDistance;
        public ProjectileData Bullet => bullet;
        public Vector2 Muzzle => muzzle;
        public float DoorTelegraph => doorTelegraph;
    }
}
