using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Chain explosions for deathDuration seconds, then reports completion.</summary>
    public sealed class BossDeathState : BossStateBase
    {
        private readonly Action _onChain;
        private readonly Action _onFinished;
        private float _chain;
        private bool _finished;

        public BossDeathState(IBossContext ctx, BossModel model, BossData data, Action onChain, Action onFinished)
            : base(ctx, model, data, null, null)
        {
            _onChain = onChain;
            _onFinished = onFinished;
        }

        public bool IsFinished => _finished;

        protected override void OnEnter()
        {
            _chain = 0f;
            _finished = false;
            Boss.SetInvulnerable(true);
            Boss.MoveHorizontal(0f);
            Boss.SetContactDamage(false);
            Boss.SetWeakSpotActive(false, 1f);
            Boss.View.SetTelegraph(false);
            Boss.View.PlayDeath(0);
        }

        protected override void OnTick(float dt)
        {
            if (_finished) return;
            _chain += dt;
            while (_chain >= Data.ChainInterval)
            {
                _chain -= Data.ChainInterval;
                _onChain?.Invoke();
            }
            if (Elapsed >= Data.DeathDuration)
            {
                _finished = true;
                _onFinished?.Invoke();
            }
        }
    }
}
