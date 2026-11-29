using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Highest checkpoint reached. Index 0 is the stage start (always active).</summary>
    public sealed class CheckpointTracker
    {
        public int Current { get; private set; }

        /// <summary>Only moves forward. Returns true if the checkpoint became active.</summary>
        public bool Activate(int index)
        {
            if (index <= Current) return false;
            Current = index;
            return true;
        }

        public Vector2 GetSpawn(IReadOnlyList<Vector2> points)
        {
            if (points == null || points.Count == 0) return Vector2.zero;
            return points[Mathf.Clamp(Current, 0, points.Count - 1)];
        }
    }
}
