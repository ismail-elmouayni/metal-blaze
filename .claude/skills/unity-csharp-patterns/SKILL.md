---
name: unity-csharp-patterns
description: Reference implementations of the project's core Unity C# patterns - IDamageable/DamageInfo, ObjectPool usage with IPoolable, ScriptableObject data and event channels, plain-C# finite state machine, Input System wrapper usage, 2D ground check. Use when writing gameplay code so new systems match existing conventions.
---

# Project C# patterns (Unity 6000.6)

Use these shapes so systems fit together. Adapt names, keep the structure.

## Damage
```csharp
namespace MetalSlugX.Core
{
    public readonly struct DamageInfo
    {
        public readonly int Amount; public readonly Vector2 Direction; public readonly GameObject Source;
        public DamageInfo(int amount, Vector2 direction, GameObject source)
        { Amount = amount; Direction = direction; Source = source; }
    }
    public interface IDamageable { bool IsAlive { get; } void TakeDamage(in DamageInfo info); }
}
```

## Pooling (UnityEngine.Pool)
```csharp
public interface IPoolable { void OnSpawned(); void OnDespawned(); }

public sealed class ComponentPool<T> where T : Component, IPoolable
{
    private readonly ObjectPool<T> _pool;
    public ComponentPool(T prefab, Transform parent, int prewarm = 16, int max = 256)
    {
        _pool = new ObjectPool<T>(
            createFunc: () => Object.Instantiate(prefab, parent),
            actionOnGet: x => { x.gameObject.SetActive(true); x.OnSpawned(); },
            actionOnRelease: x => { x.OnDespawned(); x.gameObject.SetActive(false); },
            actionOnDestroy: x => Object.Destroy(x.gameObject),
            collectionCheck: false, defaultCapacity: prewarm, maxSize: max);
    }
    public T Get(Vector3 pos, Quaternion rot) { var x = _pool.Get(); x.transform.SetPositionAndRotation(pos, rot); return x; }
    public void Release(T x) => _pool.Release(x);
}
```
Pooled objects hold a `System.Action<T> _release` callback set by the spawner – never `Destroy` them.
Guard against double release with an `_isActive` flag.

## ScriptableObject data + event channel
```csharp
[CreateAssetMenu(menuName = "MetalSlugX/Weapons/Weapon Data")]
public sealed class WeaponData : ScriptableObject
{
    [SerializeField, Min(0.1f)] private float fireRate = 8f;   // shots per second
    public float FireInterval => 1f / fireRate;
}

public abstract class EventChannel<T> : ScriptableObject
{
    public event System.Action<T> Raised;
    public void Raise(T value) => Raised?.Invoke(value);
}
[CreateAssetMenu(menuName = "MetalSlugX/Events/Int Event")] public sealed class IntEventChannel : EventChannel<int> { }
```
Listeners subscribe in `OnEnable`, unsubscribe in `OnDisable`.

## Plain C# state machine (testable in EditMode)
```csharp
public interface IState { void Enter(); void Tick(float dt); void FixedTick(float dt); void Exit(); }
public sealed class StateMachine
{
    public IState Current { get; private set; }
    public void ChangeState(IState next) { if (next == Current) return; Current?.Exit(); Current = next; Current.Enter(); }
    public void Tick(float dt) => Current?.Tick(dt);
    public void FixedTick(float dt) => Current?.FixedTick(dt);
}
```
States get their context (data, sensors, mover) via constructor; transitions are decided inside
`Tick` by reading sensors – no `MonoBehaviour` inside states, so tests can drive them with fakes.

## Input System (generated wrapper)
```csharp
private InputSystem_Actions _input;
private Vector2 _move; private bool _firePressed;
private void Awake() => _input = new InputSystem_Actions();
private void OnEnable() { _input.Player.Enable(); _input.Player.Attack.performed += OnFire; }
private void OnDisable() { _input.Player.Attack.performed -= OnFire; _input.Player.Disable(); }
private void OnDestroy() => _input.Dispose();
private void Update() => _move = _input.Player.Move.ReadValue<Vector2>();
private void OnFire(InputAction.CallbackContext _) => _firePressed = true;
```
(Check the actual action names in `Assets/Settings/InputSystem_Actions.inputactions`; enable
"Generate C# Class" on the asset first.)

## 2D movement & ground check
```csharp
private static readonly ContactPoint2D[] _contacts = new ContactPoint2D[8]; // shared buffer, no alloc
[SerializeField] private ContactFilter2D groundFilter; // layer mask Ground, normal angle 45..135

private void FixedUpdate()
{
    _isGrounded = _rb.IsTouching(groundFilter);
    _rb.linearVelocity = new Vector2(_move.x * _data.RunSpeed, _rb.linearVelocity.y);
}
```
Jump feel: coyote time + jump buffer timers decremented in `Update`, consumed in `FixedUpdate`;
cut upward velocity on jump release for variable height.
