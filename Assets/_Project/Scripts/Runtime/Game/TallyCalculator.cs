using UnityEngine;

namespace MetalSlugX.Game
{
    public readonly struct TallyResult
    {
        public readonly int Score, PrisonerBonus, AccuracyBonus, TimeBonus, GrenadeBonus, Total;

        public TallyResult(int score, int prisonerBonus, int accuracyBonus, int timeBonus, int grenadeBonus)
        {
            Score = score;
            PrisonerBonus = prisonerBonus;
            AccuracyBonus = accuracyBonus;
            TimeBonus = timeBonus;
            GrenadeBonus = grenadeBonus;
            Total = score + prisonerBonus + accuracyBonus + timeBonus + grenadeBonus;
        }
    }

    public static class TallyCalculator
    {
        public static TallyResult Compute(int score, int prisoners, int accuracyPercent, float seconds, int grenadesLeft, ScoringRules rules)
        {
            int prisonerBonus = prisoners * rules.PrisonerTally;
            int accuracyBonus = Mathf.Min(accuracyPercent * rules.AccuracyPerPercent, rules.AccuracyMax);
            int timeBonus = Mathf.Max(0, rules.TimePar - Mathf.FloorToInt(seconds)) * rules.TimePerSecond;
            int grenadeBonus = grenadesLeft * rules.GrenadeBonus;
            return new TallyResult(score, prisonerBonus, accuracyBonus, timeBonus, grenadeBonus);
        }
    }
}
