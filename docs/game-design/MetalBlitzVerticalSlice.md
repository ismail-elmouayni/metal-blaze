---
feature: MetalBlitzVerticalSlice
gameplay: docs/gameplay/MetalBlitzVerticalSlice.md
status: approved
confidence: 80
updated: 2026-11-29
---

# Metal Blitz - Vertical Slice: implementation spec

Programmer's spec for the whole slice: player, 4 weapons + grenades + knife, 3 enemies, boss,
Stage 1 "Medina", game flow (title, continue, results, high scores), HUD, audio, save.
Architecture rules, assemblies, services, events, pooling and layers are defined once in
[README.md](README.md); this file references them and adds the feature detail.

Legend: **[done]** = already in the repo (created by the architect, compiles, smoke-tested).
"Derived" = a number not in the gameplay doc, chosen here; designers can retune it in data.

---

## 1. Scope & links

- Gameplay: [docs/gameplay/MetalBlitzVerticalSlice.md](../gameplay/MetalBlitzVerticalSlice.md) (rules 1-26,
  tuning tables, AC-1..AC-24), [docs/gameplay/Stage1_Medina.md](../gameplay/Stage1_Medina.md),
  [docs/gameplay/README.md](../gameplay/README.md) (controls, pillars).
- User decisions applied: names kept; vehicle "Humphrey" and mid-boss are **Later** (section 5 =
  Gatling Cart gauntlet); score resets to 0 on continue; free CC0 / commercial-friendly art with
  simple-shape fallbacks; visuals swappable through data/prefabs; product name "Metal Blitz",
  code namespaces `MetalSlugX.*`.
- **In scope (MVP)**: everything tagged MVP in the gameplay docs.
- **Out of scope**: vehicle (Humphrey), mid-boss (Bulwark Mule), flame/laser weapons, rocket homing,
  white-flag enemies, co-op, rebinding UI, online leaderboards, localization, stages 2+,
  cultural-consultant review (design task, not code).

### 1.1 Interpretations of ambiguous rules (defaults - confirm, see section 11)
| # | Gameplay text | Interpretation used in this spec |
|---|---|---|
| I-1 | "Extra life at 20,000 and each 50,000 after" | Thresholds 20,000, 70,000, 120,000, ... (`first + n * every`). |
| I-2 | Respawn "at last checkpoint (walk-in from left). Camera stays." + "camera never scrolls left" | Respawn at the checkpoint if it is inside the camera view; otherwise at the right-most `SafeSpawnMarker` inside the left half of the view; drop-in + 0.4 s auto walk-in. |
| I-3 | Rule 16 "never spawn on-screen" vs Stage "spawn from doors/rooftops with 0.5 s door telegraph" | Two spawn kinds: `OffScreen` (must be >= 1 u outside the view) and `Door` (may be on-screen, plays 0.5 s telegraph first). Both must be >= 3 u from the player; cap 8 live. |
| I-4 | Grenade "bounces once, explodes on first enemy/ground contact after 0.6 s max or on enemy touch" | Enemy/destructible contact = explode now. 1st ground contact = bounce (restitution 0.45) and start a 0.6 s fuse. 2nd ground contact or fuse end = explode. Safety lifetime 3 s. |
| I-5 | Prisoner 4 drops Rocket (Stage doc) vs "1-Up drops from prisoner 4" (rule 25) | P4 drops Rocket (AC-8: exactly one drop each). The 1-Up is a hidden placed pickup in section 4. |
| I-6 | "Total 5 prisoners (1 hidden above a stall in Sec 2)" | Prisoner 2 is the hidden one (on an awning above a stall). P1..P5 = sections 1,2,3,4,6. |
| I-7 | Score reset on continue vs high-score table | Session keeps `RunBestScore = max(score before each continue, final score)`; that value is what is checked for the table. |
| I-8 | Prisoner 5 "released" on boss defeat | Auto-rescued on `BossDefeated` (+500, drops Saffron bar, counts for tally). |
| I-9 | "Boss defeat -> all enemies die" | Remaining enemies die with their death animation, **no score** awarded. |
| I-10 | Unused grenades 100 each (scoring table) but not in rule 22 tally list | Shown as its own tally line "GRENADES x100" before Total. |
| I-11 | Respawn "with 10 grenades" | Grenade count is **set** to 10 (not max(10, current)). |
| I-12 | Accuracy | shots = player projectiles spawned by guns (each pellet counts; grenades and knife excluded); hits = projectiles that damaged an enemy/boss/destructible at least once (pierce/splash counted once). accuracy% = round(100 * hits / max(1, shots)). |

---

## 2. Assemblies & folders

Assemblies (exist **[done]**): `MetalSlugX.Runtime`, `MetalSlugX.Editor`, `MetalSlugX.Tests.EditMode`,
`MetalSlugX.Tests.PlayMode` - see README section 2 for references and dependency direction.

Namespaces: `MetalSlugX.<TopFolder>`; sub-folders below a feature folder are organisational only
(e.g. `Core/Damage/Health.cs` is `MetalSlugX.Core`). Two exceptions to avoid type/namespace clashes:
`Camera/` uses `MetalSlugX.Cameras`, Editor code uses `MetalSlugX.EditorTools`.

All paths below are relative to `Assets/_Project/Scripts/Runtime/` unless stated otherwise.
`MB` = MonoBehaviour (one per file, file = class name), `SO` = ScriptableObject, `C#` = plain class/struct.

### 2.1 Runtime files
| Folder (namespace) | Files |
|---|---|
| `Core/Damage` (`MetalSlugX.Core`) | `Team`, `DamageKind`, `DamageResult`, `DamageInfo`, `IDamageable` **[done]**; `HealthModel` C#, `Health` MB, `Hurtbox` MB, `HurtboxRegistry` C# static, `HitFlash` MB |
| `Core/Pooling` | `IPoolable`, `ComponentPool<T>` **[done]**; `PooledObject` MB (abstract), `TimedVfx` MB (pooled, auto-release), `IPoolService` C#, `PoolService` MB, `PoolPrewarmData` SO |
| `Core/Events` | `EventChannel<T>`, `VoidEventChannel`, `IntEventChannel`, `FloatEventChannel` **[done]**; `ScoreAward` + `ScoreAwardEventChannel`, `EnemyKilledEvent` + `EnemyKilledEventChannel`, `PrisonerRescuedEvent` + `PrisonerRescuedEventChannel`, `AmmoState` + `AmmoEventChannel`, `ShakeRequest` + `CameraShakeEventChannel` |
| `Core/StateMachine` | `IState`, `StateMachine` **[done]**; `Countdown` C# struct |
| `Core/Services` | `ServiceRegistry` **[done]**; `Bootstrapper` C# static, `SystemsRoot` MB, `ITimeService`, `TimeScaleModel` C#, `TimeService` MB, `ISceneLoader`, `SceneLoader` MB, `ICameraBounds` |
| `Core/Input` | `IPlayerInput`, `ISystemInput`, `InputActionNames` C# static, `InputReader` MB |
| `Core/Physics` | `Layers` C# static (indices + masks), `PhysicsBuffers` C# static (shared query arrays) |
| `Core/Visuals` | `ICharacterView`, `AnimatorCharacterView` MB, `AnimParams` C# static, `BlinkEffect` MB |
| `Player` (`MetalSlugX.Player`) | `PlayerData` SO, `MotorInput` / `MotorOutput` structs, `PlatformerMotorModel` C#, `AimDirection` enum, `AimResolver` C# static, `PlayerController` MB, `PlayerCombat` MB, `PlayerLifecycle` MB, `PlayerLoadout` C# |
| `Weapons` (`MetalSlugX.Weapons`) | `WeaponData`, `ProjectileData`, `ExplosionData`, `ThrowableData` SOs, `SpreadMode` enum, `WeaponInventory` C#, `FireCooldown` C#, `SpreadPattern` C# static, `MeleeDecision` C# static, `ProjectileMotion` C#, `ProjectileHitRule` C# static, `IProjectileFactory`, `ProjectileFactory` MB, `Projectile` MB, `Explosion` MB, `WeaponHolder` MB, `MeleeAttack` MB, `GrenadeThrower` MB |
| `Enemies` (`MetalSlugX.Enemies`) | `EnemyData` SO (abstract), `RiflemanData`, `GrenadierData`, `GatlingCartData` SOs, `IEnemyContext`, `EnemyActor` MB, `Ballistics` C# static, `SpawnKind` enum, `EnemySpawnRules` C#, `EnemySpawnRequest` struct, `IEnemySpawner`, `EnemySpawner` MB, `SpawnPoint` MB; brains: `RiflemanBrain`, `GrenadierBrain`, `GatlingCartBrain` MBs; states (C#, one per file): `EnemyAdvanceState`, `EnemyTelegraphState`, `EnemyCooldownState`, `EnemyDeadState`, `RiflemanFireState`, `GrenadierThrowState`, `GatlingBurstState`, `DoorEntryState` |
| `Enemies/Boss` (`MetalSlugX.Enemies`) | `BossData` SO, `BossPhaseData` struct, `BossAttack` enum, `BossModel` C#, `IBossContext`, `ScarabCrusherBrain` MB; states: `BossIntroState`, `BossIdleState`, `BossChargeState`, `BossShellsState`, `BossSprayState`, `BossArmourBreakState`, `BossDeathState` |
| `Pickups` (`MetalSlugX.Pickups`) | `PickupKind` enum, `PickupData` SO, `IPickupReceiver`, `PickupApplier` C# static, `Pickup` MB, `PrisonerData` SO, `PrisonerModel` C#, `Prisoner` MB, `DestructibleData` SO, `Destructible` MB |
| `Level` (`MetalSlugX.Level`) | `MissionData` SO, `CheckpointTracker` C#, `Checkpoint` MB, `SafeSpawnMarker` MB, `RespawnResolver` C# static, `WaveDefinition` / `WaveEntry` [Serializable], `EncounterModel` C#, `EncounterZone` MB, `KillZone` MB, `StageDirector` MB, `IStageContext`, `ParallaxLayer` MB |
| `Camera` (`MetalSlugX.Cameras`) | `CameraData` SO, `ForwardCameraModel` C#, `ShakeModel` C#, `CameraRig` MB, `ScreenShake` MB |
| `Game` (`MetalSlugX.Game`) - new top folder | `GameRules`, `ScoringRules` SOs, `GameSession` C#, `IGameSession`, `ExtraLifeTracker` C#, `AccuracyTracker` C#, `TallyCalculator` C# + `TallyResult` struct, `HighScoreEntry` struct, `HighScoreTable` C#, `IHighScoreStore`, `PlayerPrefsHighScoreStore` C#, `NameEntryModel` C#, `ContinueModel` C#, `GameFlowState` enum, `GameFlowMachine` C#, `IGameFlowHost`, `GameFlowController` MB, `GameSessionBridge` MB |
| `Audio` (`MetalSlugX.Audio`) | `AudioCue` SO, `AudioCueRequest` struct, `AudioCueEventChannel` SO, `MusicEventChannel` SO, `VolumeModel` C#, `ISettingsStore`, `PlayerPrefsSettingsStore` C#, `IAudioService`, `AudioService` MB |
| `UI` (`MetalSlugX.UI`) | `HudView`, `GoArrowView`, `BannerView`, `TitleScreenView`, `OptionsView`, `PauseMenuView`, `ContinueView`, `TallyView`, `NameEntryView`, `HighScoreView`, `ScorePopup` (pooled), `FlowOverlay` (implements `IFlowView`), `IFlowView` |
| `Vehicles` | none (Later) |

### 2.2 Editor files (`Assets/_Project/Scripts/Editor/`, namespace `MetalSlugX.EditorTools`)
| File | Purpose |
|---|---|
| `Builders/BuildMenu.cs` | `[MenuItem("MetalBlitz/Build/...")]` entries calling the builders below; also `BuildAll()`. |
| `Builders/ProjectSetupBuilder.cs` | Layers, sorting layers, 2D collision matrix, fixed timestep, input-action changes, build scene list, TMP essentials import. |
| `Builders/PlaceholderArtBuilder.cs` | Generates flat-colour placeholder sprites (PNG via `Texture2D.EncodeToPNG`, imported as Sprite, 32 PPU, Point filter). |
| `Builders/DataAssetBuilder.cs` | Creates/updates every SO instance in section 4 with the tuning values (idempotent: load-or-create, then set fields through `SerializedObject`). |
| `Builders/AnimatorBuilder.cs` | Creates the base Animator Controllers with the parameter sets from section 3.10 and placeholder states. |
| `Builders/PrefabBuilder.cs` | Builds all prefabs in section 8 (components, layers, colliders, references to data assets). |
| `Builders/SceneBuilder.cs` | Builds `Title.unity` and `Stage1_Medina.unity` greybox from the layout table in section 8.4. |
| `Builders/BuilderUtil.cs` | Load-or-create helpers, `SetLayerRecursively`, `AssignField(Object, string, Object)` via `SerializedObject`. |
| `Validation/ProjectValidator.cs` | `MetalBlitz/Validate` - checks data assets non-null, prefabs reference data, scenes contain required objects; returns error count (used by agents). |

Agent entry points (outside `Assets/`, versioned): `AgentScripts/Build.cs` with
`public static class Build { public static int Setup(); Data(); Art(); Animators(); Prefabs(); Scenes(); All(); Validate(); }`,
each a one-line call into `MetalSlugX.EditorTools.*Builder`. Run with
`unity command script run --file AgentScripts/Build.cs --entry Build.All`.
Builders must be **idempotent** (re-running updates in place, never duplicates) and return the number
of errors (0 = success), logging each created/updated asset path.

### 2.3 Test files
`Assets/_Project/Tests/EditMode/<Feature>/<Subject>Tests.cs` (namespace `MetalSlugX.Tests.EditMode.<Feature>`),
`Assets/_Project/Tests/PlayMode/<Feature>/<Subject>PlayTests.cs` (namespace `MetalSlugX.Tests.PlayMode.<Feature>`),
shared fakes in `Tests/EditMode/Fakes/` and `Tests/PlayMode/Support/` (`PlayTestScope` that destroys the
Systems root and clears `ServiceRegistry` in SetUp/TearDown). Already present: `Tests/EditMode/Core/CoreSmokeTests.cs` **[done]**.

---

## 3. Classes & interfaces

Signatures are the contract; private details are free. All serialized fields are
`[SerializeField] private`, camelCase in data assets (designer-facing), `_camelCase` in MBs; expose
read-only properties. Every MB null-checks its serialized references in `Awake` with
`Debug.LogError(..., this)`.

### 3.1 Core

**Physics constants**
```csharp
public static class Layers   // MetalSlugX.Core - indices must match ProjectSetupBuilder
{
    public const int Ground = 6, Platform = 7, Player = 8, Enemy = 9, Pickup = 10, Prisoner = 11,
                     Destructible = 12, LevelTrigger = 13, Body = 14, Projectile = 15;
    public static readonly LayerMask PlayerShotMask;     // Ground|Enemy|Destructible|Prisoner
    public static readonly LayerMask PlayerBlastMask;    // Enemy|Destructible
    public static readonly LayerMask PlayerMeleeMask;    // Enemy|Destructible|Prisoner
    public static readonly LayerMask EnemyShotMask;      // Ground|Player
    public static readonly LayerMask EnemyBlastMask;     // Player
    public static readonly LayerMask GroundMask;         // Ground|Platform
    public static ContactFilter2D Filter(LayerMask mask, bool useTriggers = true);
}
public static class PhysicsBuffers { public static readonly Collider2D[] Colliders = new Collider2D[32];
                                     public static readonly RaycastHit2D[] Hits = new RaycastHit2D[8]; }
```
(`ProjectileData`/`ExplosionData` carry their own `LayerMask` fields defaulted from these by the builder,
so designers can change them without code.)

