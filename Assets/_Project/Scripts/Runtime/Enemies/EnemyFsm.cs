using System;
using System.Collections.Generic;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>A built enemy state machine plus the entry and dead states. Pure C#: drive it with Tick in tests.</summary>
    public sealed class EnemyFsm
    {
        private readonly List<EnemyStateBase> _states = new List<EnemyStateBase>(8);
        private IState _first;
        private EnemyDeadState _dead;

        public StateMachine Machine { get; } = new StateMachine();

        public void Begin() => Machine.ChangeState(_first);
        public void Die() => Machine.ChangeState(_dead);
        public bool IsDead => Machine.Current == _dead;
        public void Tick(float dt) => Machine.Tick(dt);

        internal T Add<T>(T state) where T : EnemyStateBase
        {
            state.Machine = Machine;
            _states.Add(state);
            return state;
        }

        internal void SetFirst(IState state) => _first = state;
        internal void SetDead(EnemyDeadState dead) => _dead = dead;
    }

    /// <summary>Builds the per-enemy state graphs described in the spec (section 3.4).</summary>
    public static class EnemyStateFactory
    {
        public static EnemyFsm CreateRifleman(IEnemyContext ctx, RiflemanData data, SpawnKind kind, System.Random rng = null)
        {
            var fsm = new EnemyFsm();
            EnemyStateBase advance = null, telegraph = null, fire = null, cooldown = null;

            advance = fsm.Add(new EnemyAdvanceState(ctx, data.MoveSpeed, data.StopDistance, 0.5f, () => telegraph));
            telegraph = fsm.Add(new EnemyTelegraphState(ctx, data.Telegraph, () => fire));
            fire = fsm.Add(new RiflemanFireState(ctx, data, () => cooldown));
            cooldown = fsm.Add(new EnemyCooldownState(ctx, data.Cooldown, () =>
            {
                float dx = Math.Abs(ctx.PlayerPosition.x - ctx.Position.x);
                return ctx.PlayerAlive && dx > data.StopDistance + 1f ? advance : telegraph;
            }));
            fsm.SetDead(fsm.Add(new EnemyDeadState(ctx, data.DeathVariants, rng)));
            fsm.SetFirst(kind == SpawnKind.Door ? fsm.Add(new DoorEntryState(ctx, data.DoorTelegraph, () => advance)) : advance);
            return fsm;
        }

        public static EnemyFsm CreateGrenadier(IEnemyContext ctx, GrenadierData data, SpawnKind kind, System.Random rng = null)
        {
            var fsm = new EnemyFsm();
            EnemyStateBase idle = null, telegraph = null, thrower = null, cooldown = null;

            idle = fsm.Add(new EnemyIdleState(ctx, data.AggroRange, 0.5f, () => telegraph));
            telegraph = fsm.Add(new EnemyTelegraphState(ctx, data.WindUp, () => thrower));
            thrower = fsm.Add(new GrenadierThrowState(ctx, data, () => cooldown));
            cooldown = fsm.Add(new EnemyCooldownState(ctx, data.Cooldown, () => idle));
            fsm.SetDead(fsm.Add(new EnemyDeadState(ctx, data.DeathVariants, rng)));
            fsm.SetFirst(kind == SpawnKind.Door ? fsm.Add(new DoorEntryState(ctx, data.DoorTelegraph, () => idle)) : idle);
            return fsm;
        }

        public static EnemyFsm CreateGatling(IEnemyContext ctx, GatlingCartData data, SpawnKind kind, System.Random rng = null)
        {
            var fsm = new EnemyFsm();
            EnemyStateBase idle = null, telegraph = null, burst = null, cooldown = null;

            idle = fsm.Add(new EnemyIdleState(ctx, data.AggroRange, 0f, () => telegraph));
            telegraph = fsm.Add(new EnemyTelegraphState(ctx, data.SpinUp, () => burst));
            burst = fsm.Add(new GatlingBurstState(ctx, data, () => cooldown));
            cooldown = fsm.Add(new EnemyCooldownState(ctx, data.Cooldown, () => idle));
            fsm.SetDead(fsm.Add(new EnemyDeadState(ctx, data.DeathVariants, rng)));
            fsm.SetFirst(idle);
            return fsm;
        }
    }
}
