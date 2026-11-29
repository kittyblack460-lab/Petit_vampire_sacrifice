using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Living gothic sky and subtle foreground atmospheric effects in 1024x550 reference space:
    /// flapping bat flocks, soft pulsing full-moon halo, twinkling midnight stars,
    /// and subtle breathing eye glints on the gargoyles and gothic skulls.
    /// </summary>
    internal sealed class LandingAmbientFx
    {
        private struct SkyBat
        {
            public float X;
            public float BaseY;
            public float SpeedX;
            public float SwoopAmp;
            public float SwoopFreq;
            public float SwoopPhase;
            public float Scale;
            public float FlapFps;
            public float FlapPhase;
            public float DepthAlpha;
        }

        private struct SkyStar
        {
            public float X;
            public float Y;
            public float Size;
            public float Freq;
            public float Phase;
            public float BaseAlpha;
        }

        private const float BatWrapMinX = -40f;
        private const float BatWrapMaxX = 660f;
        private const float MoonCenterX = 498f;
        private const float MoonCenterY = 114f;

        private readonly SkyBat[] _bats = new SkyBat[14];
        private readonly SkyStar[] _stars = new SkyStar[26];
        private Texture2D _moonGlowTex;
        private float _time;
        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _time = 0f;

            // Flock 1 (5 bats): left spire cluster matching reference image (x=95..150, y=170..225)
            _bats[0] = MakeBat(104f, 184f,  24f, 5.5f, 1.8f, 0.2f, 0.92f, 10.5f, 0.0f, 0.95f);
            _bats[1] = MakeBat(124f, 174f,  21f, 4.5f, 2.1f, 1.4f, 0.72f, 11.8f, 1.1f, 0.86f);
            _bats[2] = MakeBat(142f, 198f,  26f, 6.0f, 1.6f, 2.5f, 0.84f,  9.8f, 2.0f, 0.92f);
            _bats[3] = MakeBat( 96f, 212f,  19f, 4.0f, 2.3f, 3.8f, 0.62f, 12.2f, 0.6f, 0.78f);
            _bats[4] = MakeBat(148f, 222f,  22f, 5.0f, 1.9f, 5.1f, 0.54f, 11.2f, 1.7f, 0.74f);

            // Flock 2 (6 bats): central-right moonlit cluster (x=390..465, y=210..275)
            _bats[5]  = MakeBat(398f, 224f,  27f, 6.2f, 1.7f, 0.9f, 1.02f,  9.4f, 0.3f, 0.96f);
            _bats[6]  = MakeBat(422f, 212f,  24f, 5.0f, 2.0f, 2.2f, 0.86f, 10.6f, 1.5f, 0.92f);
            _bats[7]  = MakeBat(446f, 232f,  29f, 6.8f, 1.5f, 3.4f, 0.96f,  9.0f, 2.4f, 0.95f);
            _bats[8]  = MakeBat(412f, 248f, -18f, 4.8f, 2.2f, 4.7f, 0.68f, 11.6f, 0.8f, 0.82f);
            _bats[9]  = MakeBat(462f, 258f,  23f, 5.2f, 1.8f, 1.1f, 0.76f, 10.2f, 1.9f, 0.88f);
            _bats[10] = MakeBat(392f, 268f,  20f, 4.2f, 2.4f, 5.5f, 0.56f, 12.6f, 2.7f, 0.76f);

            // Flock 3 (3 distant high bats): drifting silhouettes near upper clouds/spires
            _bats[11] = MakeBat(248f, 152f,  15f, 3.6f, 1.5f, 0.7f, 0.50f, 11.4f, 0.5f, 0.66f);
            _bats[12] = MakeBat(332f, 166f, -14f, 3.8f, 1.9f, 2.9f, 0.46f, 12.4f, 1.4f, 0.62f);
            _bats[13] = MakeBat(544f, 178f, -17f, 4.4f, 1.7f, 4.1f, 0.58f, 10.8f, 2.2f, 0.72f);

            // Deterministic midnight starfield in dark upper sky (avoiding moon center)
            int placed = 0;
            for (int seed = 0; seed < 80 && placed < _stars.Length; seed++)
            {
                float sx = 32f + Mathf.Repeat(seed * 137.5f + 23f, 580f);
                float sy = 26f + Mathf.Repeat(seed * 53.7f + 11f, 132f);
                float dx = sx - MoonCenterX;
                float dy = sy - MoonCenterY;
                if (dx * dx + dy * dy < 68f * 68f) continue;

                _stars[placed++] = new SkyStar
                {
                    X = sx,
                    Y = sy,
                    Size = (placed % 5 == 0) ? 2.2f : 1.4f,
                    Freq = 1.2f + (placed % 6) * 0.35f,
                    Phase = placed * 0.93f,
                    BaseAlpha = 0.22f + (placed % 4) * 0.11f
                };
            }
        }

        public void Update(float dt)
        {
            if (!_initialized) Initialize();
            float step = Mathf.Min(0.06f, Mathf.Max(0f, dt));
            _time += step;

            float span = BatWrapMaxX - BatWrapMinX;
            for (int i = 0; i < _bats.Length; i++)
            {
                SkyBat b = _bats[i];
                b.X += b.SpeedX * step;
                if (b.X > BatWrapMaxX) b.X -= span;
                else if (b.X < BatWrapMinX) b.X += span;
                _bats[i] = b;
            }
        }

        public void DrawSky(Rect stage, Texture2D whiteTex)
        {
            if (!_initialized) Initialize();
            if (_moonGlowTex == null) _moonGlowTex = BuildMoonGlowTexture();

            Color prev = GUI.color;

            // 1. Subtle pulsing moonlight aura centered on the full moon (498, 114)
            if (_moonGlowTex != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 1.15f);
                float glowDiam = 196f + pulse * 16f;
                Rect moonR = LandingArtCatalog.RefToGui(
                    stage,
                    MoonCenterX - glowDiam * 0.5f,
                    MoonCenterY - glowDiam * 0.5f,
                    glowDiam,
                    glowDiam);
                GUI.color = new Color(0.72f, 0.14f, 0.20f, 0.12f + 0.06f * pulse);
                GUI.DrawTexture(moonR, _moonGlowTex, ScaleMode.StretchToFill);
            }

            // 2. Subtle twinkling scarlet-night stars in upper dark sky
            if (whiteTex != null)
            {
                for (int i = 0; i < _stars.Length; i++)
                {
                    SkyStar s = _stars[i];
                    float tw = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_time * s.Freq + s.Phase));
                    GUI.color = new Color(1.0f, 0.86f, 0.88f, s.BaseAlpha * tw);
                    Rect sr = LandingArtCatalog.RefToGui(stage, s.X, s.Y, s.Size, s.Size);
                    GUI.DrawTexture(sr, whiteTex);
                }
            }

            // 3. Flapping gothic bats gliding across the scarlet sky & spires
            for (int i = 0; i < _bats.Length; i++)
            {
                SkyBat b = _bats[i];
                int frame = Mathf.FloorToInt(_time * b.FlapFps + b.FlapPhase) % LandingArtCatalog.BatFrameCount;
                Texture2D batTex = LandingArtCatalog.GetBatFrame(frame);
                if (batTex == null) continue;

                float swoopY = b.BaseY + Mathf.Sin(_time * b.SwoopFreq + b.SwoopPhase) * b.SwoopAmp;
                float bw = LandingArtCatalog.BatW * b.Scale;
                float bh = LandingArtCatalog.BatH * b.Scale;
                Rect br = LandingArtCatalog.RefToGui(stage, b.X - bw * 0.5f, swoopY - bh * 0.5f, bw, bh);

                // Subtle distance tint so smaller far bats sit naturally in the scarlet haze
                float tint = Mathf.Lerp(0.84f, 1f, b.DepthAlpha);
                GUI.color = new Color(1f, tint * 0.90f, tint * 0.92f, b.DepthAlpha);
                if (b.SpeedX < 0f)
                    GUI.DrawTextureWithTexCoords(br, batTex, new Rect(1f, 0f, -1f, 1f));
                else
                    GUI.DrawTexture(br, batTex, ScaleMode.StretchToFill);
            }

            GUI.color = prev;
        }

        public void DrawForegroundGlints(Rect stage, Texture2D whiteTex)
        {
            if (!_initialized) Initialize();
            if (whiteTex == null) return;

            Color prev = GUI.color;

            // Left stone pillar gargoyle twin eyes (around x=248, y=292)
            float g1 = 0.14f + 0.28f * (0.5f + 0.5f * Mathf.Sin(_time * 1.45f));
            DrawEyePinprick(stage, whiteTex, 246f, 291f, 2.2f, new Color(0.82f, 0.22f, 0.42f, g1));
            DrawEyePinprick(stage, whiteTex, 251f, 291f, 2.2f, new Color(0.82f, 0.22f, 0.42f, g1));

            // Right stone pillar gargoyle twin eyes (around x=564, y=292)
            float g2 = 0.14f + 0.28f * (0.5f + 0.5f * Mathf.Sin(_time * 1.45f + 1.9f));
            DrawEyePinprick(stage, whiteTex, 561f, 291f, 2.2f, new Color(0.82f, 0.22f, 0.42f, g2));
            DrawEyePinprick(stage, whiteTex, 566f, 291f, 2.2f, new Color(0.82f, 0.22f, 0.42f, g2));

            // Coffin top winged-skull eyes (subtle violet-crimson breath)
            float sk = 0.12f + 0.26f * (0.5f + 0.5f * Mathf.Sin(_time * 1.25f + 0.8f));
            DrawEyePinprick(stage, whiteTex, 796.5f, 45.5f, 2.2f, new Color(0.95f, 0.18f, 0.30f, sk));
            DrawEyePinprick(stage, whiteTex, 805.5f, 45.5f, 2.2f, new Color(0.95f, 0.18f, 0.30f, sk));

            // Top border center winged-skull eyes (subtle scarlet glint)
            float topSk = 0.12f + 0.22f * (0.5f + 0.5f * Mathf.Sin(_time * 1.1f + 2.6f));
            DrawEyePinprick(stage, whiteTex, 508f, 15.5f, 2.0f, new Color(0.96f, 0.22f, 0.32f, topSk));
            DrawEyePinprick(stage, whiteTex, 515.5f, 15.5f, 2.0f, new Color(0.96f, 0.22f, 0.32f, topSk));

            GUI.color = prev;
        }

        private static void DrawEyePinprick(Rect stage, Texture2D whiteTex, float rx, float ry, float size, Color col)
        {
            // Soft tiny halo
            GUI.color = new Color(col.r, col.g, col.b, col.a * 0.40f);
            GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, rx - size * 1.1f, ry - size * 1.1f, size * 2.2f, size * 2.2f), whiteTex);
            // Crisp pinprick core
            GUI.color = col;
            GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, rx - size * 0.5f, ry - size * 0.5f, size, size), whiteTex);
        }

        private static SkyBat MakeBat(
            float x, float baseY, float speedX, float swoopAmp, float swoopFreq,
            float swoopPhase, float scale, float flapFps, float flapPhase, float depthAlpha)
        {
            return new SkyBat
            {
                X = x,
                BaseY = baseY,
                SpeedX = speedX,
                SwoopAmp = swoopAmp,
                SwoopFreq = swoopFreq,
                SwoopPhase = swoopPhase,
                Scale = scale,
                FlapFps = flapFps,
                FlapPhase = flapPhase,
                DepthAlpha = depthAlpha
            };
        }

        private static Texture2D BuildMoonGlowTexture()
        {
            const int size = 64;
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(size, size);
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = dist < 1f ? Mathf.Pow(1f - dist, 2.2f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
