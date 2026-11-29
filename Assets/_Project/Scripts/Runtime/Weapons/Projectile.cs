using System;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Pooled sweep-query projectile (no Rigidbody, no collider). Hits are CircleCasts along the step.</summary>
    public sealed class Projectile : PooledObject
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private TrailRenderer trail;

        private readonly Hurtbox[] _hitList = new Hurtbox[6];
        private int _hitCount;
        private ProjectileData _data;
        private ProjectileMotion _motion;
        private Team _team;
        private GameObject _owner;
        private bool _counts;
        private bool _hitCounted;
        private int _pierceLeft;
        private ContactFilter2D _filter;
        private IProjectileFactory _factory;
        private ICameraBounds _bounds;
        private VoidEventChannel _hitChannel;
        private float _spinSpeed;

        public ProjectileData Data => _data;
        public Vector2 Position => _motion != null ? _motion.Position : (Vector2)transform.position;

        public void BindAccuracyChannel(VoidEventChannel hit) => _hitChannel = hit;

        public override void OnSpawned()
        {
            base.OnSpawned();
            _motion = null;
            _hitCount = 0;
            _hitCounted = false;
            if (trail != null) trail.Clear();
        }

        public override void OnDespawned()
        {
            base.OnDespawned();
            _motion = null;
        }

        public void Launch(ProjectileData data, Vector2 origin, Vector2 velocity, Team team, GameObject owner, bool countsForAccuracy)
        {
            _data = data;
            _team = team;
            _owner = owner;
            _counts = countsForAccuracy;
            _hitCount = 0;
            _hitCounted = false;
            _pierceLeft = data.PierceCount;
            _filter = Layers.Filter(data.HitMask, true);
            _motion = new ProjectileMotion(origin, velocity, data.Gravity, data.MaxRange, data.MaxBounces,
                data.Restitution, data.FuseAfterBounce, data.Lifetime);
            _spinSpeed = data.Spin ? 540f : 0f;
            if (_factory == null) ServiceRegistry.TryGet(out _factory);
            if (_bounds == null) ServiceRegistry.TryGet(out _bounds);
            transform.position = origin;
            UpdateRotation(velocity);
            if (trail != null) trail.Clear();
        }

        /// <summary>Called by explosions/direct hits so accuracy counts at most once per projectile.</summary>
        public void CountHit()
        {
            if (!_counts || _hitCounted) return;
            _hitCounted = true;
            if (_hitChannel != null) _hitChannel.Raise();
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || _motion == null) return;
            float dt = Time.fixedDeltaTime;
            Vector2 from = _motion.Position;
            Vector2 disp = _motion.Step(dt);
            float dist = disp.magnitude;
            bool ballistic = _data.Gravity != 0f;
            bool finished = false;

            if (dist > 0.0001f)
            {
                int n = Physics2D.CircleCast(from, _data.Radius, disp / dist, _filter, PhysicsBuffers.Hits, dist);
                for (int i = 0; i < n && !finished; i++)
                {
                    var hit = PhysicsBuffers.Hits[i];
                    var col = hit.collider;
                    if (col == null) continue;
                    bool has = HurtboxRegistry.TryGet(col, out var hb);
                    Team hbTeam = has && hb.Receiver != null ? hb.Receiver.Team : Team.Neutral;
                    var outcome = ProjectileHitRule.Classify(col.gameObject.layer, has, hbTeam, _team, ballistic);
                    switch (outcome)
                    {
                        case ProjectileHitRule.Outcome.Damage:
                            finished = HandleDamage(hb, hit, disp / dist);
                            break;
                        case ProjectileHitRule.Outcome.Bounce:
                            if (_motion.Velocity.y > 0f && hit.normal.y < 0.5f) break; // rising through a platform
                            _motion.SetPosition(hit.centroid);
                            if (_motion.OnGroundContact(hit.normal)) finished = true;
                            else { i = n; }
                            if (finished) Impact(hit.centroid, true);
                            break;
                        case ProjectileHitRule.Outcome.Stop:
                            _motion.SetPosition(hit.centroid);
                            finished = true;
                            Impact(hit.centroid, true);
                            break;
                    }
                }
            }

            if (finished) return;

            transform.position = _motion.Position;
            if (_spinSpeed != 0f) transform.Rotate(0f, 0f, _spinSpeed * dt);
            else UpdateRotation(_motion.Velocity);

            if (_motion.IsExpired)
            {
                Impact(_motion.Position, _data.ExplodeOnTimeout);
                return;
            }
            if (_bounds != null && !_bounds.IsOnScreen(_motion.Position, 1f)) ReturnToPool();
        }

        private bool HandleDamage(Hurtbox hb, RaycastHit2D hit, Vector2 dir)
        {
            for (int k = 0; k < _hitCount; k++) if (_hitList[k] == hb) return false; // already hit this one
            var info = new DamageInfo(_data.Damage, dir, _owner, _team, DamageKind.Bullet);
            var result = hb.Hit(info);
            if (result == DamageResult.Ignored) return false;
            if (_hitCount < _hitList.Length) _hitList[_hitCount++] = hb;
            if (_data.Damage > 0f || result == DamageResult.Interacted) CountHit();

            bool explosive = _data.Explosion != null;
            if (!explosive && _pierceLeft > 0 && result != DamageResult.Interacted)
            {
                _pierceLeft--;
                return false;
            }
            _motion.SetPosition(hit.centroid);
            Impact(hit.centroid, true);
            return true;
        }

        private void Impact(Vector2 point, bool explode)
        {
            if (_factory != null)
            {
                if (explode && _data.Explosion != null)
                    _factory.Explode(_data.Explosion, point, _team, _owner, _counts, this);
                if (_data.ImpactVfx != null) _factory.SpawnVfx(_data.ImpactVfx, point);
            }
            ReturnToPool();
        }

        private void UpdateRotation(Vector2 v)
        {
            if (v.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        }
    }
}
