using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Animated HD gothic startup splash screen (core state machine, timeline,
    /// Unity logo intro, predatory eyes, and vampire jaw choreography).
    /// VFX rendering (embers, shockwave, blood drips, and 48 varied blood particles)
    /// lives in VampireSplashScreen.Vfx.cs.
    /// </summary>
    public sealed partial class VampireSplashScreen
    {
        private const float RefW = 640f;
        private const float RefH = 360f;
        private const float TotalDuration = 4.10f;
        private const float SkipUnlockTime = 0.35f;
        private const float SkipFadeDuration = 0.20f;

        private const float LogoSheenStart = 0.22f;
        private const float LogoSheenEnd = 0.84f;
        private const float EyesRevealTime = 0.85f;
        private const float JawEmergeStart = 0.95f;
        private const float JawAnticipationStart = 1.24f;
        private const float BiteStartTime = 1.36f;
        private const float BiteImpactTime = 1.48f;
        private const float HitstopDuration = 0.045f;
        private const float HoldEndTime = 1.82f;
        private const float JawRetractEndTime = 2.55f;
        private const float EyesCloseStartTime = 2.28f;
        private const float EyesCloseEndTime = 2.86f;
        private const float FadeOutStartTime = 3.45f;

        // Matches LandingArtCatalog.LetterboxColor (#0d0305) for a seamless transition
        private static readonly Color BgColor = CatalogColors.Hex("#0d0305");
        private static readonly Color CrimsonBorder = CatalogColors.Hex("#3a040b");
        private static readonly Color CrimsonCore = CatalogColors.Hex("#b00e22");
        private static readonly Color CrimsonBright = CatalogColors.Hex("#e62238");
        private static readonly Color CrimsonSpec = CatalogColors.Hex("#ffadb5");

        // Logo & jaw layout in 640x360 reference space (1:1 with generate_splash_assets.mjs)
        private const float LogoX = 90f;
        private const float LogoY = 115f;
        private const float LogoW = 460f;
        private const float LogoH = 150f;
        private const float JawCenterX = 310f;

        private const float UpperW = 340f;
        private const float UpperH = 160f;
        private const float LowerW = 280f;
        private const float LowerH = 104f;
        private const float EyesW = 220f;
        private const float EyesH = 60f;

        private const float UpperBiteY = 45f;
        private const float LowerBiteY = 213f;
        private const float EyesY = 14f;

        // Exact puncture coordinates in 640x360 stage space (all 4 land on solid logo strokes)
        private static readonly Vector2 LeftUpperWound = new Vector2(LogoX + 114f, LogoY + 78f);
        private static readonly Vector2 RightUpperWound = new Vector2(LogoX + 326f, LogoY + 78f);
        private static readonly Vector2 LeftLowerWound = new Vector2(LogoX + 170f, LogoY + 108f);
        private static readonly Vector2 RightLowerWound = new Vector2(LogoX + 270f, LogoY + 108f);

        private Texture2D _logoClean;
        private Texture2D _logoBitten;
        private Texture2D _upperFangs;
        private Texture2D _lowerFangs;
        private Texture2D _eyes;
        private Texture2D _crimsonGlow;
        private Texture2D _bloodDrop;

        private GUIStyle _cachedHintStyle;
        private GUIStyle _cachedHintSource;

        private float _time;
        private float _hitstopTimer;
        private bool _hasBitten;
        private bool _biteImpactEventPending;
        private bool _eyesCuePending;
        private bool _eyesCueFired;
        private bool _skipping;
        private float _skipTimer;
        private float _shakeTimer;
        private float _flashAlpha;
        private float _whiteFlashAlpha;
        private float _shockwaveTimer;

        public bool IsFinished => _time >= TotalDuration || (_skipping && _skipTimer >= SkipFadeDuration);
        public bool CanSkip => !_skipping && _time >= SkipUnlockTime;
        public bool IsSkipping => _skipping;

        public void Initialize()
        {
            _logoClean = LoadSplashTex("splash_unity_logo");
            _logoBitten = LoadSplashTex("splash_unity_bitten");
            _upperFangs = LoadSplashTex("splash_fangs_upper");
            _lowerFangs = LoadSplashTex("splash_fangs_lower");
            _eyes = LoadSplashTex("splash_eyes");
            _crimsonGlow = LoadSplashTex("splash_crimson_glow");
            _bloodDrop = LandingArtCatalog.BloodDrop;

            _time = 0f;
            _hitstopTimer = 0f;
            _hasBitten = false;
            _biteImpactEventPending = false;
            _eyesCuePending = false;
            _eyesCueFired = false;
            _skipping = false;
            _skipTimer = 0f;
            _shakeTimer = 0f;
            _flashAlpha = 0f;
            _whiteFlashAlpha = 0f;
            _shockwaveTimer = -1f;
            _particleCount = 0;

            InitAmbientEmbers();
        }

        public void RequestSkip()
        {
            if (_skipping || _time < SkipUnlockTime) return;
            _skipping = true;
            _skipTimer = 0f;
        }

        public bool ConsumeBiteImpact()
        {
            if (!_biteImpactEventPending) return false;
            _biteImpactEventPending = false;
            return true;
        }

        public bool ConsumeEyesCue()
        {
            if (!_eyesCuePending) return false;
            _eyesCuePending = false;
            return true;
        }

        public void Update(float dt)
        {
            float step = Mathf.Min(0.05f, Mathf.Max(0f, dt));

            if (_skipping)
                _skipTimer += step;

            UpdateEmbers(step);

            // Micro-hitstop freezes violent impact motion briefly for visceral bite weight
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - step);
                if (_whiteFlashAlpha > 0f)
                    _whiteFlashAlpha = Mathf.Max(0f, _whiteFlashAlpha - step * 3.8f);
                return;
            }

            _time += step;

            if (!_eyesCueFired && _time >= EyesRevealTime)
            {
                _eyesCueFired = true;
                _eyesCuePending = true;
            }

            if (!_hasBitten && _time >= BiteImpactTime)
            {
                _hasBitten = true;
                _biteImpactEventPending = true;
                _hitstopTimer = HitstopDuration;
                _shakeTimer = 0.42f;
                _flashAlpha = 0.44f;
                _whiteFlashAlpha = 0.24f;
                _shockwaveTimer = 0f;
                SpawnBiteBloodBurst();
            }

            if (_shakeTimer > 0f)
                _shakeTimer = Mathf.Max(0f, _shakeTimer - step);

            if (_flashAlpha > 0f)
                _flashAlpha = Mathf.Max(0f, _flashAlpha - step * 1.45f);

            if (_whiteFlashAlpha > 0f)
                _whiteFlashAlpha = Mathf.Max(0f, _whiteFlashAlpha - step * 4.5f);

            if (_shockwaveTimer >= 0f)
            {
                _shockwaveTimer += step;
                if (_shockwaveTimer > 0.52f)
                    _shockwaveTimer = -1f;
            }

            UpdateParticles(step);
        }

        public void Draw(float uiW, float uiH, Texture2D whiteTex, Texture2D vignetteTex, GUIStyle hintStyle)
        {
            Color prev = GUI.color;

            // 1. Deep gothic obsidian-crimson backdrop (true #000000 on OLED displays)
            if (whiteTex != null)
            {
                GUI.color = CrimsonDisplayProfile.GetBackdropColor(BgColor);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
            }

            Rect stage = ComputeStageRect(uiW, uiH);

            // Multi-frequency decaying camera shake after fang impact
            float shakeX = 0f;
            float shakeY = 0f;
            if (_shakeTimer > 0f)
            {
                float sNorm = _shakeTimer / 0.42f;
                float mag = 10.5f * sNorm * sNorm;
                shakeX = (Mathf.Sin(_time * 96f) * 0.75f + Mathf.Cos(_time * 158f) * 0.25f) * mag;
                shakeY = (Mathf.Cos(_time * 118f) * 0.72f + Mathf.Sin(_time * 184f) * 0.28f) * mag * 0.85f;
            }

            // 2. Smooth radial crimson atmospheric glow
            DrawAtmosphericGlow(stage, shakeX * 0.35f, shakeY * 0.35f);

            // 3. 14 drifting crimson embers / dust motes
            DrawAmbientEmbers(stage, whiteTex);

            // 4. Unity logo (clean before bite, cracked & bleeding after bite)
            float logoAlpha = Mathf.Clamp01(_time / 0.62f);
            float introScale = Mathf.Lerp(0.93f, 1.00f, EaseOutCubic(Mathf.Clamp01(_time / 0.78f)));
            float recoilY = 0f;
            if (_hasBitten)
            {
                float sinceBite = Mathf.Max(0f, _time - BiteImpactTime);
                recoilY = Mathf.Exp(-sinceBite * 11f) * Mathf.Cos(sinceBite * 22f) * 5.8f;
            }

            float lw = LogoW * introScale;
            float lh = LogoH * introScale;
            float lx = LogoX + (LogoW - lw) * 0.5f + shakeX;
            float ly = LogoY + (LogoH - lh) * 0.5f + shakeY + recoilY;

            Texture2D activeLogo = _hasBitten && _logoBitten != null ? _logoBitten : _logoClean;
            if (activeLogo != null)
            {
                float dreadTint = (!_hasBitten && _time >= EyesRevealTime)
                    ? Mathf.Lerp(1f, 0.86f, Mathf.Clamp01((_time - EyesRevealTime) / 0.35f))
                    : 1f;
                GUI.color = new Color(dreadTint, dreadTint * 0.96f, dreadTint * 0.98f, logoAlpha);
                GUI.DrawTexture(RefToGui(stage, lx, ly, lw, lh), activeLogo, ScaleMode.StretchToFill);
            }

            // Subtle highlight sheen sweeping across the clean Unity logo
            if (!_hasBitten && _crimsonGlow != null && _time >= LogoSheenStart && _time <= LogoSheenEnd)
            {
                float u = (_time - LogoSheenStart) / (LogoSheenEnd - LogoSheenStart);
                float easeU = u * u * (3f - 2f * u);
                float sheenAlpha = Mathf.Sin(u * Mathf.PI) * 0.24f * logoAlpha;
                float sheenX = Mathf.Lerp(lx - 40f, lx + lw - 80f, easeU);
                GUI.color = new Color(1f, 0.94f, 0.97f, sheenAlpha);
                GUI.DrawTexture(RefToGui(stage, sheenX, ly - 10f, 130f, lh + 20f), _crimsonGlow, ScaleMode.StretchToFill);
            }

            // 5. Viscous organic blood drips oozing from all 4 puncture wounds
            if (_hasBitten)
            {
                DrawWoundBloodDrips(stage, shakeX, shakeY + recoilY, whiteTex);
            }

            // 6. Glowing crimson slit-pupil eyes opening in the darkness, then closing after withdrawal
            DrawVampireEyes(stage, shakeX * 0.45f, shakeY * 0.45f);

            // 7. Upper & lower fangs emerging -> anticipating -> snapping -> clenching -> withdrawing to alpha=0
            if (_time >= JawEmergeStart && _time <= JawRetractEndTime + 0.05f)
            {
                ComputeJawPositions(out float upperY, out float lowerY, out float jawAlpha);
                if (jawAlpha > 0.005f)
                {
                    GUI.color = new Color(1f, 1f, 1f, jawAlpha);
                    if (_upperFangs != null)
                    {
                        GUI.DrawTexture(
                            RefToGui(stage, JawCenterX - UpperW * 0.5f + shakeX, upperY + shakeY, UpperW, UpperH),
                            _upperFangs,
                            ScaleMode.StretchToFill);
                    }
                    if (_lowerFangs != null)
                    {
                        GUI.DrawTexture(
                            RefToGui(stage, JawCenterX - LowerW * 0.5f + shakeX, lowerY + shakeY, LowerW, LowerH),
                            _lowerFangs,
                            ScaleMode.StretchToFill);
                    }
                }
            }

            // 8. Expanding radial crimson shockwave ring on bite impact
            DrawImpactShockwave(stage, shakeX * 0.5f, shakeY * 0.5f);

            // 9. 48 varied blood particles (oriented streaks, droplets, fine flecks)
            if (whiteTex != null)
            {
                DrawBloodParticles(stage, whiteTex);
            }

            // 10. Peripheral gothic blood vignette framing
            if (vignetteTex != null)
            {
                float vigAlpha = _hasBitten
                    ? 0.42f + 0.16f * Mathf.Exp(-Mathf.Max(0f, _time - BiteImpactTime) * 2.2f)
                    : Mathf.Lerp(0.20f, 0.34f, Mathf.Clamp01(_time / EyesRevealTime));
                GUI.color = new Color(0.70f, 0.06f, 0.12f, vigAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), vignetteTex, ScaleMode.StretchToFill);
            }

            // 11. Impact flash (crisp white-crimson punch + lingering red glow)
            if (whiteTex != null)
            {
                if (_flashAlpha > 0.004f)
                {
                    GUI.color = new Color(0.86f, 0.07f, 0.16f, _flashAlpha);
                    GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
                }
                if (_whiteFlashAlpha > 0.004f)
                {
                    GUI.color = new Color(1f, 0.86f, 0.88f, _whiteFlashAlpha);
                    GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
                }
            }

            // 12. Subtle skip hint (zero per-frame GUIStyle allocation)
            if (CanSkip && hintStyle != null && _time < FadeOutStartTime)
            {
                EnsureHintStyle(hintStyle);
                float hintFadeIn = Mathf.Clamp01((_time - SkipUnlockTime) / 0.45f);
                float hintFadeOut = 1f - Mathf.Clamp01((_time - (FadeOutStartTime - 0.35f)) / 0.35f);
                float hintAlpha = hintFadeIn * hintFadeOut * 0.48f;
                if (hintAlpha > 0.01f)
                {
                    GUI.color = new Color(0.86f, 0.76f, 0.79f, hintAlpha);
                    string skipBtn = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "ESPACE";
                    string skipBtnEn = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "SPACE";
                    string skipBtnEs = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "ESPACIO";
                    string skipBtnDe = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "LEERTASTE";
                    string skipBtnIt = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "SPAZIO";
                    string skipBtnPt = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : "ESPACO";
                    GUI.Label(
                        Application.isMobilePlatform ? new Rect(uiW - 414f, uiH - 52f, 394f, 40f) : new Rect(uiW - 290f, uiH - 30f, 274f, 20f),
                        Application.isMobilePlatform ? CrimsonLoc.Pick6("Toucher pour passer", "Tap to skip", "Toca para omitir",
                            "Tippen zum Überspringen", "Tocca per saltare", "Toque para pular") :
                        CrimsonLoc.Pick6(
                            $"Cliquer ou [{skipBtn}] pour passer",
                            $"Click or [{skipBtnEn}] to skip",
                            $"Clic o [{skipBtnEs}] para omitir",
                            $"Klick oder [{skipBtnDe}] zum Uberspringen",
                            $"Clicca o [{skipBtnIt}] per saltare",
                            $"Clique ou [{skipBtnPt}] para pular"),
                        _cachedHintStyle);
                }
            }

            // 13. Smooth fade-out to #0d0305 (normal end OR rapid 0.20s skip fade)
            float fadeOutAlpha = ComputeFadeOutAlpha();
            if (fadeOutAlpha > 0.002f && whiteTex != null)
            {
                GUI.color = new Color(BgColor.r, BgColor.g, BgColor.b, fadeOutAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
            }

            GUI.color = prev;
        }

        private void EnsureHintStyle(GUIStyle source)
        {
            if (_cachedHintStyle != null && _cachedHintSource == source) return;
            _cachedHintSource = source;
            _cachedHintStyle = new GUIStyle(source)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = Application.isMobilePlatform ? 20 : 11
            };
        }

        private void DrawVampireEyes(Rect stage, float offX, float offY)
        {
            if (_eyes == null || _time < EyesRevealTime || _time > EyesCloseEndTime + 0.05f) return;

            float openU = Mathf.Clamp01((_time - EyesRevealTime) / 0.28f);
            float openEase = EaseOutCubic(openU);
            float scaleY = Mathf.Lerp(0.10f, 1.00f, openEase);
            float alpha = Mathf.Clamp01(openU * 1.45f);

            if (_time >= EyesCloseStartTime)
            {
                float closeU = Mathf.Clamp01((_time - EyesCloseStartTime) / (EyesCloseEndTime - EyesCloseStartTime));
                float closeEase = closeU * closeU;
                scaleY *= Mathf.Lerp(1.00f, 0.08f, closeEase);
                alpha *= 1f - closeEase;
            }

            if (alpha <= 0.008f) return;

            float pulse = 0.90f + 0.10f * Mathf.Sin(_time * 10.5f);
            float flare = openU < 1f ? Mathf.Sin(openU * Mathf.PI) * 0.25f : 0f;
            float eyesDrop = _time < BiteStartTime
                ? Mathf.Lerp(-8f, 0f, EaseOutCubic(Mathf.Clamp01((_time - EyesRevealTime) / (BiteStartTime - EyesRevealTime))))
                : 0f;

            float centerY = EyesY + eyesDrop + EyesH * 0.5f + offY;
            float drawH = EyesH * scaleY;

            if (_crimsonGlow != null)
            {
                GUI.color = new Color(0.95f, 0.10f, 0.22f, alpha * (0.24f + flare * 0.5f));
                GUI.DrawTexture(
                    RefToGui(stage, JawCenterX - 145f + offX, centerY - 46f, 290f, 92f),
                    _crimsonGlow,
                    ScaleMode.StretchToFill);
            }

            float bright = 1f + flare;
            GUI.color = new Color(bright, bright * 0.96f, bright * 0.96f, alpha * pulse);
            GUI.DrawTexture(
                RefToGui(stage, JawCenterX - EyesW * 0.5f + offX, centerY - drawH * 0.5f, EyesW, drawH),
                _eyes,
                ScaleMode.StretchToFill);
        }

        private void ComputeJawPositions(out float upperY, out float lowerY, out float alpha)
        {
            const float upperHiddenY = -164f;
            const float lowerHiddenY = 368f;
            const float upperOpenY = -16f;
            const float lowerOpenY = 266f;
            const float upperAnticY = -32f;
            const float lowerAnticY = 282f;

            if (_time < JawAnticipationStart)
            {
                float u = Mathf.Clamp01((_time - JawEmergeStart) / (JawAnticipationStart - JawEmergeStart));
                float ease = EaseOutCubic(u);
                upperY = Mathf.Lerp(upperHiddenY, upperOpenY, ease);
                lowerY = Mathf.Lerp(lowerHiddenY, lowerOpenY, ease);
                alpha = Mathf.Clamp01(u * 2.1f);
                return;
            }

            if (_time < BiteStartTime)
            {
                float u = Mathf.Clamp01((_time - JawAnticipationStart) / (BiteStartTime - JawAnticipationStart));
                float ease = u * u * (3f - 2f * u);
                upperY = Mathf.Lerp(upperOpenY, upperAnticY, ease);
                lowerY = Mathf.Lerp(lowerOpenY, lowerAnticY, ease);
                alpha = 1f;
                return;
            }

            if (_time < BiteImpactTime)
            {
                float u = Mathf.Clamp01((_time - BiteStartTime) / (BiteImpactTime - BiteStartTime));
                float snap = u * u * u * u;
                upperY = Mathf.Lerp(upperAnticY, UpperBiteY, snap);
                lowerY = Mathf.Lerp(lowerAnticY, LowerBiteY, snap);
                alpha = 1f;
                return;
            }

            if (_time < HoldEndTime)
            {
                float tremor = Mathf.Sin(_time * 82f) * 1.45f;
                upperY = UpperBiteY + tremor;
                lowerY = LowerBiteY - tremor;
                alpha = 1f;
                return;
            }

            float relU = Mathf.Clamp01((_time - HoldEndTime) / (JawRetractEndTime - HoldEndTime));
            float posEase = relU * relU * (3f - 2f * relU);
            float fadeEase = Mathf.Clamp01((relU - 0.12f) / 0.88f);
            upperY = Mathf.Lerp(UpperBiteY, upperHiddenY + 26f, posEase);
            lowerY = Mathf.Lerp(LowerBiteY, lowerHiddenY - 22f, posEase);
            alpha = 1f - fadeEase * fadeEase;
        }

        private float ComputeFadeOutAlpha()
        {
            float normalFade = 0f;
            if (_time >= FadeOutStartTime)
            {
                float t = Mathf.Clamp01((_time - FadeOutStartTime) / (TotalDuration - FadeOutStartTime));
                normalFade = t * t * (3f - 2f * t);
            }

            float skipFade = 0f;
            if (_skipping)
            {
                float s = Mathf.Clamp01(_skipTimer / SkipFadeDuration);
                skipFade = s * s * (3f - 2f * s);
            }

            return Mathf.Max(normalFade, skipFade);
        }

        private static Rect ComputeStageRect(float uiW, float uiH)
        {
            if (uiW <= 1f || uiH <= 1f)
                return new Rect(0f, 0f, Mathf.Max(1f, uiW), Mathf.Max(1f, uiH));

            float targetAspect = RefW / RefH;
            float screenAspect = uiW / uiH;
            if (screenAspect > targetAspect)
            {
                float h = uiH;
                float w = h * targetAspect;
                return new Rect((uiW - w) * 0.5f, 0f, w, h);
            }
            else
            {
                float w = uiW;
                float h = w / targetAspect;
                return new Rect(0f, (uiH - h) * 0.5f, w, h);
            }
        }

        private static Rect RefToGui(Rect stage, float rx, float ry, float rw, float rh)
        {
            float sx = stage.width / RefW;
            float sy = stage.height / RefH;
            return new Rect(stage.x + rx * sx, stage.y + ry * sy, rw * sx, rh * sy);
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private static float NextRand01(ref int seed)
        {
            seed = (seed * 1103515245 + 12345) & 0x7fffffff;
            return (seed & 0x3ff) / 1023f;
        }

        private static Texture2D LoadSplashTex(string name)
        {
            Texture2D tex = PixelArtCache.LoadArtTex("Splash/" + name);
            if (tex == null)
                tex = Resources.Load<Texture2D>("GothicArt/Splash/" + name);
            return tex;
        }
    }
}
