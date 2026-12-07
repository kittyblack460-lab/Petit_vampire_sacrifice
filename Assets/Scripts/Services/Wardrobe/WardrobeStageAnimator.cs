using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Living gothic atmosphere controller for the Castle Wardrobe chamber.
    /// Drives:
    /// - Layered gothic window sky with twinkling stars, drifting night clouds, and silhouette bats
    ///   flying outside across the moon behind the wrought-iron mullions;
    /// - Castle bats swooping IN and OUT through the arched window across the torchlit room;
    /// - Dual asynchronous 6-frame animated wall torches with smooth radial flickering firelight,
    ///   wall/floor warm illumination washes, and rising glowing embers;
    /// - Volumetric feathered moonlight shafts, floating dust motes, swaying banners,
    ///   and golden-crimson sparkle bursts when changing outfits/accessories/hair.
    /// Runs strictly on unscaled time so all animations stay smooth at 60 FPS in menu slow-motion.
    /// </summary>
    internal sealed class WardrobeStageAnimator
    {
        private struct WindowStar
        {
            public float U;       // 0..1 inside window rect
            public float VGui;    // 0..1 from top of window rect
            public float Size;
            public float Freq;
            public float Phase;
            public float BaseAlpha;
        }

        private struct WindowCloud
        {
            public float U;
            public float VGui;
            public float SpeedU;
            public float WidthNorm;
            public float HeightNorm;
            public float Alpha;
        }

        private struct OutsideWindowBat
        {
            public float U;
            public float BaseVGui;
            public float SpeedU;
            public float SwoopAmp;
            public float SwoopFreq;
            public float SwoopPhase;
            public float Scale;
            public float FlapFps;
            public float FlapPhase;
        }

        private struct WindowCrossingBat
        {
            public float Progress;    // 0..1 cyclic flight path
            public float CycleSpeed;
            public float SideSign;    // -1 = swoops left, +1 = swoops right
            public float ArcLift;
            public float BaseScale;
            public float FlapFps;
            public float FlapPhase;
            public bool EntersFromWindow;
        }

        private struct TorchEmber
        {
            public int TorchSide;     // 0 = left, 1 = right
            public float Age;
            public float Life;
            public float OffsetX;
            public float DriftX;
            public float RiseSpeed;
            public float WobbleFreq;
            public float WobblePhase;
            public float Size;
        }

        private struct DustMote
        {
            public float Nx;
            public float Ny;
            public float Vx;
            public float Vy;
            public float Phase;
            public float Size;
            public bool WarmTint;
        }

        private struct EquipSpark
        {
            public float ActiveTime;
            public float Life;
            public float StartX;
            public float StartY;
            public float Vx;
            public float Vy;
            public float Size;
            public bool GoldTint;
        }

        private readonly WindowStar[] _stars = new WindowStar[11];
        private readonly WindowCloud[] _clouds = new WindowCloud[3];
        private readonly OutsideWindowBat[] _outsideBats = new OutsideWindowBat[5];
        private readonly WindowCrossingBat[] _crossingBats = new WindowCrossingBat[4];
        private readonly TorchEmber[] _embers = new TorchEmber[22];
        private readonly DustMote[] _motes = new DustMote[18];
        private readonly EquipSpark[] _equipSparks = new EquipSpark[18];

        private bool _initialized;
        private float _time;
        private float _leftFlicker = 1f;
        private float _rightFlicker = 1f;
        private float _moonCloudDim = 1f;

        public float LeftTorchFlicker => _leftFlicker;
        public float RightTorchFlicker => _rightFlicker;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _time = 0f;

            // 1. Twinkling night stars inside the gothic lancet glass (avoiding moon at u~0.59, vGui~0.30)
            float[,] starCoords =
            {
                { 0.27f, 0.19f }, { 0.38f, 0.14f }, { 0.48f, 0.11f },
                { 0.30f, 0.34f }, { 0.72f, 0.23f }, { 0.26f, 0.49f },
                { 0.42f, 0.44f }, { 0.73f, 0.43f }, { 0.33f, 0.62f },
                { 0.65f, 0.59f }, { 0.46f, 0.26f }
            };
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i] = new WindowStar
                {
                    U = starCoords[i, 0],
                    VGui = starCoords[i, 1],
                    Size = (i % 3 == 0) ? 2.6f : 1.8f,
                    Freq = 1.6f + (i % 5) * 0.55f,
                    Phase = i * 1.17f,
                    BaseAlpha = 0.45f + (i % 4) * 0.14f
                };
            }

            // 2. Drifting nocturnal clouds passing gently behind the window mullions
            _clouds[0] = new WindowCloud { U = 0.22f, VGui = 0.29f, SpeedU = 0.036f, WidthNorm = 0.56f, HeightNorm = 0.14f, Alpha = 0.26f };
            _clouds[1] = new WindowCloud { U = 0.74f, VGui = 0.47f, SpeedU = 0.024f, WidthNorm = 0.62f, HeightNorm = 0.16f, Alpha = 0.20f };
            _clouds[2] = new WindowCloud { U = 0.48f, VGui = 0.64f, SpeedU = 0.018f, WidthNorm = 0.52f, HeightNorm = 0.13f, Alpha = 0.18f };

            // 3. Silhouette bats flying OUTSIDE the window across the glowing moon
            _outsideBats[0] = new OutsideWindowBat { U = 0.15f, BaseVGui = 0.31f, SpeedU =  0.26f, SwoopAmp = 0.035f, SwoopFreq = 3.2f, SwoopPhase = 0.0f, Scale = 0.85f, FlapFps = 12.5f, FlapPhase = 0.2f };
            _outsideBats[1] = new OutsideWindowBat { U = 0.72f, BaseVGui = 0.24f, SpeedU =  0.22f, SwoopAmp = 0.028f, SwoopFreq = 2.8f, SwoopPhase = 1.4f, Scale = 0.68f, FlapFps = 13.8f, FlapPhase = 1.1f };
            _outsideBats[2] = new OutsideWindowBat { U = 0.88f, BaseVGui = 0.44f, SpeedU = -0.29f, SwoopAmp = 0.042f, SwoopFreq = 3.6f, SwoopPhase = 2.6f, Scale = 0.94f, FlapFps = 11.4f, FlapPhase = 2.3f };
            _outsideBats[3] = new OutsideWindowBat { U = 0.40f, BaseVGui = 0.56f, SpeedU =  0.19f, SwoopAmp = 0.030f, SwoopFreq = 2.5f, SwoopPhase = 4.1f, Scale = 0.62f, FlapFps = 14.2f, FlapPhase = 0.8f };
            _outsideBats[4] = new OutsideWindowBat { U = 0.04f, BaseVGui = 0.36f, SpeedU = -0.21f, SwoopAmp = 0.032f, SwoopFreq = 3.1f, SwoopPhase = 5.2f, Scale = 0.76f, FlapFps = 12.0f, FlapPhase = 3.0f };

            // 4. Castle bats swooping IN / OUT through the arched window into the torchlit room
            _crossingBats[0] = new WindowCrossingBat { Progress = 0.08f, CycleSpeed = 0.155f, SideSign = -1f, ArcLift = 1.0f,  BaseScale = 1.08f, FlapFps = 11.2f, FlapPhase = 0.0f, EntersFromWindow = true };
            _crossingBats[1] = new WindowCrossingBat { Progress = 0.36f, CycleSpeed = 0.135f, SideSign =  1f, ArcLift = 0.85f, BaseScale = 0.96f, FlapFps = 12.4f, FlapPhase = 1.3f, EntersFromWindow = true };
            _crossingBats[2] = new WindowCrossingBat { Progress = 0.64f, CycleSpeed = 0.170f, SideSign = -1f, ArcLift = 0.68f, BaseScale = 0.88f, FlapFps = 13.0f, FlapPhase = 2.5f, EntersFromWindow = false };
            _crossingBats[3] = new WindowCrossingBat { Progress = 0.88f, CycleSpeed = 0.145f, SideSign =  1f, ArcLift = 1.12f, BaseScale = 1.02f, FlapFps = 10.6f, FlapPhase = 3.4f, EntersFromWindow = false };

            // 5. Rising glowing embers from left & right torches
            for (int i = 0; i < _embers.Length; i++)
            {
                _embers[i] = CreateEmber(i % 2, i, randomInitialAge: true);
            }

            // 6. Floating moonlit & firelit dust motes
            for (int i = 0; i < _motes.Length; i++)
            {
                float s1 = Hash01(i * 17 + 3);
                float s2 = Hash01(i * 31 + 11);
                float s3 = Hash01(i * 47 + 7);
                _motes[i] = new DustMote
                {
                    Nx = 0.10f + s1 * 0.80f,
                    Ny = 0.12f + s2 * 0.68f,
                    Vx = (s3 - 0.5f) * 0.022f,
                    Vy = -(0.010f + Hash01(i * 59 + 5) * 0.016f),
                    Phase = i * 0.83f,
                    Size = 1.8f + (i % 3) * 0.85f,
                    WarmTint = (i % 3 == 0)
                };
            }
        }

        public void TriggerEquipBurst()
        {
            if (!_initialized) Initialize();
            for (int i = 0; i < _equipSparks.Length; i++)
            {
                float ang = (i / (float)_equipSparks.Length) * Mathf.PI * 2f + Hash01(i * 19 + Mathf.FloorToInt(_time * 10f)) * 0.35f;
                float spd = 32f + Hash01(i * 29 + 7) * 58f;
                _equipSparks[i] = new EquipSpark
                {
                    ActiveTime = 0.001f,
                    Life = 0.55f + Hash01(i * 41 + 3) * 0.45f,
                    StartX = Mathf.Cos(ang) * (10f + (i % 4) * 6f),
                    StartY = -36f + Mathf.Sin(ang) * 26f,
                    Vx = Mathf.Cos(ang) * spd * 0.72f,
                    Vy = Mathf.Sin(ang) * spd * 0.48f - 46f,
                    Size = 2.4f + (i % 3) * 1.1f,
                    GoldTint = (i % 2 == 0)
                };
            }
        }

        public void Update(float unscaledDt)
        {
            if (!_initialized) Initialize();
            float dt = Mathf.Min(0.06f, Mathf.Max(0f, unscaledDt));
            _time += dt;

            // Independent organic torch flicker
            _leftFlicker = EvalFireFlicker(_time, 0.0f);
            _rightFlicker = EvalFireFlicker(_time * 1.07f, 2.37f);

            // Drifting window clouds + live moon occlusion
            float maxCloudCover = 0f;
            for (int i = 0; i < _clouds.Length; i++)
            {
                WindowCloud c = _clouds[i];
                c.U += c.SpeedU * dt;
                if (c.U > 1.38f) c.U -= 1.76f;
                _clouds[i] = c;

                float dx = Mathf.Abs(c.U - 0.59f);
                float dy = Mathf.Abs(c.VGui - 0.30f);
                if (dx < 0.28f && dy < 0.14f)
                {
                    float cover = (1f - dx / 0.28f) * (1f - dy / 0.14f) * c.Alpha;
                    if (cover > maxCloudCover) maxCloudCover = cover;
                }
            }
            _moonCloudDim = Mathf.Clamp(1f - maxCloudCover * 0.75f, 0.72f, 1f);

            // Outside bats flying across the night sky behind the window mullions
            for (int i = 0; i < _outsideBats.Length; i++)
            {
                OutsideWindowBat b = _outsideBats[i];
                b.U += b.SpeedU * dt;
                if (b.SpeedU > 0f && b.U > 1.35f) b.U = -0.35f;
                else if (b.SpeedU < 0f && b.U < -0.35f) b.U = 1.35f;
                _outsideBats[i] = b;
            }

            // Window-crossing chamber bats
            for (int i = 0; i < _crossingBats.Length; i++)
            {
                WindowCrossingBat cb = _crossingBats[i];
                cb.Progress += cb.CycleSpeed * dt;
                if (cb.Progress >= 1f)
                {
                    cb.Progress -= 1f;
                    cb.SideSign = -cb.SideSign;
                }
                _crossingBats[i] = cb;
            }

            // Rising torch embers
            for (int i = 0; i < _embers.Length; i++)
            {
                TorchEmber e = _embers[i];
                e.Age += dt;
                if (e.Age >= e.Life)
                    e = CreateEmber(e.TorchSide, i + Mathf.FloorToInt(_time * 13f), randomInitialAge: false);
                _embers[i] = e;
            }

            // Floating dust motes
            for (int i = 0; i < _motes.Length; i++)
            {
                DustMote m = _motes[i];
                m.Nx += (m.Vx + Mathf.Sin(_time * 0.9f + m.Phase) * 0.008f) * dt;
                m.Ny += m.Vy * dt;
                if (m.Ny < 0.08f) { m.Ny = 0.78f; m.Nx = 0.14f + Hash01(i * 23 + Mathf.FloorToInt(_time * 7f)) * 0.72f; }
                if (m.Nx < 0.06f) m.Nx = 0.94f;
                else if (m.Nx > 0.94f) m.Nx = 0.06f;
                _motes[i] = m;
            }

            // Equip celebration sparkles
            for (int i = 0; i < _equipSparks.Length; i++)
            {
                if (_equipSparks[i].ActiveTime <= 0f) continue;
                _equipSparks[i].ActiveTime += dt;
                if (_equipSparks[i].ActiveTime >= _equipSparks[i].Life)
                    _equipSparks[i].ActiveTime = 0f;
            }
        }

        /// <summary>
        /// Draws warm radial firelight cast onto the brick walls & stone floor behind the props.
        /// </summary>
        public void DrawWallAndFloorFirelight(
            float stageW, float stageH, float floorY,
            Vector2 leftFlamePos, Vector2 rightFlamePos)
        {
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();
            if (radial == null) return;
            Color prev = GUI.color;

            // Broad warm firelight wash on stone brick wall around both sconces
            float lRad = 158f * (0.90f + 0.14f * _leftFlicker);
            float rRad = 158f * (0.90f + 0.14f * _rightFlicker);
            float lJitterX = Mathf.Sin(_time * 13.5f) * 2.5f;
            float rJitterX = Mathf.Cos(_time * 12.1f + 1.4f) * 2.5f;

            GUI.color = new Color(1f, 0.44f, 0.08f, 0.22f * _leftFlicker);
            GUI.DrawTexture(new Rect(leftFlamePos.x + lJitterX - lRad, leftFlamePos.y - lRad * 0.92f, lRad * 2f, lRad * 1.95f), radial);

            GUI.color = new Color(1f, 0.44f, 0.08f, 0.22f * _rightFlicker);
            GUI.DrawTexture(new Rect(rightFlamePos.x + rJitterX - rRad, rightFlamePos.y - rRad * 0.92f, rRad * 2f, rRad * 1.95f), radial);

            // Warm flickering firelight pools reflected on the stone flagstones below each torch
            float poolW = 118f;
            float poolH = 38f;
            GUI.color = new Color(1f, 0.56f, 0.16f, 0.16f * _leftFlicker);
            GUI.DrawTexture(new Rect(leftFlamePos.x - poolW * 0.5f, floorY + 6f, poolW, poolH), radial);

            GUI.color = new Color(1f, 0.56f, 0.16f, 0.16f * _rightFlicker);
            GUI.DrawTexture(new Rect(rightFlamePos.x - poolW * 0.5f, floorY + 6f, poolW, poolH), radial);

            // Subtle upper-corner Gothic torch shadow vignette so firelight pops with real contrast
            GUI.color = new Color(0.03f, 0.01f, 0.06f, 0.34f);
            GUI.DrawTexture(new Rect(-stageW * 0.18f, -stageH * 0.15f, stageW * 0.52f, stageH * 0.36f), radial);
            GUI.DrawTexture(new Rect(stageW * 0.66f, -stageH * 0.15f, stageW * 0.52f, stageH * 0.36f), radial);

            GUI.color = prev;
        }

        /// <summary>
        /// Draws the layered animated Gothic Arched Window:
        /// 1. Night sky & moon inside the arch;
        /// 2. Twinkling stars, drifting night clouds, and silhouette bats flying OUTSIDE across the moon;
        /// 3. Carved stone arch & wrought-iron mullions ON TOP so clouds & outside bats pass behind the bars!
        /// </summary>
        public void DrawAnimatedGothicWindow(Rect winR, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            Texture2D skyTex = WardrobeCastleBackdrop.GetGothicWindowSky();
            Texture2D frameTex = WardrobeCastleBackdrop.GetGothicWindowFrameOverlay();
            Texture2D cloudTex = WardrobeCastleBackdrop.GetWindowCloudTex();
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            // Layer 1: Night sky & glowing full moon
            GUI.color = Color.white;
            GUI.DrawTexture(winR, skyTex, ScaleMode.StretchToFill);

            // Subtle pulsing moon halo inside the upper lancet glass
            if (radial != null)
            {
                float moonPulse = 0.86f + 0.14f * Mathf.Sin(_time * 1.9f);
                float mx = winR.x + winR.width * 0.59f;
                float my = winR.y + winR.height * 0.30f;
                float mRad = winR.width * 0.34f * moonPulse;
                GUI.color = new Color(1f, 0.88f, 0.58f, 0.18f * _moonCloudDim * moonPulse);
                GUI.DrawTexture(new Rect(mx - mRad, my - mRad, mRad * 2f, mRad * 2f), radial);
            }

            // Layer 2a: Twinkling stars clipped strictly to the lancet arch glass
            if (whiteTex != null)
            {
                for (int i = 0; i < _stars.Length; i++)
                {
                    WindowStar s = _stars[i];
                    float halfW = WardrobeCastleBackdrop.GetWindowGlassHalfWidthNorm(s.VGui);
                    if (Mathf.Abs(s.U - 0.5f) >= halfW - 0.03f) continue;

                    float tw = 0.30f + 0.70f * (0.5f + 0.5f * Mathf.Sin(_time * s.Freq + s.Phase));
                    float sx = winR.x + s.U * winR.width;
                    float sy = winR.y + s.VGui * winR.height;
                    GUI.color = new Color(0.96f, 0.92f, 1f, s.BaseAlpha * tw);
                    GUI.DrawTexture(new Rect(sx - s.Size * 0.5f, sy - s.Size * 0.5f, s.Size, s.Size), whiteTex);
                }
            }

            // Layer 2b: Drifting night clouds clipped cleanly to the lancet glass width
            if (cloudTex != null)
            {
                for (int i = 0; i < _clouds.Length; i++)
                {
                    WindowCloud c = _clouds[i];
                    float halfGlass = WardrobeCastleBackdrop.GetWindowGlassHalfWidthNorm(c.VGui);
                    if (halfGlass <= 0.04f) continue;

                    float glassMinU = 0.5f - halfGlass;
                    float glassMaxU = 0.5f + halfGlass;
                    float cLeft = c.U - c.WidthNorm * 0.5f;
                    float cRight = c.U + c.WidthNorm * 0.5f;
                    float clipL = Mathf.Max(cLeft, glassMinU);
                    float clipR = Mathf.Min(cRight, glassMaxU);
                    if (clipR <= clipL + 0.01f) continue;

                    float uvL = (clipL - cLeft) / c.WidthNorm;
                    float uvR = (clipR - cLeft) / c.WidthNorm;
                    Rect cr = new Rect(
                        winR.x + clipL * winR.width,
                        winR.y + (c.VGui - c.HeightNorm * 0.5f) * winR.height,
                        (clipR - clipL) * winR.width,
                        c.HeightNorm * winR.height);
                    GUI.color = new Color(0.56f, 0.42f, 0.78f, c.Alpha);
                    GUI.DrawTextureWithTexCoords(cr, cloudTex, new Rect(uvL, 0f, uvR - uvL, 1f));
                }
            }

            // Layer 2c: Silhouette bats flying OUTSIDE the window across the moonlit sky!
            for (int i = 0; i < _outsideBats.Length; i++)
            {
                OutsideWindowBat b = _outsideBats[i];
                float vGui = b.BaseVGui + Mathf.Sin(_time * b.SwoopFreq + b.SwoopPhase) * b.SwoopAmp;
                float halfGlass = WardrobeCastleBackdrop.GetWindowGlassHalfWidthNorm(vGui);
                if (halfGlass <= 0.06f) continue;

                float distFromCenter = Mathf.Abs(b.U - 0.5f);
                float edgeMargin = halfGlass - distFromCenter;
                if (edgeMargin <= 0.01f) continue;

                float edgeAlpha = Mathf.Clamp01(edgeMargin / 0.09f);
                int frame = Mathf.FloorToInt(_time * b.FlapFps + b.FlapPhase) % WardrobeCastleBackdrop.BatFrameCount;
                Texture2D batTex = WardrobeCastleBackdrop.GetWindowSilhouetteBat(frame);
                if (batTex == null) continue;

                float bw = 21f * b.Scale;
                float bh = bw * ((float)batTex.height / batTex.width);
                float bx = winR.x + b.U * winR.width;
                float by = winR.y + vGui * winR.height;

                // Clip bat rect strictly inside glass horizontal span so wings never cross stone wall
                float glassPxL = winR.x + (0.5f - halfGlass) * winR.width;
                float glassPxR = winR.x + (0.5f + halfGlass) * winR.width;
                float drawL = Mathf.Max(bx - bw * 0.5f, glassPxL);
                float drawR = Mathf.Min(bx + bw * 0.5f, glassPxR);
                if (drawR <= drawL + 1f) continue;

                float u0 = (drawL - (bx - bw * 0.5f)) / bw;
                float u1 = (drawR - (bx - bw * 0.5f)) / bw;
                bool flip = b.SpeedU < 0f;
                Rect uv = flip ? new Rect(1f - u0, 0f, -(u1 - u0), 1f) : new Rect(u0, 0f, u1 - u0, 1f);

                GUI.color = new Color(0.95f, 0.90f, 1f, 0.92f * edgeAlpha);
                GUI.DrawTextureWithTexCoords(new Rect(drawL, by - bh * 0.5f, drawR - drawL, bh), batTex, uv);
            }

            // Layer 3: Stone arch frame & wrought-iron mullions OVER the sky, clouds, and outside bats
            GUI.color = Color.white;
            GUI.DrawTexture(winR, frameTex, ScaleMode.StretchToFill);
            GUI.color = prev;
        }

        /// <summary>
        /// Draws soft volumetric feathered moonlight shafts streaming down from the gothic window
        /// onto the pedestal and floor, plus subtle drifting dust motes.
        /// </summary>
        public void DrawMoonlightShaftsAndDust(Rect winR, float floorY, float stageW, float stageH, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            Texture2D beamTex = WardrobeCastleBackdrop.GetMoonbeamTexture();
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            float breathe = 0.85f + 0.15f * Mathf.Sin(_time * 1.85f);
            float beamAlpha = 0.15f * _moonCloudDim * breathe;

            if (beamTex != null)
            {
                float beamTop = winR.y + winR.height * 0.18f;
                float beamH = (floorY + 58f) - beamTop;
                float sway = Mathf.Sin(_time * 0.65f) * 5f;

                // Main wide soft moonlight shaft
                GUI.color = new Color(0.76f, 0.72f, 1f, beamAlpha);
                GUI.DrawTexture(new Rect(winR.x - 16f + sway * 0.5f, beamTop, winR.width + 32f, beamH), beamTex);

                // Inner brighter moonbeam core
                GUI.color = new Color(0.94f, 0.88f, 1f, beamAlpha * 0.68f);
                GUI.DrawTexture(new Rect(winR.x + winR.width * 0.14f + sway, beamTop + 14f, winR.width * 0.72f, beamH - 10f), beamTex);
            }

            // Cool elliptical moonlight pool on the stone floor around the pedestal
            if (radial != null)
            {
                float cx = winR.x + winR.width * 0.5f;
                GUI.color = new Color(0.78f, 0.76f, 1f, 0.14f * _moonCloudDim * breathe);
                GUI.DrawTexture(new Rect(cx - 115f, floorY - 4f, 230f, 52f), radial);
            }

            // Floating dust motes catching moonlight & torchlight
            if (whiteTex != null)
            {
                for (int i = 0; i < _motes.Length; i++)
                {
                    DustMote m = _motes[i];
                    float tw = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_time * 2.4f + m.Phase));
                    float mx = m.Nx * stageW;
                    float my = m.Ny * stageH;
                    GUI.color = m.WarmTint
                        ? new Color(1f, 0.82f, 0.48f, 0.32f * tw)
                        : new Color(0.88f, 0.86f, 1f, 0.30f * tw * _moonCloudDim);
                    GUI.DrawTexture(new Rect(mx - m.Size * 0.5f, my - m.Size * 0.5f, m.Size, m.Size), whiteTex);
                }
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws the twin 6-frame animated wall torches with asynchronous organic flickering light halos,
        /// hot flame bloom, and rising glowing fire embers.
        /// </summary>
        public void DrawAnimatedTorchesAndEmbers(
            Rect leftTorchR, Rect rightTorchR,
            Vector2 leftFlamePos, Vector2 rightFlamePos,
            Texture2D whiteTex)
        {
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            // Asynchronous flame frame index for left vs right torch
            int leftFrame = Mathf.FloorToInt(_time * 10.6f) % WardrobeCastleBackdrop.TorchFrameCount;
            int rightFrame = Mathf.FloorToInt(_time * 11.7f + 2.5f) % WardrobeCastleBackdrop.TorchFrameCount;

            // Back firelight aura behind the iron sconce & flame
            if (radial != null)
            {
                DrawTorchHalo(radial, leftFlamePos, _leftFlicker, 0.0f);
                DrawTorchHalo(radial, rightFlamePos, _rightFlicker, 1.9f);
            }

            // Crisp animated pixel-art wall torches
            GUI.color = Color.white;
            GUI.DrawTexture(leftTorchR, WardrobeCastleBackdrop.GetWallTorch(leftFrame));
            GUI.DrawTexture(rightTorchR, WardrobeCastleBackdrop.GetWallTorch(rightFrame));

            // Incandescent front core bloom right over the flame heart
            if (radial != null)
            {
                float lCore = 24f * (0.90f + 0.18f * _leftFlicker);
                GUI.color = new Color(1f, 0.94f, 0.62f, 0.34f * _leftFlicker);
                GUI.DrawTexture(new Rect(leftFlamePos.x - lCore, leftFlamePos.y - lCore, lCore * 2f, lCore * 2f), radial);

                float rCore = 24f * (0.90f + 0.18f * _rightFlicker);
                GUI.color = new Color(1f, 0.94f, 0.62f, 0.34f * _rightFlicker);
                GUI.DrawTexture(new Rect(rightFlamePos.x - rCore, rightFlamePos.y - rCore, rCore * 2f, rCore * 2f), radial);
            }

            // Rising fire embers drifting upward from both flames
            if (whiteTex != null)
            {
                for (int i = 0; i < _embers.Length; i++)
                {
                    TorchEmber e = _embers[i];
                    float p = Mathf.Clamp01(e.Age / e.Life);
                    Vector2 origin = e.TorchSide == 0 ? leftFlamePos : rightFlamePos;
                    float ex = origin.x + e.OffsetX + e.DriftX * e.Age + Mathf.Sin(_time * e.WobbleFreq + e.WobblePhase) * (3.5f + p * 5f);
                    float ey = origin.y - 4f - e.RiseSpeed * e.Age;

                    float alpha = Mathf.Sin(p * Mathf.PI);
                    Color col = p < 0.35f
                        ? Color.Lerp(new Color(1f, 0.96f, 0.65f, 1f), new Color(1f, 0.62f, 0.16f, 1f), p / 0.35f)
                        : Color.Lerp(new Color(1f, 0.62f, 0.16f, 1f), new Color(0.88f, 0.18f, 0.08f, 1f), (p - 0.35f) / 0.65f);

                    float sz = e.Size * (1f - p * 0.45f);
                    if (radial != null)
                    {
                        GUI.color = new Color(col.r, col.g, col.b, alpha * 0.42f);
                        GUI.DrawTexture(new Rect(ex - sz * 2.2f, ey - sz * 2.2f, sz * 4.4f, sz * 4.4f), radial);
                    }
                    GUI.color = new Color(col.r, col.g, col.b, alpha * 0.92f);
                    GUI.DrawTexture(new Rect(ex - sz * 0.5f, ey - sz * 0.5f, sz, sz), whiteTex);
                }
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws the chamber bats swooping IN/OUT through the gothic window and gliding across the vaulted room!
        /// </summary>
        public void DrawWindowCrossingBats(Rect winR, float stageW, float stageH)
        {
            Color prev = GUI.color;
            float winCx = winR.x + winR.width * 0.5f;
            float winMidY = winR.y + winR.height * 0.46f;

            for (int i = 0; i < _crossingBats.Length; i++)
            {
                WindowCrossingBat cb = _crossingBats[i];
                float p = cb.EntersFromWindow ? cb.Progress : (1f - cb.Progress);

                // Smooth flight curve from the gothic window center -> swooping across the upper chamber -> far arch
                float t = Mathf.SmoothStep(0f, 1f, p);
                float prevT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p - 0.015f));

                Vector2 pos = EvaluateWindowBatPos(t, winCx, winMidY, stageW, stageH, cb.SideSign, cb.ArcLift);
                Vector2 prevPos = EvaluateWindowBatPos(prevT, winCx, winMidY, stageW, stageH, cb.SideSign, cb.ArcLift);
                float dx = pos.x - prevPos.x;
                bool movingLeft = cb.EntersFromWindow ? (dx < 0f) : (dx > 0f);

                // Depth scaling: starts smaller right inside the window arch, grows as it swoops into the room!
                float depthScale = Mathf.Lerp(0.54f, 1.18f, Mathf.Sin(t * Mathf.PI * 0.72f));
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.14f))
                            * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - p) / 0.14f));
                if (alpha <= 0.02f) continue;

                int frame = Mathf.FloorToInt(_time * cb.FlapFps + cb.FlapPhase) % WardrobeCastleBackdrop.BatFrameCount;
                Texture2D batTex = WardrobeCastleBackdrop.GetCastleBat(frame);
                if (batTex == null) continue;

                float bw = 28f * cb.BaseScale * depthScale;
                float bh = bw * ((float)batTex.height / batTex.width);

                // Subtle color shift: cool moonlight near the window -> warm torchlight in the room
                float roomWarmth = Mathf.Clamp01(t * 1.4f);
                Color tint = Color.Lerp(new Color(0.84f, 0.84f, 1f, alpha * 0.94f), new Color(1f, 0.95f, 0.92f, alpha * 0.96f), roomWarmth);
                GUI.color = tint;

                Rect br = new Rect(pos.x - bw * 0.5f, pos.y - bh * 0.5f, bw, bh);
                if (movingLeft)
                    GUI.DrawTextureWithTexCoords(br, batTex, new Rect(1f, 0f, -1f, 1f));
                else
                    GUI.DrawTexture(br, batTex);
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws soft animated pedestal rim lighting (crimson-gold pulse + warm torchlight bounce)
        /// and celebratory sparkles when an item is equipped.
        /// </summary>
        public void DrawPedestalAuraAndEquipFx(
            float vampCx, float feetY, float pedW, float equipFlash, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            // Subtle breathing gothic aura at the vampire's feet on the pedestal carpet
            if (radial != null)
            {
                float pulse = 0.82f + 0.18f * Mathf.Sin(_time * 2.6f);
                float avgFire = 0.5f * (_leftFlicker + _rightFlicker);

                // Warm torch bounce across the pedestal top
                GUI.color = new Color(1f, 0.58f, 0.18f, 0.14f * avgFire);
                GUI.DrawTexture(new Rect(vampCx - pedW * 0.44f, feetY - 14f, pedW * 0.88f, 28f), radial);

                // Soft royal crimson-violet magic halo behind the vampire
                GUI.color = new Color(0.88f, 0.18f, 0.42f, 0.13f * pulse);
                GUI.DrawTexture(new Rect(vampCx - 66f, feetY - 118f, 132f, 128f), radial);

                // Golden-crimson radial equip burst
                if (equipFlash > 0.01f)
                {
                    float rOuter = 96f + (1f - equipFlash) * 48f;
                    GUI.color = new Color(1f, 0.82f, 0.32f, equipFlash * 0.42f);
                    GUI.DrawTexture(new Rect(vampCx - rOuter, feetY - 62f - rOuter * 0.72f, rOuter * 2f, rOuter * 1.55f), radial);

                    float rInner = 54f * equipFlash + 22f;
                    GUI.color = new Color(1f, 0.34f, 0.52f, equipFlash * 0.35f);
                    GUI.DrawTexture(new Rect(vampCx - rInner, feetY - 60f - rInner, rInner * 2f, rInner * 2f), radial);
                }
            }

            // Floating equip celebration sparks
            if (whiteTex != null)
            {
                for (int i = 0; i < _equipSparks.Length; i++)
                {
                    EquipSpark sp = _equipSparks[i];
                    if (sp.ActiveTime <= 0f) continue;
                    float p = Mathf.Clamp01(sp.ActiveTime / sp.Life);
                    float sx = vampCx + sp.StartX + sp.Vx * sp.ActiveTime;
                    float sy = feetY + sp.StartY + sp.Vy * sp.ActiveTime + 26f * sp.ActiveTime * sp.ActiveTime;
                    float a = (1f - p) * Mathf.Clamp01(p * 6f);
                    float sz = sp.Size * (1f - p * 0.5f);
                    GUI.color = sp.GoldTint
                        ? new Color(1f, 0.90f, 0.46f, a * 0.95f)
                        : new Color(1f, 0.42f, 0.58f, a * 0.90f);
                    GUI.DrawTexture(new Rect(sx - sz * 0.5f, sy - sz * 0.5f, sz, sz), whiteTex);
                }
            }

            GUI.color = prev;
        }

        public int GetBannerAnimFrame(int bannerSide)
        {
            float offset = bannerSide == 0 ? 0f : 1.7f;
            return Mathf.FloorToInt(_time * 2.1f + offset) % WardrobeCastleBackdrop.BannerFrameCount;
        }

        private void DrawTorchHalo(Texture2D radial, Vector2 flamePos, float flicker, float seed)
        {
            float swayX = Mathf.Sin(_time * 12.2f + seed) * 2.2f;
            float swayY = Mathf.Cos(_time * 9.8f + seed * 1.3f) * 1.6f;

            // Outer deep orange-amber halo
            float rOuter = 86f * (0.90f + 0.15f * flicker);
            GUI.color = new Color(1f, 0.46f, 0.10f, 0.28f * flicker);
            GUI.DrawTexture(new Rect(flamePos.x + swayX - rOuter, flamePos.y + swayY - rOuter, rOuter * 2f, rOuter * 2f), radial);

            // Mid vivid golden torch glow
            float rMid = 48f * (0.88f + 0.18f * flicker);
            GUI.color = new Color(1f, 0.74f, 0.24f, 0.34f * flicker);
            GUI.DrawTexture(new Rect(flamePos.x + swayX * 0.6f - rMid, flamePos.y + swayY * 0.6f - rMid, rMid * 2f, rMid * 2f), radial);
        }

        private static Vector2 EvaluateWindowBatPos(
            float t, float winCx, float winMidY, float stageW, float stageH, float sideSign, float arcLift)
        {
            // Quadratic Bezier curve from the gothic window opening -> sweeping past the torch -> upper chamber side
            Vector2 p0 = new Vector2(winCx - sideSign * 8f, winMidY + 8f);
            Vector2 p1 = new Vector2(winCx + sideSign * stageW * 0.26f, winMidY - 56f * arcLift);
            Vector2 p2 = new Vector2(sideSign > 0f ? stageW * 0.96f : stageW * 0.04f, stageH * 0.14f + (1f - arcLift) * 48f);

            float u = 1f - t;
            Vector2 pt = (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
            // Subtle organic wingbeat vertical bob
            pt.y += Mathf.Sin(t * Mathf.PI * 5f) * 4.5f;
            return pt;
        }

        private static float EvalFireFlicker(float t, float seed)
        {
            float w1 = Mathf.Sin(t * 5.7f + seed);
            float w2 = Mathf.Sin(t * 11.9f + seed * 1.7f) * 0.55f;
            float w3 = Mathf.Cos(t * 19.3f + seed * 2.4f) * 0.32f;
            float w4 = Mathf.Sin(t * 28.7f + seed * 0.6f) * 0.18f;
            float raw = (w1 + w2 + w3 + w4) / 2.05f;
            return Mathf.Clamp(0.84f + raw * 0.22f, 0.64f, 1.12f);
        }

        private TorchEmber CreateEmber(int side, int seed, bool randomInitialAge)
        {
            float life = 1.05f + Hash01(seed * 37 + 11) * 1.15f;
            return new TorchEmber
            {
                TorchSide = side,
                Age = randomInitialAge ? Hash01(seed * 53 + 7) * life : 0f,
                Life = life,
                OffsetX = (Hash01(seed * 19 + 3) - 0.5f) * 10f,
                DriftX = (Hash01(seed * 29 + 13) - 0.5f) * 16f,
                RiseSpeed = 24f + Hash01(seed * 43 + 5) * 26f,
                WobbleFreq = 3.2f + Hash01(seed * 61 + 17) * 3.8f,
                WobblePhase = Hash01(seed * 71 + 23) * Mathf.PI * 2f,
                Size = 1.9f + Hash01(seed * 83 + 29) * 1.5f
            };
        }

        private static float Hash01(int n)
        {
            int x = (n * 1103515245 + 12345) & 0x7fffffff;
            return (x % 10000) / 10000f;
        }
    }
}
