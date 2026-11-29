namespace MetalSlugX.Enemies
{
    /// <summary>Arena bounds and summon spawn points handed to the boss when the fight starts.</summary>
    public readonly struct BossArenaInfo
    {
        public readonly float MinX;
        public readonly float MaxX;
        public readonly SpawnPoint[] SummonPoints;

        public BossArenaInfo(float minX, float maxX, SpawnPoint[] summonPoints)
        {
            MinX = minX;
            MaxX = maxX;
            SummonPoints = summonPoints;
        }
    }
}
