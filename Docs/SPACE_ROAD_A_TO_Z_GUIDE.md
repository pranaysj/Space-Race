# Space Road (Space Race Project) — Complete A-to-Z Beginner & Architecture Guide

Welcome! This guide explains **everything** inside this Unity project—from the big picture down to every folder, script, design principle, and design pattern—in plain, everyday language.

If you understand this document, you won't just understand **this** game—you will have a reusable blueprint to build **any** future game (platformer, shooter, racing, puzzle, or arcade) cleanly without turning your code into "spaghetti."

---

## A. The Big Idea: Why Not Put Everything in One `GameManager.cs`?

When most beginners make a game in Unity, they put everything inside one giant script (like `GameManager.cs` or `Player.cs`):
- Movement math
- Button clicks and UI text updates
- Spawning walls and spikes
- Playing sound effects
- Saving the high score

At first that feels fast. After 2 weeks, changing the score breaks the player jump, pausing breaks the sound, and nobody wants to touch the code.

Instead, this project works like a **well-run restaurant**:
- Each person has **one clear job**.
- Workers talk through **simple order tickets (interfaces and events)** instead of shouting across the room.
- **One manager (`GameBootstrapper`)** introduces everyone when the game opens.

---

## B. The 5 "Rooms" of the Project (Folder & Assembly Architecture)

Open `Assets/_Project/Scripts/` and you will see **5 folders**, each with an **Assembly Definition (`.asmdef`)** file:

```text
Assets/_Project/Scripts/
├── Core/           (SpaceRace.Core.asmdef)         <- The Rulebook (Pure C#)
├── Gameplay/       (SpaceRace.Gameplay.asmdef)     <- The Game Mechanics (Unity Physics & Input)
├── Presentation/   (SpaceRace.Presentation.asmdef) <- The Paint, Lights, Camera & Sound
├── UI/             (SpaceRace.UI.asmdef)           <- The Menus, Buttons & Scoreboard
└── Composition/    (SpaceRace.Composition.asmdef)  <- The Manager who connects everyone
```

Plus automated tests in:
```text
Assets/Tests/EditMode/ (SpaceRace.Tests.EditMode.asmdef) <- The Quality Checker
```

### The Golden Rule: One-Way Dependencies
Think of `.asmdef` files as **one-way doors enforced by Unity's compiler**:

```text
        Gameplay ──────┐
                       ▼
    Presentation ───► Core ◄─── UI
                       ▲
                       │
                 Composition (connects Gameplay + Presentation + UI + Core)
```

- **Core** knows **nothing** about `Gameplay`, `Presentation`, or `UI`. It doesn't care about buttons, sprites, or `Rigidbody2D`. It only contains pure rules, math, and contracts (`interfaces`).
- **Gameplay**, **Presentation**, and **UI** each know about **Core**, but **never** about each other!
  - `Gameplay` does **not** touch `TextMeshPro` or `Canvas`.
  - `UI` does **not** move the ship or spawn spikes.
  - `Presentation` does **not** decide who won or lost.
- **Composition (`GameBootstrapper.cs`)** is the **only** script allowed to see all 4 rooms and wire them together at startup.

> **Why is this magical?**
> Want to redesign the entire UI from uGUI to UI Toolkit? You only touch `UI/` and `GameBootstrapper.cs`. Gameplay, physics, and tests won't break!

---

## C. Design Principles Explained Simply (No Jargon)

Here are the **SOLID** principles and core game-architecture rules used in this project, explained with everyday examples.

### 1. S — Single Responsibility Principle (SRP)
> **Plain English:** *"Every script should have ONE main job—and only one reason to change."*

In a messy project, `Player.cs` reads keyboard input, calculates speed, checks wall collisions, tilts the sprite, and plays explosion particles.

In **this** project, the ship is split into focused specialists:
- **Who reads the mouse/keyboard?** → `InputSystemSource.cs`
- **Who calculates the ±45° wave speed?** → `SharpWaveMovementStrategy.cs`
- **Who moves the `Rigidbody2D`?** → `ShipMotor.cs`
- **Who detects hitting a spike or finish line?** → `ShipCollisionDetector.cs`
- **Who coordinates those ship parts + visual hover/tilt?** → `ShipController.cs`

