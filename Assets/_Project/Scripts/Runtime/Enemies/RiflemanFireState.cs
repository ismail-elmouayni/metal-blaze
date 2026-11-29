using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Fires one horizontal bullet, then moves on.</summary>
    public sealed class RiflemanFireState : EnemyStateBase
    {
        private const float RecoverSeconds = 0.15f;

        private readonly RiflemanData _data;
        private readonly Func<IState> _next;

        public RiflemanFireState(IEnemyContext ctx, RiflemanData data, Func<IState> next) : base(ctx)
        {
            _data = data;
            _next = next;
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            Ctx.View.PlayAttack(0);
            Ctx.FireProjectile(_data.Bullet, _data.Muzzle, new Vector2(Ctx.Facing, 0f));
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= RecoverSeconds) GoTo(_next());
        }
    }
}
