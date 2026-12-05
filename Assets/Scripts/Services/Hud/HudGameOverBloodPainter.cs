using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural high-craft renderer for the bloody gothic "GAME OVER" screen:
    /// dark spotlight vignette, top oozing blood curtain, arterial blood splatters,
    /// multi-pass crimson gothic lettering, and 13 staggered viscous blood drips.
    /// </summary>
    public static class HudGameOverBloodPainter
    {
        private readonly struct LetterDripSpec
        {
            public readonly float NormX;
            public readonly float StartOffsetY;
            public readonly float Delay;
            public readonly float CycleSec;
            public readonly float MaxStretch;
            public readonly float FallDist;
            public readonly float Width;

            public LetterDripSpec(float normX, float startOffsetY, float delay, float cycleSec, float maxStretch, float fallDist, float width)
            {
                NormX = normX;
                StartOffsetY = startOffsetY;
                Delay = delay;
                CycleSec = cycleSec;
                MaxStretch = maxStretch;
                FallDist = fallDist;
                Width = width;
            }
        }

        // 13 coulees visqueuses ancrees sous les lettres de "GAME OVER"
        private static readonly LetterDripSpec[] LetterDrips =
        {
            new LetterDripSpec(0.08f, 0.78f, 0.05f, 3.6f, 44f, 68f, 4.4f),
            new LetterDripSpec(0.14f, 0.76f, 0.55f, 4.2f, 28f, 52f, 3.2f),
            new LetterDripSpec(0.22f, 0.79f, 0.22f, 3.9f, 52f, 78f, 4.8f),
            new LetterDripSpec(0.30f, 0.77f, 0.90f, 4.5f, 34f, 56f, 3.6f),
            new LetterDripSpec(0.37f, 0.80f, 0.14f, 3.4f, 48f, 72f, 4.2f),
            new LetterDripSpec(0.43f, 0.76f, 1.20f, 4.8f, 26f, 48f, 3.0f),
            new LetterDripSpec(0.56f, 0.79f, 0.18f, 3.8f, 54f, 80f, 5.0f),
            new LetterDripSpec(0.63f, 0.77f, 0.75f, 4.1f, 32f, 54f, 3.4f),
            new LetterDripSpec(0.71f, 0.80f, 0.30f, 3.5f, 46f, 70f, 4.4f),
            new LetterDripSpec(0.78f, 0.76f, 1.05f, 4.4f, 30f, 52f, 3.4f),
            new LetterDripSpec(0.84f, 0.79f, 0.10f, 3.7f, 50f, 74f, 4.6f),
            new LetterDripSpec(0.90f, 0.78f, 0.62f, 4.3f, 36f, 60f, 3.8f),
            new LetterDripSpec(0.94f, 0.76f, 1.35f, 4.7f, 24f, 44f, 3.0f)
        };

        private static bool _initialized;
        private static Texture2D _darkVignetteTex;
        private static Texture2D _bloodCurtainTex;
        private static Texture2D _bloodSplatterTex;
        private static Texture2D _bloodGlowTex;
        private static Texture2D _bloodBeadTex;

        private static GUIStyle _titleStyle;
        private static Font _titleStyleFont;

        private static void EnsureAssets()
        {
            if (_initialized) return;
            _initialized = true;

            _darkVignetteTex = BuildDarkVignetteTex(192);
            _bloodCurtainTex = BuildTopBloodCurtainTex(256, 64);
            _bloodSplatterTex = BuildBloodSplatterTex(256, 128);
            _bloodGlowTex = BuildRadialGlowTex(128, 64);
            _bloodBeadTex = BuildBloodBeadTex(24, 32);
        }

        private static GUIStyle GetTitleStyle(Font font, int fontSize)
        {
            if (_titleStyle == null || _titleStyleFont != font)
            {
                _titleStyleFont = font;
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold
                };
                if (font != null)
                    _titleStyle.font = font;
            }
            _titleStyle.fontSize = fontSize;
            return _titleStyle;
        }

        public static void DrawDarkBackdropAndCurtain(float uiW, float uiH, float darkAlpha, float curtainT, Texture2D bloodVignetteTex, Texture2D whiteTex)
        {
            EnsureAssets();
            if (darkAlpha <= 0.005f) return;

            Color prev = GUI.color;

            // 1. Vignette abyssale tres sombre autour des bords (garde le vampire tombe visible au centre)
            if (_darkVignetteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(darkAlpha));
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), _darkVignetteTex, ScaleMode.StretchToFill);
            }

            // 2. Vignette sanguine pulsante sur les bords de l'ecran
            if (bloodVignetteTex != null)
            {
                float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 2.4f);
                GUI.color = new Color(0.92f, 0.08f, 0.16f, Mathf.Clamp01(darkAlpha * 0.88f * pulse));
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), bloodVignetteTex, ScaleMode.StretchToFill);
            }

            // 3. Rideau de sang visqueux coulant lentement depuis le bord superieur de l'ecran
            if (_bloodCurtainTex != null && curtainT > 0.01f)
            {
                float ease = EaseOutCubic(curtainT);
                float dripSlide = Mathf.Lerp(-38f, 0f, ease);
                float curtainH = Mathf.Clamp(uiH * 0.14f, 64f, 108f);
                float pulse = 0.90f + 0.10f * Mathf.Sin(Time.unscaledTime * 1.9f);
                GUI.color = new Color(1f, 0.94f, 0.95f, Mathf.Clamp01(ease * 0.92f * pulse));
                GUI.DrawTexture(new Rect(0f, dripSlide, uiW, curtainH), _bloodCurtainTex, ScaleMode.StretchToFill);
            }

            // 4. Liseret sanglant tres fin en haut et en bas
            if (whiteTex != null && curtainT > 0.05f)
            {
                GUI.color = new Color(0.55f, 0.02f, 0.09f, 0.65f * curtainT);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, 3f), whiteTex);
                GUI.DrawTexture(new Rect(0f, uiH - 3f, uiW, 3f), whiteTex);
            }

            GUI.color = prev;
        }

        public static void DrawBloodyGameOverTitle(
            Rect titleRect,
            float revealT,
            float sinceRevealSec,
            Font displayFont,
            Texture2D whiteTex)
        {
            EnsureAssets();
            if (revealT <= 0.005f) return;

            Color prev = GUI.color;
            float ease = EaseOutCubic(revealT);

            // Claque elastique a l'apparition du titre + leger tremblement organique
            float slamScale = Mathf.Lerp(1.24f, 1.0f, ease);
            float tremor = sinceRevealSec < 0.35f
                ? Mathf.Exp(-sinceRevealSec * 12f) * Mathf.Sin(sinceRevealSec * 65f) * 3.5f
                : 0f;

            float w = titleRect.width * slamScale;
            float h = titleRect.height * slamScale;
            Rect r = new Rect(
                titleRect.x + (titleRect.width - w) * 0.5f + tremor,
                titleRect.y + (titleRect.height - h) * 0.5f + (1f - ease) * -14f,
                w,
                h);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.8f);

            // 1. Halo arteriel diffus derriere "GAME OVER"
            if (_bloodGlowTex != null)
            {
                Rect glowR = new Rect(r.x - r.width * 0.24f, r.y - r.height * 0.38f, r.width * 1.48f, r.height * 1.85f);
                GUI.color = new Color(0.76f, 0.03f, 0.12f, (0.52f + 0.14f * pulse) * ease);
                GUI.DrawTexture(glowR, _bloodGlowTex, ScaleMode.StretchToFill);
            }

            // 2. Eclaboussures organiques de sang derriere les lettres
            if (_bloodSplatterTex != null)
            {
                float splatScale = Mathf.Lerp(0.72f, 1.0f, EaseOutCubic(Mathf.Clamp01(revealT * 1.25f)));
                float sw = r.width * 1.18f * splatScale;
                float sh = r.height * 1.65f * splatScale;
                Rect splatR = new Rect(
                    r.x + (r.width - sw) * 0.5f,
                    r.y + (r.height - sh) * 0.5f + 4f,
                    sw,
                    sh);
                GUI.color = new Color(1f, 0.94f, 0.95f, 0.92f * ease);
                GUI.DrawTexture(splatR, _bloodSplatterTex, ScaleMode.StretchToFill);
            }

            // 3. Coulees visqueuses animees degoulinant sous chaque lettre de "GAME OVER"
            if (sinceRevealSec > 0.10f)
            {
                DrawLetterDrips(r, sinceRevealSec - 0.10f, ease, whiteTex);
            }

            // 4. Typographie gothique "GAME OVER" multicouche (ombre abyssale + contour sang noir + corps arteriel + reflet humide)
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(r.height * 0.78f), 38, 76);
            GUIStyle st = GetTitleStyle(displayFont, fontSize);
            const string titleText = "GAME OVER";

            // Ombre portee profonde vers le bas
            st.normal.textColor = new Color(0.03f, 0.0f, 0.01f, 0.92f * ease);
            GUI.Label(new Rect(r.x, r.y + 6f, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), titleText, st);

            // Contour epais sang coagule (8 directions)
            st.normal.textColor = new Color(0.18f, 0.01f, 0.04f, 0.95f * ease);
            float outPx = 2.6f;
            GUI.Label(new Rect(r.x - outPx, r.y, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x + outPx, r.y, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x, r.y - outPx, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x, r.y + outPx, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x - outPx * 0.7f, r.y - outPx * 0.7f, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x + outPx * 0.7f, r.y - outPx * 0.7f, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x - outPx * 0.7f, r.y + outPx * 0.7f, r.width, r.height), titleText, st);
            GUI.Label(new Rect(r.x + outPx * 0.7f, r.y + outPx * 0.7f, r.width, r.height), titleText, st);

            // Couche inferieure sang sombre (effet de gravite / sang qui s'accumule en bas des lettres)
            st.normal.textColor = new Color(0.55f, 0.02f, 0.09f, 0.96f * ease);
            GUI.Label(new Rect(r.x, r.y + 1.5f, r.width, r.height), titleText, st);

            // Corps principal cramoisi arteriel vivant
            Color bloodMain = Color.Lerp(new Color(0.84f, 0.05f, 0.16f, 1f), new Color(0.98f, 0.14f, 0.24f, 1f), pulse * 0.55f);
            bloodMain.a = ease;
            st.normal.textColor = bloodMain;
            GUI.Label(r, titleText, st);

            // Fin reflet liquide brillant sur le haut des lettres
            st.normal.textColor = new Color(1.0f, 0.54f, 0.62f, (0.28f + 0.10f * pulse) * ease);
            GUI.Label(new Rect(r.x, r.y - 1.2f, r.width, r.height), titleText, st);

            GUI.color = prev;
        }

        private static void DrawLetterDrips(Rect titleRect, float elapsed, float masterAlpha, Texture2D whiteTex)
        {
            if (whiteTex == null) return;

            for (int i = 0; i < LetterDrips.Length; i++)
            {
                LetterDripSpec spec = LetterDrips[i];
                float local = elapsed - spec.Delay;
                if (local <= 0f) continue;

                float phase = Mathf.Repeat(local, spec.CycleSec) / spec.CycleSec;
                float x = titleRect.x + titleRect.width * spec.NormX;
                float y0 = titleRect.y + titleRect.height * spec.StartOffsetY;

                // 0.00..0.68 : etirement visqueux de la coulee
                // 0.68..1.00 : la goutte se detache et tombe pendant que le filet se retracte legerement
                float stretchPhase = Mathf.Clamp01(phase / 0.68f);
                float stretchEase = stretchPhase * stretchPhase * (3f - 2f * stretchPhase);
                float strandLen = phase < 0.68f
                    ? spec.MaxStretch * stretchEase
                    : spec.MaxStretch * Mathf.Lerp(1.0f, 0.42f, (phase - 0.68f) / 0.32f);

                float w = spec.Width;
                if (strandLen > 1.5f)
                {
                    // Ombre sombre du filet
                    GUI.color = new Color(0.24f, 0.01f, 0.04f, 0.86f * masterAlpha);
                    GUI.DrawTexture(new Rect(x - w * 0.55f, y0, w * 1.10f, strandLen), whiteTex);

                    // Corps cramoisi arteriel du filet
                    GUI.color = new Color(0.76f, 0.05f, 0.14f, 0.94f * masterAlpha);
                    GUI.DrawTexture(new Rect(x - w * 0.40f, y0, w * 0.80f, strandLen), whiteTex);

                    // Reflet humide sur le cote gauche
                    GUI.color = new Color(1f, 0.56f, 0.64f, 0.50f * masterAlpha);
                    GUI.DrawTexture(new Rect(x - w * 0.22f, y0 + 2f, Mathf.Max(1f, w * 0.22f), Mathf.Max(1f, strandLen - 4f)), whiteTex);
                }

                // Goutte brillante au bout du filet (puis qui chute)
                if (_bloodBeadTex != null)
                {
                    float beadY;
                    float beadScale;
                    float beadAlpha;
                    if (phase < 0.68f)
                    {
                        beadY = y0 + strandLen - 2f;
                        beadScale = Mathf.Lerp(0.55f, 1.05f, stretchEase);
                        beadAlpha = masterAlpha * Mathf.Clamp01(stretchPhase * 2.5f);
                    }
                    else
                    {
                        float fallT = (phase - 0.68f) / 0.32f;
                        beadY = y0 + spec.MaxStretch + fallT * fallT * spec.FallDist;
                        beadScale = Mathf.Lerp(1.05f, 0.72f, fallT);
                        beadAlpha = masterAlpha * (1f - fallT * fallT);
                    }

                    float bw = (w * 2.1f) * beadScale;
                    float bh = (w * 2.8f) * beadScale;
                    GUI.color = new Color(1f, 0.94f, 0.96f, beadAlpha);
                    GUI.DrawTexture(new Rect(x - bw * 0.5f, beadY - bh * 0.25f, bw, bh), _bloodBeadTex, ScaleMode.StretchToFill);
                }
            }
        }

        // =====================================================================
        // TEXTURES PROCEDURALES EN CACHE (GENERATION UNIQUE)
        // =====================================================================
        private static Texture2D BuildDarkVignetteTex(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                // Texture2D y=0 est en bas, OnGUI dessine y=0 en haut : on centre l'ouverture sur la zone du vampire (~42% du haut)
                float ny = 1f - ((y + 0.5f) / size); // 0 = haut ecran, 1 = bas ecran
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float dx = (nx - 0.5f) * 1.45f;
                    float dy = (ny - 0.42f) * 1.65f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.SmoothStep(0.18f, 0.95f, dist);
                    float alpha = Mathf.Lerp(0.08f, 0.92f, edge);
                    // Assombrissement supplementaire en bas pour la lisibilite du panneau recap
                    if (ny > 0.56f)
                    {
                        float bot = Mathf.SmoothStep(0.56f, 0.78f, ny);
                        alpha = Mathf.Max(alpha, bot * 0.74f);
                    }
                    px[y * size + x] = new Color(0.025f, 0.002f, 0.008f, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildTopBloodCurtainTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[w * h];
            Color deep = new Color(0.26f, 0.01f, 0.04f, 1f);
            Color mid = new Color(0.68f, 0.04f, 0.12f, 1f);
            Color bright = new Color(0.90f, 0.10f, 0.22f, 1f);

            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)w;
                // Profil organique de coulees de sang le long du bord superieur
                float wave = 0.24f
                    + 0.18f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(nx * Mathf.PI * 10f + 0.4f), 2.2f)
                    + 0.26f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(nx * Mathf.PI * 18f + 1.9f), 3.6f)
                    + 0.24f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(nx * Mathf.PI * 26f - 0.7f), 5.0f);
                float dripLen = Mathf.Clamp(wave, 0.14f, 0.94f);

                for (int y = 0; y < h; y++)
                {
                    // ny = 0 en haut de l'ecran (y = h-1 dans Texture2D), ny = 1 en bas du rideau
                    float ny = 1f - ((y + 0.5f) / h);
                    float d = dripLen - ny;
                    if (d <= 0f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float edgeAlpha = Mathf.SmoothStep(0f, 0.08f, d);
                    float grad = Mathf.Clamp01(ny / Mathf.Max(0.01f, dripLen));
                    Color c = Color.Lerp(deep, mid, Mathf.Clamp01(grad * 1.15f));
                    if (grad > 0.74f)
                        c = Color.Lerp(c, bright, (grad - 0.74f) / 0.26f * 0.65f);
                    c.a = edgeAlpha * Mathf.Lerp(0.95f, 0.82f, grad);
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBloodSplatterTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color clot = new Color(0.24f, 0.01f, 0.05f, 0.90f);
            Color dark = new Color(0.54f, 0.02f, 0.10f, 0.88f);
            Color mid = new Color(0.80f, 0.06f, 0.16f, 0.86f);
            Color hi = new Color(0.98f, 0.26f, 0.36f, 0.72f);

            int seed = 73319;
            // Taches centrales irregulieres derriere "GAME OVER"
            for (int i = 0; i < 22; i++)
            {
                float cx = w * (0.12f + NextRand01(ref seed) * 0.76f);
                float cy = h * (0.30f + NextRand01(ref seed) * 0.44f);
                float rx = 10f + NextRand01(ref seed) * 26f;
                float ry = 7f + NextRand01(ref seed) * 18f;
                Color col = (i % 3 == 0) ? clot : (i % 2 == 0 ? dark : mid);
                StampSoftEllipse(px, w, h, cx, cy, rx, ry, col);
            }

            // Gouttelettes projetees radialement autour du titre
            for (int i = 0; i < 64; i++)
            {
                float ang = NextRand01(ref seed) * Mathf.PI * 2f;
                float dist = 0.20f + Mathf.Pow(NextRand01(ref seed), 0.75f) * 0.32f;
                float cx = w * (0.5f + Mathf.Cos(ang) * dist * 1.45f);
                float cy = h * (0.5f + Mathf.Sin(ang) * dist * 1.15f);
                float r = 1.6f + NextRand01(ref seed) * 4.8f;
                Color col = (i % 4 == 0) ? hi : (i % 2 == 0 ? mid : dark);
                StampSoftEllipse(px, w, h, cx, cy, r * 1.2f, r, col);
            }

            // Fines eclaboussures allongees (stries de projection)
            for (int i = 0; i < 16; i++)
            {
                float sx = w * (0.15f + NextRand01(ref seed) * 0.70f);
                float sy = h * (0.28f + NextRand01(ref seed) * 0.44f);
                float ang = (NextRand01(ref seed) - 0.5f) * Mathf.PI * 1.6f;
                float len = 10f + NextRand01(ref seed) * 22f;
                for (int s = 0; s < 10; s++)
                {
                    float u = s / 9f;
                    float pxX = sx + Mathf.Cos(ang) * len * u;
                    float pxY = sy + Mathf.Sin(ang) * len * u;
                    float rad = Mathf.Lerp(3.2f, 0.9f, u);
                    StampSoftEllipse(px, w, h, pxX, pxY, rad, rad, u > 0.6f ? mid : dark);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRadialGlowTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float dy = ((y + 0.5f) / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) / w - 0.5f) * 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBloodBeadTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                // ny=0 en haut (pointe fine de la goutte), ny=1 en bas (bulbe rond)
                float ny = 1f - ((y + 0.5f) / h);
                float radius = ny < 0.58f
                    ? Mathf.Lerp(0.06f, 0.44f, Mathf.Pow(ny / 0.58f, 0.85f))
                    : 0.44f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((ny - 0.58f) / 0.42f, 2f)));

                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w - 0.5f;
                    float dist = Mathf.Abs(nx);
                    if (radius <= 0.001f || dist > radius)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float norm = dist / radius;
                    float edge = Mathf.SmoothStep(1f, 0.78f, norm);
                    Color c = Color.Lerp(new Color(0.86f, 0.08f, 0.19f, 1f), new Color(0.32f, 0.01f, 0.05f, 1f), norm * norm);
                    // Reflet humide sur le flanc gauche du bulbe
                    float specDx = (nx + 0.14f) / 0.16f;
                    float specDy = (ny - 0.60f) / 0.18f;
                    float spec = Mathf.Clamp01(1f - (specDx * specDx + specDy * specDy));
                    if (spec > 0f)
                        c = Color.Lerp(c, new Color(1f, 0.72f, 0.78f, 1f), spec * 0.78f);
                    c.a = edge;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static void StampSoftEllipse(Color[] px, int w, int h, float cx, float cy, float rx, float ry, Color col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1f));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rx + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1f));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + ry + 1f));

            for (int y = y0; y <= y1; y++)
            {
                float dy = (y - cy) / Mathf.Max(0.1f, ry);
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) / Mathf.Max(0.1f, rx);
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= 1f) continue;
                    float alpha = col.a * Mathf.SmoothStep(1f, 0.35f, Mathf.Sqrt(d2));
                    int idx = y * w + x;
                    Color dst = px[idx];
                    float outA = alpha + dst.a * (1f - alpha);
                    if (outA > 0.0001f)
                    {
                        px[idx] = new Color(
                            (col.r * alpha + dst.r * dst.a * (1f - alpha)) / outA,
                            (col.g * alpha + dst.g * dst.a * (1f - alpha)) / outA,
                            (col.b * alpha + dst.b * dst.a * (1f - alpha)) / outA,
                            outA);
                    }
                }
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private static float NextRand01(ref int state)
        {
            state = state * 1664525 + 1013904223;
            return ((state >> 8) & 0x00FFFFFF) / 16777215f;
        }

#if UNITY_EDITOR
        public static void EnsureAssetsForEditor() => EnsureAssets();
        public static Texture2D EditorDarkVignetteTex => _darkVignetteTex;
        public static Texture2D EditorBloodCurtainTex => _bloodCurtainTex;
        public static Texture2D EditorBloodSplatterTex => _bloodSplatterTex;
        public static Texture2D EditorBloodGlowTex => _bloodGlowTex;
        public static Texture2D EditorBloodBeadTex => _bloodBeadTex;
        public static int EditorDripCount => LetterDrips.Length;

        public static void EditorGetDripSpec(
            int index,
            out float normX, out float startOffsetY, out float delay,
            out float cycleSec, out float maxStretch, out float fallDist, out float width)
        {
            LetterDripSpec s = LetterDrips[index];
            normX = s.NormX;
            startOffsetY = s.StartOffsetY;
            delay = s.Delay;
            cycleSec = s.CycleSec;
            maxStretch = s.MaxStretch;
            fallDist = s.FallDist;
            width = s.Width;
        }
#endif
    }
}
