namespace MetalSlugX.Weapons
{
    /// <summary>Fixed-rate automatic fire, frame-rate independent.</summary>
    public sealed class FireCooldown
    {
        private float _interval;
        private float _timer;

        public FireCooldown(float shotsPerSecond) => SetRate(shotsPerSecond);

        public void SetRate(float shotsPerSecond) => _interval = 1f / (shotsPerSecond > 0.01f ? shotsPerSecond : 0.01f);

        public void Reset() => _timer = 0f;

        /// <summary>Returns the number of shots this frame.</summary>
        public int Tick(float dt, bool triggerHeld, bool triggerPressed)
        {
            _timer -= dt;
            int shots = 0;
            if (triggerHeld || triggerPressed)
            {
                while (_timer <= 0f)
                {
                    shots++;
                    _timer += _interval;
                    if (shots >= 8) { _timer = 0f; break; }
                }
            }
            else if (_timer < 0f)
            {
                _timer = 0f;
            }
            return shots;
        }
    }
}
