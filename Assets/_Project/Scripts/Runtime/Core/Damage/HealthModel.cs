using System;

namespace MetalSlugX.Core
{
    /// <summary>Plain C# hit points with team filtering and invulnerability. EditMode-testable.</summary>
    public sealed class HealthModel
    {
        private float _invulnerableRemaining;

        public HealthModel(float max, Team team)
        {
            Max = max;
            Current = max;
            Team = team;
        }

        public float Current { get; private set; }
        public float Max { get; private set; }
        public Team Team { get; }
        public bool IsAlive => Current > 0f;
        public bool IsInvulnerable => _invulnerableRemaining > 0f;
        public float Normalized => Max <= 0f ? 0f : Current / Max;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        public DamageResult Apply(in DamageInfo info)
        {
            if (!IsAlive) return DamageResult.Ignored;
            if (info.SourceTeam != Team.Neutral && info.SourceTeam == Team) return DamageResult.Ignored;
            if (IsInvulnerable && !info.IgnoresInvulnerability) return DamageResult.Ignored;

            Current -= info.Amount;
            if (Current > 0f)
            {
                Damaged?.Invoke(info);
                return DamageResult.Damaged;
            }

            Current = 0f;
            Damaged?.Invoke(info);
            Died?.Invoke(info);
            return DamageResult.Killed;
        }

        public void SetInvulnerable(float seconds)
        {
            if (seconds > _invulnerableRemaining) _invulnerableRemaining = seconds;
        }

        public void ClearInvulnerable() => _invulnerableRemaining = 0f;

        public void Tick(float dt)
        {
            if (_invulnerableRemaining > 0f)
            {
                _invulnerableRemaining -= dt;
                if (_invulnerableRemaining < 0f) _invulnerableRemaining = 0f;
            }
        }

        public void Reset(float? max = null)
        {
            if (max.HasValue) Max = max.Value;
            Current = Max;
            _invulnerableRemaining = 0f;
        }
    }
}
