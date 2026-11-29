using UnityEngine;

namespace MetalSlugX.Cameras
{
    [CreateAssetMenu(menuName = "MetalSlugX/Camera/Camera Data")]
    public sealed class CameraData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float lead = 2f;
        [SerializeField, Min(0.1f)] private float followSharpness = 6f;
        [SerializeField] private float fixedY = 5f;
        [SerializeField, Min(1f)] private float halfWidth = 10f;
        [SerializeField, Min(1f)] private float halfHeight = 5.625f;
        [SerializeField] private int ppu = 32;
        [SerializeField] private Vector2Int refRes = new Vector2Int(640, 360);

        public float Lead => lead;
        public float FollowSharpness => followSharpness;
        public float FixedY => fixedY;
        public float HalfWidth => halfWidth;
        public float HalfHeight => halfHeight;
        public int Ppu => ppu;
        public Vector2Int RefRes => refRes;
    }
}
