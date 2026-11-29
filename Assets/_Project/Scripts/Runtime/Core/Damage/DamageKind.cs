namespace MetalSlugX.Core
{
    /// <summary>What caused the damage. Used for scoring (knife bonus), feedback and invulnerability rules.</summary>
    public enum DamageKind : byte
    {
        Bullet = 0,
        Explosion = 1,
        Melee = 2,
        Contact = 3,
        /// <summary>Bottomless pit / kill zone. Ignores invulnerability.</summary>
        Pit = 4
    }
}
