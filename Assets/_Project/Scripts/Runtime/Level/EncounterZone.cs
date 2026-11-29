using System.Collections.Generic;
using MetalSlugX.Cameras;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Trigger that starts waves when the player enters; optionally locks the camera; may host the boss fight.</summary>
    public sealed class EncounterZone : MonoBehaviour
    {
        [SerializeField] private bool locksCamera;
        [SerializeField] private float arenaCenterX;
        [SerializeField] private WaveDefinition[] waves = System.Array.Empty<WaveDefinition>();
        [SerializeField] private bool isBossArena;
        [SerializeField] private ScarabCrusherBrain boss;
        [SerializeField] private BossData bossData;
        [SerializeField] private SpawnPoint[] summonPoints = System.Array.Empty<SpawnPoint>();
        [SerializeField] private VoidEventChannel encounterLocked, encounterCleared, bossDefeated;

        private readonly List<EnemyActor> _own = new List<EnemyActor>(8);
        private System.Action<EnemyActor> _onSpawned;
        private System.Action<EnemyActor> _onGone;
        private bool _bossStarted;
        private EncounterModel _model;
        private IEnemySpawner _spawner;
        private CameraRig _camera;

        public bool IsActive => _model != null && _model.Current == EncounterModel.State.Active;
        public bool LocksCamera => locksCamera;
        public float ArenaCenterX => arenaCenterX;
        public bool IsBossArena => isBossArena;

        private void Awake()
        {
            _onSpawned = OnEnemySpawned;
            _onGone = OnEnemyGone;
            _model = new EncounterModel(isBossArena ? 0 : waves.Length, EntriesInWave);
            _model.WaveStarted += OnWaveStarted;
            _model.Cleared += OnCleared;
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _spawner);
            ServiceRegistry.TryGet(out _camera);
        }

        private void OnEnable()
        {
            if (bossDefeated != null) bossDefeated.Raised += OnBossDefeated;
        }

        private void OnDisable()
        {
            if (bossDefeated != null) bossDefeated.Raised -= OnBossDefeated;
        }

        private int EntriesInWave(int index) =>
            index >= 0 && index < waves.Length && waves[index].entries != null ? waves[index].entries.Length : 0;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer != Layers.Player) return;
            if (isBossArena ? _bossStarted : _model.Current != EncounterModel.State.Idle) return;
            if (locksCamera)
            {
                if (_camera != null) _camera.Lock(arenaCenterX);
                if (encounterLocked != null) encounterLocked.Raise();
            }
            if (isBossArena) { _bossStarted = true; StartBoss(); }
            else _model.Start();
        }

        private void StartBoss()
        {
            if (boss == null) { Debug.LogError("EncounterZone: boss arena without boss.", this); return; }
            float half = bossData != null ? bossData.ArenaWidth * 0.5f : 10f;
            boss.gameObject.SetActive(true);
            boss.Begin(new BossArenaInfo(arenaCenterX - half, arenaCenterX + half, summonPoints));
        }

        private void OnWaveStarted(int index) => RequestWave(index);

        private void RequestWave(int index)
        {
            if (_spawner == null || index >= waves.Length) return;
            var entries = waves[index].entries;
            for (int i = 0; i < entries.Length; i++)
                _spawner.Request(new EnemySpawnRequest(entries[i].enemy, entries[i].point, entries[i].delay, _onSpawned));
        }

        private void OnEnemySpawned(EnemyActor actor)
        {
            _own.Add(actor);
            actor.Despawned += _onGone;
            _model.OnSpawned();
        }

        private void OnEnemyGone(EnemyActor actor)
        {
            actor.Despawned -= _onGone;
            _own.Remove(actor);
            _model.OnEnemyGone();
        }

        private void OnCleared()
        {
            if (locksCamera && _camera != null) _camera.Unlock();
            if (!isBossArena && encounterCleared != null) encounterCleared.Raise();
        }

        private void OnBossDefeated()
        {
            if (!isBossArena || _model.Current == EncounterModel.State.Cleared) return;
            if (locksCamera && _camera != null) _camera.Unlock();
        }

        /// <summary>Respawn inside a locked encounter: remove own enemies, cancel pending spawns, restart at wave 0.</summary>
        public void ResetForRespawn()
        {
            if (!IsActive || isBossArena) return;
            for (int i = _own.Count - 1; i >= 0; i--)
            {
                var a = _own[i];
                a.Despawned -= _onGone;
                a.ReturnToPool();
            }
            _own.Clear();
            if (UnityRef.IsAlive(_spawner)) _spawner.CancelPending();
            _model.Restart();
        }
    }
}
