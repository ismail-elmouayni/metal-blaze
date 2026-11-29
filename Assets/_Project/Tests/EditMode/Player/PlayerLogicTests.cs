using MetalSlugX.Player;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Player
{
    public sealed class PlatformerMotorModelTests
    {
        private const float Dt = 1f / 60f;
        private const float G = 35f;

        private static PlatformerMotorModel Make() => new PlatformerMotorModel(MbxData.Player());
        private static MotorInput In(float x = 0, bool crouch = false, bool jp = false, bool jh = false, bool grounded = true) =>
            new MotorInput(x, crouch, jp, jh, grounded);

        [Test] // AC-1
        public void Step_MoveRight_VelocityIsRunSpeed()
        {
            var m = Make();
            var o = m.Step(In(x: 1f), Vector2.zero, Dt);
            Assert.That(o.Velocity.x, Is.EqualTo(5.0f).Within(0.1f));
            Assert.That(o.Facing, Is.EqualTo(1));
        }

        [Test]
        public void Step_MoveLeft_FacesLeft()
        {
            var o = Make().Step(In(x: -1f), Vector2.zero, Dt);
            Assert.That((o.Velocity.x, o.Facing), Is.EqualTo((-5f, -1)).Using(new TupleTolerance()));
        }

        // Integrates the motor with the gravity Rigidbody2D would apply; returns the apex height.
        private static float SimulateJump(PlatformerMotorModel m, int heldSteps, int totalSteps)
        {
            float y = 0f, vy = 0f, apex = 0f;
            bool grounded = true;
            for (int i = 0; i < totalSteps; i++)
            {
                bool pressed = i == 0;
                bool held = i < heldSteps;
                var o = m.Step(In(jp: pressed, jh: held, grounded: grounded), new Vector2(0, vy), Dt);
                vy = o.Velocity.y;
                if (i > 0 || o.Jumped) grounded = false;
                vy -= G * Dt; y += vy * Dt;
                apex = Mathf.Max(apex, y);
                if (y < 0f && i > 2) break;
            }
            return apex;
        }

        [Test] // AC-1
        public void Jump_HeldToApex_ApexIs2Point8()
        {
            Assert.That(SimulateJump(Make(), 10000, 240), Is.EqualTo(2.8f).Within(0.2f));
        }

        [Test] // AC-1
        public void Jump_ReleasedEarly_ApexBelow2()
        {
            Assert.That(SimulateJump(Make(), 6, 240), Is.LessThan(2.0f));
        }

        [Test]
        public void Jump_FromGround_ReportsJumped()
        {
            var o = Make().Step(In(jp: true, jh: true), Vector2.zero, Dt);
            Assert.That(o.Jumped, Is.True);
            Assert.That(o.Velocity.y, Is.EqualTo(14f).Within(0.01f));
        }

        [Test] // AC-1
        public void CoyoteAndBuffer_AllowJumpWithinWindows()
        {
            // coyote: leave ground, press 0.09 s later (allowed) vs 0.12 s later (not)
            Assert.That(JumpAfterLeavingGround(9), Is.True, "jump 0.09 s after leaving ground");
            Assert.That(JumpAfterLeavingGround(12), Is.False, "jump 0.12 s after leaving ground");

            // buffer: press 0.1 s before landing -> jumps on the landing step
            var m = Make();
            m.Step(In(grounded: true), Vector2.zero, 0.01f);
            for (int i = 0; i < 3; i++) m.Step(In(grounded: false), new Vector2(0, -5), 0.01f);   // fully past coyote? no: 0.03 s
            // use a fresh model in the air long enough to have no coyote
            m = Make();
            for (int i = 0; i < 30; i++) m.Step(In(grounded: false), new Vector2(0, -5), 0.01f);   // 0.30 s airborne
            m.Step(In(jp: true, jh: true, grounded: false), new Vector2(0, -5), 0.01f);            // early press
            for (int i = 0; i < 9; i++) m.Step(In(jh: true, grounded: false), new Vector2(0, -5), 0.01f);  // 0.09 s later
            var landed = m.Step(In(jh: true, grounded: true), new Vector2(0, -5), 0.01f);          // lands at ~0.10 s
            Assert.That(landed.Jumped, Is.True, "buffered press must jump on landing");
        }

        private static bool JumpAfterLeavingGround(int airborneSteps)
        {
            var m = Make();
            m.Step(In(grounded: true), Vector2.zero, 0.01f);
            for (int i = 0; i < airborneSteps - 1; i++) m.Step(In(grounded: false), new Vector2(0, -1), 0.01f);
            return m.Step(In(jp: true, jh: true, grounded: false), new Vector2(0, -1), 0.01f).Jumped;
        }

        [Test]
        public void Crouch_Grounded_StopsHorizontalMovement()
        {
            var o = Make().Step(In(x: 1f, crouch: true), Vector2.zero, Dt);
            Assert.That(o.Crouching, Is.True);
            Assert.That(o.Velocity.x, Is.EqualTo(0f));
        }

        [Test]
        public void Crouch_Airborne_IsNotCrouching()
        {
            var o = Make().Step(In(crouch: true, grounded: false), new Vector2(0, 3), Dt);
            Assert.That(o.Crouching, Is.False);
        }

        [Test]
        public void Step_FallSpeedIsClamped()
        {
            var o = Make().Step(In(grounded: false), new Vector2(0, -100), Dt);
            Assert.That(o.Velocity.y, Is.GreaterThanOrEqualTo(-20f));
        }

        private sealed class TupleTolerance : System.Collections.IComparer
        {
            public int Compare(object a, object b)
            {
                var (ax, ai) = ((float, int))a; var (bx, bi) = ((float, int))b;
                return Mathf.Abs(ax - bx) < 0.1f && ai == bi ? 0 : 1;
            }
        }
    }

    public sealed class AimResolverTests
    {
        [Test] // AC-3
        public void Resolve_Up() => Assert.That(AimResolver.Resolve(new Vector2(0, 1), true, false), Is.EqualTo(AimDirection.Up));

        [Test]
        public void Resolve_Forward() => Assert.That(AimResolver.Resolve(new Vector2(1, 0), true, false), Is.EqualTo(AimDirection.Forward));

        [Test]
        public void Resolve_DownOnlyAirborne() => Assert.That(AimResolver.Resolve(new Vector2(0, -1), false, false), Is.EqualTo(AimDirection.Down));

        [Test]
        public void Resolve_GroundedDown_IsCrouchForward_NotDown() =>
            Assert.That(AimResolver.Resolve(new Vector2(0, -1), true, true), Is.EqualTo(AimDirection.CrouchForward));

        [Test]
        public void ToVector_MapsDirections()
        {
            Assert.That(AimResolver.ToVector(AimDirection.Up, -1), Is.EqualTo(Vector2.up));
            Assert.That(AimResolver.ToVector(AimDirection.Down, 1), Is.EqualTo(Vector2.down));
            Assert.That(AimResolver.ToVector(AimDirection.Forward, -1), Is.EqualTo(Vector2.left));
            Assert.That(AimResolver.ToVector(AimDirection.CrouchForward, 1), Is.EqualTo(Vector2.right));
        }
    }

    public sealed class PlayerLoadoutTests
    {
        private static PlayerLoadout Make() => new PlayerLoadout(MbxData.Weapon("Pistol", true, 0, 0), MbxData.Grenade());

        [Test] // AC-6
        public void Grenades_StartAt10_DecrementPerThrow_CapAt20()
        {
            var l = Make();
            Assert.That(l.Grenades, Is.EqualTo(10));
            Assert.That(l.TryUseGrenade(), Is.True);
            Assert.That(l.Grenades, Is.EqualTo(9));
            l.AddGrenades(15);
            Assert.That(l.Grenades, Is.EqualTo(20));
        }

        [Test]
        public void TryUseGrenade_AtZero_ReturnsFalse()
        {
            var l = Make();
            for (int i = 0; i < 10; i++) l.TryUseGrenade();
            Assert.That(l.TryUseGrenade(), Is.False);
            Assert.That(l.Grenades, Is.EqualTo(0));
        }

        [Test] // AC-11, I-11
        public void ResetForRespawn_PistolAnd10Grenades()
        {
            var l = Make();
            l.Weapons.Pickup(MbxData.Weapon("HMG", false, 200, 300), 200);
            l.AddGrenades(10);
            l.ResetForRespawn();
            Assert.That(l.Weapons.IsInfinite, Is.True);
            Assert.That(l.Grenades, Is.EqualTo(10), "I-11: set, not max(10, current)");
            l.TryUseGrenade(); l.ResetForRespawn();
            Assert.That(l.Grenades, Is.EqualTo(10));
        }
    }
}
