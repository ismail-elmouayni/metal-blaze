using UnityEngine;

namespace MetalSlugX.Game
{
    public sealed class ContinueModel
    {
        private float _remaining;

        public ContinueModel(float seconds) => _remaining = seconds;

        public int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt(_remaining));
        public bool Expired => _remaining <= 0f;

        public void Tick(float unscaledDt)
        {
            if (_remaining > 0f) _remaining -= unscaledDt;
        }
    }
}
