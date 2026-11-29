using System;
using MetalSlugX.Core;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Telegraph -> fan of bullets centred on the player.</summary>
    public sealed class BossSprayState : BossStateBase
    {
        private const float RecoverSeconds = 0.4f;

        private readonly Vector2[] _dirs = new Vector2[16];
        private readonly System.Random _rng = new System.Random();
        private float _telegraph;
        private bool _fired;
        private float _firedAt;

        public BossSprayState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            _telegraph = Model.PhaseData.telegraph;
            _fired = false;
            BeginTelegraph();
        }

        protected override void OnTick(float dt)
        {
            if (!_fired)
            {
                if (Elapsed < _telegraph) return;
                Boss.View.SetTelegraph(false);
                Fire();
                _fired = true;
                _firedAt = Elapsed;
                return;
            }
            if (Elapsed - _firedAt >= RecoverSeconds) GoTo(Idle());
        }

        private void Fire()
        {
            Boss.View.PlayAttack(2);
            Vector2 muzzle = Boss.Position + new Vector2(Data.SprayMuzzle.x * Boss.Facing, Data.SprayMuzzle.y);
            Vector2 target = Boss.PlayerAlive ? Boss.PlayerPosition + new Vector2(0f, 0.9f) : muzzle + new Vector2(Boss.Facing, 0f);
            Vector2 dir = target - muzzle;
            if (dir.sqrMagnitude < 0.0001f) dir = new Vector2(Boss.Facing, 0f);
            dir.Normalize();
            int n = SpreadPattern.Fill(dir, Data.SprayCount, Data.SpraySpreadDeg * 0.5f, SpreadMode.Fan, _rng, _dirs);
            for (int i = 0; i < n; i++) Boss.FireProjectile(Data.Shrapnel, Data.SprayMuzzle, _dirs[i]);
        }

        protected override void OnExit() => Boss.View.SetTelegraph(false);
    }
}
