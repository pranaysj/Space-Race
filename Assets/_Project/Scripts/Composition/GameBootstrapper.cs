using System.Collections.Generic;
using SpaceRace.Core;
using SpaceRace.Gameplay;
using SpaceRace.Presentation;
using SpaceRace.UI;
using UnityEngine;

namespace SpaceRace.Composition
{
    /// <summary>
    /// Explicit Composition Root: constructs Core services, binds Scene subsystems,
    /// and wires Observer subscriptions with zero hidden globals or FindObjectOfType calls.
    /// </summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [Header("Optional ScriptableObject Configs")]
        [SerializeField] private NeonPaletteSO paletteAsset;
        [SerializeField] private ShipConfigSO shipConfig;

        public GameLoopController Loop { get; private set; }
        public InputSystemSource InputSource { get; private set; }
        public ScoreService ScoreService { get; private set; }
        public ProceduralAudioService AudioService { get; private set; }
        public ShipController Ship { get; private set; }
        public CorridorPoolController CorridorPool { get; private set; }
        public SideScrollCameraRig CameraRig { get; private set; }
        public ShipTrailAndVfx Vfx { get; private set; }
        public GameUiPresenter UiPresenter { get; private set; }

        private void Awake()
        {
            NeonPaletteData palette = paletteAsset != null
                ? paletteAsset.Data
                : NeonPaletteData.CreateDefault();

            IReadOnlyList<LevelDefinition> levels = LevelCatalog.CreateDefaultLevels();

            // 1. Core pure-C# services & strategies
            var saveRepo = new PlayerPrefsSaveRepository();
            ScoreService = new ScoreService(saveRepo);
            InputSource = new InputSystemSource();
            var movementStrategy = new SharpWaveMovementStrategy();
            var difficultyStrategy = new LinearDifficultyStrategy();
            var patternStrategies = new ISegmentPatternStrategy[]
            {
                new StraightCorridorStrategy(),
                new ZigzagTunnelStrategy(),
                new SpikeTeethStrategy(),
                new CenterPillarStrategy(),
                new RotatingGateStrategy()
            };
            var planner = new ProceduralCorridorPlanner(patternStrategies, difficultyStrategy);

            // 2. Audio service
            var audioGo = new GameObject("AudioService");
            audioGo.transform.SetParent(transform, false);
            AudioService = audioGo.AddComponent<ProceduralAudioService>();
            AudioService.Initialize(saveRepo);

            // 3. Camera rig + Parallax starfield
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            CameraRig = mainCam.GetComponent<SideScrollCameraRig>();
            if (CameraRig == null)
            {
                CameraRig = mainCam.gameObject.AddComponent<SideScrollCameraRig>();
            }

            var starfieldGo = new GameObject("ParallaxStarfield");
            starfieldGo.transform.SetParent(transform, false);
            var starfield = starfieldGo.AddComponent<ParallaxStarfield>();
            starfield.Initialize(mainCam.transform, palette);

            // 4. Ship entity (SRP: Motor + CollisionDetector + Visual child)
            Ship = CreateShip(palette);
            Ship.Initialize(InputSource, movementStrategy, shipConfig);
            CameraRig.Bind(Ship.transform, palette);

            // 5. Corridor object pool
            var poolGo = new GameObject("CorridorPool");
            poolGo.transform.SetParent(transform, false);
            CorridorPool = poolGo.AddComponent<CorridorPoolController>();
            CorridorPool.Initialize(planner, new CorridorVisualConfig(NeonSpriteFactory.SolidRect, NeonSpriteFactory.SpikeTriangle, palette));

            // 6. VFX & Trail
            var vfxGo = new GameObject("ShipVfxController");
            vfxGo.transform.SetParent(transform, false);
            Vfx = vfxGo.AddComponent<ShipTrailAndVfx>();
            Vfx.Initialize(Ship.transform, palette);

            // 7. Single Run-State Owner (GameLoopController)
            var loopGo = new GameObject("GameLoopController");
            loopGo.transform.SetParent(transform, false);
            Loop = loopGo.AddComponent<GameLoopController>();
            Loop.Initialize(InputSource, ScoreService, difficultyStrategy, AudioService, Ship, CorridorPool, levels);

            // Wire presentation observers to Loop events
            Loop.StateChanged += state =>
            {
                CameraRig.SetRunState(state);
                if (state == RunState.Playing)
                {
                    Vfx.ResetForRun();
                }
            };
            Loop.DirectionFlipped += _ =>
            {
                CameraRig.AddTrauma(0.14f);
                Vfx.OnDirectionFlipped(Ship.transform.position);
            };
            Loop.Crashed += () =>
            {
                CameraRig.AddTrauma(0.75f);
                Vfx.OnCrashed(Ship.transform.position);
            };
            Loop.LevelCompleted += () =>
            {
                CameraRig.AddTrauma(0.35f);
                Vfx.OnWon(Ship.transform.position);
            };

            // 8. uGUI + TextMeshPro Shell & HUD
            UiHierarchyRefs uiRefs = UiFactory.Build(
                mainCam,
                palette,
                NeonSpriteFactory.BorderPanel,
                NeonSpriteFactory.SolidRect,
                levels);

            UiPresenter = uiRefs.Canvas.gameObject.AddComponent<GameUiPresenter>();
            UiPresenter.Initialize(uiRefs, Loop, Loop, ScoreService, AudioService, palette);
        }

        private ShipController CreateShip(NeonPaletteData palette)
        {
            var shipGo = new GameObject("PlayerShip");
            shipGo.transform.position = Vector3.zero;
            shipGo.AddComponent<Rigidbody2D>();
            shipGo.AddComponent<BoxCollider2D>();

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(shipGo.transform, false);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = NeonSpriteFactory.ShipArrow;
            sr.color = palette.ShipPrimary;
            sr.sortingOrder = 10;
            visualGo.transform.localScale = new Vector3(0.86f, 0.86f, 1f);

            // Soft additive/glow halo behind ship
            var glowGo = new GameObject("GlowHalo");
            glowGo.transform.SetParent(visualGo.transform, false);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = NeonSpriteFactory.SoftCircle;
            glowSr.color = new Color(palette.ShipPrimary.r, palette.ShipPrimary.g, palette.ShipPrimary.b, 0.35f);
            glowSr.sortingOrder = 9;
            glowGo.transform.localScale = new Vector3(1.6f, 1.25f, 1f);

            var controller = shipGo.AddComponent<ShipController>();

            // Assign private serialized visualRoot cleanly via Serialized/public helper or reflection-free init:
            // Let's keep ShipController exposing BindVisualRoot for clean Composition Root wiring!
            controller.BindVisualRoot(visualGo.transform);
            return controller;
        }
    }
}

