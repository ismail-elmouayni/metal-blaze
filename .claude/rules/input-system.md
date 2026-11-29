---
paths:
  - "Assets/**/Player/**"
  - "Assets/**/Input/**"
  - "Assets/**/*.inputactions"
  - "Assets/**/Vehicles/**"
  - "Assets/**/UI/**"
---

# Input (new Input System only)

- Use **only** the Input System package (`UnityEngine.InputSystem`). Never `Input.GetAxis`,
  `Input.GetKey`, `Input.GetButton` (legacy Input Manager).
- Actions live in `Assets/Settings/InputSystem_Actions.inputactions`. Enable "Generate C# Class"
  and use the generated wrapper, or a `PlayerInput` component with C# events – pick one per
  project and stay consistent (current choice: generated wrapper, `MetalSlugX.Input`).
- Existing `Player` map (Unity template): `Move`, `Look`, `Attack` (= fire), `Interact` (Hold),
  `Crouch`, `Jump`, `Previous`/`Next` (weapon cycle), `Sprint`. For the run-and-gun add a
  `Grenade` button and an `EnterVehicle` button (or reuse `Interact`), and a `Pause` action;
  `Look` is unused (aim comes from `Move`). `UI` map for menus.
- Read input in `Update`/callbacks, apply physics in `FixedUpdate`.
- Enable/disable action maps in `OnEnable`/`OnDisable`; dispose the generated wrapper in `OnDestroy`.
- Support keyboard + gamepad; 8-direction aim snaps (Metal Slug aims up/down, not 360°).
- `.inputactions` is JSON and may be edited as text, but keep binding IDs stable.
