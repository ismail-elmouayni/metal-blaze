---
name: implement-feature
description: Implement a game feature end-to-end by orchestrating the project agents through a game-development pipeline - gameplay design, Unity architecture, implementation (code + 2D/3D content), code review, tests and final report, with user approval gates.
argument-hint: "<feature description> [--validate=true] [--from design|architecture|implementation|review|test]"
disable-model-invocation: true
---

# /implement-feature – game feature pipeline

Request: `$ARGUMENTS`

You are the **producer / orchestrator**. You do not write design docs or gameplay code yourself:
you delegate each phase to the matching agent in `.claude/agents/` (Agent tool, `subagent_type`
= agent name), pass it complete context (it starts with a fresh context window), read its result,
and decide what happens next. Keep the main conversation lean: ask agents for short summaries plus
file paths, not full file dumps.

## Options
- `--validate=true` (also accept `--validate true` or a bare `--validate`) – **always** stop for
  user validation after Phase 1 and Phase 2. Default `false`.
- `--from <phase>` – resume at a phase; reuse the existing docs in `docs/gameplay/` and
  `docs/game-design/`.
- Derive a PascalCase `<Feature>` name from the request (e.g. `HeavyMachineGun`, `RebelSoldier`,
  `SlugTankVehicle`) and use it for every file name below. Confirm it in Phase 0.

## Validation policy (Phases 1 and 2)
Each design agent writes `confidence: <0-100>` and `status` in its doc's front matter and returns
`Confidence: NN%`. After each design phase decide:

| `--validate` | confidence | Action |
|---|---|---|
| `true` | any | **Validation gate**: ask the user |
| `false` (default) | `>= 90` | **Auto-approved**: tell the user in one line (`✅ <doc> auto-approved at NN%`) and continue |
| `false` (default) | `< 90` | **Validation gate**: ask the user, showing why confidence is low |

A validation gate shows the doc path, summary, the agent's reasons for its confidence and the
decisions/open questions, then asks: approve / amend / stop. Amendments go back to the **same**
agent (it updates the doc and re-scores); repeat until approved. On approval set the doc's
`status: approved`. If the confidence was missing from the agent's answer, treat it as `< 90`.

## Phase 0 – Kick-off (you)
1. Restate the feature in 2–3 lines and list assumptions. If the request is too vague to design
   (no idea what the player does), ask the user up to 3 questions first.
2. Restore point: `git status`. If there are uncommitted changes, ask whether to commit them or
   continue. Suggest a branch `feature/<feature-kebab>` (create it only if the user agrees).
3. Check the Editor: `unity status --project-path . --format json` (open / closed / Safe Mode).
   Note it – it decides how phases 3–5 verify work.
4. Create a task list with the phases below so progress is visible.

## Phase 1 – Gameplay design → `game-designer`
Prompt it with the request, your assumptions, and these deliverables (its agent file defines the
format):
- Create or update the **summarized** gameplay doc `docs/gameplay/<Feature>.md` (summary, rules,
  tuning table, feedback, edge cases, acceptance criteria `AC-n`, open questions) with
  `status`/`confidence` front matter.
- Add or update the feature's row in `docs/gameplay/README.md` (create the game summary if missing).
- Return: summary (≤10 lines), acceptance criteria, open questions, `Confidence: NN%` + reasons.

