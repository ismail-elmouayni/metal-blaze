---
name: new-weapon
description: Create a new data-driven weapon for the run-and-gun - WeaponData and ProjectileData fields, firing behaviour, pooled projectiles, pickup, design entry and EditMode tests.
argument-hint: "<WeaponName> [short description]"
disable-model-invocation: true
---

# New weapon

Arguments: `$ARGUMENTS` – PascalCase weapon name + optional description (e.g.
`HeavyMachineGun fast spread fire, 200 ammo`).

1. **Design first**: read `docs/gameplay/Weapons.md` and `docs/game-design/Weapons.md`; if the
   weapon's tuning row and feel notes are missing, ask the `game-designer` agent to add them. Pickup letter/icon, ammo, fire mode, damage, spread,
   projectile speed, pierce, hit-stop, screen shake, SFX/VFX.
2. **Shared foundation** (create once if missing, `Scripts/Runtime/Weapons/`, namespace
   `MetalSlugX.Weapons`; see `unity-csharp-patterns`):
   - `WeaponData : ScriptableObject` – `id`, `displayName`, `fireMode` (SemiAuto/Auto/Burst/Charge/
     Beam), `fireRate`, `burstCount`, `spreadDegrees`, `projectilesPerShot`, `maxAmmo`
     (-1 = infinite), `projectile` (ProjectileData), `muzzleFlash`, `fireSfx`, `recoil`,
     `screenShake`, `hitStopMs`.
   - `ProjectileData : ScriptableObject` – `speed`, `damage`, `lifetime`, `pierceCount`,
     `gravityScale`, `explosionRadius`, `hitMask`, `prefab`.
   - `WeaponController` (fires the equipped `WeaponData` toward the 8-direction aim, falls back to
     the pistol when ammo hits 0), `Projectile : MonoBehaviour, IPoolable`, `ProjectilePool`
     (`UnityEngine.Pool.ObjectPool<Projectile>` per projectile prefab), `WeaponPickup`.
   - Pure logic class `WeaponFireLogic` (cooldown, ammo, burst counting, spread angles) so it can
     be unit-tested without a scene.
3. **This weapon**: usually **data only** (a new `WeaponData` + `ProjectileData` asset). Add code
   only for a new `fireMode` or special projectile behaviour (e.g. homing, flame, laser beam).
4. **Tests**: `Tests/EditMode/Weapons/<WeaponName>Tests.cs` – fire rate respected, ammo
   decrements and falls back to pistol, spread angles symmetric, burst count correct.
5. **Editor side** via the live Editor (`unity-editor-loop`, `unity-pipeline`): write a builder
   `AgentScripts/Create<WeaponName>.cs` and run it with `unity command script run --file ... --entry ...`
   to create `Data/Weapons/<WeaponName>.asset` and its projectile data/prefab
   (`ScriptableObject.CreateInstance` + `AssetDatabase.CreateAsset`) – never hand-write `.asset` YAML.
6. Recompile, console check, run tests, report.
