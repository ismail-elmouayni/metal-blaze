using MetalSlugX.Core;
using MetalSlugX.Level;
using MetalSlugX.Player;
using UnityEngine;

namespace MetalSlugX.Cameras
{
    /// <summary>Forward-only follow camera with encounter locks. Also the ICameraBounds service.</summary>
    // Order 100: follows the player after movement has been applied.
    [DefaultExecutionOrder(100)]
    public sealed class CameraRig : MonoBehaviour, ICameraBounds
    {
        [SerializeField] private CameraData data;
        [SerializeField] private MissionData mission;
        [SerializeField] private Transform target;
        [SerializeField] private UnityEngine.Camera cam;
        [SerializeField] private ScreenShake shake;
        [SerializeField] private VoidEventChannel encounterCleared;

        private ForwardCameraModel _model;
        private PlayerController _player;
        private Rect _view;

        public Rect View => _view;
        public float LeftEdge => _view.xMin;
        public float RightEdge => _view.xMax;

        private void Awake()
        {
            if (data == null) { Debug.LogError("CameraRig: CameraData missing.", this); enabled = false; return; }
            float min = mission != null ? mission.StageMinX : 0f;
            float max = mission != null ? mission.StageMaxX : 380f;
            _model = new ForwardCameraModel(data.HalfWidth, min, max, data.Lead, data.FollowSharpness);
            _view = _model.View(data.FixedY, data.HalfHeight);
            ApplyPosition();
            ServiceRegistry.Register<ICameraBounds>(this);
            ServiceRegistry.Register(this);
        }

        private void OnEnable()
        {
            if (encounterCleared != null) encounterCleared.Raised += Unlock;
        }

        private void OnDisable()
        {
            if (encounterCleared != null) encounterCleared.Raised -= Unlock;
        }

        private void OnDestroy()
        {
            ServiceRegistry.Unregister<ICameraBounds>(this);
            ServiceRegistry.Unregister(this);
        }

        private void Start()
        {
            if (target != null) _player = target.GetComponent<PlayerController>();
            if (target != null) SnapTo(target.position.x);
        }

        public void Lock(float centerX) => _model.Lock(centerX);
        public void Unlock() => _model.Unlock();

        public void SnapTo(float x)
        {
            _model.SnapTo(x);
            Refresh();
        }

        public bool IsOnScreen(Vector2 p, float margin = 0f)
        {
            return p.x >= _view.xMin - margin && p.x <= _view.xMax + margin &&
                   p.y >= _view.yMin - margin && p.y <= _view.yMax + margin;
        }

        private void LateUpdate()
        {
            if (target != null)
            {
                int facing = _player != null ? _player.Facing : 1;
                _model.Step(target.position.x, facing, Time.deltaTime);
            }
            else
            {
                _model.Step(_model.X, 1, 0f);
            }
            Refresh();
        }

        private void Refresh()
        {
            _view = _model.View(data.FixedY, data.HalfHeight);
            ApplyPosition();
        }

        private void ApplyPosition() => transform.position = new Vector3(_model.X, data.FixedY, -10f);
    }
}
