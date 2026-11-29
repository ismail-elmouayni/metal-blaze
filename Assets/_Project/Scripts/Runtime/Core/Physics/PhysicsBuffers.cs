using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Shared query result arrays so hit detection never allocates. Main thread only; do not hold across calls.</summary>
    public static class PhysicsBuffers
    {
        public static readonly Collider2D[] Colliders = new Collider2D[32];
        public static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];
    }
}
