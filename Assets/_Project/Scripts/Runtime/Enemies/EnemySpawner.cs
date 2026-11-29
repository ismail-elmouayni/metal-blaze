using System.Collections.Generic;
using MetalSlugX.Core;
using MetalSlugX.Game;
using MetalSlugX.Player;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Queues spawn requests and releases them when the spawn rules allow (cap, distance, off-screen).</summary>
    public sealed class EnemySpawner : MonoBehaviour, IEnemySpawner
    {
        private struct Pending
        {
            public EnemySpawnRequest Request;
            public float ReadyTime;
        }

        [SerializeField] private GameRules rules;

        private readonly List<Pending> _pending = new List<Pending>(16);
        private readonly List<EnemyActor> _live = new List<EnemyActor>(16);
        private System.Action<EnemyActor> _onGone;
        private EnemySpawnRules _spawnRules;
        private IPoolService _pool;
        private ICameraBounds _bounds;
        private PlayerLifecycle _player;

        public int LiveCount => _live.Count;

        private void Awake()
        {
            _onGone = OnActorGone;
            _spawnRules = rules != null
                ? new EnemySpawnRules(rules.MaxLiveEnemies, rules.MinSpawnDistance, rules.OffscreenMargin)
                : new EnemySpawnRules(8, 3f, 1f);
            ServiceRegistry.Register<IEnemySpawner>(this);
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _pool);
            ServiceRegistry.TryGet(out _bounds);
            ServiceRegistry.TryGet(out _player);
        }

        private void OnDestroy() => ServiceRegistry.Unregister<IEnemySpawner>(this);

        public void Request(in EnemySpawnRequest request)
        {
            _pending.Add(new Pending { Request = request, ReadyTime = Time.time + request.Delay });
        }

        public void CancelPending() => _pending.Clear();

        public void KillAll(bool awardScore)
        {
            _pending.Clear();
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                if (i < _live.Count) _live[i].Kill(awardScore);
            }
        }

        private void Update()
        {
            if (_pending.Count == 0 || _pool == null) return;
            Rect view = _bounds != null ? _bounds.View : new Rect(-1000f, -1000f, 2000f, 2000f);
            Vector2 playerPos = _player != null ? (Vector2)_player.transform.position : new Vector2(-9999f, -9999f);

            int write = 0;
            for (int read = 0; read < _pending.Count; read++)
            {
                var p = _pending[read];
                if (p.ReadyTime <= Time.time && TrySpawn(p.Request, view, playerPos)) continue;
                _pending[write++] = p;
            }
            _pending.RemoveRange(write, _pending.Count - write);
        }

        private bool TrySpawn(in EnemySpawnRequest req, Rect view, Vector2 playerPos)
        {
            if (req.Data == null || req.Data.Prefab == null || req.Point == null) return true; // drop invalid request
            var kind = req.Point.Kind;
            Vector2 pos = kind == SpawnKind.OffScreen
                ? _spawnRules.ResolveOffscreenPosition(req.Point.Side, req.Point.Position.y, view)
                : req.Point.Position;
            if (!_spawnRules.CanSpawn(kind, pos, playerPos, view, _live.Count)) return false;

            var actor = _pool.Spawn(req.Data.Prefab, pos, Quaternion.identity);
            actor.Initialize(req.Data, kind);
            actor.Despawned += _onGone;
            _live.Add(actor);
            req.OnSpawned?.Invoke(actor);
            return true;
        }

        private void OnActorGone(EnemyActor actor)
        {
            actor.Despawned -= _onGone;
            _live.Remove(actor);
        }
    }
}
