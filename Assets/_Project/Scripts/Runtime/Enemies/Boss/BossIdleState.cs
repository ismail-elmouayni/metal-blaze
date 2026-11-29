using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    public sealed class BossIdleState : BossStateBase
    {
        public BossIdleState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            Boss.MoveHorizontal(0f);
            Boss.View.SetTelegraph(false);
        }

        protected override void OnTick(float dt)
        {
            FacePlayer();
            if (Elapsed >= Model.PhaseData.attackInterval) GoTo(PickAttack(Model.NextAttack()));
        }
    }
}
