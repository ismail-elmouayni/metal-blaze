using System;
using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Telegraph -> rush across the arena with contact damage -> recover (phase 3 chains straight into the next attack).</summary>
    public sealed class BossChargeState : BossStateBase
    {
        private const float RushTimeout = 4f;

        private enum Step : byte { Telegraph, Rush, Recover }

        private Step _step;
        private float _stepStart;
        private float _telegraph, _speed, _recover;
        private int _dir;

        public BossChargeState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            var p = Model.PhaseData;
            _telegraph = p.telegraph;
            _speed = p.chargeSpeed;
            _recover = p.recoverTime;
            _step = Step.Telegraph;
            _stepStart = 0f;
            BeginTelegraph();
        }

        protected override void OnTick(float dt)
        {
            float t = Elapsed - _stepStart;
            switch (_step)
            {
                case Step.Telegraph:
                    if (t < _telegraph) return;
                    Boss.View.SetTelegraph(false);
                    float center = (Boss.ArenaMinX + Boss.ArenaMaxX) * 0.5f;
                    _dir = Boss.Position.x > center ? -1 : 1;
                    Boss.Face(_dir);
                    Boss.SetContactDamage(true);
                    Boss.MoveHorizontal(_dir * _speed);
                    _step = Step.Rush;
                    _stepStart = Elapsed;
                    break;

                case Step.Rush:
                    float target = _dir < 0 ? Boss.ArenaMinX + Data.ChargeEdgeMargin : Boss.ArenaMaxX - Data.ChargeEdgeMargin;
                    bool arrived = _dir < 0 ? Boss.Position.x <= target : Boss.Position.x >= target;
                    if (!arrived && t < RushTimeout) return;
                    Boss.MoveHorizontal(0f);
                    Boss.SetContactDamage(false);
                    _step = Step.Recover;
                    _stepStart = Elapsed;
                    if (Model.Phase >= 3) GoTo(PickAttack(Model.NextAttack())); // chain: skip recovery
                    break;

                case Step.Recover:
                    if (t >= _recover) GoTo(Idle());
                    break;
            }
        }

        protected override void OnExit()
        {
            Boss.MoveHorizontal(0f);
            Boss.SetContactDamage(false);
            Boss.View.SetTelegraph(false);
        }
    }
}
