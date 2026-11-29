---
name: unity-compile-check
description: Check that all C# in the Unity project compiles and list errors/warnings with file and line, using the live Editor when open or a batch run otherwise.
argument-hint: "[--strict]"
disable-model-invocation: true
---

# Compile check

1. `unity status --project-path . --format json`
   - Editor **open and ready** → `unity recompile --project-path . $ARGUMENTS`
     (`--strict` fails on warnings). Exit `0` = clean. Otherwise list the reported errors.
   - Editor in **Safe Mode** → the compile errors are in `safeMode.compileErrors`; list them.
   - Editor **closed** → run a batch EditMode test pass, which compiles every assembly first:
     `unity test . --mode EditMode --output TestResults/compile-check.xml --timeout 900`.
     Exit `6` means no verdict (usually compile errors) → extract them from the batch log with the
     `read-unity-log` skill (`error CS####` lines).
2. Group errors by file: `Assets/...cs(line,col): error CSxxxx: message`. For each, give the
   probable fix (missing `using`, obsolete API → replacement, asmdef reference missing, editor
   API in runtime assembly, ...).
3. Do not fix anything in this skill unless the user asks; report only.
