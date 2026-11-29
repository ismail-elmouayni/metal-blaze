using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Shared warning phase. Guarantees nothing is fired until `duration` has elapsed.</summary>
    public sealed class EnemyTelegraphState : EnemyStateBase
    {
        private readonly float _duration;
        private readonly Func<IState> _next;

        public EnemyTelegraphState(IEnemyContext ctx, float duration, Func<IState> next) : base(ctx)
        {
            _duration = duration;
            _next = next;
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            if (Ctx.PlayerAlive) Ctx.Face(Ctx.PlayerPosition.x >= Ctx.Position.x ? 1 : -1);
            Ctx.View.SetTelegraph(true);
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= _duration) GoTo(_next());
        }

        protected override void OnExit() => Ctx.View.SetTelegraph(false);
    }
}
