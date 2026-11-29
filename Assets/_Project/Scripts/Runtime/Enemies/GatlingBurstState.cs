using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>3 volleys x 0.5 s at 8 shots/s; aim is recomputed at each volley start toward the player's chest.</summary>
    public sealed class GatlingBurstState : EnemyStateBase
    {
        private static readonly Vector2 Chest = new Vector2(0f, 0.9f);

        private readonly GatlingCartData _data;
        private readonly Func<IState> _next;
        private int _volley;
        private float _volleyTime;
        private int _shotsFired;
        private bool _inGap;
        private Vector2 _dir;

        public GatlingBurstState(IEnemyContext ctx, GatlingCartData data, Func<IState> next) : base(ctx)
        {
            _data = data;
            _next = next;
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            _volley = 0;
            BeginVolley();
        }

        private void BeginVolley()
        {
            _volleyTime = 0f;
            _shotsFired = 0;
            _inGap = false;
            Vector2 muzzleWorld = Ctx.Position + new Vector2(_data.Muzzle.x * Ctx.Facing, _data.Muzzle.y);
            Vector2 target = Ctx.PlayerAlive ? Ctx.PlayerPosition + Chest : muzzleWorld + new Vector2(Ctx.Facing, 0f);
            Vector2 d = target - muzzleWorld;
            _dir = d.sqrMagnitude < 0.0001f ? new Vector2(Ctx.Facing, 0f) : d.normalized;
            Ctx.View.PlayAttack(0);
        }

        protected override void OnTick(float dt)
        {
            _volleyTime += dt;
            float interval = 1f / _data.ShotsPerSecond;

            if (!_inGap)
            {
                while (_shotsFired * interval < _data.VolleyDuration && _volleyTime >= _shotsFired * interval)
                {
                    Ctx.FireProjectile(_data.Bullet, _data.Muzzle, _dir);
                    _shotsFired++;
                }
                if (_volleyTime >= _data.VolleyDuration)
                {
                    _volley++;
                    if (_volley >= _data.Volleys) { GoTo(_next()); return; }
                    _inGap = true;
                    _volleyTime = 0f;
                }
            }
            else if (_volleyTime >= _data.VolleyGap)
            {
                BeginVolley();
            }
        }
    }
}
