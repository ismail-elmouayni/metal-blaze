using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Enemies
{
    public sealed class EnemySpawnRulesTests
    {
        private static readonly Rect View = new Rect(100f, -0.6f, 20f, 11.25f);   // x 100..120
        private static EnemySpawnRules Rules() => new EnemySpawnRules(8, 3f, 1f);

        [Test] // AC-23
        public void CanSpawn_OffScreenOutsideView_Allowed() =>
            Assert.That(Rules().CanSpawn(SpawnKind.OffScreen, new Vector2(122f, 0), new Vector2(105f, 0), View, 0), Is.True);

        [Test]
        public void CanSpawn_LiveCountAtCap8_Rejected() =>
            Assert.That(Rules().CanSpawn(SpawnKind.OffScreen, new Vector2(122f, 0), new Vector2(105f, 0), View, 8), Is.False);

        [Test]
        public void CanSpawn_OffScreenKindOnScreen_Rejected() =>
            Assert.That(Rules().CanSpawn(SpawnKind.OffScreen, new Vector2(115f, 0), new Vector2(102f, 0), View, 0), Is.False);

        [Test]
        public void CanSpawn_OffScreenInsideMargin_Rejected() =>
            Assert.That(Rules().CanSpawn(SpawnKind.OffScreen, new Vector2(120.5f, 0), new Vector2(102f, 0), View, 0), Is.False, "must be >= 1 u outside");

        [Test]
        public void CanSpawn_CloserThan3UnitsToPlayer_Rejected() =>
            Assert.That(Rules().CanSpawn(SpawnKind.OffScreen, new Vector2(122f, 0), new Vector2(120f, 0), View, 0), Is.False);

        [Test]
        public void CanSpawn_DoorOnScreen_Allowed() =>
            Assert.That(Rules().CanSpawn(SpawnKind.Door, new Vector2(115f, 0), new Vector2(102f, 0), View, 0), Is.True);

        [Test]
        public void CanSpawn_DoorCloserThan3UnitsToPlayer_Rejected() =>
            Assert.That(Rules().CanSpawn(SpawnKind.Door, new Vector2(104f, 0), new Vector2(102f, 0), View, 0), Is.False);

        [Test]
        public void ResolveOffscreenPosition_PlacesBeyondEdge()
        {
            var right = Rules().ResolveOffscreenPosition(1, 0f, View);
            var left = Rules().ResolveOffscreenPosition(-1, 0f, View);
            Assert.That(right.x, Is.EqualTo(120f + 1.5f).Within(0.01f));
            Assert.That(left.x, Is.EqualTo(100f - 1.5f).Within(0.01f));
        }
    }

    public sealed class BallisticsTests
    {
        [Test]
        public void VelocityToHit_LandsOnTargetAfterFlightTime()
        {
            var from = new Vector2(0, 1); var to = new Vector2(-8, 0);
            var v = Ballistics.VelocityToHit(from, to, 20f, 1f);
            var landed = from + v * 1f + 0.5f * new Vector2(0, -20f) * 1f;
            Assert.That(Vector2.Distance(landed, to), Is.LessThan(0.001f));
        }
    }

    /// <summary>AC-10: nothing may be fired before the telegraph has fully elapsed. Uses the shared EnemyTelegraphState (spec 3.4).</summary>
    public sealed class EnemyTelegraphStateTests
    {
        private sealed class FireOnEnter : IState
        {
            private readonly FakeEnemyContext _ctx;
            public FireOnEnter(FakeEnemyContext ctx) { _ctx = ctx; }
            public void Enter() { _ctx.FireProjectile(null, Vector2.zero, Vector2.right); }
            public void Tick(float dt) { }
            public void FixedTick(float dt) { }
            public void Exit() { }
        }

        [TestCase(0.5f)]   // Rifleman
        [TestCase(1.2f)]   // Grenadier
        [TestCase(1.0f)]   // Gatling
        public void Telegraph_NoShotBeforeDuration(float duration)
        {
            var ctx = new FakeEnemyContext();
            var sm = new StateMachine();
            var tele = new EnemyTelegraphState(ctx, duration, () => new FireOnEnter(ctx)) { Machine = sm };
            sm.ChangeState(tele);
            Assert.That(ctx.FakeView.Telegraph, Is.True, "telegraph flag on");

            float dt = 1f / 60f, t = 0f;
            while (ctx.FireTimes.Count == 0 && t < duration + 1f)
            {
                ctx.Clock = t; sm.Tick(dt); t += dt;
            }
            Assert.That(ctx.FireTimes.Count, Is.EqualTo(1));
            Assert.That(ctx.FireTimes[0], Is.GreaterThanOrEqualTo(duration - dt * 1.5f), "fired no earlier than the telegraph duration");
            Assert.That(ctx.FakeView.Telegraph, Is.False, "telegraph flag cleared after");
        }
    }
}
