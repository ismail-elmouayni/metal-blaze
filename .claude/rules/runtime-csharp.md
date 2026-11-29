---
paths:
  - "Assets/**/*.cs"
---

# Runtime C# (gameplay code)

- Namespace `MetalSlugX.<Feature>`; file lives under `Assets/_Project/Scripts/Runtime/<Feature>/`.
- Lifecycle: cache references in `Awake`, subscribe in `OnEnable`, unsubscribe in `OnDisable`,
  cross-object setup in `Start`. Never rely on `Awake` order between objects – use
  `[DefaultExecutionOrder]` only with a comment explaining why.
- Physics movement in `FixedUpdate` with `Rigidbody2D` (`linearVelocity`, `MovePosition`);
  input read in `Update` (or Input System callbacks) and stored for the next physics step.
- Hot paths (`Update`, `FixedUpdate`, `LateUpdate`, `OnTrigger*`) must not allocate: no LINQ, no
  `new List`, no string building, no boxing, no lambdas capturing locals, no `GetComponent` per frame
  (use `TryGetComponent` once on contact and cache if needed).
- Projectiles, enemies, casings, explosions, damage numbers → `UnityEngine.Pool.ObjectPool<T>`.
  Reset state in the pool's `actionOnGet`, never rely on `OnEnable` side effects alone.
- Use `CompareTag` not `tag ==`; use layers + `Physics2D` contact filters / `LayerMask` for hits.
- Tunable numbers live in ScriptableObjects (`WeaponData`, `EnemyData`, `PlayerConfig`).
- Damage goes through `IDamageable.TakeDamage(in DamageInfo)`; don't reach into other components.
- Serialized fields: `[SerializeField] private`, with `[Tooltip]`/`[Min]`/`[Range]` where useful.
  Renaming a serialized field → add `[FormerlySerializedAs("oldName")]` to keep scene data.
- Null-check serialized references in `OnValidate` / `Awake` with a clear `Debug.LogError(..., this)`.
- No `UnityEditor` usage here; wrap any editor-only helper in `#if UNITY_EDITOR`.
- Coroutines only for simple sequences; prefer `Awaitable` (Unity 6) for async flows; always stop
  them on disable.
