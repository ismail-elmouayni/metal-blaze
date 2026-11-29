using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>
    /// Base for enemy/boss states. A state asks for a transition with <see cref="GoTo"/>; if no machine is bound
    /// (standalone use in tests) the request is stored in <see cref="PendingNext"/>.
    /// </summary>
    public abstract class EnemyStateBase : IState
    {
        protected readonly IEnemyContext Ctx;
        protected float Elapsed;

        protected EnemyStateBase(IEnemyContext ctx) => Ctx = ctx;

        public StateMachine Machine { get; set; }
        public IState PendingNext { get; private set; }

        public void Enter()
        {
            Elapsed = 0f;
            PendingNext = null;
            OnEnter();
        }

        public void Tick(float dt)
        {
            Elapsed += dt;
            OnTick(dt);
        }

        public virtual void FixedTick(float dt) { }

        public void Exit() => OnExit();

        protected virtual void OnEnter() { }
        protected virtual void OnTick(float dt) { }
        protected virtual void OnExit() { }

        protected void GoTo(IState next)
        {
            if (next == null) return;
            PendingNext = next;
            if (Machine != null) Machine.ChangeState(next);
        }
    }
}
