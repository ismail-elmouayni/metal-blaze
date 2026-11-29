using System;

namespace MetalSlugX.Enemies
{
    public readonly struct EnemySpawnRequest
    {
        public readonly EnemyData Data;
        public readonly SpawnPoint Point;
        public readonly float Delay;
        public readonly Action<EnemyActor> OnSpawned;

        public EnemySpawnRequest(EnemyData data, SpawnPoint point, float delay, Action<EnemyActor> onSpawned)
        {
            Data = data;
            Point = point;
            Delay = delay;
            OnSpawned = onSpawned;
        }
    }
}
