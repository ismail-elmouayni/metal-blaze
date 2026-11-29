using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Static enemy waiting for the player to come within aggro range (and on screen).</summary>
    public sealed class EnemyIdleState : EnemyStateBase
    {
        private readonly float _aggroRange, _screenMargin;
        private readonly Func<IState> _next;

        public EnemyIdleState(IEnemyContext ctx, float aggroRange, float screenMargin, Func<IState> next) : base(ctx)
        {
            _aggroRange = aggroRange;
            _screenMargin = screenMargin;
            _next = next;
        }

        protected override void OnEnter() => Ctx.MoveHorizontal(0f);

        protected override void OnTick(float dt)
        {
            if (!Ctx.PlayerAlive) return;
            float dx = Ctx.PlayerPosition.x - Ctx.Position.x;
            Ctx.Face(dx >= 0f ? 1 : -1);
            if (Mathf.Abs(dx) <= _aggroRange && Ctx.IsOnScreen(_screenMargin)) GoTo(_next());
        }
    }
}
