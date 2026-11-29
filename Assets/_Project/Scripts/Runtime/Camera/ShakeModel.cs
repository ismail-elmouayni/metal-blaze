using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Cameras
{
    /// <summary>Screen shake: the strongest request wins, linear decay.</summary>
    public sealed class ShakeModel
    {
        private float _amplitude, _duration, _remaining;

        public bool IsActive => _remaining > 0f;

        public void Add(ShakeRequest r)
        {
            float current = _duration > 0f ? _amplitude * (_remaining / _duration) : 0f;
            if (r.Amplitude < current) return;
            _amplitude = r.Amplitude;
            _duration = Mathf.Max(0.0001f, r.Duration);
            _remaining = r.Duration;
        }

        public Vector2 Sample(float unscaledDt, System.Random rng)
        {
            if (_remaining <= 0f) return Vector2.zero;
            _remaining -= unscaledDt;
            if (_remaining <= 0f) { _remaining = 0f; return Vector2.zero; }
            float amp = _amplitude * (_remaining / _duration);
            return new Vector2((float)(rng.NextDouble() * 2.0 - 1.0) * amp, (float)(rng.NextDouble() * 2.0 - 1.0) * amp);
        }
    }
}
