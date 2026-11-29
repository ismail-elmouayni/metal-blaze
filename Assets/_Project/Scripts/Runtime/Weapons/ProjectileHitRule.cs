using MetalSlugX.Core;

namespace MetalSlugX.Weapons
{
    public static class ProjectileHitRule
    {
        public enum Outcome : byte { Ignore, Damage, Bounce, Stop }

        public static Outcome Classify(int hitLayer, bool hasHurtbox, Team hurtboxTeam, Team shooter, bool isBallistic)
        {
            if (hasHurtbox)
            {
                if (hurtboxTeam != Team.Neutral && hurtboxTeam == shooter) return Outcome.Ignore;
                return Outcome.Damage;
            }
            if (hitLayer == Layers.Ground) return isBallistic ? Outcome.Bounce : Outcome.Stop;
            if (hitLayer == Layers.Platform) return isBallistic ? Outcome.Bounce : Outcome.Ignore;
            return Outcome.Ignore;
        }
    }
}