**HealthModel / Health / Hurtbox**
```csharp
public sealed class HealthModel                       // C#, EditMode-testable
{
    public HealthModel(float max, Team team);
    public float Current { get; } public float Max { get; } public Team Team { get; }
    public bool IsAlive { get; } public bool IsInvulnerable { get; }
    public event Action<DamageInfo> Damaged; public event Action<DamageInfo> Died;
    public DamageResult Apply(in DamageInfo info);    // Ignored if !IsAlive, info.SourceTeam == Team (non-Neutral),
                                                      // or invulnerable && !info.IgnoresInvulnerability
    public void SetInvulnerable(float seconds);       // max(remaining, seconds)
    public void Tick(float dt);                       // counts invulnerability down
    public void Reset(float? max = null);             // full HP, clears invulnerability
    public float Normalized { get; }                  // Current / Max
}
[DisallowMultipleComponent]
public sealed class Health : MonoBehaviour, IDamageable   // thin adapter; Update -> _model.Tick(Time.deltaTime)
{
    [SerializeField, Min(0.1f)] private float maxHealth = 1f;   // overwritten by Configure() from data
    [SerializeField] private Team team = Team.Enemy;
    public HealthModel Model { get; }
    public void Configure(float max, Team team);              // called by owners (EnemyActor, Destructible, player)
    // IDamageable forwards to Model.Apply; raises C# events Damaged/Died (DamageInfo)
}
[RequireComponent(typeof(Collider2D))]
public sealed class Hurtbox : MonoBehaviour
{
    [SerializeField] private MonoBehaviour receiver;          // must implement IDamageable (Health, Prisoner)
    [SerializeField, Min(0f)] private float damageMultiplier = 1f;  // boss weak spot sets 1.5 at runtime
    public IDamageable Receiver { get; }
    public void SetMultiplier(float m);
    public DamageResult Hit(in DamageInfo info);              // info.WithAmount(info.Amount * multiplier) -> Receiver
    // OnEnable: HurtboxRegistry.Register(collider, this); OnDisable: Unregister
}
public static class HurtboxRegistry   // Dictionary<Collider2D, Hurtbox>; alloc-free lookup in hit paths
{ public static bool TryGet(Collider2D c, out Hurtbox h); internal static void Register(...); internal static void Unregister(...);
  [RuntimeInitializeOnLoadMethod(SubsystemRegistration)] static void Reset(); }
public sealed class HitFlash : MonoBehaviour   // 0.05 s flash; listens to Health.Damaged
{ [SerializeField] SpriteRenderer[] renderers; [SerializeField] Material flashMaterial; [SerializeField, Min(0f)] float duration = 0.05f; }
```
HitFlash: swap `sharedMaterial` to `flashMaterial` (solid-white sprite material made by the 2D specialist)
for `duration`, then restore; if `flashMaterial` is null, tint `color` to `new Color(1, 0.4f, 0.4f)` instead.

**Pooling**
```csharp
public abstract class PooledObject : MonoBehaviour, IPoolable
{
    public bool IsSpawned { get; private set; }
    internal void BindPool(Action<PooledObject> release);
    public void ReturnToPool();                  // guarded by IsSpawned (no double release); if unbound -> Destroy
    public virtual void OnSpawned()  { IsSpawned = true; }
    public virtual void OnDespawned(){ IsSpawned = false; }
}
public interface IPoolService
{
    T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : PooledObject;
    void Prewarm(PooledObject prefab, int count, int max);
    void ReleaseAll();                                   // scene teardown / mission restart
}
[DefaultExecutionOrder(-200)] // registers IPoolService in Awake before scene consumers' Start
public sealed class PoolService : MonoBehaviour, IPoolService
{ [SerializeField] private PoolPrewarmData prewarm; }   // Dictionary<PooledObject, ComponentPool<PooledObject>> keyed by prefab
[CreateAssetMenu(menuName = "MetalSlugX/Core/Pool Prewarm")]
public sealed class PoolPrewarmData : ScriptableObject { [Serializable] public struct Entry { public PooledObject prefab; public int prewarm; public int max; } [SerializeField] Entry[] entries; public IReadOnlyList<Entry> Entries { get; } }
```
`PoolService` lives in the **stage scene** (pooled objects die with the scene; no cross-scene leaks).
Unknown prefabs passed to `Spawn` get a pool on first use (prewarm 4, max 64) plus a one-time warning.

**Event payloads** (readonly structs, each with a matching `EventChannel<T>` subclass with
`[CreateAssetMenu(menuName = "MetalSlugX/Events/<Name>")]`):
```csharp
public readonly struct ScoreAward { public readonly int Points; public readonly Vector2 Position; }
public readonly struct EnemyKilledEvent { public readonly int Score; public readonly Vector2 Position; public readonly bool ByMelee; public readonly bool AwardScore; }
public readonly struct PrisonerRescuedEvent { public readonly string DisplayName; public readonly Vector2 Position; public readonly int Points; }
public readonly struct AmmoState { public readonly string WeaponName; public readonly int Ammo; public readonly bool Infinite; }
public readonly struct ShakeRequest { public readonly float Amplitude; public readonly float Duration; }
```
(+ constructors.) Channel asset list: section 4.6.

**Countdown**
```csharp
public struct Countdown { public float Remaining { get; } public bool IsRunning { get; }
  public void Start(float seconds); public bool Tick(float dt); /* true on the tick it reaches 0 */ public void Stop(); }
```

**Services**
```csharp
public static class Bootstrapper
{
    // [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]: if no SystemsRoot exists, Instantiate Resources.Load<SystemsRoot>("Systems"),
    // DontDestroyOnLoad. Works when pressing Play in any scene.
}
[DefaultExecutionOrder(-1000)] // must register services before any scene object runs
public sealed class SystemsRoot : MonoBehaviour
{
    public static SystemsRoot Instance { get; }        // reset in SubsystemRegistration
    // Awake: registers ITimeService, ISceneLoader, IPlayerInput, ISystemInput, IAudioService, IGameSession,
    // IHighScoreStore, ISettingsStore from its child components / plain instances. OnDestroy: unregisters.
    public static void DestroyForTests();              // PlayMode tests: destroy + ServiceRegistry.Clear()
}
public interface ITimeService { bool IsPaused { get; } void SetPaused(bool paused); void HitStop(float seconds); }
public sealed class TimeScaleModel   // C#: TimeScale = paused ? 0 : (hitStopRemaining > 0 ? 0 : 1); Tick(unscaledDt)
{ public float TimeScale { get; } public bool IsPaused { get; } public void SetPaused(bool p); public void HitStop(float s); public void Tick(float unscaledDt); }
[DefaultExecutionOrder(-500)] public sealed class TimeService : MonoBehaviour, ITimeService
{ /* the ONLY writer of Time.timeScale; Update: _model.Tick(Time.unscaledDeltaTime); Time.timeScale = _model.TimeScale */ }
public interface ISceneLoader { bool IsLoading { get; } void Load(string sceneName, Action onLoaded = null); }
public sealed class SceneLoader : MonoBehaviour, ISceneLoader   // SceneManager.LoadSceneAsync(Single); Awaitable-based
public interface ICameraBounds { Rect View { get; } bool IsOnScreen(Vector2 p, float margin = 0f); float LeftEdge { get; } float RightEdge { get; } }
```
HitStop is ignored while paused; pausing clears pending hit-stop.

**Input**
```csharp
public interface IPlayerInput
{
    Vector2 Move { get; }               // read in Update
    bool JumpHeld { get; } bool FireHeld { get; }
    bool ConsumeJumpPressed(); bool ConsumeFirePressed(); bool ConsumeGrenadePressed(); // edge-latched, cleared on read
    bool Enabled { get; set; }          // false during death/respawn/cutscenes/menus
}
public interface ISystemInput
{
    event Action StartPressed; event Action PausePressed; event Action CancelPressed; event Action GamepadLost;
    Vector2 Navigate { get; }           // UI navigation for NameEntry (repeat handled by NameEntryView)
    event Action SubmitPressed;
}
public static class InputActionNames  // string constants; the only place action names appear
{ public const string PlayerMap = "Player", Move = "Move", Jump = "Jump", Attack = "Attack", Grenade = "Grenade";
  public const string SystemMap = "System", Start = "Start", Pause = "Pause"; public const string UiMap = "UI", Submit = "Submit", Cancel = "Cancel", Navigate = "Navigate"; }
[DefaultExecutionOrder(-100)] // samples input before Player/UI Update
public sealed class InputReader : MonoBehaviour, IPlayerInput, ISystemInput
{
    [SerializeField] private InputActionAsset actions;   // null -> InputSystem.actions (project-wide = Assets/Settings/InputSystem_Actions)
    // Awake: cache InputAction refs via FindAction(map/name, throwIfNotFound: true). OnEnable: enable Player, System, UI maps,
    // subscribe performed callbacks (latch flags). OnDisable: unsubscribe, disable. InputSystem.onDeviceChange -> Gamepad Disconnected -> GamepadLost.
}
```
No generated C# wrapper is used (avoids editing the `.inputactions.meta` importer setting).

**Visuals (swappable art)**
```csharp
public interface ICharacterView
{
    void SetFacing(int sign);                 // flips the "Rig" child (localScale.x), never the root
    void SetLocomotion(float speed, bool grounded, float verticalSpeed);
    void SetCrouch(bool on); void SetAim(int aimIndex);       // 0 fwd, 1 up, 2 down
    void SetTelegraph(bool on);                               // anim bool + "!" icon + flash
    void PlayAttack(int attackId); void PlayMelee(); void PlayThrow();
    void PlayDeath(int variant); void SetPhase(int phase); void SetPanic(bool on);
    void ResetView();
}
public sealed class AnimatorCharacterView : MonoBehaviour, ICharacterView
{
    [SerializeField] private Animator animator; [SerializeField] private Transform rig;
    [SerializeField] private GameObject telegraphIcon;      // optional
    [SerializeField] private AnimatorOverrideController overrideController; // optional art swap
    // Only sets parameters that exist (cache a HashSet<int> of parameter hashes in Awake) -> no warnings with partial controllers.
}
public static class AnimParams { public static readonly int Speed, Grounded, VelocityY, Crouch, Aim, Fire, Melee, Throw, Telegraph, Attack, AttackId, Dead, DeathVariant, Phase, Panic; } // Animator.StringToHash
public sealed class BlinkEffect : MonoBehaviour { public void Blink(float seconds, float hz = 15f); } // toggles SpriteRenderer.enabled; unscaled? no: scaled time
```
Data assets may also carry an optional `AnimatorOverrideController` (`PlayerData`, `EnemyData`,
`BossData`) applied by the owner in `Awake` - so art swaps need no code and no prefab edit.

### 3.2 Player (`MetalSlugX.Player`)

```csharp
[CreateAssetMenu(menuName = "MetalSlugX/Player/Player Data")]
public sealed class PlayerData : ScriptableObject   // fields: section 4.1
public readonly struct MotorInput { public readonly float MoveX; public readonly bool Crouch; public readonly bool JumpPressed; public readonly bool JumpHeld; public readonly bool Grounded; }
public readonly struct MotorOutput { public readonly Vector2 Velocity; public readonly bool Jumped; public readonly bool Crouching; public readonly int Facing; }
public sealed class PlatformerMotorModel
{
    public PlatformerMotorModel(PlayerData data);   // or the raw numbers (ctor overload for tests)
    public int Facing { get; }                       // +1 / -1, flips with MoveX sign (|x| > 0.2)
    public MotorOutput Step(in MotorInput input, Vector2 currentVelocity, float dt);
    // - coyote timer: refreshed while grounded, counts down otherwise (0.1 s)
    // - jump buffer: set on JumpPressed (0.12 s), consumed when (grounded || coyote > 0) -> vy = jumpVelocity
    // - variable height: when !JumpHeld && vy > 0 && the jump was player-initiated -> vy *= jumpCutMultiplier (once per jump)
    // - crouch: grounded && Crouch -> vx = 0, Crouching = true; airborne crouch = aim down, no crouch
    // - vx = MoveX(sign, deadzone 0.2) * runSpeed; vy clamped to >= -maxFallSpeed. Gravity is applied by Rigidbody2D, not here.
}
public enum AimDirection : byte { Forward = 0, Up = 1, Down = 2, CrouchForward = 3 }
public static class AimResolver
{
    public static AimDirection Resolve(Vector2 move, bool grounded, bool crouching);  // y > 0.5 -> Up; y < -0.5 && !grounded -> Down;
                                                                                    // crouching -> CrouchForward; else Forward
    public static Vector2 ToVector(AimDirection aim, int facing);                   // Up (0,1), Down (0,-1), else (facing,0)
}
public sealed class PlayerLoadout   // C#: owns WeaponInventory + grenades, implements IPickupReceiver
{
    public PlayerLoadout(WeaponData pistol, ThrowableData grenade);
    public WeaponInventory Weapons { get; } public int Grenades { get; }
    public bool TryUseGrenade(); public void AddGrenades(int n); public void ResetForRespawn(); // pistol only, grenades = start (10)
    public event Action<int> GrenadesChanged;
}
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerData data;
    [SerializeField] private ContactFilter2D groundFilter;   // builder: Layers.GroundMask, normal angle 45..135, useTriggers false
    [SerializeField] private AnimatorCharacterView view;
    public int Facing { get; } public bool IsGrounded { get; } public bool IsCrouching { get; } public AimDirection Aim { get; }
    public void SetControlEnabled(bool enabled);
    public void Teleport(Vector2 position);                  // used by respawn (rb.position, zero velocity)
    public void BeginWalkIn(float seconds);                  // auto-move right at runSpeed, input ignored
    // Awake: cache rb/collider, rb.gravityScale = data.Gravity / |Physics2D.gravity.y|, apply standing collider size.
    // Update: read IPlayerInput -> latch; FixedUpdate: grounded = rb.IsTouching(groundFilter); model.Step(...);
    //         rb.linearVelocity = out.Velocity; crouch collider swap; clamp x to [cam.Left+0.4, cam.Right-0.4] (ICameraBounds).
}
public sealed class PlayerCombat : MonoBehaviour   // shooting/knife/grenade orchestration
{
    [SerializeField] private PlayerData data; [SerializeField] private WeaponData pistol; [SerializeField] private ThrowableData grenade;
    [SerializeField] private WeaponHolder weaponHolder; [SerializeField] private MeleeAttack melee; [SerializeField] private GrenadeThrower thrower;
    [SerializeField] private Transform muzzleForward, muzzleUp, muzzleDown, muzzleCrouch; // under Rig
    [SerializeField] private IntEventChannel grenadesChanged; [SerializeField] private AmmoEventChannel ammoChanged;
    public PlayerLoadout Loadout { get; }
    // Update (when control enabled & alive): fire held/pressed -> if MeleeDecision says knife -> melee.Slash() else weaponHolder.TryFire(...)
    //   grenade pressed && !melee.IsBusy && Loadout.TryUseGrenade() -> thrower.Throw(...)
}
public sealed class PlayerLifecycle : MonoBehaviour   // death / respawn / invulnerability
{
    [SerializeField] private PlayerData data; [SerializeField] private Health health; [SerializeField] private PlayerController controller;
    [SerializeField] private PlayerCombat combat; [SerializeField] private BlinkEffect blink; [SerializeField] private AnimatorCharacterView view;
    [SerializeField] private VoidEventChannel playerDied, playerRespawned; [SerializeField] private AudioCueEventChannel sfx; [SerializeField] private AudioCue deathCue;
    public bool IsAlive { get; }
    public void Respawn(Vector2 position);   // called by StageDirector: Teleport, Loadout.ResetForRespawn, health.Reset, invuln 2.5 s, blink, walk-in 0.4 s
}
```
`PlayerController` does **not** use `Rigidbody2D` gravity tricks for the jump cut; it multiplies `vy`
once. Physics: Dynamic body, Interpolate, Continuous, freeze Z rotation, `PhysicsMaterial2D` friction 0.

### 3.3 Weapons (`MetalSlugX.Weapons`)

