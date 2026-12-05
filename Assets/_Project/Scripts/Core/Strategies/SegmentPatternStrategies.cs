using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceRace.Core
{
    public sealed class StraightCorridorStrategy : ISegmentPatternStrategy
    {
        public string PatternName => "Straight";
        public bool CanUse(int segmentIndex, DifficultySnapshot difficulty) => true;

        public CorridorSegmentData Generate(
            int segmentIndex, float startX, float segmentLength, float previousCenterY, DifficultySnapshot difficulty, System.Random rng)
        {
            float centerY = Mathf.Clamp(previousCenterY * 0.5f, -2.5f, 2.5f);
            return new CorridorSegmentData(segmentIndex, startX, segmentLength, centerY, difficulty.HalfGap, false, Array.Empty<HazardPlacement>());
        }
    }

    public sealed class ZigzagTunnelStrategy : ISegmentPatternStrategy
    {
        private readonly float _maxCenterY;
        public string PatternName => "ZigzagTunnel";

        public ZigzagTunnelStrategy(float maxCenterY = 2.6f)
        {
            _maxCenterY = maxCenterY;
        }

        public bool CanUse(int segmentIndex, DifficultySnapshot difficulty) => segmentIndex >= 2;

        public CorridorSegmentData Generate(
            int segmentIndex, float startX, float segmentLength, float previousCenterY, DifficultySnapshot difficulty, System.Random rng)
        {
            float step = (float)(rng.NextDouble() * 2.0 - 1.0) * 1.45f;
            float centerY = Mathf.Clamp(previousCenterY + step, -_maxCenterY, _maxCenterY);

            var hazards = new List<HazardPlacement>();
            if (rng.NextDouble() < difficulty.HazardDensity * 0.65f)
            {
                bool onTop = rng.Next(2) == 0;
                float spikeHeight = Mathf.Min(0.85f, difficulty.HalfGap * 0.38f);
                float y = onTop
                    ? centerY + difficulty.HalfGap - spikeHeight * 0.5f
                    : centerY - difficulty.HalfGap + spikeHeight * 0.5f;

                hazards.Add(new HazardPlacement(
                    onTop ? HazardKind.TopSpike : HazardKind.BottomSpike,
                    new Vector2(segmentLength * 0.5f, y),
                    new Vector2(0.8f, spikeHeight)));
            }

            return new CorridorSegmentData(segmentIndex, startX, segmentLength, centerY, difficulty.HalfGap, false, hazards.ToArray());
        }
    }

    public sealed class SpikeTeethStrategy : ISegmentPatternStrategy
    {
        public string PatternName => "SpikeTeeth";

        public bool CanUse(int segmentIndex, DifficultySnapshot difficulty) => segmentIndex >= 3;

        public CorridorSegmentData Generate(
            int segmentIndex, float startX, float segmentLength, float previousCenterY, DifficultySnapshot difficulty, System.Random rng)
        {
            float centerY = Mathf.Clamp(previousCenterY * 0.7f, -2.1f, 2.1f);
            bool startTop = rng.Next(2) == 0;
            float spikeHeight = Mathf.Min(0.95f, difficulty.HalfGap * 0.42f);

            var hazards = new[]
            {
                new HazardPlacement(
                    startTop ? HazardKind.TopSpike : HazardKind.BottomSpike,
                    new Vector2(segmentLength * 0.28f, centerY + (startTop ? difficulty.HalfGap - spikeHeight * 0.5f : -difficulty.HalfGap + spikeHeight * 0.5f)),
                    new Vector2(0.85f, spikeHeight)),
                new HazardPlacement(
                    startTop ? HazardKind.BottomSpike : HazardKind.TopSpike,
                    new Vector2(segmentLength * 0.74f, centerY + (startTop ? -difficulty.HalfGap + spikeHeight * 0.5f : difficulty.HalfGap - spikeHeight * 0.5f)),
                    new Vector2(0.85f, spikeHeight))
            };

            return new CorridorSegmentData(segmentIndex, startX, segmentLength, centerY, difficulty.HalfGap, false, hazards);
        }
    }

    public sealed class CenterPillarStrategy : ISegmentPatternStrategy
    {
        public string PatternName => "CenterPillar";

        public bool CanUse(int segmentIndex, DifficultySnapshot difficulty) => segmentIndex >= 4 && difficulty.HalfGap >= 1.7f;

        public CorridorSegmentData Generate(
            int segmentIndex, float startX, float segmentLength, float previousCenterY, DifficultySnapshot difficulty, System.Random rng)
        {
            float centerY = Mathf.Clamp(previousCenterY * 0.5f, -1.8f, 1.8f);
            float expandedGap = Mathf.Max(difficulty.HalfGap, 2.25f);
            float blockOffset = (float)(rng.NextDouble() * 0.5 - 0.25);

            var hazards = new[]
            {
                new HazardPlacement(
                    HazardKind.CenterBlock,
                    new Vector2(segmentLength * 0.5f, centerY + blockOffset),
                    new Vector2(0.95f, 0.95f))
            };

            return new CorridorSegmentData(segmentIndex, startX, segmentLength, centerY, expandedGap, false, hazards);
        }
    }

    public sealed class RotatingGateStrategy : ISegmentPatternStrategy
    {
        public string PatternName => "RotatingGate";

        public bool CanUse(int segmentIndex, DifficultySnapshot difficulty) => segmentIndex >= 5 && difficulty.Tier >= 2;

        public CorridorSegmentData Generate(
            int segmentIndex, float startX, float segmentLength, float previousCenterY, DifficultySnapshot difficulty, System.Random rng)
        {
            float centerY = Mathf.Clamp(previousCenterY * 0.4f, -1.5f, 1.5f);
            float expandedGap = Mathf.Max(difficulty.HalfGap, 2.4f);
            float direction = rng.Next(2) == 0 ? 1f : -1f;
            float angularSpeed = direction * (95f + difficulty.Tier * 15f);

            var hazards = new[]
            {
                new HazardPlacement(
                    HazardKind.RotatingBar,
                    new Vector2(segmentLength * 0.5f, centerY),
                    new Vector2(0.32f, 1.55f),
                    rng.Next(0, 180),
                    angularSpeed)
            };

            return new CorridorSegmentData(segmentIndex, startX, segmentLength, centerY, expandedGap, false, hazards);
        }
    }
}

