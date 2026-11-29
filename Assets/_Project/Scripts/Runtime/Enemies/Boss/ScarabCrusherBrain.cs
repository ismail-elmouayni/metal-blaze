using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Player;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Boss "Scarab Crusher": implements the boss context, owns the FSM, model and the death sequence.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class ScarabCrusherBrain : MonoBehaviour, IBossContext
    {
        [SerializeField] private BossData data;
        [SerializeField] private AnimatorCharacterView view;
        [SerializeField] private Hurtbox bodyHurtbox, weakSpotHurtbox;
        [SerializeField] private Vector2 contactBoxSize = new Vector2(3f, 2f);
        [SerializeField] private Vector2 contactBoxOffset = new Vector2(0f, 1.2f);
        [SerializeField] private PooledObject shellMarkerPrefab;
        [SerializeField] private Transform kraneEjectPivot;
        [SerializeField] private Transform fountainAnchor;
        [SerializeField] private VoidEventChannel bossDefeated;
        [SerializeField] private FloatEventChannel bossHealthChanged;
        [SerializeField] private ScoreAwardEventChannel scoreAward;
        [SerializeField] private CameraShakeEventChannel shakeChannel;
        [SerializeField] private FloatEventChannel hitStop;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private MusicEventChannel music;
        [SerializeField] private AudioCue bossMusic;
        [SerializeField] private string introBanner = "WARNING";

        private const float EjectSeconds = 1f;

        private Rigidbody2D _rb;
        private Health _health;
        private BossModel _model;
        private BossFsm _fsm;
        private BossArenaInfo _arena;
        private IProjectileFactory _factory;
        private IPoolService _pool;
        private IEnemySpawner _spawner;
        private PlayerLifecycle _player;
        private bool _active;
        private bool _contactOn;
        private float _desiredVx;
        private int _facing = -1;
        private int _summonCursor;
        private float _ejectTimer = -1f;
        private Vector3 _ejectStart;
        private readonly System.Random _rng = new System.Random();
        private readonly Collider2D[] _contactHits = new Collider2D[8];

        // ---- IEnemyContext --------------------------------------------------------------------------------
        public Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;
        public int Facing => _facing;
        public bool IsGrounded => true;
        public Vector2 PlayerPosition => _player != null ? (Vector2)_player.transform.position : Vector2.zero;
        public bool PlayerAlive => _player != null && _player.IsAlive;
        public ICharacterView View => view;
        public float Gravity => 20f;
        public float ArenaMinX => _arena.MinX;
        public float ArenaMaxX => _arena.MaxX;

        public bool IsOnScreen(float margin) => true;

        public void MoveHorizontal(float speed) => _desiredVx = speed;

        public void Face(int sign)
        {
            if (sign == 0 || sign == _facing) return;
            _facing = sign > 0 ? 1 : -1;
            if (view != null) view.SetFacing(_facing);
        }

        public void FireProjectile(ProjectileData d, Vector2 localMuzzle, Vector2 direction)
        {
            if (_factory == null || d == null) return;
            _factory.Fire(d, MuzzleWorld(localMuzzle), direction, Team.Enemy, gameObject, false);
        }

        public void LobProjectile(ProjectileData d, Vector2 localMuzzle, Vector2 velocity)
        {
            if (_factory == null || d == null) return;
            _factory.Lob(d, MuzzleWorld(localMuzzle), velocity, Team.Enemy, gameObject);
        }

        private Vector2 MuzzleWorld(Vector2 local) => Position + new Vector2(local.x * _facing, local.y);

        // ---- IBossContext ---------------------------------------------------------------------------------
        public void SetContactDamage(bool on) => _contactOn = on;

        public void SetWeakSpotActive(bool active, float multiplier)
        {
            if (weakSpotHurtbox == null) return;
            weakSpotHurtbox.gameObject.SetActive(active);
            weakSpotHurtbox.SetMultiplier(multiplier);
        }

        public void ShowShellMarker(Vector2 groundPoint, float seconds)
        {
            if (_pool == null || shellMarkerPrefab == null) return;
            var marker = _pool.Spawn(shellMarkerPrefab, groundPoint, Quaternion.identity);
            if (marker is TimedVfx timed) timed.Play(seconds);
        }

        public void SummonRiflemen(int count)
        {
            if (_spawner == null || data.SummonEnemy == null || _arena.SummonPoints == null || _arena.SummonPoints.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                var point = _arena.SummonPoints[_summonCursor++ % _arena.SummonPoints.Length];
                _spawner.Request(new EnemySpawnRequest(data.SummonEnemy, point, i * 0.4f, null));
            }
        }

        public void SetInvulnerable(bool on)
        {
            if (on) _health.Model.SetInvulnerable(1e6f);
            else _health.Model.ClearInvulnerable();
        }

        // ---- lifecycle ------------------------------------------------------------------------------------
        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            if (data == null) { Debug.LogError("ScarabCrusherBrain: BossData missing.", this); enabled = false; return; }
            _health.Configure(data.MaxHp, Team.Enemy);
            if (weakSpotHurtbox != null) weakSpotHurtbox.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_health == null) return;
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (_health == null) return;
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _factory);
            ServiceRegistry.TryGet(out _pool);
            ServiceRegistry.TryGet(out _spawner);
            ServiceRegistry.TryGet(out _player);
            if (view != null && data.VisualOverride != null) view.ApplyOverride(data.VisualOverride);
        }

        /// <summary>Starts the fight (called by the boss EncounterZone when the arena locks).</summary>
        public void Begin(BossArenaInfo arena)
        {
            _arena = arena;
            _model = new BossModel(data, _rng);
            _fsm = BossFsm.Create(this, _model, data, OnChainExplosion, OnDeathSequenceFinished);
            _active = true;
            _health.Model.Reset(data.MaxHp);
            if (ServiceRegistry.TryGet<IBannerService>(out var banner)) banner.Show(introBanner, 2f);
            if (music != null && bossMusic != null) music.Raise(bossMusic);
            transform.position = new Vector3(arena.MaxX - 1f, transform.position.y, transform.position.z);
            _rb.position = transform.position; // autoSyncTransforms is off
            if (bossHealthChanged != null) bossHealthChanged.Raise(1f);
            _fsm.Begin();
        }

        private void OnDamaged(DamageInfo info)
        {
            if (_model == null) return;
            float n = _health.Model.Normalized;
            _model.OnHealthChanged(n);
            if (view != null) view.SetPanic(_model.IsPanicking);
            if (bossHealthChanged != null) bossHealthChanged.Raise(n);
        }

        private void OnDied(DamageInfo info)
        {
            if (_fsm == null) return;
            _contactOn = false;
            if (shakeChannel != null) shakeChannel.Raise(new ShakeRequest(data.DeathShake.x, data.DeathShake.y));
            _fsm.Die();
        }

        private void OnChainExplosion()
        {
            if (_factory == null || data.ChainExplosion == null) return;
            var offset = new Vector2((float)(_rng.NextDouble() * 2.0 - 1.0) * 1.8f, (float)_rng.NextDouble() * 2.5f);
            _factory.Explode(data.ChainExplosion, Position + offset, Team.Enemy, gameObject);
        }

        private void OnDeathSequenceFinished()
        {
            if (kraneEjectPivot != null && fountainAnchor != null)
            {
                _ejectStart = kraneEjectPivot.position;
                _ejectTimer = 0f;
            }
            else FinishDefeat();
        }

        private void FinishDefeat()
        {
            _active = false;
            if (scoreAward != null) scoreAward.Raise(new ScoreAward(data.Score, Position));
            if (bossDefeated != null) bossDefeated.Raise();
        }

        private void Update()
        {
            if (_ejectTimer >= 0f)
            {
                _ejectTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_ejectTimer / EjectSeconds);
                Vector3 p = Vector3.Lerp(_ejectStart, fountainAnchor.position, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 3f;
                kraneEjectPivot.position = p;
                if (t >= 1f) { _ejectTimer = -1f; FinishDefeat(); }
                return;
            }
            if (!_active || _fsm == null) return;
            float dt = Time.deltaTime;
            _fsm.Tick(dt);
            if (_fsm.CanSummon && _model.TickSummon(dt)) SummonRiflemen(data.SummonCount);
        }

        private void FixedUpdate()
        {
            if (!_active) return;
            _rb.linearVelocity = new Vector2(_desiredVx, 0f);
            if (_contactOn) ApplyContactDamage();
        }

        private void ApplyContactDamage()
        {
            Vector2 center = Position + new Vector2(contactBoxOffset.x * _facing, contactBoxOffset.y);
            var filter = Layers.Filter(1 << Layers.Player, true);
            int n = Physics2D.OverlapBox(center, contactBoxSize, 0f, filter, _contactHits);
            for (int i = 0; i < n; i++)
            {
                if (HurtboxRegistry.TryGet(_contactHits[i], out var hb))
                    hb.Hit(new DamageInfo(data.ContactDamage, new Vector2(_facing, 0f), gameObject, Team.Enemy, DamageKind.Contact));
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + (Vector3)contactBoxOffset, contactBoxSize);
        }
    }
}
