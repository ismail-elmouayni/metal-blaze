---
feature: Architecture
gameplay: docs/gameplay/README.md
status: approved
confidence: 82
updated: 2026-11-29
---

# Metal Blitz - Software architecture

Product: **Metal Blitz** (original 2D run-and-gun). Code name / namespaces: `MetalSlugX.*`.
Engine: Unity 6000.6.11f1, URP 17.6 2D Renderer, Input System 1.20, uGUI + TextMeshPro, Test Framework 1.8.
This file is the cross-feature contract; feature specs in this folder add detail and must not contradict it.

## 1. Principles
1. **Plain C# core, thin MonoBehaviours.** Rules live in plain classes (`*Model`, `*Rules`, `*Calculator`,
   FSM states) that take data + interfaces in their constructor. MonoBehaviours read input/physics, call the
   model, apply the result. Target: most acceptance criteria are covered by EditMode tests.
2. **Composition** - small components (`Health`, `Hurtbox`, `WeaponHolder`, `MeleeAttack`, `AnimatorCharacterView`...)
   combined on prefabs. No deep inheritance (only `PooledObject` and `EnemyData` bases).
3. **Data-driven** - every tunable number is in a ScriptableObject under `Assets/_Project/Data/`.
4. **Decoupled** - broadcasts via ScriptableObject event channels; the few cross-scene services via `ServiceRegistry`.
   No `Find*`, no `GameObject.Find`, no singletons except `SystemsRoot.Instance` (bootstrap only).
5. **Pooled** - everything spawned at runtime goes through `IPoolService` / `ComponentPool<T>` (`UnityEngine.Pool.ObjectPool<T>`).
6. **Swappable visuals** - logic talks to `ICharacterView`; sprites/animator controllers/override controllers are
   referenced by prefabs and data, never by code.
7. **Editor work is scripted** - prefabs, scenes, data assets and project settings are produced by idempotent
   builders (`Scripts/Editor/Builders`, run through `AgentScripts/Build.cs`) because `.unity/.prefab/.asset/.meta`
   files are never hand-edited.

## 2. Assemblies and dependency direction
```
MetalSlugX.Runtime  (Assets/_Project/Scripts/Runtime)      refs: Unity.InputSystem, Unity.RenderPipelines.Universal.Runtime,
        ^   ^   ^                                                 Unity.RenderPipelines.Universal.2D.Runtime, UnityEngine.UI, Unity.TextMeshPro
        |   |   +-- MetalSlugX.Editor           (Scripts/Editor, Editor only)      namespace MetalSlugX.EditorTools
        |   +------ MetalSlugX.Tests.EditMode   (Tests/EditMode, Editor only, UNITY_INCLUDE_TESTS, nunit)
        +---------- MetalSlugX.Tests.PlayMode   (Tests/PlayMode, + Unity.InputSystem.TestFramework)
```
One-way only: nothing references Editor or Tests. Runtime is a single assembly for the slice (split per feature
only if compile times exceed ~5 s). All four `.asmdef` files exist.

## 3. Folder layout and namespaces
```
Assets/_Project/
  Scripts/Runtime/  Core/{Damage,Pooling,Events,StateMachine,Services,Input,Physics,Visuals}
                    Player/ Weapons/ Enemies/{Boss} Vehicles/ Pickups/ Level/ Camera/ Game/ Audio/ UI/
  Scripts/Editor/   Builders/ Validation/
  Tests/EditMode/<Feature>/  Tests/EditMode/Fakes/   Tests/PlayMode/<Feature>/  Tests/PlayMode/Support/
  Data/             Player/ Weapons/{Projectiles,Explosions} Enemies/ Pickups/ Prisoners/ Level/ Rules/ Events/ Audio/Cues/ Physics/
  Prefabs/          Player/ Enemies/ Projectiles/ VFX/ Pickups/ Level/ UI/
  Resources/        Systems.prefab   (the only Resources asset)
  Scenes/           Title.unity  Stage1_Medina.unity
  Art/{Sprites,Animations,Materials}  Audio/  UI/
AgentScripts/Build.cs   (agent entry points for the builders; outside Assets/)
```
- Namespace = `MetalSlugX.<TopFolder>`; deeper folders are organisational (no extra namespace segment).
- Exceptions (type-name clashes): `Camera/` -> `MetalSlugX.Cameras` (avoids shadowing `UnityEngine.Camera`),
  Editor assembly -> `MetalSlugX.EditorTools` (avoids shadowing `UnityEditor.Editor`).
