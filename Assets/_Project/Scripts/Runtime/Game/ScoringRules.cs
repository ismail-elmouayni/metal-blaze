using UnityEngine;

namespace MetalSlugX.Game
{
    [CreateAssetMenu(menuName = "MetalSlugX/Game/Scoring Rules")]
    public sealed class ScoringRules : ScriptableObject
    {
        [SerializeField, Min(1)] private int extraLifeFirst = 20000;
        [SerializeField, Min(1)] private int extraLifeEvery = 50000;
        [SerializeField, Min(0)] private int prisonerTally = 1000;
        [SerializeField, Min(0)] private int knifeBonus = 100;
        [SerializeField, Min(0)] private int accuracyPerPercent = 50;
        [SerializeField, Min(0)] private int accuracyMax = 5000;
        [SerializeField, Min(0)] private int timePar = 240;
        [SerializeField, Min(0)] private int timePerSecond = 25;
        [SerializeField, Min(0)] private int grenadeBonus = 100;

        public int ExtraLifeFirst => extraLifeFirst;
        public int ExtraLifeEvery => extraLifeEvery;
        public int PrisonerTally => prisonerTally;
        public int KnifeBonus => knifeBonus;
        public int AccuracyPerPercent => accuracyPerPercent;
        public int AccuracyMax => accuracyMax;
        public int TimePar => timePar;
        public int TimePerSecond => timePerSecond;
        public int GrenadeBonus => grenadeBonus;
    }
}
