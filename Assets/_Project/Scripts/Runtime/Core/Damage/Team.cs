namespace MetalSlugX.Core
{
    /// <summary>Allegiance used to filter damage (no friendly fire, no self-splash).</summary>
    public enum Team : byte
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2
    }
}
