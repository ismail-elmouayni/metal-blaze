using System;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Player;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Pooled enemy body: Rigidbody2D + Health + view. Implements the context the brain's states use.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class EnemyActor : PooledObject, IEnemyContext
    {
        private const float DespawnBehindCamera = 6f;

        [SerializeField] private AnimatorCharacterView view;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private EnemyKilledEventChannel enemyKilled;
        [SerializeField] private FloatEventChannel hitStop;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField, Min(0f)] private float lobGravity = 20f;

        private Rigidbody2D _rb;
        private IEnemyBrain _brain;
        private IProjectileFactory _factory;
        private ICameraBounds _bounds;
        private PlayerLifecycle _player;
        private float _desiredVx;
        private int _facing = 1;
        private bool _dead;
        private bool _goneRaised;
        private bool _suppressScore;
        private float _corpseTimer;
        private ContactFilter2D _groundFilter;

        public EnemyData Data { get; private set; }
        public Health Health { get; private set; }

        /// <summary>Raised once when the enemy leaves play: at death, or on release if it never died.</summary>
        public event Action<EnemyActor> Despawned;

        public Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;
        public int Facing => _facing;
        public bool IsGrounded { get; private set; } = true;
        public Vector2 PlayerPosition => _player != null ? (Vector2)_player.transform.position : Vector2.zero;
        public bool PlayerAlive => _player != null && _player.IsAlive;
        public ICharacterView View => view;
        public float Gravity => lobGravity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            _brain = GetComponent<IEnemyBrain>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            _groundFilter = Layers.Filter(Layers.GroundMask, false);
            _groundFilter.SetNormalAngle(45f, 135f);
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            Health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            _dead = false;
            _goneRaised = false;
            _suppressScore = false;
            _desiredVx = 0f;
            _facing = 1;
            gameObject.layer = Layers.Enemy;
            if (bodyCollider != null) bodyCollider.enabled = true;
            if (_player == null) ServiceRegistry.TryGet(out _player);
            if (_bounds == null) ServiceRegistry.TryGet(out _bounds);
            if (_factory == null) ServiceRegistry.TryGet(out _factory);
        }

        public override void OnDespawned()
        {
            RaiseGone();
            Despawned = null;
            base.OnDespawned();
        }

        public void Initialize(EnemyData data, SpawnKind kind)
        {
            Data = data;
            Health.Configure(data.MaxHp, Team.Enemy);
            if (view != null)
            {
                view.ResetView();
                if (data.VisualOverride != null) view.ApplyOverride(data.VisualOverride);
                view.SetFacing(_facing);
            }
            _rb.position = transform.position; // pooled spawn moved the transform; autoSyncTransforms is off
            _rb.linearVelocity = Vector2.zero;
            if (UnityRef.IsAlive(_brain)) _brain.Begin(this, data, kind);
        }

        public void Kill(bool awardScore)
        {
            if (_dead || !IsSpawned) return;
            _suppressScore = !awardScore;
            Health.Model.Apply(new DamageInfo(Health.Model.Max + 1f, Vector2.zero, null, Team.Neutral, DamageKind.Pit));
        }

        private void OnDied(DamageInfo info)
        {
            if (_dead) return;
            _dead = true;
            _desiredVx = 0f;
            gameObject.layer = Layers.Body;
            if (UnityRef.IsAlive(_brain)) _brain.OnDeath();
            _corpseTimer = Data != null ? Data.CorpseSeconds : 1.5f;
            if (enemyKilled != null && Data != null)
                enemyKilled.Raise(new EnemyKilledEvent(Data.Score, Position, info.Kind == DamageKind.Melee, !_suppressScore));
            if (Data != null && !_suppressScore)
            {
                if (hitStop != null && Data.HitStopOnKill > 0f) hitStop.Raise(Data.HitStopOnKill);
                if (sfx != null) sfx.Play(Data.DeathCue, Position);
                if (Data.DeathExplosion != null && _factory != null)
                    _factory.Explode(Data.DeathExplosion, Position + Vector2.up * 0.6f, Team.Enemy, gameObject);
            }
            RaiseGone();
        }

        private void RaiseGone()
        {
            if (_goneRaised) return;
            _goneRaised = true;
            Despawned?.Invoke(this);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (_dead)
            {
                _corpseTimer -= Time.deltaTime;
                if (_corpseTimer <= 0f) { ReturnToPool(); return; }
            }
            if (_bounds != null && _bounds.LeftEdge - Position.x > DespawnBehindCamera) ReturnToPool();
        }

        private void FixedUpdate()
        {
            if (!IsSpawned) return;
            IsGrounded = _rb.IsTouching(_groundFilter);
            if (_rb.bodyType == RigidbodyType2D.Kinematic) _rb.linearVelocity = new Vector2(_desiredVx, 0f);
            else _rb.linearVelocity = new Vector2(_desiredVx, _rb.linearVelocity.y);
        }

        public bool IsOnScreen(float margin) => _bounds == null || _bounds.IsOnScreen(Position, margin);

        public void MoveHorizontal(float speed) => _desiredVx = _dead ? 0f : speed;

        public void Face(int sign)
        {
            if (sign == 0 || sign == _facing) return;
            _facing = sign > 0 ? 1 : -1;
            if (view != null) view.SetFacing(_facing);
        }

        public void FireProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 direction)
        {
            if (_factory == null || data == null) return;
            _factory.Fire(data, MuzzleWorld(localMuzzle), direction, Team.Enemy, gameObject, false);
        }

        public void LobProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 velocity)
        {
            if (_factory == null || data == null) return;
            _factory.Lob(data, MuzzleWorld(localMuzzle), velocity, Team.Enemy, gameObject);
        }

        private Vector2 MuzzleWorld(Vector2 local) => Position +
            (Vector2)transform.TransformVector(new Vector3(local.x * _facing, local.y, 0f));
    }
}
