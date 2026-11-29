using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Immutable description of one damage event. Amount is float so multipliers (weak spot x1.5) stay exact.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector2 Direction;
        public readonly GameObject Source;
        public readonly Team SourceTeam;
        public readonly DamageKind Kind;

        public DamageInfo(float amount, Vector2 direction, GameObject source, Team sourceTeam, DamageKind kind)
        {
            Amount = amount;
            Direction = direction;
            Source = source;
            SourceTeam = sourceTeam;
            Kind = kind;
        }

        public bool IgnoresInvulnerability => Kind == DamageKind.Pit;

        public DamageInfo WithAmount(float amount) => new DamageInfo(amount, Direction, Source, SourceTeam, Kind);
    }
}
