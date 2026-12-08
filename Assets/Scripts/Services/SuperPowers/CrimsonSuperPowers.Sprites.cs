using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static Color BlendClockLayer(Color dst, Color src, float srcA)
        {
            float a = Mathf.Clamp01(srcA);
            if (a <= 0.0001f) return dst;
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return dst;
            return new Color(
                (src.r * a + dst.r * dst.a * (1f - a)) / outA,
                (src.g * a + dst.g * dst.a * (1f - a)) / outA,
                (src.b * a + dst.b * dst.a * (1f - a)) / outA,
                outA);
        }
    }
}
