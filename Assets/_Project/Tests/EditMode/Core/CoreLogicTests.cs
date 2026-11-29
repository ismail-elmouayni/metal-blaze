using MetalSlugX.Core;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Core
{
    public sealed class HealthModelTests
    {
        private static DamageInfo Hit(Team from, DamageKind kind = DamageKind.Bullet, float amount = 1f) =>
            new DamageInfo(amount, Vector2.right, null, from, kind);

        [Test] // AC-2
        public void Apply_OneDamageToPlayer_Kills()
        {
            var h = new HealthModel(1f, Team.Player);
            Assert.That(h.Apply(Hit(Team.Enemy)), Is.EqualTo(DamageResult.Killed));
            Assert.That(h.IsAlive, Is.False);
        }

        [Test]
        public void Apply_WhileInvulnerable_Ignored()
        {
            var h = new HealthModel(1f, Team.Player);
            h.SetInvulnerable(2.5f);
            Assert.That(h.Apply(Hit(Team.Enemy)), Is.EqualTo(DamageResult.Ignored));
            Assert.That(h.IsAlive, Is.True);
        }

        [Test]
        public void Apply_Pit_IgnoresInvulnerability()
        {
            var h = new HealthModel(1f, Team.Player);
            h.SetInvulnerable(2.5f);
            Assert.That(h.Apply(Hit(Team.Neutral, DamageKind.Pit)), Is.EqualTo(DamageResult.Killed));
        }

        [Test]
        public void Apply_SameTeam_Ignored()
        {
            var h = new HealthModel(3f, Team.Enemy);
            Assert.That(h.Apply(Hit(Team.Enemy)), Is.EqualTo(DamageResult.Ignored));
        }

        [Test]
        public void Apply_NeutralTarget_AcceptsBothTeams()
        {
            var h = new HealthModel(3f, Team.Neutral);
            Assert.That(h.Apply(Hit(Team.Player)), Is.EqualTo(DamageResult.Damaged));
            Assert.That(h.Apply(Hit(Team.Enemy)), Is.EqualTo(DamageResult.Damaged));
        }

        [Test]
        public void Apply_PartialDamage_ReturnsDamaged_AndRaisesDamagedOnly()
        {
            var h = new HealthModel(3f, Team.Enemy);
            int damaged = 0, died = 0;
            h.Damaged += _ => damaged++; h.Died += _ => died++;
            Assert.That(h.Apply(Hit(Team.Player)), Is.EqualTo(DamageResult.Damaged));
            Assert.That(h.Current, Is.EqualTo(2f).Within(0.001f));
            Assert.That((damaged, died), Is.EqualTo((1, 0)));
        }

        [Test]
        public void Apply_WhenAlreadyDead_Ignored_AndDiedRaisedOnce()
        {
            var h = new HealthModel(1f, Team.Enemy);
            int died = 0; h.Died += _ => died++;
            h.Apply(Hit(Team.Player));
            Assert.That(h.Apply(Hit(Team.Player)), Is.EqualTo(DamageResult.Ignored));
            Assert.That(died, Is.EqualTo(1));
        }

        [Test]
        public void Tick_CountsInvulnerabilityDown()
        {
            var h = new HealthModel(1f, Team.Player);
            h.SetInvulnerable(2.5f);
            h.Tick(2.4f);
            Assert.That(h.IsInvulnerable, Is.True);   // AC-11: bullet at 2.4 s ignored
            h.Tick(0.2f);
            Assert.That(h.IsInvulnerable, Is.False);  // at 2.6 s kills
            Assert.That(h.Apply(Hit(Team.Enemy)), Is.EqualTo(DamageResult.Killed));
        }

        [Test]
        public void SetInvulnerable_KeepsLongerRemaining()
        {
            var h = new HealthModel(1f, Team.Player);
            h.SetInvulnerable(2f); h.SetInvulnerable(0.5f); h.Tick(1f);
            Assert.That(h.IsInvulnerable, Is.True);
        }

        [Test]
        public void Reset_RestoresHealthAndClearsInvulnerability()
        {
            var h = new HealthModel(2f, Team.Player);
            h.Apply(Hit(Team.Enemy)); h.SetInvulnerable(5f);
            h.Reset();
            Assert.That((h.Current, h.IsInvulnerable, h.IsAlive), Is.EqualTo((2f, false, true)));
        }
    }

    public sealed class CountdownTests
    {
        [Test]
        public void Tick_ReturnsTrueOnlyOnTheTickItReachesZero()
        {
            var c = new Countdown(); c.Start(1f);
            Assert.That(c.Tick(0.5f), Is.False);
            Assert.That(c.Tick(0.6f), Is.True);
            Assert.That(c.Tick(0.1f), Is.False);
            Assert.That(c.IsRunning, Is.False);
        }
    }

    public sealed class TimeScaleModelTests
    {
        [Test] // AC-20
        public void Paused_Zero_HitStopIgnored()
        {
            var m = new TimeScaleModel();
            m.SetPaused(true);
            m.HitStop(0.1f);
            Assert.That(m.TimeScale, Is.EqualTo(0f));
            m.SetPaused(false);
            Assert.That(m.TimeScale, Is.EqualTo(1f), "pausing clears pending hit-stop");
        }

        [Test]
        public void HitStop_FreezesThenRecovers()
        {
            var m = new TimeScaleModel();
            m.HitStop(0.04f);
            Assert.That(m.TimeScale, Is.EqualTo(0f));
            m.Tick(0.05f);
            Assert.That(m.TimeScale, Is.EqualTo(1f));
        }
    }

    public sealed class VolumeModelTests
    {
        [Test] // AC-20
        public void SetPercent_Duck_Effective()
        {
            var v = new MetalSlugX.Audio.VolumeModel();
            v.SetPercent(MetalSlugX.Audio.AudioCategory.Music, 50);
            Assert.That(v.GetPercent(MetalSlugX.Audio.AudioCategory.Music), Is.EqualTo(50));
            v.Master = 1f; v.Duck = 1f;
            float full = v.EffectiveMusic(1f);
            v.Duck = 0.3f;
            Assert.That(v.EffectiveMusic(1f), Is.EqualTo(full * 0.3f).Within(0.001f));
        }
    }
}
