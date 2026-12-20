# Assessment Submission Checklist & Remaining Steps

Reference: `Assets/InputS/Unity_Developer_Technical_Assessment.docx`

---

## 1. What Is Complete in the Unity Project

| Assessment Section | Status | Implementation |
|---|---|---|
| **2A. 3D Environment Setup** | Done | Indian ITI Electrical Lab (`Environment` in `SampleScene.unity`) with `CEILING_FAN_01` (PBR materials), `Multimeter`, `Table01` workbench, anti-static mat, background lab furniture (`Furniture Mega Pack`), URP lighting & post-processing. |
| **2B. Independent Probe Drag-and-Drop** | Done | `TouchProbeDragController` + `MultimeterProbeView` + `ProbeCableRenderer` (`EnhancedTouchSupport` + mouse fallback, zero-alloc raycasts, `SurfaceObstacle` clearance, occupied-contact guard). |
| **2C & 2D. Resistance Logic & Incorrect Pairs** | Done | `MultimeterSimulationModel` + `DefaultMotorResistanceLookup`: `Red=Wire A, Black=Wire B` → `300 Ω` + beep + notepad; `Red=Wire A, Black=Wire C` → `400 Ω` + beep + notepad; invalid pairs show `0000` with no beep. |
| **2E & 2F. PASS / FAIL / SUBMIT / RETRY & UI** | Done | `NotepadAssessmentView` (`PASS`/`FAIL` highlight, `SUBMIT` → `"Good Job!"` / `"Not Correct!"`, `RETRY`, top-spiral ruled notepad with typewriter + pencil audio, glassy idle reminder, full 7-segment LCD, Z-rotating dial). |
| **Add-On: Product Intro** | Done | Isolated in `Assets/Scripts/Intro/` (`EquipmentIntroController`), toggleable via `playIntroduction`, with Welcome card, 3-layer blur isolation, 360° bounds-center inspection, and 5 voiceover clips (`Assets/Audio/Voice/`). |
| **6 & 8. Coding Standards & Disclosure** | Done | Pure C# domain separated from `MonoBehaviour` views, zero-alloc hot paths, and external/AI disclosure documented in `Assets/Docs/TECHNICAL_EXPLANATION.md`. |

---

## 2. What Is Left to Do (Your Side)

### Step 1: Configure & Build the Android `.apk`
1. Open **File → Build Profiles** (or **Build Settings**) and switch platform to **Android**.
2. Confirm **`Assets/Scenes/SampleScene.unity`** is checked in **Scenes in Build**.
3. Open **Edit → Project Settings → Player (Android)**:
   - Set **Default Orientation** to **Landscape Left** (or **Auto Rotation** with Landscape Left/Right only).
   - Verify **Scripting Backend** is **IL2CPP** with **ARM64** checked (recommended for modern Android devices).
4. Open **Edit → Project Settings → Quality** and ensure the Android build uses **`Mobile_RPAsset`**.
5. Click **Build** to generate the installable **`.apk`** (e.g. `BridgeStone_MultimeterSim.apk`).

---

### Step 2: Test Offline on a Physical Android Phone
Install the `.apk` on your Android device, turn **Airplane Mode / Wi-Fi OFF** (to verify offline requirement), and check all 11 mandatory scenarios:
- [ ] Drag **Red probe** smoothly with one finger.
- [ ] Drag **Black probe** smoothly and independently.
- [ ] Connect **Red → Wire A** and **Black → Wire B**: multimeter shows **`300 Ω`**, beep plays, notepad types **`Wire A + Wire B - 300 Ω`**.
- [ ] Keep **Red on Wire A** and move **Black → Wire C**: multimeter shows **`400 Ω`**, beep plays, notepad types **`Wire A + Wire C - 400 Ω`**.
- [ ] Connect an **incorrect wire pair** (e.g., `B + C` or reversed `B + A`): no valid reading, no beep.
- [ ] Move **Black probe** again while **Red probe** stays in place.
- [ ] Tap **`RETRY`** to reposition/reset probes and repeat the interaction.
- [ ] Tap **`PASS`** or **`FAIL`**: selection highlight is clearly visible.
- [ ] Tap **`SUBMIT`**: **`PASS` → `Good Job!`** and **`FAIL` → `Not Correct!`** appear cleanly.
- [ ] Confirm smooth framerate and readable multimeter LCD on the phone screen.

---

### Step 3: Record Demonstration Video
- Screen-record your Android phone running the `.apk` showing:
  1. Optional Intro (or `SKIP TO LAB`),
  2. Step 1 (`Wire A + Wire B → 300 Ω`),
  3. Step 2 (`Wire A + Wire C → 400 Ω`),
  4. An incorrect connection test,
  5. `PASS + SUBMIT` (`Good Job!`) and `RETRY` → `FAIL + SUBMIT` (`Not Correct!`).

---

### Step 4: Add Device & Unity Version Details
- Open `Assets/Docs/TECHNICAL_EXPLANATION.md` and add a **Testing Details** line with:
  - **Unity Version:** `6000.4.5f1`
  - **Android Device Model & OS:** *(e.g. Samsung Galaxy A54, Android 14)*

---

### Step 5: Package Final Deliverables (Section 7)
1. Complete Unity project folder (`Assets/`, `Packages/`, `ProjectSettings/`).
2. Installable **`.apk`** file.
3. **Demonstration video** (`.mp4`).
4. C# source code (`Assets/Scripts/Core`, `Assets/Scripts/Runtime`, `Assets/Scripts/Intro`).
5. Technical explanation, disclosure & testing details (`Assets/Docs/TECHNICAL_EXPLANATION.md`).
