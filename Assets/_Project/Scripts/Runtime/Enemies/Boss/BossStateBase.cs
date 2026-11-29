using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Shared plumbing for boss states: typed context, model, data and attack lookup.</summary>
    public abstract class BossStateBase : EnemyStateBase
    {
        protected readonly IBossContext Boss;
        protected readonly BossModel Model;
        protected readonly BossData Data;
        protected readonly Func<BossAttack, IState> PickAttack;
        protected readonly Func<IState> Idle;

        protected BossStateBase(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pickAttack, Func<IState> idle)
            : base(ctx)
        {
            Boss = ctx;
            Model = model;
            Data = data;
            PickAttack = pickAttack;
            Idle = idle;
        }

        protected void FacePlayer()
        {
            if (Boss.PlayerAlive) Boss.Face(Boss.PlayerPosition.x >= Boss.Position.x ? 1 : -1);
        }

        protected void BeginTelegraph()
        {
            Boss.MoveHorizontal(0f);
            FacePlayer();
            Boss.View.SetTelegraph(true);
        }
    }
}
