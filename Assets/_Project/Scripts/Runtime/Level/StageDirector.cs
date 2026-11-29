using System.Collections.Generic;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Per-stage glue: checkpoints, respawn placement, encounter resets, boss-defeat cleanup.</summary>
    public sealed class StageDirector : MonoBehaviour, IStageContext
    {
        [SerializeField] private MissionData mission;
        [SerializeField] private PlayerLifecycle player;
        [SerializeField] private Checkpoint[] checkpoints = System.Array.Empty<Checkpoint>();
        [SerializeField] private SafeSpawnMarker[] safeMarkers = System.Array.Empty<SafeSpawnMarker>();
        [SerializeField] private EncounterZone[] encounters = System.Array.Empty<EncounterZone>();
        [SerializeField] private Prisoner finalPrisoner;
        [SerializeField] private VoidEventChannel playerDied, bossDefeated, missionStarted;

        private readonly CheckpointTracker _tracker = new CheckpointTracker();
        private readonly List<Vector2> _checkpointPoints = new List<Vector2>();
        private readonly List<Vector2> _markerPoints = new List<Vector2>();
        private GameFlowController _flow;
        private ICameraBounds _bounds;
        private IEnemySpawner _spawner;

        public MissionData Mission => mission;
        public CheckpointTracker Tracker => _tracker;

        private void Awake()
        {
            ServiceRegistry.Register<IStageContext>(this);
            // Checkpoints by index; missing indices fall back to the previous one.
            int max = 0;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] == null) continue;
                if (checkpoints[i].Index < 0 || checkpoints[i].Index > 64)
                {
                    Debug.LogError($"StageDirector: checkpoint '{checkpoints[i].name}' has invalid index {checkpoints[i].Index} (expected 0..64); ignored.", checkpoints[i]);
                    continue;
                }
                max = Mathf.Max(max, checkpoints[i].Index);
            }
            var known = new bool[max + 1];
            for (int i = 0; i <= max; i++) _checkpointPoints.Add(Vector2.zero);
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] == null || checkpoints[i].Index < 0 || checkpoints[i].Index > 64) continue;
                _checkpointPoints[checkpoints[i].Index] = checkpoints[i].SpawnPosition;
                known[checkpoints[i].Index] = true;
            }
            // Index 0 = stage start (the player's start position); forward-fill any missing index from the previous one.
            if (!known[0]) _checkpointPoints[0] = player != null ? (Vector2)player.transform.position : Vector2.zero;
            for (int i = 1; i <= max; i++) if (!known[i]) _checkpointPoints[i] = _checkpointPoints[i - 1];
            for (int i = 0; i < safeMarkers.Length; i++) if (safeMarkers[i] != null) _markerPoints.Add(safeMarkers[i].Position);
        }

        private void OnEnable()
        {
            for (int i = 0; i < checkpoints.Length; i++) if (checkpoints[i] != null) checkpoints[i].Reached += OnCheckpointReached;
            if (bossDefeated != null) bossDefeated.Raised += OnBossDefeated;
        }

        private void OnDisable()
        {
            for (int i = 0; i < checkpoints.Length; i++) if (checkpoints[i] != null) checkpoints[i].Reached -= OnCheckpointReached;
            if (bossDefeated != null) bossDefeated.Raised -= OnBossDefeated;
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _bounds);
            ServiceRegistry.TryGet(out _spawner);
            if (ServiceRegistry.TryGet(out _flow))
            {
                _flow.PlayerRespawnRequested += RespawnPlayer;
                _flow.OnStageReady(this);
            }
            else
            {
                Debug.LogWarning("StageDirector: GameFlowController not found (Systems prefab missing); gameplay will not start the intro.", this);
            }
        }

        private void OnDestroy()
        {
            if (_flow != null) _flow.PlayerRespawnRequested -= RespawnPlayer;
            ServiceRegistry.Unregister<IStageContext>(this);
        }

        public void ReportPlayerDeath() { if (playerDied != null) playerDied.Raise(); }

        private void OnCheckpointReached(Checkpoint cp)
        {
            if (_tracker.Activate(cp.Index)) cp.Light();
        }

        private void OnBossDefeated()
        {
            if (UnityRef.IsAlive(_spawner)) _spawner.KillAll(false);
            if (finalPrisoner != null) finalPrisoner.ForceRescue();
        }

        public void RespawnPlayer()
        {
            Vector2 cp = _tracker.GetSpawn(_checkpointPoints);
            Rect view = _bounds != null ? _bounds.View : new Rect(cp.x - 10f, cp.y - 5f, 20f, 10f);
            Vector2 pos = RespawnResolver.Resolve(cp, view, _markerPoints);
            for (int i = 0; i < encounters.Length; i++)
                if (encounters[i] != null && encounters[i].IsActive) encounters[i].ResetForRespawn();
            player.Respawn(pos);
        }
    }
}