```csharp
public enum SpreadMode : byte { None, Random, Fan }
public sealed class WeaponInventory   // C#: 1 special slot + infinite pistol
{
    public WeaponInventory(WeaponData pistol);
    public WeaponData Current { get; }  public int Ammo { get; }  public bool IsInfinite { get; }
    public event Action Changed;
    public void Pickup(WeaponData weapon, int amount);   // different weapon -> replace with amount (clamped to cap);
                                                         // same weapon -> Ammo = min(cap, Ammo + amount); pistol pickup ignored
    public bool TryConsume();                            // pistol: true always; special: Ammo-- ; when it hits 0 -> revert to pistol, raise Changed
    public void ResetToPistol();
}
public sealed class FireCooldown   // C#: fixed-rate auto fire, frame-rate independent
{
    public FireCooldown(float shotsPerSecond);
    public void SetRate(float shotsPerSecond);
    public int Tick(float dt, bool triggerHeld, bool triggerPressed);  // returns shots this frame (0..n); first press fires immediately;
                                                                        // timer -= dt; while held && timer <= 0 { shots++; timer += interval } ; if !held timer = max(timer, 0)
}
public static class SpreadPattern
{
    public static int Fill(Vector2 baseDir, int count, float spreadDeg, SpreadMode mode, System.Random rng, Vector2[] results);
    // Fan: evenly spaced from -spread..+spread (count 5, 12 deg -> -12,-6,0,6,12). Random: each in [-spread,+spread]. None: baseDir.
}
public static class MeleeDecision
{
    public static bool ShouldKnife(bool targetInRange, bool meleeOnCooldown);   // targetInRange && !cooldown
}
public sealed class ProjectileMotion   // C#: integrates one projectile; EditMode-testable
{
    public ProjectileMotion(Vector2 position, Vector2 velocity, float gravity, float maxRange, int maxBounces, float restitution, float fuseAfterBounce, float lifetime);
    public Vector2 Position { get; } public Vector2 Velocity { get; } public float Travelled { get; } public int Bounces { get; }
    public Vector2 Step(float dt);                  // returns displacement for this step (used for the sweep), advances fuse/lifetime
    public bool OnGroundContact(Vector2 normal);    // true -> explode/despawn now; false -> bounced (reflect * restitution, start fuse)
    public bool IsExpired { get; }                  // range exceeded, lifetime over, or fuse elapsed
}
public static class ProjectileHitRule
{   // decides what a sweep hit means; pure so it is testable
    public enum Outcome : byte { Ignore, Damage, Bounce, Stop }
    public static Outcome Classify(int hitLayer, bool hasHurtbox, Team hurtboxTeam, Team shooter, bool isBallistic);
}
public interface IProjectileFactory
{
    Projectile Fire(ProjectileData data, Vector2 origin, Vector2 direction, Team team, GameObject owner, bool countsForAccuracy);
    Projectile Lob(ProjectileData data, Vector2 origin, Vector2 velocity, Team team, GameObject owner);
    Explosion Explode(ExplosionData data, Vector2 position, Team team, GameObject owner, bool countsForAccuracy = false, Projectile source = null);
    void SpawnVfx(PooledObject prefab, Vector2 position, int facing = 1);
}
public sealed class ProjectileFactory : MonoBehaviour, IProjectileFactory   // stage scene; uses IPoolService; registered as scene service
{ [SerializeField] private VoidEventChannel playerShotFired; }               // raised once per counted projectile

public sealed class Projectile : PooledObject
{
    [SerializeField] private SpriteRenderer spriteRenderer; [SerializeField] private TrailRenderer trail; // optional
    public void Launch(ProjectileData data, Vector2 origin, Vector2 velocity, Team team, GameObject owner, bool countsForAccuracy);
    // FixedUpdate: disp = _motion.Step(dt); n = Physics2D.CircleCast(pos, data.Radius, dir, filter(data.HitMask), PhysicsBuffers.Hits, disp.magnitude);
    //   iterate hits in distance order: HurtboxRegistry.TryGet -> ProjectileHitRule -> Hurtbox.Hit(info) ; pierce counter; ground -> bounce/stop
    //   on first successful damage with countsForAccuracy -> raise playerShotHit once.
    //   data.Explosion != null -> factory.Explode at impact point. Out of camera view by > 1 u, or IsExpired -> ReturnToPool.
    // Rotation: transform.right = velocity.normalized (only for visuals).
}
public sealed class Explosion : PooledObject
{
    [SerializeField] private ParticleSystem particles; [SerializeField] private SpriteRenderer flash;
    public void Detonate(ExplosionData data, Team team, GameObject owner, bool countsForAccuracy, Action onHitCounted);
    // OverlapCircle(pos, data.Radius, filter(data.DamageMask), PhysicsBuffers.Colliders) -> dedupe receivers with a reused HashSet<IDamageable>
    // -> Hurtbox.Hit(new DamageInfo(data.Damage, dir, owner, team, Explosion)); raise shake, sfx; ReturnToPool after data.VfxDuration.
}
public sealed class WeaponHolder : MonoBehaviour
{
    [SerializeField] private AudioCueEventChannel sfx; [SerializeField] private PooledObject casingPrefab;
    public int TryFire(WeaponInventory inv, FireCooldown cd, bool held, bool pressed, Vector2 origin, Vector2 dir, float dt); // returns projectiles spawned
    // per shot: inv.TryConsume(); SpreadPattern.Fill; factory.Fire(...) per pellet (countsForAccuracy true); muzzle flash, casing, cue
}
public sealed class MeleeAttack : MonoBehaviour
{
    [SerializeField] private Vector2 boxSize = new(1.0f, 1.2f); [SerializeField] private Vector2 boxOffset = new(0.5f, 0.7f); // x * facing
    [SerializeField] private LayerMask detectMask; [SerializeField] private LayerMask hitMask;  // builder: Enemy|Destructible ; + Prisoner
    public bool IsBusy { get; } public bool OnCooldown { get; }
    public bool HasTargetInRange(int facing);       // OverlapBox(detectMask) count > 0 with a Hurtbox of another team
    public int Slash(int facing, float damage, float duration); // damage immediately to all hurtboxes in box (dedupe), DamageKind.Melee; busy = duration
}
public sealed class GrenadeThrower : MonoBehaviour
{
    [SerializeField] private Transform throwOrigin;
    public void Throw(ThrowableData data, int facing, Team team);   // velocity = (cos a * facing, sin a) * data.ThrowSpeed ; factory.Lob(...)
}
```
Knife edge case: decision is taken at press time; damage is applied immediately at press, so "enemy
leaves range during windup" cannot cancel it. Knife blocks gun fire and grenade throws while `IsBusy` (0.3 s).

### 3.4 Enemies (`MetalSlugX.Enemies`)

```csharp
public abstract class EnemyData : ScriptableObject
{   // common fields: section 4.3. public EnemyActor Prefab { get; } (prefab with the matching brain)
}
public sealed class RiflemanData : EnemyData   { /* stopDistance, telegraph, cooldown, bullet ProjectileData, muzzle height */ }
public sealed class GrenadierData : EnemyData  { /* aggroRange, windup, cooldown, grenade ProjectileData, flightTime */ }
public sealed class GatlingCartData : EnemyData{ /* aggroRange, spinUp, volleys, volleyDuration, shotsPerSecond, volleyGap, cooldown, bullet */ }

public interface IEnemyContext          // everything a state may read or do; EnemyActor implements, tests fake it
{
    Vector2 Position { get; } int Facing { get; } bool IsGrounded { get; }
    Vector2 PlayerPosition { get; } bool PlayerAlive { get; }
    bool IsOnScreen(float margin);
    void MoveHorizontal(float speed);   // signed u/s, 0 = stop
    void Face(int sign);
    void FireProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 direction);
    void LobProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 velocity);
    ICharacterView View { get; } float Gravity { get; }
}
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public sealed class EnemyActor : PooledObject, IEnemyContext
{
    [SerializeField] private AnimatorCharacterView view; [SerializeField] private Collider2D bodyCollider;
    [SerializeField] private EnemyKilledEventChannel enemyKilled; [SerializeField] private ScoreAwardEventChannel scoreAward;
    public EnemyData Data { get; } public Health Health { get; }
    public event Action<EnemyActor> Despawned;            // EnemySpawner / EncounterModel tracking
    public void Initialize(EnemyData data, SpawnKind kind); // Health.Configure(data.MaxHp, Team.Enemy); brain.Begin(kind)
    public void Kill(bool awardScore);                     // boss-defeat sweep (I-9)
    // On death: layer -> Body (stops being hit), raise EnemyKilled (Score, ByMelee = info.Kind == Melee, AwardScore), PlayDeath(random variant 0..2),
    // ReturnToPool after data.CorpseSeconds (1.5). Despawn also if > 6 u left of the camera's left edge (alive or dead).
}
// Brains: MB on the prefab, build the FSM in Initialize/Begin, tick it in Update/FixedUpdate. One file each.
public sealed class RiflemanBrain : MonoBehaviour   // [SerializeField] RiflemanData data (assigned on prefab); exposes StateMachine Machine
public sealed class GrenadierBrain : MonoBehaviour
public sealed class GatlingCartBrain : MonoBehaviour

public static class Ballistics
{
    public static Vector2 VelocityToHit(Vector2 from, Vector2 to, float gravity, float flightTime);
    // v = (d - 0.5 * g * t^2) / t with g = (0, -gravity)
}
public enum SpawnKind : byte { OffScreen, Door, Placed }
public readonly struct EnemySpawnRequest { public readonly EnemyData Data; public readonly SpawnPoint Point; public readonly float Delay; public readonly Action<EnemyActor> OnSpawned; }
public sealed class EnemySpawnRules
{
    public EnemySpawnRules(int maxLive, float minPlayerDistance, float offscreenMargin);   // 8, 3, 1
    public bool CanSpawn(SpawnKind kind, Vector2 spawnPos, Vector2 playerPos, Rect cameraView, int liveCount);
    public Vector2 ResolveOffscreenPosition(int side, float y, Rect cameraView);           // x = edge + side * (margin + 0.5)
}
public interface IEnemySpawner
{
    int LiveCount { get; }
    void Request(in EnemySpawnRequest request);   // queued; spawned when rules allow (retried every frame, FIFO)
    void KillAll(bool awardScore);
    void CancelPending();
}
public sealed class EnemySpawner : MonoBehaviour, IEnemySpawner   // stage scene; [SerializeField] GameRules rules
public sealed class SpawnPoint : MonoBehaviour
{ [SerializeField] SpawnKind kind; [SerializeField, Range(-1, 1)] int side = 1; [SerializeField] Transform doorVisual; // optional
  public SpawnKind Kind { get; } public int Side { get; } public Vector2 Position { get; } }
```

**Enemy state machines** (states take `IEnemyContext` + data in the ctor; transitions decided in `Tick`).
`Dead` is entered from any state by the brain when `Health.Died` fires.
```
Rifleman:  [DoorEntry 0.5 s if Door] -> Advance --(|dx| <= stopDistance(7) && onScreen(0.5))--> Telegraph(0.5 s, face player, View.SetTelegraph(true))
           -> Fire (1 bullet, horizontal, facing, muzzle (0.5, 0.9)) -> Cooldown(2.0 s; if |dx| > stopDistance + 1 -> Advance) -> Telegraph ...
           Advance: MoveHorizontal(sign(dx) * 2.5); stop & Telegraph only when on screen.
Grenadier: [DoorEntry] -> Idle --(|dx| <= aggroRange(12) && onScreen(0.5) && cooldown done)--> Telegraph(1.2 s windup)
           -> Throw (Ballistics.VelocityToHit(muzzle, playerPos at throw time, gravity 20, flightTime 1.0)) -> Cooldown(3.0 s) -> Idle
Gatling:   Idle --(|dx| <= aggroRange(12) && onScreen(0))--> Telegraph(1.0 s spin-up flash)
           -> Burst: 3 volleys x 0.5 s at 8 shots/s (4 bullets per volley, aim re-computed at each volley start toward player chest),
              gap 0.3 s between volleys -> Cooldown(2.5 s) -> Idle
Any:       Health.Died -> Dead (stop, no attacks, death anim, release after CorpseSeconds)
```
`EnemyTelegraphState` is shared: ctor `(IEnemyContext ctx, float duration, Func<IState> next)`; it
guarantees no projectile can be created until `duration` has elapsed (AC-10). Durations come from data;
`DataAssetBuilder` + `ProjectValidator` reject telegraphs < 0.5 s (enemies) / < 0.6 s (boss).

### 3.5 Boss (`MetalSlugX.Enemies`, folder `Enemies/Boss`)

```csharp
public enum BossAttack : byte { Charge, Shells, Spray, Summon }
[Serializable] public struct BossPhaseData { public float attackInterval, chargeSpeed, telegraph, shellMarkerLead, weakSpotMultiplier, recoverTime; }
public sealed class BossModel   // C#: HP -> phase, attack schedule, summon timer
{
    public BossModel(BossData data, System.Random rng);
    public int Phase { get; }                            // 1: hp > 60 %, 2: hp > 30 %, 3: else
    public BossPhaseData PhaseData { get; }
    public bool IsPanicking { get; }                     // hp <= 10 %
    public event Action<int> PhaseChanged;
    public void OnHealthChanged(float normalized);       // updates Phase / Panic, raises PhaseChanged once per threshold
    public BossAttack NextAttack();                      // P1: Charge, Shells alternate. P2: Charge, Shells, Spray cycle. P3: Charge -> Spray chained, then Shells
    public bool TickSummon(float dt);                    // phase >= 2: true every summonInterval (15 s) -> summon 2 Riflemen
    public float WeakSpotMultiplier { get; }             // PhaseData.weakSpotMultiplier
}
public interface IBossContext : IEnemyContext
{
    float ArenaMinX { get; } float ArenaMaxX { get; }
    void SetContactDamage(bool on);                      // enables the charge contact box (OverlapBox each FixedUpdate, DamageKind.Contact)
    void SetWeakSpotActive(bool active, float multiplier);
    void ShowShellMarker(Vector2 groundPoint, float seconds);
    void SummonRiflemen(int count);                      // IEnemySpawner.Request with the arena's Door spawn points
    void SetInvulnerable(bool on);
}
public sealed class ScarabCrusherBrain : MonoBehaviour, IBossContext  // on the boss prefab, with Health, Hurtbox(body), Hurtbox(weak spot, disabled)
{ [SerializeField] BossData data; [SerializeField] Hurtbox bodyHurtbox, weakSpotHurtbox; [SerializeField] Vector2 contactBoxSize = new(3f, 2f);
  [SerializeField] PooledObject shellMarkerPrefab; [SerializeField] Transform kraneEjectPivot; [SerializeField] VoidEventChannel bossDefeated; [SerializeField] FloatEventChannel bossHealthChanged;
  public void Begin(BossArenaInfo arena); }
```
Boss state machine:
```
Intro (2.0 s, invulnerable, walk in from x = arenaMax - 1 to arenaMax - 4, boss music, "WARNING" banner)
  -> Idle (wait PhaseData.attackInterval; face player) -> NextAttack():
     Charge: Telegraph(PhaseData.telegraph: dust + rev cue + View.SetTelegraph) -> Rush toward far arena side at chargeSpeed,
             SetContactDamage(true) -> stop at arenaEdge -/+ 2.5 -> SetContactDamage(false) -> Recover(recoverTime) -> Idle
             (P3: Recover is skipped and Spray follows immediately = "chains Charge + Spray")
     Shells: Telegraph(PhaseData.telegraph) -> 3 shells, 0.3 s apart, targets playerX + {0, -2.5, +2.5} clamped to arena;
             each: flight 1.2 s (Ballistics), marker shown at target for shellMarkerLead before impact -> Idle
     Spray:  Telegraph(PhaseData.telegraph) -> 5 bullets, Fan 60 deg centred on player direction, speed 6 -> Idle
  Summon (phase >= 2, from TickSummon, any time except Intro/ArmourBreak/Death): SummonRiflemen(2) - runs in parallel, not a state.
  PhaseChanged(3) -> ArmourBreak (1.0 s, invulnerable, armour debris VFX, SetWeakSpotActive(true, 1.5), View.SetPhase(3)) -> Idle
  Health.Died -> Death (from any state): invulnerable, stop, shake (0.5 u, 0.4 s), chain explosions every 0.25 s for 3.0 s (VFX-only
             ExplosionData), Krane eject tween to the fountain anchor, then raise BossDefeated + ScoreAward(10000).
```
Telegraph minimum: every attack begins with `EnemyTelegraphState`/boss telegraph of `PhaseData.telegraph`
(1.0 / 0.8 / 0.6 s) -> AC-16 holds by construction and is tested.

### 3.6 Pickups, prisoners, destructibles (`MetalSlugX.Pickups`)

