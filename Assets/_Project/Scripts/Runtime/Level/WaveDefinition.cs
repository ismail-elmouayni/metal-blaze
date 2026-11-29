using System;
using MetalSlugX.Enemies;
using UnityEngine;

namespace MetalSlugX.Level
{
    [Serializable]
    public sealed class WaveEntry
    {
        public EnemyData enemy;
        public SpawnPoint point;
        [Min(0f)] public float delay;
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public WaveEntry[] entries = Array.Empty<WaveEntry>();
    }
}
