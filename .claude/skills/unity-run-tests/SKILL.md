---
name: unity-run-tests
description: Run the project's Unity Test Framework tests (EditMode and/or PlayMode) with the Unity CLI and summarize failures.
argument-hint: "[EditMode|PlayMode|all] [filter]"
---

# Run Unity tests

Arguments: `$ARGUMENTS` (mode: `EditMode`, `PlayMode` or `all` – default `EditMode`; optional
test name filter).

1. Check whether an Editor has this project open: `unity status --project-path . --format json`.

## A. Editor open (preferred) – run inside it, via the `unity-pipeline` skill
```bash
unity command editor set_auto_tick --enabled true          # keep it ticking while unfocused
unity recompile --project-path .                           # tests run on the compiled code
unity command test list --mode editor                      # optional: discover test names
unity command test run --mode editor --filter "<filter>"   # EditMode; --filter-type TestName|Assembly|Category
# PlayMode (or all) must run async, then poll:
unity command test run --mode playmode --async-tests true
unity command test status                                  # repeat until finished; `test cancel` to abort
```
If the user is in Play mode, don't start tests – tell them. When a failing run returns an opaque
result, re-run with a narrower `--filter` and read errors with `unity command console get -- --level error`.

## B. Editor closed – batch run
`unity test` launches its **own batch-mode Editor**, which cannot open a project already open
elsewhere (never close the user's Editor without permission; `unity close` exits without saving).
Write results under `TestResults/` (git-ignored):
```bash
unity test . --mode EditMode --output TestResults/editmode.xml --timeout 900 [--filter "<filter>"]
unity test . --mode PlayMode --output TestResults/playmode.xml --timeout 1800 [--filter "<filter>"]
```
Extras: `--rerun-failed`, `--affected --since HEAD`, `--retries 2` (flaky detection).
Exit codes: `0` all passed · `8` tests failed · `6` no verdict (compile error, license, crash → read
`Logs/Editor.log` with the `read-unity-log` skill) · `14` timeout. In the NUnit XML, list each
`test-case` with `result="Failed"` – full name, message, first `Assets/...:line` frame.

## Then
2. Run the cheapest proof first: the new/affected tests with a filter, then the full EditMode
   suite, then PlayMode only if PlayMode tests exist.
3. For each failure give the most likely cause in our code.
4. Report: command(s) run, totals (passed/failed/skipped, duration), failures with causes, and
   suggested next step. Don't modify tests to make them pass unless asked.
