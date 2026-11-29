using System;

namespace MetalSlugX.Core
{
    public sealed class StateMachine
    {
        public IState Current { get; private set; }
        public float TimeInState { get; private set; }

        public event Action<IState, IState> StateChanged;

        public void ChangeState(IState next)
        {
            if (next == null || next == Current) return;
            var previous = Current;
            previous?.Exit();
            Current = next;
            TimeInState = 0f;
            Current.Enter();
            StateChanged?.Invoke(previous, next);
        }

        public void Tick(float dt)
        {
            TimeInState += dt;
            Current?.Tick(dt);
        }

        public void FixedTick(float dt) => Current?.FixedTick(dt);
    }
}
