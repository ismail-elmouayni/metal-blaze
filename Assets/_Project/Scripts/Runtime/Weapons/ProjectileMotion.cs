using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Integrates one projectile (straight or ballistic with one bounce). Pure C#.</summary>
    public sealed class ProjectileMotion
    {
        private readonly float _gravity, _maxRange, _restitution, _fuseAfterBounce, _lifetime;
        private readonly int _maxBounces;
        private float _age;
        private bool _fuseActive;
        private float _fuseRemaining;

        public ProjectileMotion(Vector2 position, Vector2 velocity, float gravity, float maxRange, int maxBounces,
            float restitution, float fuseAfterBounce, float lifetime)
        {
            Position = position;
            Velocity = velocity;
            _gravity = gravity;
            _maxRange = maxRange;
            _maxBounces = maxBounces;
            _restitution = restitution;
            _fuseAfterBounce = fuseAfterBounce;
            _lifetime = lifetime;
        }

        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float Travelled { get; private set; }
        public int Bounces { get; private set; }

        public bool IsExpired =>
            (_maxRange > 0f && Travelled >= _maxRange) ||
            (_lifetime > 0f && _age >= _lifetime) ||
            (_fuseActive && _fuseRemaining <= 0.0001f);

        public void SetPosition(Vector2 p) => Position = p;

        public Vector2 Step(float dt)
        {
            _age += dt;
            if (_fuseActive) _fuseRemaining -= dt;
            if (_gravity != 0f) Velocity = new Vector2(Velocity.x, Velocity.y - _gravity * dt);
            var disp = Velocity * dt;
            Position += disp;
            Travelled += disp.magnitude;
            return disp;
        }

        /// <summary>True: explode/despawn now. False: bounced.</summary>
        public bool OnGroundContact(Vector2 normal)
        {
            if (Bounces >= _maxBounces) return true;
            Bounces++;
            Velocity = Vector2.Reflect(Velocity, normal) * _restitution;
            _fuseActive = true;
            _fuseRemaining = _fuseAfterBounce;
            return false;
        }
    }
}
