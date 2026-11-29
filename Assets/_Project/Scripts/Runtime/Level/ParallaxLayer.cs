using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Moves with the camera by (1 - factor): factor 1 = world speed, below 1 = distant, above 1 = foreground.</summary>
    // Order 200: after CameraRig (100) has moved the camera.
    [DefaultExecutionOrder(200)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float factor = 0.5f;

        private ICameraBounds _bounds;
        private float _originX;
        private float _cameraOriginX;
        private bool _ready;

        private void Start()
        {
            if (!ServiceRegistry.TryGet(out _bounds)) return;
            _originX = transform.position.x;
            _cameraOriginX = _bounds.View.center.x;
            _ready = true;
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            float delta = _bounds.View.center.x - _cameraOriginX;
            var p = transform.position;
            p.x = _originX + delta * (1f - factor);
            transform.position = p;
        }
    }
}
