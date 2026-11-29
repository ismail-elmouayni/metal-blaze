using UnityEngine;

namespace MetalSlugX.Game
{
    /// <summary>Extra lives at first, first+every, first+2*every ... (interpretation I-1).</summary>
    public sealed class ExtraLifeTracker
    {
        private readonly int _first;
        private readonly int _every;
        private int _awarded;

        public ExtraLifeTracker(int first, int every)
        {
            _first = first;
            _every = Mathf.Max(1, every);
        }

        /// <summary>Returns the number of lives earned by reaching newScore.</summary>
        public int Update(int newScore)
        {
            int reached = newScore < _first ? 0 : 1 + (newScore - _first) / _every;
            int earned = reached - _awarded;
            if (earned <= 0) return 0;
            _awarded = reached;
            return earned;
        }

        public void Reset() => _awarded = 0;
    }
}
