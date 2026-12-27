using System.Collections.Generic;
using CoreCurveMath = ZeroUI.Core.Media.CurveMath;

namespace ZeroUI.Wpf.Media
{
    /// <summary>
    /// Forwarding facade to shared <see cref="ZeroUI.Core.Media.CurveMath"/> engine.
    /// </summary>
    public static class CurveMath
    {
        public const int LutSize = CoreCurveMath.LutSize;

        public static List<(float x, float y)> Normalize(IReadOnlyList<(float x, float y)>? points) => CoreCurveMath.Normalize(points);
        public static bool IsIdentity(IReadOnlyList<(float x, float y)> normalized) => CoreCurveMath.IsIdentity(normalized);
        public static float[] BuildLut(IReadOnlyList<(float x, float y)>? points) => CoreCurveMath.BuildLut(points);
        public static float Eval(float[] lut, float x) => CoreCurveMath.Eval(lut, x);
        public static string Serialize(IReadOnlyList<(float x, float y)> points) => CoreCurveMath.Serialize(points);
        public static List<(float x, float y)>? Parse(string? s) => CoreCurveMath.Parse(s);
    }
}
