using UnityEngine;

namespace MetalSlugX.Enemies
{
    public sealed class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private SpawnKind kind = SpawnKind.OffScreen;
        [SerializeField, Range(-1, 1)] private int side = 1;
        [SerializeField] private Transform doorVisual;

        public SpawnKind Kind => kind;
        public int Side => side;
        public Vector2 Position => transform.position;
        public Transform DoorVisual => doorVisual;

        private void OnDrawGizmos()
        {
            Gizmos.color = kind == SpawnKind.OffScreen ? Color.red : kind == SpawnKind.Door ? Color.yellow : Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.4f);
        }
    }
}
