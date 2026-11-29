using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Walk toward the player until within stopDistance while on screen.</summary>
    public sealed class EnemyAdvanceState : EnemyStateBase
    {
        private readonly float _speed, _stopDistance, _screenMargin;
        private readonly Func<IState> _onArrive;

        public EnemyAdvanceState(IEnemyContext ctx, float speed, float stopDistance, float screenMargin, Func<IState> onArrive) : base(ctx)
        {
            _speed = speed;
            _stopDistance = stopDistance;
            _screenMargin = screenMargin;
            _onArrive = onArrive;
        }

        protected override void OnTick(float dt)
        {
            if (!Ctx.PlayerAlive) { Ctx.MoveHorizontal(0f); return; }
            float dx = Ctx.PlayerPosition.x - Ctx.Position.x;
            int dir = dx >= 0f ? 1 : -1;
            if (Mathf.Abs(dx) <= _stopDistance && Ctx.IsOnScreen(_screenMargin))
            {
                Ctx.MoveHorizontal(0f);
                GoTo(_onArrive());
                return;
            }
            Ctx.Face(dir);
            Ctx.MoveHorizontal(dir * _speed);
        }

        protected override void OnExit() => Ctx.MoveHorizontal(0f);
    }
}
