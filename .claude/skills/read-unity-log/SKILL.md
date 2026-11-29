---
name: read-unity-log
description: Extract the relevant errors, exceptions and compile failures from Unity logs (live Editor console via the CLI, Logs/Editor.log, Player.log, test XML) without flooding the context. Use when diagnosing Unity errors or when a batch run failed without a clear message.
---

# Read Unity logs efficiently

Logs are huge – never read a whole log file into context. Search, then read small ranges.

## Live Editor (preferred when open)
```bash
unity command console status --format json                 # cursor + counts
unity command console get -- --level error                  # errors only
unity command console get -- --since <cursor> --level error # only entries after your cursor
```
Never `console clear`.

## Editor log files (Editor closed or batch runs)
- Project log (this project writes here): `Logs/Editor.log`
- Fallback: `%LOCALAPPDATA%\Unity\Editor\Editor.log` (previous run: `Editor-prev.log`)
- Player builds: `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\Player.log`

Search patterns (use Grep, case-sensitive):
| Pattern | Meaning |
|---|---|
| `error CS\d{4}` | C# compile error (`Assets/...cs(line,col)`) |
| `warning CS\d{4}` | compile warning |
| `Exception:` / `Exception\b` | runtime exception – read ~15 lines after for the stack |
| `NullReferenceException\|MissingReferenceException\|UnassignedReferenceException` | reference bugs |
| `Scripts have compiler errors` | batch run aborted on compilation |
| `Safe Mode` | Editor booted in Safe Mode |
| `\[Licensing\]` with `error` | license problems |
| `Failed to import\|Importer\(.*\) generated inconsistent result` | asset import problems |

Report each distinct problem once (dedupe repeated stack traces) with: type, message, first
`Assets/...:line` frame, count of occurrences, timestamp/order if relevant.

## Test results
NUnit XML (`TestResults/*.xml`, `test-results.xml`): grep `result="Failed"`, then read the
`<message>` and `<stack-trace>` of those `test-case` nodes only.
