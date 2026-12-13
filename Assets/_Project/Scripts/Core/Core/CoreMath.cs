using System;

namespace HorrorGame.Core
{
    /// <summary>
    /// Shared Pure C# math helpers compatible with C# 9.0 / Unity 2022.3 LTS and Unity 6 LTS.
    /// </summary>
    public static class CoreMath
    {
        public static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        public static float Clamp01(float value)
        {
            return Clamp(value, 0f, 1f);
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }
            return current + Math.Sign(target - current) * maxDelta;
        }
    }
}
