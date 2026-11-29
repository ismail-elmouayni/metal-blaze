using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Invulnerable walk-in from the right edge of the arena.</summary>
    public sealed class BossIntroState : BossStateBase
    {
        public BossIntroState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            Boss.SetInvulnerable(true);
            Boss.Face(-1);
            Boss.MoveHorizontal(-Data.IntroWalkSpeed);
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= Data.IntroSeconds) GoTo(Idle());
        }

        protected override void OnExit()
        {
            Boss.MoveHorizontal(0f);
            Boss.SetInvulnerable(false);
        }
    }
}
