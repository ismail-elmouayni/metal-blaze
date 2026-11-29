---
name: unity-editor-loop
description: Closed-loop workflow for changing this Unity project safely through the Unity CLI - check the live Editor, save a console cursor, recompile, read only new errors, drive the Editor (create/modify GameObjects, run C# via script eval, enter Play mode) instead of hand-editing scene files. Use whenever C# was changed or scenes/prefabs/assets must be modified.
---

# Unity Editor loop (Unity CLI + com.unity.pipeline)

The project has `com.unity.pipeline` installed, so `unity command` can drive an **open** Editor.
Always run commands from the project root (or pass `--project-path .`). This skill is the
project's short checklist; the **command reference is the project skill `unity-pipeline`**
(`.claude/skills/unity-pipeline/SKILL.md`: auto-tick, recompile, in-Editor tests, `script run`
builder pattern, `script eval`, Play mode, screen capture, dialogs). Load it before driving the
Editor beyond these steps. The plugin skill `unity-cli` covers the CLI itself (installs, docs,
builds, play-mode verification loop).

## 1. Is an Editor connected?
```bash
unity status --project-path . --format json
```
- `state: ready` → continue with step 2.
- **Safe Mode** (compile errors listed in `safeMode.compileErrors`) → fix those C# errors first;
  `unity command` cannot connect until they are gone.
- Nothing listed → the Editor is closed. Either ask the user to open it
  (`unity open . --until-ready`, asks permission) or use batch tools only
  (`unity test`, `read-unity-log` skill).
- `STATUS_PIPELINE_LOAD_PENDING` → ask the user to focus the Unity window once, then
  `unity status --until-ready`.

## 2. Save a console cursor and keep the Editor ticking
```bash
unity command console status --format json   # keep the returned cursor
unity command editor set_auto_tick --enabled true   # otherwise an unfocused Editor stalls compiles/Play mode
```
Never run `console clear` – it deletes the user's own entries.

## 3. After editing C#: recompile and read only your errors
```bash
unity recompile --project-path .             # exit 0 = compiled; reports compile errors
unity command console get -- --since <cursor> --level error
```
Fix → repeat until clean. Use `--strict` on `recompile` when warnings matter.

## 4. Change scenes / GameObjects / assets through the Editor
- Discover commands: `unity command --query <term>` (e.g. `gameobject`, `scene`, `prefab`,
  `component`, `screenshot`), then `unity command <name> --help` for parameters.
- One-liners: `unity command script eval "<C#>"` (`--auto-import` adds missing usings; put
  Editor-side flags after a `--` fence, e.g. `-- --timeout 10000`).
- **Bulk work** (create several assets/prefabs, wire fields, build a test arena): use the
  `unity-pipeline` **builder pattern** – write `AgentScripts/<Task>.cs` (outside `Assets/`, so no
  import/domain reload; versioned in git) with a `public static` entry point, check it with
  `--dry-run true`, then `unity command script run --file AgentScripts/<Task>.cs --entry <Type.Method>`.
  Use `AssetDatabase`/`PrefabUtility`/`Undo` APIs inside it (rules in `.claude/rules/editor-scripts.md`).
- Reusable tools: write an Editor script with `[CliCommand]` (see `.claude/rules/editor-scripts.md`)
  and call it with `unity command <name>`.
- Visual check: `unity command capture game_view --output-path Screenshots/<name>.png`.
- Save the scene afterwards: `unity command scene save` (active scene) – see its `--help`.
- Make a restore point first: `git status` should be clean or the user agreed.

## 5. Verify runtime behaviour (only when needed)
Follow the plugin's play-mode verification loop (`unity-cli` → `references/playmode-verification-loop.md`):
`editor set_auto_tick` → `editor.playmode start` → prove frames advance → read state with
`script eval` → `editor.playmode stop`. If the user is already in Play mode, only read.

## 6. Finish
`unity command console status` shows no new errors since your cursor, relevant tests pass
(`unity-run-tests` – runs inside the open Editor with `unity command test run`), and you report:
what ran, what changed, what failed/skipped, next step, and side effects left behind (auto-tick
on, Play mode running, files in `AgentScripts/` or `Screenshots/`).

## Exit codes worth branching on
`12` no Editor answered · `13` unknown Editor command · `17` Editor busy (importing/compiling – wait)
· `18` a dialog blocks the Editor (`unity command editor dialog`, tell the user) · `8` tests failed.
Don't retry timeouts in a loop – report them.
