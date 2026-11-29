---
paths:
  - "Assets/**/Editor/**/*.cs"
  - "Assets/_Project/Scripts/Editor/**"
---

# Editor scripts

- Editor-only code; it lives in the `MetalSlugX.Editor` assembly (Editor platform only). Never
  reference these types from runtime assemblies.
- Call `Undo.RecordObject` before changing properties so changes can be undone. Use
  `Undo.AddComponent`, `Undo.DestroyObjectImmediate`, `Undo.SetTransformParent`,
  `Undo.RegisterCreatedObjectUndo` for structural changes.
- Don't add `EditorUtility.SetDirty` after `Undo.RecordObject`, except for ScriptableObjects
  (they need both). On prefab instances also call
  `PrefabUtility.RecordPrefabInstancePropertyModifications`.
- Create/move/rename assets through `AssetDatabase` (`CreateAsset`, `MoveAsset`, `RenameAsset`),
  then `AssetDatabase.SaveAssets()`; never `System.IO` for assets that have `.meta` files.
- Batch large asset operations inside `AssetDatabase.StartAssetEditing()` / `StopAssetEditing()`
  in a `try/finally`.
- Tools that agents should call from the CLI: expose them as Pipeline commands with
  `[CliCommand("name", "description")]` and `[CliArg]` parameters (see the `unity-pipeline` skill),
  so they can be run with `unity command <name>` or `unity run . --command <name>`.
- UI: IMGUI or UI Toolkit for inspectors/windows – see the plugin skills `ui-imgui` / `ui-uitk`.
