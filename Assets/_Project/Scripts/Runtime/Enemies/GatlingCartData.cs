using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    [CreateAssetMenu(menuName = "MetalSlugX/Enemies/Gatling Cart Data")]
    public sealed class GatlingCartData : EnemyData
    {
        [SerializeField, Min(1f)] private float aggroRange = 12f;
        [SerializeField, Min(1)] private int volleys = 3;
        [SerializeField, Min(0.1f)] private float volleyDuration = 0.5f;
        [SerializeField, Min(1f)] private float shotsPerSecond = 8f;
        [SerializeField, Min(0f)] private float volleyGap = 0.3f;
        [SerializeField] private ProjectileData bullet;
        [SerializeField] private Vector2 muzzle = new Vector2(1.0f, 0.8f);

        public GatlingCartData() => SetBase("Gatling Cart", 10f, 0f, 500, 1, 1.0f, 2.5f, 0.04f);

        public float AggroRange => aggroRange;
        public float SpinUp => Telegraph;
        public int Volleys => volleys;
        public float VolleyDuration => volleyDuration;
        public float ShotsPerSecond => shotsPerSecond;
        public float VolleyGap => volleyGap;
        public ProjectileData Bullet => bullet;
        public Vector2 Muzzle => muzzle;
    }
}
