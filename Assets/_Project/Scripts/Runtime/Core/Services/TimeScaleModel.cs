namespace MetalSlugX.Core
{
    /// <summary>Pause + hit-stop rules. TimeScale = paused ? 0 : (hitStop > 0 ? 0 : 1).</summary>
    public sealed class TimeScaleModel
    {
        private float _hitStopRemaining;

        public bool IsPaused { get; private set; }
        public float TimeScale => IsPaused || _hitStopRemaining > 0f ? 0f : 1f;

        public void SetPaused(bool p)
        {
            IsPaused = p;
            if (p) _hitStopRemaining = 0f;
        }

        public void HitStop(float s)
        {
            if (IsPaused || s <= 0f) return;
            if (s > _hitStopRemaining) _hitStopRemaining = s;
        }

        public void Tick(float unscaledDt)
        {
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining -= unscaledDt;
                if (_hitStopRemaining < 0f) _hitStopRemaining = 0f;
            }
        }
    }
}
