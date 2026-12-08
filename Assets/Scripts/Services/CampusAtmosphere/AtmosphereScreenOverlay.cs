using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Screen-space GUI overlay: vignette, Blood Moon edge glow, crimson flash.</summary>
    internal sealed class AtmosphereScreenOverlay
    {
        private readonly AtmosphereContext _ctx;

        // Cached GUI overlay textures
        private Texture2D _edgeGlowTex;
        private Texture2D _chronoRingTex;
        private Texture2D _frostEdgeTex;
        private Texture2D _etherFilamentTex;
        private Texture2D _flatWhiteTex;

        public AtmosphereScreenOverlay(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        public void DrawScreenOverlay(
            bool bloodMoonActive,
            float crimsonFlashAlpha,
            int lunarSealStage = 0,
            bool eternalNight = false,
            int nightPhase = 0,
            bool solarWarning = false,
            bool holyWarning = false,
            bool invisActive = false,
            bool slowMoActive = false,
            bool freezeActive = false,
            float slowMoClockPulse = 0f,
            float victoryMoonAwakenIntensity = 0f,
            float invisTimeLeft = 0f,
            float slowMoTimeLeft = 0f,
            float freezeTimeLeft = 0f,
            float victoryDaylightIntensity = 0f,
            int morganaEclipsePhase = 0,
            float morganaEclipseIntensity = 0f,
            Color? morganaEclipseTint = null)
        {
            EnsureOverlayTextures();

            Color prevColor = GUI.color;
            Rect fullScreen = new Rect(0f, 0f, Screen.width, Screen.height);
            // Sur ecran Ultrawide (21:9 / 32:9), dilate legerement la largeur des halos radiaux pour eviter l'ecrasement ovale
            float aspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
            float uwOverscanX = aspect > 1.95f ? Screen.width * Mathf.Clamp01((aspect - 1.95f) / 1.8f) * 0.08f : 0f;
            Rect edgeScreen = new Rect(-uwOverscanX, 0f, Screen.width + uwOverscanX * 2f, Screen.height);
            float linearOverlayScale = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.88f : 1.0f;
            float ovScale = CrimsonVfxSettings.OverlayIntensity;
            float flashScale = CrimsonVfxSettings.FlashIntensity;
            bool decorativeVfx = CrimsonVfxSettings.DecorativeFxEnabled;

            // 0. Teinte progressive des Sceaux Lunaires -> Nuit Eternelle (halo indigo-cramoisi serein)
            if (decorativeVfx && eternalNight && _flatWhiteTex != null)
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f);
                GUI.color = new Color(0.16f, 0.06f, 0.28f, (0.14f + 0.04f * shimmer) * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.75f, 0.58f, 0.96f, (0.18f + 0.07f * shimmer) * ovScale);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }
            else if (decorativeVfx && lunarSealStage > 0 && _flatWhiteTex != null)
            {
                float stageT = Mathf.Clamp01(lunarSealStage / 5f);
                GUI.color = new Color(0.20f, 0.03f, 0.18f, 0.05f * stageT * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // 0b. Teinte subtile de Pre-Aube (lueur ambre/rose sur les bords a partir de 4h / Pre-Aube)
            if (decorativeVfx && !eternalNight && nightPhase >= 2 && _edgeGlowTex != null)
            {
                float dawnAlpha = (nightPhase >= 3 ? 0.16f : 0.07f) * ovScale;
                GUI.color = new Color(0.95f, 0.52f, 0.24f, dawnAlpha);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 0c. Alerte visuelle projecteur solaire ou eau benite (toujours lisible en gameplay)
            if (solarWarning && _edgeGlowTex != null)
            {
                float sp = (0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f)) * Mathf.Max(0.55f, ovScale);
                GUI.color = new Color(1f, 0.88f, 0.30f, sp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
            if (holyWarning && _edgeGlowTex != null)
            {
                float hp = (0.26f + 0.14f * Mathf.Sin(Time.unscaledTime * 12f)) * Mathf.Max(0.55f, ovScale);
                GUI.color = new Color(0.32f, 0.82f, 1f, hp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 1. Subtle atmospheric gothic vignette (adapte Ultrawide + espace Lineaire / OLED)
            Texture2D vig = VfxSpriteAtlas.GetVignetteTexture();
            if (vig != null && decorativeVfx)
            {
                float vigAlpha = Mathf.Clamp01(Mathf.Lerp(0.56f, 0.72f, _ctx.BloodMoonBlend) * ovScale * linearOverlayScale);
                GUI.color = new Color(1f, 1f, 1f, vigAlpha);
                GUI.DrawTexture(edgeScreen, vig, ScaleMode.StretchToFill);
            }

            // 2. Blood Moon pulsing crimson edge glow + light blood tint
            float moonIntensity = bloodMoonActive ? Mathf.Max(_ctx.BloodMoonBlend, 0.35f) : _ctx.BloodMoonBlend;
            if (moonIntensity > 0.005f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.1f);

                if (_flatWhiteTex != null && decorativeVfx)
                {
                    GUI.color = new Color(0.76f, 0.05f, 0.18f, (0.06f + 0.03f * pulse) * moonIntensity * ovScale);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float edgeAlpha = (0.24f + 0.18f * pulse) * moonIntensity * ovScale;
                    GUI.color = new Color(0.90f, 0.09f, 0.24f, edgeAlpha);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 2a. Filtre d'Eclipse progressif pendant le Duel Final contre Morgana (Phase 1 / 2 / 3 & theme de carte)
            if (morganaEclipsePhase > 0 && morganaEclipseIntensity > 0.005f)
            {
                float ecl = Mathf.Clamp01(morganaEclipseIntensity);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (morganaEclipsePhase >= 3 ? 5.2f : 3.2f));
                Color tint = morganaEclipseTint ?? new Color(0.66f, 0.33f, 0.97f, 1f);
                float phaseDark = morganaEclipsePhase >= 3 ? 0.17f : (morganaEclipsePhase == 2 ? 0.12f : 0.07f);

                if (_flatWhiteTex != null && decorativeVfx)
                {
                    Color darkWash = Color.Lerp(new Color(0.05f, 0.01f, 0.10f, 1f), tint, 0.28f);
                    GUI.color = new Color(darkWash.r, darkWash.g, darkWash.b, (phaseDark + 0.03f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float rimBase = morganaEclipsePhase >= 3 ? 0.42f : (morganaEclipsePhase == 2 ? 0.30f : 0.22f);
                    GUI.color = new Color(tint.r, tint.g, tint.b, (rimBase + 0.14f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(edgeScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }

                if (morganaEclipsePhase >= 3 && _chronoRingTex != null && decorativeVfx)
                {
                    GUI.color = new Color(tint.r, tint.g, tint.b, (0.16f + 0.10f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(edgeScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            // 2b. Active super-power screen overlays (moonlit opal invisibility, antique-gold chrono slow-mo, abyssal glacial freeze)
            if (invisActive)
                DrawInvisOverlay(fullScreen, invisTimeLeft);

            if (slowMoActive)
                DrawSlowMoOverlay(fullScreen, slowMoClockPulse, slowMoTimeLeft);

            if (freezeActive)
                DrawFreezeOverlay(fullScreen, freezeTimeLeft);

            // 3. Crimson impact flash (sacrifice climax / damage) — weighted toward edges so center pixel art stays legible
            if (crimsonFlashAlpha > 0.001f && flashScale > 0.01f)
            {
                float flash = Mathf.Clamp01(crimsonFlashAlpha * flashScale);
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.88f, 0.07f, 0.22f, flash * 0.58f);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.98f, 0.14f, 0.30f, Mathf.Clamp01(flash * 1.15f));
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 4. Victory climax "La lune s'est revelee" crimson atmospheric blaze & pulsing scarlet vignette
            if (victoryMoonAwakenIntensity > 0.004f)
            {
                float v = Mathf.Clamp01(victoryMoonAwakenIntensity);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.6f);
                float fastBeat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11.4f + 0.8f);

                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.76f, 0.04f, 0.14f, (0.20f + 0.09f * pulse) * v);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.96f, 0.08f, 0.20f, Mathf.Clamp01((0.52f + 0.24f * pulse + 0.08f * fastBeat) * v));
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
                if (_chronoRingTex != null)
                {
                    GUI.color = new Color(1.00f, 0.24f, 0.32f, (0.24f + 0.16f * fastBeat) * v);
                    GUI.DrawTexture(fullScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            // 5. Extra Map 3 Grand Finale: Solar Absorption -> warm radiant golden daylight sky
            if (victoryDaylightIntensity > 0.004f)
            {
                float d = Mathf.Clamp01(victoryDaylightIntensity);
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(1.00f, 0.88f, 0.54f, (0.28f + 0.08f * shimmer) * d);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(1.00f, 0.80f, 0.34f, (0.48f + 0.16f * shimmer) * d);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            GUI.color = prevColor;
        }

        private void DrawInvisOverlay(Rect fullScreen, float invisTimeLeft)
        {
            float t = Time.unscaledTime;
            float invisPulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
            float hueWave = 0.5f + 0.5f * Mathf.Sin(t * 1.45f);
            float unit = Mathf.Max(1.5f, Mathf.Round(Screen.height / 360f));

            // Palette Clair de lune & Opale fantome (zero violet sature)
            Color lunarNight = new Color(0.118f, 0.106f, 0.294f, 1f);     // #1e1b4b
            Color opalSilver = new Color(0.796f, 0.835f, 0.882f, 1f);     // #cbd5e1
            Color opalTurquoise = new Color(0.600f, 0.965f, 0.894f, 1f);  // #99f6e4
            Color lunarPearl = new Color(0.973f, 0.980f, 0.988f, 1f);     // #f8fafc
            Color rimAccent = Color.Lerp(opalSilver, opalTurquoise, hueWave);

            // Voile tres leger bleu-nuit argente (~0.07 alpha)
            if (_flatWhiteTex != null)
            {
                GUI.color = new Color(lunarNight.r, lunarNight.g, lunarNight.b, 0.062f + 0.015f * invisPulse);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // Vignette opale/argent respirante sur le pourtour
            if (_edgeGlowTex != null)
            {
                Color mistBase = Color.Lerp(lunarNight, opalSilver, 0.42f);
                GUI.color = new Color(mistBase.r, mistBase.g, mistBase.b, 0.24f + 0.08f * invisPulse);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);

                float pad = Mathf.Sin(t * 1.85f) * (unit * 3.0f);
                Rect breatheR = new Rect(-pad, -pad, Screen.width + pad * 2f, Screen.height + pad * 2f);
                GUI.color = new Color(rimAccent.r, rimAccent.g, rimAccent.b, 0.19f + 0.08f * invisPulse);
                GUI.DrawTexture(breatheR, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // Volutes/petales lumineux allonges nacres/opales derivant delicatement sur les marges gauche/droite
            if (_etherFilamentTex != null)
            {
                float sw = Screen.width;
                float sh = Screen.height;
                float marginX = Mathf.Max(26f, sw * 0.105f);
                const int wispCount = 16;

                for (int i = 0; i < wispCount; i++)
                {
                    float seed = i * 2.718f + 0.65f;
                    bool leftSide = (i % 2) == 0;
                    float lane = ((i * 0.39f) % 1f) * marginX;
                    float sway = Mathf.Sin(t * (0.95f + (i % 3) * 0.30f) + seed) * (unit * 5.5f);
                    float cx = leftSide ? (unit * 5f + lane + sway) : (sw - unit * 5f - lane + sway);
                    float rise = Mathf.Repeat(t * (0.065f + (i % 4) * 0.018f) + i * 0.17f, 1f);
                    float cy = sh * (1.06f - rise * 1.12f);
                    float fade = Mathf.Sin(rise * Mathf.PI);
                    float shimmer = 0.58f + 0.42f * Mathf.Sin(t * 3.1f + seed * 1.9f);

                    float w = unit * ((i % 3 == 0) ? 7.5f : 5.2f);
                    float h = w * ((i % 2 == 0) ? 3.2f : 2.7f);
                    Color wispCol = (i % 3 == 0) ? opalTurquoise : opalSilver;

                    // Voile opale exterieur elance
                    GUI.color = new Color(wispCol.r, wispCol.g, wispCol.b, 0.28f * fade * shimmer);
                    GUI.DrawTexture(new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h), _etherFilamentTex, ScaleMode.StretchToFill);

                    // Filament nacree fin au coeur
                    float iw = w * 0.44f;
                    float ih = h * 0.72f;
                    GUI.color = new Color(lunarPearl.r, lunarPearl.g, lunarPearl.b, 0.44f * fade * shimmer);
                    GUI.DrawTexture(new Rect(cx - iw * 0.5f, cy - ih * 0.5f, iw, ih), _etherFilamentTex, ScaleMode.StretchToFill);
                }
            }

            // Preavis de fin (< 1.0s) : scintillement progressif de la bordure argentee qui s'accelere vers 0s
            if (invisTimeLeft > 0f && invisTimeLeft < 1.0f && _edgeGlowTex != null)
            {
                float urgency = Mathf.Clamp01(1f - invisTimeLeft);
                float freq = Mathf.Lerp(10f, 30f, urgency);
                float flicker = 0.5f + 0.5f * Mathf.Sin(t * freq);
                Color warnCol = Color.Lerp(opalSilver, lunarPearl, 0.5f + 0.5f * flicker);
                GUI.color = new Color(warnCol.r, warnCol.g, warnCol.b, (0.14f + 0.24f * urgency) * flicker);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
        }

        private void DrawSlowMoOverlay(Rect fullScreen, float slowMoClockPulse, float slowMoTimeLeft)
        {
            float t = Time.unscaledTime;
            float slowPulse = 0.5f + 0.5f * Mathf.Sin(t * 3.4f);
            float clockPulse = Mathf.Clamp01(slowMoClockPulse);
            float unit = Mathf.Max(1.5f, Mathf.Round(Screen.height / 360f));

            // Palette Or Antique & Amethyste sombre (zero cyan, zero scanlines sci-fi)
            Color chronoNight = new Color(0.110f, 0.078f, 0.161f, 1f);     // #1c1429
            Color chronoAmethyst = new Color(0.486f, 0.227f, 0.929f, 1f);  // #7c3aed
            Color chronoGold = new Color(0.984f, 0.749f, 0.141f, 1f);      // #fbbf24
            Color chronoAmber = new Color(0.992f, 0.902f, 0.541f, 1f);     // #fde68a

            // 1. Voile nuit-amethyste chaud/feutre qui met le centre en valeur
            if (_flatWhiteTex != null)
            {
                GUI.color = new Color(chronoNight.r, chronoNight.g, chronoNight.b, 0.145f + 0.025f * slowPulse);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }
            if (_edgeGlowTex != null)
            {
                Color vignetteCol = Color.Lerp(chronoNight, chronoAmethyst, 0.30f);
                GUI.color = new Color(vignetteCol.r, vignetteCol.g, vignetteCol.b, 0.30f + 0.07f * slowPulse);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 2. Double anneau peripherique amethyste + or antique avec pulsation or vif sur clockPulse
            if (_chronoRingTex != null)
            {
                float driftX = Mathf.Sin(t * 2.4f) * (unit * 1.4f);
                float driftY = Mathf.Cos(t * 2.0f) * (unit * 1.0f);
                Rect amethystRect = new Rect(-unit * 1.5f + driftX, driftY, Screen.width + unit * 3f, Screen.height);
                Rect goldRect = new Rect(unit * 1.5f - driftX, -driftY, Screen.width + unit * 3f, Screen.height);

                GUI.color = new Color(chronoAmethyst.r, chronoAmethyst.g, chronoAmethyst.b, 0.26f + 0.08f * slowPulse);
                GUI.DrawTexture(amethystRect, _chronoRingTex, ScaleMode.StretchToFill);

                GUI.color = new Color(chronoGold.r, chronoGold.g, chronoGold.b, 0.24f + 0.08f * slowPulse);
                GUI.DrawTexture(goldRect, _chronoRingTex, ScaleMode.StretchToFill);

                if (clockPulse > 0.01f)
                {
                    float expand = (1f - clockPulse) * (unit * 8f);
                    Rect pulseRect = new Rect(-expand, -expand * 0.6f, Screen.width + expand * 2f, Screen.height + expand * 1.2f);
                    Color beatCol = Color.Lerp(chronoGold, chronoAmber, 0.35f + 0.65f * clockPulse);
                    GUI.color = new Color(beatCol.r, beatCol.g, beatCol.b, clockPulse * 0.42f);
                    GUI.DrawTexture(pulseRect, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            // 3. Poussieres d'or quasi figees en suspension (18 particules en croix/losange sur le pourtour)
            if (_flatWhiteTex != null)
            {
                DrawChronoSuspendedGoldMotes(t, unit, clockPulse, chronoGold, chronoAmber);

                // 4. Graduations / reperes d'horloge gothique discrets dans les 4 coins
                DrawChronoCornerTicks(t, unit, clockPulse, chronoGold, chronoAmber);
            }

            // 5. Preavis de fin (< 0.65s) : eclat dore rapide sur le pourtour annoncant la reprise du temps
            if (slowMoTimeLeft > 0f && slowMoTimeLeft < 0.65f)
            {
                float urgency = Mathf.Clamp01(1f - slowMoTimeLeft / 0.65f);
                float flash = 0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(16f, 34f, urgency));
                Color snapCol = Color.Lerp(chronoGold, chronoAmber, 0.45f + 0.55f * flash);
                if (_chronoRingTex != null)
                {
                    GUI.color = new Color(snapCol.r, snapCol.g, snapCol.b, (0.20f + 0.30f * urgency) * flash);
                    GUI.DrawTexture(fullScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(chronoGold.r, chronoGold.g, chronoGold.b, (0.12f + 0.18f * urgency) * flash);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }
        }

        private void DrawChronoSuspendedGoldMotes(float t, float unit, float clockPulse, Color chronoGold, Color chronoAmber)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            const int moteCount = 18;

            for (int i = 0; i < moteCount; i++)
            {
                float seed = i * 1.913f + 0.42f;
                int band = i % 4;
                float along = Mathf.Repeat(seed * 0.41f + t * (0.008f + (i % 3) * 0.003f), 1f);
                float depth = 0.025f + ((i * 0.29f) % 1f) * 0.085f;
                float microFloat = Mathf.Sin(t * 0.9f + seed * 3.1f) * (unit * 2.2f);

                float px;
                float py;
                if (band == 0)
                {
                    px = sw * depth + microFloat;
                    py = sh * (0.08f + along * 0.84f);
                }
                else if (band == 1)
                {
                    px = sw * (1f - depth) - microFloat;
                    py = sh * (0.08f + along * 0.84f);
                }
                else if (band == 2)
                {
                    px = sw * (0.10f + along * 0.80f);
                    py = sh * depth + microFloat * 0.5f;
                }
                else
                {
                    px = sw * (0.10f + along * 0.80f);
                    py = sh * (1f - depth) - microFloat * 0.5f;
                }

                float twinkle = 0.42f + 0.58f * Mathf.Sin(t * (2.1f + (i % 5) * 0.45f) + seed * 4.3f);
                float alpha = Mathf.Clamp01((0.36f + 0.36f * twinkle + 0.18f * clockPulse));
                float arm = unit * ((i % 3 == 0) ? 3.2f : 2.1f);
                float thick = Mathf.Max(1f, unit * 0.65f);

                // Croix fine or antique
                GUI.color = new Color(chronoGold.r, chronoGold.g, chronoGold.b, alpha * 0.85f);
                GUI.DrawTexture(new Rect(px - arm, py - thick * 0.5f, arm * 2f, thick), _flatWhiteTex);
                GUI.DrawTexture(new Rect(px - thick * 0.5f, py - arm, thick, arm * 2f), _flatWhiteTex);

                // Coeur losange/carre ambre clair
                float core = thick * 1.6f;
                GUI.color = new Color(chronoAmber.r, chronoAmber.g, chronoAmber.b, alpha);
                GUI.DrawTexture(new Rect(px - core * 0.5f, py - core * 0.5f, core, core), _flatWhiteTex);
            }
        }

        private void DrawChronoCornerTicks(float t, float unit, float clockPulse, Color chronoGold, Color chronoAmber)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float inset = unit * 9f;
            float lineThick = Mathf.Max(1f, unit * 0.75f);
            float baseAlpha = 0.24f + 0.10f * (0.5f + 0.5f * Mathf.Sin(t * 2.8f)) + 0.28f * clockPulse;
            Color tickCol = Color.Lerp(chronoGold, chronoAmber, clockPulse * 0.65f);

            for (int c = 0; c < 4; c++)
            {
                bool right = (c == 1 || c == 3);
                bool bottom = (c == 2 || c == 3);
                float sx = right ? -1f : 1f;
                float sy = bottom ? -1f : 1f;
                float ox = right ? (sw - inset) : inset;
                float oy = bottom ? (sh - inset) : inset;

                // Fines graduations d'horloge gothique sur les 2 axes du coin (4 reperes par axe)
                for (int k = 0; k < 4; k++)
                {
                    bool isMajor = (k == 0 || k == 3);
                    float step = unit * (6f + k * 7.5f);
                    float len = unit * (isMajor ? 5.0f : 2.8f);
                    float a = baseAlpha * (isMajor ? 1.0f : 0.68f);
                    GUI.color = new Color(tickCol.r, tickCol.g, tickCol.b, a);

                    // Repere le long du bord horizontal (barre verticale courte)
                    float hx = ox + sx * step;
                    float hy = bottom ? (oy - len) : oy;
                    GUI.DrawTexture(new Rect(hx - lineThick * 0.5f, hy, lineThick, len), _flatWhiteTex);

                    // Repere le long du bord vertical (barre horizontale courte)
                    float vx = right ? (ox - len) : ox;
                    float vy = oy + sy * step;
                    GUI.DrawTexture(new Rect(vx, vy - lineThick * 0.5f, len, lineThick), _flatWhiteTex);
                }

                // Repere diagonal d'angle (petit losange/croix d'heure au sommet du coin)
                float dx = ox + sx * (unit * 2.2f);
                float dy = oy + sy * (unit * 2.2f);
                float dot = unit * 2.2f;
                GUI.color = new Color(chronoAmber.r, chronoAmber.g, chronoAmber.b, Mathf.Clamp01(baseAlpha * 1.15f));
                GUI.DrawTexture(new Rect(dx - dot * 0.5f, dy - dot * 0.5f, dot, dot), _flatWhiteTex);
            }
        }

        private void DrawFreezeOverlay(Rect fullScreen, float freezeTimeLeft)
        {
            float t = Time.unscaledTime;
            float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 3.6f);

            // Palette Bleu Abysse & Givre Boreal (laisse le centre parfaitement clair pour le vampire cramoisi)
            Color abyssBlue = new Color(0.031f, 0.184f, 0.286f, 1f);     // #082f49
            Color glacierSky = new Color(0.220f, 0.741f, 0.973f, 1f);    // #38bdf8
            Color borealMint = new Color(0.812f, 0.980f, 0.996f, 1f);    // #cffafe
            Color crystalWhite = new Color(0.941f, 0.976f, 1.000f, 1f);  // #f0f9ff

            // Voile bleu abysse tres discret
            if (_flatWhiteTex != null)
            {
                GUI.color = new Color(abyssBlue.r, abyssBlue.g, abyssBlue.b, 0.068f + 0.018f * shimmer);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // Bordure glaciale bleu abysse -> glace vive
            if (_edgeGlowTex != null)
            {
                Color edgeCol = Color.Lerp(abyssBlue, glacierSky, 0.48f + 0.32f * shimmer);
                GUI.color = new Color(edgeCol.r, edgeCol.g, edgeCol.b, 0.30f + 0.08f * shimmer);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // Couronne cristalline givree fine et propre sur les bords
            if (_frostEdgeTex != null)
            {
                Color frostRim = Color.Lerp(borealMint, crystalWhite, 0.45f + 0.55f * shimmer);
                GUI.color = new Color(frostRim.r, frostRim.g, frostRim.b, 0.42f + 0.12f * shimmer);
                GUI.DrawTexture(fullScreen, _frostEdgeTex, ScaleMode.StretchToFill);
            }

            // Vrais flocons hexagonaux 6 branches + cristaux 8 pointes le long des bordures
            if (_flatWhiteTex != null)
            {
                DrawFreezeEdgeFlakes(t, glacierSky, borealMint, crystalWhite);
            }

            // Preavis de fin (< 1.0s) : pulsation cristalline blanche annoncant le bris de glace imminent
            if (freezeTimeLeft > 0f && freezeTimeLeft < 1.0f)
            {
                float urgency = Mathf.Clamp01(1f - freezeTimeLeft);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(10f, 28f, urgency));
                if (_frostEdgeTex != null)
                {
                    GUI.color = new Color(crystalWhite.r, crystalWhite.g, crystalWhite.b, (0.20f + 0.36f * urgency) * pulse);
                    GUI.DrawTexture(fullScreen, _frostEdgeTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(borealMint.r, borealMint.g, borealMint.b, (0.12f + 0.22f * urgency) * pulse);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }
        }

        private void DrawFreezeEdgeFlakes(float t, Color glacierSky, Color borealMint, Color crystalWhite)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float unit = Mathf.Max(1.5f, Mathf.Round(sh / 360f));
            Sprite flakeSpA = VfxSpriteAtlas.GetFrostFlakeSprite(0);
            Sprite flakeSpB = VfxSpriteAtlas.GetFrostFlakeSprite(1);
            Texture2D flakeTexA = flakeSpA != null ? flakeSpA.texture : null;
            Texture2D flakeTexB = flakeSpB != null ? flakeSpB.texture : null;
            const int count = 18;

            for (int i = 0; i < count; i++)
            {
                float seed = i * 1.618034f;
                float speed = 0.048f + (i % 4) * 0.016f;
                float phase = Mathf.Repeat(seed * 0.37f + t * speed, 1f);
                float twinkle = 0.45f + 0.55f * Mathf.Sin(t * (3.0f + (i % 5) * 0.65f) + seed * 4.1f);
                float sway = Mathf.Sin(t * 2.2f + seed * 3.1f) * unit * 4f;

                float px;
                float py;
                int side = i % 4;
                float margin = 0.018f + (i % 3) * 0.020f;
                if (side == 0)
                {
                    px = sw * margin + sway;
                    py = phase * sh;
                }
                else if (side == 1)
                {
                    px = sw * (1f - margin) - sway;
                    py = phase * sh;
                }
                else if (side == 2)
                {
                    px = Mathf.Repeat(seed * 0.53f + t * 0.022f, 1f) * sw;
                    py = sh * margin + Mathf.Abs(sway) * 0.55f;
                }
                else
                {
                    px = Mathf.Repeat(seed * 0.71f - t * 0.020f, 1f) * sw;
                    py = sh * (1f - margin) - Mathf.Abs(sway) * 0.55f;
                }

                float alpha = 0.42f + 0.44f * twinkle;

                if (i % 3 != 2 && flakeTexA != null && flakeTexB != null)
                {
                    // Vrai flocon hexagonal 6 branches (sprite pixel art 14x14)
                    Texture2D tex = (i % 2 == 0) ? flakeTexA : flakeTexB;
                    float sz = unit * ((i % 2 == 0) ? 9.5f : 7.5f);
                    Color tint = Color.Lerp(borealMint, crystalWhite, twinkle);
                    GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
                    GUI.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), tex, ScaleMode.StretchToFill);
                }
                else
                {
                    // Etoile cristalline 8 pointes (croix cardinale + 4 pointes diagonales precises)
                    float arm = unit * 3.2f;
                    float diag = unit * 1.6f;
                    float thick = Mathf.Max(1f, unit * 0.85f);

                    GUI.color = new Color(glacierSky.r, glacierSky.g, glacierSky.b, alpha * 0.82f);
                    GUI.DrawTexture(new Rect(px - arm, py - thick * 0.5f, arm * 2f, thick), _flatWhiteTex);
                    GUI.DrawTexture(new Rect(px - thick * 0.5f, py - arm, thick, arm * 2f), _flatWhiteTex);

                    GUI.color = new Color(borealMint.r, borealMint.g, borealMint.b, alpha * 0.90f);
                    GUI.DrawTexture(new Rect(px - diag - thick * 0.5f, py - diag - thick * 0.5f, thick, thick), _flatWhiteTex);
                    GUI.DrawTexture(new Rect(px + diag - thick * 0.5f, py - diag - thick * 0.5f, thick, thick), _flatWhiteTex);
                    GUI.DrawTexture(new Rect(px - diag - thick * 0.5f, py + diag - thick * 0.5f, thick, thick), _flatWhiteTex);
                    GUI.DrawTexture(new Rect(px + diag - thick * 0.5f, py + diag - thick * 0.5f, thick, thick), _flatWhiteTex);

                    GUI.color = new Color(crystalWhite.r, crystalWhite.g, crystalWhite.b, alpha);
                    GUI.DrawTexture(new Rect(px - thick * 0.7f, py - thick * 0.7f, thick * 1.4f, thick * 1.4f), _flatWhiteTex);
                }
            }
        }

        private void EnsureOverlayTextures()
        {
            if (_flatWhiteTex == null)
            {
                _flatWhiteTex = PixelDraw.CreateBlank(2, 2, FilterMode.Point);
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        _flatWhiteTex.SetPixel(x, y, Color.white);
                _flatWhiteTex.Apply(false, false);
            }

            if (_edgeGlowTex == null)
            {
                const int size = 128;
                _edgeGlowTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float t = Mathf.Clamp01((r - 0.62f) / 0.78f);
                        float alpha = t * t * (3f - 2f * t);
                        _edgeGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _edgeGlowTex.Apply(false, false);
            }

            if (_chronoRingTex == null)
            {
                const int size = 128;
                _chronoRingTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        // Crisp chrono distortion ring band along the outer perimeter + faint inner echo
                        float outerBand = Mathf.Exp(-Mathf.Pow((r - 0.94f) / 0.085f, 2f));
                        float innerEcho = 0.45f * Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.045f, 2f));
                        float rimFill = Mathf.Clamp01((r - 0.88f) / 0.50f) * 0.55f;
                        float alpha = Mathf.Clamp01(outerBand + innerEcho + rimFill);
                        _chronoRingTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _chronoRingTex.Apply(false, false);
            }

            if (_frostEdgeTex == null)
            {
                const int size = 128;
                _frostEdgeTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float edgeBox = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                        float ang = Mathf.Atan2(ny, nx);
                        float spikes = 0.032f * Mathf.Sin(ang * 18f) + 0.018f * Mathf.Cos(ang * 32f + 1.1f);
                        float tEdge = Mathf.Clamp01(((edgeBox + spikes) - 0.82f) / 0.22f);
                        float frostBand = tEdge * tEdge * (3f - 2f * tEdge);
                        float crystalLine = Mathf.Exp(-Mathf.Pow((edgeBox + spikes - 0.90f) / 0.032f, 2f)) * 0.65f;
                        float grit = PixelDraw.Hash01(x / 2, y / 2, 137) > 0.78f ? 0.28f * tEdge : 0f;
                        float alpha = Mathf.Clamp01(frostBand * 0.78f + crystalLine + grit);
                        _frostEdgeTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _frostEdgeTex.Apply(false, false);
            }

            if (_etherFilamentTex == null)
            {
                const int w = 24;
                const int h = 64;
                _etherFilamentTex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);
                for (int y = 0; y < h; y++)
                {
                    float ny = (y + 0.5f) / h;
                    // Graceful vertical taper (pointed petal / lunar wisp silhouette) with subtle S-curve
                    float verticalEnv = Mathf.Sin(ny * Mathf.PI);
                    float curveX = 0.5f + Mathf.Sin(ny * Mathf.PI * 1.5f - 0.35f) * 0.14f;
                    float halfWidth = 0.12f + 0.30f * Mathf.Pow(verticalEnv, 0.75f);

                    for (int x = 0; x < w; x++)
                    {
                        float nx = (x + 0.5f) / w;
                        float dx = Mathf.Abs(nx - curveX) / Mathf.Max(0.05f, halfWidth);
                        if (dx >= 1f) continue;

                        float horizEnv = 1f - dx;
                        float softPetal = horizEnv * horizEnv * verticalEnv;
                        float innerCore = Mathf.Pow(horizEnv, 3.2f) * Mathf.Pow(verticalEnv, 1.3f);
                        float alpha = Mathf.Clamp01(softPetal * 0.78f + innerCore * 0.45f);
                        _etherFilamentTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _etherFilamentTex.Apply(false, false);
            }
        }

        internal void Dispose()
        {
            if (_edgeGlowTex != null)
            {
                Object.Destroy(_edgeGlowTex);
                _edgeGlowTex = null;
            }
            if (_chronoRingTex != null)
            {
                Object.Destroy(_chronoRingTex);
                _chronoRingTex = null;
            }
            if (_frostEdgeTex != null)
            {
                Object.Destroy(_frostEdgeTex);
                _frostEdgeTex = null;
            }
            if (_etherFilamentTex != null)
            {
                Object.Destroy(_etherFilamentTex);
                _etherFilamentTex = null;
            }
            if (_flatWhiteTex != null)
            {
                Object.Destroy(_flatWhiteTex);
                _flatWhiteTex = null;
            }
        }
    }
}
