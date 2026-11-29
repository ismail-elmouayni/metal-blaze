namespace MetalSlugX.Pickups
{
    /// <summary>Prisoner state: Bound -> Freed (salute) -> Leaving (runs off) -> Gone.</summary>
    public sealed class PrisonerModel
    {
        public enum State : byte { Bound, Freed, Leaving, Gone }

        private readonly PrisonerData _data;
        private float _timer;

        public PrisonerModel(PrisonerData data) => _data = data;

        public State Current { get; private set; }

        /// <summary>True only from Bound (exactly once).</summary>
        public bool TryFree()
        {
            if (Current != State.Bound) return false;
            Current = State.Freed;
            _timer = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (Current == State.Bound || Current == State.Gone) return;
            _timer += dt;
            if (Current == State.Freed && _timer >= _data.SaluteSeconds)
            {
                Current = State.Leaving;
                _timer = 0f;
            }
            else if (Current == State.Leaving && _timer >= _data.LeaveSeconds)
            {
                Current = State.Gone;
            }
        }
    }
}
