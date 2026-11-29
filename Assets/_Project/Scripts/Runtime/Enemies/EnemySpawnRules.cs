using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>When may an enemy spawn? Cap, distance from player, never on screen for OffScreen spawns.</summary>
    public sealed class EnemySpawnRules
    {
        private readonly int _maxLive;
        private readonly float _minPlayerDistance;
        private readonly float _offscreenMargin;

        public EnemySpawnRules(int maxLive, float minPlayerDistance, float offscreenMargin)
        {
            _maxLive = maxLive;
            _minPlayerDistance = minPlayerDistance;
            _offscreenMargin = offscreenMargin;
        }

        public bool CanSpawn(SpawnKind kind, Vector2 spawnPos, Vector2 playerPos, Rect cameraView, int liveCount)
        {
            if (liveCount >= _maxLive) return false;
            if (Vector2.Distance(spawnPos, playerPos) < _minPlayerDistance) return false;
            if (kind == SpawnKind.OffScreen)
            {
                var expanded = new Rect(cameraView.xMin - _offscreenMargin, cameraView.yMin - _offscreenMargin,
                    cameraView.width + 2f * _offscreenMargin, cameraView.height + 2f * _offscreenMargin);
                if (expanded.Contains(spawnPos)) return false;
            }
            return true;
        }

        public Vector2 ResolveOffscreenPosition(int side, float y, Rect cameraView)
        {
            float x = side >= 0 ? cameraView.xMax + _offscreenMargin + 0.5f : cameraView.xMin - _offscreenMargin - 0.5f;
            return new Vector2(x, y);
        }
    }
}
