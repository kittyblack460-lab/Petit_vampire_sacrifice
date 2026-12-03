using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Animated 8-frame Ruby Crystal Eternal Rose texture &amp; sprite provider.
    /// Uses Time.unscaledTime so HUD and Grimoire animations stay fluid during x0.10 menu slow-motion.
    /// </summary>
    internal static class EternalRoseAnimService
    {
        internal const int FrameCount = 8;
        internal const float DefaultFps = 5.5f;

        private static Texture2D[] _frames;
        private static bool _framesLoaded;

        private static void EnsureFramesLoaded()
        {
            if (_framesLoaded) return;
            _framesLoaded = true;

            _frames = new Texture2D[FrameCount];
            Texture2D fallback = PixelArtCache.LoadArtTex("UI/icon_prestige");
            for (int i = 0; i < FrameCount; i++)
            {
                Texture2D f = PixelArtCache.LoadArtTex("UI/icon_prestige_f" + i);
                _frames[i] = f != null ? f : fallback;
            }
        }

        internal static int GetFrameIndex(float speedFps = DefaultFps, float phaseOffset = 0f)
        {
            float fps = speedFps > 0.01f ? speedFps : DefaultFps;
            float t = Time.unscaledTime * fps + phaseOffset * FrameCount;
            int idx = Mathf.FloorToInt(t) % FrameCount;
            return idx < 0 ? idx + FrameCount : idx;
        }

        internal static Texture2D GetAnimatedTexture(float speedFps = DefaultFps, float phaseOffset = 0f)
        {
            EnsureFramesLoaded();
            int idx = GetFrameIndex(speedFps, phaseOffset);
            return _frames != null && idx < _frames.Length ? _frames[idx] : null;
        }

        internal static Sprite GetAnimatedSprite(float speedFps = DefaultFps, float ppu = 52f, float phaseOffset = 0f)
        {
            int idx = GetFrameIndex(speedFps, phaseOffset);
            Sprite sp = PixelArtCache.LoadArtSprite("UI/icon_prestige_f" + idx, ppu, new Vector2(0.5f, 0.5f));
            if (sp != null) return sp;
            return PixelArtCache.LoadArtSprite("UI/icon_prestige", ppu, new Vector2(0.5f, 0.5f));
        }
    }
}
