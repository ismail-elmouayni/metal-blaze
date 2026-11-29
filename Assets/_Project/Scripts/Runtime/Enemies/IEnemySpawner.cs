namespace MetalSlugX.Enemies
{
    public interface IEnemySpawner
    {
        int LiveCount { get; }
        void Request(in EnemySpawnRequest request);
        void KillAll(bool awardScore);
        void CancelPending();
    }
}
