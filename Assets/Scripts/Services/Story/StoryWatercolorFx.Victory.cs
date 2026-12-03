using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Live watercolor paint profiles and kinetic living-scene overlays for the 4 Victory storybook pages:
    /// I. Blood Moon, II. Castle Rising, III. Vampires Liberated, IV. The Vampire King.
    /// </summary>
    public sealed partial class StoryWatercolorFx
    {
        private static readonly PagePaintProfile[] VictoryProfiles =
        {
            // Victory Page I: Blood Moon — deep scarlet wash & celestial lunar gold
            new PagePaintProfile(
                10.41f,
                new Color(0.80f, 0.06f, 0.16f, 1f),
                new Color(0.90f, 0.64f, 0.24f, 1f),
                new Vector4(0.62f, 0.24f, 0.00f, 1.12f),
                new Vector4(0.46f, 0.44f, 0.15f, 1.04f),
                new Vector4(0.24f, 0.48f, 0.29f, 0.98f),
                new Vector4(0.76f, 0.50f, 0.42f, 0.98f),
                new[]
                {
                    new Vector2(0.62f, 0.22f),
                    new Vector2(0.50f, 0.34f),
                    new Vector2(0.32f, 0.48f),
                    new Vector2(0.68f, 0.48f),
                    new Vector2(0.50f, 0.62f)
                }),

            // Victory Page II: Castle Rising — earthen sepia-crimson & glowing fissure scarlet
            new PagePaintProfile(
                12.17f,
                new Color(0.74f, 0.10f, 0.18f, 1f),
                new Color(0.46f, 0.24f, 0.18f, 1f),
                new Vector4(0.50f, 0.54f, 0.00f, 1.10f),
                new Vector4(0.50f, 0.24f, 0.14f, 1.04f),
                new Vector4(0.24f, 0.60f, 0.28f, 0.98f),
                new Vector4(0.76f, 0.60f, 0.40f, 0.98f),
                new[]
                {
                    new Vector2(0.22f, 0.66f),
                    new Vector2(0.42f, 0.46f),
                    new Vector2(0.50f, 0.22f),
                    new Vector2(0.66f, 0.48f),
                    new Vector2(0.78f, 0.66f)
                }),

            // Victory Page III: Vampires Free — triumphant crimson cloaks & warm lantern gold
            new PagePaintProfile(
                14.03f,
                new Color(0.76f, 0.08f, 0.18f, 1f),
                new Color(0.88f, 0.66f, 0.26f, 1f),
                new Vector4(0.50f, 0.44f, 0.00f, 1.08f),
                new Vector4(0.24f, 0.56f, 0.15f, 1.02f),
                new Vector4(0.76f, 0.56f, 0.28f, 1.02f),
                new Vector4(0.50f, 0.22f, 0.41f, 0.98f),
                new[]
                {
                    new Vector2(0.50f, 0.20f),
                    new Vector2(0.36f, 0.42f),
                    new Vector2(0.50f, 0.54f),
                    new Vector2(0.72f, 0.52f),
                    new Vector2(0.26f, 0.58f)
                }),

            // Victory Page IV: The Vampire King — imperial ruby-crimson & royal crown gold
            new PagePaintProfile(
                16.29f,
                new Color(0.82f, 0.07f, 0.18f, 1f),
                new Color(0.92f, 0.72f, 0.28f, 1f),
                new Vector4(0.50f, 0.26f, 0.00f, 1.12f),
                new Vector4(0.50f, 0.50f, 0.14f, 1.06f),
                new Vector4(0.22f, 0.48f, 0.28f, 1.00f),
                new Vector4(0.78f, 0.48f, 0.40f, 1.00f),
                new[]
                {
                    new Vector2(0.50f, 0.18f),
                    new Vector2(0.45f, 0.31f),
                    new Vector2(0.55f, 0.31f),
                    new Vector2(0.50f, 0.50f),
                    new Vector2(0.24f, 0.46f),
                    new Vector2(0.76f, 0.46f)
                })
        };

        private static bool TryGetVictoryPaintProfile(StoryPageFxKind fxKind, out PagePaintProfile profile)
        {
            int idx = (int)fxKind - (int)StoryPageFxKind.VictoryBloodMoon;
            if (idx >= 0 && idx < VictoryProfiles.Length)
            {
                profile = VictoryProfiles[idx];
                return true;
            }
            profile = default;
            return false;
        }

        // Page I: Pulsing blood-moon corona, rotating celestial rings, descending crimson beams & circling bats
        private void DrawVictoryBloodMoonFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            float mx = ox + w * 0.62f;
            float my = oy + h * 0.22f;
            float pulse = 0.86f + 0.14f * Mathf.Sin(t * 2.4f);

            if (softGlowTex != null)
            {
                DrawCenteredTex(mx, my, w * 0.25f * pulse, new Color(0.86f, 0.08f, 0.18f, 0.30f * a), softGlowTex);
                DrawCenteredTex(mx, my, w * 0.14f * (0.94f + 0.06f * Mathf.Cos(t * 3.4f)), new Color(1.00f, 0.48f, 0.30f, 0.18f * pulse * a), softGlowTex);
            }

            if (_arcaneRingTex != null)
            {
                float r1 = w * 0.24f * (0.96f + 0.04f * Mathf.Sin(t * 1.9f));
                float r2 = w * 0.31f;
                DrawRotatedTexture(new Rect(mx - r1 * 0.5f, my - r1 * 0.5f, r1, r1), t * 9.5f, new Color(0.95f, 0.72f, 0.34f, 0.24f * a), _arcaneRingTex);
                DrawRotatedTexture(new Rect(mx - r2 * 0.5f, my - r2 * 0.5f, r2, r2), -t * 6.0f, new Color(0.88f, 0.14f, 0.24f, 0.22f * a), _arcaneRingTex);
            }

            if (_beamTex != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float bPulse = 0.65f + 0.35f * Mathf.Sin(t * (1.5f + i * 0.38f) + i * 1.6f);
                    float bx = ox + w * (0.20f + i * 0.17f) + Mathf.Sin(t * 0.65f + i) * 14f * scale;
                    GUI.color = new Color(0.96f, 0.14f, 0.26f, 0.15f * bPulse * a);
                    GUI.DrawTexture(new Rect(bx, oy - h * 0.04f, w * (0.20f + i * 0.03f), h * 0.88f), _beamTex);
                }
            }

            for (int i = 0; i < 7; i++)
            {
                float prog = Frac(0.14f * i + pageTime * (0.09f + (i % 3) * 0.02f));
                float bx = ox + w * (0.14f + prog * 0.74f);
                float by = oy + h * (0.34f - Mathf.Sin(prog * Mathf.PI) * 0.20f) + Mathf.Sin(t * 4.8f + i * 1.7f) * 8f * scale;
                float bw = (18f + (i % 3) * 6f) * scale;
                DrawInkBat(bx, by, bw, t * 10.5f + i * 1.2f, 0.68f * Mathf.Sin(prog * Mathf.PI) * a, whiteTex);
            }
        }

        // Page II: Rising dust plumes, glowing crimson earth fissures & awakening castle windows
        private void DrawVictoryCastleRiseFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D moteTex = softGlowTex != null ? softGlowTex : whiteTex;

            // Glowing red fissures along the lower earth split
            if (softGlowTex != null)
            {
                float fissurePulse = 0.76f + 0.24f * Mathf.Sin(t * 3.8f);
                for (int i = 0; i < 5; i++)
                {
                    float fx = ox + w * (0.18f + i * 0.16f);
                    float fy = oy + h * (0.68f + (i % 2) * 0.04f);
                    DrawCenteredTex(fx, fy, w * 0.11f * fissurePulse, new Color(0.92f, 0.12f, 0.22f, 0.22f * a), softGlowTex);
                }

                // Awakening gothic castle windows glowing warm crimson-gold
                float winReveal = SmoothStep(Mathf.Clamp01(pageTime / 2.6f));
                float winFlicker = 0.84f + 0.16f * Mathf.Sin(t * 6.2f);
                DrawCenteredTex(ox + w * 0.40f, oy + h * 0.44f, 34f * scale, new Color(1.00f, 0.72f, 0.34f, 0.28f * winReveal * winFlicker * a), softGlowTex);
                DrawCenteredTex(ox + w * 0.65f, oy + h * 0.56f, 28f * scale, new Color(1.00f, 0.66f, 0.32f, 0.24f * winReveal * winFlicker * a), softGlowTex);
                DrawCenteredTex(ox + w * 0.51f, oy + h * 0.18f, w * 0.18f, new Color(0.86f, 0.10f, 0.20f, 0.20f * a), softGlowTex);
            }

            // Billowing dust & smoke wisps rising from the torn ground
            if (_smokeWispTex != null)
            {
                for (int i = 0; i < 7; i++)
                {
                    float prog = Frac(i * 0.16f + t * (0.11f + (i % 3) * 0.025f));
                    float sx = ox + w * (0.14f + 0.72f * Frac(i * 0.31f)) + Mathf.Sin(t * 1.8f + i * 2.1f) * 16f * scale;
                    float sy = oy + h * (0.74f - prog * 0.42f);
                    float sw = (46f + prog * 48f) * scale;
                    float sh = (64f + prog * 52f) * scale;
                    DrawRotatedTexture(
                        new Rect(sx - sw * 0.5f, sy - sh * 0.5f, sw, sh),
                        Mathf.Sin(t * 1.4f + i) * 16f,
                        new Color(0.82f, 0.64f, 0.58f, 0.26f * Mathf.Sin(prog * Mathf.PI) * a),
                        _smokeWispTex);
                }
            }

            // Rising crimson stone-dust sparks & embers
            for (int i = 0; i < 16; i++)
            {
                float prog = Frac(i * 0.073f + t * (0.14f + (i % 4) * 0.03f));
                float px = ox + w * (0.14f + 0.72f * Frac(i * 0.27f)) + Mathf.Sin(t * 2.6f + i) * 10f * scale;
                float py = oy + h * (0.72f - prog * 0.56f);
                float sz = (3.4f + (i % 3) * 2.2f) * scale;
                Color c = (i % 3 == 0) ? new Color(1.00f, 0.78f, 0.42f, 0.58f) : new Color(0.95f, 0.18f, 0.28f, 0.56f);
                GUI.color = new Color(c.r, c.g, c.b, c.a * Mathf.Sin(prog * Mathf.PI) * a);
                GUI.DrawTexture(new Rect(px, py, sz, sz), moteTex);
            }
        }

        // Page III: Sweeping red moonbeams over courtyard, flocks of soaring ink bats & crimson petals
        private void DrawVictoryVampiresFreeFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D moteTex = softGlowTex != null ? softGlowTex : whiteTex;

            if (softGlowTex != null)
            {
                float moonPulse = 0.88f + 0.12f * Mathf.Sin(t * 2.3f);
                DrawCenteredTex(ox + w * 0.50f, oy + h * 0.14f, w * 0.19f * moonPulse, new Color(0.90f, 0.12f, 0.22f, 0.26f * a), softGlowTex);
                // Warm gate lanterns
                DrawCenteredTex(ox + w * 0.36f, oy + h * 0.44f, 28f * scale, new Color(1.00f, 0.78f, 0.38f, 0.24f * a), softGlowTex);
                DrawCenteredTex(ox + w * 0.65f, oy + h * 0.44f, 28f * scale, new Color(1.00f, 0.78f, 0.38f, 0.24f * a), softGlowTex);
            }

            if (_beamTex != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float pulse = 0.62f + 0.38f * Mathf.Sin(t * (1.25f + i * 0.4f) + i * 2.1f);
                    float bx = ox + w * (0.22f + i * 0.20f) + Mathf.Sin(t * 0.55f + i) * 18f * scale;
                    GUI.color = new Color(0.94f, 0.14f, 0.28f, 0.13f * pulse * a);
                    GUI.DrawTexture(new Rect(bx, oy - h * 0.04f, w * 0.22f, h * 0.82f), _beamTex);
                }
            }

            // Joyful soaring ink bats spiraling toward the Blood Moon
            for (int i = 0; i < 10; i++)
            {
                float prog = Frac(0.10f * i + pageTime * (0.11f + (i % 3) * 0.024f));
                float side = (i % 2 == 0) ? 1f : -1f;
                float bx = ox + w * (0.50f + side * (0.08f + prog * 0.40f)) + Mathf.Sin(t * 4.4f + i * 1.5f) * 12f * scale;
                float by = oy + h * (0.52f - prog * 0.46f) + Mathf.Cos(t * 3.8f + i) * 8f * scale;
                float bw = (20f + (i % 3) * 6f) * scale * (0.72f + 0.34f * (1f - prog));
                DrawInkBat(bx, by, bw, t * 11.4f + i, 0.76f * Mathf.Sin(prog * Mathf.PI) * a, whiteTex);
            }

            // Drifting crimson rose petals across the liberated courtyard
            for (int i = 0; i < 14; i++)
            {
                float prog = Frac(i * 0.081f + t * (0.055f + (i % 3) * 0.015f));
                float px = ox + w * Frac(0.11f * i + t * 0.032f) + Mathf.Sin(t * 2.1f + i * 1.8f) * 14f * scale;
                float py = oy + h * (0.14f + prog * 0.62f);
                float sz = (4.0f + (i % 3) * 2.0f) * scale;
                GUI.color = new Color(0.86f, 0.10f, 0.24f, 0.56f * Mathf.Sin(prog * Mathf.PI) * a);
                GUI.DrawTexture(new Rect(px, py, sz * 1.3f, sz * 0.8f), moteTex);
            }
        }

        // Page IV: Imperial gold & crimson halo behind crown, ruby eye glints, crown sparkles, petals & bats
        private void DrawVictoryVampireKingFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D moteTex = softGlowTex != null ? softGlowTex : whiteTex;
            float cx = ox + w * 0.50f;
            float crownY = oy + h * 0.18f;
            float pulse = 0.86f + 0.14f * Mathf.Sin(t * 2.5f);

            // Royal crimson + gold halo behind the Blood Moon & crown
            if (softGlowTex != null)
            {
                DrawCenteredTex(cx, oy + h * 0.24f, w * 0.26f * pulse, new Color(0.88f, 0.10f, 0.22f, 0.28f * a), softGlowTex);
                DrawCenteredTex(cx, crownY, w * 0.14f * (0.92f + 0.08f * Mathf.Cos(t * 3.1f)), new Color(0.98f, 0.78f, 0.34f, 0.24f * a), softGlowTex);
            }

            if (_arcaneRingTex != null)
            {
                float haloSize = w * 0.32f * (0.97f + 0.03f * Mathf.Sin(t * 1.8f));
                DrawRotatedTexture(
                    new Rect(cx - haloSize * 0.5f, oy + h * 0.24f - haloSize * 0.5f, haloSize, haloSize),
                    t * 7.5f,
                    new Color(0.96f, 0.76f, 0.36f, 0.24f * a),
                    _arcaneRingTex);
            }

            // Crimson ruby eye glint + golden crown jewel glints + fang sparkle
            if (_starGlintTex != null)
            {
                float eyePulse = 0.55f + 0.45f * Mathf.Sin(t * 3.8f);
                float eyeSz = 16f * scale * (0.85f + 0.25f * eyePulse);
                DrawCenteredTex(ox + w * 0.476f, oy + h * 0.312f, eyeSz, new Color(1.00f, 0.22f, 0.30f, 0.58f * eyePulse * a), _starGlintTex);
                DrawCenteredTex(ox + w * 0.522f, oy + h * 0.312f, eyeSz, new Color(1.00f, 0.22f, 0.30f, 0.58f * eyePulse * a), _starGlintTex);

                float crownGlint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.0f + 0.8f), 3f);
                if (crownGlint > 0.05f)
                {
                    DrawCenteredTex(cx, oy + h * 0.135f, 22f * scale * (0.7f + 0.5f * crownGlint), new Color(1.00f, 0.90f, 0.56f, 0.72f * crownGlint * a), _starGlintTex);
                    DrawCenteredTex(ox + w * 0.460f, oy + h * 0.165f, 15f * scale * crownGlint, new Color(1.00f, 0.86f, 0.48f, 0.55f * crownGlint * a), _starGlintTex);
                    DrawCenteredTex(ox + w * 0.540f, oy + h * 0.165f, 15f * scale * crownGlint, new Color(1.00f, 0.86f, 0.48f, 0.55f * crownGlint * a), _starGlintTex);
                }

                // Ruby brooch glint
                float broochGlint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.4f + 2.1f), 4f);
                if (broochGlint > 0.05f)
                    DrawCenteredTex(cx, oy + h * 0.540f, 18f * scale * broochGlint, new Color(1.00f, 0.30f, 0.38f, 0.65f * broochGlint * a), _starGlintTex);
            }

            // Soaring ink bats flanking the Vampire King
            for (int i = 0; i < 8; i++)
            {
                float prog = Frac(0.125f * i + pageTime * (0.10f + (i % 3) * 0.022f));
                float side = (i % 2 == 0) ? -1f : 1f;
                float bx = ox + w * (0.50f + side * (0.16f + prog * 0.32f));
                float by = oy + h * (0.48f - prog * 0.40f) + Mathf.Sin(t * 5.0f + i * 1.7f) * 10f * scale;
                float bw = (20f + (i % 3) * 6f) * scale * (0.74f + 0.30f * (1f - prog));
                DrawInkBat(bx, by, bw, t * 10.6f + i, 0.72f * Mathf.Sin(prog * Mathf.PI) * a, whiteTex);
            }

            // Golden & crimson celebratory motes rising softly
            for (int i = 0; i < 14; i++)
            {
                float prog = Frac(i * 0.077f + t * (0.065f + (i % 3) * 0.018f));
                float px = ox + w * (0.12f + 0.76f * Frac(i * 0.29f)) + Mathf.Sin(t * 1.9f + i * 1.5f) * 10f * scale;
                float py = oy + h * (0.74f - prog * 0.58f);
                float sz = (3.4f + (i % 3) * 2.2f) * scale;
                Color col = (i % 2 == 0)
                    ? new Color(0.98f, 0.80f, 0.40f, 0.58f)
                    : new Color(0.88f, 0.12f, 0.24f, 0.52f);
                GUI.color = new Color(col.r, col.g, col.b, col.a * Mathf.Sin(prog * Mathf.PI) * a);
                GUI.DrawTexture(new Rect(px, py, sz, sz), moteTex);
            }
        }
    }
}
