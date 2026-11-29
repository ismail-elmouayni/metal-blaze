---
name: scaffold-feature
description: Scaffold a new gameplay feature folder in Assets/_Project with namespace, optional assembly definition, data folder and test stub.
argument-hint: "<FeatureName> [--asmdef]"
disable-model-invocation: true
---

# Scaffold a feature

Arguments: `$ARGUMENTS` – `FeatureName` in PascalCase (e.g. `Weapons`, `Vehicles`), optional
`--asmdef` to give the feature its own assembly (only when it has a clear boundary; default is
to live in `MetalSlugX.Runtime`).

## Steps
1. **Base assemblies** – if missing, create them first (asmdef files are JSON text, allowed):
   - `Assets/_Project/Scripts/Runtime/MetalSlugX.Runtime.asmdef`
     ```json
     { "name": "MetalSlugX.Runtime", "rootNamespace": "MetalSlugX",
       "references": ["Unity.InputSystem"], "autoReferenced": true }
     ```
   - `Assets/_Project/Scripts/Editor/MetalSlugX.Editor.asmdef`
     ```json
     { "name": "MetalSlugX.Editor", "rootNamespace": "MetalSlugX.Editor",
       "references": ["MetalSlugX.Runtime"], "includePlatforms": ["Editor"] }
     ```
   - `Assets/_Project/Tests/EditMode/MetalSlugX.Tests.EditMode.asmdef`
     ```json
     { "name": "MetalSlugX.Tests.EditMode", "rootNamespace": "MetalSlugX.Tests",
       "references": ["MetalSlugX.Runtime", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
       "includePlatforms": ["Editor"], "overrideReferences": true,
       "precompiledReferences": ["nunit.framework.dll"], "autoReferenced": false,
       "defineConstraints": ["UNITY_INCLUDE_TESTS"] }
     ```
   - `Assets/_Project/Tests/PlayMode/MetalSlugX.Tests.PlayMode.asmdef` – same as EditMode but
     name `MetalSlugX.Tests.PlayMode`, no `UnityEditor.TestRunner`, `includePlatforms: []`.
2. **Feature folders**:
   - `Assets/_Project/Scripts/Runtime/<FeatureName>/`
   - `Assets/_Project/Data/<FeatureName>/` (ScriptableObject instances, created later in the Editor)
   - `Assets/_Project/Prefabs/<FeatureName>/`
3. With `--asmdef`: `Assets/_Project/Scripts/Runtime/<FeatureName>/MetalSlugX.<FeatureName>.asmdef`
   referencing `MetalSlugX.Runtime` (and add it to the test asmdefs' references).
4. Add `<FeatureName>/README.md` documenting intent: purpose, main classes planned, links to
   `docs/gameplay/<FeatureName>.md` and `docs/game-design/<FeatureName>.md`.
5. Create `Assets/_Project/Tests/EditMode/<FeatureName>/<FeatureName>SmokeTests.cs` with one
   trivial passing test in namespace `MetalSlugX.Tests.<FeatureName>`.
6. Do **not** create `.meta` files – Unity generates them. Then run the `unity-editor-loop`
   steps 1–3 (status, cursor, `unity recompile`) and report the created tree.
