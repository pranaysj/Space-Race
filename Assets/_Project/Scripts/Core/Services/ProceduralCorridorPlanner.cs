using System;
using System.Collections.Generic;

namespace SpaceRace.Core
{
    public sealed class ProceduralCorridorPlanner
    {
        private readonly IReadOnlyList<ISegmentPatternStrategy> _strategies;
        private readonly ISegmentPatternStrategy _warmupStrategy;
        private readonly IDifficultyStrategy _difficultyStrategy;

        private System.Random _rng;
        private GameMode _mode;
        private LevelDefinition _level;
        private int _nextSegmentIndex;
        private float _nextStartX;
        private float _lastCenterY;
        private float _lastTopEdge;
        private float _lastBottomEdge;
        private bool _finishEmitted;

        public ProceduralCorridorPlanner(
            IReadOnlyList<ISegmentPatternStrategy> strategies,
            IDifficultyStrategy difficultyStrategy,
            ISegmentPatternStrategy warmupStrategy = null)
        {
            _strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
            _difficultyStrategy = difficultyStrategy ?? throw new ArgumentNullException(nameof(difficultyStrategy));
            _warmupStrategy = warmupStrategy ?? new StraightCorridorStrategy();
        }

        public void Reset(GameMode mode, LevelDefinition level, int seed, float initialStartX = -4f)
        {
            _mode = mode;
            _level = level;
            _rng = new System.Random(mode == GameMode.Level && level != null ? level.Seed : seed);
            _nextSegmentIndex = 0;
            _nextStartX = initialStartX;
            _lastCenterY = 0f;
            DifficultySnapshot initialDiff = _difficultyStrategy.Evaluate(0f, mode, level);
            _lastTopEdge = initialDiff.HalfGap;
            _lastBottomEdge = -initialDiff.HalfGap;
            _finishEmitted = false;
        }

        public bool HasMoreSegments => _mode == GameMode.Endless || !_finishEmitted;

        public CorridorSegmentData NextSegment(float segmentLength)
        {
            if (_rng == null)
            {
                Reset(GameMode.Endless, null, Environment.TickCount);
            }

            if (_mode == GameMode.Level && _level != null && !_finishEmitted && _nextStartX >= _level.TargetDistanceMeters)
            {
                _finishEmitted = true;
                var finishSegment = new CorridorSegmentData(
                    _nextSegmentIndex++,
                    _nextStartX,
                    segmentLength,
                    _lastCenterY * 0.3f,
                    2.7f,
                    true,
                    Array.Empty<HazardPlacement>(),
                    _lastTopEdge,
                    _lastBottomEdge);

                _nextStartX += segmentLength;
                _lastCenterY = finishSegment.CenterY;
                _lastTopEdge = finishSegment.CenterY + finishSegment.HalfGap;
                _lastBottomEdge = finishSegment.CenterY - finishSegment.HalfGap;
                return finishSegment;
            }

            DifficultySnapshot difficulty = _difficultyStrategy.Evaluate(_nextStartX, _mode, _level);
            ISegmentPatternStrategy chosen = ChooseStrategy(_nextSegmentIndex, difficulty);
            CorridorSegmentData rawSegment = chosen.Generate(
                _nextSegmentIndex,
                _nextStartX,
                segmentLength,
                _lastCenterY,
                difficulty,
                _rng);

            var segment = new CorridorSegmentData(
                rawSegment.Index,
                rawSegment.StartX,
                rawSegment.Length,
                rawSegment.CenterY,
                rawSegment.HalfGap,
                rawSegment.IsFinishSegment,
                rawSegment.Hazards,
                _lastTopEdge,
                _lastBottomEdge);

            _nextSegmentIndex++;
            _nextStartX += segmentLength;
            _lastCenterY = segment.CenterY;
            _lastTopEdge = segment.CenterY + segment.HalfGap;
            _lastBottomEdge = segment.CenterY - segment.HalfGap;
            return segment;
        }

        private ISegmentPatternStrategy ChooseStrategy(int index, DifficultySnapshot difficulty)
        {
            if (index < 2)
            {
                return _warmupStrategy;
            }

            var eligible = new List<ISegmentPatternStrategy>(_strategies.Count);
            for (int i = 0; i < _strategies.Count; i++)
            {
                if (_strategies[i].CanUse(index, difficulty))
                {
                    eligible.Add(_strategies[i]);
                }
            }

            if (eligible.Count == 0)
            {
                return _warmupStrategy;
            }

            return eligible[_rng.Next(eligible.Count)];
        }
    }
}
