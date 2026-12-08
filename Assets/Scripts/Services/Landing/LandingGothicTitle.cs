using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the living gothic title crest ("Vampire Ascension") in 1024x550 reference space:
    /// - Ample smooth levitation + vampiric double-beat heartbeat zoom &amp; pulsing dark-crimson halo
    /// - Very light nocturnal mist ribbons drifting behind and grazing the lower crest scrolls
    /// - Rising crimson-gold embers &amp; pale lunar dust motes (back + front depth layers)
    /// - Articulated bat-skull wings with continuous slow breathing and periodic twitch-flap
    /// - Alpha-masked diagonal moonlight-and-crimson light sheen sweeping across the letters &amp; iron frame
    /// - Incandescent pulsing ruby skull eyes with occasional intense awakening flare
    /// - Alternating pixel-art 4-point sparkles on both side rubies &amp; bottom fleur-de-lis shield
    /// - Repeating animated crimson blood drips
    /// </summary>
    public sealed class LandingGothicTitle
    {
        public readonly struct DripParams
        {
            public readonly float CycleDuration;
            public readonly float PhaseOffset;
            public readonly float MaxStrandLen;
            public readonly float FallDistance;
            public readonly float Scale;

            public DripParams(float cycleDuration, float phaseOffset, float maxStrandLen, float fallDistance, float scale)
            {
                CycleDuration = cycleDuration;
                PhaseOffset = phaseOffset;
                MaxStrandLen = maxStrandLen;
                FallDistance = fallDistance;
                Scale = scale;
            }
        }

        public struct DripFrameState
        {
            public bool ShowStrand;
            public float StrandLen;
            public float StrandAlpha;
            public bool ShowDrop;
            public float DropOffsetY;
            public float DropScaleX;
            public float DropScaleY;
            public float DropAlpha;
        }

        public struct TitleMotionState
        {
            public float FloatOffsetY;
            public float HeartbeatPulse;
            public float HeartbeatScale;
            public float HaloBreath;
            public float WingFlexDeg;
            public float WingTwitchAmount;
            public float SheenProgress;
            public float EyeGlowAlpha;
            public float EyeFlare;
            public float LeftRubySparkle;
            public float RightRubySparkle;
            public float FleurSparklePrimary;
            public float FleurSparkleSecondary;
        }

        // Exact landmark coordinates in 540x226 top-down crest space
        public static readonly Vector2 LeftWingPivot = new Vector2(250f, 39f);
        public static readonly Vector2 RightWingPivot = new Vector2(290f, 39f);
        public static readonly Vector2 LeftSkullEye = new Vector2(262.5f, 47.0f);
        public static readonly Vector2 RightSkullEye = new Vector2(275.0f, 47.0f);
        public static readonly Vector2 LeftRubyPos = new Vector2(13.5f, 106.5f);
        public static readonly Vector2 RightRubyPos = new Vector2(529.0f, 106.5f);
        public static readonly Vector2 FleurSparkleA = new Vector2(269.7f, 166.5f);
        public static readonly Vector2 FleurSparkleB = new Vector2(262.5f, 181.5f);

        private static readonly Color CrimsonBorder = CatalogColors.Hex("#42050c");
        private static readonly Color CrimsonCore = CatalogColors.Hex("#a81020");
        private static readonly Color CrimsonHighlight = CatalogColors.Hex("#d41c2c");

        // 8 drips matching LandingArtCatalog.DripAnchors: V, m, p, r, A, c, s, n
        public static readonly DripParams[] Drips =
        {
            new DripParams(3.4f, 0.25f, 18f, 48f, 0.88f), // V (117, 147)
            new DripParams(4.1f, 1.75f, 15f, 42f, 0.74f), // m (186, 149)
            new DripParams(3.7f, 2.95f, 18f, 46f, 0.82f), // p (216, 163)
            new DripParams(3.1f, 1.05f, 20f, 52f, 0.90f), // r (263, 148)
            new DripParams(4.3f, 2.30f, 19f, 48f, 0.86f), // A (341, 152)
            new DripParams(3.5f, 0.55f, 16f, 44f, 0.78f), // c (388, 148)
            new DripParams(3.9f, 3.15f, 15f, 44f, 0.76f), // s (431, 148)
            new DripParams(3.3f, 2.05f, 19f, 52f, 0.88f)  // n (525, 148)
        };

        private float _time;

        public void Reset()
        {
            _time = 0f;
        }

        public void Update(float dt)
        {
            _time += Mathf.Min(0.06f, Mathf.Max(0f, dt));
        }

        public static float ComputeFloatOffsetY(float time)
        {
            return Mathf.Sin(time * 1.45f) * 3.35f + Mathf.Sin(time * 2.90f + 0.7f) * 0.45f;
        }

        public static TitleMotionState EvaluateMotion(float time)
        {
            TitleMotionState m = default;

            // 1. Smooth levitation (reduced 30% amplitude for a calmer, weightier float)
            m.FloatOffsetY = ComputeFloatOffsetY(time);

            // 2. Subtle vampiric double-beat heartbeat (softer, less bouncy 3.10s cycle)
            float hbPhase = Mathf.Repeat(time / 3.10f, 1f);
            float beat1 = EvalPulseBell(hbPhase, 0.00f, 0.09f, 0.24f);
            float beat2 = EvalPulseBell(hbPhase, 0.22f, 0.32f, 0.49f) * 0.58f;
            m.HeartbeatPulse = Mathf.Clamp01(Mathf.Max(beat1, beat2));
            m.HeartbeatScale = 1f + 0.0065f * m.HeartbeatPulse;
            m.HaloBreath = 0.5f + 0.5f * Mathf.Sin(time * 1.35f);

            // 3. Bat wings: continuous lagged breathing + periodic double-twitch flap every 4.6s
            float wingBreath = Mathf.Sin(time * 1.45f - 0.55f) * 2.2f;
            float twitchPhase = Mathf.Repeat((time + 1.4f) / 4.60f, 1f);
            float twitchDeg = 0f;
            float twitchAmt = 0f;
            if (twitchPhase < 0.19f)
            {
                float u = twitchPhase / 0.19f; // 0.87s snappy double-beat flap
                if (u < 0.28f)
                {
                    float s = u / 0.28f;
                    twitchDeg = Mathf.Sin(s * Mathf.PI * 0.5f) * 6.0f;
                }
                else if (u < 0.52f)
                {
                    float s = (u - 0.28f) / 0.24f;
                    twitchDeg = Mathf.Lerp(6.0f, -1.8f, s * s * (3f - 2f * s));
                }
                else if (u < 0.76f)
                {
                    float s = (u - 0.52f) / 0.24f;
                    twitchDeg = Mathf.Lerp(-1.8f, 3.4f, s * s * (3f - 2f * s));
                }
                else
                {
                    float s = (u - 0.76f) / 0.24f;
                    twitchDeg = Mathf.Lerp(3.4f, 0f, s * s * (3f - 2f * s));
                }
                twitchAmt = Mathf.Sin(u * Mathf.PI);
            }
            m.WingFlexDeg = wingBreath + twitchDeg;
            m.WingTwitchAmount = twitchAmt;

            // 4. Diagonal silver-crimson light sheen every 4.2s (sweeps over 1.25s)
            float sheenCycle = Mathf.Repeat((time + 0.55f) / 4.20f, 1f);
            float sweepFrac = 1.25f / 4.20f;
            m.SheenProgress = sheenCycle < sweepFrac ? (sheenCycle / sweepFrac) : -1f;

            // 5. Incandescent skull eyes: steady smoldering pulse + occasional sharp awakening flare
            float eyeSmolder = 0.52f + 0.22f * Mathf.Sin(time * 2.4f) + 0.20f * m.HeartbeatPulse;
            float flareCycle = Mathf.Repeat((time + 1.35f) / 4.60f, 1f);
            float flare = EvalPulseBell(flareCycle, 0.00f, 0.045f, 0.15f);
            m.EyeGlowAlpha = Mathf.Clamp01(eyeSmolder + 0.35f * flare);
            m.EyeFlare = flare;

            // 6. Alternating sparkles on left & right rubies + subtle fleur-de-lis glints
            float leftCycle = Mathf.Repeat((time + 0.30f) / 3.40f, 1f);
            float rightCycle = Mathf.Repeat((time + 2.05f) / 3.40f, 1f);
            float leftSheenBoost = m.SheenProgress > 0f ? EvalPulseBell(m.SheenProgress, 0.02f, 0.12f, 0.24f) : 0f;
            float rightSheenBoost = m.SheenProgress > 0f ? EvalPulseBell(m.SheenProgress, 0.78f, 0.88f, 0.98f) : 0f;
            m.LeftRubySparkle = Mathf.Clamp01(Mathf.Max(EvalSparklePeak(leftCycle, 0.30f), leftSheenBoost));
            m.RightRubySparkle = Mathf.Clamp01(Mathf.Max(EvalSparklePeak(rightCycle, 0.30f), rightSheenBoost));

            float fleurCycleA = Mathf.Repeat((time + 1.15f) / 3.90f, 1f);
            float fleurCycleB = Mathf.Repeat((time + 3.05f) / 3.90f, 1f);
            float fleurSheenBoost = m.SheenProgress > 0f ? EvalPulseBell(m.SheenProgress, 0.42f, 0.52f, 0.64f) * 0.85f : 0f;
            m.FleurSparklePrimary = Mathf.Clamp01(Mathf.Max(EvalSparklePeak(fleurCycleA, 0.28f) * 0.85f, fleurSheenBoost));
            m.FleurSparkleSecondary = Mathf.Clamp01(EvalSparklePeak(fleurCycleB, 0.25f) * 0.65f);

            return m;
        }

        public static Rect ComputeScaledCrestRefRect(TitleMotionState m)
        {
            Rect tr = LandingArtCatalog.TitleRect;
            float cx = tr.x + tr.width * 0.5f;
            float cy = tr.y + tr.height * 0.5f + m.FloatOffsetY;
            float w = tr.width * m.HeartbeatScale;
            float h = tr.height * m.HeartbeatScale;
            return new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
        }

        public static Vector2 CrestLocalToRef(Rect scaledCrestRef, Vector2 localPos)
        {
            Rect tr = LandingArtCatalog.TitleRect;
            float u = localPos.x / tr.width;
            float v = localPos.y / tr.height;
            return new Vector2(
                scaledCrestRef.x + u * scaledCrestRef.width,
                scaledCrestRef.y + v * scaledCrestRef.height);
        }

        public static DripFrameState EvaluateDrip(int index, float time)
        {
            DripParams d = Drips[index];
            float phase = Mathf.Repeat((time + d.PhaseOffset) / d.CycleDuration, 1f);
            DripFrameState state = default;

            if (phase < 0.24f)
            {
                float u = phase / 0.24f;
                float ease = 1f - (1f - u) * (1f - u);
                state.ShowDrop = true;
                state.DropScaleX = d.Scale * (0.48f + 0.44f * ease);
                state.DropScaleY = d.Scale * (0.42f + 0.50f * ease);
                state.DropOffsetY = 2f * ease;
                state.DropAlpha = 0.25f + 0.72f * ease;
            }
            else if (phase < 0.62f)
            {
                float u = (phase - 0.24f) / 0.38f;
                float stretch = u * u * (3f - 2f * u);
                float len = d.MaxStrandLen * stretch;

                state.ShowStrand = len > 0.5f;
                state.StrandLen = len + 2f;
                state.StrandAlpha = 0.95f;

                state.ShowDrop = true;
                state.DropScaleX = d.Scale * (0.92f + 0.12f * stretch);
                state.DropScaleY = d.Scale * (0.92f + 0.18f * stretch);
                state.DropOffsetY = len;
                state.DropAlpha = 0.98f;
            }
            else if (phase < 0.94f)
            {
                float u = (phase - 0.62f) / 0.32f;
                float retract = Mathf.Clamp01(1f - u * 2.3f);
                if (retract > 0.03f)
                {
                    state.ShowStrand = true;
                    state.StrandLen = d.MaxStrandLen * 0.52f * retract;
                    state.StrandAlpha = 0.82f * retract;
                }

                state.ShowDrop = true;
                state.DropOffsetY = d.MaxStrandLen + d.FallDistance * (u * u);
                state.DropScaleX = d.Scale * (0.96f - 0.16f * u);
                state.DropScaleY = d.Scale * (1.06f + 0.22f * u);
                state.DropAlpha = u < 0.72f ? 0.98f : Mathf.Clamp01((1f - u) / 0.28f) * 0.98f;
            }

            return state;
        }

        public void Draw(Rect stage, Texture2D whiteTex)
        {
            LandingGothicTitleFx.EnsureAssets();

            Color prevColor = GUI.color;
            Matrix4x4 prevMatrix = GUI.matrix;

            TitleMotionState m = EvaluateMotion(_time);
            Rect crestRef = ComputeScaledCrestRefRect(m);
            Rect crestGui = LandingArtCatalog.RefToGui(stage, crestRef);

            // 1. Breathing dark-crimson heartbeat halo behind the crest
            DrawHeartbeatHalo(stage, crestRef, m);

            // 2. Very light nocturnal mist ribbons behind the plaque (in front of full moon)
            DrawMistLayer(stage, false);

            // 3. Back layer rising crimson embers & lunar dust
            DrawEmberLayer(stage, whiteTex, false);

            // 4. Existing repeating crimson blood drips behind/under letter bottoms
            DrawAnimatedLetterDrips(stage, m.FloatOffsetY, whiteTex);

            // 5. Articulated bat wings + gothic title body
            if (LandingGothicTitleFx.HasSplitWings)
            {
                DrawArticulatedWing(stage, crestRef, crestGui, LandingGothicTitleFx.LeftWingTex, LeftWingPivot, m.WingFlexDeg);
                DrawArticulatedWing(stage, crestRef, crestGui, LandingGothicTitleFx.RightWingTex, RightWingPivot, -m.WingFlexDeg);

                Texture2D bodyTex = LandingGothicTitleFx.BodyTex;
                if (bodyTex != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(crestGui, bodyTex, ScaleMode.StretchToFill);
                }
            }
            else
            {
                Texture2D crestTex = LandingArtCatalog.TitleCrest;
                if (crestTex != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(crestGui, crestTex, ScaleMode.StretchToFill);
                }
            }

            // 6. Alpha-masked diagonal moonlight-and-crimson sheen sweeping across lettering & iron frame
            if (m.SheenProgress > 0f && m.SheenProgress < 1f)
            {
                Texture2D sheenTex = LandingGothicTitleFx.GetUpdatedSheenTexture(m.SheenProgress);
                if (sheenTex != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(crestGui, sheenTex, ScaleMode.StretchToFill);
                }
            }

            // 7. Incandescent ruby eyes on top bat-skull
            DrawSkullEyes(stage, crestRef, m, whiteTex);

            // 8. Pixel-art sparkles on both side rubies & bottom fleur-de-lis shield
            DrawCrestSparkles(stage, crestRef, m);

            // 9. Front layer rising embers & lunar dust
            DrawEmberLayer(stage, whiteTex, true);

            // 10. Ultra-light foreground mist ribbon grazing lower wrought-iron edge
            DrawMistLayer(stage, true);

            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        private static void DrawHeartbeatHalo(Rect stage, Rect crestRef, TitleMotionState m)
        {
            Texture2D haloTex = LandingGothicTitleFx.HaloTex;
            if (haloTex == null) return;

            float expand = 1f + 0.035f * m.HaloBreath + 0.055f * m.HeartbeatPulse;
            float hw = 590f * expand;
            float hh = 210f * expand;
            float cx = crestRef.x + crestRef.width * 0.5f;
            float cy = crestRef.y + crestRef.height * 0.48f;

            // Outer deep burgundy aura
            float outerAlpha = 0.17f + 0.07f * m.HaloBreath + 0.14f * m.HeartbeatPulse;
            GUI.color = new Color(0.62f, 0.05f, 0.13f, outerAlpha);
            GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, cx - hw * 0.5f, cy - hh * 0.5f, hw, hh), haloTex, ScaleMode.StretchToFill);

            // Inner warmer crimson pulse right behind the lettering plaque
            float iw = 470f * (1f + 0.06f * m.HeartbeatPulse);
            float ih = 128f * (1f + 0.06f * m.HeartbeatPulse);
            float innerAlpha = 0.08f + 0.12f * m.HeartbeatPulse;
            GUI.color = new Color(0.88f, 0.10f, 0.20f, innerAlpha);
            GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, cx - iw * 0.5f, cy - ih * 0.5f, iw, ih), haloTex, ScaleMode.StretchToFill);
        }

        private static void DrawArticulatedWing(
            Rect stage, Rect crestRef, Rect crestGui, Texture2D wingTex, Vector2 localPivot, float angleDeg)
        {
            if (wingTex == null) return;

            Matrix4x4 prev = GUI.matrix;
            Vector2 refPivot = CrestLocalToRef(crestRef, localPivot);
            Rect pivotGui = LandingArtCatalog.RefToGui(stage, refPivot.x, refPivot.y, 0f, 0f);
            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(pivotGui.x, pivotGui.y));

            GUI.color = Color.white;
            GUI.DrawTexture(crestGui, wingTex, ScaleMode.StretchToFill);
            GUI.matrix = prev;
        }

        private static void DrawSkullEyes(Rect stage, Rect crestRef, TitleMotionState m, Texture2D whiteTex)
        {
            Texture2D glowTex = LandingGothicTitleFx.EyeGlowTex;
            DrawSingleSkullEye(stage, CrestLocalToRef(crestRef, LeftSkullEye), m, glowTex, whiteTex);
            DrawSingleSkullEye(stage, CrestLocalToRef(crestRef, RightSkullEye), m, glowTex, whiteTex);
        }

        private static void DrawSingleSkullEye(
            Rect stage, Vector2 refCenter, TitleMotionState m, Texture2D glowTex, Texture2D whiteTex)
        {
            float flareBoost = 1f + 0.55f * m.EyeFlare;

            // 1. Soft crimson outer ember halo
            if (glowTex != null)
            {
                float gw = 14f * flareBoost;
                float gh = 11f * flareBoost;
                GUI.color = new Color(0.98f, 0.08f, 0.20f, (0.34f + 0.36f * m.EyeGlowAlpha) * Mathf.Clamp01(0.85f + 0.4f * m.EyeFlare));
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, refCenter.x - gw * 0.5f, refCenter.y - gh * 0.5f, gw, gh),
                    glowTex, ScaleMode.StretchToFill);
            }

            // 2. Bright ruby core filling the socket
            if (glowTex != null)
            {
                float cw = 6.5f * (1f + 0.25f * m.EyeFlare);
                float ch = 5.0f * (1f + 0.22f * m.EyeFlare);
                GUI.color = new Color(1.0f, 0.24f, 0.34f, 0.72f + 0.28f * m.EyeGlowAlpha);
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, refCenter.x - cw * 0.5f, refCenter.y - ch * 0.5f, cw, ch),
                    glowTex, ScaleMode.StretchToFill);
            }

            // 3. Crisp pixel pinpoint hot spark
            if (whiteTex != null)
            {
                float pw = 2.1f + 0.9f * m.EyeFlare;
                float ph = 1.7f + 0.6f * m.EyeFlare;
                GUI.color = new Color(1.0f, 0.84f + 0.14f * m.EyeFlare, 0.88f + 0.10f * m.EyeFlare, 0.65f + 0.35f * m.EyeGlowAlpha);
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, refCenter.x - pw * 0.5f, refCenter.y - ph * 0.5f, pw, ph),
                    whiteTex);

                // Brief razor horizontal crimson glint streak when the skull flares awake
                if (m.EyeFlare > 0.08f)
                {
                    float sw = 13f * m.EyeFlare;
                    float sh = 1.4f;
                    GUI.color = new Color(1.0f, 0.55f, 0.65f, 0.78f * m.EyeFlare);
                    GUI.DrawTexture(
                        LandingArtCatalog.RefToGui(stage, refCenter.x - sw * 0.5f, refCenter.y - sh * 0.5f, sw, sh),
                        whiteTex);
                }
            }
        }

        private static void DrawCrestSparkles(Rect stage, Rect crestRef, TitleMotionState m)
        {
            Texture2D spTex = LandingGothicTitleFx.SparkleTex;
            Texture2D glowTex = LandingGothicTitleFx.EyeGlowTex;
            if (spTex == null) return;

            // Left & right diamond crimson rubies
            DrawRubySparkle(stage, CrestLocalToRef(crestRef, LeftRubyPos), m.LeftRubySparkle, spTex, glowTex);
            DrawRubySparkle(stage, CrestLocalToRef(crestRef, RightRubyPos), m.RightRubySparkle, spTex, glowTex);

            // Subtle silver-moonlight glint on the bottom fleur-de-lis shield
            DrawSilverSparkle(stage, CrestLocalToRef(crestRef, FleurSparkleA), m.FleurSparklePrimary, 14f, spTex, glowTex);
            DrawSilverSparkle(stage, CrestLocalToRef(crestRef, FleurSparkleB), m.FleurSparkleSecondary, 11f, spTex, glowTex);
        }

        private static void DrawRubySparkle(
            Rect stage, Vector2 refCenter, float intensity, Texture2D spTex, Texture2D glowTex)
        {
            // Subtle persistent ruby gem glow so both diamonds always feel alive
            if (glowTex != null)
            {
                float gw = 11f + 7f * intensity;
                GUI.color = new Color(0.96f, 0.14f, 0.28f, 0.20f + 0.45f * intensity);
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, refCenter.x - gw * 0.5f, refCenter.y - gw * 0.5f, gw, gw),
                    glowTex, ScaleMode.StretchToFill);
            }

            if (intensity <= 0.02f) return;

            float sz = 10f + 9f * intensity;
            GUI.color = new Color(1.0f, 0.88f, 0.92f, intensity);
            GUI.DrawTexture(
                LandingArtCatalog.RefToGui(stage, refCenter.x - sz * 0.5f, refCenter.y - sz * 0.5f, sz, sz),
                spTex, ScaleMode.StretchToFill);
        }

        private static void DrawSilverSparkle(
            Rect stage, Vector2 refCenter, float intensity, float maxSize, Texture2D spTex, Texture2D glowTex)
        {
            if (intensity <= 0.02f) return;

            if (glowTex != null)
            {
                float gw = maxSize * 1.1f;
                GUI.color = new Color(0.84f, 0.90f, 1.0f, 0.28f * intensity);
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, refCenter.x - gw * 0.5f, refCenter.y - gw * 0.5f, gw, gw),
                    glowTex, ScaleMode.StretchToFill);
            }

            float sz = maxSize * (0.45f + 0.55f * intensity);
            GUI.color = new Color(0.95f, 0.97f, 1.0f, 0.92f * intensity);
            GUI.DrawTexture(
                LandingArtCatalog.RefToGui(stage, refCenter.x - sz * 0.5f, refCenter.y - sz * 0.5f, sz, sz),
                spTex, ScaleMode.StretchToFill);
        }

        private void DrawEmberLayer(Rect stage, Texture2D whiteTex, bool inFront)
        {
            if (whiteTex == null) return;
            Texture2D glowTex = LandingGothicTitleFx.EyeGlowTex;

            for (int i = 0; i < LandingGothicTitleFx.Particles.Length; i++)
            {
                if (LandingGothicTitleFx.Particles[i].InFront != inFront) continue;
                LandingGothicTitleFx.EmberFrameState p = LandingGothicTitleFx.EvaluateParticle(i, _time);
                if (p.Alpha <= 0.02f) continue;

                // Tiny soft halo around warm crimson embers
                if (glowTex != null && LandingGothicTitleFx.Particles[i].IsEmber)
                {
                    float hs = p.Size * 3.4f;
                    GUI.color = new Color(p.Color.r, p.Color.g * 0.45f, p.Color.b * 0.35f, p.Alpha * 0.34f);
                    GUI.DrawTexture(
                        LandingArtCatalog.RefToGui(stage, p.X - hs * 0.5f, p.Y - hs * 0.5f, hs, hs),
                        glowTex, ScaleMode.StretchToFill);
                }

                // Crisp pixel speck core
                GUI.color = p.Color;
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size),
                    whiteTex);
            }
        }

        private void DrawMistLayer(Rect stage, bool inFront)
        {
            Texture2D mistTex = LandingGothicTitleFx.MistTex;
            if (mistTex == null) return;

            for (int i = 0; i < LandingGothicTitleFx.MistCount; i++)
            {
                LandingGothicTitleFx.MistRibbonState r = LandingGothicTitleFx.EvaluateMist(i, _time);
                if (r.InFront != inFront || r.Color.a <= 0.004f) continue;

                GUI.color = r.Color;
                GUI.DrawTexture(
                    LandingArtCatalog.RefToGui(stage, r.X, r.Y, r.Width, r.Height),
                    mistTex, ScaleMode.StretchToFill);
            }
        }

        private void DrawAnimatedLetterDrips(Rect stage, float titleDy, Texture2D whiteTex)
        {
            Texture2D dropTex = LandingArtCatalog.BloodDrop;
            LandingArtCatalog.DripAnchor[] anchors = LandingArtCatalog.DripAnchors;
            int count = Mathf.Min(anchors.Length, Drips.Length);

            for (int i = 0; i < count; i++)
            {
                LandingArtCatalog.DripAnchor a = anchors[i];
                DripFrameState st = EvaluateDrip(i, _time);

                float ax = a.X;
                float ay = a.Y + titleDy;

                if (st.ShowStrand && whiteTex != null && st.StrandLen > 0.5f)
                {
                    GUI.color = new Color(CrimsonBorder.r, CrimsonBorder.g, CrimsonBorder.b, st.StrandAlpha * 0.92f);
                    GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 2f, ay, 4f, st.StrandLen), whiteTex);

                    GUI.color = new Color(CrimsonCore.r, CrimsonCore.g, CrimsonCore.b, st.StrandAlpha);
                    GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 1f, ay, 2f, st.StrandLen), whiteTex);

                    if (st.StrandLen > 3f)
                    {
                        GUI.color = new Color(CrimsonHighlight.r, CrimsonHighlight.g, CrimsonHighlight.b, st.StrandAlpha * 0.85f);
                        GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 1f, ay + 1f, 1f, st.StrandLen - 2f), whiteTex);
                    }
                }

                if (st.ShowDrop && st.DropAlpha > 0.01f)
                {
                    float dw = LandingArtCatalog.BloodDropW * st.DropScaleX;
                    float dh = LandingArtCatalog.BloodDropH * st.DropScaleY;
                    Rect dr = LandingArtCatalog.RefToGui(stage, ax - dw * 0.5f, ay + st.DropOffsetY - dh * 0.22f, dw, dh);
                    if (dropTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, st.DropAlpha);
                        GUI.DrawTexture(dr, dropTex, ScaleMode.StretchToFill);
                    }
                    else if (whiteTex != null)
                    {
                        GUI.color = new Color(CrimsonCore.r, CrimsonCore.g, CrimsonCore.b, st.DropAlpha);
                        GUI.DrawTexture(dr, whiteTex);
                    }
                }
            }
        }

        private static float EvalPulseBell(float x, float start, float peak, float end)
        {
            if (x <= start || x >= end) return 0f;
            if (x <= peak)
            {
                float u = (x - start) / Mathf.Max(0.0001f, peak - start);
                return u * u * (3f - 2f * u);
            }
            else
            {
                float u = (x - peak) / Mathf.Max(0.0001f, end - peak);
                float inv = 1f - u;
                return inv * inv;
            }
        }

        private static float EvalSparklePeak(float phase, float activeDuration)
        {
            if (phase >= activeDuration) return 0f;
            float u = phase / activeDuration;
            float bell = Mathf.Sin(u * Mathf.PI);
            return bell * bell;
        }
    }
}
