using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural animated liquid blood conduit + progressive Blood Moon renderer for the 10T HUD gauge.
    /// Renders flowing crimson currents, drifting liquid bubbles, a sloshing meniscus wave front,
    /// a glass-tube highlight, and a detailed lunar orb on the right that saturates with blood toward 10T.
    /// Uses Time.unscaledTime so the liquid stays fluid during menu slow-motion.
    /// </summary>
    internal static class HudBloodLiquidGaugePainter
    {
        private const int FrameCount = 16;
        private const int StripW = 160;
        private const int StripH = 14;
        private const int MoonSize = 32;

        private static Texture2D[] _liquidFrames;
        private static Texture2D _silverMoonTex;
        private static Texture2D _bloodMoonTex;
        private static Texture2D _circleGlowTex;
        private static bool _initialized;

        private static void EnsureAssets()
        {
            if (_initialized) return;
            _initialized = true;

            _liquidFrames = new Texture2D[FrameCount];
            for (int f = 0; f < FrameCount; f++)
                _liquidFrames[f] = BuildLiquidFrame(f);

            _silverMoonTex = BuildMoonTexture(false);
            _bloodMoonTex = BuildMoonTexture(true);
            _circleGlowTex = BuildSoftCircleTexture(32);
        }

        private static Texture2D BuildLiquidFrame(int frameIdx)
        {
            Texture2D tex = new Texture2D(StripW, StripH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };

            Color[] pixels = new Color[StripW * StripH];
            float phase = (frameIdx / (float)FrameCount) * Mathf.PI * 2f;

            // Palette liquide : sang veineux profond -> rubis arteriel -> cramoisi vif -> reflet humide
            Color deepBlood = new Color(0.29f, 0.02f, 0.08f, 1f);
            Color midBlood = new Color(0.68f, 0.05f, 0.16f, 1f);
            Color brightBlood = new Color(0.92f, 0.11f, 0.25f, 1f);
            Color wetHighlight = new Color(1.00f, 0.56f, 0.66f, 1f);

            // 6 bulles liquides qui derivent vers la droite (boucle parfaite modulo StripW)
            float[] bubbleBaseX = { 12f, 39f, 68f, 95f, 121f, 146f };
            float[] bubbleBaseY = { 0.30f, 0.62f, 0.42f, 0.70f, 0.35f, 0.56f };
            float[] bubbleRad = { 2.1f, 1.6f, 2.3f, 1.5f, 1.9f, 1.7f };

            float shiftX = (frameIdx / (float)FrameCount) * StripW;

            for (int y = 0; y < StripH; y++)
            {
                float ny = (y + 0.5f) / StripH; // 0 = bas, 1 = haut (Texture2D origin bottom-left)
                for (int x = 0; x < StripW; x++)
                {
                    float nx = x / (float)StripW;
                    float ang1 = nx * Mathf.PI * 4f - phase;
                    float ang2 = nx * Mathf.PI * 8f - phase * 2f + 1.1f;
                    float ang3 = nx * Mathf.PI * 2f - phase;

                    // Courants internes de liquide qui s'ecoulent vers la lune a droite
                    float swirl = Mathf.Sin(ang1 + ny * 2.4f) * 0.50f
                                + Mathf.Sin(ang2 - ny * 3.1f) * 0.30f
                                + Mathf.Cos(ang3 + ny * 1.4f) * 0.20f;

                    float grad = Mathf.Clamp01(ny * 0.85f + 0.10f + swirl * 0.16f);
                    Color c = grad < 0.48f
                        ? Color.Lerp(deepBlood, midBlood, grad / 0.48f)
                        : Color.Lerp(midBlood, brightBlood, (grad - 0.48f) / 0.52f);

                    // Ondulation lumineuse de surface pres du haut du conduit
                    float crestY = 0.76f + Mathf.Sin(ang1) * 0.08f + Mathf.Sin(ang2) * 0.04f;
                    float crestDist = Mathf.Abs(ny - crestY);
                    if (crestDist < 0.14f)
                    {
                        float spec = (1f - crestDist / 0.14f);
                        c = Color.Lerp(c, wetHighlight, spec * spec * 0.58f);
                    }

                    // Assombrissement subtil tout en bas du tube pour la profondeur liquide
                    if (ny < 0.18f)
                    {
                        float bDark = 1f - (ny / 0.18f);
                        c = Color.Lerp(c, deepBlood, bDark * 0.55f);
                    }

                    // Bulles liquides mouvantes
                    for (int b = 0; b < bubbleBaseX.Length; b++)
                    {
                        float bx = (bubbleBaseX[b] + shiftX) % StripW;
                        float by = (bubbleBaseY[b] + Mathf.Sin(phase + b * 1.3f) * 0.09f) * StripH;
                        float dx = Mathf.Abs(x - bx);
                        if (dx > StripW * 0.5f) dx = StripW - dx;
                        float dy = (y + 0.5f) - by;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float r = bubbleRad[b];

                        if (d < r)
                        {
                            float edge = d / r;
                            if (edge > 0.65f)
                                c = Color.Lerp(c, deepBlood, 0.55f);
                            else
                                c = Color.Lerp(c, brightBlood, 0.35f);

                            // Petit point de reflet humide en haut-gauche de la bulle
                            float hdx = (x - (bx - r * 0.32f));
                            if (hdx > StripW * 0.5f) hdx -= StripW;
                            else if (hdx < -StripW * 0.5f) hdx += StripW;
                            float hdy = (y + 0.5f) - (by + r * 0.32f);
                            if (hdx * hdx + hdy * hdy < (r * 0.42f) * (r * 0.42f))
                                c = Color.Lerp(c, wetHighlight, 0.78f);
                        }
                    }

                    pixels[y * StripW + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildMoonTexture(bool bloodMoon)
        {
            Texture2D tex = new Texture2D(MoonSize, MoonSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[MoonSize * MoonSize];
            float cx = (MoonSize - 1) * 0.5f;
            float cy = (MoonSize - 1) * 0.5f;
            float rad = 12.2f;

            Color outline = bloodMoon ? new Color(0.18f, 0.02f, 0.06f, 1f) : new Color(0.10f, 0.06f, 0.16f, 1f);
            Color baseLight = bloodMoon ? new Color(1.00f, 0.42f, 0.46f, 1f) : new Color(0.95f, 0.92f, 0.98f, 1f);
            Color baseMid = bloodMoon ? new Color(0.84f, 0.12f, 0.24f, 1f) : new Color(0.76f, 0.72f, 0.86f, 1f);
            Color baseDark = bloodMoon ? new Color(0.46f, 0.04f, 0.13f, 1f) : new Color(0.46f, 0.40f, 0.58f, 1f);
            Color craterCol = bloodMoon ? new Color(0.36f, 0.03f, 0.10f, 1f) : new Color(0.54f, 0.48f, 0.68f, 1f);
            Color rimHi = bloodMoon ? new Color(1.00f, 0.84f, 0.54f, 1f) : new Color(1.00f, 0.98f, 1.00f, 1f);

            // 5 crateres lunaires asymetriques (pixel art lisible)
            Vector3[] craters =
            {
                new Vector3(cx - 3.8f, cy + 3.2f, 2.9f),
                new Vector3(cx + 3.6f, cy + 1.8f, 2.3f),
                new Vector3(cx - 1.2f, cy - 3.6f, 3.2f),
                new Vector3(cx + 4.4f, cy - 3.4f, 1.7f),
                new Vector3(cx - 5.5f, cy - 1.4f, 1.6f)
            };

            for (int y = 0; y < MoonSize; y++)
            {
                for (int x = 0; x < MoonSize; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    if (d > rad + 1.35f)
                    {
                        pixels[y * MoonSize + x] = Color.clear;
                        continue;
                    }

                    if (d > rad)
                    {
                        pixels[y * MoonSize + x] = outline;
                        continue;
                    }

                    // Eclairage spherique venant du haut-gauche
                    float nx = dx / rad;
                    float ny = dy / rad;
                    float light = Mathf.Clamp01(0.55f - nx * 0.38f + ny * 0.42f);

                    Color c = light > 0.58f
                        ? Color.Lerp(baseMid, baseLight, (light - 0.58f) / 0.42f)
                        : Color.Lerp(baseDark, baseMid, light / 0.58f);

                    // Crateres lunaires
                    for (int i = 0; i < craters.Length; i++)
                    {
                        float cdx = x - craters[i].x;
                        float cdy = y - craters[i].y;
                        float cd = Mathf.Sqrt(cdx * cdx + cdy * cdy);
                        if (cd < craters[i].z)
                        {
                            float cf = 1f - (cd / craters[i].z);
                            c = Color.Lerp(c, craterCol, 0.42f + cf * 0.32f);
                        }
                        else if (cd < craters[i].z + 0.9f && cdy < 0f)
                        {
                            c = Color.Lerp(c, baseLight, 0.25f);
                        }
                    }

                    // Fin croissant de reflet sur le bord haut-gauche
                    if (d > rad - 1.7f && light > 0.65f)
                        c = Color.Lerp(c, rimHi, 0.65f);

                    pixels[y * MoonSize + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildSoftCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// Draws the gothic glass blood conduit filled with animated flowing crimson liquid
        /// streaming left-to-right directly into the Moon orb on the right.
        /// </summary>
        internal static void DrawLiquidBloodToMoon(
            Rect tubeRect,
            Rect moonRect,
            Texture2D whiteTex,
            float fillFrac,
            float pulseT,
            bool won,
            int milestoneCount)
        {
            EnsureAssets();
            if (whiteTex == null) return;

            float t = Time.unscaledTime;
            float frac = won ? 1f : Mathf.Clamp01(fillFrac);
            Color prev = GUI.color;

            // 1. Halo cramoisi doux derriere la partie remplie du conduit
            float innerX = tubeRect.x + 1.5f;
            float innerY = tubeRect.y + 1.5f;
            float innerW = Mathf.Max(2f, tubeRect.width - 3f);
            float innerH = Mathf.Max(4f, tubeRect.height - 3f);
            float fillW = innerW * frac;

            if (fillW > 1f)
            {
                float glowA = 0.16f + 0.08f * Mathf.Sin(t * 4.5f) + pulseT * 0.22f;
                GUI.color = won
                    ? new Color(0.98f, 0.72f, 0.28f, glowA + 0.10f)
                    : new Color(0.88f, 0.08f, 0.24f, glowA);
                GUI.DrawTexture(new Rect(tubeRect.x - 2f, tubeRect.y - 2f, fillW + 6f, tubeRect.height + 4f), whiteTex);
            }

            // 2. Conduit en verre obsidienne (cadre sombre + fond vide profond)
            GUI.color = new Color(0.05f, 0.015f, 0.075f, 0.96f);
            GUI.DrawTexture(tubeRect, whiteTex);

            // Bordure metallique gothique du tube
            Color borderCol = won
                ? GameCatalog.Hex("#f2cc72")
                : Color.Lerp(new Color(0.46f, 0.26f, 0.38f, 0.85f), GameCatalog.Hex("#ef1d42"), 0.35f + frac * 0.45f);
            GUI.color = borderCol;
            GUI.DrawTexture(new Rect(tubeRect.x, tubeRect.y, tubeRect.width, 1.5f), whiteTex);
            GUI.DrawTexture(new Rect(tubeRect.x, tubeRect.yMax - 1.5f, tubeRect.width, 1.5f), whiteTex);
            GUI.DrawTexture(new Rect(tubeRect.x, tubeRect.y, 1.5f, tubeRect.height), whiteTex);
            GUI.DrawTexture(new Rect(tubeRect.xMax - 1.5f, tubeRect.y, 1.5f, tubeRect.height), whiteTex);

            // 3. Liquide de sang anime qui coule vers la lune a droite
            if (fillW > 0.8f)
            {
                float fps = won ? 16f : (10.5f + frac * 4.5f + pulseT * 6f);
                int fIdx = Mathf.FloorToInt(t * fps) % FrameCount;
                if (fIdx < 0) fIdx += FrameCount;
                Texture2D liqTex = _liquidFrames[fIdx];

                Rect liqR = new Rect(innerX, innerY, fillW, innerH);
                float uvRepeatX = Mathf.Max(0.15f, fillW / 92f);
                GUI.color = won
                    ? Color.Lerp(Color.white, new Color(1f, 0.88f, 0.65f, 1f), 0.25f + 0.15f * Mathf.Sin(t * 5f))
                    : Color.white;
                GUI.DrawTextureWithTexCoords(liqR, liqTex, new Rect(0f, 0f, uvRepeatX, 1f), true);

                // Onde de flux lumineuse glissant de gauche a droite vers la lune
                float streamT = Mathf.Repeat(t * 0.85f, 1.35f);
                if (streamT < 1f && fillW > 12f)
                {
                    float sx = innerX + streamT * Mathf.Max(0f, fillW - 18f);
                    float sw = Mathf.Min(18f, fillW);
                    float sa = Mathf.Sin(streamT * Mathf.PI) * 0.34f;
                    GUI.color = new Color(1f, 0.58f, 0.68f, sa);
                    GUI.DrawTexture(new Rect(sx, innerY + 1f, sw, innerH - 3f), whiteTex);
                }

                // Menisque liquide oscillant a l'avant du flux (tete de vague vivante)
                if (!won && frac < 0.995f)
                {
                    float tipX = innerX + fillW;
                    float slosh1 = Mathf.Sin(t * 7.5f) * 1.4f;
                    float slosh2 = Mathf.Cos(t * 10.5f) * 1.1f;

                    // Creux et crete de la vague frontale
                    GUI.color = new Color(0.98f, 0.22f, 0.36f, 0.95f);
                    GUI.DrawTexture(new Rect(tipX - 2f, innerY + 0.5f, 3.5f + Mathf.Max(0f, slosh1), innerH * 0.45f), whiteTex);
                    GUI.DrawTexture(new Rect(tipX - 1.5f, innerY + innerH * 0.45f, 3.0f + Mathf.Max(0f, slosh2), innerH * 0.50f), whiteTex);

                    // Fin filet brillant humide sur le menisque
                    GUI.color = new Color(1f, 0.78f, 0.84f, 0.88f);
                    GUI.DrawTexture(new Rect(tipX - 1f, innerY + 1f, 2f, innerH - 2f), whiteTex);

                    // Gouttelette d'eclaboussure qui avance legerement devant le front de sang
                    float dripCycle = Mathf.Repeat(t * 1.9f, 1f);
                    if (dripCycle < 0.65f && tipX + 6f < innerX + innerW)
                    {
                        float dProg = dripCycle / 0.65f;
                        float dx = tipX + 1.5f + dProg * 4.5f;
                        float dy = innerY + innerH * 0.42f + Mathf.Sin(dProg * Mathf.PI) * -1.8f;
                        GUI.color = new Color(0.95f, 0.16f, 0.30f, (1f - dProg) * 0.85f);
                        GUI.DrawTexture(new Rect(dx, dy, 2.5f, 2.5f), whiteTex);
                    }
                }
            }

            // 4. Graduations en verre discretes (paliers 1K, 1M, 1B, 1T)
            if (milestoneCount > 1)
            {
                for (int i = 1; i < milestoneCount; i++)
                {
                    float mt = (float)i / milestoneCount;
                    float mx = innerX + innerW * mt;
                    bool passed = frac >= mt - 0.002f;
                    GUI.color = passed
                        ? new Color(1f, 0.86f, 0.55f, 0.62f)
                        : new Color(0.55f, 0.44f, 0.62f, 0.48f);
                    GUI.DrawTexture(new Rect(mx - 0.5f, innerY, 1f, 3.5f), whiteTex);
                    GUI.DrawTexture(new Rect(mx - 0.5f, innerY + innerH - 3.5f, 1f, 3.5f), whiteTex);
                }
            }

            // 5. Reflet vitre superieur continu (effet tube de verre gothique)
            GUI.color = new Color(1f, 0.94f, 0.98f, 0.22f);
            GUI.DrawTexture(new Rect(innerX + 1f, innerY + 0.5f, innerW - 2f, 2f), whiteTex);

            // 6. Raccord lumineux sanglant entre le tube et la Lune a droite
            if (frac > 0.72f || won)
            {
                float bridgeAlpha = won ? 0.90f : Mathf.Clamp01((frac - 0.72f) / 0.28f) * 0.75f;
                float bp = 0.7f + 0.3f * Mathf.Sin(t * 7f);
                GUI.color = new Color(0.95f, 0.14f, 0.28f, bridgeAlpha * bp);
                GUI.DrawTexture(new Rect(tubeRect.xMax - 2f, tubeRect.y + 3f, 7f, tubeRect.height - 6f), whiteTex);
            }

            // 7. La Lune a droite (argentee au depart -> se gorge de sang cramoisi jusqu'a 10T)
            DrawTargetMoon(moonRect, frac, pulseT, won, t);

            GUI.color = prev;
        }

        private static void DrawTargetMoon(Rect moonRect, float frac, float pulseT, bool won, float t)
        {
            float breathe = 0.5f + 0.5f * Mathf.Sin(t * (won ? 5.5f : 2.8f));
            float bobY = Mathf.Sin(t * 2.4f) * 0.85f;
            float scaleBoost = (won ? 1.10f : 1f) + pulseT * 0.14f;

            float w = moonRect.width * scaleBoost;
            float h = moonRect.height * scaleBoost;
            Rect r = new Rect(
                moonRect.center.x - w * 0.5f,
                moonRect.center.y - h * 0.5f + bobY,
                w,
                h);

            // Halo lunaire (argente -> sanglant -> or-cramoisi a 10T)
            if (_circleGlowTex != null)
            {
                float haloS = w * (1.55f + 0.18f * breathe + pulseT * 0.25f);
                Color haloCol = won
                    ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#fde047"), 0.5f * breathe)
                    : Color.Lerp(new Color(0.75f, 0.72f, 0.95f, 1f), GameCatalog.Hex("#ef1d42"), Mathf.Pow(frac, 0.75f));
                haloCol.a = 0.22f + frac * 0.34f + breathe * 0.14f + pulseT * 0.22f;
                GUI.color = haloCol;
                GUI.DrawTexture(new Rect(r.center.x - haloS * 0.5f, r.center.y - haloS * 0.5f, haloS, haloS), _circleGlowTex);
            }

            // Lune d'argent de base
            if (_silverMoonTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.96f);
                GUI.DrawTexture(r, _silverMoonTex, ScaleMode.ScaleToFit);
            }

            // Saturation progressive en Lune de Sang de gauche a droite (comme remplie par le tube!)
            if (_bloodMoonTex != null && (frac > 0.02f || won))
            {
                float crimsonRatio = won ? 1f : Mathf.Clamp01(frac * 0.92f + pulseT * 0.15f);
                // Remplissage directionnel depuis le cote gauche (ou arrive le flux de sang)
                float revealFrac = won ? 1f : Mathf.Clamp01(0.18f + frac * 0.82f);
                Rect clipR = new Rect(r.x, r.y, r.width * revealFrac, r.height);
                GUI.color = new Color(1f, 1f, 1f, 0.35f + crimsonRatio * 0.65f);
                GUI.DrawTextureWithTexCoords(clipR, _bloodMoonTex, new Rect(0f, 0f, revealFrac, 1f), true);
            }
        }
    }
}
