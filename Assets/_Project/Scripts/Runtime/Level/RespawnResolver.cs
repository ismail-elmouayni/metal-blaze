using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Level
{
    public static class RespawnResolver
    {
        /// <summary>
        /// Checkpoint inside the view (with margins) -> checkpoint; else the right-most safe marker in the left half
        /// of the view; else a fallback at the left edge (logs a level-design warning).
        /// </summary>
        public static Vector2 Resolve(Vector2 checkpointSpawn, Rect cameraView, IReadOnlyList<Vector2> safeMarkers,
            float edgeMargin = 1f, float dropHeight = 2f)
        {
            float left = cameraView.xMin + edgeMargin;
            float right = cameraView.xMax - edgeMargin;
            if (checkpointSpawn.x >= left && checkpointSpawn.x <= right)
                return new Vector2(checkpointSpawn.x, checkpointSpawn.y + dropHeight);

            float centerX = cameraView.center.x;
            bool found = false;
            Vector2 best = default;
            if (safeMarkers != null)
            {
                for (int i = 0; i < safeMarkers.Count; i++)
                {
                    var m = safeMarkers[i];
                    if (m.x < left || m.x > centerX) continue;
                    if (!found || m.x > best.x) { best = m; found = true; }
                }
            }
            if (found) return new Vector2(best.x, best.y + dropHeight);

            Debug.LogWarning("RespawnResolver: no safe spawn marker in the left half of the view (level-design bug).");
            return new Vector2(left + 1f, checkpointSpawn.y + dropHeight);
        }
    }
}
