[space_road_architecture_guide.md](https://github.com/user-attachments/files/35904523/space_road_architecture_guide.md)
# 🚀 Space Road — Complete A-to-Z Architecture & Beginner Guide

> **What this guide gives you:** A crystal-clear walkthrough of every folder, script, design principle, and design pattern inside the **Space Road (Space Race)** Unity project—written in plain English. Master this blueprint once, and you can build **any** future game (platformer, shooter, racing, puzzle, or RPG) cleanly without ever creating "spaghetti code."

### 🧭 Quick Reading Path (Under 10 Minutes)
1. `CoreInterfaces.cs` *(the contracts)*
2. `GameStateMachine.cs` *(the game loop states)*
3. `SharpWaveMovementStrategy.cs` *(the physics math)*
4. `GameLoopController.cs` *(the runtime flow)*
5. `GameBootstrapper.cs` *(the startup wiring)*

---

## 1. The Big Idea: Why Not One Giant `GameManager.cs`?

When starting out in Unity, it is tempting to put everything inside a single `GameManager.cs` or `Player.cs`: movement math, UI button clicks, spike spawning, audio playback, and high-score saving. At first it feels fast—two weeks later, fixing a score bug breaks the jump, pausing breaks the music, and nobody wants to touch the code.

Instead, **Space Road** runs like a **well-organized restaurant**:
* 👨‍🍳 **Specialists:** Every script has **one clear job**.
* 🎟️ **Order Tickets:** Systems talk through **interfaces and events** instead of shouting across the scene.
* 🛎️ **One Front Desk:** `GameBootstrapper` introduces everyone once when the game launches.

---

## 2. Project Map: The 5 Assembly "Rooms"

Inside `Assets/_Project/Scripts/`, the codebase is split into **5 folders**, each protected by its own **Assembly Definition (`.asmdef`)** file, plus an isolated test suite:

```text
Assets/
├── _Project/Scripts/
│   ├── Core/           (SpaceRace.Core.asmdef)         ──► The Rulebook (Pure C#, zero Unity UI/Physics)
│   ├── Gameplay/       (SpaceRace.Gameplay.asmdef)     ──► The Mechanics (Physics, Input, Pooling)
│   ├── Presentation/   (SpaceRace.Presentation.asmdef) ──► The Juice (Camera, Lights, Audio, VFX)
│   ├── UI/             (SpaceRace.UI.asmdef)           ──► The HUD & Menus (uGUI, TMP, Presenters)
│   └── Composition/    (SpaceRace.Composition.asmdef)  ──► The Front Desk (Wires all rooms together)
└── Tests/
    └── EditMode/       (SpaceRace.Tests.EditMode.asmdef) ──► Automated Quality Checks
```

### 🔒 The Golden Rule: One-Way Dependencies
Think of `.asmdef` files as **one-way doors enforced by Unity's compiler**:

```text
        Gameplay ──────┐
                       ▼
    Presentation ───► Core ◄─── UI
                       ▲
                       │
                 Composition (connects Gameplay + Presentation + UI + Core)
```

* **`Core`** knows **nothing** about `Gameplay`, `Presentation`, or `UI`. It contains pure rules, math, and contracts (`interfaces`).
* **`Gameplay`, `Presentation`, and `UI`** each depend on `Core`, but **never on each other** (`Gameplay` never touches `Canvas`; `UI` never moves the ship; `Presentation` never decides win/loss).
* **`Composition` (`GameBootstrapper.cs`)** is the **only** script allowed to see all four rooms and wire them together at startup.

> **💡 Why this is a superpower:** Want to rebuild the entire UI from uGUI to UI Toolkit tomorrow? You only touch `UI/` and `GameBootstrapper.cs`. Physics, scoring, and unit tests stay 100% untouched.

---

## 3. Core Design Principles (In Plain English)

| Principle | Plain-English Rule | How **Space Road** Uses It |
| :--- | :--- | :--- |
| **S — Single Responsibility** | Every script has **one job** and one reason to change. | Ship duties are split across `InputSystemSource` (input), `SharpWaveMovementStrategy` (math), `ShipMotor` (physics), `ShipCollisionDetector` (triggers), and `ShipController` (coordinator). |
| **O — Open / Closed** | Add new features via **new files**, not by hacking old ones. | Add a new obstacle or wave style by creating a new `ISegmentPatternStrategy` or `IWaveMovementStrategy` and plugging it into `GameBootstrapper`. |
| **L — Liskov Substitution** | Swapping two implementations of the same contract causes **zero surprises**. | `ScoreService` works identically whether given `PlayerPrefsSaveRepository` (disk) in-game or `InMemorySaveRepository` (RAM) during automated tests. |
| **I — Interface Segregation** | Give workers **only the buttons they need**, not a 50-button remote. | `CoreInterfaces.cs` splits contracts into `IInputSource`, `IScoreService`, `IAudioService`, `IGameLoopEvents`, and `IGameShellController`. UI literally cannot touch ship physics. |
| **D — Dependency Inversion** | Plug into **standard wall sockets (interfaces)** instead of hardwiring. | `GameLoopController` requests interfaces in `Initialize(...)`; `GameBootstrapper` supplies the concrete implementations from the outside. |
| **Composition Over Inheritance** | Snap small abilities together like **LEGO blocks** instead of deep class trees. | In `CorridorSegmentView`, objects gain behavior by attaching modular triggers (`HazardTrigger`, `ContinuousRotator`, `FinishGateTrigger`). |
| **Data-Driven Design** | Store tuning numbers and colors in **`ScriptableObject` assets**. | `ShipConfig.asset` holds angles, tilt speed, and hitbox size; `NeonPalette.asset` acts as the single source of truth for all colors. |

---

## 4. The 8 Design Patterns Under the Hood

| # | Pattern | Real-World Analogy | Key Files | Problem Solved |
| :-: | :--- | :--- | :--- | :--- |
| **1** | **State** | 🚦 Traffic Light | `GameStateMachine.cs`<br>`GameLoopController.cs` | Eliminates messy `if (!isDead && !isPaused && hasStarted)` flags by enforcing one active `RunState` (`Title`, `Playing`, `Paused`, `Won`, `Lost`) with clean `Enter()`, `Tick()`, and `Exit()` hooks. |
| **2** | **Strategy** | 📋 Swappable Playbooks | `SharpWaveMovementStrategy.cs`<br>`LinearDifficultyStrategy.cs`<br>`SegmentPatternStrategies.cs` | Wraps movement math, difficulty scaling, and 5 corridor obstacle layouts behind interfaces so mechanics can be swapped cleanly. |
| **3** | **Adapter** | 🔌 Travel Power Plug | `InputSystemSource.cs` | Translates keyboard, mouse, touch, and UI-pointer checks into one simple `IsThrustHeld` boolean—and allows simulated input during unit tests. |
| **4** | **Object Pool** | 🍽️ Washing Plates | `CorridorPoolController.cs`<br>`CorridorSegmentView.cs` | Recycles corridor chunks via Unity's `ObjectPool<T>` as they scroll off-screen, preventing `Instantiate`/`Destroy` garbage-collection stutter. |
| **5** | **Factory** | 🏭 Assembly Line | `NeonSpriteFactory.cs`<br>`UiFactory.cs` | Centralizes procedural sprite generation (`ShipArrow`, `SpikeTriangle`, `BorderPanel`) and full uGUI Canvas/HUD construction in one place. |
| **6** | **Observer** | 📻 Radio Broadcast | `IGameLoopEvents` (`CoreInterfaces.cs`)<br>`GameUiPresenter.cs` | `GameLoopController` broadcasts events (`Crashed`, `ScoreChanged`, `DirectionFlipped`) while UI, Audio, Camera, and VFX react independently. |
| **7** | **Composition Root** | 🛎️ Hotel Front Desk | `GameBootstrapper.cs` | Replaces fragile `FindObjectOfType` calls and static singletons with one deterministic startup script that wires every dependency in `Awake()`. |
| **8** | **Repository** | 🔐 Storage Locker | `ISaveRepository`<br>`PlayerPrefsSaveRepository.cs` | Isolates `PlayerPrefs` string keys inside a single storage layer so `ScoreService` and `ProceduralAudioService` stay clean and testable. |

---

## 5. Runtime Lifecycle: From Press Play to Game Over

```text
[PlayMode.unity] ──► [GameBootstrapper.Awake] ──► [RunState.Title]
                                                         │
                                                   (Click START)
                                                         ▼
[EndOverlayView] ◄── [RunState.Won / Lost] ◄──── [RunState.Playing] ◄──► [RunState.Paused]
   (Retry/Menu)       (Hit-Stop & Burst)          (FixedUpdate/Update)     (timeScale = 0)
```

1. **Scene Loads (`Assets/Scenes/PlayMode.unity`):** Initializes `Main Camera`, `Global Volume` (URP Bloom), and `GameBootstrapper`.
2. **Startup (`GameBootstrapper.Awake`):** Constructs Core services, spawns `PlayerShip` and `CorridorPool`, builds `GameUI_Canvas`, and enters **`RunState.Title`**.
3. **Title Screen (`RunState.Title`):** Displays `TitleOverlayView` (`ENDLESS` / `SECTOR 01..03`, `START RUN`, `SETTINGS`) while `SideScrollCameraRig` pans gently and the ship hovers.
4. **Start Run:** Clicking `START RUN` triggers `GameLoopController.StartRun()`, resetting `ScoreService`, ship position `(0, 0, 0)`, and `CorridorPool`, then entering **`RunState.Playing`**.
5. **Active Loop (`RunState.Playing`):**
   * **`FixedUpdate`:** `ShipController` reads `IInputSource.IsThrustHeld` → `ShipMotor` applies $\pm 45^\circ$ wave velocity via `SharpWaveMovementStrategy` → `DirectionFlipped` triggers an audio blip, subtle camera shake, and flip sparks.
   * **`Update`:** `GameLoopController` updates distance/score, scales speed via `LinearDifficultyStrategy`, and spawns/recycles corridor chunks via `CorridorPoolController`.
   * **`LateUpdate`:** `SideScrollCameraRig` follows the ship with smooth look-ahead while `GameUiPresenter` updates HUD counters.
6. **Pause (`RunState.Paused`):** Pressing `Escape` / `P` or clicking `PAUSE` sets `Time.timeScale = 0`, ducks music volume by 50%, and opens `PauseOverlayView` (UI animations continue smoothly using `Time.unscaledDeltaTime`).
7. **Collision (`RunState.Lost` or `RunState.Won`):**
   * **Hazard Hit:** Finalizes best score, triggers a 65 ms hit-stop (`timeScale = 0.05`), plays crash audio/shake/particles, and opens `EndOverlayView` (`SIGNAL LOST`).
   * **Finish Gate:** Reached in Sector mode, triggering `RunState.Won` (`SECTOR CLEARED`) with celebratory gold bursts and a major-triad chime.
8. **Instant Retry:** Clicking `RETRY RUN` invokes `Loop.StartRun()` for a zero-latency clean reset.

---

## 6. Complete File-by-File Directory

### 📦 `Core/` — Pure C# Rules & Contracts
* **`Models/GameModels.cs`** — Core enums and data structs (`GameMode`, `RunState`, `HazardKind`, `NeonPaletteData`, `CorridorSegmentData`, `LevelDefinition`).
* **`Interfaces/CoreInterfaces.cs`** — Decoupled contracts (`IInputSource`, `IWaveMovementStrategy`, `IScoreService`, `IAudioService`, `IGameLoopEvents`, `IGameShellController`, `ISaveRepository`).
* **`StateMachine/GameStateMachine.cs`** — Reusable generic finite state machine (`RegisterState`, `Initialize`, `TransitionTo`, `Tick`).
* **`Math/Ease.cs`** — Pure C# easing curves (`OutCubic`, `OutBack`, `OutElastic`).
* **`Strategies/SharpWaveMovementStrategy.cs`** — Calculates $\pm 45^\circ$ climb/dive velocity and direction-flip detection.
* **`Strategies/LinearDifficultyStrategy.cs`** — Scales forward speed and corridor gap size over distance.
* **`Strategies/SegmentPatternStrategies.cs`** — Generates 5 track patterns (`Straight`, `ZigzagTunnel`, `SpikeTeeth`, `CenterPillar`, `RotatingGate`).
* **`Services/ProceduralCorridorPlanner.cs`** — Picks obstacle strategies, guarantees safe warmup chunks, and places finish gates in Sector mode.
* **`Services/ScoreService.cs`** — Tracks live score, distance, completion %, high scores, `LevelCatalog`, and `InMemorySaveRepository`.

### ⚙️ `Gameplay/` — Physics, Input & World Spawning
* **`ShipConfigSO.cs`** — `ScriptableObject` holding wave angle, responsiveness, tilt speed, and collider dimensions.
* **`InputSystemSource.cs`** — Reads mouse/touch/keyboard input via Unity's Input System plus simulated input hooks for tests.
* **`ShipMotor.cs`** — Drives the ship's kinematic `Rigidbody2D` using `IWaveMovementStrategy`.
* **`ShipCollisionDetector.cs`** — Houses `HazardTrigger`, `FinishGateTrigger`, `ContinuousRotator`, and `ShipCollisionDetector`.
* **`ShipController.cs`** — Coordinates input, motor, collision events, and visual hover/tilt interpolation.
* **`CorridorSegmentView.cs`** — Single pooled corridor chunk (walls, neon rails, vertical step joints, hazards, finish portal).
* **`CorridorPoolController.cs`** — Manages `ObjectPool<CorridorSegmentView>` ahead of and behind the ship with zero runtime allocations.
* **`GameLoopController.cs`** — Owns `GameStateMachine` (`Title`, `Playing`, `Paused`, `Won`, `Lost`) and crash hit-stop timing.
* **`PlayerPrefsSaveRepository.cs`** — Persists high scores and audio preferences via `PlayerPrefs`.

### 🎨 `Presentation/` — Visuals, Camera & Procedural Audio
* **`NeonPaletteSO.cs`** — `ScriptableObject` storing `NeonPaletteData` colors for gameplay and UI.
* **`NeonSpriteFactory.cs`** — Procedurally builds and caches crisp 2D sprites (ship arrow, spike triangle, solid block, soft glow, UI border panel).
* **`ProceduralAudioService.cs`** — Synthesizes all SFX and ambient synth loops in code with volume persistence and pause ducking.
* **`ShipTrailAndVfx.cs`** — Controls the glowing wave `TrailRenderer` and pooled `ParticleSystem` bursts.
* **`SideScrollCameraRig.cs`** — Handles horizontal look-ahead tracking, idle title panning, and trauma-based screen shake.
* **`ParallaxStarfield.cs`** — Renders multi-layer scrolling space stars synced to camera movement.
* **`TweenRunner.cs`** — Coroutine helper for smooth scaled and unscaled UI/world animations.

### 🖥️ `UI/` — Passive Views & Reactive Presenter
* **`UiContracts.cs`** — Documents UI decoupling via `SpaceRace.Core` contracts.
* **`UiWidgets.cs`** — Passive view components for `HudView`, `TitleOverlayView`, `PauseOverlayView`, `SettingsOverlayView`, and `EndOverlayView`.
* **`UiFactory.cs`** — Builds the responsive uGUI Canvas, `InputSystemUIInputModule`, and styled TextMeshPro overlays.
* **`GameUiPresenter.cs`** — Subscribes to `IGameLoopEvents`, updates HUD views, and runs unscaled popup/flash tweens.

### 🔌 `Composition/` & 🧪 `Tests/`
* **`GameBootstrapper.cs`** — Single startup composition root that constructs and wires every system in `Awake()`.
* **`GameStateMachineTests.cs`** — EditMode tests verifying state transitions without loading a Unity scene.
* **`WaveMovementStrategyTests.cs`** — EditMode tests verifying climb/dive velocities and direction-flip flags.
* **`ScoreAndPlannerTests.cs`** — EditMode tests verifying Endless/Sector scoring and deterministic corridor generation.

---

## 7. Your Reusable 7-Step Blueprint for Future Games

Use this checklist whenever you start a brand-new Unity project:

1. **Set up the 5 `.asmdef` folders first** (`Core`, `Gameplay`, `Presentation`, `UI`, `Composition`) + `Tests/EditMode`.
2. **Design `Core` before touching a Unity Scene:**
   * Define run states (`RunState` + `GameStateMachine`).
   * Define player verbs (`IInputSource`).
   * Wrap variable rules/math in **Strategies** (`IMovementStrategy`, `ISpawnStrategy`, `IDifficultyStrategy`).
   * Declare outbound events (`IGameLoopEvents`).
3. **Write 5–10 fast EditMode tests** against `Core`. If `Core` is hard to test, Unity physics or UI has leaked in—fix it immediately.
4. **Build `Gameplay` as small, single-purpose `MonoBehaviour`s** and use `ObjectPool<T>` for anything spawned repeatedly.
5. **Keep `Presentation` purely reactive:** Camera, audio, and particles only listen to `IGameLoopEvents`—they never alter game rules.
6. **Keep `UI` passive (MVP pattern):** Views only render data and emit button clicks; a Presenter bridges `IGameLoopEvents` and `IGameShellController`.
7. **Wire everything once in `Composition` (`GameBootstrapper.cs`):** Zero `FindObjectOfType` hunting—one readable startup file reveals your entire game architecture at a glance.

### 🛠️ Worked Example: Adding "Collectible Neon Coins" Safely
1. **Core:** Add `event Action<int> CoinsChanged;` to `IGameLoopEvents` and `AddCoins(int)` to `IScoreService`.
2. **Gameplay:** Create a `CoinPickupTrigger` component and spawn coins inside an `ISegmentPatternStrategy`.
3. **Presentation:** Subscribe to `CoinsChanged` to play a pickup chime and particle burst.
4. **UI:** Subscribe to `CoinsChanged` in `GameUiPresenter` to update a coin counter on `HudView`.
*Notice that `ShipMotor`, `GameStateMachine`, and `InputSystemSource` never even need to be opened!*
