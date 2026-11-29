using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MetalSlugX.Core
{
    /// <summary>Reads the project-wide input actions by name; implements gameplay and system input.</summary>
    // Order -100: input is sampled before Player/UI Update.
    [DefaultExecutionOrder(-100)]
    public sealed class InputReader : MonoBehaviour, IPlayerInput, ISystemInput
    {
        [SerializeField] private InputActionAsset actions;

        private InputAction _move, _jump, _attack, _grenade, _start, _pause, _submit, _cancel, _navigate;
        private bool _jumpLatched, _fireLatched, _grenadeLatched;
        private bool _subscribed;

        private bool _enabled = true;

        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                if (!value) { _jumpLatched = false; _fireLatched = false; _grenadeLatched = false; }
            }
        }

        public Vector2 Move => Enabled && _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpHeld => Enabled && _jump != null && _jump.IsPressed();
        public bool FireHeld => Enabled && _attack != null && _attack.IsPressed();
        public Vector2 Navigate => _navigate != null ? _navigate.ReadValue<Vector2>() : Vector2.zero;

        public event Action StartPressed;
        public event Action PausePressed;
        public event Action CancelPressed;
        public event Action GamepadLost;
        public event Action SubmitPressed;

        public bool ConsumeJumpPressed() { bool v = _jumpLatched && Enabled; _jumpLatched = false; return v; }
        public bool ConsumeFirePressed() { bool v = _fireLatched && Enabled; _fireLatched = false; return v; }
        public bool ConsumeGrenadePressed() { bool v = _grenadeLatched && Enabled; _grenadeLatched = false; return v; }

        private void Awake()
        {
            var asset = actions != null ? actions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError("InputReader: no InputActionAsset (assign one or set project-wide actions).", this);
                return;
            }
            _move = Find(asset, InputActionNames.PlayerMap, InputActionNames.Move);
            _jump = Find(asset, InputActionNames.PlayerMap, InputActionNames.Jump);
            _attack = Find(asset, InputActionNames.PlayerMap, InputActionNames.Attack);
            _grenade = Find(asset, InputActionNames.PlayerMap, InputActionNames.Grenade);
            _start = Find(asset, InputActionNames.SystemMap, InputActionNames.Start);
            _pause = Find(asset, InputActionNames.SystemMap, InputActionNames.Pause);
            _submit = Find(asset, InputActionNames.UiMap, InputActionNames.Submit);
            _cancel = Find(asset, InputActionNames.UiMap, InputActionNames.Cancel);
            _navigate = Find(asset, InputActionNames.UiMap, InputActionNames.Navigate);
        }

        private static InputAction Find(InputActionAsset asset, string map, string action)
        {
            var a = asset.FindAction(map + "/" + action, false);
            if (a == null) Debug.LogError($"InputReader: action '{map}/{action}' not found (run ProjectSetupBuilder).");
            return a;
        }

        private void OnEnable()
        {
            if (_subscribed) return;
            _subscribed = true;
            Sub(_jump, OnJump); Sub(_attack, OnFire); Sub(_grenade, OnGrenade);
            Sub(_start, OnStart); Sub(_pause, OnPause); Sub(_submit, OnSubmit); Sub(_cancel, OnCancel);
            EnableMap(_move); EnableMap(_start); EnableMap(_submit);
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            Unsub(_jump, OnJump); Unsub(_attack, OnFire); Unsub(_grenade, OnGrenade);
            Unsub(_start, OnStart); Unsub(_pause, OnPause); Unsub(_submit, OnSubmit); Unsub(_cancel, OnCancel);
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        private static void Sub(InputAction a, Action<InputAction.CallbackContext> cb) { if (a != null) a.performed += cb; }
        private static void Unsub(InputAction a, Action<InputAction.CallbackContext> cb) { if (a != null) a.performed -= cb; }
        private static void EnableMap(InputAction a) { if (a != null && !a.actionMap.enabled) a.actionMap.Enable(); }

        private void OnJump(InputAction.CallbackContext c) => _jumpLatched = true;
        private void OnFire(InputAction.CallbackContext c) => _fireLatched = true;
        private void OnGrenade(InputAction.CallbackContext c) => _grenadeLatched = true;
        private void OnStart(InputAction.CallbackContext c) => StartPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext c) => PausePressed?.Invoke();
        private void OnSubmit(InputAction.CallbackContext c) => SubmitPressed?.Invoke();
        private void OnCancel(InputAction.CallbackContext c) => CancelPressed?.Invoke();

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed))
                GamepadLost?.Invoke();
        }

        private void LateUpdate()
        {
            if (!Enabled) { _jumpLatched = false; _fireLatched = false; _grenadeLatched = false; }
        }
    }
}
