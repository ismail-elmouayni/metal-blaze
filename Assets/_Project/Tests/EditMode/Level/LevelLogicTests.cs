using System.Collections.Generic;
using MetalSlugX.Cameras;
using MetalSlugX.Core;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MetalSlugX.Tests.EditMode.Level
{
    public sealed class RespawnResolverTests
    {
        private static readonly Rect View = new Rect(100f, -0.6f, 20f, 11.25f);   // x 100..120, centre 110

        [Test] // AC-11
        public void Resolve_CheckpointVisible_UsesCheckpointPlusDrop()
        {
            var p = RespawnResolver.Resolve(new Vector2(105f, 0f), View, new List<Vector2>(), 1f, 2f);
            Assert.That(p, Is.EqualTo(new Vector2(105f, 2f)));
        }

        [Test]
        public void Resolve_CheckpointBehindCamera_UsesRightmostMarkerInLeftHalf()
        {
            var markers = new List<Vector2> { new Vector2(102f, 0f), new Vector2(108f, 0f), new Vector2(115f, 0f), new Vector2(50f, 0f) };
            var p = RespawnResolver.Resolve(new Vector2(60f, 0f), View, markers, 1f, 2f);
            Assert.That(p, Is.EqualTo(new Vector2(108f, 2f)));
        }

        [Test]
        public void Resolve_NoMarker_FallsBackWithWarning()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*"));
            var p = RespawnResolver.Resolve(new Vector2(60f, 0f), View, new List<Vector2>(), 1f, 2f);
            Assert.That(p, Is.EqualTo(new Vector2(102f, 2f)), "left + margin + 1, checkpoint y + drop");
        }
    }

    public sealed class CheckpointTrackerTests
    {
        [Test]
        public void Activate_OnlyIncreases()
        {
            var t = new CheckpointTracker();
            Assert.That(t.Activate(2), Is.True);
            Assert.That(t.Activate(1), Is.False);
            Assert.That(t.Current, Is.EqualTo(2));
        }

        [Test]
        public void GetSpawn_ReturnsPointOfCurrentCheckpoint()
        {
            var t = new CheckpointTracker();
            var pts = new List<Vector2> { new Vector2(2, 0), new Vector2(141, 0), new Vector2(216, 0) };
            t.Activate(1);
            Assert.That(t.GetSpawn(pts), Is.EqualTo(new Vector2(141, 0)));
        }
    }

    public sealed class EncounterModelTests
    {
        [Test] // AC-15
        public void LastEnemyGone_RaisesClearedOnce()
        {
            var m = new EncounterModel(1, _ => 2);
            int cleared = 0; m.Cleared += () => cleared++;
            m.Start();
            m.OnSpawned(); m.OnSpawned();
            m.OnEnemyGone();
            Assert.That(cleared, Is.EqualTo(0));
            m.OnEnemyGone();
            Assert.That(cleared, Is.EqualTo(1));
            Assert.That(m.Current, Is.EqualTo(EncounterModel.State.Cleared));
        }

        [Test]
        public void WaveCleared_StartsNextWave()
        {
            var m = new EncounterModel(2, i => 1);
            var started = new List<int>(); m.WaveStarted += started.Add;
            m.Start();
            m.OnSpawned(); m.OnEnemyGone();
            Assert.That(started, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(m.Current, Is.EqualTo(EncounterModel.State.Active));
        }

        [Test]
        public void Restart_GoesBackToWaveZero()
        {
            var m = new EncounterModel(2, i => 1);
            m.Start(); m.OnSpawned(); m.OnEnemyGone();
            m.Restart();
            Assert.That(m.WaveIndex, Is.EqualTo(0));
            Assert.That(m.Alive, Is.EqualTo(0));
        }
    }
}

namespace MetalSlugX.Tests.EditMode.Cameras
{
    public sealed class ForwardCameraModelTests
    {
        private static ForwardCameraModel Make() => new ForwardCameraModel(10f, 0f, 380f, 2f, 6f);

        [Test] // AC-15
        public void Step_TargetMovesLeft_CameraNeverDecreases()
        {
            var m = Make();
            for (int i = 0; i < 120; i++) m.Step(50f, 1, 1f / 60f);
            float x = m.X;
            for (int i = 0; i < 120; i++)
            {
                m.Step(20f, -1, 1f / 60f);
                Assert.That(m.X, Is.GreaterThanOrEqualTo(x));
            }
        }

