# Motor & Multimeter Simulation — Technical Explanation & Disclosure

## 1. Architecture & Technical Explanation
The simulation strictly separates pure C# domain logic (`BridgeStone.Simulation.Core`) from Unity presentation and input (`BridgeStone.Simulation.Runtime`), with an optional isolated add-on (`BridgeStone.Simulation.Intro`). An interactive script-level diagram is available in `Assets/Docs/ProjectArchitecture.html`.

- **Core Domain (`Assets/Scripts/Core/`, `noEngineReferences: true`)**:
  - `MultimeterSimulationModel`: Sequential state machine (`AwaitingFirstMeasurement` → `AwaitingSecondMeasurement` → `ReadyForAssessment` → `Submitted`) managing probe connections, resistance evaluation, notepad entries, and `PASS`/`FAIL` assessment validation.
  - `IResistanceLookupStrategy` / `DefaultMotorResistanceLookup`: Strategy pattern mapping `(RedWire, BlackWire)` pairs to `ResistanceReading` values (`Wire A + Wire B → 300 Ω`, `Wire A + Wire C → 400 Ω`; invalid or same-wire pairs return `ResistanceReading.Idle`).
  - `MultimeterLcdState`: Immutable snapshot mapping `(MultimeterMode, ResistanceReading, Hold)` to 4-digit LCD characters and annunciator flags.
  - `SimulationTypes`: Core enums (`ProbeId`, `WireId`, `AssessmentChoice`, `SimulationState`) and immutable value structs (`WirePair`, `ResistanceReading`, `AssessmentOutcome`).

- **Runtime Presentation (`Assets/Scripts/Runtime/`)**:
  - **Probe Movement & Wire Detection (`TouchProbeDragController`, `MultimeterProbeView`, `WireContactPoint`, `ProbeCableRenderer`)**:
    - Uses Unity's New Input System (`EnhancedTouchSupport` + Editor mouse fallback) with a fixed 2-slot `DragSlot[]` array for independent Red/Black probe tracking and zero steady-state GC allocations.
    - Projects pointer rays onto a camera-aligned plane (`DragPlaneAnchor` at the wire-contact depth) to eliminate 3D parallax drift, and raycasts `SurfaceObstacle` (`HOUSING_DARK_BROWN` & workbench) with `surfaceClearance` so probes never clip inside the motor.
    - Detects connections strictly via `Physics.OverlapSphereNonAlloc` around `probe.TipPosition` against `WireContactPoint`s (`WireContact` layer), skips contacts already occupied by the other probe, plays `ProbeSnap.wav`, and renders flexible quadratic Bezier `LineRenderer` cables (`ProbeCableRenderer`).
  - **Multimeter LCD & Dial (`MultimeterDisplayView`, `SevenSegmentDigitView`, `MultimeterDialView`)**:
    - Renders a full 4-digit 7-segment LCD plus 18 annunciator icons (`H`, `DC`, `AC`, `Ω`, `K`, `M`, `V`, `A`, etc.) with active/ghost ink states.
    - Starts at `OFF` (`0°`); on first probe pickup, `MultimeterDialView` steps `18°` per detent with `DialClick.wav` to `2K Ω` (`+162°`) and powers on the LCD.
  - **Assessment & Notepad UI (`NotepadAssessmentView`, `SimulationPresenter`)**:
    - `SimulationPresenter` acts as the explicit composition root connecting `MultimeterSimulationModel` with all views and `MultimeterBeep.wav`.
    - `NotepadAssessmentView` displays a top-spiral ruled notepad revealing entries character-by-character via `TMP_Text.maxVisibleCharacters` + `PencilWrite.wav`, manages `PASS`/`FAIL`/`SUBMIT`/`RETRY` (`UiClick.wav`, `SuccessChime.wav`, `ErrorTone.wav`), and shows a glassy DOTween idle reminder after 3 seconds of inactivity.

- **Optional Equipment Intro Add-On (`Assets/Scripts/Intro/`)**:
  - `EquipmentIntroController` & `IntroItemEntry`: Toggleable via `playIntroduction` in the Inspector (with `SKIP` and `?` Replay). Presents a Welcome briefing card followed by 360° bounds-center inspection of all 4 items using a dedicated URP Overlay `InspectCamera` + frosted backdrop blur, word-by-word reveal synced to 5 voiceover clips (`Assets/Audio/Voice/`), and automatic hiding of cables/wire labels during respective inspections.

- **Environment (`SampleScene.unity`)**:
  - Indian ITI Electrical Lab setup with URP Lit PBR materials on `CEILING_FAN_01`, `Multimeter`, `Table01` workbench, anti-static mat, and static background lab furniture, with `RenderSettings.fog` disabled for crisp mobile rendering.

## 2. Testing Details & Build
- **Unity Version**: `6000.4.5f1`
- **Android Device Model**: OnePlus 10R
- **Android APK**: `Android_Builds/Experiment.apk`
- **Demonstration Video**: `Gameplay_Recording.mp4`
- **Verified Scenarios (Offline on Device)**:
  - Independent Red & Black probe touch dragging without selecting unrelated objects or clipping into the motor.
  - `Red → Wire A` + `Black → Wire B`: `300 Ω` on LCD, beep sound, and `Wire A + Wire B - 300 Ω` logged on notepad.
  - `Red → Wire A` + `Black → Wire C`: `400 Ω` on LCD, beep sound, and `Wire A + Wire C - 400 Ω` logged below line 1.
  - Incorrect/occupied wire combinations rejected without valid reading or beep.
  - `PASS` / `FAIL` selection highlight, `SUBMIT` validation (`Good Job!` / `Not Correct!`), `RETRY` reset, and Equipment Intro touch rotation.

## 3. External Packages & AI Disclosure
- **Packages/Plugins in Project**: Universal Render Pipeline (URP), Unity Input System, TextMeshPro, DOTween (`Assets/Plugins/Demigiant`, pre-installed in project; not required by core scripts), and **Furniture Mega Pack - Free** (Unity Asset Store: `Table01`, `Table03`, `Chair01`, `Chair02`, `Closet01`, `Drawer01` used for the ITI lab environment).
- **AI Assistance**: C# architecture and procedural audio generation (`MultimeterBeep.wav`, `PencilWrite.wav`) were authored with AI coding assistance.
