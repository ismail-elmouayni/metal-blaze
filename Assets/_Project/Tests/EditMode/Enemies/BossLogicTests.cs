using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Enemies
{
    internal static class BossTestData
    {
        // Spec 4.3 BossPhaseData table: attackInterval, chargeSpeed, telegraph, shellMarkerLead, weakSpotMultiplier, recoverTime
        private static readonly float[][] Phases =
        {
            new[] { 3.5f, 8f, 1.0f, 0.8f, 1.0f, 0.8f },
            new[] { 2.8f, 9f, 0.8f, 0.8f, 1.0f, 0.6f },
            new[] { 2.0f, 10f, 0.6f, 0.6f, 1.5f, 0.4f },
        };
        private static readonly string[] Fields = { "attackInterval", "chargeSpeed", "telegraph", "shellMarkerLead", "weakSpotMultiplier", "recoverTime" };

        public static BossData Make()
        {
            var data = MbxData.Make<BossData>(("maxHp", 240f), ("summonInterval", 15f), ("summonCount", 2), ("panicAt", 0.10f));
            var so = new SerializedObject(data);
            var arr = so.FindProperty("phases");
            Assert.That(arr, Is.Not.Null, "BossData has no serialized 'phases' array (spec/code name mismatch)");
            arr.arraySize = 3;
            for (int p = 0; p < 3; p++)
                for (int f = 0; f < Fields.Length; f++)
                {
                    var prop = arr.GetArrayElementAtIndex(p).FindPropertyRelative(Fields[f]);
                    Assert.That(prop, Is.Not.Null, "BossPhaseData." + Fields[f]);
                    prop.floatValue = Phases[p][f];
                }
            so.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }
    }

    public sealed class BossModelTests
    {
        private static BossModel Make() => new BossModel(BossTestData.Make(), new System.Random(7));

        [Test] // AC-16
        public void Phase_ChangesAt60And30Percent()
        {
            var m = Make();
            int changes = 0; m.PhaseChanged += _ => changes++;
            m.OnHealthChanged(1f);   Assert.That(m.Phase, Is.EqualTo(1));
            m.OnHealthChanged(0.61f); Assert.That(m.Phase, Is.EqualTo(1));
            m.OnHealthChanged(0.59f); Assert.That(m.Phase, Is.EqualTo(2));
            m.OnHealthChanged(0.31f); Assert.That(m.Phase, Is.EqualTo(2));
            m.OnHealthChanged(0.29f); Assert.That(m.Phase, Is.EqualTo(3));
            m.OnHealthChanged(0.28f);
            Assert.That(changes, Is.EqualTo(2), "PhaseChanged once per threshold");
        }

        [Test]
        public void Panic_AtTenPercentOrLess()
        {
            var m = Make();
            m.OnHealthChanged(0.2f); Assert.That(m.IsPanicking, Is.False);
            m.OnHealthChanged(0.1f); Assert.That(m.IsPanicking, Is.True);
        }

        [Test]
        public void WeakSpotMultiplier_Phase3Is1_5()
        {
            var m = Make();
            Assert.That(m.WeakSpotMultiplier, Is.EqualTo(1.0f));
            m.OnHealthChanged(0.2f);
            Assert.That(m.WeakSpotMultiplier, Is.EqualTo(1.5f));
        }

        [Test]
        public void NextAttack_Sequences()
        {
            var m = Make();
            // Phase 1: Charge, Shells alternate
            Assert.That(new[] { m.NextAttack(), m.NextAttack(), m.NextAttack(), m.NextAttack() },
                Is.EqualTo(new[] { BossAttack.Charge, BossAttack.Shells, BossAttack.Charge, BossAttack.Shells }));

            // Phase 2: Charge, Shells, Spray cycle
            var m2 = Make(); m2.OnHealthChanged(0.5f);
            var seq = new[] { m2.NextAttack(), m2.NextAttack(), m2.NextAttack() };
            Assert.That(seq, Is.EquivalentTo(new[] { BossAttack.Charge, BossAttack.Shells, BossAttack.Spray }));
            Assert.That(m2.NextAttack(), Is.EqualTo(seq[0]), "cycle repeats");
        }

        [Test]
        public void TickSummon_OnlyFromPhase2_EveryInterval()
        {
            var m = Make();
            Assert.That(m.TickSummon(20f), Is.False, "phase 1 never summons");
            m.OnHealthChanged(0.5f);
            bool fired = false;
            for (int i = 0; i < 160; i++) fired |= m.TickSummon(0.1f);   // 16 s
            Assert.That(fired, Is.True);
        }
    }

    public sealed class BossStateTests
    {
        private sealed class MarkAttack : IState
        {
            private readonly FakeBossContext _ctx;
            public float StartedAt = -1f;
            public MarkAttack(FakeBossContext ctx) { _ctx = ctx; }
            public void Enter() { StartedAt = _ctx.Clock; }
            public void Tick(float dt) { }
            public void FixedTick(float dt) { }
            public void Exit() { }
        }

        [TestCase(1.0f)]
        [TestCase(0.8f)]
        [TestCase(0.6f)]
        public void EveryAttack_TelegraphAtLeast0_6s(float phaseTelegraph)
        {
            // Boss attacks are gated by EnemyTelegraphState(ctx, PhaseData.telegraph, next); all phases must be >= 0.6 s.
            Assert.That(phaseTelegraph, Is.GreaterThanOrEqualTo(0.6f));
            var ctx = new FakeBossContext(); var sm = new StateMachine(); MarkAttack mark = null;
            sm.ChangeState(new EnemyTelegraphState(ctx, phaseTelegraph, () => mark = new MarkAttack(ctx)));
            float t = 0f;
            while (mark == null && t < 3f) { ctx.Clock = t; sm.Tick(1f / 60f); t += 1f / 60f; }
            Assert.That(mark, Is.Not.Null);
            Assert.That(ctx.Clock, Is.GreaterThanOrEqualTo(phaseTelegraph - 0.03f));
        }

        [Test]
        public void PhaseData_AllPhases_TelegraphAtLeast0_6s()
        {
            var data = BossTestData.Make();
            var m = new BossModel(data, new System.Random(1));
            foreach (var hp in new[] { 1f, 0.5f, 0.2f })
            {
                m.OnHealthChanged(hp);
                Assert.That(m.PhaseData.telegraph, Is.GreaterThanOrEqualTo(0.6f), "phase " + m.Phase);
            }
        }
    }
}
