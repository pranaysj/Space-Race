using System;
using System.Collections;
using System.Collections.Generic;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Gameplay
{
    public sealed class GameLoopController : MonoBehaviour, IGameLoopEvents, IGameShellController
    {
        private sealed class DelegateGameState : IGameState
        {
            private readonly Action _onEnter;
            private readonly Action<float> _onTick;
            private readonly Action _onExit;

            public RunState Id { get; }

            public DelegateGameState(RunState id, Action onEnter = null, Action<float> onTick = null, Action onExit = null)
            {
                Id = id;
                _onEnter = onEnter;
                _onTick = onTick;
                _onExit = onExit;
            }

            public void Enter() => _onEnter?.Invoke();
            public void Tick(float deltaTime) => _onTick?.Invoke(deltaTime);
            public void Exit() => _onExit?.Invoke();
        }

        private readonly GameStateMachine _stateMachine = new();

        private IInputSource _input;
        private IScoreService _scoreService;
        private IDifficultyStrategy _difficultyStrategy;
        private IAudioService _audioService;
        private ShipController _ship;
        private CorridorPoolController _corridorPool;
        private IReadOnlyList<LevelDefinition> _levels;

        private GameMode _selectedMode = GameMode.Endless;
        private int _selectedLevelIndex;
        private Coroutine _hitStopRoutine;

        public RunState CurrentState => _stateMachine.CurrentStateId;
        public GameMode SelectedMode => _selectedMode;
        public int SelectedLevelIndex => _selectedLevelIndex;
        public IReadOnlyList<LevelDefinition> Levels => _levels;
        public LevelDefinition CurrentLevel =>
            _selectedMode == GameMode.Level && _levels != null && _levels.Count > 0
                ? _levels[Mathf.Clamp(_selectedLevelIndex, 0, _levels.Count - 1)]
                : null;

        public event Action<RunState> StateChanged;
        public event Action<int> ScoreChanged;
        public event Action<float> ProgressChanged;
        public event Action<bool> DirectionFlipped;
        public event Action Crashed;
        public event Action LevelCompleted;

        public void Initialize(
            IInputSource inputSource,
            IScoreService scoreService,
            IDifficultyStrategy difficultyStrategy,
            IAudioService audioService,
            ShipController ship,
            CorridorPoolController corridorPool,
            IReadOnlyList<LevelDefinition> levels)
        {
            _input = inputSource;
            _scoreService = scoreService;
            _difficultyStrategy = difficultyStrategy;
            _audioService = audioService;
            _ship = ship;
            _corridorPool = corridorPool;
            _levels = levels;

            if (_scoreService is ScoreService concreteScore)
            {
                concreteScore.OnScoreChanged += score => ScoreChanged?.Invoke(score);
                concreteScore.OnProgressChanged += progress => ProgressChanged?.Invoke(progress);
            }

            _ship.Motor.DirectionFlipped += upward =>
            {
                _audioService?.PlayFlip(upward);
                DirectionFlipped?.Invoke(upward);
            };
            _ship.Collision.HazardHit += HandleHazardHit;
            _ship.Collision.FinishReached += HandleFinishReached;

            RegisterStates();
            _stateMachine.OnTransitioned += (_, next) => StateChanged?.Invoke(next);
            _stateMachine.Initialize(RunState.Title);
        }

        public void SelectEndlessMode()
        {
            _selectedMode = GameMode.Endless;
        }

        public void SelectLevel(int index)
        {
            _selectedMode = GameMode.Level;
            if (_levels != null && _levels.Count > 0)
            {
                _selectedLevelIndex = Mathf.Clamp(index, 0, _levels.Count - 1);
            }
        }

        public void StartRun()
        {
            StopHitStop();
            Time.timeScale = 1f;
            _audioService?.SetPausedDuck(false);

            LevelDefinition level = CurrentLevel;
            _scoreService.ResetRun(_selectedMode, level);
            _ship.ResetShip(Vector3.zero);
            _corridorPool.ResetCorridor(_selectedMode, level, Environment.TickCount, 0f);

            _stateMachine.TransitionTo(RunState.Playing);
        }

        public void TogglePause()
        {
            if (CurrentState == RunState.Playing)
            {
                _stateMachine.TransitionTo(RunState.Paused);
            }
            else if (CurrentState == RunState.Paused)
            {
                _stateMachine.TransitionTo(RunState.Playing);
            }
        }

        public void ReturnToTitle()
        {
            StopHitStop();
            Time.timeScale = 1f;
            _audioService?.SetPausedDuck(false);
            _stateMachine.TransitionTo(RunState.Title);
        }

        private void Update()
        {
            if (_input != null && _input.WasPausePressedThisFrame())
            {
                if (CurrentState == RunState.Playing || CurrentState == RunState.Paused)
                {
                    TogglePause();
                }
            }

            _stateMachine.Tick(Time.deltaTime);
        }

        private void RegisterStates()
        {
            _stateMachine.RegisterState(new DelegateGameState(
                RunState.Title,
                onEnter: () =>
                {
                    Time.timeScale = 1f;
                    _audioService?.SetPausedDuck(false);
                    _ship.ResetShip(Vector3.zero);
                    _corridorPool.ResetCorridor(_selectedMode, CurrentLevel, 104729, 0f);
                }));

            _stateMachine.RegisterState(new DelegateGameState(
                RunState.Playing,
                onEnter: () =>
                {
                    Time.timeScale = 1f;
                    _audioService?.SetPausedDuck(false);
                    _ship.SetPlaying(true);
                },
                onTick: _ =>
                {
                    float dist = _ship.DistanceTraveled;
                    _scoreService.UpdateDistance(dist);
                    DifficultySnapshot diff = _difficultyStrategy.Evaluate(dist, _selectedMode, CurrentLevel);
                    _ship.SetForwardSpeed(diff.ForwardSpeed);
                    _corridorPool.Tick(_ship.transform.position.x);
                },
                onExit: () =>
                {
                    _ship.SetPlaying(false);
                }));

            _stateMachine.RegisterState(new DelegateGameState(
                RunState.Paused,
                onEnter: () =>
                {
                    Time.timeScale = 0f;
                    _audioService?.SetPausedDuck(true);
                },
                onExit: () =>
                {
                    Time.timeScale = 1f;
                    _audioService?.SetPausedDuck(false);
                }));

            _stateMachine.RegisterState(new DelegateGameState(
                RunState.Lost,
                onEnter: () =>
                {
                    _scoreService.FinalizeRun(won: false);
                    _audioService?.PlayCrash();
                    Crashed?.Invoke();
                    _hitStopRoutine = StartCoroutine(CrashHitStopRoutine());
                },
                onExit: StopHitStop));

            _stateMachine.RegisterState(new DelegateGameState(
                RunState.Won,
                onEnter: () =>
                {
                    _scoreService.FinalizeRun(won: true);
                    _audioService?.PlayWin();
                    LevelCompleted?.Invoke();
                }));
        }

        private void HandleHazardHit()
        {
            if (CurrentState != RunState.Playing) return;
            _scoreService.UpdateDistance(_ship.DistanceTraveled);
            _stateMachine.TransitionTo(RunState.Lost);
        }

        private void HandleFinishReached()
        {
            if (CurrentState != RunState.Playing) return;
            _scoreService.UpdateDistance(_ship.DistanceTraveled);
            _stateMachine.TransitionTo(RunState.Won);
        }

        private IEnumerator CrashHitStopRoutine()
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(0.065f);
            Time.timeScale = 1f;
            _hitStopRoutine = null;
        }

        private void StopHitStop()
        {
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
                _hitStopRoutine = null;
            }
            Time.timeScale = 1f;
        }
    }
}
