namespace MetalSlugX.Core
{
    /// <summary>Anything that can receive a <see cref="DamageInfo"/> (Health, prisoner rescue, boss weak spot).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        Team Team { get; }
        DamageResult TakeDamage(in DamageInfo info);
    }
}
