---
name: new-enemy
description: Create a new data-driven enemy type for the run-and-gun - EnemyData ScriptableObject fields, state-machine behaviour, pooling hook, design entry and EditMode tests.
argument-hint: "<EnemyName> [short behaviour description]"
disable-model-invocation: true
---

# New enemy

Arguments: `$ARGUMENTS` – PascalCase enemy name + optional behaviour (e.g.
`RifleSoldier patrols, ducks, shoots 3-round bursts`).

1. **Design first**: read `docs/gameplay/Enemies.md` and `docs/game-design/Enemies.md`. If the
   enemy has no entry, ask the `game-designer` agent to add one (role, HP, speed, attack pattern
   with telegraph, score value, drops, death variants, acceptance criteria). Follow the
   architecture spec for class names; ask the `unity-architect` if the foundation below is missing
   from it.
2. **Shared foundation** (create once if missing, in `Scripts/Runtime/Enemies/`, namespace
   `MetalSlugX.Enemies`; follow the `unity-csharp-patterns` skill):
   - `EnemyData : ScriptableObject` – `maxHealth`, `moveSpeed`, `detectionRange`, `attackRange`,
     `attackCooldown`, `contactDamage`, `scoreValue`, `dropTable`, `projectile` (ProjectileData).
   - `EnemyBase : MonoBehaviour, IDamageable, IPoolable` – health, hurt flash, death → event +
     release to pool; owns an `EnemyStateMachine`.
   - `IEnemyState` (`Enter/Tick/FixedTick/Exit`) and common states: `PatrolState`, `ChaseState`,
     `AttackState`, `HurtState`, `DeadState`.
3. **This enemy**: `Scripts/Runtime/Enemies/<EnemyName>/<EnemyName>.cs` (sealed, derives
   `EnemyBase`) plus only the states that are specific to it. Behaviour parameters come from
   `EnemyData`, not literals.
4. **Tests**: `Tests/EditMode/Enemies/<EnemyName>Tests.cs` covering state transitions (e.g.
   Patrol→Chase when player within detection range, Dead after damage ≥ HP, cooldown respected),
   using the pure state-machine/logic classes.
5. **Editor side** (through the live Editor, never by editing YAML – see `unity-editor-loop` and
   `unity-pipeline`): write a builder `AgentScripts/Create<EnemyName>.cs` and run it with
   `unity command script run --file AgentScripts/Create<EnemyName>.cs --entry <Type.Method>` to
   create `Data/Enemies/<EnemyName>Data.asset` (`ScriptableObject.CreateInstance` +
   `AssetDatabase.CreateAsset`) and – if sprites exist – a prefab with SpriteRenderer,
   Rigidbody2D, Collider2D, Animator, the component and the data assigned
   (`PrefabUtility.SaveAsPrefabAsset`). If art is missing, ask the `unity-2d-specialist` agent or
   leave a TODO list.
6. Recompile, check the console, run the new tests (`unity-run-tests`), report.
