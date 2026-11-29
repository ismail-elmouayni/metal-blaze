using MetalSlugX.Enemies;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Enemies
{
    /// <summary>Enemy-specific state graphs (spec 3.4) driven through the pure-C# EnemyFsm.</summary>
    public sealed class EnemyStateGraphTests
    {
        private const float Dt = 1f / 60f;

        private static void Run(EnemyFsm fsm, FakeEnemyContext ctx, float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++) { ctx.Clock += Dt; fsm.Tick(Dt); }
        }

        // ---- Rifleman ----

        [Test]
        public void Rifleman_PlayerFar_AdvancesTowardPlayer()
        {
            var data = ScriptableObject.CreateInstance<RiflemanData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-30f, 0f) };
            var fsm = EnemyStateFactory.CreateRifleman(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, 0.5f);
            Assert.That(ctx.LastMoveSpeed, Is.EqualTo(-data.MoveSpeed).Within(0.001f));
            Assert.That(ctx.Facing, Is.EqualTo(-1));
            Assert.That(ctx.FireTimes, Is.Empty);
        }

        [Test] // AC-10
        public void Rifleman_InRange_FiresOnceAfterTelegraph_ThenCoolsDown()
        {
            var data = ScriptableObject.CreateInstance<RiflemanData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-4f, 0f) };
            var fsm = EnemyStateFactory.CreateRifleman(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, data.Telegraph + 0.3f);
            Assert.That(ctx.FireTimes.Count, Is.EqualTo(1));
            Assert.That(ctx.FireTimes[0], Is.GreaterThanOrEqualTo(data.Telegraph - 0.05f));
            Run(fsm, ctx, data.Cooldown - 0.5f);   // still within cooldown
            Assert.That(ctx.FireTimes.Count, Is.EqualTo(1), "no second shot during cooldown");
            Run(fsm, ctx, 2f);
            Assert.That(ctx.FireTimes.Count, Is.GreaterThanOrEqualTo(2), "fires again after cooldown + telegraph");
        }

        [Test] // AC-10 door entry
        public void Rifleman_DoorSpawn_TelegraphsBeforeActing()
        {
            var data = ScriptableObject.CreateInstance<RiflemanData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-4f, 0f) };
            var fsm = EnemyStateFactory.CreateRifleman(ctx, data, SpawnKind.Door);
            fsm.Begin();
            Assert.That(ctx.FakeView.Telegraph, Is.True);
            Run(fsm, ctx, data.DoorTelegraph - 0.1f);
            Assert.That(ctx.FireTimes, Is.Empty);
            Assert.That(ctx.FakeView.Telegraph, Is.True);
        }

        [Test]
        public void Rifleman_Die_StopsActingAndPlaysDeathOnce()
        {
            var data = ScriptableObject.CreateInstance<RiflemanData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-4f, 0f) };
            var fsm = EnemyStateFactory.CreateRifleman(ctx, data, SpawnKind.OffScreen, new System.Random(1));
            fsm.Begin();
            Run(fsm, ctx, 0.2f);
            fsm.Die();
            Run(fsm, ctx, 6f);
            Assert.That(fsm.IsDead, Is.True);
            Assert.That(ctx.FireTimes, Is.Empty);
            Assert.That(ctx.FakeView.Deaths, Is.EqualTo(1));
            Assert.That(ctx.FakeView.LastDeathVariant, Is.InRange(0, data.DeathVariants - 1));
            Assert.That(ctx.FakeView.Telegraph, Is.False);
        }

        [Test]
        public void Rifleman_PlayerDead_DoesNotAdvance()
        {
            var data = ScriptableObject.CreateInstance<RiflemanData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-30f, 0f), PlayerAlive = false };
            var fsm = EnemyStateFactory.CreateRifleman(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, 1f);
            Assert.That(ctx.LastMoveSpeed, Is.EqualTo(0f));
        }

        // ---- Grenadier ----

        [Test]
        public void Grenadier_PlayerOutsideAggro_StaysIdle()
        {
            var data = ScriptableObject.CreateInstance<GrenadierData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-(data.AggroRange + 5f), 0f) };
            var fsm = EnemyStateFactory.CreateGrenadier(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, 5f);
            Assert.That(ctx.LobTimes, Is.Empty);
            Assert.That(ctx.FakeView.Telegraph, Is.False);
        }

        [Test]
        public void Grenadier_OffScreen_DoesNotThrow()
        {
            var data = ScriptableObject.CreateInstance<GrenadierData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-5f, 0f), OnScreen = false };
            var fsm = EnemyStateFactory.CreateGrenadier(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, 4f);
            Assert.That(ctx.LobTimes, Is.Empty);
        }

        [Test] // AC-10
        public void Grenadier_InRange_ThrowsOnceAfterWindUp()
        {
            var data = ScriptableObject.CreateInstance<GrenadierData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-6f, 0f) };
            var fsm = EnemyStateFactory.CreateGrenadier(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, data.WindUp + 0.3f);
            Assert.That(ctx.LobTimes.Count, Is.EqualTo(1));
            Assert.That(ctx.LobTimes[0], Is.GreaterThanOrEqualTo(data.WindUp - 0.05f));
            Assert.That(ctx.Facing, Is.EqualTo(-1), "faces the player");
        }

        // ---- Gatling cart ----

        [Test] // AC-10
        public void Gatling_NoShotBeforeSpinUp()
        {
            var data = ScriptableObject.CreateInstance<GatlingCartData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-6f, 0f) };
            var fsm = EnemyStateFactory.CreateGatling(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, data.SpinUp - 0.1f);
            Assert.That(ctx.FireTimes, Is.Empty);
            Assert.That(ctx.FakeView.Telegraph, Is.True);
        }

        [Test]
        public void Gatling_Burst_FiresThreeVolleysOfFourShots()
        {
            var data = ScriptableObject.CreateInstance<GatlingCartData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-6f, 0f) };
            var fsm = EnemyStateFactory.CreateGatling(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, data.SpinUp + data.Volleys * data.VolleyDuration + (data.Volleys - 1) * data.VolleyGap + 0.2f);
            int perVolley = Mathf.CeilToInt(data.VolleyDuration * data.ShotsPerSecond);
            Assert.That(ctx.FireTimes.Count, Is.EqualTo(data.Volleys * perVolley));
        }

        [Test]
        public void Gatling_AfterBurst_CoolsThenBurstsAgain()
        {
            var data = ScriptableObject.CreateInstance<GatlingCartData>();
            var ctx = new FakeEnemyContext { PlayerPosition = new Vector2(-6f, 0f) };
            var fsm = EnemyStateFactory.CreateGatling(ctx, data, SpawnKind.OffScreen);
            fsm.Begin();
            Run(fsm, ctx, 12f);
            int perVolley = Mathf.CeilToInt(data.VolleyDuration * data.ShotsPerSecond);
            Assert.That(ctx.FireTimes.Count, Is.GreaterThan(data.Volleys * perVolley), "second burst happened");
        }
    }
}
