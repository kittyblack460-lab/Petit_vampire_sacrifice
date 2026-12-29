using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Yeux en spirale de l'Onde Hypnotique : petits disques au pixel (37,5 px par unite), 8 images de rotation.</summary>
    internal static class VfxHypnoSprites
    {
        internal const float Ppu = 37.5f;
        internal const int EyeFrameCount = 8;
        private const int SmallSize = 9;
        private const int LargeSize = 11;
        private const float SpiralPitch = 3.1f;

        private static readonly Sprite[] SmallEyes = new Sprite[EyeFrameCount];
        private static readonly Sprite[] LargeEyes = new Sprite[EyeFrameCount];

        internal static Sprite GetEye(bool large, int frame)
        {
            int f = ((frame % EyeFrameCount) + EyeFrameCount) % EyeFrameCount;
            Sprite[] cache = large ? LargeEyes : SmallEyes;
            if (cache[f] == null) cache[f] = DrawEye(large ? LargeSize : SmallSize, f);
            return cache[f];
        }

        private static Sprite DrawEye(int size, int frame)
        {
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            Color rim = PixelDraw.Hex("#2a0a5e");
            Color arm = PixelDraw.Hex("#b012c0");
            Color light = PixelDraw.Hex("#fff0ff");
            float c = (size - 1) * 0.5f;
            float rot = -frame * Mathf.PI * 2f / EyeFrameCount;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > size * 0.5f - 0.05f) continue;
                    Color col = rim;
                    if (r <= size * 0.5f - 1.05f)
                    {
                        float phase = Mathf.Repeat(r / SpiralPitch - (Mathf.Atan2(dy, dx) - rot) / (Mathf.PI * 2f), 1f);
                        col = r < 0.6f || phase < 0.5f ? arm : light;
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
        }
    }
}
