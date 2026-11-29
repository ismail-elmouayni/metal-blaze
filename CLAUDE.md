# Metal Blitz – project brief

> Repo/folder and C# namespaces keep the legacy name `MetalSlugX`; the product name is **Metal Blitz**.

A 2D run-and-gun action game inspired by the classic arcade genre (Metal Slug style): side-scrolling
missions, many weapons, vehicles, rescuable prisoners, bosses. **Original IP only** – never use ripped
SNK sprites, sounds, names or logos. Use free, properly licensed assets (see the `free-asset-sourcing` skill).

## Engine & stack
- Unity **6000.6.11f1**, **URP 17.6 with the 2D Renderer** (`Assets/Settings/Renderer2D.asset`).
- Packages: Input System 1.20 (new input only – `Assets/Settings/InputSystem_Actions.inputactions`),
  2D Animation / Aseprite / PSD importers, Tilemap + Tilemap Extras, SpriteShape, Timeline, uGUI,
  Unity Test Framework 1.8, `com.unity.pipeline` (CLI bridge to the live Editor).
- Physics: 2D physics (`Rigidbody2D`, `Collider2D`). Pixel art → Pixel Perfect Camera.
- APIs change between versions: when unsure, check the docs for **6000.6** (`unity docs <Class> --content`) or ask
  the `unity-docs-researcher` agent. Prefer `rb.linearVelocity` over obsolete `velocity`,
  `FindFirstObjectByType` over `FindObjectOfType`, `Object.Destroy`/pools over runtime `Instantiate` spam.

## Folder layout (target)
```
Assets/_Project/
  Scripts/Runtime/   MetalSlugX.Runtime.asmdef   namespace MetalSlugX.<Feature>
    Core/ Player/ Weapons/ Enemies/ Vehicles/ Pickups/ Level/ Game/ UI/ Audio/ Camera/
    (exceptions: Camera/ -> namespace MetalSlugX.Cameras; Editor code -> MetalSlugX.EditorTools)
  Scripts/Editor/    MetalSlugX.Editor.asmdef    (Editor platform only; Builders/ for prefab/scene/data builders)
  Resources/Systems.prefab                       persistent services root (only Resources asset)
  Tests/EditMode/    MetalSlugX.Tests.EditMode.asmdef
  Tests/PlayMode/    MetalSlugX.Tests.PlayMode.asmdef
  Data/              ScriptableObject configs (WeaponData, EnemyData, ...)
  Prefabs/ Scenes/ Art/{Sprites,Animations,Materials,Models} Audio/ UI/
Assets/ThirdParty/<Source>_<Pack>/   imported free assets + their LICENSE file
docs/
  gameplay/          summarized gameplay design (game-designer) – README.md + <Feature>.md
  game-design/       detailed software architecture & implementation specs (unity-architect),
                     the input of gameplay-programmer – README.md + <Feature>.md
  ThirdPartyAssets.md   credits ledger for imported free assets
```
Design docs carry front matter `status` + `confidence`. A doc with confidence **≥ 90%** is
auto-approved; **< 90%** (`needs-validation`) must be validated by the user before it is built on.
Build a whole feature with `/implement-feature <description> [--validate=true]` (gameplay design →
architecture spec → code/content → review → tests; design docs auto-approved at ≥ 90% confidence
unless `--validate=true`). Smaller generators: `/scaffold-feature`, `/new-enemy`, `/new-weapon`.

## C# conventions
- `PascalCase` types/methods/properties, `_camelCase` private fields, `camelCase` locals/params.
- `[SerializeField] private` instead of public fields; expose read-only properties.
- One MonoBehaviour per file, file name = class name. Namespaces mirror folders.
- Cache components in `Awake`; never `GetComponent`/`Find`/LINQ/string concat in `Update`.
- Config in ScriptableObjects, not hard-coded numbers. Bullets/enemies/VFX use `UnityEngine.Pool.ObjectPool<T>`.
- Communicate via C# events / ScriptableObject event channels, not singletons-everywhere.
- `UnityEditor` code only in Editor assemblies or behind `#if UNITY_EDITOR`.

## Hard rules
- **Never hand-edit** `.unity`, `.prefab`, `.asset`, `.meta`, `.controller`, `.anim`, `.mat` files
  (blocked in settings). Change scenes/prefabs/assets through the live Editor with the Unity CLI
  (`unity command ...`, see the `unity-editor-loop` skill) – or describe the change for the user.
- Move/rename assets only through the Editor so `.meta` GUIDs follow. Commit `.meta` files with assets.
- Never read `Library/`, `Temp/`, `UserSettings/`. Never run `unity command console clear`.
- Make a restore point (`git status` clean / commit) before Editor-driven scene changes.
- Ask before installing packages, Editors, or importing large third-party packs.

## Definition of done
1. `unity recompile --project-path .` reports **0 errors** (Editor open), or batch tests compile.
2. `unity command console status` shows no new errors since your saved cursor.
3. Relevant EditMode tests pass: `unity command test run --mode editor` (Editor open) or
   `unity test . --mode EditMode` (Editor closed) – see the `unity-run-tests` skill.
4. Short report: what changed, what was verified, what remains.

## Agents (`.claude/agents/`)
`unity-architect` (design/asmdefs, opus) · `gameplay-programmer` · `unity-2d-specialist` ·
`unity-3d-specialist` · `game-designer` · `unity-code-reviewer` (read-only) · `unity-test-engineer` ·
`unity-debugger` · `unity-performance-optimizer` · `unity-docs-researcher` (haiku).
Skills: project skills in `.claude/skills/` – **`unity-pipeline`** (Editor command reference: recompile,
in-Editor tests, `script run`/`eval`, Play mode, capture), `unity-editor-loop`, `unity-run-tests`,
`read-unity-log`, `unity-csharp-patterns`, `free-asset-sourcing`, `project-auditor-fixes`,
`fix-3d-physics-collisions`, and on demand `localize-unity-project`, `build-multiplayer-game`,
`create-xr`, `manage-cloud-build`. The official Unity plugin (`unity@claude-plugins-official`) adds
`unity-cli`, `2d-pixel-perfect`, `create-2d-physics`, `create-tile-palette-or-rule-tiles`,
`sprite-editor`, `manage-sprite-atlas`, `ui-ugui`, `craft-game-floors`, `optimize-audio`, ...
Agents preload the skills they need (`skills:` in their frontmatter). Editor builder scripts for
bulk work live in `AgentScripts/` (outside `Assets/`, versioned).
