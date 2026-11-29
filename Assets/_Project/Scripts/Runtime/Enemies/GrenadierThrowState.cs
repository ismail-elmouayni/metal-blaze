using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Lobs one grenade aimed at the player's position at throw time.</summary>
    public sealed class GrenadierThrowState : EnemyStateBase
    {
        private const float RecoverSeconds = 0.3f;

        private readonly GrenadierData _data;
        private readonly Func<IState> _next;

        public GrenadierThrowState(IEnemyContext ctx, GrenadierData data, Func<IState> next) : base(ctx)
        {
            _data = data;
            _next = next;
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            Ctx.View.PlayThrow();
            Vector2 muzzleWorld = Ctx.Position + new Vector2(_data.Muzzle.x * Ctx.Facing, _data.Muzzle.y);
            Vector2 target = Ctx.PlayerAlive ? Ctx.PlayerPosition : Ctx.Position + new Vector2(Ctx.Facing * 4f, 0f);
            float gravity = _data.Grenade != null && _data.Grenade.Gravity > 0f ? _data.Grenade.Gravity : Ctx.Gravity;
            Vector2 v = Ballistics.VelocityToHit(muzzleWorld, target, gravity, _data.FlightTime);
            Ctx.LobProjectile(_data.Grenade, _data.Muzzle, v);
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= RecoverSeconds) GoTo(_next());
        }
    }
}
