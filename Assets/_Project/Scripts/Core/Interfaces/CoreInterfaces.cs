using System;
using System.Collections.Generic;

namespace SpaceRace.Core
{
    public interface IGameShellController
    {
        GameMode SelectedMode { get; }
        int SelectedLevelIndex { get; }
        IReadOnlyList<LevelDefinition> Levels { get; }
        void SelectEndlessMode();
        void SelectLevel(int index);
        void StartRun();
        void TogglePause();
        void ReturnToTitle();
    }

    public interface IInputSource
    {
        bool IsThrustHeld { get; }
        bool WasPausePressedThisFrame();
        bool WasConfirmPressedThisFrame();
    }

    public interface IWaveMovementStrategy
    {
        WaveStepResult ComputeStep(in WaveMovementInput input);
    }

    public interface IDifficultyStrategy
    {
        DifficultySnapshot Evaluate(float distanceMeters, GameMode mode, LevelDefinition level);
    }

    public interface ISegmentPatternStrategy
    {
        string PatternName { get; }
        bool CanUse(int segmentIndex, DifficultySnapshot difficulty);
        CorridorSegmentData Generate(
            int segmentIndex,
            float startX,
            float segmentLength,
            float previousCenterY,
            DifficultySnapshot difficulty,
            Random rng);
    }

    public interface ISaveRepository
    {
        int GetInt(string key, int defaultValue = 0);
        void SetInt(string key, int value);
        float GetFloat(string key, float defaultValue = 0f);
        void SetFloat(string key, float value);
    }

    public interface IScoreService
    {
        int CurrentScore { get; }
        int BestEndlessScore { get; }
        float DistanceMeters { get; }
        float Progress01 { get; }
        bool IsNewBest { get; }

        void ResetRun(GameMode mode, LevelDefinition level);
        void UpdateDistance(float distanceMeters);
        void FinalizeRun(bool won);
        int GetLevelBestPercent(string levelId);
    }

    public interface IGameLoopEvents
    {
        event Action<RunState> StateChanged;
        event Action<int> ScoreChanged;
        event Action<float> ProgressChanged;
        event Action<bool> DirectionFlipped;
        event Action Crashed;
        event Action LevelCompleted;
    }

    public interface IAudioService
    {
        float MusicVolume { get; set; }
        float SfxVolume { get; set; }
        void PlayFlip(bool upward);
        void PlayCrash();
        void PlayWin();
        void PlayUiClick();
        void SetPausedDuck(bool paused);
    }

    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }
}