```csharp
public enum PickupKind : byte { Weapon, Grenades, Score, ExtraLife }
public interface IPickupReceiver { void ReceiveWeapon(WeaponData w, int ammo); void ReceiveGrenades(int n); }
public static class PickupApplier
{   // pure routing; session is passed as an interface so it's testable
    public static void Apply(PickupData data, IPickupReceiver player, IGameSession session);  // Weapon/Grenades -> player; Score -> session.AddScore; ExtraLife -> session.AddLife
}
public sealed class Pickup : PooledObject   // root on layer Body (Rigidbody2D, solid circle 0.3), child trigger on layer Pickup
{ [SerializeField] SpriteRenderer spriteRenderer; [SerializeField] Rigidbody2D body;
  public void Setup(PickupData data, Vector2 popVelocity); // sprite from data; OnTriggerEnter2D (Player layer only via matrix) -> apply, score popup, cue, ReturnToPool
  public void SetupPlaced(PickupData data);                // scene-placed (gold lanterns, crates): kinematic, no pop }
public sealed class PrisonerModel   // C#
{
    public enum State : byte { Bound, Freed, Leaving, Gone }
    public PrisonerModel(PrisonerData data);
    public State Current { get; }
    public bool TryFree();       // true only from Bound (exactly once) -> caller awards points + 1 drop
    public void Tick(float dt);  // Freed (salute 1.0 s) -> Leaving (run left/off-screen) -> Gone
}
public sealed class Prisoner : MonoBehaviour, IDamageable   // Team.Neutral; TakeDamage -> TryFree -> DamageResult.Interacted
{ [SerializeField] PrisonerData data; [SerializeField] AnimatorCharacterView view; [SerializeField] Transform dropPoint;
  [SerializeField] PrisonerRescuedEventChannel rescued; [SerializeField] bool startHidden; // P5: inactive until BossDefeated
  public void ForceRescue(); }   // used by StageDirector on boss defeat (I-8)
// OnTriggerEnter2D with player (layer matrix Prisoner<->Player only) also frees.
// On free: rescued.Raise(name, pos, 500); factory spawn Pickup(data.Drop) with pop velocity (1.5 * facingAway, 5).
public sealed class Destructible : MonoBehaviour   // static, layer Destructible, Health(Team.Neutral) + Hurtbox
{ [SerializeField] DestructibleData data; [SerializeField] SpriteRenderer intact; [SerializeField] SpriteRenderer broken;
  // Health.Died -> ScoreAward(50), spawn exactly one Pickup(data.Drop), spice-cloud VFX, collider off, show broken sprite. }
```
Note: `Health` with `Team.Neutral` accepts damage from both teams; player bullets and enemy bullets
can both break stalls (stalls are cover for both). Player explosions damage it (PlayerBlastMask includes Destructible).

### 3.7 Level (`MetalSlugX.Level`)

```csharp
public sealed class CheckpointTracker { public int Current { get; } public bool Activate(int index); /* only if index > Current */ public Vector2 GetSpawn(IReadOnlyList<Vector2> points); }
public sealed class Checkpoint : MonoBehaviour   // trigger, layer LevelTrigger; [SerializeField] int index; Transform spawnPoint; SpriteRenderer lantern; AudioCue cue
public sealed class SafeSpawnMarker : MonoBehaviour   // marker only (gizmo); always above solid ground
public static class RespawnResolver
{
    public static Vector2 Resolve(Vector2 checkpointSpawn, Rect cameraView, IReadOnlyList<Vector2> safeMarkers, float edgeMargin = 1f, float dropHeight = 2f);
    // I-2: checkpoint inside [left+margin, right-margin] -> checkpoint (+dropHeight). Else right-most marker with x in [left+margin, centerX]
    //      -> marker (+dropHeight). Else (left + margin + 1, checkpointSpawn.y + dropHeight) and log a warning (level-design bug).
}
[Serializable] public sealed class WaveEntry { public EnemyData enemy; public SpawnPoint point; [Min(0)] public float delay; }
[Serializable] public sealed class WaveDefinition { public WaveEntry[] entries; }
public sealed class EncounterModel   // C#
{
    public enum State : byte { Idle, Active, Cleared }
    public EncounterModel(int waveCount, Func<int, int> entriesInWave);
    public State Current { get; } public int WaveIndex { get; } public int Alive { get; }
    public event Action<int> WaveStarted; public event Action Cleared;
    public void Start();                          // Idle -> Active, WaveStarted(0)
    public void OnSpawned(); public void OnEnemyGone();   // Alive++ / Alive--; when wave fully spawned && Alive == 0 -> next wave or Cleared (once)
    public void Restart();                        // back to wave 0 (respawn inside a locked encounter, see edge cases)
}
public sealed class EncounterZone : MonoBehaviour   // trigger (layer LevelTrigger)
{
    [SerializeField] private bool locksCamera;              // sections 2, 4, 5, 6
    [SerializeField] private float arenaCenterX;            // camera max X while locked
    [SerializeField] private WaveDefinition[] waves;
    [SerializeField] private bool isBossArena; [SerializeField] private ScarabCrusherBrain boss; // section 6 only
    [SerializeField] private VoidEventChannel encounterLocked, encounterCleared;
    public bool IsActive { get; } public void ResetForRespawn();  // despawn own live enemies, cancel pending, model.Restart()
}
public sealed class KillZone : MonoBehaviour   // trigger under pits: damages Player with DamageKind.Pit (ignores invulnerability)
public interface IStageContext { void ReportPlayerDeath(); MissionData Mission { get; } }
public sealed class StageDirector : MonoBehaviour, IStageContext
{
    [SerializeField] MissionData mission; [SerializeField] PlayerLifecycle player; [SerializeField] Checkpoint[] checkpoints;
    [SerializeField] SafeSpawnMarker[] safeMarkers; [SerializeField] EncounterZone[] encounters; [SerializeField] Prisoner finalPrisoner;
    [SerializeField] VoidEventChannel playerDied, bossDefeated, missionStarted;
    // Start: registers IStageContext; tells IGameFlow "stage ready" (GameFlowController.OnStageReady(this)).
    // On flow "respawn player": pos = RespawnResolver.Resolve(...); active locked encounter -> ResetForRespawn(); player.Respawn(pos)
    // On bossDefeated: spawner.KillAll(false); finalPrisoner.ForceRescue(); notify flow.
}
[CreateAssetMenu(menuName = "MetalSlugX/Level/Mission Data")] public sealed class MissionData : ScriptableObject // section 4.5
```

### 3.8 Camera (`MetalSlugX.Cameras`)

