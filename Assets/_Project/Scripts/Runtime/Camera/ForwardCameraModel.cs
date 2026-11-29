using UnityEngine;

namespace MetalSlugX.Cameras
{
    /// <summary>Forward-only side-scroller camera: X never decreases except when a lock pulls it to the arena centre.</summary>
    public sealed class ForwardCameraModel
    {
        private readonly float _halfWidth, _minX, _stageMaxX, _lead, _sharpness;
        private bool _locked;
        private float _lockCenter;

        public ForwardCameraModel(float halfWidth, float stageMinX, float stageMaxX, float lead, float followSharpness)
        {
            _halfWidth = halfWidth;
            _minX = stageMinX + halfWidth;
            _stageMaxX = stageMaxX - halfWidth;
            _lead = lead;
            _sharpness = followSharpness;
            X = _minX;
        }

        public float X { get; private set; }
        public float MaxX => _locked ? _lockCenter : _stageMaxX;
        public bool IsLocked => _locked;

        public void Lock(float centerX)
        {
            _locked = true;
            _lockCenter = centerX;
        }

        public void Unlock() => _locked = false;

        public void SnapTo(float x) => X = Mathf.Clamp(x, _minX, Mathf.Max(_minX, MaxX));

        public float Step(float targetX, int facing, float dt)
        {
            float desired = targetX + facing * _lead;
            float t = 1f - Mathf.Exp(-_sharpness * dt);
            float next = Mathf.Lerp(X, desired, t);
            // A lock never pulls the camera backward: clamp to the lock centre only if the camera has not passed it.
            float upper = _locked ? Mathf.Max(_lockCenter, X) : _stageMaxX;
            X = Mathf.Clamp(Mathf.Max(X, next), _minX, Mathf.Max(_minX, upper));
            return X;
        }

        public Rect View(float y, float halfHeight) => new Rect(X - _halfWidth, y - halfHeight, _halfWidth * 2f, halfHeight * 2f);
    }
}
