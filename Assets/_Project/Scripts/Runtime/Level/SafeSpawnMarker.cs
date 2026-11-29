using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Marks a spot above solid ground where the player may respawn when the checkpoint is off-screen.</summary>
    public sealed class SafeSpawnMarker : MonoBehaviour
    {
        public Vector2 Position => transform.position;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.3f);
        }
    }
}
