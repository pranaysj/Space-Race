using UnityEngine;

namespace SpaceRace.Core
{
    public sealed class LinearDifficultyStrategy : IDifficultyStrategy
    {
        private readonly float _endlessBaseSpeed;
        private readonly float _endlessMaxSpeed;
        private readonly float _endlessRampDistance;
        private readonly float _endlessBaseHalfGap;
        private readonly float _endlessMinHalfGap;

        public LinearDifficultyStrategy(
            float endlessBaseSpeed = 9.5f,
            float endlessMaxSpeed = 18.5f,
            float endlessRampDistance = 420f,
            float endlessBaseHalfGap = 2.6f,
            float endlessMinHalfGap = 1.55f)
        {
            _endlessBaseSpeed = endlessBaseSpeed;
            _endlessMaxSpeed = endlessMaxSpeed;
            _endlessRampDistance = Mathf.Max(1f, endlessRampDistance);
            _endlessBaseHalfGap = endlessBaseHalfGap;
            _endlessMinHalfGap = endlessMinHalfGap;
        }

        public DifficultySnapshot Evaluate(float distanceMeters, GameMode mode, LevelDefinition level)
        {
            float d = Mathf.Max(0f, distanceMeters);

            if (mode == GameMode.Level && level != null)
            {
                float progress = Mathf.Clamp01(d / Mathf.Max(1f, level.TargetDistanceMeters));
                float speed = Mathf.Lerp(level.BaseSpeed, level.MaxSpeed, progress);
                float halfGap = Mathf.Lerp(level.BaseHalfGap, level.MinHalfGap, progress);
                float density = Mathf.Lerp(0.35f, 0.90f, progress);
                int tier = 1 + Mathf.FloorToInt(progress * 3.99f);
                return new DifficultySnapshot(speed, halfGap, density, tier);
            }

            float t = Mathf.Clamp01(d / _endlessRampDistance);
            float endlessSpeed = Mathf.Lerp(_endlessBaseSpeed, _endlessMaxSpeed, t);
            float endlessGap = Mathf.Lerp(_endlessBaseHalfGap, _endlessMinHalfGap, t);
            float endlessDensity = Mathf.Lerp(0.30f, 0.95f, t);
            int endlessTier = 1 + Mathf.FloorToInt(t * 4.99f);
            return new DifficultySnapshot(endlessSpeed, endlessGap, endlessDensity, endlessTier);
        }
    }
}

