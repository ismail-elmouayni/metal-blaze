using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Player
{
    /// <summary>Thin Rigidbody2D adapter around <see cref="PlatformerMotorModel"/>.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        private const float EdgeClearance = 0.05f;

        [SerializeField] private PlayerData data;
        [SerializeField] private ContactFilter2D groundFilter;
        [SerializeField] private AnimatorCharacterView view;

        private Rigidbody2D _rb;
        private BoxCollider2D _box;
        private PlatformerMotorModel _motor;
        private IPlayerInput _input;
        private ICameraBounds _bounds;

        private Vector2 _move;
        private bool _jumpPressedLatch;
        private bool _jumpHeld;
        private bool _controlEnabled = true;
        private float _walkIn;
        private bool _crouchApplied;

        public int Facing { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public bool IsCrouching { get; private set; }
        public AimDirection Aim { get; private set; }
        public bool ControlEnabled => _controlEnabled;
        public PlayerData Data => data;

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled) _jumpPressedLatch = false;
        }

        public void Teleport(Vector2 position)
        {
            _walkIn = 0f;
            _move = Vector2.zero;
            _jumpPressedLatch = false;
            _jumpHeld = false;
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
            // Snap the camera only when the target is outside the view, so the forward clamp cannot push the player.
            if (_bounds == null) ServiceRegistry.TryGet(out _bounds);
            if (_bounds != null && !_bounds.IsOnScreen(position, -0.5f) && ServiceRegistry.TryGet<MetalSlugX.Cameras.CameraRig>(out var rig))
                rig.SnapTo(position.x);
        }

        public void BeginWalkIn(float seconds) => _walkIn = seconds;

        private void Awake()
        {
            if (data == null) { Debug.LogError("PlayerController: PlayerData missing.", this); enabled = false; return; }
            _rb = GetComponent<Rigidbody2D>();
            _box = GetComponent<BoxCollider2D>();
            _rb.gravityScale = data.Gravity / Mathf.Max(0.01f, Mathf.Abs(Physics2D.gravity.y));
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (!groundFilter.useLayerMask)
            {
                groundFilter.useLayerMask = true;
                groundFilter.layerMask = Layers.GroundMask;
                groundFilter.useTriggers = false;
                groundFilter.SetNormalAngle(45f, 135f);
            }
            _motor = new PlatformerMotorModel(data);
            ApplyColliderSize(false);
            ServiceRegistry.Register(this);
        }

        private void Start()
        {
            ServiceRegistry.TryGet(out _input);
            ServiceRegistry.TryGet(out _bounds);
            if (view != null && data != null && data.VisualOverride != null) view.ApplyOverride(data.VisualOverride);
        }

        private void OnDestroy() => ServiceRegistry.Unregister(this);

        private void Update()
        {
            if (_input == null || !_controlEnabled || _walkIn > 0f)
            {
                _move = Vector2.zero;
                _jumpHeld = false;
                if (_input != null) _input.ConsumeJumpPressed();
            }
            else
            {
                _move = _input.Move;
                _jumpHeld = _input.JumpHeld;
                if (_input.ConsumeJumpPressed()) _jumpPressedLatch = true;
            }

            Aim = AimResolver.Resolve(_move, IsGrounded, IsCrouching);
            if (view != null)
            {
                view.SetFacing(Facing);
                view.SetCrouch(IsCrouching);
                view.SetAim(Aim == AimDirection.Up ? 1 : Aim == AimDirection.Down ? 2 : 0);
                var v = _rb.linearVelocity;
                view.SetLocomotion(Mathf.Abs(v.x), IsGrounded, v.y);
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            IsGrounded = _rb.IsTouching(groundFilter);

            float moveX = _move.x;
            if (_walkIn > 0f)
            {
                _walkIn -= dt;
                moveX = 1f;
            }

            var input = new MotorInput(moveX, _move.y < -0.5f, _jumpPressedLatch, _jumpHeld, IsGrounded);
            _jumpPressedLatch = false;
            var output = _motor.Step(input, _rb.linearVelocity, dt);
            Facing = output.Facing;
            IsCrouching = output.Crouching;

            var velocity = output.Velocity;
            if (_bounds != null)
            {
                float x = _rb.position.x;
                float padding = _box.bounds.extents.x + EdgeClearance;
                float min = _bounds.LeftEdge + padding, max = _bounds.RightEdge - padding;
                if (x < min) { _rb.position = new Vector2(min, _rb.position.y); if (velocity.x < 0f) velocity.x = 0f; }
                else if (x > max) { _rb.position = new Vector2(max, _rb.position.y); if (velocity.x > 0f) velocity.x = 0f; }
                else if (x <= min + 0.05f && velocity.x < 0f) velocity.x = 0f;
                else if (x >= max - 0.05f && velocity.x > 0f) velocity.x = 0f;
            }
            _rb.linearVelocity = velocity;

            if (IsCrouching != _crouchApplied) ApplyColliderSize(IsCrouching);
        }

        private void ApplyColliderSize(bool crouch)
        {
            _crouchApplied = crouch;
            var size = crouch ? data.CrouchSize : data.StandingSize;
            _box.size = size;
            _box.offset = new Vector2(0f, size.y * 0.5f);
        }
    }
}
