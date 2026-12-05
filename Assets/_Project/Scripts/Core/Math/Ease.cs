using System;

namespace SpaceRace.Core
{
    public static class Ease
    {
        public static float Linear(float t) => Clamp01(t);

        public static float OutCubic(float t)
        {
            t = Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float shifted = t - 1f;
            return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
        }

        public static float OutElastic(float t)
        {
            t = Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * (float)Math.PI) / 3f;
            return (float)(Math.Pow(2d, -10d * t) * Math.Sin((t * 10d - 0.75d) * c4) + 1d);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}

