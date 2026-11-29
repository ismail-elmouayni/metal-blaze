using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>The boss state graph (spec 3.5). Pure C#: tests drive it with a fake IBossContext.</summary>
    public sealed class BossFsm
    {
        private BossIntroState _intro;
        private BossIdleState _idle;
        private BossChargeState _charge;
        private BossShellsState _shells;
        private BossSprayState _spray;
        private BossArmourBreakState _armour;
        private BossDeathState _death;

        public StateMachine Machine { get; } = new StateMachine();
        public BossModel Model { get; private set; }

        public bool IsDead => Machine.Current == _death;
        public bool IsIntro => Machine.Current == _intro;
        public bool IsArmourBreak => Machine.Current == _armour;
        /// <summary>True while a new summon wave may be requested.</summary>
        public bool CanSummon => Machine.Current != null && !IsIntro && !IsArmourBreak && !IsDead;

        public static BossFsm Create(IBossContext ctx, BossModel model, BossData data, Action onChain = null, Action onDeathFinished = null)
        {
            var fsm = new BossFsm { Model = model };
            Func<BossAttack, IState> pick = fsm.Pick;
            Func<IState> idle = () => fsm._idle;

            fsm._intro = Bind(fsm, new BossIntroState(ctx, model, data, pick, idle));
            fsm._idle = Bind(fsm, new BossIdleState(ctx, model, data, pick, idle));
            fsm._charge = Bind(fsm, new BossChargeState(ctx, model, data, pick, idle));
            fsm._shells = Bind(fsm, new BossShellsState(ctx, model, data, pick, idle));
            fsm._spray = Bind(fsm, new BossSprayState(ctx, model, data, pick, idle));
            fsm._armour = Bind(fsm, new BossArmourBreakState(ctx, model, data, pick, idle));
            fsm._death = Bind(fsm, new BossDeathState(ctx, model, data, onChain, onDeathFinished));
            model.PhaseChanged += fsm.OnPhaseChanged;
            return fsm;
        }

        private static T Bind<T>(BossFsm fsm, T state) where T : EnemyStateBase
        {
            state.Machine = fsm.Machine;
            return state;
        }

        public void Begin() => Machine.ChangeState(_intro);
        public void Die() => Machine.ChangeState(_death);
        public void Tick(float dt) => Machine.Tick(dt);

        private IState Pick(BossAttack attack)
        {
            switch (attack)
            {
                case BossAttack.Charge: return _charge;
                case BossAttack.Shells: return _shells;
                case BossAttack.Spray: return _spray;
                default: return _idle;
            }
        }

        private void OnPhaseChanged(int phase)
        {
            if (phase >= 3 && !IsDead) Machine.ChangeState(_armour);
        }
    }
}
