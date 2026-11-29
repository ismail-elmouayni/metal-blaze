using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Phase 3 transition: invulnerable for a second while the armour breaks and the weak spot opens.</summary>
    public sealed class BossArmourBreakState : BossStateBase
    {
        public BossArmourBreakState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            Boss.MoveHorizontal(0f);
            Boss.SetContactDamage(false);
            Boss.SetInvulnerable(true);
            Boss.SetWeakSpotActive(true, Model.WeakSpotMultiplier);
            Boss.View.SetTelegraph(false);
            Boss.View.SetPhase(3);
        }

        protected override void OnTick(float dt)
        {
            if (Elapsed >= Data.ArmourBreakSeconds) GoTo(Idle());
        }

        protected override void OnExit() => Boss.SetInvulnerable(false);
    }
}