**Checkpoint 1** – apply the [validation policy](#validation-policy-phases-1-and-2).

## Phase 2 – Technical design → `unity-architect`
Prompt it with the path of the approved gameplay doc and the Editor state. Deliverables (its agent
file defines the format):
- The **detailed** implementation spec `docs/game-design/<Feature>.md`: files and namespaces,
  classes with C# signatures and serialized fields, ScriptableObject data mapped to the tuning
  table, runtime flow and state machines, physics/layers, pooling, prefab and scene wiring,
  test plan (each `AC-n` → test), ordered implementation checklist tagged `[code]` / `[content]`
  / `[assets]` / `[test]`, risks — with `status`/`confidence` front matter.
- Update `docs/game-design/README.md` (overall architecture + spec index).
- It may create asmdefs, interfaces and stubs only.
- Return: summary, the checklist, decisions needing the user, `Confidence: NN%` + reasons.

**Checkpoint 2** – apply the [validation policy](#validation-policy-phases-1-and-2).

## Phase 3 – Implementation
Run independent work in parallel (several Agent calls in one message), dependent work in order:
1. **`gameplay-programmer`** – all `[code]` items. Its input is `docs/game-design/<Feature>.md`
   (plus the gameplay doc for context). It must compile cleanly (`unity-editor-loop`), add
   EditMode tests for pure logic, and record any deviation in the spec's `## Implementation notes`.
2. **`unity-test-engineer`** (in parallel with 1) – write tests for the acceptance criteria from the
   spec's test plan (EditMode first; PlayMode only where frames/physics matter). It must not change
   production code; tests use the class and member names from the spec.
3. **`unity-2d-specialist`** / **`unity-3d-specialist`** (after 1 when it needs the new
   components, otherwise in parallel) – `[content]` and `[assets]` items: sprites/animations,
   prefabs, scene wiring through the live Editor, free licensed assets per `free-asset-sourcing`.
   If the Editor is closed, it returns a precise manual step list instead.

Collect from each: files changed, verification done, anything left open.

## Phase 4 – Code review → `unity-code-reviewer`
Give it the list of changed files (or tell it to use `git diff` / `git status`) plus both doc
paths. It returns findings by severity.
- **Blocker/Major** → send the findings to `gameplay-programmer` (or the owner of the file) to fix,
  then review again. Max **2** review/fix rounds; after that, stop and ask the user.
- Minor/Nit → fix if cheap, otherwise list them in the final report.

## Phase 5 – Test & verify → `unity-test-engineer`
1. Compile gate: `unity recompile --project-path .` (Editor open) must report 0 errors, and
   `unity command console status` must show no new errors.
2. Run tests (`unity-run-tests`): new tests with `--filter` first, then the full EditMode suite,
   then PlayMode if PlayMode tests exist. With the Editor open they run **inside it**
   (`unity command test run`, see `unity-pipeline`); with it closed, as a batch run (`unity test`).
3. On failures → `unity-debugger` with the failure output; it fixes the root cause. Re-run.
   Max **2** debug rounds, then stop and report.
4. Optional (only if the feature spawns many objects or touches rendering/physics hot paths, or the
   user asked): `unity-performance-optimizer` quick audit of the new code.
5. Optional live check (Editor open): play-mode verification loop from `unity-editor-loop` step 5
   to confirm the feature works in the scene.

## Phase 6 – Wrap-up (you)
1. Make sure the docs reflect what was built: deviations recorded in
   `docs/game-design/<Feature>.md` (`## Implementation notes`), gameplay doc updated if rules
   changed, both README indexes updated, and `docs/ThirdPartyAssets.md` lists any imported assets.
2. Final report to the user:
   - Feature summary and acceptance criteria status (✅ verified by test / 👀 needs manual check / ❌).
   - Design docs with their final status and confidence (auto-approved vs validated by the user).
   - Files changed (grouped: docs, code, tests, assets/scenes).
   - Verification: compile, console, tests (counts), review outcome.
   - Remaining TODOs, manual Editor steps, open design questions.
3. Propose a commit message (`feat(<feature>): ...`). **Do not commit or push unless the user
   says so.**

## Rules for the orchestrator
- Never skip review or tests, whatever the validation mode.
- Every agent prompt includes: the feature name, the doc paths, the Editor state, and "follow
  CLAUDE.md; never hand-edit .unity/.prefab/.asset/.meta files".
- If an agent reports a blocker (missing art, ambiguous rule, Editor unreachable, Safe Mode),
  stop and ask the user. Don't work around it silently.
- Keep scope: if a phase reveals new features, add them to the report as follow-ups instead of
  building them.
