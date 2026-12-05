using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceRace.Core
{
    public sealed class InMemorySaveRepository : ISaveRepository
    {
        private readonly Dictionary<string, int> _ints = new();
        private readonly Dictionary<string, float> _floats = new();

        public int GetInt(string key, int defaultValue = 0) => _ints.TryGetValue(key, out int v) ? v : defaultValue;
        public void SetInt(string key, int value) => _ints[key] = value;
        public float GetFloat(string key, float defaultValue = 0f) => _floats.TryGetValue(key, out float v) ? v : defaultValue;
        public void SetFloat(string key, float value) => _floats[key] = value;
    }

    public sealed class ScoreService : IScoreService
    {
        private const string EndlessBestKey = "SpaceRace.BestEndlessScore";
        private const string LevelPercentPrefix = "SpaceRace.LevelBest.";

        private readonly ISaveRepository _save;
        private GameMode _mode;
        private LevelDefinition _level;

        public int CurrentScore { get; private set; }
        public int BestEndlessScore { get; private set; }
        public float DistanceMeters { get; private set; }
        public float Progress01 { get; private set; }
        public bool IsNewBest { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<float> OnProgressChanged;

        public ScoreService(ISaveRepository saveRepository)
        {
            _save = saveRepository ?? throw new ArgumentNullException(nameof(saveRepository));
            BestEndlessScore = _save.GetInt(EndlessBestKey, 0);
        }

        public void ResetRun(GameMode mode, LevelDefinition level)
        {
            _mode = mode;
            _level = level;
            CurrentScore = 0;
            DistanceMeters = 0f;
            Progress01 = 0f;
            IsNewBest = false;
            BestEndlessScore = _save.GetInt(EndlessBestKey, 0);
            OnScoreChanged?.Invoke(0);
            OnProgressChanged?.Invoke(0f);
        }

        public void UpdateDistance(float distanceMeters)
        {
            DistanceMeters = Mathf.Max(0f, distanceMeters);
            int nextScore = Mathf.FloorToInt(DistanceMeters * 10f);
            if (nextScore != CurrentScore)
            {
                CurrentScore = nextScore;
                OnScoreChanged?.Invoke(CurrentScore);
            }

            if (_mode == GameMode.Level && _level != null)
            {
                float nextProgress = Mathf.Clamp01(DistanceMeters / Mathf.Max(1f, _level.TargetDistanceMeters));
                if (!Mathf.Approximately(nextProgress, Progress01))
                {
                    Progress01 = nextProgress;
                    OnProgressChanged?.Invoke(Progress01);
                }
            }
        }

        public void FinalizeRun(bool won)
        {
            if (_mode == GameMode.Endless)
            {
                if (CurrentScore > BestEndlessScore)
                {
                    BestEndlessScore = CurrentScore;
                    IsNewBest = true;
                    _save.SetInt(EndlessBestKey, BestEndlessScore);
                }
                return;
            }

            if (_level != null)
            {
                int percent = won ? 100 : Mathf.Clamp(Mathf.FloorToInt(Progress01 * 100f), 0, 99);
                string key = LevelPercentPrefix + _level.Id;
                int existing = _save.GetInt(key, 0);
                if (percent > existing)
                {
                    IsNewBest = true;
                    _save.SetInt(key, percent);
                }
            }
        }

        public int GetLevelBestPercent(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return 0;
            return _save.GetInt(LevelPercentPrefix + levelId, 0);
        }
    }

    public static class LevelCatalog
    {
        public static IReadOnlyList<LevelDefinition> CreateDefaultLevels()
        {
            return new[]
            {
                new LevelDefinition("sector_01", "Sector 01 · Neon Drift", 104729, 140f, 9.5f, 12.0f, 2.55f, 2.05f),
                new LevelDefinition("sector_02", "Sector 02 · Spike Pulse", 209311, 200f, 11.0f, 14.5f, 2.35f, 1.80f),
                new LevelDefinition("sector_03", "Sector 03 · Hyper Core", 318841, 260f, 12.5f, 17.0f, 2.15f, 1.60f)
            };
        }
    }
}