        [Test]
        public void Step_ClampsToStageBounds()
        {
            var m = Make();
            for (int i = 0; i < 600; i++) m.Step(-100f, -1, 1f / 60f);
            Assert.That(m.X, Is.GreaterThanOrEqualTo(10f));
            for (int i = 0; i < 6000; i++) m.Step(1000f, 1, 1f / 60f);
            Assert.That(m.X, Is.LessThanOrEqualTo(380f));
        }

        [Test]
        public void Lock_ClampsToCenter_UnlockResumes()
        {
            var m = Make();
            m.Lock(100f);
            for (int i = 0; i < 1200; i++) m.Step(200f, 1, 1f / 60f);
            Assert.That(m.X, Is.EqualTo(100f).Within(0.01f));
            Assert.That(m.MaxX, Is.EqualTo(100f).Within(0.01f));
            m.Unlock();
            for (int i = 0; i < 1200; i++) m.Step(200f, 1, 1f / 60f);
            Assert.That(m.X, Is.GreaterThan(100f));
        }

        [Test]
        public void Step_LeadsInFacingDirection()
        {
            var a = Make(); var b = Make();
            for (int i = 0; i < 600; i++) { a.Step(50f, 1, 1f / 60f); b.Step(50f, -1, 1f / 60f); }
            Assert.That(a.X, Is.GreaterThan(b.X));
        }
    }
}

namespace MetalSlugX.Tests.EditMode.Pickups
{
    public sealed class PrisonerModelTests
    {
        private static PrisonerModel Make() => new PrisonerModel(MbxData.Make<PrisonerData>(("points", 500)));

        [Test] // AC-8
        public void TryFree_OnlyOnce()
        {
            var p = Make();
            Assert.That(p.TryFree(), Is.True);
            Assert.That(p.TryFree(), Is.False);
            Assert.That(p.Current, Is.EqualTo(PrisonerModel.State.Freed));
        }

        [Test]
        public void Tick_FreedProgressesToLeavingThenGone()
        {
            var p = Make(); p.TryFree();
            p.Tick(1.1f);
            Assert.That(p.Current, Is.EqualTo(PrisonerModel.State.Leaving));
            for (int i = 0; i < 100 && p.Current != PrisonerModel.State.Gone; i++) p.Tick(0.5f);
            Assert.That(p.Current, Is.EqualTo(PrisonerModel.State.Gone));
        }
    }

    public sealed class PickupApplierTests
    {
        [Test]
        public void Apply_Grenades_RoutesToPlayer()
        {
            var rx = new FakePickupReceiver(); var s = new FakeSession();
            PickupApplier.Apply(MbxData.Make<PickupData>(("kind", (int)PickupKind.Grenades), ("amount", 10)), rx, s);
            Assert.That(rx.Grenades, Is.EqualTo(10));
        }

        [Test]
        public void Apply_Score_RoutesToSession()
        {
            var rx = new FakePickupReceiver(); var s = new FakeSession();
            PickupApplier.Apply(MbxData.Make<PickupData>(("kind", (int)PickupKind.Score), ("points", 1000)), rx, s);
            Assert.That(s.Score, Is.EqualTo(1000));
        }

        [Test]
        public void Apply_ExtraLife_AddsLife()
        {
            var rx = new FakePickupReceiver(); var s = new FakeSession();
            PickupApplier.Apply(MbxData.Make<PickupData>(("kind", (int)PickupKind.ExtraLife)), rx, s);
            Assert.That(s.Lives, Is.EqualTo(4));
        }

        [Test]
        public void Apply_Weapon_RoutesWeaponAndAmmo()
        {
            var rx = new FakePickupReceiver(); var s = new FakeSession();
            var w = MbxData.Weapon("HMG", false, 200, 300);
            PickupApplier.Apply(MbxData.Make<PickupData>(("kind", (int)PickupKind.Weapon), ("weapon", w), ("amount", 200)), rx, s);
            Assert.That((rx.Weapon, rx.WeaponAmmo), Is.EqualTo((w, 200)));
        }
    }
}
