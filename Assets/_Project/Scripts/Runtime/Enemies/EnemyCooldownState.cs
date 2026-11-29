using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    public sealed class EnemyCooldownState : EnemyStateBase
    {
        private readonly float _duration;
        private readonly Func<IState> _next;

        public EnemyCooldownState(IEnemyContext ctx, float duration, Func<IState> next) : base(ctx)
        {
            _duration = duration;
            _next = next;
        }

        protected override void OnEnter() => Ctx.MoveHorizontal(0f);

        protected override void OnTick(float dt)
        {
            if (Elapsed >= _duration) GoTo(_next());
        }
    }
}
