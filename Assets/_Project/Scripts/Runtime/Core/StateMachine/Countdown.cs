namespace MetalSlugX.Core
{
    /// <summary>Simple restartable timer. Tick returns true on the tick it reaches zero.</summary>
    public struct Countdown
    {
        public float Remaining { get; private set; }
        public bool IsRunning { get; private set; }

        public void Start(float seconds)
        {
            Remaining = seconds;
            IsRunning = true;
        }

        public bool Tick(float dt)
        {
            if (!IsRunning) return false;
            Remaining -= dt;
            if (Remaining > 0f) return false;
            Remaining = 0f;
            IsRunning = false;
            return true;
        }

        public void Stop()
        {
            IsRunning = false;
            Remaining = 0f;
        }
    }
}
