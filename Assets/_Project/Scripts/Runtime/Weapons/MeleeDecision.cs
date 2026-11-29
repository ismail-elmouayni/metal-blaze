namespace MetalSlugX.Weapons
{
    public static class MeleeDecision
    {
        public static bool ShouldKnife(bool targetInRange, bool meleeOnCooldown) => targetInRange && !meleeOnCooldown;
    }
}