```csharp
public sealed class ForwardCameraModel   // C#
{
    public ForwardCameraModel(float halfWidth, float stageMinX, float stageMaxX, float lead, float followSharpness);
    public float X { get; }
    public float MaxX { get; }                                 // stage end, or lock center while locked
    public void Lock(float centerX); public void Unlock();
    public float Step(float targetX, int facing, float dt);    // desired = targetX + facing * lead; x' = lerp(x, desired, 1 - exp(-sharpness*dt));
                                                               // X = clamp(max(X, x'), stageMinX + halfWidth, MaxX)   -> never decreases
    public Rect View(float y, float halfHeight);
}
public sealed class ShakeModel { public void Add(ShakeRequest r); public Vector2 Sample(float unscaledDt, System.Random rng); } // max-amplitude wins, linear decay
[DefaultExecutionOrder(100)] // after player movement
public sealed class CameraRig : MonoBehaviour, ICameraBounds   // on the Main Camera root; registers ICameraBounds in Awake
{ [SerializeField] CameraData data; [SerializeField] Transform target; [SerializeField] UnityEngine.Camera cam; [SerializeField] ScreenShake shake;
  [SerializeField] VoidEventChannel encounterCleared; // unlock
  public void Lock(float centerX); public void Unlock(); public void SnapTo(float x);  // LateUpdate: model.Step; position = (X, data.FixedY, -10) }
public sealed class ScreenShake : MonoBehaviour   // child "ShakeOffset" holding the Camera component; listens CameraShakeEventChannel; unscaled time
```
`PixelPerfectCamera` (URP 2D, `UnityEngine.Rendering.Universal`, assembly `Unity.RenderPipelines.Universal.2D.Runtime`):
Assets PPU 32, reference 640x360, crop frame None, grid snapping `PixelSnapping`. Camera orthographic size 5.625.
Shake offsets are applied to the child `ShakeOffset` transform holding the Camera; the rig root
moves with the model. (2D specialist may switch to `UpscaleRenderTexture` after checking the look -
code doesn't depend on it.)

### 3.9 Game flow, session, scoring, save (`MetalSlugX.Game`)

```csharp
public interface IGameSession
{
    int Score { get; } int Lives { get; } int Credits { get; } int PrisonersRescued { get; } int RunBestScore { get; }
    float ElapsedSeconds { get; } int ShotsFired { get; } int ShotsHit { get; } int AccuracyPercent { get; }
    event Action<int> ScoreChanged, LivesChanged, CreditsChanged, PrisonersChanged; event Action ExtraLifeAwarded;
    void AddScore(int points); void AddLife(); void RecordShot(); void RecordHit(); void RecordPrisoner(); void Tick(float dt);
}
public sealed class GameSession : IGameSession   // C#
{
    public GameSession(GameRules rules, ScoringRules scoring);
    public void NewGame();            // score 0, lives 3, credits 3, prisoners 0, timer 0, shots 0, ExtraLifeTracker reset
    public bool LoseLife();           // returns true when lives reached 0
    public bool TryContinue();        // credits > 0: credits--, RunBestScore = max(RunBestScore, Score), Score = 0, lives = 3, tracker reset
    public void SetTimerRunning(bool running);
    public void SetFinalScore(int total);   // after tally; RunBestScore = max(RunBestScore, total)
}
public sealed class ExtraLifeTracker { public ExtraLifeTracker(int first, int every); public int Update(int newScore); /* lives earned by this change */ public void Reset(); }
public sealed class AccuracyTracker  { public void Shot(); public void Hit(); public int Percent { get; } public void Reset(); }
public readonly struct TallyResult { public readonly int Score, PrisonerBonus, AccuracyBonus, TimeBonus, GrenadeBonus, Total; }
public static class TallyCalculator
{
    public static TallyResult Compute(int score, int prisoners, int accuracyPercent, float seconds, int grenadesLeft, ScoringRules rules);
    // prisoners * 1000 ; min(accuracy% * 50, 5000) ; max(0, 240 - floor(seconds)) * 25 ; grenades * 100
}
[Serializable] public struct HighScoreEntry { public string name; public int score; }
public sealed class HighScoreTable
{
    public HighScoreTable(int capacity, IEnumerable<HighScoreEntry> entries);
    public IReadOnlyList<HighScoreEntry> Entries { get; }      // sorted desc, stable (older entry wins ties)
    public bool Qualifies(int score);                          // score > 0 && (count < capacity || score > last)
    public int Insert(HighScoreEntry e);                       // returns rank 0..capacity-1 or -1
}
public interface IHighScoreStore { HighScoreTable Load(); void Save(HighScoreTable table); }
public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
{ public PlayerPrefsHighScoreStore(string key = "mbx.highscores.v1", int capacity = 5);  // JsonUtility of a wrapper { HighScoreEntry[] entries }
  // empty / corrupt -> default table: RHE 50000, BLZ 40000, SPK 30000, JKL 20000, ORS 10000 ; PlayerPrefs.Save() after write }
public sealed class NameEntryModel   // 3 letters, alphabet "ABCDEFGHIJKLMNOPQRSTUVWXYZ .!"
{ public string Name { get; } public int Cursor { get; } public bool IsDone { get; }
  public void Cycle(int delta); public void Move(int delta); public void Confirm(); /* advance; at cursor 2 -> done */ public void Back(); }
public sealed class ContinueModel { public ContinueModel(float seconds); public int SecondsLeft { get; } public bool Expired { get; } public void Tick(float unscaledDt); }
public enum GameFlowState : byte { Boot, Title, LoadingStage, MissionIntro, Playing, Paused, PlayerDown, ContinuePrompt, BossDefeatedFreeze, MissionComplete, Tally, NameEntry, HighScores, GameOver }
public interface IGameFlowHost      // implemented by GameFlowController; faked in tests
{
    void LoadScene(string sceneName, Action onLoaded); void SetGameplayInput(bool on); void SetPaused(bool paused);
    void ShowBanner(string text, float seconds); void ShowContinue(int seconds, int credits); void HideContinue();
    void ShowTally(TallyResult r, float lineInterval); void ShowNameEntry(); void ShowHighScores(IReadOnlyList<HighScoreEntry> e, int highlightRank);
    void ShowGameOver(); void RespawnPlayer(); void PlayMusic(AudioCue track); void ShowPauseMenu(bool on); void HideAllOverlays();
}
public sealed class GameFlowMachine   // C#: the whole arcade shell, driven by events + Tick(unscaledDt)
{
    public GameFlowMachine(IGameFlowHost host, GameSession session, IHighScoreStore store, GameRules rules, ScoringRules scoring, MissionData mission);
    public GameFlowState State { get; }
    public void Tick(float unscaledDt);
    // inputs (called by GameFlowController from ISystemInput / channels / views):
    public void OnStartPressed(); public void OnPausePressed(); public void OnCancelPressed(); public void OnGamepadLost();
    public void OnMenuStartGame(); public void OnMenuQuitToTitle();
    public void OnStageReady(); public void OnPlayerDied(); public void OnBossDefeated(int grenadesLeft);
    public void OnTallyFinished(); public void OnNameEntered(string name); public void OnHighScoresDismissed();
}
[DefaultExecutionOrder(-900)]
public sealed class GameFlowController : MonoBehaviour, IGameFlowHost   // in Systems; owns GameFlowMachine
{ [SerializeField] GameRules rules; [SerializeField] ScoringRules scoring; [SerializeField] MissionData mission; [SerializeField] FlowOverlay overlay;
  [SerializeField] VoidEventChannel playerDied, bossDefeated; [SerializeField] string titleSceneName = "Title"; }
public sealed class GameSessionBridge : MonoBehaviour   // in Systems: channels -> session -> HUD channels
{ // listens: enemyKilled (AddScore(Score + knife bonus if ByMelee) when AwardScore), scoreAward, prisonerRescued (RecordPrisoner + AddScore),
  //          playerShotFired, playerShotHit; forwards session events to scoreChanged/livesChanged/creditsChanged/prisonersChanged IntEventChannels;
  // ExtraLifeAwarded -> 1-Up cue. Update: session.Tick(Time.deltaTime) (timer only runs while flow sets it) }
```
**Game flow state machine** (timers in unscaled seconds):
```
Boot -> Title                                  (Title scene loaded; music title; credits hidden)
Title: Start -> coin cue, show "CREDITS 03" + menu; menu Start -> session.NewGame() -> LoadingStage(mission.SceneName)
       menu Options -> OptionsView (overlay) ; High Scores -> HighScores(view-only, back -> Title) ; Quit -> Application.Quit
LoadingStage --OnStageReady--> MissionIntro: input off, banner "MISSION 1 - MEDINA" 2.5 s, then "GO!" 0.8 s -> Playing (input on, timer on)
Playing: Pause/GamepadLost -> Paused (timeScale 0, duck 0.3, pause menu)      Paused: Pause/Cancel/Resume -> Playing ; Options ; Quit to Title -> Title
Playing: OnPlayerDied -> session.LoseLife() ; PlayerDown(1.2 s, timer keeps running)
         PlayerDown end: lives > 0 -> host.RespawnPlayer() -> Playing ; lives == 0 -> ContinuePrompt
ContinuePrompt: timeScale 0 (paused, no pause menu), countdown 10 s; Start && credits > 0 -> TryContinue() -> RespawnPlayer() -> Playing
                expired or credits == 0 -> GameOver
GameOver: "GAME OVER" 3 s -> (table.Qualifies(RunBestScore) ? NameEntry : HighScores)
Playing/PlayerDown: OnBossDefeated -> timer off -> BossDefeatedFreeze (1.5 s, input off; a pending death still costs a life but never
         opens ContinuePrompt) -> MissionComplete banner 2.0 s -> Tally (lines every 0.6 s, Start/Submit skips to the end; OnTallyFinished)
         -> session.SetFinalScore(total) -> (Qualifies(RunBestScore) ? NameEntry : HighScores)
NameEntry --OnNameEntered--> Insert + Save -> HighScores (highlight rank, 6 s or Start) -> Title
```
Paused is allowed during the boss death sequence (it is part of `Playing`); time bonus excludes paused
time automatically because the session timer accumulates `Time.deltaTime` (0 while paused).

### 3.10 Audio (`MetalSlugX.Audio`)

```csharp
[CreateAssetMenu(menuName = "MetalSlugX/Audio/Audio Cue")]
public sealed class AudioCue : ScriptableObject
{ [SerializeField] AudioClip[] clips; [SerializeField, Range(0,1)] float volume = 1; [SerializeField] Vector2 pitchRange = new(0.95f, 1.05f);
  [SerializeField] bool loop; [SerializeField] AudioCategory category = AudioCategory.Sfx; [SerializeField, Min(0)] float minInterval = 0.03f; } // enum AudioCategory { Sfx, Music, Voice }
public readonly struct AudioCueRequest { public readonly AudioCue Cue; public readonly Vector2 Position; }
public sealed class AudioCueEventChannel : EventChannel<AudioCueRequest> { }
public sealed class MusicEventChannel : EventChannel<AudioCue> { }
public sealed class VolumeModel   // C#, 0..1 values, UI shows 0..100 %
{ public float Master, Music, Sfx; public float Duck = 1f;  public float EffectiveMusic(float cueVolume); public float EffectiveSfx(float cueVolume);
  public void SetPercent(AudioCategory c, int percent); public int GetPercent(AudioCategory c); }  // master applied via AudioListener.volume
public interface ISettingsStore { void LoadVolumes(VolumeModel m); void SaveVolumes(VolumeModel m); }
public sealed class PlayerPrefsSettingsStore : ISettingsStore   // keys "mbx.vol.master|music|sfx", default 80/70/90 %
public interface IAudioService { VolumeModel Volumes { get; } void Play(AudioCue cue, Vector2 pos); void PlayMusic(AudioCue track, float fade = 0.5f); void SetDuck(float duck); void ApplyVolumes(); }
public sealed class AudioService : MonoBehaviour, IAudioService   // in Systems
{ [SerializeField, Min(4)] int voices = 16; [SerializeField] AudioCueEventChannel sfxChannel; [SerializeField] MusicEventChannel musicChannel; }
// 2 music AudioSources (crossfade, unscaled), 16 sfx AudioSources (2D, round-robin; steal the oldest), per-cue minInterval throttle (MG at 12/s).
```
No `AudioMixer` in MVP (mixer assets can't be authored reliably by script). Pause duck = `SetDuck(0.3)`.
Gameplay code never references `AudioService`; it raises `AudioCueEventChannel` with an `AudioCue`.

### 3.11 UI (`MetalSlugX.UI`, uGUI + TextMeshPro)

| View | Lives in | Listens / does |
|---|---|---|
| `HudView` | Stage scene `HUD` canvas | `scoreChanged`, `livesChanged`, `grenadesChanged`, `ammoChanged`, `prisonersChanged`, `creditsChanged` -> `TMP_Text.SetText("{0}", v)` (no allocs); prisoner icons = pooled `Image` row (max 5). On `Start` reads `IGameSession` for initial values. |
| `GoArrowView` | HUD | `encounterCleared` -> blink "GO ->" 3 s at 4 Hz; hidden on `encounterLocked`. |
| `BannerView` | Systems overlay | `Show(string, float)` (mission banner, GO!, MISSION COMPLETE, GAME OVER, WARNING). Unscaled time. |
| `TitleScreenView` | Title scene | blinking "PRESS START"; first Start -> coin cue + "CREDITS 03" + menu (Start / Options / High Scores / Quit) as uGUI Buttons with explicit navigation. Calls `GameFlowController` methods. |
| `OptionsView` | Systems overlay | 3 `Slider`s (0..100, whole numbers) -> `IAudioService.Volumes.SetPercent` + `ApplyVolumes`; saved on close. |
| `PauseMenuView` | Systems overlay | Resume / Options / Quit to Title. |
| `ContinueView` | Systems overlay | "CONTINUE? 9" countdown + credits. |
| `TallyView` | Systems overlay | One line per 0.6 s (unscaled); skip on Submit/Start; raises `TallyFinished`. |
| `NameEntryView` | Systems overlay | Drives `NameEntryModel` with Navigate (repeat 0.25 s) and Submit/Cancel. |
| `HighScoreView` | Systems overlay | Top 5, highlight rank. |
| `ScorePopup` | pooled world-space TMP | `scoreAward` / `prisonerRescued` -> floating text 0.8 s. |
| `FlowOverlay` | Systems | Implements `IFlowView`; owns the views above; `GameFlowController` talks only to it. |

Canvas setup: Screen Space - Overlay, `CanvasScaler` Scale With Screen Size 640x360, match 0.5;
one `EventSystem` with `InputSystemUIInputModule` (in Systems only). Font: a CC0/OFL pixel font as a TMP
font asset (point filtering).

---

## 4. Data (ScriptableObjects under `Assets/_Project/Data/`)

All assets are created by `DataAssetBuilder` with these defaults. Values in **bold** are from the
gameplay tuning tables; others are derived.

### 4.1 `Player/PlayerData_Rhea.asset` (`PlayerData`)
| Field | Type | Default | Range |
|---|---|---|---|
| runSpeed | float | **5.0** | 1-12 |
| jumpVelocity | float | **14** | 5-25 |
| gravity | float | **35** | 10-80 (gravityScale = gravity / 9.81) |
| jumpCutMultiplier | float | **0.5** | 0-1 |
| coyoteTime / jumpBuffer | float | **0.10 / 0.12** | 0-0.3 |
| maxFallSpeed | float | 20 | 5-40 |
| standingSize / crouchSize | Vector2 | **(0.7,1.4) / (0.7,0.9)** | - |
| respawnInvulnerability | float | **2.5** | 0-5 |
| deathDuration | float | **1.2** | 0.5-3 |
| walkInDuration | float | 0.4 | 0-1 |
| meleeRange / meleeDamage / meleeDuration | float | **1.0 / 3 / 0.3** | - |
| startGrenades / grenadeCap | int | **10 / 20** | - |
| visualOverride | AnimatorOverrideController | null | - |

### 4.2 Weapons (`Weapons/`)
`WeaponData` fields: `displayName` (string, HUD + announcer), `announcerCue` (AudioCue), `hudIcon`
(Sprite), `projectile` (ProjectileData), `fireRate` (shots/s), `pelletCount`, `spreadDegrees`,
`spreadMode`, `infiniteAmmo`, `pickupAmmo`, `maxAmmo`, `fireCue`, `muzzleFlashPrefab`, `ejectsCasing`.
`ProjectileData` fields: `prefab` (Projectile), `damage`, `speed`, `maxRange`, `radius` (0.08 default),
`gravity` (0 for bullets), `pierceCount`, `maxBounces`, `restitution`, `fuseAfterBounce`, `lifetime`,
`hitMask` (LayerMask), `explosion` (ExplosionData, optional), `explodeOnTimeout` (bool), `impactVfx`, `impactCue`.
`ExplosionData`: `damage`, `radius`, `damageMask`, `shake` (amp, dur), `hitStop` (s), `vfxPrefab` (Explosion), `vfxDuration`, `cue`.
`ThrowableData`: `projectile`, `throwSpeed`, `throwAngleDeg`, `lockout`, `startCount`, `cap`, `throwCue`.

| Asset | Values |
|---|---|
| `Weapon_Pistol` | **dmg 1 (via projectile), rate 4, infinite, speed 18, range 14**, spread None |
| `Weapon_HeavyMG` | **rate 12, ammo 200 / cap 300, speed 22, range 16, spread Random +-2** |
| `Weapon_Shotgun` | **rate 2, 5 pellets Fan +-12, ammo 30 / 50, speed 16, range 6, pierce 1** |
| `Weapon_Rocket` | **rate 2.5, ammo 30 / 40, speed 12, range 20**, explosion `Expl_Rocket` |
| `Throwable_Grenade` | **throwSpeed 9**, angle 50 deg, **lockout 0.3, start 10, cap 20** (pickup +10 lives in `Pickup_GrenadeBox`) |
| `Projectiles/Proj_PistolBullet` | dmg **1**, speed **18**, range **14**, hitMask PlayerShotMask |
| `Projectiles/Proj_MGBullet` | dmg **1**, speed **22**, range **16** |
| `Projectiles/Proj_ShotgunPellet` | dmg **1**, speed **16**, range **6**, pierce **1** |
| `Projectiles/Proj_Rocket` | dmg 0 direct, speed **12**, range **20**, explosion `Expl_Rocket` |
| `Projectiles/Proj_PlayerGrenade` | gravity 20, maxBounces 1, restitution 0.45, fuse 0.6, lifetime 3, hitMask Ground+Enemy+Destructible, explosion `Expl_Grenade`, explodeOnTimeout true |
| `Projectiles/Proj_EnemyBullet` | dmg 1, speed **7**, range 20, hitMask EnemyShotMask (Rifleman) |
| `Projectiles/Proj_CartBullet` | dmg 1, speed **6**, range 20 |
| `Projectiles/Proj_EnemyGrenade` | gravity 20, maxBounces 0, explosion `Expl_EnemyGrenade`, hitMask Ground+Player |
| `Projectiles/Proj_BossShell` | gravity 20, explosion `Expl_BossShell` |
| `Projectiles/Proj_BossShrapnel` | dmg 1, speed 6, range 20 |
| `Explosions/Expl_Rocket` | **dmg 6, r 1.5**, PlayerBlastMask, shake **0.15 u / 0.1 s** |
| `Explosions/Expl_Grenade` | **dmg 5, r 2.0**, PlayerBlastMask, shake **0.15 / 0.1** |
| `Explosions/Expl_EnemyGrenade` | dmg 1, r 1.0, EnemyBlastMask |
| `Explosions/Expl_BossShell` | dmg 1, r 1.2, EnemyBlastMask |
| `Explosions/Expl_CartDeath`, `Expl_BossChain` | dmg 0 (VFX only), shake 0.15/0.2 and **0.5/0.4**, hitStop 0.04 (cart) |

### 4.3 Enemies (`Enemies/`)
`EnemyData` common: `displayName`, `prefab` (EnemyActor), `maxHp`, `moveSpeed`, `score`,
`deathVariants` (int), `corpseSeconds` (1.5), `hitStopOnKill` (s), `deathCue`, `visualOverride`.
| Asset | Values |
|---|---|
| `Enemy_Rifleman` (`RiflemanData`) | **hp 1, speed 2.5, telegraph 0.5, cooldown 2.0, score 100**, stopDistance **7**, bullet `Proj_EnemyBullet`, muzzle (0.5, 0.9), deathVariants **3** |
| `Enemy_Grenadier` (`GrenadierData`) | **hp 2, static, telegraph 1.2, cooldown 3.0, score 200**, aggroRange 12, grenade `Proj_EnemyGrenade`, flightTime 1.0 |
| `Enemy_GatlingCart` (`GatlingCartData`) | **hp 10, static, spin-up 1.0, 3 volleys x 0.5 s, 8 shots/s, score 500**, volleyGap 0.3, cooldown 2.5, bullet `Proj_CartBullet`, hitStopOnKill **0.04**, death explosion `Expl_CartDeath` |
| `Boss_ScarabCrusher` (`BossData`) | **maxHp 240, thresholds 0.6 / 0.3, score 10000**, phases below, shells 3 (spacing 0.3 s, offsets +-2.5, flight 1.2), spray 5 x 60 deg speed 6, summonInterval **15**, summonCount **2** (`Enemy_Rifleman`), deathDuration **3.0**, panicAt **0.10**, arenaWidth **20**, contact damage 1 |

`BossPhaseData[3]`:
| Field | P1 | P2 | P3 |
|---|---|---|---|
| attackInterval | **3.5** | **2.8** | **2.0** |
| chargeSpeed | **8** | **9** | **10** |
| telegraph | **1.0** | **0.8** | **0.6** |
| shellMarkerLead | **0.8** | **0.8** | **0.6** |
| weakSpotMultiplier | **1.0** | **1.0** | **1.5** |
| recoverTime | 0.8 | 0.6 | 0.4 |

### 4.4 Pickups, prisoners, destructibles (`Pickups/`, `Prisoners/`, `Level/`)
`PickupData`: `kind`, `displayName`, `sprite`, `weapon` (WeaponData), `amount`, `points`, `cue`, `announcerCue`.
| Asset | kind / values |
|---|---|
| `Pickup_HeavyMG` / `Pickup_Shotgun` / `Pickup_Rocket` | Weapon, amount = weapon pickupAmmo (200 / 30 / 30) |
| `Pickup_GrenadeBox` | Grenades **+10** |
| `Pickup_Fruit` / `Pickup_Saffron` / `Pickup_GoldLantern` / `Pickup_Medal` | Score **100 / 1000 / 2000 / 500** |
| `Pickup_1Up` | ExtraLife |

`PrisonerData`: `displayName`, `drop` (PickupData), `points` (**500**), `visualOverride`.
| Asset | Name (from designer; placeholders) | Drop |
|---|---|---|
| `Prisoner_P1` | "Youssef the Tea-Seller" | Pickup_HeavyMG |
| `Prisoner_P2` (hidden) | "Hamid the Spice Merchant" | Pickup_GrenadeBox |
| `Prisoner_P3` | "Driss the Weaver" | Pickup_Shotgun |
| `Prisoner_P4` | "Nadia the Musician" | Pickup_Rocket |
| `Prisoner_P5` | "Omar the Fountain Keeper" | Pickup_Saffron |

`DestructibleData`: `maxHp` **3**, `score` **50**, `drop` `Pickup_Fruit`, `breakVfx`, `breakCue` -> `Level/Destructible_Stall.asset`.

### 4.5 Rules, camera, mission (`Rules/`, `Level/`)
| Asset | Fields |
|---|---|
| `Rules/GameRules` | startLives **3**, continues **3**, continueSeconds **10**, maxLiveEnemies **8**, minSpawnDistance **3**, offscreenMargin **1**, missionBanner **2.5**, goBanner 0.8, bossDefeatFreeze **1.5**, missionCompleteBanner 2.0, tallyLineInterval **0.6**, highScoreCapacity **5**, highScoreShowSeconds 6, pauseDuck **0.3**, gameOverSeconds 3 |
| `Rules/ScoringRules` | extraLifeFirst **20000**, extraLifeEvery **50000**, prisonerTally **1000**, knifeBonus **100**, accuracyPerPercent **50**, accuracyMax **5000**, timePar **240**, timePerSecond **25**, grenadeBonus **100** |
| `Rules/CameraData` | lead **2**, followSharpness 6, fixedY 5.0, halfWidth 10, halfHeight 5.625, ppu 32, refRes 640x360 |
| `Level/Mission_Stage1_Medina` (`MissionData`) | displayName **"MISSION 1 - MEDINA"**, sceneName "Stage1_Medina", stageMinX 0, stageMaxX 380, music `Music_Medina`, bossMusic `Music_Boss` |
| `Rules/PoolPrewarm_Stage1` | section 7 table |

### 4.6 Event channels (`Events/`)
| Asset | Type | Raised by | Listened by |
|---|---|---|---|
| `EVT_PlayerDied` | Void | PlayerLifecycle | StageDirector, GameFlowController |
| `EVT_PlayerRespawned` | Void | PlayerLifecycle | HUD (blink), Audio |
| `EVT_BossDefeated` | Void | ScarabCrusherBrain | StageDirector, GameFlowController, AudioService (stop music) |
| `EVT_BossHealthChanged` | Float | ScarabCrusherBrain | HUD boss bar (optional) |
| `EVT_EncounterLocked` / `EVT_EncounterCleared` | Void | EncounterZone | CameraRig, GoArrowView |
| `EVT_MissionStarted` | Void | GameFlowController | StageDirector, HUD |
| `EVT_PlayerShotFired` / `EVT_PlayerShotHit` | Void | ProjectileFactory / Projectile, Explosion | GameSessionBridge |
| `EVT_ScoreChanged`, `EVT_LivesChanged`, `EVT_CreditsChanged`, `EVT_PrisonersChanged`, `EVT_GrenadesChanged` | Int | GameSessionBridge / PlayerCombat | HudView |
| `EVT_AmmoChanged` | Ammo | PlayerCombat | HudView |
| `EVT_EnemyKilled` | EnemyKilled | EnemyActor | GameSessionBridge, ScorePopup spawner |
| `EVT_ScoreAward` | ScoreAward | Pickup, Destructible, Boss | GameSessionBridge, ScorePopup spawner |
| `EVT_PrisonerRescued` | PrisonerRescued | Prisoner | GameSessionBridge, HUD name popup |
| `EVT_CameraShake` | CameraShake | Explosion, Boss | ScreenShake |
| `EVT_HitStop` | Float | Explosion, EnemyActor, PlayerLifecycle | TimeService |
| `EVT_Sfx` | AudioCue | everyone | AudioService |
| `EVT_Music` | Music | GameFlowController, Boss | AudioService |

### 4.7 Audio cues (`Audio/Cues/`) - names only, clips by [assets]
`SFX_Pistol`, `SFX_HeavyMG` (minInterval 0.07), `SFX_Shotgun`, `SFX_Rocket`, `SFX_GrenadeThrow`, `SFX_ExplosionSmall`,
`SFX_ExplosionLarge`, `SFX_Knife`, `SFX_EnemyHit`, `SFX_EnemyDeath`, `SFX_PlayerDeath` ("WAAH"-style), `SFX_Telegraph`,
`SFX_SpinUp`, `SFX_BossRev`, `SFX_Pickup`, `SFX_Coin`, `SFX_OneUp`, `SFX_Checkpoint`, `SFX_RescueJingle`, `SFX_StallBreak`,
`SFX_UIMove`, `SFX_UIConfirm`, `VO_MissionStart`, `VO_HeavyMachineGun`, `VO_Shotgun`, `VO_RocketLauncher`, `VO_MissionComplete`,
`Music_Title`, `Music_Medina`, `Music_Boss`, `Music_Results`.

---

## 5. Runtime flow

### 5.1 Startup
```
Enter Play (any scene) -> Bootstrapper(BeforeSceneLoad) -> Instantiate Resources/Systems -> SystemsRoot.Awake registers services
 -> scene objects Awake (scene services register: PoolService, ProjectileFactory, EnemySpawner, CameraRig(ICameraBounds))
 -> Start: consumers resolve services. GameFlowController: active scene == Title ? Title : (Stage ? wait OnStageReady : Title)
```
Playing `Stage1_Medina` directly from the Editor goes through `MissionIntro` with a fresh `NewGame()`.

### 5.2 Fire (per frame, player)
```
InputReader.Update (-100)            latch FirePressed / FireHeld
PlayerCombat.Update                  aim = AimResolver.Resolve(move, grounded, crouching)
  if pressed or held:
    melee.HasTargetInRange(facing) && MeleeDecision.ShouldKnife(...)
      -> melee.Slash(facing, 3, 0.3) -> Hurtbox.Hit(Melee) -> Health -> Died -> EnemyActor -> EVT_EnemyKilled(ByMelee)
    else shots = cooldown.Tick(dt, held, pressed); for each: WeaponHolder -> inventory.TryConsume -> SpreadPattern.Fill
      -> ProjectileFactory.Fire (pool) -> EVT_PlayerShotFired (session.RecordShot) ; ammo -> EVT_AmmoChanged
Projectile.FixedUpdate               ProjectileMotion.Step -> CircleCast(hitMask) -> HurtboxRegistry -> ProjectileHitRule
                                     -> Hurtbox.Hit -> DamageResult -> first hit: EVT_PlayerShotHit ; explosion -> Explosion.Detonate
```
### 5.3 Player death & respawn
```
Health(Team.Player).Died -> PlayerLifecycle: input off, collider layer -> Body, view.PlayDeath, EVT_HitStop(0.1), cue, EVT_PlayerDied
 -> GameFlowMachine.OnPlayerDied -> session.LoseLife -> PlayerDown 1.2 s -> lives > 0 ? host.RespawnPlayer() : ContinuePrompt
host.RespawnPlayer -> StageDirector: pos = RespawnResolver.Resolve(cp, cam.View, markers); active locked encounter -> ResetForRespawn
 -> PlayerLifecycle.Respawn(pos): Teleport, layer -> Player, Loadout.ResetForRespawn (pistol, 10 grenades), Health.Reset,
    SetInvulnerable(2.5), Blink(2.5), BeginWalkIn(0.4), EVT_PlayerRespawned
```
### 5.4 Encounter
```
Player enters EncounterZone trigger -> (locksCamera ? CameraRig.Lock(arenaCenterX), EVT_EncounterLocked) -> model.Start
 -> WaveStarted(i) -> for each entry: IEnemySpawner.Request(entry, delay) -> spawned -> model.OnSpawned ; actor.Despawned -> model.OnEnemyGone
 -> all waves done -> Cleared -> CameraRig.Unlock, EVT_EncounterCleared (GO arrow)
Boss arena: wave = boss Begin(); BossDefeated -> encounter Cleared (no GO arrow: flow goes to BossDefeatedFreeze)
```
### 5.5 Boss defeat
```
Boss HP 0 -> BossDeathState 3 s -> EVT_BossDefeated + ScoreAward(10000)
 -> StageDirector: spawner.KillAll(awardScore:false), finalPrisoner.ForceRescue()
 -> GameFlowMachine.OnBossDefeated(grenadesLeft): timer off -> Freeze 1.5 s -> MissionComplete -> Tally -> NameEntry? -> HighScores -> Title
```

### 5.6 Execution order
| Order | Script | Why |
|---|---|---|
| -1000 | SystemsRoot | registers services before any scene Awake/Start |
| -900 | GameFlowController | reacts to input before gameplay in the same frame |
| -500 | TimeService | timeScale set before gameplay Update |
| -200 | PoolService | scene service registration in Awake |
| -100 | InputReader | input sampled before consumers |
| 0 | gameplay (Player, enemies, projectiles) | default |
| 100 | CameraRig | follows the moved player in LateUpdate |
Rules: services register in `Awake`, consumers resolve in `Start`; channel subscriptions in `OnEnable/OnDisable`.
Time: fixed timestep **1/60 s** (set by ProjectSetupBuilder; AC-1 accuracy, smoother pixel motion).

---

## 6. Physics, layers & tags

Layers (set by `ProjectSetupBuilder`, constants in `Layers`):
| # | Layer | Used by |
|---|---|---|
| 6 | Ground | tilemap / greybox colliders (CompositeCollider2D), solid stalls' bases if any |
| 7 | Platform | one-way balconies/awnings (`PlatformEffector2D`, surface arc 160) |
| 8 | Player | player body = hurtbox (BoxCollider2D, resized on crouch) |
| 9 | Enemy | enemy bodies = hurtboxes; boss body + weak spot (trigger) |
| 10 | Pickup | pickup trigger child |
| 11 | Prisoner | prisoner trigger (touch rescue) + hurtbox |
| 12 | Destructible | stalls (trigger collider + Hurtbox) |
| 13 | LevelTrigger | checkpoints, encounter zones, kill zones |
| 14 | Body | non-interactive bodies: corpses, dead player, pickup/prisoner physics bodies, casings |
| 15 | Projectile | projectile visuals (no colliders; hits are sweep queries) |

2D collision matrix (only these pairs enabled; everything else off, including Default with the new layers):
| | Ground | Platform | Player | Enemy | Pickup | Prisoner | Destructible | LevelTrigger | Body |
|---|---|---|---|---|---|---|---|---|---|
| Player | x | x | | | x | x | | x | |
| Enemy | x | x | | | | | | | |
| Body | x | x | | | | | | | |
(Pickup/Prisoner/LevelTrigger pairs are triggers. Destructible and Projectile collide with nothing: they are only hit by queries.)

Queries (ContactFilter2D, `useTriggers = true`, masks from `Layers`/data): projectile `CircleCast`,
explosion `OverlapCircle`, melee `OverlapBox`, boss contact `OverlapBox`, ground check `Rigidbody2D.IsTouching(filter)`
(normal angle 45..135, `useTriggers = false`). All with `PhysicsBuffers` arrays (verified Unity 6000.6 overloads:
`Physics2D.CircleCast(Vector2, float, Vector2, ContactFilter2D, RaycastHit2D[], float)`,
`Physics2D.OverlapCircle(Vector2, float, ContactFilter2D, Collider2D[])`, `Physics2D.OverlapBox(Vector2, Vector2, float, ContactFilter2D, Collider2D[])`).

Tags: none required (layers are used). `MainCamera` tag on the stage camera only.
Sorting layers (back to front): `Sky`, `ParallaxFar`, `ParallaxMid`, `LevelBack`, `Level`, `Props`, `Characters`, `Projectiles`, `VFX`, `Foreground`, `UIWorld`.

---

## 7. Pooling & performance

| Pooled prefab | Prewarm / max | Notes |
|---|---|---|
| `PRJ_PlayerBullet` (pistol & MG share visual) | 48 / 128 | MG 12/s x ~1.3 s on screen |
| `PRJ_ShotgunPellet` | 20 / 60 | |
| `PRJ_Rocket` | 6 / 16 | |
| `PRJ_PlayerGrenade` | 6 / 12 | |
| `PRJ_EnemyBullet` | 32 / 96 | 2 carts x 8/s + spray |
| `PRJ_EnemyGrenade`, `PRJ_BossShell` | 6 / 12 each | |
| `VFX_ExplosionSmall` / `VFX_ExplosionLarge` | 12 / 24, 4 / 8 | boss chain uses Large |
| `VFX_MuzzleFlash` | 8 / 16 | 2 frames (0.066 s) |
| `VFX_Casing` | 24 / 64 | Body layer, 1.5 s |
| `VFX_HitSpark`, `VFX_SpiceCloud`, `VFX_Dust`, `VFX_ShellMarker` | 16/32, 4/8, 6/12, 4/8 | |
| `Pickup` | 8 / 16 | drops only; placed pickups are scene objects |
| `UI_ScorePopup` | 12 / 24 | world-space TMP |
| `ENM_Rifleman` / `ENM_Grenadier` / `ENM_GatlingCart` | 8/12, 3/5, 2/3 | max 8 live enforced by rules |
| Audio voices | 16 fixed | in AudioService, not ObjectPool |

Hot-path rules (enforced in review): no LINQ/allocations in Update/FixedUpdate/LateUpdate/OnTrigger;
`PhysicsBuffers` shared arrays; `HurtboxRegistry` dictionary lookup instead of `GetComponent`;
reused `HashSet<IDamageable>` for explosion/melee dedupe; `TMP_Text.SetText(format, number)`; cached
`AnimParams` hashes; event payloads are readonly structs; `System.Random` instances created once.
Budget: < 0.5 ms gameplay scripts at 8 enemies + 60 projectiles on a mid PC; 0 B GC alloc per frame in Playing
(check with the Profiler in the review step).

---

## 8. Prefabs & scene wiring (all via builders in the live Editor)

### 8.1 Project setup (`ProjectSetupBuilder.Run()`, no code dependencies)
1. Layers 6-15 and sorting layers (section 6) via `SerializedObject(TagManager.asset)`.
2. 2D collision matrix via `Physics2D.IgnoreLayerCollision` for every pair (then `AssetDatabase.SaveAssets()`);
   verify by re-reading `Physics2D.GetIgnoreLayerCollision`.
3. `Time.fixedDeltaTime = 1/60` via `SerializedObject(TimeManager.asset)`.
4. Input actions (`Assets/Settings/InputSystem_Actions.inputactions`) - edit with the Input System API
   (`InputActionAsset.FromJson` -> `InputActionSetupExtensions.AddAction/AddBinding/ChangeBinding.Erase` -> `ToJson` -> write -> `ImportAsset`):
   | Map / action | Bindings after the change |
   |---|---|
   | Player/Move | keep (WASD, arrows, left stick, d-pad) |
   | Player/Attack | add `<Keyboard>/j`; **remove** `<Keyboard>/enter` (Enter = Start) |
   | Player/Jump | add `<Keyboard>/k`; keep `<Keyboard>/space`, `<Gamepad>/buttonSouth` |
   | Player/Grenade (new, Button) | `<Keyboard>/l` (Keyboard&Mouse), `<Gamepad>/buttonEast` (Gamepad) |
   | Player/Crouch | **remove** `<Gamepad>/buttonEast` (conflicts with Grenade; crouch = Move down) |
   | System/Start (new map, Button) | `<Keyboard>/enter`, `<Gamepad>/start` |
   | System/Pause (Button) | `<Keyboard>/escape`, `<Gamepad>/start` |
   | UI/* | keep (Navigate, Submit, Cancel) |
   The asset stays the project-wide actions asset (`InputSystem.actions`).
5. Import TMP Essential Resources (`TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false)`;
   fallback: menu `Window/TextMeshPro/Import TMP Essential Resources` via `EditorApplication.ExecuteMenuItem`).
6. Build settings scene list: `Title` (0), `Stage1_Medina` (1).
7. Create `Assets/_Project/Data/Physics/NoFriction.physicsMaterial2D` (friction 0, bounciness 0).

### 8.2 Prefabs (`PrefabBuilder`, paths under `Assets/_Project/Prefabs/`)
| Prefab | Components & wiring |
|---|---|
| `Player/Player.prefab` | Root (layer Player): Rigidbody2D (Dynamic, Interpolate, Continuous, freeze rot), BoxCollider2D (0.7x1.4, offset (0,0.7), NoFriction), `PlayerController`(data, groundFilter, view), `PlayerCombat`(pistol, grenade, muzzles, channels), `PlayerLifecycle`, `Health`(Team.Player, 1), `Hurtbox`(receiver=Health), `WeaponHolder`, `MeleeAttack`, `GrenadeThrower`, `BlinkEffect`, `HitFlash`, `AnimatorCharacterView`. Children: `Rig` (flipped) -> `Sprite` (SpriteRenderer, Animator `AC_Player`), `MuzzleForward (0.6,0.95)`, `MuzzleUp (0.1,1.6)`, `MuzzleDown (0.1,0.2)`, `MuzzleCrouch (0.6,0.55)`, `ThrowOrigin (0.3,1.2)`. |
| `Enemies/ENM_Rifleman.prefab` | Root (Enemy): Rigidbody2D Dynamic, CapsuleCollider2D 0.7x1.4, `Health`, `Hurtbox`, `EnemyActor`, `RiflemanBrain`(data), `AnimatorCharacterView`, `HitFlash`; children `Rig/Sprite`, `Rig/TelegraphIcon` ("!" sprite, disabled). |
| `Enemies/ENM_Grenadier.prefab` | as Rifleman, `GrenadierBrain`, Rigidbody2D Kinematic (static on balconies). |
| `Enemies/ENM_GatlingCart.prefab` | BoxCollider2D 1.8x1.2, Kinematic, `GatlingCartBrain`, child `Rig/Turret` (rotates to aim), muzzle. |
| `Enemies/BOSS_ScarabCrusher.prefab` | Root (Enemy): Rigidbody2D Kinematic, BoxCollider2D 4x2.6 (body, Hurtbox x1.0), child `WeakSpot` (BoxCollider2D trigger 1x0.8 at (0,2.9), Hurtbox, disabled), `Health`(240), `ScarabCrusherBrain`(data, hurtboxes, shell marker prefab, channels), `AnimatorCharacterView`, children `Rig/Body`, `Rig/Krane`, `KraneEjectPivot`. |
| `Projectiles/PRJ_*.prefab` | `Projectile` + SpriteRenderer (layer Projectile, sorting `Projectiles`); grenade/shell add a slow rotation flag in data. |
| `VFX/VFX_*.prefab` | `Explosion` (for explosion VFX) or a `TimedVfx : PooledObject` (auto-release after N s) + SpriteRenderer/Animator/ParticleSystem. (`TimedVfx` lives in `Core/Pooling`.) |
| `Pickups/Pickup.prefab` | Root (Body): Rigidbody2D Dynamic, CircleCollider2D 0.3; child `Trigger` (Pickup layer, CircleCollider2D trigger 0.5); `Pickup`. |
| `Level/Prisoner.prefab` | Root (Prisoner): BoxCollider2D trigger 0.8x1.2, `Prisoner`, `AnimatorCharacterView`; child physics body (Body layer) for falling. |
| `Level/Stall.prefab` | Root (Destructible): BoxCollider2D trigger 2x1.6, `Health`(Neutral), `Hurtbox`, `Destructible`, intact/broken sprites. |
| `Level/Checkpoint.prefab`, `EncounterZone.prefab`, `KillZone.prefab`, `SpawnPoint.prefab`, `SafeSpawnMarker.prefab` | LevelTrigger layer triggers / markers. |
| `UI/HUD.prefab` | Canvas + CanvasScaler + `HudView` + `GoArrowView` (TMP texts, prisoner icon row). |
| `UI/UI_ScorePopup.prefab` | world-space TMP + `ScorePopup`. |
| `Assets/_Project/Resources/Systems.prefab` | `SystemsRoot`, children: `InputReader`, `TimeService`, `SceneLoader`, `AudioService` (+16 AudioSources created at runtime), `GameFlowController`, `GameSessionBridge`, `Overlay` (Canvas sort order 100, `FlowOverlay`, `BannerView`, `OptionsView`, `PauseMenuView`, `ContinueView`, `TallyView`, `NameEntryView`, `HighScoreView`), `EventSystem` + `InputSystemUIInputModule`. |

Animator controllers (`AnimatorBuilder`, `Assets/_Project/Art/Animations/`): `AC_Player`, `AC_Enemy`,
`AC_Boss`, `AC_Prisoner` with the parameters from `AnimParams` (Speed f, Grounded b, VelocityY f, Crouch b,
Aim i, Fire t, Melee t, Throw t, Telegraph b, Attack t, AttackId i, Dead b, DeathVariant i, Phase i, Panic b)
and placeholder states (Idle, Run, Jump, Crouch, Shoot, Knife, Throw, Death). Real art = clips assigned by
the 2D specialist or an `AnimatorOverrideController` referenced in the data asset.

### 8.3 Scenes (`SceneBuilder`)
- `Assets/_Project/Scenes/Title.unity`: Main Camera (ortho 5.625, PixelPerfectCamera), Global Light 2D,
  `TitleCanvas` (`TitleScreenView`: logo text "METAL BLITZ", heroine sprite with idle anim, "PRESS START", menu buttons,
  "CREDITS 03"), parallax backdrop. **No** EventSystem (Systems has it).
- `Assets/_Project/Scenes/Stage1_Medina.unity`: `CameraRig` root -> `ShakeOffset` child -> Main Camera (+ PixelPerfectCamera);
  Global Light 2D; `Services` (PoolService(prewarm asset), ProjectileFactory, EnemySpawner(GameRules)); `StageDirector`
  (mission, player, checkpoints, markers, encounters, P5); `Grid` -> `Ground` Tilemap (TilemapCollider2D + CompositeCollider2D,
  Rigidbody2D Static, layer Ground) and `Platforms` Tilemap (layer Platform, PlatformEffector2D); greybox fallback = sprite boxes
  with BoxCollider2D under `Greybox/` when no tiles exist; `Parallax/` (4 layers, `ParallaxLayer` MB in Level: factor 0.1/0.3/0.6/1.2);
  `Player` instance at (2, 1); `HUD` instance; level objects from 8.4.

### 8.4 Stage 1 build table (defaults derived from Stage1_Medina.md; designer may move things)
Ground top y = 0 unless stated. Camera fixedY 5.0 shows y -0.6..10.6.
| Sec | x | Geometry | Objects |
|---|---|---|---|
| 1 | 0-60 | ground; Bab gate arch at 50 (platform top y 4) | Checkpoint 0 (x 2); EncounterZone E1a (x 15, free): 2 Rifleman OffScreen right; E1b (x 35, free): 1 Rifleman OffScreen right; crate + Prisoner P1 at 30; GoldLantern #1 on arch (50, 4.5) |
| 2 | 60-140 | ground; balcony platform 104-110 y 4; awning platform 90-94 y 3.2 | Stalls at 70, 78, 92, 110, 125; P2 hidden on awning (92, 3.2); **locked** E2 trigger 82, arenaCenterX 100: wave 1 = 2 Rifleman OffScreen right + 1 Grenadier Door on balcony (107, 4); wave 2 = 1 Rifleman right + 1 Rifleman left |
| CP1 | 140 | fountain nook | Checkpoint 1 (x 141) |
| 3 | 140-215 | stairs 140-145 up to roofs y 3; roofs 145-165, 166.5-185, 186.5-200, 201.5-212; gaps 1.5 u at 165, 185, 200 with KillZone at y -3; stairs down 212-215 | Grenadiers Door on roofs (172, 3), (192, 3), (207, 3) via free E3a (x 150) / E3b (x 180); Riflemen 2+2 OffScreen right in E3a/E3b; P3 hanging (178, 6) on laundry line (platform); GoldLantern #2 (195, 7.5); SafeSpawnMarkers each roof segment start |
| CP2 | 215 | minaret base | Checkpoint 2 (x 216) |
| 4 | 215-290 | ground; barricade at 262; doorways at 248, 258; balcony 270-276 y 4 | P4 at 228; **locked** E4 trigger 238, arenaCenterX 255: wave 1 = GatlingCart Placed (262, 0) + 2 Rifleman Door (248, 258) + 1 Grenadier Door (273, 4); wave 2 = 3 Rifleman OffScreen right; Pickup_1Up hidden (281, 6.5); GoldLantern #3 (275, 5) |
| CP3 | 290 | zellige archway | Checkpoint 3 (x 291) |
| 5 | 290-340 | ground | Pickup_GrenadeBox placed at 302 and 310; **locked** E5 trigger 300, arenaCenterX 318: wave 1 = 2 GatlingCart Placed (322, 0), (327, 0); wave 2 = 2 Rifleman right + 2 Rifleman left |
| 6 | 340-380 | ground; arena walls (camera lock) 350-370 view; fountain at 362 | Pickup_HeavyMG at 352, Pickup_Rocket at 368 (placed); **locked** boss E6 trigger 345, arenaCenterX 360, isBossArena, boss spawn (377, 0), Door SpawnPoints (351, 0) and (369, 0) for summons; P5 hidden at fountain (362, 0); stage end wall x 380 |
SafeSpawnMarkers: every ~10 u on solid ground across the stage (builder places them from the geometry table).
Totals: Riflemen 3 + 4 + 4 + 5 + 4 = 20; Grenadiers 1 + 3 + 1 = 5; Carts 3; prisoners 5; lanterns 3.

---

## 9. Test plan

Fakes (`Tests/EditMode/Fakes/`): `FakeEnemyContext`, `FakeBossContext`, `FakeFlowHost`, `FakeHighScoreStore`,
`FakePickupReceiver`, `FakeSession`. PlayMode support: `PlayTestScope` (destroys Systems root, clears registry,
registers fakes), `TestArena` (builds ground + camera bounds in code).

| AC | Test class.method | Mode | Asserts |
|---|---|---|---|
| AC-1 | `PlatformerMotorModelTests.Step_MoveRight_VelocityIsRunSpeed` | Edit | vx == 5.0 +- 0.1 |
| AC-1 | `PlatformerMotorModelTests.Jump_HeldToApex_ApexIs2Point8` | Edit | integrate with g 35, dt 1/60: apex 2.8 +- 0.2 |
| AC-1 | `PlatformerMotorModelTests.Jump_ReleasedEarly_ApexBelow2` | Edit | release after 0.1 s -> apex < 2.0 |
| AC-1 | `PlatformerMotorModelTests.CoyoteAndBuffer_AllowJumpWithinWindows` | Edit | jump 0.09 s after leaving ground OK, 0.11 s not; buffered press 0.1 s before landing jumps |
| AC-1 | `PlayerMovementPlayTests.Jump_RealPhysics_ApexWithinTolerance` | Play | Player prefab-equivalent built in code on a ground box: apex 2.8 +- 0.2 |
| AC-2 | `HealthModelTests.Apply_OneDamageToPlayer_Kills` / `Apply_WhileInvulnerable_Ignored` / `Apply_Pit_IgnoresInvulnerability` / `Apply_SameTeam_Ignored` | Edit | results Killed / Ignored / Killed / Ignored |
| AC-2 | `PlayerDamagePlayTests.EnemyBullet_HitsPlayer_RaisesPlayerDied` | Play | projectile with EnemyShotMask kills player; `EVT_PlayerDied` raised once |
| AC-3 | `AimResolverTests.Resolve_*` (Up, Forward, DownOnlyAirborne, CrouchForward) | Edit | enum + vector per case; grounded+down = CrouchForward not Down |
| AC-3 | `PlayerCrouchPlayTests.Crouch_ColliderHeightIs0_9` | Play | BoxCollider2D.size.y == 0.9 while crouched, 1.4 after |
| AC-4 | `WeaponInventoryTests.Pistol_TryConsume_NeverRunsOut` / `HeavyMG_200Shots_RevertsToPistol` / `PickupSameWeapon_AddsAmmo_ClampedToCap` / `PickupLowerAmmo_DoesNotReduce` | Edit | ammo math, revert raises Changed |
| AC-4 | `FireCooldownTests.Tick_Held1Second_At12PerSecond_Fires12PlusMinus1` | Edit | sum of shots at 60 fps and at 37 fps |
| AC-5 | `SpreadPatternTests.Fan_FivePellets_PlusMinus12Degrees` | Edit | angles -12,-6,0,6,12 (+-0.01) |
| AC-5 | `ExplosionPlayTests.Rocket_DamagesInsideRadius_NotOutside` | Play | dummy at 1.4 u damaged 6, at 1.6 u untouched; player and prisoner at 0.5 u untouched (rule 12) |
| AC-6 | `PlayerLoadoutTests.Grenades_StartAt10_DecrementPerThrow_CapAt20` | Edit | 10 -> 9; AddGrenades(15) -> 20 |
| AC-6 | `ProjectileMotionTests.Grenade_FirstGroundContactBounces_SecondExplodes` / `FuseExpires0_6sAfterBounce` | Edit | bounce returns false then true; IsExpired after 0.6 s |
| AC-6 | `GrenadePlayTests.Grenade_TouchesEnemy_Explodes_Damage5_Radius2` | Play | dummy at 1.9 u takes 5 |
| AC-7 | `MeleeDecisionTests.ShouldKnife_TargetInRange_True` (+ cooldown case) | Edit | |
| AC-7 | `PlayerCombatPlayTests.Fire_EnemyWithin1Unit_KnifesForThree_NoProjectile` | Play | dummy HP 10 -> 7; pool active projectiles == 0 |
| AC-8 | `PrisonerModelTests.TryFree_OnlyOnce` + `PrisonerPlayTests.Rescue_Awards500_SpawnsExactlyOneDrop` | Edit / Play | second free returns false; one Pickup spawned; ScoreAward 500 |
| AC-9 | `EnemyDataAssetTests.Assets_HpAndScore_MatchTuningTable` | Edit | loads `Enemy_*.asset` via AssetDatabase: hp 1/2/10, score 100/200/500; pistol damage 1 -> hits to kill 1/2/10 |
| AC-10 | `RiflemanStateTests.Telegraph_NoShotBefore0_5s` / `GrenadierStateTests...1_2s` / `GatlingStateTests...1_0s` | Edit | FakeEnemyContext records Fire/Lob time >= telegraph start + duration; telegraph flag on |
| AC-10 | `EnemyDataAssetTests.AllTelegraphs_AtLeastHalfSecond` | Edit | data guard |
| AC-11 | `RespawnResolverTests.*` (checkpoint visible, checkpoint behind camera -> marker, no marker -> fallback) | Edit | positions |
| AC-11 | `PlayerLoadoutTests.ResetForRespawn_PistolAnd10Grenades` + `PlayerRespawnPlayTests.Respawn_Invulnerable2_5s` | Edit / Play | bullet at 2.4 s ignored, at 2.6 s kills |
| AC-12 | `GameFlowMachineTests.ZeroLives_ShowsContinue10s_StartContinues` / `ContinueExpired_GameOver` / `FourthContinue_NotOffered` / `Continue_ResetsScoreKeepsRunBest` | Edit | FakeFlowHost call log, session values |
| AC-13 | `ExtraLifeTrackerTests.Update_Thresholds_20k_70k_120k` / `BigJump_AwardsMultiple` / `Reset_AfterContinue` | Edit | |
| AC-14 | `Stage1SceneTests.Scene_Has4Checkpoints_AndLockedEncountersInSections2456` | Edit | opens scene additively via EditorSceneManager; checkpoint indices 0-3 at x ~2/141/216/291; locked zones' arenaCenterX in [60,140], [215,290], [290,340], [340,380] |
| AC-15 | `ForwardCameraModelTests.Step_TargetMovesLeft_CameraNeverDecreases` / `Lock_ClampsToCenter_UnlockResumes` | Edit | |
| AC-15 | `EncounterModelTests.LastEnemyGone_RaisesClearedOnce` + `GoArrowPlayTests.EncounterCleared_ShowsArrow` | Edit / Play | |
| AC-16 | `BossModelTests.Phase_ChangesAt60And30Percent` / `WeakSpotMultiplier_Phase3Is1_5` / `NextAttack_Sequences` | Edit | |
| AC-16 | `BossStateTests.EveryAttack_TelegraphAtLeast0_6s` | Edit | FakeBossContext, all phases |
| AC-17 | `TallyCalculatorTests.Compute_KnownInputs_ExpectedLines` (accuracy cap 5000, time bonus floor 0) | Edit | |
| AC-17 | `GameFlowMachineTests.BossDefeated_Freeze_MissionComplete_Tally` | Edit | order of host calls, durations |
| AC-18 | `HudViewPlayTests.ChannelRaised_TextUpdatedSameFrame` (score, lives, grenades, ammo "inf", prisoners) | Play | text equals after Raise without `yield` |
| AC-19 | `HighScoreTableTests.Insert_SortsDesc_KeepsTop5` / `Qualifies_*`; `PlayerPrefsHighScoreStoreTests.SaveLoad_RoundTrip` (test key, deleted in TearDown) | Edit | |
| AC-19 | `GameFlowMachineTests.FullRun_Title_Stage_Tally_NameEntry_HighScores_Title` | Edit | state sequence |
| AC-20 | `TimeScaleModelTests.Paused_Zero_HitStopIgnored` / `VolumeModelTests.SetPercent_Duck_Effective` | Edit | |
| AC-20 | `PausePlayTests.PausePressed_TimeScaleZero_ResumeOne` | Play | via ISystemInput fake event |
| AC-21 | `InputBindingsTests.RequiredActions_HaveKeyboardAndGamepadBindings` | Edit | loads the actions asset: Move/Jump/Attack/Grenade/Start/Pause each have >= 1 binding in `Keyboard&Mouse` and in `Gamepad`; J/K/L/Enter/Esc present |
| AC-21 | `InputReaderPlayTests.KeyboardJ_And_GamepadWest_SetFirePressed` | Play | `InputTestFixture` (`Unity.InputSystem.TestFramework`) |
| AC-22 | `DestructiblePlayTests.ThreeHits_Breaks_OneFruitDrop_50Points` | Play | |
| AC-23 | `EnemySpawnRulesTests.CanSpawn_*` (cap 8, on-screen OffScreen rejected, < 3 u rejected, Door on-screen allowed) | Edit | |
| AC-24 | `ForbiddenContentTests.ProjectFiles_ContainNoForbiddenNames` | Edit | scans file names + text of `.cs/.asset/.prefab/.unity/.md/.inputactions` under `Assets/_Project`, `Assets/ThirdParty`, `docs/` for a deny-list (franchise title with a space, publisher name, original character/faction names) - the deny-list lives in the test; `MetalSlugX` identifiers and the repo folder name are allowed; every `Assets/ThirdParty/*` folder has a LICENSE file and an entry in `docs/ThirdPartyAssets.md` |

Run: `unity command test run --mode editor` (EditMode) and `--mode playmode` with filters while iterating.

---

## 10. Implementation checklist

Owners: `[code]` gameplay-programmer, `[content]` unity-2d-specialist, `[assets]` asset sourcing
(free-asset-sourcing skill), `[test]` unity-test-engineer. Each `[code]` step ends with
`unity recompile` = 0 errors and its EditMode tests green.

### Track A - [code] (sequential)
- **C0 API skeleton** - every type/signature of section 3 as compiling stubs (methods `throw new NotImplementedException()` or return defaults), all SO types with their fields. *Unblocks T1 and S3-S6.*
- **C1 Core** - HealthModel/Health/Hurtbox/HurtboxRegistry/HitFlash, PooledObject/PoolService/TimedVfx, payload channels, Countdown, Bootstrapper/SystemsRoot, TimeScaleModel/TimeService, SceneLoader, InputReader, Layers/PhysicsBuffers, AnimatorCharacterView/BlinkEffect.
- **C2 Player** - PlatformerMotorModel, AimResolver, PlayerLoadout, PlayerController, PlayerLifecycle.
- **C3 Weapons** - WeaponInventory, FireCooldown, SpreadPattern, MeleeDecision, ProjectileMotion, ProjectileHitRule, Projectile, Explosion, ProjectileFactory, WeaponHolder, MeleeAttack, GrenadeThrower, PlayerCombat.
- **C4 Camera** - ForwardCameraModel, ShakeModel, CameraRig, ScreenShake.
- **C5 Enemies** - EnemyActor, Ballistics, shared states, 3 brains, EnemySpawnRules, EnemySpawner, SpawnPoint.
- **C6 Pickups/Level** - PickupApplier, Pickup, PrisonerModel/Prisoner, Destructible, CheckpointTracker/Checkpoint, RespawnResolver, EncounterModel/EncounterZone, KillZone, StageDirector, ParallaxLayer.
- **C7 Boss** - BossModel, states, ScarabCrusherBrain.
- **C8 Game/Audio** - GameSession, ExtraLifeTracker, AccuracyTracker, TallyCalculator, HighScoreTable/Store, NameEntryModel, ContinueModel, GameFlowMachine, GameFlowController, GameSessionBridge, VolumeModel/SettingsStore, AudioService.
- **C9 UI** - all views + FlowOverlay + ScorePopup.
- **C10 Editor tooling** - `DataAssetBuilder` (needs C0 SO types), `ProjectValidator`, `AgentScripts/Build.cs`.

### Track B - [test] (parallel after C0)
- **T1** EditMode fakes + all EditMode tests of section 9 against the C0 stubs (they fail until C1-C8 land; that's expected - TDD).
- **T2** PlayMode support (`PlayTestScope`, `TestArena`) + PlayMode tests (after C2/C3/C6/C9 respectively).
- **T3** `ForbiddenContentTests`, `InputBindingsTests` (after S1), `Stage1SceneTests` (after S6), `EnemyDataAssetTests` (after S3).
- **T4** Full run: EditMode + PlayMode green; report.

### Track C - [assets] (parallel, no code dependency)
- **A1** Character/enemy/boss sprites: CC0 or commercial-friendly pixel-art soldier/military packs (e.g. Kenney CC0 and other CC0 packs found via the skill); fallback = PlaceholderArtBuilder silhouettes tinted per faction (Legion grey, heroine olive/red).
- **A2** Environment: CC0 tilesets for sand/terracotta buildings, arches; Moroccan-specific props (zellige, lanterns, Bab arch, stalls) as tinted simple shapes if no fitting CC0 asset.
- **A3** Audio: CC0 SFX (explosions, guns, UI, coin) + synthesized placeholders; music loops CC0 (gnawa-inspired original music is a later commission) - user decision D-7.
- **A4** Font: CC0/OFL pixel font. Every pack under `Assets/ThirdParty/<Source>_<Pack>/` with LICENSE + ledger entry in `docs/ThirdPartyAssets.md`.

### Track D - [content] unity-2d-specialist (via builders, live Editor)
| Step | Work | Depends on |
|---|---|---|
| **S1** | `ProjectSetupBuilder` + run: layers, sorting layers, matrix, fixed dt, input actions, TMP essentials, NoFriction | nothing (start now) |
| **S2** | `PlaceholderArtBuilder` + run: placeholder sprites, "!" icon, flash material | nothing |
| **S3** | Run `DataAssetBuilder` (all section 4 assets + event channels + audio cue shells) | C0, C10 |
| **S4** | `AnimatorBuilder` + run (AC_Player/Enemy/Boss/Prisoner) | C1 (`AnimParams`) |
| **S5** | `PrefabBuilder` + run: projectiles, VFX, pickups, level prefabs | C1, C3, C6, S2, S3 |
| **S6** | `PrefabBuilder`: Player, enemies, boss, HUD, Systems (Resources) | C2, C5, C7, C8, C9, S4, S5 |
| **S7** | `SceneBuilder`: Title + Stage1_Medina greybox (section 8.4 table), build settings | S6, C4 |
| **S8** | Art pass: import A1-A4 via sprite slicing/atlases, assign clips / override controllers, parallax, pixel-perfect check (`2d-pixel-perfect` skill) | S7, A1-A4 |
| **S9** | Play-through capture (screenshots per section) + `MetalBlitz/Validate` = 0 errors | S8, C1-C9 |

Restore point (clean `git status` / commit) before each S-step that modifies scenes or prefabs.

---

## 11. Risks & decisions

### ADRs
- **ADR-1 Plain C# models + thin MBs.** All rules (motor, weapons, spawn rules, encounter, boss phases, flow, scoring)
  are plain classes -> ~80 % of ACs are EditMode tests. Cost: one adapter per model. Alternative (logic in MBs) rejected: untestable.
- **ADR-2 Sweep-query projectiles instead of Rigidbody2D triggers.** No tunnelling at 22 u/s, no kinematic-vs-static
  contact caveats, no layer-matrix entries for projectiles, deterministic. Cost: hand-written bounce for grenades (small).
- **ADR-3 ServiceRegistry for ~8 cross-scene services + SO event channels for broadcasts.** Avoids singletons-everywhere
  and `Find*`; tests register fakes. Alternative "runtime anchor" SOs rejected as heavier for this size.
- **ADR-4 Systems prefab loaded by `RuntimeInitializeOnLoadMethod` from `Resources/`** instead of a Bootstrap scene:
  Play works from any scene; one `Resources` asset only. Alternative Bootstrap scene + additive loading rejected (slower iteration).
- **ADR-5 No generated Input wrapper**; `InputReader` finds actions by name from the project-wide asset. Avoids touching
  the importer `.meta`; names centralised in `InputActionNames`; covered by `InputBindingsTests`.
- **ADR-6 No AudioMixer in MVP**; volumes in `VolumeModel` applied to AudioSources + `AudioListener.volume`. Mixer can
  be added later behind `IAudioService` without touching gameplay.
- **ADR-7 Builders in `Scripts/Editor/Builders` + thin `AgentScripts/Build.cs`** -> reproducible prefabs/scenes, both
  for humans (menu) and agents (`script run`), respecting the no-hand-edit rule.
- **ADR-8 Float damage** so the x1.5 weak spot is exact on 1-damage bullets (240 HP boss).

### Risks
| Risk | Mitigation |
|---|---|
| Domain reload is **disabled** (Enter Play Mode options) -> stale statics/events | every static resets in `SubsystemRegistration`; channels clear subscribers in `OnDisable`; reviewers check new statics |
| `Physics2D.IgnoreLayerCollision` persistence from an Editor script | builder re-reads `GetIgnoreLayerCollision` and saves assets; fallback `SerializedObject(Physics2DSettings.asset)` `m_LayerCollisionMatrix` |
| TMP essentials import API is internal-ish | fallback menu item; else legacy `Text` is not used - ask user |
| Boss charge must be jumpable (2.0 u contact box vs 2.8 u apex) | tuning in `BossData.contactBoxSize`; playtest S9 |
| Grenade arc v = 9 u/s at 50 deg gives ~4.6 u range on flat ground at g 20 | throwAngle/gravity in data; playtest |
| Free art may not match the Moroccan setting | tinted shapes fallback; art swap is data-only |
| PlayMode tests with the Systems bootstrap | `PlayTestScope` destroys it per test |
| Respawn position (I-2) may feel odd in section 3 gaps | SafeSpawnMarkers on each roof segment |

### Decisions needing the user (status stays `needs-validation` until answered)
- **D-1** Interpretations I-1..I-12 in section 1.1 (especially extra-life thresholds I-1, respawn position I-2, door spawns I-3, P4/1-Up I-5, high score after continue I-7).
- **D-2** New top-level runtime folder `Game/` (namespace `MetalSlugX.Game`) and the namespace exceptions `MetalSlugX.Cameras` / `MetalSlugX.EditorTools` (CLAUDE.md layout updated accordingly).
- **D-3** Input bindings change in section 8.1 (remove Enter from Attack, remove gamepad East from Crouch, add Grenade/Start/Pause).
- **D-4** No AudioMixer in MVP (ADR-6).
- **D-5** Prisoner display names in 4.4 are placeholders - confirm or provide (cultural review is still an open design item).
- **D-6** Fixed timestep 1/60 s instead of the default 0.02 s.
- **D-7** Music: CC0 placeholder loops now; original gnawa/chaabi-inspired tracks later (commission or own production).

---

## Implementation notes (gameplay-programmer, C0-C10)

Deviations and additions; public names of section 3 are unchanged. C0 stubs and the real implementations were written in one pass (everything compiled from the first commit of code), so the test engineer can rely on real behaviour.

**Data defaults.** Every ScriptableObject has field initializers equal to the section 4 values (`CreateInstance<PlayerData>()` = Rhea, `ThrowableData` = 10/20, ...). Enemy data subclasses set their values in the constructor (hp/score/telegraph/cooldown). `EnemyData` carries `Telegraph` and `Cooldown` for all enemies (`GrenadierData.WindUp`, `GatlingCartData.SpinUp` are aliases) and an optional `DeathExplosion`.
**Added helpers (additive):** `WeaponData.CreateRuntime(...)`, `HealthModel.ClearInvulnerable()`, `Hurtbox.Bind(MonoBehaviour)`, `PlatformerMotorModel(float runSpeed, jumpVelocity, jumpCut, coyote, buffer, maxFall)` ctor, `PlatformerMotorModel.SetFacing`, `FireCooldown.Reset`, `ProjectileMotion.SetPosition`, `VolumeModel.SetMasterPercent/GetMasterPercent` (Master is not an `AudioCategory`), `AccuracyTracker.Shots/Hits`, `NameEntryModel.CharAt`, `EnemyFsm`/`EnemyStateFactory.CreateRifleman|CreateGrenadier|CreateGatling(ctx, data, kind)` and `BossFsm.Create(ctx, model, data, onChain, onDeathFinished)` (pure C# entry points for state tests; drive with `fsm.Tick(dt)`), `EnemyStateBase.PendingNext` (the requested next state when no machine is bound), `EnemyIdleState` (extra shared state), `BossArenaInfo` struct, `IBannerService` (Core/Services; implemented by `BannerView`, used by the boss for the WARNING banner), `GameFlowMachine.EnterTitle()` / `OnMenuShowHighScores()`, `GameRules` extra fields (`playerDownSeconds`, `titleSceneName`, `titleMusic`, `resultsMusic`), `ScorePopupSpawner`, `Pickup.placedData` (scene-placed pickups), `IFlowView` (UI) with `FlowOverlay` events.
**Behaviour choices.**
- `GameFlowMachine`: starts in `Boot`; first `Tick` (or `EnterTitle()`) goes to `Title`; `OnStageReady` from Boot/Title/LoadingStage starts a new game and the intro. First Start press on the title is handled by `TitleScreenView` (coin + menu), the machine ignores Start in Title. `OnPausePressed` toggles pause/resume. No credits left when the player is down -> straight to GameOver (no prompt).
- `CheckpointTracker.Current` starts at 0 (stage start = checkpoint 0); `Activate(0)` returns false.
- `EnemyActor.Despawned` is raised once when the enemy leaves play: at death (so waves clear when the last enemy dies, not 1.5 s later) or on release if it never died. `EnemyActor.Kill(false)` uses Pit damage from Neutral source (no score, no hit-stop/sfx).
- `PlayerLifecycle`/`PlayerController`/`PlayerCombat`/`CameraRig`/`GameFlowController`/`StageDirector` register themselves in `ServiceRegistry` under their concrete type so other components find them without `Find*`. `StageDirector` reaches the flow via `GameFlowController.PlayerRespawnRequested` (C# event) instead of extending `IStageContext`.
- `ICameraBounds.IsOnScreen(p, margin)`: positive margin expands the view (tolerant). `CameraRig` has an extra `mission` field for stage min/max X.
- Boss: spray fan of 60 deg = +-30 deg around the player direction; phase 3 cycle is Charge, Spray, Shells and a phase-3 charge chains into the next attack without recover time; `BossDeathState` raises chain callbacks, then the brain tweens Krane to `fountainAnchor` (1 s) before `BossDefeated` + `ScoreAward(10000)`.
- `PickupApplier.Apply` handles Score, but `Pickup` raises `ScoreAward` for score pickups (so popup + session score stay a single path); the other kinds go through `PickupApplier`.
- HUD uses `TMP_Text.text = value.ToString()` (not `SetText("{0}", v)`) because TMP does not update `.text` for formatted SetText, which AC-18 tests read; values change rarely so no per-frame allocation. Infinite ammo shows `inf`.
- `Projectile.BindAccuracyChannel(VoidEventChannel)`: factory binds `EVT_PlayerShotHit`; accuracy counts once per projectile, explosions count through `Projectile.CountHit`.

**Builders.** `DataAssetBuilder`, `AnimatorBuilder`, `PrefabBuilder` (+ `HudBuilder`, `SystemsPrefabBuilder`, `UiKit`, `PrefabKit`), `SceneBuilder`, `ProjectValidator`, `BuildMenu`, `AgentScripts/Build.cs` (`Data/Animators/Prefabs/Scenes/Validate/All`). `ProjectSetupBuilder` and `PlaceholderArtBuilder` were not written: the content specialist's `AgentScripts/ProjectSetup.cs` / `PlaceholderArt/` cover them. Order: `Build.Data`, `Build.Animators`, `Build.Prefabs`, `Build.Data` (second pass wires prefab refs into data), `Build.Scenes`. All run with 0 errors; `Build.Validate` = 0 after the PickupData minimum was fixed to 9. A smoke play of `Stage1_Medina` verified: flow reaches Playing, player grounded, E1a spawns an off-screen Rifleman, the rifleman kills the player, ContinuePrompt appears.
**Open:** audio cue clips, real sprites/animation clips/override controllers, TMP pixel font asset, flash material, Title heroine idle animation, per-section playtest tuning.

**Review round 1 changes (gameplay-programmer).**
- Pause now calls `SetGameplayInput(false)` (resume: `true`); `InputReader.Enabled = false` flushes the jump/fire/grenade latches; `PlayerCombat` also skips when `Time.deltaTime <= 0` (hit-stop).
- `Explosion.ApplyDamage` and `MeleeAttack.Slash` copy targets out of `PhysicsBuffers` into caller-owned buffers (`HurtboxGather`, depth-indexed for explosions) before applying damage; the static `HashSet` scratch sets are gone.
- Boss arena starts once (`EncounterZone._bossStarted`); `EnemyActor.Initialize` and `ScarabCrusherBrain.Begin` sync `Rigidbody2D.position` to the transform.
- `PlayerController.Teleport` clears walk-in/input latches and snaps the camera only if the target is off-screen. `ForwardCameraModel` lock no longer pulls the camera backward (clamps to the lock centre only while `X <= centre`). `StageDirector` seeds checkpoint 0 from the player start and forward-fills missing indices.
- Dropped `Pickup`s release after `dropLifetime` (12 s) or when 6 u behind the camera. `Projectile.Launch` clears its trail; `Explosion.OnDespawned` stops/clears particles. `PlayerCombat.Awake` validates melee/weaponHolder/thrower/data.
- Fake-null: `UnityRef.IsAlive(object)` (Core) replaces `?.` on Unity-backed references. `GameFlowController` uses `IGameSession as GameSession` with an error log instead of a hard cast. Music crossfade drops a still-fading older track; gravity divide guarded.
