using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Pickups
{
    [CreateAssetMenu(menuName = "MetalSlugX/Pickups/Destructible Data")]
    public sealed class DestructibleData : ScriptableObject
    {
        [SerializeField, Min(1f)] private float maxHp = 3f;
        [SerializeField, Min(0)] private int score = 50;
        [SerializeField] private PickupData drop;
        [SerializeField] private PooledObject breakVfx;
        [SerializeField] private AudioCue breakCue;

        public float MaxHp => maxHp;
        public int Score => score;
        public PickupData Drop => drop;
        public PooledObject BreakVfx => breakVfx;
        public AudioCue BreakCue => breakCue;
    }
}
