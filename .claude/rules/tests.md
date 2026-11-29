---
paths:
  - "Assets/**/Tests/**/*.cs"
  - "Assets/**/*.asmdef"
---

# Tests (Unity Test Framework 1.8)

- EditMode tests: `Assets/_Project/Tests/EditMode/` (asmdef `MetalSlugX.Tests.EditMode`,
  `includePlatforms: ["Editor"]`). PlayMode tests: `Assets/_Project/Tests/PlayMode/`
  (asmdef `MetalSlugX.Tests.PlayMode`, all platforms). Both reference `MetalSlugX.Runtime`,
  `UnityEngine.TestRunner`, `UnityEditor.TestRunner` (EditMode only) and set
  `"overrideReferences": true, "precompiledReferences": ["nunit.framework.dll"]`,
  `"defineConstraints": ["UNITY_INCLUDE_TESTS"]`.
- Prefer **EditMode** tests on plain C# logic (damage math, ammo, state transitions, scoring).
  Design gameplay so the logic is testable without a scene (pure classes / SO data).
- PlayMode tests only for frames/physics/scene behaviour: use `[UnityTest]` + `yield return`,
  build the objects in code (`new GameObject().AddComponent<T>()`), clean up in `[TearDown]`.
- Naming: class `<Subject>Tests`, method `Method_State_ExpectedResult`.
- Arrange/Act/Assert, one behaviour per test; use `Assert.That(..., Is.EqualTo(...))`.
- `LogAssert.Expect` for expected errors; unexpected `Debug.LogError` fails the test.
- Run the cheapest proof: the new tests with a filter first, then the full suite. Editor open →
  `unity command test run --mode editor --filter <Name>` (in-Editor, see `unity-pipeline`);
  Editor closed → `unity test . --mode EditMode --filter <Name>` (batch).
