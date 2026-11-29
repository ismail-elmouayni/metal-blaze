using System;
using MetalSlugX.Tests.EditMode.Fakes;
using MetalSlugX.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Weapons
{
    public sealed class WeaponInventoryTests
    {
        private static WeaponData Pistol() => MbxData.Weapon("Pistol", true, 0, 0);
        private static WeaponData Hmg() => MbxData.Weapon("HMG", false, 200, 300, 12f);
        private static WeaponData Shotgun() => MbxData.Weapon("Shotgun", false, 30, 50, 2f);

        [Test] // AC-4
        public void Pistol_TryConsume_NeverRunsOut()
        {
            var inv = new WeaponInventory(Pistol());
            for (int i = 0; i < 1000; i++) Assert.That(inv.TryConsume(), Is.True);
            Assert.That(inv.IsInfinite, Is.True);
        }

        [Test]
        public void HeavyMG_200Shots_RevertsToPistol()
        {
            var inv = new WeaponInventory(Pistol());
            int changed = 0; inv.Changed += () => changed++;
            var hmg = Hmg();
            inv.Pickup(hmg, 200);
            Assert.That(inv.Current, Is.SameAs(hmg));
            int before = changed;
            for (int i = 0; i < 200; i++) Assert.That(inv.TryConsume(), Is.True);
            Assert.That(inv.IsInfinite, Is.True, "reverted to pistol");
            Assert.That(changed, Is.GreaterThan(before), "revert raises Changed");
        }

        [Test]
        public void PickupSameWeapon_AddsAmmo_ClampedToCap()
        {
            var inv = new WeaponInventory(Pistol());
            var hmg = Hmg();
            inv.Pickup(hmg, 200); inv.Pickup(hmg, 200);
            Assert.That(inv.Ammo, Is.EqualTo(300));
        }

        [Test]
        public void PickupLowerAmmo_DoesNotReduce()
        {
            var inv = new WeaponInventory(Pistol());
            var hmg = Hmg();
            inv.Pickup(hmg, 200);
            inv.Pickup(hmg, 10);
            Assert.That(inv.Ammo, Is.EqualTo(210));
        }

        [Test]
        public void PickupDifferentWeapon_ReplacesWithAmount()
        {
            var inv = new WeaponInventory(Pistol());
            var sg = Shotgun();
            inv.Pickup(Hmg(), 200); inv.Pickup(sg, 30);
            Assert.That((inv.Current, inv.Ammo), Is.EqualTo((sg, 30)));
        }

        [Test]
        public void PickupPistol_IsIgnored()
        {
            var pistol = Pistol();
            var inv = new WeaponInventory(pistol);
            inv.Pickup(Hmg(), 100);
            inv.Pickup(pistol, 50);
            Assert.That(inv.Ammo, Is.EqualTo(100));
        }

        [Test]
        public void ResetToPistol_RestoresInfiniteAmmo()
        {
            var inv = new WeaponInventory(Pistol());
            inv.Pickup(Hmg(), 100); inv.ResetToPistol();
            Assert.That(inv.IsInfinite, Is.True);
        }
    }

    public sealed class FireCooldownTests
    {
        private static int Simulate(float fps, float rate, float seconds)
        {
            var cd = new FireCooldown(rate);
            float dt = 1f / fps; int shots = 0;
            for (float t = 0; t < seconds - 1e-4f; t += dt) shots += cd.Tick(dt, true, t == 0);
            return shots;
        }

        [Test] // AC-4
        public void Tick_Held1Second_At12PerSecond_Fires12PlusMinus1()
        {
            Assert.That(Simulate(60f, 12f, 1f), Is.InRange(11, 13));
            Assert.That(Simulate(37f, 12f, 1f), Is.InRange(11, 13));
        }

        [Test]
        public void Tick_FirstPress_FiresImmediately()
        {
            var cd = new FireCooldown(4f);
            Assert.That(cd.Tick(0.016f, true, true), Is.EqualTo(1));
        }

        [Test]
        public void Tick_NotHeld_FiresNothing()
        {
            var cd = new FireCooldown(12f);
            Assert.That(cd.Tick(1f, false, false), Is.EqualTo(0));
        }

        [Test]
        public void Tick_LargeDt_ReturnsMultipleShots()
        {
            var cd = new FireCooldown(10f);
            cd.Tick(0.001f, true, true);
            Assert.That(cd.Tick(0.35f, true, false), Is.GreaterThanOrEqualTo(3));
        }
    }

    public sealed class SpreadPatternTests
    {
        [Test] // AC-5
        public void Fan_FivePellets_PlusMinus12Degrees()
        {
            var res = new Vector2[8];
            int n = SpreadPattern.Fill(Vector2.right, 5, 12f, SpreadMode.Fan, new System.Random(1), res);
            Assert.That(n, Is.EqualTo(5));
            float[] expected = { -12, -6, 0, 6, 12 };
            var found = new float[5];
            for (int i = 0; i < 5; i++) found[i] = Mathf.Atan2(res[i].y, res[i].x) * Mathf.Rad2Deg;
            Array.Sort(found);
            for (int i = 0; i < 5; i++) Assert.That(found[i], Is.EqualTo(expected[i]).Within(0.01f));
        }

        [Test]
        public void None_ReturnsBaseDirection()
        {
            var res = new Vector2[4];
            int n = SpreadPattern.Fill(Vector2.up, 1, 5f, SpreadMode.None, new System.Random(1), res);
            Assert.That(n, Is.EqualTo(1));
            Assert.That(res[0].x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(res[0].y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Random_StaysWithinSpread_AndIsSeedDeterministic()
        {
            var a = new Vector2[1]; var b = new Vector2[1];
            for (int i = 0; i < 100; i++)
            {
                SpreadPattern.Fill(Vector2.right, 1, 2f, SpreadMode.Random, new System.Random(i), a);
                SpreadPattern.Fill(Vector2.right, 1, 2f, SpreadMode.Random, new System.Random(i), b);
                Assert.That(a[0], Is.EqualTo(b[0]));
                Assert.That(Mathf.Abs(Mathf.Atan2(a[0].y, a[0].x) * Mathf.Rad2Deg), Is.LessThanOrEqualTo(2.001f));
            }
        }
    }

    public sealed class MeleeDecisionTests
    {
        [Test] // AC-7
        public void ShouldKnife_TargetInRange_True() => Assert.That(MeleeDecision.ShouldKnife(true, false), Is.True);

        [Test]
        public void ShouldKnife_OnCooldown_False() => Assert.That(MeleeDecision.ShouldKnife(true, true), Is.False);

        [Test]
        public void ShouldKnife_NoTarget_False() => Assert.That(MeleeDecision.ShouldKnife(false, false), Is.False);
    }

    public sealed class ProjectileMotionTests
    {
        // gravity 20, 1 bounce, restitution 0.45, fuse 0.6 after bounce, lifetime 3
        private static ProjectileMotion Grenade() =>
            new ProjectileMotion(Vector2.zero, new Vector2(5f, 6f), 20f, 100f, 1, 0.45f, 0.6f, 3f);

        [Test] // AC-6, I-4
        public void Grenade_FirstGroundContactBounces_SecondExplodes()
        {
            var m = Grenade();
            m.Step(0.1f);
            Assert.That(m.OnGroundContact(Vector2.up), Is.False, "first contact bounces");
            Assert.That(m.Bounces, Is.EqualTo(1));
            Assert.That(m.OnGroundContact(Vector2.up), Is.True, "second contact explodes");
        }

        [Test]
        public void Grenade_FuseExpires0_6sAfterBounce()
        {
            var m = Grenade();
            m.Step(0.1f);
            m.OnGroundContact(Vector2.up);
            for (int i = 0; i < 5; i++) m.Step(0.1f);   // 0.5 s
            Assert.That(m.IsExpired, Is.False);
            for (int i = 0; i < 2; i++) m.Step(0.1f);   // 0.7 s
            Assert.That(m.IsExpired, Is.True);
        }

        [Test]
        public void Grenade_SafetyLifetimeExpires()
        {
            var m = Grenade();
            for (int i = 0; i < 31; i++) m.Step(0.1f);
            Assert.That(m.IsExpired, Is.True);
        }

        [Test]
        public void Bullet_ExpiresAfterMaxRange()
        {
            var m = new ProjectileMotion(Vector2.zero, new Vector2(18f, 0f), 0f, 14f, 0, 0f, 0f, 10f);
            for (int i = 0; i < 40; i++) m.Step(0.016f);   // ~11.5 u
            Assert.That(m.IsExpired, Is.False);
            for (int i = 0; i < 20; i++) m.Step(0.016f);   // ~17 u
            Assert.That(m.IsExpired, Is.True);
        }

        [Test]
        public void Bullet_NoGravity_FliesStraight()
        {
            var m = new ProjectileMotion(Vector2.zero, new Vector2(18f, 0f), 0f, 14f, 0, 0f, 0f, 10f);
            var d = m.Step(0.1f);
            Assert.That(d.x, Is.EqualTo(1.8f).Within(0.01f));
            Assert.That(d.y, Is.EqualTo(0f).Within(0.001f));
        }
    }

    public sealed class ProjectileHitRuleTests
    {
        [Test]
        public void Classify_EnemyHurtbox_HitByPlayerShot_Damages()
        {
            var o = ProjectileHitRule.Classify(MetalSlugX.Core.Layers.Enemy, true, MetalSlugX.Core.Team.Enemy, MetalSlugX.Core.Team.Player, false);
            Assert.That(o, Is.EqualTo(ProjectileHitRule.Outcome.Damage));
        }

        [Test]
        public void Classify_SameTeamHurtbox_Ignored()
        {
            var o = ProjectileHitRule.Classify(MetalSlugX.Core.Layers.Player, true, MetalSlugX.Core.Team.Player, MetalSlugX.Core.Team.Player, false);
            Assert.That(o, Is.EqualTo(ProjectileHitRule.Outcome.Ignore));
        }

        [Test]
        public void Classify_Ground_BallisticBounces_BulletStops()
        {
            Assert.That(ProjectileHitRule.Classify(MetalSlugX.Core.Layers.Ground, false, default, MetalSlugX.Core.Team.Player, true), Is.EqualTo(ProjectileHitRule.Outcome.Bounce));
            Assert.That(ProjectileHitRule.Classify(MetalSlugX.Core.Layers.Ground, false, default, MetalSlugX.Core.Team.Player, false), Is.EqualTo(ProjectileHitRule.Outcome.Stop));
        }
    }
}
