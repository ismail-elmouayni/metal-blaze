using UnityEngine;

namespace MetalSlugX.Core
{
    public readonly struct ScoreAward
    {
        public readonly int Points;
        public readonly Vector2 Position;
        public ScoreAward(int points, Vector2 position) { Points = points; Position = position; }
    }

    public readonly struct EnemyKilledEvent
    {
        public readonly int Score;
        public readonly Vector2 Position;
        public readonly bool ByMelee;
        public readonly bool AwardScore;
        public EnemyKilledEvent(int score, Vector2 position, bool byMelee, bool awardScore)
        { Score = score; Position = position; ByMelee = byMelee; AwardScore = awardScore; }
    }

    public readonly struct PrisonerRescuedEvent
    {
        public readonly string DisplayName;
        public readonly Vector2 Position;
        public readonly int Points;
        public PrisonerRescuedEvent(string displayName, Vector2 position, int points)
        { DisplayName = displayName; Position = position; Points = points; }
    }

    public readonly struct AmmoState
    {
        public readonly string WeaponName;
        public readonly int Ammo;
        public readonly bool Infinite;
        public AmmoState(string weaponName, int ammo, bool infinite)
        { WeaponName = weaponName; Ammo = ammo; Infinite = infinite; }
    }

    public readonly struct ShakeRequest
    {
        public readonly float Amplitude;
        public readonly float Duration;
        public ShakeRequest(float amplitude, float duration) { Amplitude = amplitude; Duration = duration; }
    }
}
