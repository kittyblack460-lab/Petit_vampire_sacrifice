using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural textures, wing/sheen segmentation, rising crimson embers &amp; lunar dust,
    /// and ultra-light nocturnal mist ribbons for the animated "Vampire Ascension" title crest.
    /// Shared between runtime OnGUI and the headless LandingDemoRecorder.
    /// </summary>
    public sealed class LandingGothicTitleFx
    {
        public readonly struct EmberSpec
        {
            public readonly float SpawnX;
            public readonly float SpawnY;
            public readonly float RiseDist;
            public readonly float Duration;
            public readonly float Phase;
            public readonly float SwayAmp;
            public readonly float SwayFreq;
            public readonly float Size;
            public readonly bool IsEmber;
            public readonly bool InFront;

            public EmberSpec(
                float spawnX, float spawnY, float riseDist, float duration, float phase,
                float swayAmp, float swayFreq, float size, bool isEmber, bool inFront)
            {
                SpawnX = spawnX;
                SpawnY = spawnY;
                RiseDist = riseDist;
                Duration = duration;
                Phase = phase;
                SwayAmp = swayAmp;
                SwayFreq = swayFreq;
                Size = size;
                IsEmber = isEmber;
                InFront = inFront;
            }
        }

        public struct EmberFrameState
        {
            public float X;
            public float Y;
            public float Size;
            public float Alpha;
            public Color Color;
        }

        public struct MistRibbonState
        {
            public float X;
            public float Y;
            public float Width;
            public float Height;
            public Color Color;
            public bool InFront;
        }

        // 18 rising embers & pale lunar dust motes around the wrought-iron scrolls (10 behind, 8 in front)
        public static readonly EmberSpec[] Particles =
        {
            // Back layer (behind title crest)
            new EmberSpec( 84f, 192f, 118f, 4.4f, 0.12f,  9f, 1.9f, 2.5f, true,  false),
            new EmberSpec(132f, 204f, 134f, 5.1f, 1.45f, 11f, 1.5f, 2.0f, false, false),
            new EmberSpec(186f, 212f, 146f, 4.8f, 2.80f,  8f, 2.2f, 2.6f, true,  false),
            new EmberSpec(238f, 224f, 152f, 5.5f, 0.72f, 10f, 1.7f, 2.2f, true,  false),
            new EmberSpec(296f, 226f, 156f, 4.9f, 3.15f, 12f, 1.6f, 1.9f, false, false),
            new EmberSpec(354f, 216f, 142f, 4.3f, 1.95f,  9f, 2.1f, 2.7f, true,  false),
            new EmberSpec(412f, 206f, 136f, 5.3f, 3.85f, 11f, 1.4f, 2.1f, false, false),
            new EmberSpec(468f, 198f, 128f, 4.6f, 0.42f,  8f, 2.0f, 2.5f, true,  false),
            new EmberSpec(522f, 188f, 120f, 5.0f, 2.35f, 10f, 1.8f, 2.0f, false, false),
            new EmberSpec(562f, 174f, 112f, 4.2f, 3.60f,  7f, 2.3f, 2.4f, true,  false),

            // Front layer (gently drifting in front of the iron scrolls & crest edges)
            new EmberSpec(106f, 182f, 126f, 4.9f, 2.10f,  8f, 2.0f, 2.4f, true,  true),
            new EmberSpec(164f, 198f, 138f, 5.4f, 0.55f, 10f, 1.6f, 1.8f, false, true),
            new EmberSpec(226f, 218f, 148f, 4.5f, 3.40f,  9f, 2.2f, 2.6f, true,  true),
            new EmberSpec(316f, 228f, 154f, 5.2f, 1.25f, 11f, 1.7f, 2.5f, true,  true),
            new EmberSpec(388f, 208f, 138f, 4.7f, 2.65f,  8f, 2.1f, 1.9f, false, true),
            new EmberSpec(452f, 194f, 130f, 5.6f, 4.10f, 10f, 1.5f, 2.4f, true,  true),
            new EmberSpec(508f, 184f, 118f, 4.4f, 0.90f,  9f, 2.3f, 2.0f, false, true),
            new EmberSpec(548f, 168f, 108f, 5.0f, 3.05f,  7f, 1.9f, 2.3f, true,  true),
        };

        public const int MistCount = 3;

        // Segmented textures extracted once from readable landing_title_crest.png (540x226)
        private static bool _segmentedReady;
        private static bool _hasSplitWings;
        private static Texture2D _bodyTex;
        private static Texture2D _leftWingTex;
        private static Texture2D _rightWingTex;

        // Masked diagonal light sheen (half-res 270x113 for < 0.05ms dynamic sweep)
        private static int _sheenW;
        private static int _sheenH;
        private static byte[] _sheenMask; // 0 = empty, 1 = metallic frame/shield, 2 = crimson letters
        private static Color32[] _sheenPixels;
        private static Texture2D _sheenTex;
        private static int _prevDirtyMinX;
        private static int _prevDirtyMaxX = -1;
        private static float _lastSheenT = -999f;

        // Reusable soft procedural FX textures
        private static Texture2D _haloTex;
        private static Texture2D _eyeGlowTex;
        private static Texture2D _mistTex;
        private static Texture2D _sparkleTex;

        public static bool HasSplitWings { get { EnsureAssets(); return _hasSplitWings; } }
        public static Texture2D BodyTex { get { EnsureAssets(); return _bodyTex; } }
        public static Texture2D LeftWingTex { get { EnsureAssets(); return _leftWingTex; } }
        public static Texture2D RightWingTex { get { EnsureAssets(); return _rightWingTex; } }
        public static Texture2D HaloTex { get { EnsureAssets(); return _haloTex; } }
        public static Texture2D EyeGlowTex { get { EnsureAssets(); return _eyeGlowTex; } }
        public static Texture2D MistTex { get { EnsureAssets(); return _mistTex; } }
        public static Texture2D SparkleTex { get { EnsureAssets(); return _sparkleTex; } }

        public static void EnsureAssets()
        {
            if (_haloTex == null) _haloTex = BuildOvalGlowTex(96, 48, 1.85f);
            if (_eyeGlowTex == null) _eyeGlowTex = BuildOvalGlowTex(32, 32, 2.2f);
            if (_mistTex == null) _mistTex = BuildMistWispTex(128, 32);
            if (_sparkleTex == null) _sparkleTex = BuildPixelSparkleTex(15);

            if (_segmentedReady) return;
            Texture2D src = LandingArtCatalog.TitleCrest;
            if (src == null) return;

            _segmentedReady = true;
            _bodyTex = src;
            _hasSplitWings = false;

            if (!src.isReadable)
                return;

            BuildWingAndSheenLayers(src);
        }

        private static void BuildWingAndSheenLayers(Texture2D src)
        {
            int w = src.width;
            int h = src.height;
            Color32[] pixels = src.GetPixels32();
            if (pixels == null || pixels.Length != w * h) return;

            // 1. Connected-component flood-fill for left & right bat wings (top-down coords)
            bool[] leftMask = FloodFillWing(pixels, w, h, 210, 14, true);
            bool[] rightMask = FloodFillWing(pixels, w, h, 330, 14, false);

            int leftCount = 0;
            int rightCount = 0;
            for (int i = 0; i < leftMask.Length; i++)
            {
                if (leftMask[i]) leftCount++;
                if (rightMask[i]) rightCount++;
            }

            if (leftCount > 1200 && rightCount > 1200)
            {
                Color32[] bodyPx = new Color32[w * h];
                Color32[] leftPx = new Color32[w * h];
                Color32[] rightPx = new Color32[w * h];
                Color32 clear = new Color32(0, 0, 0, 0);

                for (int topY = 0; topY < h; topY++)
                {
                    int ty = h - 1 - topY;
                    int rowOff = ty * w;
                    int maskOff = topY * w;
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = pixels[rowOff + x];
                        bool isL = leftMask[maskOff + x];
                        bool isR = rightMask[maskOff + x];

                        // Small overlap bridge behind skull edges so rotating wings never open a seam
                        bool leftBridge = !isL && c.a >= 80 && x >= 246 && x <= 257 && topY >= 32 && topY <= 53;
                        bool rightBridge = !isR && c.a >= 80 && x >= 283 && x <= 294 && topY >= 32 && topY <= 53;

                        leftPx[rowOff + x] = (isL || leftBridge) ? c : clear;
                        rightPx[rowOff + x] = (isR || rightBridge) ? c : clear;
                        bodyPx[rowOff + x] = (isL || isR) ? clear : c;
                    }
                }

                _bodyTex = MakePointTex(w, h, bodyPx);
                _leftWingTex = MakePointTex(w, h, leftPx);
                _rightWingTex = MakePointTex(w, h, rightPx);
                _hasSplitWings = true;
            }

            // 2. Half-resolution exact pixel mask for the diagonal light sheen (letters + metallic frame)
            _sheenW = w / 2;
            _sheenH = h / 2;
            _sheenMask = new byte[_sheenW * _sheenH];
            _sheenPixels = new Color32[_sheenW * _sheenH];

            for (int my = 0; my < _sheenH; my++)
            {
                int topY0 = my * 2;
                int ty = _sheenH - 1 - my;
                for (int mx = 0; mx < _sheenW; mx++)
                {
                    int x0 = mx * 2;
                    byte kind = 0;
                    for (int dy = 0; dy < 2; dy++)
                    {
                        int sy = h - 1 - (topY0 + dy);
                        if (sy < 0 || sy >= h) continue;
                        for (int dx = 0; dx < 2; dx++)
                        {
                            int sx = x0 + dx;
                            if (sx >= w) continue;
                            Color32 c = pixels[sy * w + sx];
                            if (c.a < 140) continue;

                            // Red gothic lettering "Vampire Ascension"
                            if (sx >= 38 && sx <= 502 && topY0 >= 62 && topY0 <= 146 &&
                                c.r > 68 && c.r > c.g * 1.65f && c.r > c.b * 1.40f)
                            {
                                kind = 2;
                                break;
                            }

                            // Metallic silver-iron frame & bottom fleur-de-lis shield (exclude moving wings above topY=50)
                            if (kind == 0 && topY0 >= 50)
                            {
                                int lum = (c.r + c.g + c.b) / 3;
                                int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                                int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                                if (lum >= 64 && (maxC - minC) <= 28)
                                    kind = 1;
                            }
                        }
                        if (kind == 2) break;
                    }
                    _sheenMask[ty * _sheenW + mx] = kind;
                }
            }

            _sheenTex = new Texture2D(_sheenW, _sheenH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _sheenTex.SetPixels32(_sheenPixels);
            _sheenTex.Apply(false, false);
            _prevDirtyMinX = 0;
            _prevDirtyMaxX = -1;
            _lastSheenT = -999f;
        }

        private static bool[] FloodFillWing(Color32[] pixels, int w, int h, int seedX, int seedY, bool isLeft)
        {
            bool[] vis = new bool[w * h];
            if (seedX < 0 || seedX >= w || seedY < 0 || seedY >= h) return vis;

            var stack = new Stack<int>(2048);
            vis[seedY * w + seedX] = true;
            stack.Push(seedY * w + seedX);

            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                int cx = cur % w;
                int cy = cur / w;

                TryVisit(cx + 1, cy);
                TryVisit(cx - 1, cy);
                TryVisit(cx, cy + 1);
                TryVisit(cx, cy - 1);
            }

            return vis;

            void TryVisit(int nx, int ny)
            {
                if (ny < 0 || ny >= h || nx < 0 || nx >= w) return;
                if (isLeft)
                {
                    int maxX = ny < 38 ? 247 : 251;
                    int maxY = nx < 176 ? 43 : (nx < 200 ? 52 : 53);
                    if (nx < 145 || nx > maxX || ny > maxY) return;
                    if (ny >= 37 && nx >= 164 && nx <= 180) return; // keep left wrought-iron curl on body
                }
                else
                {
                    int minX = ny < 38 ? 293 : 289;
                    int maxY = nx > 362 ? 43 : (nx > 340 ? 52 : 53);
                    if (nx < minX || nx > 395 || ny > maxY) return;
                    if (ny >= 37 && nx >= 358 && nx <= 376) return; // keep right wrought-iron curl on body
                }

                int idx = ny * w + nx;
                if (vis[idx]) return;
                int ty = h - 1 - ny;
                if (pixels[ty * w + nx].a < 80) return;

                vis[idx] = true;
                stack.Push(idx);
            }
        }

        /// <summary>
        /// Updates and returns the exact alpha-masked diagonal light sheen texture for normalized sweep progress t in [0..1].
        /// Returns null when the sweep is inactive.
        /// </summary>
        public static Texture2D GetUpdatedSheenTexture(float sheenProgress)
        {
            EnsureAssets();
            if (_sheenTex == null || _sheenMask == null || sheenProgress <= 0f || sheenProgress >= 1f)
                return null;

            if (Mathf.Abs(sheenProgress - _lastSheenT) < 0.002f)
                return _sheenTex;
            _lastSheenT = sheenProgress;

            int w = _sheenW;
            int h = _sheenH;
            Color32 clear = new Color32(0, 0, 0, 0);

            // Clear only previously written columns
            if (_prevDirtyMaxX >= _prevDirtyMinX)
            {
                int c0 = Mathf.Clamp(_prevDirtyMinX, 0, w - 1);
                int c1 = Mathf.Clamp(_prevDirtyMaxX, 0, w - 1);
                for (int ty = 0; ty < h; ty++)
                {
                    int row = ty * w;
                    for (int x = c0; x <= c1; x++)
                        _sheenPixels[row + x] = clear;
                }
            }

            // Smooth ease-in-out sweep across x in [-42 .. w + 42] with crisp gothic diagonal slant
            float ease = sheenProgress * sheenProgress * (3f - 2f * sheenProgress);
            float centerX = Mathf.Lerp(-34f, w + 34f, ease);
            const float slope = 0.42f;
            const float halfWidth = 22f;

            // Fade smoothly at the far start & end of the sweep
            float env = Mathf.Sin(sheenProgress * Mathf.PI);
            float envBoost = Mathf.Clamp01(env * 1.45f);

            int minX = Mathf.Clamp(Mathf.FloorToInt(centerX - halfWidth - h * slope * 0.5f) - 1, 0, w - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(centerX + halfWidth + h * slope * 0.5f) + 1, 0, w - 1);

            for (int ty = 0; ty < h; ty++)
            {
                int topY = h - 1 - ty;
                float slantCenter = centerX + (topY - h * 0.45f) * slope;
                int row = ty * w;

                for (int x = minX; x <= maxX; x++)
                {
                    byte kind = _sheenMask[row + x];
                    if (kind == 0) continue;

                    float dist = Mathf.Abs(x - slantCenter);
                    if (dist >= halfWidth) continue;

                    float u = 1f - dist / halfWidth;
                    float core = u * u * u;
                    float broad = u * u;

                    if (kind == 2)
                    {
                        // Crimson lettering: luminous ruby trail + bright moonlight-rose glint line
                        float alpha = Mathf.Clamp01((broad * 0.52f + core * 0.46f) * envBoost);
                        byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(235f, 255f, core)), 0, 255);
                        byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(54f, 232f, core)), 0, 255);
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(84f, 240f, core)), 0, 255);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 235f), 0, 255);
                        _sheenPixels[row + x] = new Color32(r, g, b, a);
                    }
                    else
                    {
                        // Wrought-iron frame & fleur-de-lis: cool moonlight silver sheen
                        float alpha = Mathf.Clamp01((broad * 0.34f + core * 0.44f) * envBoost);
                        byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(190f, 248f, core)), 0, 255);
                        byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(202f, 250f, core)), 0, 255);
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(226f, 255f, core)), 0, 255);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 205f), 0, 255);
                        _sheenPixels[row + x] = new Color32(r, g, b, a);
                    }
                }
            }

            _prevDirtyMinX = minX;
            _prevDirtyMaxX = maxX;
            _sheenTex.SetPixels32(_sheenPixels);
            _sheenTex.Apply(false, false);
            return _sheenTex;
        }

        public static EmberFrameState EvaluateParticle(int index, float time)
        {
            EmberSpec p = Particles[index];
            float u = Mathf.Repeat((time + p.Phase) / p.Duration, 1f);

            // Smooth fade-in and fade-out envelope
            float fadeIn = Mathf.Clamp01(u / 0.18f);
            float fadeOut = Mathf.Clamp01((1f - u) / 0.30f);
            float twinkle = 0.68f + 0.32f * Mathf.Sin(time * (3.6f + (index % 4) * 0.9f) + index * 1.7f);
            float alpha = fadeIn * fadeOut * twinkle * (p.InFront ? 0.78f : 0.62f);

            float sway = Mathf.Sin(u * Mathf.PI * 2f * p.SwayFreq + p.Phase * 2.1f) * p.SwayAmp * (0.4f + 0.6f * u);
            float x = p.SpawnX + sway;
            float y = p.SpawnY - p.RiseDist * (u * 0.85f + u * u * 0.15f);

            Color col;
            if (p.IsEmber)
            {
                // Crimson-gold ember warming slightly as it rises
                Color hot = new Color(1.0f, 0.62f, 0.34f, 1f);
                Color crimson = new Color(0.95f, 0.16f, 0.28f, 1f);
                col = Color.Lerp(crimson, hot, 0.25f + 0.55f * (0.5f + 0.5f * Mathf.Sin(time * 4.5f + index)));
            }
            else
            {
                // Pale silvery-rose lunar dust mote
                col = new Color(0.96f, 0.86f, 0.92f, 1f);
            }
            col.a = alpha;

            return new EmberFrameState
            {
                X = x,
                Y = y,
                Size = p.Size * (1.0f - 0.28f * u),
                Alpha = alpha,
                Color = col
            };
        }

        public static MistRibbonState EvaluateMist(int index, float time)
        {
            // Very light nocturnal mist ribbons drifting gently behind & grazing the crest
            switch (index)
            {
                case 0:
                {
                    float x = 18f + Mathf.Repeat(time * 10.5f + 40f, 520f) - 90f;
                    float y = 78f + Mathf.Sin(time * 0.65f) * 5f;
                    float a = 0.11f + 0.03f * Mathf.Sin(time * 0.9f);
                    return new MistRibbonState
                    {
                        X = x, Y = y, Width = 290f, Height = 64f,
                        Color = new Color(0.32f, 0.07f, 0.18f, a),
                        InFront = false
                    };
                }
                case 1:
                {
                    float x = 490f - Mathf.Repeat(time * 8.0f + 160f, 520f);
                    float y = 128f + Mathf.Cos(time * 0.55f + 1.2f) * 6f;
                    float a = 0.10f + 0.03f * Mathf.Sin(time * 0.8f + 2.1f);
                    return new MistRibbonState
                    {
                        X = x, Y = y, Width = 310f, Height = 68f,
                        Color = new Color(0.24f, 0.06f, 0.16f, a),
                        InFront = false
                    };
                }
                default:
                {
                    // Ultra-delicate foreground mist grazing lower wrought-iron edge (never obscures text)
                    float cycle = Mathf.Repeat(time * 0.065f + 0.35f, 1f);
                    float edgeFade = Mathf.Sin(cycle * Mathf.PI);
                    float x = Mathf.Lerp(26f, 360f, cycle);
                    float y = 162f + Mathf.Sin(time * 0.72f + 0.5f) * 4f;
                    return new MistRibbonState
                    {
                        X = x, Y = y, Width = 240f, Height = 46f,
                        Color = new Color(0.46f, 0.12f, 0.24f, 0.075f * edgeFade),
                        InFront = true
                    };
                }
            }
        }

        private static Texture2D MakePointTex(int w, int h, Color32[] px)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildOvalGlowTex(int w, int h, float power)
        {
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(w, h);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float hx = w * 0.5f;
            float hy = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f - hy) / hy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - hx) / hx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = dist < 1f ? Mathf.Pow(1f - dist, power) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildMistWispTex(int w, int h)
        {
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(w, h);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float dy = (v - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float dx = (u - 0.5f) * 2f;

                    // Soft horizontal cloud envelope + gentle multi-lobe organic wispiness
                    float radial = Mathf.Clamp01(1f - dx * dx * 0.92f - dy * dy * 1.15f);
                    float wave = 0.65f
                        + 0.22f * Mathf.Sin(u * Mathf.PI * 3.0f + v * 2.2f)
                        + 0.13f * Mathf.Cos(u * Mathf.PI * 5.0f - v * 3.6f);
                    float a = Mathf.Clamp01(Mathf.Pow(radial, 1.65f) * wave);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildPixelSparkleTex(int size)
        {
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(size, size);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            int c = size / 2;
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int ax = Mathf.Abs(x - c);
                    int ay = Mathf.Abs(y - c);
                    float a = 0f;
                    if (ax == 0 && ay == 0) a = 1.0f;
                    else if (ax == 0 || ay == 0)
                    {
                        int d = Mathf.Max(ax, ay);
                        a = Mathf.Clamp01(1f - d / (c + 0.8f));
                    }
                    else if (ax == 1 && ay == 1) a = 0.55f;
                    else if (ax == 2 && ay == 2) a = 0.22f;

                    tex.SetPixel(x, y, a > 0.01f ? new Color(1f, 1f, 1f, a) : clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
