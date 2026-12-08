using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Animated Gothic Castle chamber furniture, vault architecture, floor candelabras,
    /// creeping nocturnal mist, custom vampire aura, and drifting crimson rose petals
    /// for the Castle Wardrobe stage.
    /// Runs strictly on unscaledDeltaTime for smooth 60 FPS motion during menu slow-motion.
    /// Zero imported assets, zero emoji.
    /// </summary>
    internal sealed class WardrobeStageCastleFx
    {
        private struct RosePetal
        {
            public float Nx;
            public float Ny;
            public float FallSpeed;
            public float DriftSpeed;
            public float FlutterAmp;
            public float FlutterFreq;
            public float Phase;
            public float SpinSpeed;
            public float SpinPhase;
            public float Size;
            public float DepthAlpha;
            public bool BrightCrimson;
        }

        private const int PetalCount = 12;

        private readonly RosePetal[] _petals = new RosePetal[PetalCount];
        private static Texture2D _rosePetalTex;
        private static Texture2D _auraRingTex;

        private bool _initialized;
        private float _time;
        private float _chandelierFlicker = 1f;
        private float _leftCandFlicker = 1f;
        private float _rightCandFlicker = 1f;
        private float _mirrorBlinkTimer;
        private float _mirrorNextBlink = 6.8f;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _time = 0f;
            _mirrorBlinkTimer = 2.6f;
            _mirrorNextBlink = 6.8f;

            for (int i = 0; i < PetalCount; i++)
            {
                _petals[i] = CreatePetal(i, randomStartY: true);
            }
        }

        public void Update(float unscaledDt)
        {
            if (!_initialized) Initialize();
            float dt = Mathf.Min(0.06f, Mathf.Max(0f, unscaledDt));
            _time += dt;

            // Independent organic candle flame flickers
            _chandelierFlicker = EvalCandleFlicker(_time, 0.7f);
            _leftCandFlicker = EvalCandleFlicker(_time * 1.05f, 2.1f);
            _rightCandFlicker = EvalCandleFlicker(_time * 0.96f, 4.3f);

            // Periodic eerie ruby eye blink inside the ancestral mirror (~6.5 - 8.2s cadence)
            _mirrorBlinkTimer += dt;
            if (_mirrorBlinkTimer >= _mirrorNextBlink)
            {
                _mirrorBlinkTimer = 0f;
                int seed = Mathf.FloorToInt(_time * 17f) + 11;
                _mirrorNextBlink = 6.4f + Hash01(seed) * 1.8f;
            }

            // Drifting crimson rose petals floating diagonally through the moonbeam
            for (int i = 0; i < PetalCount; i++)
            {
                RosePetal p = _petals[i];
                p.Ny += p.FallSpeed * dt;
                p.Nx += p.DriftSpeed * dt;
                if (p.Ny > 0.86f || p.Nx < 0.04f || p.Nx > 0.96f)
                {
                    p = CreatePetal(i + Mathf.FloorToInt(_time * 19f), randomStartY: false);
                }
                _petals[i] = p;
            }
        }

        /// <summary>
        /// Draws the back-layer Gothic chamber furnishings:
        /// perspective royal carpet on flagstones, velvet curtains flanking the window,
        /// left gothic bookshelf with pulsing blood-vial glow, right ancestral mirror
        /// with soft lunar sheen & periodic ruby-eye blink, and upper-corner cobweb.
        /// </summary>
        public void DrawCastleArchitectureBack(float w, float h, float floorY, Rect winR, Texture2D whiteTex)
        {
            if (!_initialized) Initialize();
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            // 1. Royal crimson & gold carpet laid in perspective on the flagstones beneath the pedestal
            Texture2D carpetTex = WardrobeCastleFurniture.GetRoyalFloorCarpet();
            if (carpetTex != null)
            {
                float carpW = Mathf.Clamp(w * 0.86f, 250f, 386f);
                float carpH = carpW * ((float)carpetTex.height / carpetTex.width);
                float carpX = (w - carpW) * 0.5f;
                float carpY = floorY + 2f;
                GUI.color = new Color(0.95f, 0.90f, 0.96f, 0.96f);
                GUI.DrawTexture(new Rect(carpX, carpY, carpW, carpH), carpetTex);
            }

            // 2. Richly draped crimson velvet curtains framing the gothic lancet window
            Texture2D leftCurtain = WardrobeCastleFurniture.GetVelvetCurtain(false);
            Texture2D rightCurtain = WardrobeCastleFurniture.GetVelvetCurtain(true);
            if (leftCurtain != null && rightCurtain != null)
            {
                float curtH = winR.height * 1.05f;
                float curtW = Mathf.Clamp(curtH * ((float)leftCurtain.width / leftCurtain.height), 34f, 64f);
                float curtY = winR.y - 4f;
                float sway = Mathf.Sin(_time * 1.25f) * 0.8f;

                GUI.color = new Color(0.94f, 0.88f, 0.94f, 0.98f);
                GUI.DrawTexture(new Rect(winR.x - curtW * 0.62f + sway * 0.35f, curtY, curtW, curtH), leftCurtain);
                GUI.DrawTexture(new Rect(winR.xMax - curtW * 0.38f - sway * 0.35f, curtY, curtW, curtH), rightCurtain);
            }

            // 3. Carved Gothic Bookshelf on the left wall, resting solidly on floorY
            Texture2D shelfTex = WardrobeCastleFurniture.GetGothicBookshelf();
            if (shelfTex != null)
            {
                float colMargin = Mathf.Clamp(w * 0.068f, 20f, 34f);
                float maxShelfW = Mathf.Max(52f, (w * 0.28f) - colMargin * 0.6f);
                float shelfW = Mathf.Clamp(w * 0.175f, 56f, Mathf.Min(84f, maxShelfW));
                float shelfH = shelfW * ((float)shelfTex.height / shelfTex.width);
                float shelfX = colMargin;
                float shelfY = floorY - shelfH + 10f;

                // Subtle ambient wall contact shadow
                if (whiteTex != null)
                {
                    GUI.color = new Color(0.03f, 0.01f, 0.06f, 0.42f);
                    GUI.DrawTexture(new Rect(shelfX + 3f, shelfY + 6f, shelfW, shelfH - 4f), whiteTex);
                }

                GUI.color = new Color(0.90f, 0.86f, 0.94f, 1f);
                GUI.DrawTexture(new Rect(shelfX, shelfY, shelfW, shelfH), shelfTex);

                // Subtle pulsing crimson glow on the blood vial sitting on shelf 3
                if (radial != null)
                {
                    float vialPulse = 0.62f + 0.38f * Mathf.Sin(_time * 2.8f);
                    float vx = shelfX + shelfW * WardrobeCastleFurniture.BookshelfVialU;
                    float vy = shelfY + shelfH * WardrobeCastleFurniture.BookshelfVialVGui;
                    float vRad = shelfW * 0.24f * (0.90f + 0.14f * vialPulse);
                    GUI.color = new Color(1f, 0.18f, 0.38f, 0.34f * vialPulse);
                    GUI.DrawTexture(new Rect(vx - vRad, vy - vRad, vRad * 2f, vRad * 2f), radial);
                }
            }

            // 4. Gilded Ancestral Mirror hanging on the right wall with subtle moonlight sheen & ruby eye blink
            Texture2D mirrorTex = WardrobeCastleFurniture.GetAncestralMirror();
            if (mirrorTex != null)
            {
                float colMargin = Mathf.Clamp(w * 0.072f, 22f, 36f);
                float maxMirW = Mathf.Max(50f, (w * 0.28f) - colMargin * 0.6f);
                float mirW = Mathf.Clamp(w * 0.165f, 54f, Mathf.Min(78f, maxMirW));
                float mirH = mirW * ((float)mirrorTex.height / mirrorTex.width);
                float mirX = w - colMargin - mirW;
                // Positioned on the right wall cleanly below right torch and clear of the floor
                float mirY = Mathf.Clamp(floorY - mirH - 52f, winR.y + winR.height * 0.46f, floorY - mirH - 18f);

                GUI.color = new Color(0.92f, 0.88f, 0.96f, 1f);
                GUI.DrawTexture(new Rect(mirX, mirY, mirW, mirH), mirrorTex);

                // Subtle breathing moonlight reflection across the mirror glass
                if (radial != null)
                {
                    float sheenPulse = 0.55f + 0.45f * Mathf.Sin(_time * 1.4f + 0.8f);
                    float sx = mirX + mirW * 0.45f;
                    float sy = mirY + mirH * 0.38f;
                    float sRad = mirW * 0.40f;
                    GUI.color = new Color(0.76f, 0.78f, 1f, 0.10f * sheenPulse);
                    GUI.DrawTexture(new Rect(sx - sRad, sy - sRad, sRad * 2f, sRad * 2f), radial);
                }

                // Very brief, mysterious pair of ruby eyes blinking gently inside the mirror reflection
                const float blinkDuration = 0.92f;
                if (_mirrorBlinkTimer < blinkDuration)
                {
                    float bt = _mirrorBlinkTimer / blinkDuration;
                    // Smooth open -> brief glow -> soft close envelope
                    float blinkAlpha = Mathf.Sin(bt * Mathf.PI);
                    blinkAlpha = blinkAlpha * blinkAlpha;

                    float ey = mirY + mirH * WardrobeCastleFurniture.MirrorEyeVGui;
                    float exL = mirX + mirW * WardrobeCastleFurniture.MirrorLeftEyeU;
                    float exR = mirX + mirW * WardrobeCastleFurniture.MirrorRightEyeU;
                    float dotW = Mathf.Max(2.0f, mirW * 0.042f);
                    float dotH = Mathf.Max(1.6f, dotW * (0.45f + 0.55f * blinkAlpha));

                    if (radial != null)
                    {
                        float haloR = dotW * 3.4f;
                        GUI.color = new Color(1f, 0.12f, 0.34f, 0.42f * blinkAlpha);
                        GUI.DrawTexture(new Rect(exL - haloR, ey - haloR, haloR * 2f, haloR * 2f), radial);
                        GUI.DrawTexture(new Rect(exR - haloR, ey - haloR, haloR * 2f, haloR * 2f), radial);
                    }
                    if (whiteTex != null)
                    {
                        GUI.color = new Color(1f, 0.36f, 0.52f, 0.92f * blinkAlpha);
                        GUI.DrawTexture(new Rect(exL - dotW * 0.5f, ey - dotH * 0.5f, dotW, dotH), whiteTex);
                        GUI.DrawTexture(new Rect(exR - dotW * 0.5f, ey - dotH * 0.5f, dotW, dotH), whiteTex);
                    }
                }
            }

            // 5. Delicate gothic cobweb tucked into the upper-left corner beneath the vault arch
            Texture2D webTex = WardrobeCastleFurniture.GetCornerCobweb();
            if (webTex != null)
            {
                float webSz = Mathf.Clamp(w * 0.12f, 42f, 58f);
                GUI.color = new Color(0.88f, 0.85f, 0.98f, 0.52f);
                GUI.DrawTexture(new Rect(14f, 34f, webSz, webSz), webTex);
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws the framing Gothic ogival vault & fluted columns around the stage perimeter
        /// plus the gently swaying hanging chandelier with warm flickering candlelight halos.
        /// </summary>
        public void DrawChandelierAndVault(float w, float h, Texture2D whiteTex)
        {
            if (!_initialized) Initialize();
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            // 1. Fluted side columns & pointed ogival vault arch (transparent interior)
            Texture2D vaultTex = WardrobeCastleFurniture.GetGothicArchVault();
            if (vaultTex != null)
            {
                GUI.color = new Color(0.92f, 0.88f, 0.98f, 0.98f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), vaultTex, ScaleMode.StretchToFill);
            }

            // 2. Hanging wrought-iron chandelier suspended top-center below the title pill
            int chandFrame = Mathf.FloorToInt(_time * 8.4f) % WardrobeCastleFurniture.ChandelierFrameCount;
            Texture2D chandTex = WardrobeCastleFurniture.GetChandelierFrame(chandFrame);
            if (chandTex != null)
            {
                float chW = Mathf.Clamp(w * 0.34f, 116f, 164f);
                float chH = chW * ((float)chandTex.height / chandTex.width);
                float swayX = Mathf.Sin(_time * 1.15f) * 1.8f;
                float chX = (w - chW) * 0.5f + swayX;
                float chY = 26f;

                // Broad warm candlelight wash caressing the upper vault & stone arch
                if (radial != null)
                {
                    float haloW = chW * 1.65f * (0.94f + 0.08f * _chandelierFlicker);
                    float haloH = chH * 1.85f * (0.94f + 0.08f * _chandelierFlicker);
                    float haloCx = chX + chW * 0.5f;
                    float haloCy = chY + chH * 0.42f;
                    GUI.color = new Color(1f, 0.62f, 0.20f, 0.18f * _chandelierFlicker);
                    GUI.DrawTexture(new Rect(haloCx - haloW * 0.5f, haloCy - haloH * 0.5f, haloW, haloH), radial);

                    // Subtle golden glow across the 5 candle flames
                    float midW = chW * 0.96f;
                    float midH = chH * 0.72f;
                    GUI.color = new Color(1f, 0.84f, 0.42f, 0.22f * _chandelierFlicker);
                    GUI.DrawTexture(new Rect(haloCx - midW * 0.5f, haloCy - midH * 0.52f, midW, midH), radial);
                }

                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(chX, chY, chW, chH), chandTex);
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws creeping nocturnal ground mist and the twin standing floor candelabras flanking
        /// the stone pedestal. Call once with foregroundPass=false (behind pedestal) and once
        /// with foregroundPass=true (subtle mist veil sliding in front of the pedestal base).
        /// </summary>
        public void DrawFloorCandelabrasAndMist(
            float w, float h, float floorY, float pedX, float pedW, Texture2D whiteTex, bool foregroundPass)
        {
            if (!_initialized) Initialize();
            Color prev = GUI.color;
            Texture2D mistTex = WardrobeCastleFurniture.GetGroundMistTile();
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            if (!foregroundPass)
            {
                // Back creeping mist band drifting slowly along the stone flagstones behind the pedestal
                if (mistTex != null)
                {
                    float mistH = 42f;
                    float mistY = floorY - 12f;
                    float uScroll = (_time * 0.042f) % 1f;
                    float tilesX = Mathf.Max(1.6f, w / 165f);
                    GUI.color = new Color(0.76f, 0.72f, 0.96f, 0.18f);
                    GUI.DrawTextureWithTexCoords(
                        new Rect(0f, mistY, w, mistH),
                        mistTex,
                        new Rect(uScroll, 0f, tilesX, 1f));
                }

                // Twin standing floor candelabras flanking the left & right edges of the pedestal
                int leftFrame = Mathf.FloorToInt(_time * 9.2f) % WardrobeCastleFurniture.CandelabraFrameCount;
                int rightFrame = Mathf.FloorToInt(_time * 8.6f + 1.8f) % WardrobeCastleFurniture.CandelabraFrameCount;
                Texture2D leftCand = WardrobeCastleFurniture.GetStandingCandelabra(leftFrame);
                Texture2D rightCand = WardrobeCastleFurniture.GetStandingCandelabra(rightFrame);

                if (leftCand != null && rightCand != null)
                {
                    float candW = Mathf.Clamp(w * 0.105f, 36f, 50f);
                    float candH = candW * ((float)leftCand.height / leftCand.width);
                    float colPad = Mathf.Clamp(w * 0.055f, 16f, 28f);

                    float leftX = Mathf.Clamp(pedX - candW * 0.88f, colPad, pedX - candW * 0.42f);
                    float rightX = Mathf.Clamp(pedX + pedW - candW * 0.12f, pedX + pedW - candW * 0.58f, w - colPad - candW);
                    float candY = floorY - candH + 26f;

                    DrawSingleCandelabraWithGlow(leftCand, radial, leftX, candY, candW, candH, _leftCandFlicker, 0.0f);
                    DrawSingleCandelabraWithGlow(rightCand, radial, rightX, candY, candW, candH, _rightCandFlicker, 2.3f);
                }
            }
            else
            {
                // Thin translucent foreground mist veil gliding softly across the pedestal foot
                // Kept cleanly above the bottom rotation/walk controls (which sit around h - 78)
                if (mistTex != null)
                {
                    float mistH = 34f;
                    float mistY = Mathf.Min(floorY + 22f, h - 114f);
                    if (mistY > floorY - 6f)
                    {
                        float uScroll = (1f - ((_time * 0.028f) % 1f));
                        float tilesX = Mathf.Max(1.4f, w / 190f);
                        GUI.color = new Color(0.80f, 0.76f, 0.98f, 0.14f);
                        GUI.DrawTextureWithTexCoords(
                            new Rect(0f, mistY, w, mistH),
                            mistTex,
                            new Rect(uScroll, 0f, tilesX, 1f));
                    }
                }
            }

            GUI.color = prev;
        }

        /// <summary>
        /// Draws the custom-tinted gothic vampire aura pulsing behind the character on the pedestal
        /// and 12 crimson rose petals gently fluttering diagonally through the moonlight beam.
        /// </summary>
        public void DrawPetalsAndCustomAura(
            float vampCx, float feetY, float stageW, float stageH,
            Color auraPrimary, Color auraSecondary, Texture2D whiteTex)
        {
            if (!_initialized) Initialize();
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();
            Texture2D ringTex = GetAuraRingTexture();

            // 1. Custom-tinted gothic aura behind the vampire (double radial halo + subtle floor ring)
            float pulseA = 0.84f + 0.16f * Mathf.Sin(_time * 2.5f);
            float pulseB = 0.82f + 0.18f * Mathf.Sin(_time * 3.4f + 1.1f);
            float auraCy = feetY - 68f;

            if (radial != null)
            {
                // Outer atmospheric aura halo (auraSecondary)
                float outerW = 164f * (0.94f + 0.08f * pulseA);
                float outerH = 176f * (0.94f + 0.08f * pulseA);
                GUI.color = new Color(auraSecondary.r, auraSecondary.g, auraSecondary.b, 0.22f * pulseA);
                GUI.DrawTexture(new Rect(vampCx - outerW * 0.5f, auraCy - outerH * 0.5f, outerW, outerH), radial);

                // Inner vibrant silhouette glow (auraPrimary)
                float innerW = 104f * (0.92f + 0.10f * pulseB);
                float innerH = 126f * (0.92f + 0.10f * pulseB);
                GUI.color = new Color(auraPrimary.r, auraPrimary.g, auraPrimary.b, 0.24f * pulseB);
                GUI.DrawTexture(new Rect(vampCx - innerW * 0.5f, auraCy - innerH * 0.48f, innerW, innerH), radial);
            }

            // Subtle pulsing magic ring beneath the vampire's feet on the pedestal top
            if (ringTex != null)
            {
                float ringW = 92f * (0.95f + 0.07f * pulseA);
                float ringH = 22f * (0.95f + 0.07f * pulseA);
                GUI.color = new Color(auraPrimary.r, auraPrimary.g, auraPrimary.b, 0.34f * pulseB);
                GUI.DrawTexture(new Rect(vampCx - ringW * 0.5f, feetY - ringH * 0.55f, ringW, ringH), ringTex);
            }

            // 2. 12 Crimson rose petals fluttering diagonally in the moonlight
            Texture2D petalTex = GetRosePetalTexture();
            if (petalTex != null)
            {
                for (int i = 0; i < PetalCount; i++)
                {
                    RosePetal p = _petals[i];
                    float flutterX = Mathf.Sin(_time * p.FlutterFreq + p.Phase) * p.FlutterAmp;
                    float px = p.Nx * stageW + flutterX;
                    float py = p.Ny * stageH;

                    // Soft fade in at top & fade out near bottom
                    float edgeAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.Ny - 0.06f) / 0.10f))
                                    * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.84f - p.Ny) / 0.14f));
                    if (edgeAlpha <= 0.02f) continue;

                    // Simulated 3D tumble/rotation via harmonic aspect oscillation
                    float spin = _time * p.SpinSpeed + p.SpinPhase;
                    float pw = p.Size * (0.56f + 0.44f * Mathf.Abs(Mathf.Cos(spin)));
                    float ph = p.Size * (0.48f + 0.52f * Mathf.Abs(Mathf.Sin(spin + 0.6f)));
                    bool flipX = Mathf.Cos(spin) < 0f;

                    Color tint = p.BrightCrimson
                        ? new Color(1f, 0.88f, 0.92f, p.DepthAlpha * edgeAlpha)
                        : new Color(0.86f, 0.66f, 0.78f, p.DepthAlpha * edgeAlpha);
                    GUI.color = tint;

                    Rect pr = new Rect(px - pw * 0.5f, py - ph * 0.5f, pw, ph);
                    if (flipX)
                        GUI.DrawTextureWithTexCoords(pr, petalTex, new Rect(1f, 0f, -1f, 1f));
                    else
                        GUI.DrawTexture(pr, petalTex);
                }
            }

            GUI.color = prev;
        }

        private void DrawSingleCandelabraWithGlow(
            Texture2D candTex, Texture2D radial,
            float x, float y, float w, float h, float flicker, float seed)
        {
            float flameCx = x + w * 0.50f + Mathf.Sin(_time * 11.2f + seed) * 1.1f;
            float flameCy = y + h * 0.14f + Mathf.Cos(_time * 8.9f + seed) * 0.8f;

            if (radial != null)
            {
                // Outer warm amber candlelight halo
                float rOuter = w * 1.28f * (0.92f + 0.12f * flicker);
                GUI.color = new Color(1f, 0.54f, 0.16f, 0.24f * flicker);
                GUI.DrawTexture(new Rect(flameCx - rOuter, flameCy - rOuter * 0.90f, rOuter * 2f, rOuter * 1.85f), radial);
            }

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y, w, h), candTex);

            if (radial != null)
            {
                // Soft golden core bloom over the 3 candle flames
                float rInner = w * 0.54f * (0.92f + 0.12f * flicker);
                GUI.color = new Color(1f, 0.88f, 0.52f, 0.28f * flicker);
                GUI.DrawTexture(new Rect(flameCx - rInner, flameCy - rInner * 0.75f, rInner * 2f, rInner * 1.50f), radial);
            }
        }

        private RosePetal CreatePetal(int seed, bool randomStartY)
        {
            float s1 = Hash01(seed * 31 + 7);
            float s2 = Hash01(seed * 47 + 13);
            float s3 = Hash01(seed * 61 + 19);
            float s4 = Hash01(seed * 73 + 29);

            return new RosePetal
            {
                // Spawn mostly near upper-center moonbeam corridor and drift diagonally across the stage
                Nx = randomStartY ? (0.14f + s1 * 0.72f) : (0.24f + s1 * 0.58f),
                Ny = randomStartY ? (0.08f + s2 * 0.72f) : (0.05f + s2 * 0.08f),
                FallSpeed = 0.036f + s3 * 0.032f,
                DriftSpeed = (s4 < 0.65f ? -1f : 1f) * (0.012f + Hash01(seed * 89 + 5) * 0.018f),
                FlutterAmp = 4.5f + (seed % 4) * 2.2f,
                FlutterFreq = 1.6f + s1 * 1.6f,
                Phase = s2 * Mathf.PI * 2f,
                SpinSpeed = 2.0f + s3 * 2.4f,
                SpinPhase = s4 * Mathf.PI * 2f,
                Size = 5.4f + (seed % 3) * 1.6f,
                DepthAlpha = 0.58f + s3 * 0.30f,
                BrightCrimson = (seed % 2 == 0)
            };
        }

        private static Texture2D GetRosePetalTexture()
        {
            if (_rosePetalTex != null) return _rosePetalTex;
            const int sz = 8;
            Texture2D tex = PixelDraw.CreateBlank(sz, sz);

            Color dark = PixelDraw.Hex("#6b0922");
            Color mid = PixelDraw.Hex("#be123c");
            Color hi = PixelDraw.Hex("#f43f5e");
            Color spec = PixelDraw.Hex("#fda4af");

            // Delicate heart-curved diagonal rose petal shape (8x8)
            PixelDraw.FillEllipse(tex, 4.0f, 4.0f, 3.1f, 2.4f, dark);
            PixelDraw.FillEllipse(tex, 3.8f, 4.3f, 2.4f, 1.8f, mid);
            PixelDraw.FillRect(tex, 2, 4, 3, 2, hi);
            PixelDraw.SetPx(tex, 2, 5, spec);
            PixelDraw.SetPx(tex, 6, 3, dark);

            tex.Apply();
            _rosePetalTex = tex;
            return _rosePetalTex;
        }

        private static Texture2D GetAuraRingTexture()
        {
            if (_auraRingTex != null) return _auraRingTex;
            const int w = 64;
            const int h = 24;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear, TextureWrapMode.Clamp);

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = w * 0.44f;
            float ry = h * 0.40f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Crisp soft-edged elliptical ring around dist == 0.82
                    float ring = Mathf.Exp(-Mathf.Pow((dist - 0.82f) / 0.14f, 2f));
                    // Very soft inner floor glow
                    float inner = dist < 0.85f ? (1f - dist / 0.85f) * 0.25f : 0f;
                    float a = Mathf.Clamp01(ring * 0.82f + inner);
                    if (a > 0.004f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            _auraRingTex = tex;
            return _auraRingTex;
        }

        private static float EvalCandleFlicker(float t, float seed)
        {
            float w1 = Mathf.Sin(t * 5.2f + seed);
            float w2 = Mathf.Sin(t * 10.7f + seed * 1.6f) * 0.52f;
            float w3 = Mathf.Cos(t * 17.9f + seed * 2.1f) * 0.28f;
            float raw = (w1 + w2 + w3) / 1.80f;
            return Mathf.Clamp(0.88f + raw * 0.16f, 0.72f, 1.08f);
        }

        private static float Hash01(int n)
        {
            int x = (n * 1103515245 + 12345) & 0x7fffffff;
            return (x % 10000) / 10000f;
        }
    }
}
