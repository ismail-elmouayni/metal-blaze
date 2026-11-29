using UnityEngine;

namespace MetalSlugX.Player
{
    public readonly struct MotorInput
    {
        public readonly float MoveX;
        public readonly bool Crouch;
        public readonly bool JumpPressed;
        public readonly bool JumpHeld;
        public readonly bool Grounded;

        public MotorInput(float moveX, bool crouch, bool jumpPressed, bool jumpHeld, bool grounded)
        {
            MoveX = moveX;
            Crouch = crouch;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
            Grounded = grounded;
        }
    }

    public readonly struct MotorOutput
    {
        public readonly Vector2 Velocity;
        public readonly bool Jumped;
        public readonly bool Crouching;
        public readonly int Facing;

        public MotorOutput(Vector2 velocity, bool jumped, bool crouching, int facing)
        {
            Velocity = velocity;
            Jumped = jumped;
            Crouching = crouching;
            Facing = facing;
        }
    }

    /// <summary>Run, jump (coyote, buffer, variable height), crouch. Gravity is applied by Rigidbody2D, not here.</summary>
    public sealed class PlatformerMotorModel
    {
        private const float Deadzone = 0.2f;

        private readonly float _runSpeed, _jumpVelocity, _cut, _coyoteTime, _bufferTime, _maxFall;
        private float _coyote, _buffer;
        private bool _jumpActive, _cutApplied;

        public PlatformerMotorModel(PlayerData data)
            : this(data.RunSpeed, data.JumpVelocity, data.JumpCutMultiplier, data.CoyoteTime, data.JumpBuffer, data.MaxFallSpeed) { }

        public PlatformerMotorModel(float runSpeed, float jumpVelocity, float jumpCutMultiplier, float coyoteTime, float jumpBuffer, float maxFallSpeed)
        {
            _runSpeed = runSpeed;
            _jumpVelocity = jumpVelocity;
            _cut = jumpCutMultiplier;
            _coyoteTime = coyoteTime;
            _bufferTime = jumpBuffer;
            _maxFall = maxFallSpeed;
            Facing = 1;
        }

        public int Facing { get; private set; }

        public void SetFacing(int sign) { if (sign != 0) Facing = sign > 0 ? 1 : -1; }

        public MotorOutput Step(in MotorInput input, Vector2 currentVelocity, float dt)
        {
            if (Mathf.Abs(input.MoveX) > Deadzone) Facing = input.MoveX > 0f ? 1 : -1;

            if (input.Grounded) _coyote = _coyoteTime; else _coyote -= dt;
            if (input.JumpPressed) _buffer = _bufferTime; else _buffer -= dt;

            float vy = currentVelocity.y;
            if (input.Grounded && vy <= 0.01f) _jumpActive = false;

            bool jumped = false;
            if (_buffer > 0f && (input.Grounded || _coyote > 0f))
            {
                vy = _jumpVelocity;
                jumped = true;
                _buffer = 0f;
                _coyote = 0f;
                _jumpActive = true;
                _cutApplied = false;
            }

            if (_jumpActive && !_cutApplied && !input.JumpHeld && vy > 0f)
            {
                vy *= _cut;
                _cutApplied = true;
            }

            bool crouching = input.Grounded && input.Crouch;
            float vx = (Mathf.Abs(input.MoveX) > Deadzone && !crouching) ? Mathf.Sign(input.MoveX) * _runSpeed : 0f;
            if (vy < -_maxFall) vy = -_maxFall;
            return new MotorOutput(new Vector2(vx, vy), jumped, crouching, Facing);
        }
    }
}
