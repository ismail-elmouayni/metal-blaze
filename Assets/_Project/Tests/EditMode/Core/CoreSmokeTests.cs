using MetalSlugX.Core;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Core
{
    public sealed class CoreSmokeTests
    {
        private sealed class CountingState : IState
        {
            public int Entered, Exited, Ticks;
            public void Enter() => Entered++;
            public void Tick(float dt) => Ticks++;
            public void FixedTick(float dt) { }
            public void Exit() => Exited++;
        }

        private sealed class FakeService { }

        [Test]
        public void StateMachine_ChangeState_CallsExitThenEnter_AndResetsTimeInState()
        {
            var sm = new StateMachine();
            var a = new CountingState();
            var b = new CountingState();

            sm.ChangeState(a);
            sm.Tick(0.5f);
            sm.ChangeState(b);

            Assert.That(a.Entered, Is.EqualTo(1));
            Assert.That(a.Exited, Is.EqualTo(1));
            Assert.That(b.Entered, Is.EqualTo(1));
            Assert.That(sm.Current, Is.SameAs(b));
            Assert.That(sm.TimeInState, Is.EqualTo(0f));
        }

        [Test]
        public void ServiceRegistry_RegisterGetUnregister_RoundTrips()
        {
            ServiceRegistry.Clear();
            var service = new FakeService();
            ServiceRegistry.Register(service);

            Assert.That(ServiceRegistry.TryGet<FakeService>(out var got), Is.True);
            Assert.That(got, Is.SameAs(service));

            ServiceRegistry.Unregister(service);
            Assert.That(ServiceRegistry.TryGet<FakeService>(out _), Is.False);
        }

        [Test]
        public void DamageInfo_PitIgnoresInvulnerability_WithAmountKeepsOtherFields()
        {
            var pit = new DamageInfo(1f, Vector2.down, null, Team.Neutral, DamageKind.Pit);
            var scaled = pit.WithAmount(1.5f);

            Assert.That(pit.IgnoresInvulnerability, Is.True);
            Assert.That(scaled.Amount, Is.EqualTo(1.5f));
            Assert.That(scaled.Kind, Is.EqualTo(DamageKind.Pit));
        }
    }
}