### 2. O — Open/Closed Principle (OCP)
> **Plain English:** *"You should be able to add new features by adding new files—not by hacking old working files."*

Suppose tomorrow you want a **brand-new obstacle** (like a moving laser gate) or a **new movement mode** (like smooth sine-wave swimming):
- You create a new class implementing `ISegmentPatternStrategy` or `IWaveMovementStrategy`.
- You plug it into `GameBootstrapper.cs`.
- You do **not** have to edit `ShipMotor.cs`, `CorridorPoolController.cs`, or `GameLoopController.cs`.

### 3. L — Liskov Substitution Principle (LSP)
> **Plain English:** *"If two things plug into the same socket, swapping one for the other must work without surprises."*

Look at `ISaveRepository` in `CoreInterfaces.cs`:
- In the real game, `GameBootstrapper` plugs in `PlayerPrefsSaveRepository` (saves to disk).
- In automated tests (`ScoreAndPlannerTests.cs`), the test plugs in `InMemorySaveRepository` (saves in RAM so tests don't pollute your real high score!).
`ScoreService` doesn't know or care which one it got—both obey the exact same contract.

### 4. I — Interface Segregation Principle (ISP)
> **Plain English:** *"Give each worker only the buttons they actually need—not a giant remote with 50 buttons."*

Instead of one massive `IGameManager` interface with 30 methods, `CoreInterfaces.cs` splits contracts into tiny, focused pieces:
- `IInputSource` (only input: `IsThrustHeld`, `WasPausePressedThisFrame()`, `WasConfirmPressedThisFrame()`)
- `IScoreService` (only score & progress)
- `IAudioService` (only audio playback & volume)
- `IGameLoopEvents` (only event notifications)
- `IGameShellController` (only menu actions: `StartRun()`, `TogglePause()`, `ReturnToTitle()`, mode selection)

For example, `GameUiPresenter` only receives `IGameShellController`, `IGameLoopEvents`, `IScoreService`, and `IAudioService`. It literally **cannot** accidentally break ship physics.

### 5. D — Dependency Inversion Principle (DIP)
> **Plain English:** *"Plug appliances into a standard wall socket (interface), not permanently soldered into the power plant."*

High-level rules (`GameLoopController`) do not create `new PlayerPrefsSaveRepository()` or `FindFirstObjectByType<HudView>()` inside themselves.
Instead, `GameLoopController` asks for **interfaces** in its `Initialize(...)` method, and `GameBootstrapper.cs` hands it the real implementations from the outside.

### 6. Composition Over Inheritance
> **Plain English:** *"Build things by snapping small abilities together (like LEGO), not by making tall family trees."*

Instead of creating:
`Obstacle` → `MovingObstacle` → `RotatingObstacle` → `RotatingSpikeObstacle`

We snap small independent components onto a `GameObject` in `CorridorSegmentView.cs`:
- Need a spike to kill the player? Add `HazardTrigger`.
- Need a bar to spin? Also attach `ContinuousRotator`.
- Need a finish portal? Add `FinishGateTrigger`.

### 7. Data-Driven Design (`ScriptableObject`)
> **Plain English:** *"Keep tuning numbers and colors in asset files so you can tweak the feel without rewriting C#."*

- `ShipConfig.asset` (`ShipConfigSO.cs`) holds `waveAngleDegrees`, `verticalResponsiveness`, `visualTiltLerpSpeed`, and `colliderSize`.
- `NeonPalette.asset` (`NeonPaletteSO.cs`) holds all game and UI colors in one single source of truth.

---

## D. All 8 Design Patterns Used in This Project

Here is every design pattern in Space Road, how it works in real life, and where to inspect it in code.

### 1. State Pattern — The Traffic Light
- **File:** `Assets/_Project/Scripts/Core/StateMachine/GameStateMachine.cs` & `GameLoopController.cs`
- **Problem it solves:** Without states, you end up writing `if (!isDead && !isPaused && isStarted && !hasWon)` in 12 different scripts.
- **How it works:** The game can only ever be in **one** `RunState` at a time: `Title`, `Playing`, `Paused`, `Won`, or `Lost`.
  Each state defines three clear moments:
  - `Enter()` — what happens once when entering (e.g., `Paused` sets `Time.timeScale = 0`).
  - `Tick(deltaTime)` — what runs every frame while in this state (only `Playing` moves score & corridor).
  - `Exit()` — what cleans up when leaving (e.g., `Paused` restores `Time.timeScale = 1`).

### 2. Strategy Pattern — Swappable Game Plans
- **Files:**
  - `SharpWaveMovementStrategy.cs` (`IWaveMovementStrategy`)
  - `LinearDifficultyStrategy.cs` (`IDifficultyStrategy`)
  - `SegmentPatternStrategies.cs` (`ISegmentPatternStrategy`)
- **Problem it solves:** Hardcoding movement or level layouts inside `Update()` makes it painful to try new physics feels or obstacle styles.
- **How it works:** An algorithm is wrapped in its own small class behind an interface:
  - `SharpWaveMovementStrategy` takes current input + speed and returns `(Velocity, HeadingDegrees, DirectionFlipped)`.
  - `ProceduralCorridorPlanner` picks from 5 pattern strategies (`Straight`, `ZigzagTunnel`, `SpikeTeeth`, `CenterPillar`, `RotatingGate`) to build the track.

### 3. Adapter Pattern — The Travel Power Plug
- **File:** `Assets/_Project/Scripts/Gameplay/InputSystemSource.cs`
- **Problem it solves:** Unity's `InputSystem` has `Keyboard.current`, `Mouse.current`, `Touchscreen.current`, and `EventSystem.IsPointerOverGameObject()`. Gameplay code shouldn't care about hardware details.
- **How it works:** `InputSystemSource` translates all those hardware checks into one simple boolean (`IsThrustHeld`) matching `IInputSource`. It even provides `SetSimulatedThrust(...)` so automated tests can fly the ship without needing real mouse clicks!

### 4. Object Pool Pattern — Washing Plates Instead of Buying New Ones
- **Files:** `CorridorPoolController.cs`, `CorridorSegmentView.cs`, `IPoolable`
- **Problem it solves:** In an endless high-speed game, calling `Instantiate()` and `Destroy()` on hundreds of wall chunks creates garbage-collection lag spikes (stutter).
- **How it works:** `CorridorPoolController` uses Unity's built-in `ObjectPool<CorridorSegmentView>`:
  1. When the ship moves right, it asks the pool (`_pool.Get()`) for a corridor chunk ahead.
  2. When a chunk scrolls off the left side of the screen, it returns it to the pool (`_pool.Release()`), calling `OnDespawned()` to hide it and recycle it cleanly for later!

### 5. Factory Pattern — The Assembly Line
- **Files:** `NeonSpriteFactory.cs`, `UiFactory.cs`, `CorridorPoolController.CreateSegment()`
- **Problem it solves:** Creating a crisp arrow sprite, a spike triangle, or an entire multi-panel HUD takes dozens of setup lines. Putting that inside `GameLoop` or `GameBootstrapper` creates giant unreadable files.
- **How it works:** Factories centralize object creation:
  - `NeonSpriteFactory` builds crisp procedural textures & sprites (`ShipArrow`, `SpikeTriangle`, `SolidRect`, `BorderPanel`, `SoftCircle`) once and caches them.
  - `UiFactory.Build(...)` constructs the entire Canvas, HUD, Title, Pause, Settings, and End overlays in one clean place.

### 6. Observer Pattern (Events) — The Radio Station
- **Files:** `IGameLoopEvents` in `CoreInterfaces.cs`, wired in `GameBootstrapper.cs` and `GameUiPresenter.cs`
- **Problem it solves:** When the ship crashes, 4 things need to happen: show the End Screen, play a crash sound, shake the camera, and burst red particles. If `ShipCollisionDetector` directly called all 4, it would be coupled to UI, Audio, Camera, and VFX!
- **How it works:** `GameLoopController` acts like a radio station broadcasting events:
  - `StateChanged`
  - `ScoreChanged`
  - `ProgressChanged`
  - `DirectionFlipped`
  - `Crashed`
  - `LevelCompleted`
  Listeners (`GameUiPresenter`, `SideScrollCameraRig`, `ShipTrailAndVfx`, `ProceduralAudioService`) tune into the broadcast independently.

### 7. Composition Root Pattern — One Front Desk
- **File:** `Assets/_Project/Scripts/Composition/GameBootstrapper.cs`
- **Problem it solves:** In many Unity projects, scripts hunt around the scene using `FindObjectOfType` or rely on messy `public static Instance` singletons—making startup order fragile and hidden.
- **How it works:** `GameBootstrapper.Awake()` is the **single wiring room**:
  1. Loads `NeonPalette` and `ShipConfig`.
  2. Creates Core services (`PlayerPrefsSaveRepository`, `ScoreService`, strategies, `ProceduralCorridorPlanner`).
  3. Creates/initializes Scene objects (`AudioService`, `CameraRig`, `ParallaxStarfield`, `ShipController`, `CorridorPool`, `ShipTrailAndVfx`, `GameLoopController`).
  4. Builds the UI (`UiFactory.Build`) and connects `GameUiPresenter`.
  5. Subscribes Presentation observers to `GameLoopController` events.

### 8. Repository Pattern — The Storage Locker
- **Files:** `ISaveRepository` (`CoreInterfaces.cs`), `PlayerPrefsSaveRepository.cs`, `InMemorySaveRepository` (`ScoreService.cs`)
- **Problem it solves:** Calling `PlayerPrefs.SetInt(...)` everywhere scatters magic string keys across your whole project and makes unit testing hard.
- **How it works:** Only `ScoreService` and `ProceduralAudioService` talk to `ISaveRepository`, keeping save keys centralized and testable.

---

## E. A-to-Z Runtime Flow: What Happens When You Press Play?

Follow this exact chain from frame 0 to Game Over:

1. **Scene Loads (`Assets/Scenes/PlayMode.unity`)**
   - `Main Camera`, `Global Volume` (URP Bloom), and `GameBootstrapper` exist in the scene.
2. **Startup (`GameBootstrapper.Awake`)**
   - Builds all Core services, spawns `PlayerShip`, creates `CorridorPool`, builds `GameUI_Canvas`, and initializes `GameLoopController`.
   - `GameStateMachine` enters **`RunState.Title`**.
3. **Title Screen (`RunState.Title`)**
   - `TitleOverlayView` is visible (`SPACE ROAD`, `ENDLESS` / `SECTOR 01..03`, `START RUN`, `SETTINGS`).
   - `SideScrollCameraRig` gently pans the backdrop while `ShipController` hovers softly.
4. **Player Clicks `START RUN`**
   - `TitleOverlayView` fires `PlayClicked` → `GameUiPresenter` plays UI click sound & calls `Loop.StartRun()`.
   - `GameLoopController` resets `ScoreService`, resets `PlayerShip` to `(0, 0, 0)`, resets `CorridorPool`, and transitions to **`RunState.Playing`**.
5. **Every Physics & Render Frame (`RunState.Playing`)**
   - `FixedUpdate`: `ShipController` reads `IInputSource.IsThrustHeld` and tells `ShipMotor` to compute velocity via `SharpWaveMovementStrategy` (+45° when held, −45° when released).
   - If thrust flipped, `ShipMotor` raises `DirectionFlipped` → Audio plays a blip, Camera adds subtle trauma shake, VFX emits flip sparks.
   - `Update`: `GameLoopController` updates `ScoreService` from `Ship.DistanceTraveled`, updates forward speed via `LinearDifficultyStrategy`, and asks `CorridorPoolController` to spawn segments ahead and recycle segments behind.
   - `ShipController.Update` smoothly tilts the ship visual toward its heading, and `SideScrollCameraRig.LateUpdate` tracks the ship with look-ahead.
   - `GameUiPresenter` updates `HudView` score & progress bar when `ScoreChanged` / `ProgressChanged` fire.
6. **Pause (`RunState.Paused`)**
   - Pressing `Escape` / `P` or clicking `PAUSE` transitions to `Paused`: `Time.timeScale = 0`, music volume ducks by 50%, `PauseOverlayView` appears. UI tweens still animate because `GameUiPresenter` uses `Time.unscaledDeltaTime`!
7. **Collision (`RunState.Lost` or `RunState.Won`)**
   - Touching any wall/spike (`HazardTrigger`) fires `ShipCollisionDetector.HazardHit` → `ScoreService.FinalizeRun(false)` saves high score/best % → transitions to `Lost` → brief hit-stop (`timeScale = 0.05` for 65 ms), crash sound, camera shake, red explosion particles, and `EndOverlayView` pops up (`SIGNAL LOST`).
   - Reaching the golden portal (`FinishGateTrigger`) in Sector mode transitions to `Won` (`SECTOR CLEARED`) with celebratory gold burst and major-triad chime.
8. **Retry / Return to Title**
   - Clicking `RETRY RUN` calls `Loop.StartRun()` for an instant clean restart with zero leftover state.

---

## F. Complete File-by-File Map

### `Assets/_Project/Scripts/Core/`
| File | What It Does in Plain English |
|---|---|
| `Models/GameModels.cs` | Defines basic data types: `GameMode`, `RunState`, `HazardKind`, `NeonPaletteData`, `CorridorSegmentData`, `LevelDefinition`. |
| `Interfaces/CoreInterfaces.cs` | All clean contracts (`IInputSource`, `IWaveMovementStrategy`, `IScoreService`, `IAudioService`, `IGameLoopEvents`, etc.). |
| `StateMachine/GameStateMachine.cs` | Generic reusable State Machine (`RegisterState`, `Initialize`, `TransitionTo`, `Tick`). |
| `Math/Ease.cs` | Pure C# animation curves (`OutCubic`, `OutBack`, `OutElastic`). |
| `Strategies/SharpWaveMovementStrategy.cs` | Computes ±45° climb/dive velocity and flip detection. |
| `Strategies/LinearDifficultyStrategy.cs` | Computes speed and corridor gap size as distance increases. |
| `Strategies/SegmentPatternStrategies.cs` | 5 corridor obstacle pattern generators (`Straight`, `ZigzagTunnel`, `SpikeTeeth`, `CenterPillar`, `RotatingGate`). |
| `Services/ProceduralCorridorPlanner.cs` | Selects pattern strategies, guarantees safe warmup segments, and emits finish gates in Level mode. |
| `Services/ScoreService.cs` | Tracks score, distance, level completion %, best scores, plus `LevelCatalog` & `InMemorySaveRepository`. |

### `Assets/_Project/Scripts/Gameplay/`
| File | What It Does in Plain English |
|---|---|
| `ShipConfigSO.cs` | `ScriptableObject` storing ship angle, tilt speed, and hitbox size. |
| `InputSystemSource.cs` | Reads mouse/touch/keyboard via Unity Input System + supports simulated test input. |
| `ShipMotor.cs` | Moves the ship's kinematic `Rigidbody2D` using `IWaveMovementStrategy`. |
| `ShipCollisionDetector.cs` | Contains `HazardTrigger`, `FinishGateTrigger`, `ContinuousRotator`, and `ShipCollisionDetector`. |
| `ShipController.cs` | Connects input, motor, collision detector, and visual rotation/hover. |
| `CorridorSegmentView.cs` | Represents one pooled track piece (walls, neon rails, vertical step joints, hazards, finish gate). |
| `CorridorPoolController.cs` | Pools corridor segments ahead of and behind the ship with zero runtime garbage. |
| `GameLoopController.cs` | Owns `RunState` and drives `Title`, `Playing`, `Paused`, `Won`, `Lost` + crash hit-stop. |
| `PlayerPrefsSaveRepository.cs` | Saves and loads persistent scores/settings using `PlayerPrefs`. |

### `Assets/_Project/Scripts/Presentation/`
| File | What It Does in Plain English |
|---|---|
| `NeonPaletteSO.cs` | `ScriptableObject` wrapper holding `NeonPaletteData` colors. |
| `NeonSpriteFactory.cs` | Generates crisp procedural 2D sprites in code (ship arrow, spike, solid block, soft glow, UI border panel). |
| `ProceduralAudioService.cs` | Synthesizes all sound effects and ambient synth music in code with volume persistence & pause ducking. |
| `ShipTrailAndVfx.cs` | Manages the glowing wave `TrailRenderer` and pooled `ParticleSystem` bursts. |
| `SideScrollCameraRig.cs` | Tracks ship X with look-ahead, pans gently on Title, and applies trauma-based screen shake. |
| `ParallaxStarfield.cs` | Renders multi-layer scrolling space stars relative to the camera. |
| `TweenRunner.cs` | Coroutine helper for smooth scaled or unscaled animations. |

### `Assets/_Project/Scripts/UI/`
| File | What It Does in Plain English |
|---|---|
| `UiContracts.cs` | Notes that UI contracts live in `SpaceRace.Core` to keep UI and Gameplay decoupled. |
| `UiWidgets.cs` | View scripts for `HudView`, `TitleOverlayView`, `PauseOverlayView`, `SettingsOverlayView`, and `EndOverlayView`. |
| `UiFactory.cs` | Builds the uGUI Canvas (`Scale With Screen Size`), `InputSystemUIInputModule`, and all styled TMP screens. |
| `GameUiPresenter.cs` | Listens to `IGameLoopEvents`, updates UI views, and runs unscaled popup/flash animations. |

### `Assets/_Project/Scripts/Composition/` & `Assets/Tests/EditMode/`
| File | What It Does in Plain English |
|---|---|
| `GameBootstrapper.cs` | The single entry point that constructs and connects every system at game launch. |
| `GameStateMachineTests.cs` | Unit tests verifying state transitions without loading a scene. |
| `WaveMovementStrategyTests.cs` | Unit tests verifying climb/dive angles and flip flags. |
| `ScoreAndPlannerTests.cs` | Unit tests verifying Endless/Level scoring and deterministic corridor generation. |

---

## G. Your Reusable Blueprint: How to Build *Any* Game This Way

Whenever you start a brand-new game in Unity (platformer, top-down shooter, puzzle, RPG), follow this exact **7-step checklist**:

1. **Create the 5 `.asmdef` folders first** (`Core`, `Gameplay`, `Presentation`, `UI`, `Composition`) + `Tests/EditMode`.
2. **Design `Core` before touching Unity scenes:**
   - What are the **states** of a run? (`RunState` + `GameStateMachine`)
   - What are the **actions/verbs**? (`IInputSource`)
   - What **math or rules** vary? Make them **Strategies** (`IMovementStrategy`, `ISpawnStrategy`, `IDifficultyStrategy`).
   - What **events** should the game broadcast? (`IGameLoopEvents`)
3. **Write 5–10 fast EditMode tests** against `Core` first. If your `Core` is hard to unit test, that's an early warning that Unity UI or physics leaked into `Core`!
4. **Build `Gameplay` as small, focused `MonoBehaviour`s:**
   - Split Input, Motor, Collision, and Spawning/Pooling.
   - Use `ObjectPool<T>` for anything spawned repeatedly (bullets, enemies, tiles, particles).
5. **Keep `Presentation` reactive:**
   - Camera, audio, trails, and particles only **listen** to `IGameLoopEvents`—they never control gameplay rules.
   - Store all colors in one `PaletteSO` and tuning values in `ConfigSO` assets.
6. **Keep `UI` passive (MVP / Presenter pattern):**
   - UI Views only display values and raise button events (`PlayClicked`, `PauseClicked`).
   - `Presenter` listens to `IGameLoopEvents` and forwards user clicks to `IGameShellController`.
7. **Wire everything once in `Composition` (`GameBootstrapper.cs`):**
   - No `FindObjectOfType` scattered in 10 scripts. One clear startup file shows the entire architecture at a glance.

### Quick Example: How to Add a New Feature Safely
Suppose you want to add **Collectible Neon Coins**:
1. **Core:** Add `event Action<int> CoinsChanged;` to `IGameLoopEvents` and `AddCoins(int)` to `IScoreService`.
2. **Gameplay:** Add a `CoinPickupTrigger` component + spawn coins inside a new or existing `ISegmentPatternStrategy`.
3. **Presentation:** Subscribe to `CoinsChanged` to play a pickup chime and coin burst particle.
4. **UI:** Subscribe to `CoinsChanged` in `GameUiPresenter` to update a coin counter on `HudView`.
Notice you **never** had to rewrite `ShipMotor`, `GameStateMachine`, or `InputSystemSource`!

---

*Tip: Start reading the code in this order: `CoreInterfaces.cs` → `GameStateMachine.cs` → `SharpWaveMovementStrategy.cs` → `GameLoopController.cs` → `GameBootstrapper.cs`. That path shows the entire architecture in under 10 minutes!*