- `Game/` (session, scoring, flow, high scores) is a new top folder relative to the original CLAUDE.md list.

## 4. Core services and bootstrap
| Service (interface) | Implementation | Scope | Registered by |
|---|---|---|---|
| `IPlayerInput`, `ISystemInput` | `InputReader` | persistent | `SystemsRoot` |
| `ITimeService` | `TimeService` (only writer of `Time.timeScale`: pause + hit-stop) | persistent | `SystemsRoot` |
| `ISceneLoader` | `SceneLoader` | persistent | `SystemsRoot` |
| `IAudioService` | `AudioService` | persistent | `SystemsRoot` |
| `IGameSession` | `GameSession` (plain C#) | persistent | `SystemsRoot` |
| `IHighScoreStore`, `ISettingsStore` | PlayerPrefs JSON stores | persistent | `SystemsRoot` |
| `IPoolService` | `PoolService` | stage scene | itself (Awake) |
| `IProjectileFactory` | `ProjectileFactory` | stage scene | itself |
| `IEnemySpawner` | `EnemySpawner` | stage scene | itself |
| `ICameraBounds` | `CameraRig` | stage scene | itself |
| `IStageContext` | `StageDirector` | stage scene | itself |

Bootstrap: `Bootstrapper` (`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)`) instantiates
`Resources/Systems.prefab` once and marks it `DontDestroyOnLoad`, so Play works from any scene.
`ServiceRegistry` **[done]** is a static `Type -> object` map, cleared at `SubsystemRegistration`.
Rule: register in `Awake`, resolve in `Start` (never in `Awake`/`OnEnable`). Scene services unregister in `OnDestroy`.

**Enter Play Mode options: domain reload is disabled in this project.** Every static field must be reset in a
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method; event channels clear their
subscribers in `OnDisable` (already in `EventChannel<T>` / `VoidEventChannel`).

## 5. Event channels
Base types **[done]**: `EventChannel<T>`, `VoidEventChannel`, `IntEventChannel`, `FloatEventChannel` (`MetalSlugX.Core`).
Payloads are `readonly struct`s. Assets live in `Data/Events/` with prefix `EVT_`. Listeners subscribe in `OnEnable`,
unsubscribe in `OnDisable`. Raisers and listeners are referenced through serialized fields set by the builders.
Full list: [MetalBlitzVerticalSlice.md section 4.6](MetalBlitzVerticalSlice.md#46-event-channels-events).
Use C# events (not channels) inside one prefab (e.g. `Health.Died` -> `EnemyActor`).

## 6. Damage model
`IDamageable.TakeDamage(in DamageInfo) -> DamageResult` **[done]**; `DamageInfo` carries float `Amount`, `Direction`,
`Source`, `SourceTeam`, `Kind` (`Bullet/Explosion/Melee/Contact/Pit`). Same-team damage is ignored (no self-splash);
`Team.Neutral` receivers (stalls) accept both teams; `Pit` ignores invulnerability. Hits are found by **physics queries**
(CircleCast/OverlapCircle/OverlapBox with `ContactFilter2D`), resolved to receivers through `HurtboxRegistry`
(collider -> `Hurtbox`, no `GetComponent` in hot paths). `Hurtbox` applies a damage multiplier (boss weak spot).

## 7. Pooling strategy
`ComponentPool<T>` **[done]** wraps `ObjectPool<T>` (prewarm, max, `collectionCheck: false`). `PooledObject` base adds a
release callback and a double-release guard (`ReturnToPool()`); pooled objects never call `Destroy`. `PoolService`
(per stage scene) keys pools by prefab, prewarmed from `PoolPrewarmData`. Reset state in `OnSpawned`, not `OnEnable`.
Capacities: [MetalBlitzVerticalSlice.md section 7](MetalBlitzVerticalSlice.md#7-pooling--performance).

## 8. Update order and time
| Order | Script |
|---|---|
| -1000 | `SystemsRoot` (service registration) |
| -900 | `GameFlowController` |
| -500 | `TimeService` |
| -200 | `PoolService` |
| -100 | `InputReader` |
| 0 | gameplay |
| 100 | `CameraRig` (LateUpdate) |
Movement in `FixedUpdate` (fixed timestep 1/60 s), input in `Update`, camera in `LateUpdate`. UI timers and banners use
unscaled time; gameplay uses scaled time. Pause = `timeScale 0` via `ITimeService` only.

## 9. Physics layers (summary)
6 Ground, 7 Platform, 8 Player, 9 Enemy, 10 Pickup, 11 Prisoner, 12 Destructible, 13 LevelTrigger, 14 Body, 15 Projectile.
Matrix: Player <-> Ground/Platform/Pickup/Prisoner/LevelTrigger; Enemy <-> Ground/Platform; Body <-> Ground/Platform; all else off.
Constants in `MetalSlugX.Core.Layers`. Details: [MetalBlitzVerticalSlice.md section 6](MetalBlitzVerticalSlice.md#6-physics-layers--tags).

## 10. Input
Project-wide actions asset `Assets/Settings/InputSystem_Actions.inputactions` (maps `Player`, `UI`, new `System`).
No generated wrapper: `InputReader` caches actions by name (`InputActionNames`). Gameplay reads `IPlayerInput`
(edge-latched `Consume*Pressed()`), flow/UI read `ISystemInput`. UI uses `InputSystemUIInputModule` in the single
persistent `EventSystem`.

## 11. UI, audio, save
- UI: uGUI + TextMeshPro; HUD per stage scene, all flow overlays (banner, pause, options, continue, tally, name entry,
  high scores) in the persistent Systems canvas. Canvas Scaler 640x360.
- Audio: `AudioCue` SOs raised through `EVT_Sfx`/`EVT_Music`; `AudioService` pools 16 voices + 2 music sources;
  volumes in `VolumeModel` (no AudioMixer in MVP).
- Save: PlayerPrefs JSON - `mbx.highscores.v1` (top 5), `mbx.vol.*`.

## 12. Conventions (in addition to CLAUDE.md and `.claude/rules/`)
- Builders are idempotent, log every asset they touch, and return an error count; agents run them with
  `unity command script run --file AgentScripts/Build.cs --entry Build.<Step>`.
- Data asset names: `<Type>_<Name>` (`Weapon_HeavyMG`, `Enemy_Rifleman`, `Proj_Rocket`, `EVT_PlayerDied`);
  prefabs: `PRJ_`, `VFX_`, `ENM_`, `BOSS_`, `UI_` prefixes.
- Telegraph minimums (0.5 s enemies, 0.6 s boss) are validated by `ProjectValidator` and tests.
- Original IP only: never SNK names/assets; `ForbiddenContentTests` guards it.

## 13. Feature spec index
| Spec | Gameplay doc | Status | Confidence |
|---|---|---|---|
| [MetalBlitzVerticalSlice](MetalBlitzVerticalSlice.md) (player, weapons, enemies, boss, Stage 1, flow, HUD, audio, save, tests) | [gameplay](../gameplay/MetalBlitzVerticalSlice.md), [Stage1](../gameplay/Stage1_Medina.md) | needs-validation | 80 |
| Vehicle "Humphrey", mid-boss, flame/laser, co-op, rebinding | - | Later | - |

## 14. What exists in the repo (architect skeleton)
- Asmdefs: `Scripts/Runtime/MetalSlugX.Runtime.asmdef`, `Scripts/Editor/MetalSlugX.Editor.asmdef`,
  `Tests/EditMode/MetalSlugX.Tests.EditMode.asmdef`, `Tests/PlayMode/MetalSlugX.Tests.PlayMode.asmdef`.
- Core: `Team`, `DamageKind`, `DamageResult`, `DamageInfo`, `IDamageable`, `IPoolable`, `ComponentPool<T>`,
  `EventChannel<T>`, `VoidEventChannel`, `IntEventChannel`, `FloatEventChannel`, `IState`, `StateMachine`, `ServiceRegistry`.
- Tests: `Tests/EditMode/Core/CoreSmokeTests.cs` (3 tests, passing).
