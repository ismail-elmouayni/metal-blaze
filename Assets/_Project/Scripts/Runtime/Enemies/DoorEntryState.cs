using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>0.5 s door telegraph before a Door-spawned enemy starts acting.</summary>
    public sealed class DoorEntryState : EnemyStateBase
    {
        private readonly float _duration;
        private readonly Func<IState> _next;

        public DoorEntryState(IEnemyContext ctx, float duration, Func<IState> next) : base(ctx)
        {
            _duration = duration;
            _next = next;
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            Ctx.View.SetTelegraph(true);
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= _duration) GoTo(_next());
        }

        protected override void OnExit() => Ctx.View.SetTelegraph(false);
    }
}
