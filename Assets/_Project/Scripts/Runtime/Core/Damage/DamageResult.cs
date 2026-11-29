namespace MetalSlugX.Core
{
    /// <summary>Outcome of <see cref="IDamageable.TakeDamage"/>; lets attackers count hits and kills without extra queries.</summary>
    public enum DamageResult : byte
    {
        /// <summary>Same team, invulnerable, already dead or otherwise rejected.</summary>
        Ignored = 0,
        Damaged = 1,
        Killed = 2,
        /// <summary>Non-health interaction consumed the hit (e.g. a prisoner was freed).</summary>
        Interacted = 3
    }
}
