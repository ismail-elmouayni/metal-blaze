using UnityEngine;

namespace MetalSlugX.Game
{
    public sealed class AccuracyTracker
    {
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Percent => Mathf.RoundToInt(100f * Hits / Mathf.Max(1, Shots));

        public void Shot() => Shots++;
        public void Hit() => Hits++;

        public void Reset()
        {
            Shots = 0;
            Hits = 0;
        }
    }
}
