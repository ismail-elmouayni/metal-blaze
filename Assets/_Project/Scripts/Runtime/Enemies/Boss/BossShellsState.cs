using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Telegraph -> lob N mortar shells at the player (+ offsets) with a ground marker before each impact.</summary>
    public sealed class BossShellsState : BossStateBase
    {
        private static readonly float[] Offsets = { 0f, -1f, 1f, -2f, 2f };

        private float _telegraph, _lead;
        private bool _firing;
        private float _fireStart;
        private int _launched, _markers;
        private Vector2[] _targets;

        public BossShellsState(IBossContext ctx, BossModel model, BossData data, Func<BossAttack, IState> pick, Func<IState> idle)
            : base(ctx, model, data, pick, idle) { }

        protected override void OnEnter()
        {
            var p = Model.PhaseData;
            _telegraph = p.telegraph;
            _lead = p.shellMarkerLead;
            _firing = false;
            _launched = 0;
            _markers = 0;
            if (_targets == null || _targets.Length != Data.ShellCount) _targets = new Vector2[Data.ShellCount];
            BeginTelegraph();
        }

        protected override void OnTick(float dt)
        {
            if (!_firing)
            {
                if (Elapsed < _telegraph) return;
                Boss.View.SetTelegraph(false);
                _firing = true;
                _fireStart = Elapsed;
            }

            float t = Elapsed - _fireStart;
            while (_launched < Data.ShellCount && t >= _launched * Data.ShellSpacing) Launch(_launched++);

            float markerDelay = Mathf.Max(0f, Data.ShellFlight - _lead);
            while (_markers < _launched && t >= _markers * Data.ShellSpacing + markerDelay)
                Boss.ShowShellMarker(_targets[_markers++], _lead);

            if (_markers >= Data.ShellCount) GoTo(Idle());
        }

        private void Launch(int i)
        {
            float px = Boss.PlayerAlive ? Boss.PlayerPosition.x : Boss.Position.x;
            float x = Mathf.Clamp(px + Offsets[i % Offsets.Length] * Data.ShellOffset, Boss.ArenaMinX + 0.5f, Boss.ArenaMaxX - 0.5f);
            var target = new Vector2(x, Boss.Position.y);
            _targets[i] = target;
            Vector2 muzzle = Boss.Position + new Vector2(Data.ShellMuzzle.x * Boss.Facing, Data.ShellMuzzle.y);
            float g = Data.Shell != null && Data.Shell.Gravity > 0f ? Data.Shell.Gravity : Boss.Gravity;
            Boss.LobProjectile(Data.Shell, Data.ShellMuzzle, Ballistics.VelocityToHit(muzzle, target, g, Data.ShellFlight));
        }

        protected override void OnExit() => Boss.View.SetTelegraph(false);
    }
}
