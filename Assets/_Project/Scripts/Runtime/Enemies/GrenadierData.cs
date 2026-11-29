using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    [CreateAssetMenu(menuName = "MetalSlugX/Enemies/Grenadier Data")]
    public sealed class GrenadierData : EnemyData
    {
        [SerializeField, Min(1f)] private float aggroRange = 12f;
        [SerializeField] private ProjectileData grenade;
        [SerializeField, Min(0.2f)] private float flightTime = 1f;
        [SerializeField] private Vector2 muzzle = new Vector2(0.4f, 1.2f);
        [SerializeField, Min(0f)] private float doorTelegraph = 0.5f;

        public GrenadierData() => SetBase("Grenadier", 2f, 0f, 200, 3, 1.2f, 3f, 0f);

        public float AggroRange => aggroRange;
        public float WindUp => Telegraph;
        public ProjectileData Grenade => grenade;
        public float FlightTime => flightTime;
        public Vector2 Muzzle => muzzle;
        public float DoorTelegraph => doorTelegraph;
    }
}
