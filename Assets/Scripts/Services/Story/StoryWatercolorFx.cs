using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Live-drawing watercolor engine for the 6-page story cinematic:
    /// drives the GPU StoryInkWatercolor shader (Stage 1 live sepia dip-pen ink drawing +
    /// Stage 2 choreographed watercolor splash blooms), draws dynamic live dip-pen nib & bursting
    /// watercolor splatter overlays, and renders rich kinetic living scene motion per page.
    /// </summary>
    public sealed partial class StoryWatercolorFx
    {
        private const string ShaderResourcePath = "GothicArt/Story/StoryInkWatercolor";
        private static readonly Color ParchmentBase = CatalogColors.Hex("#ead9b7");
        private static readonly Color SketchInk = CatalogColors.Hex("#24150e");

        private static readonly int PropSketchProgress = Shader.PropertyToID("_SketchProgress");
        private static readonly int PropWashProgress = Shader.PropertyToID("_WashProgress");
        private static readonly int PropTimeSec = Shader.PropertyToID("_TimeSec");
        private static readonly int PropBrightness = Shader.PropertyToID("_Brightness");
        private static readonly int PropSeed = Shader.PropertyToID("_Seed");
        private static readonly int PropParchmentCol = Shader.PropertyToID("_ParchmentCol");
        private static readonly int PropInkCol = Shader.PropertyToID("_InkCol");
        private static readonly int PropSplashTintA = Shader.PropertyToID("_SplashTintA");
        private static readonly int PropSplashTintB = Shader.PropertyToID("_SplashTintB");
        private static readonly int PropSplash0 = Shader.PropertyToID("_Splash0");
        private static readonly int PropSplash1 = Shader.PropertyToID("_Splash1");
        private static readonly int PropSplash2 = Shader.PropertyToID("_Splash2");
        private static readonly int PropSplash3 = Shader.PropertyToID("_Splash3");

        private readonly struct PagePaintProfile
        {
            public readonly float Seed;
            public readonly Color TintA, TintB;
            public readonly Vector4 Splash0, Splash1, Splash2, Splash3;
            public readonly Vector2[] NibPath;

            public PagePaintProfile(float seed, Color tintA, Color tintB, Vector4 s0, Vector4 s1, Vector4 s2, Vector4 s3, Vector2[] nibPath)
            {
                Seed = seed; TintA = tintA; TintB = tintB;
                Splash0 = s0; Splash1 = s1; Splash2 = s2; Splash3 = s3;
                NibPath = nibPath;
            }

            public Vector4 GetSplash(int i) => i == 0 ? Splash0 : (i == 1 ? Splash1 : (i == 2 ? Splash2 : Splash3));
        }

        private static readonly PagePaintProfile[] Profiles =
        {
            // Page I: SunBeams — golden dawn & scorched crimson-ember
            new PagePaintProfile(1.37f, new Color(0.88f, 0.62f, 0.20f, 1f), new Color(0.68f, 0.14f, 0.16f, 1f),
                new Vector4(0.66f, 0.28f, 0.00f, 1.06f), new Vector4(0.32f, 0.56f, 0.15f, 1.02f),
                new Vector4(0.52f, 0.44f, 0.29f, 0.98f), new Vector4(0.20f, 0.34f, 0.43f, 0.94f),
                new[] { new Vector2(0.68f, 0.22f), new Vector2(0.54f, 0.38f), new Vector2(0.34f, 0.52f), new Vector2(0.26f, 0.62f), new Vector2(0.76f, 0.58f) }),

            // Page II: CrimsonEclipse — deep blood-red & antique astrolabe gold
            new PagePaintProfile(2.71f, new Color(0.70f, 0.08f, 0.15f, 1f), new Color(0.82f, 0.62f, 0.24f, 1f),
                new Vector4(0.50f, 0.37f, 0.00f, 1.08f), new Vector4(0.50f, 0.64f, 0.15f, 1.00f),
                new Vector4(0.26f, 0.42f, 0.29f, 0.98f), new Vector4(0.76f, 0.44f, 0.42f, 0.96f),
                new[] { new Vector2(0.50f, 0.26f), new Vector2(0.62f, 0.37f), new Vector2(0.38f, 0.39f), new Vector2(0.50f, 0.64f), new Vector2(0.74f, 0.52f) }),

            // Page III: MorganaOrb — royal lunar violet & crimson-gold
            new PagePaintProfile(4.19f, new Color(0.48f, 0.16f, 0.66f, 1f), new Color(0.76f, 0.12f, 0.24f, 1f),
                new Vector4(0.38f, 0.33f, 0.00f, 1.06f), new Vector4(0.64f, 0.38f, 0.15f, 1.02f),
                new Vector4(0.48f, 0.60f, 0.29f, 1.00f), new Vector4(0.24f, 0.50f, 0.42f, 0.94f),
                new[] { new Vector2(0.38f, 0.33f), new Vector2(0.48f, 0.24f), new Vector2(0.64f, 0.38f), new Vector2(0.50f, 0.62f), new Vector2(0.24f, 0.52f) }),

            // Page IV: NightMist — misty sepia-indigo & warm streetlamp gold
            new PagePaintProfile(5.63f, new Color(0.25f, 0.28f, 0.46f, 1f), new Color(0.84f, 0.62f, 0.24f, 1f),
                new Vector4(0.42f, 0.44f, 0.00f, 1.06f), new Vector4(0.66f, 0.54f, 0.16f, 1.02f),
                new Vector4(0.26f, 0.24f, 0.30f, 0.98f), new Vector4(0.78f, 0.32f, 0.43f, 0.96f),
                new[] { new Vector2(0.24f, 0.24f), new Vector2(0.42f, 0.42f), new Vector2(0.58f, 0.54f), new Vector2(0.76f, 0.40f), new Vector2(0.30f, 0.64f) }),

            // Page V: CampusLanterns — warm festive lantern gold & crimson ribbons
            new PagePaintProfile(7.09f, new Color(0.90f, 0.66f, 0.22f, 1f), new Color(0.70f, 0.12f, 0.20f, 1f),
                new Vector4(0.50f, 0.38f, 0.00f, 1.08f), new Vector4(0.26f, 0.50f, 0.15f, 1.02f),
                new Vector4(0.74f, 0.34f, 0.29f, 1.00f), new Vector4(0.48f, 0.62f, 0.42f, 0.96f),
                new[] { new Vector2(0.22f, 0.48f), new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.28f), new Vector2(0.74f, 0.46f), new Vector2(0.48f, 0.62f) }),

            // Page VI: VampireGlint — vivid crimson & luminous moonlight gold
            new PagePaintProfile(8.83f, new Color(0.78f, 0.08f, 0.18f, 1f), new Color(0.86f, 0.68f, 0.30f, 1f),
                new Vector4(0.50f, 0.35f, 0.00f, 1.06f), new Vector4(0.50f, 0.54f, 0.14f, 1.02f),
                new Vector4(0.24f, 0.30f, 0.28f, 0.98f), new Vector4(0.76f, 0.32f, 0.40f, 0.98f),
                new[] { new Vector2(0.44f, 0.34f), new Vector2(0.56f, 0.34f), new Vector2(0.50f, 0.52f), new Vector2(0.26f, 0.32f), new Vector2(0.74f, 0.28f) })
        };

        private bool _shaderLookupDone;
        private Material _paintMatIncoming;
        private Material _paintMatOutgoing;
        private Texture2D[] _blotchTex;
        private Texture2D _splatterTex, _quillSparkTex, _arcaneRingTex, _smokeWispTex, _beamTex, _starGlintTex;

        public void DrawLiveIllustratedPage(
            Rect drawRect, Texture2D tex, StoryPageFxKind fxKind,
            float sketchProgress, float washProgress, float globalTime,
            float brightness, bool isOutgoing, Texture2D whiteTex)
        {
            if (tex == null) return;
            EnsureMaterials();

            Material mat = isOutgoing ? _paintMatOutgoing : _paintMatIncoming;
            if (mat != null)
            {
                if (Event.current != null && Event.current.type != EventType.Repaint) return;
                PagePaintProfile p = GetPagePaintProfile(fxKind);
                mat.mainTexture = tex;
                mat.SetFloat(PropSketchProgress, Mathf.Clamp01(sketchProgress));
                mat.SetFloat(PropWashProgress, Mathf.Clamp01(washProgress));
                mat.SetFloat(PropTimeSec, globalTime);
                mat.SetFloat(PropBrightness, brightness);
                mat.SetFloat(PropSeed, p.Seed);
                mat.SetColor(PropParchmentCol, ParchmentBase);
                mat.SetColor(PropInkCol, SketchInk);
                mat.SetColor(PropSplashTintA, p.TintA);
                mat.SetColor(PropSplashTintB, p.TintB);
                mat.SetVector(PropSplash0, p.Splash0);
                mat.SetVector(PropSplash1, p.Splash1);
                mat.SetVector(PropSplash2, p.Splash2);
                mat.SetVector(PropSplash3, p.Splash3);
                Graphics.DrawTexture(drawRect, tex, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, mat);
                return;
            }

            // Graceful fallback when custom shader is unsupported
            if (whiteTex != null)
            {
                GUI.color = new Color(ParchmentBase.r * brightness, ParchmentBase.g * brightness, ParchmentBase.b * brightness, 1f);
                GUI.DrawTexture(drawRect, whiteTex);
            }
            float revealAlpha = Mathf.Clamp01(sketchProgress * 0.45f + washProgress * 0.55f);
            GUI.color = new Color(brightness, brightness * 0.99f, brightness * 0.96f, revealAlpha);
            GUI.DrawTexture(drawRect, tex, ScaleMode.StretchToFill);
        }

        public void DrawLivePaintingOverlay(
            Rect drawRect, StoryPageFxKind fxKind, float sketchProgress, float washProgress,
            float globalTime, float alphaMult, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            if (sketchProgress >= 0.99f && washProgress >= 0.99f) return;
            EnsureProceduralTextures();

            PagePaintProfile profile = GetPagePaintProfile(fxKind);

            if (sketchProgress > 0.01f && sketchProgress < 0.98f)
            {
                float nibFade = Mathf.Clamp01(sketchProgress * 6f) * Mathf.Clamp01((0.98f - sketchProgress) * 6f) * alphaMult;
                DrawLiveQuillNib(drawRect, profile, sketchProgress, globalTime, nibFade, softGlowTex, whiteTex, scale);
            }

            if (washProgress > 0.01f && washProgress < 0.99f)
                DrawBurstingWatercolorSplashes(drawRect, profile, washProgress, globalTime, alphaMult, softGlowTex, whiteTex, scale);
        }

        public void DrawKineticSceneFx(
            StoryPageFxKind kind, float ox, float oy, float w, float h,
            float pageTime, float globalTime, float paintCompleteBlend,
            float alphaMult, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            EnsureProceduralTextures();
            float liveAlpha = alphaMult * Mathf.Lerp(0.30f, 1.0f, Mathf.Clamp01(paintCompleteBlend));
            if (liveAlpha <= 0.005f) return;

            switch (kind)
            {
                case StoryPageFxKind.SunBeams: DrawSunBeamsFx(ox, oy, w, h, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.CrimsonEclipse: DrawCrimsonEclipseFx(ox, oy, w, h, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.MorganaOrb: DrawMorganaOrbFx(ox, oy, w, h, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.NightMist: DrawNightMistFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.CampusLanterns: DrawCampusLanternsFx(ox, oy, w, h, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.VampireGlint: DrawVampireGlintFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.VictoryBloodMoon: DrawVictoryBloodMoonFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.VictoryCastleRise: DrawVictoryCastleRiseFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.VictoryVampiresFree: DrawVictoryVampiresFreeFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
                case StoryPageFxKind.VictoryVampireKing: DrawVictoryVampireKingFx(ox, oy, w, h, pageTime, globalTime, liveAlpha, softGlowTex, whiteTex, scale); break;
            }
        }

        private void DrawLiveQuillNib(
            Rect drawRect, PagePaintProfile profile, float sketchProgress, float globalTime,
            float nibFade, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D dotTex = softGlowTex != null ? softGlowTex : whiteTex;
            for (int i = 1; i <= 8; i++)
            {
                Vector2 p = SampleNibPoint(profile, Mathf.Clamp01(sketchProgress - i * 0.015f), globalTime);
                float px = drawRect.x + drawRect.width * p.x;
                float py = drawRect.y + drawRect.height * p.y;
                float sz = (5.5f - i * 0.42f) * scale;
                GUI.color = new Color(SketchInk.r, SketchInk.g, SketchInk.b, (1f - i / 9f) * 0.42f * nibFade);
                GUI.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), dotTex);
            }

            Vector2 tip = SampleNibPoint(profile, sketchProgress, globalTime);
            float tx = drawRect.x + drawRect.width * tip.x;
            float ty = drawRect.y + drawRect.height * tip.y;

            if (softGlowTex != null)
                DrawCenteredTex(tx, ty, 24f * scale, new Color(0.96f, 0.80f, 0.46f, 0.28f * nibFade), softGlowTex);

            if (_quillSparkTex != null)
            {
                float nibSize = 34f * scale * (0.92f + 0.14f * Mathf.Sin(globalTime * 19f));
                GUI.color = new Color(1f, 0.94f, 0.80f, 0.90f * nibFade);
                GUI.DrawTexture(new Rect(tx - nibSize * 0.5f, ty - nibSize * 0.5f, nibSize, nibSize), _quillSparkTex);
            }

            for (int d = 0; d < 6; d++)
            {
                float phase = sketchProgress * 5.2f + d * 0.19f;
                float cycle = Frac(phase);
                float ang = profile.Seed * 3.1f + d * 1.18f + Mathf.Floor(phase) * 2.1f;
                float dist = (6f + cycle * 32f) * scale;
                float dx = tx + Mathf.Cos(ang) * dist;
                float dy = ty + Mathf.Sin(ang) * dist + cycle * cycle * 14f * scale;
                float dsz = (3.4f - cycle * 1.4f) * scale;
                GUI.color = new Color(SketchInk.r, SketchInk.g, SketchInk.b, 0.62f * (1f - cycle) * nibFade);
                GUI.DrawTexture(new Rect(dx - dsz * 0.5f, dy - dsz * 0.5f, dsz, dsz), dotTex);
            }
        }

        private void DrawBurstingWatercolorSplashes(
            Rect drawRect, PagePaintProfile profile, float washProgress, float globalTime,
            float alphaMult, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D dropTex = softGlowTex != null ? softGlowTex : whiteTex;
            float minDim = Mathf.Min(drawRect.width, drawRect.height);

            for (int i = 0; i < 4; i++)
            {
                Vector4 sp = profile.GetSplash(i);
                float localT = Mathf.Clamp01((washProgress - sp.z) / 0.62f);
                if (localT <= 0.002f || localT >= 0.998f) continue;

                float elastic = 1f - Mathf.Pow(1f - localT, 3.0f);
                float pop = 1f + 0.08f * Mathf.Sin(Mathf.Min(1f, localT * 2.4f) * Mathf.PI);
                float splashAlpha = Mathf.Pow(Mathf.Sin(localT * Mathf.PI), 0.72f) * (1f - 0.35f * localT) * alphaMult;

                float cx = drawRect.x + drawRect.width * sp.x;
                float cy = drawRect.y + drawRect.height * sp.y;
                Color tint = (i % 2 == 0) ? profile.TintA : profile.TintB;
                Color accent = (i % 2 == 0) ? profile.TintB : profile.TintA;

                float baseDiam = minDim * (0.48f * sp.w);
                float blotchSize = baseDiam * (0.24f + 0.92f * elastic) * pop;
                float rotDeg = (profile.Seed * 37f + i * 79f) + localT * (i % 2 == 0 ? 14f : -12f);

                Texture2D blotch = _blotchTex != null ? _blotchTex[i % _blotchTex.Length] : null;
                if (blotch != null)
                    DrawRotatedTexture(new Rect(cx - blotchSize * 0.5f, cy - blotchSize * 0.5f, blotchSize, blotchSize), rotDeg, new Color(tint.r, tint.g, tint.b, 0.52f * splashAlpha), blotch);

                if (_splatterTex != null)
                {
                    float sprayT = Mathf.Clamp01(localT * 1.25f);
                    float spraySize = baseDiam * (0.36f + 1.18f * (1f - Mathf.Pow(1f - sprayT, 2.6f)));
                    DrawRotatedTexture(new Rect(cx - spraySize * 0.5f, cy - spraySize * 0.5f, spraySize, spraySize), -rotDeg * 0.75f + 24f, new Color(tint.r, tint.g, tint.b, Mathf.Sin(sprayT * Mathf.PI) * 0.62f * alphaMult), _splatterTex);
                }

                for (int d = 0; d < 8; d++)
                {
                    float ang = (d / 8f) * Mathf.PI * 2f + profile.Seed * 1.7f + i * 1.31f;
                    float rad = baseDiam * (0.34f + 0.28f * Frac(d * 0.37f + i * 0.23f)) * (0.18f + 0.96f * elastic);
                    float dx = cx + Mathf.Cos(ang) * rad;
                    float dy = cy + Mathf.Sin(ang) * rad * 0.85f + localT * localT * 26f * scale;
                    float dsz = (5.2f + (d % 3) * 3.0f) * scale * (1.0f - localT * 0.38f);
                    Color dCol = (d % 3 == 0) ? accent : tint;
                    GUI.color = new Color(dCol.r, dCol.g, dCol.b, 0.72f * splashAlpha * (0.7f + 0.3f * Mathf.Sin(globalTime * 4f + d)));
                    GUI.DrawTexture(new Rect(dx - dsz * 0.5f, dy - dsz * 0.5f, dsz, dsz * 1.15f), dropTex);
                }
            }
        }

        private void DrawSunBeamsFx(float ox, float oy, float w, float h, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D moteTex = softGlowTex != null ? softGlowTex : whiteTex;
            if (_beamTex != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float pulse = 0.64f + 0.36f * Mathf.Sin(t * (1.35f + i * 0.42f) + i * 1.8f);
                    float bx = ox + w * (0.40f + i * 0.14f) + Mathf.Sin(t * 0.55f + i) * 16f * scale;
                    GUI.color = new Color(1.00f, 0.89f, 0.56f, 0.16f * pulse * a);
                    GUI.DrawTexture(new Rect(bx, oy - h * 0.05f, w * (0.24f + i * 0.045f), h * 0.94f), _beamTex);
                }
            }

            if (_smokeWispTex != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    float prog = Frac(i * 0.21f + t * (0.12f + (i % 3) * 0.025f));
                    float sx = ox + w * (0.24f + 0.16f * Frac(i * 0.37f)) + Mathf.Sin(t * 2.0f + i * 1.9f) * 14f * scale;
                    float sy = oy + h * (0.66f - prog * 0.36f);
                    float sw = (34f + prog * 36f) * scale;
                    float sh = (56f + prog * 44f) * scale;
                    DrawRotatedTexture(new Rect(sx - sw * 0.5f, sy - sh * 0.5f, sw, sh), Mathf.Sin(t * 1.6f + i) * 18f, new Color(0.86f, 0.78f, 0.68f, 0.28f * Mathf.Sin(prog * Mathf.PI) * a), _smokeWispTex);
                }
            }

            for (int i = 0; i < 16; i++)
            {
                float seed = i * 1.73f;
                float px = ox + w * (0.32f + 0.62f * Frac(0.17f * i + t * 0.016f * (i % 2 == 0 ? 1f : -1f))) + Mathf.Sin(t * 1.4f + seed) * 11f * scale;
                float py = oy + h * (0.08f + 0.66f * Frac(0.29f * i + t * 0.024f));
                float sz = (3.5f + (i % 3) * 2.4f) * scale;
                GUI.color = new Color(1.0f, 0.93f, 0.66f, 0.55f * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 2.5f + seed * 2f))) * a);
                GUI.DrawTexture(new Rect(px, py, sz, sz), moteTex);
            }
        }

        private void DrawCrimsonEclipseFx(float ox, float oy, float w, float h, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            float cx = ox + w * 0.50f, cy = oy + h * 0.37f;
            float breath = 0.85f + 0.15f * Mathf.Sin(t * 2.1f);

            if (softGlowTex != null)
            {
                DrawCenteredTex(cx, cy, w * 0.26f * breath, new Color(0.76f, 0.08f, 0.14f, 0.28f * a), softGlowTex);
                DrawCenteredTex(cx, cy, w * 0.14f * (0.92f + 0.08f * Mathf.Cos(t * 3.0f)), new Color(0.95f, 0.42f, 0.18f, 0.16f * breath * a), softGlowTex);
            }

            if (_arcaneRingTex != null)
            {
                float rOuter = w * 0.26f, rInner = w * 0.17f;
                DrawRotatedTexture(new Rect(cx - rOuter, cy - rOuter, rOuter * 2f, rOuter * 2f), t * 8.5f, new Color(0.84f, 0.64f, 0.26f, 0.36f * a), _arcaneRingTex);
                DrawRotatedTexture(new Rect(cx - rInner, cy - rInner, rInner * 2f, rInner * 2f), -t * 13.0f, new Color(0.76f, 0.12f, 0.20f, 0.42f * breath * a), _arcaneRingTex);
            }

            Texture2D sparkTex = softGlowTex != null ? softGlowTex : whiteTex;
            for (int i = 0; i < 6; i++)
            {
                float prog = Frac(i * 0.17f + t * (0.28f + (i % 2) * 0.07f));
                float dx = cx + (i - 2.5f) * 6.5f * scale + Mathf.Sin(t * 2.4f + i) * 3f * scale;
                float dy = cy + h * (0.08f + prog * prog * 0.25f);
                float dw = (3.2f + (i % 2) * 1.4f) * scale;
                GUI.color = new Color(0.78f, 0.06f, 0.14f, 0.72f * Mathf.Sin(prog * Mathf.PI) * a);
                GUI.DrawTexture(new Rect(dx - dw * 0.5f, dy - dw, dw, dw * 2.2f), sparkTex);
            }

            for (int i = 0; i < 16; i++)
            {
                float ang = t * (0.34f + (i % 4) * 0.12f) + i * 0.85f;
                float rad = w * (0.10f + (i % 5) * 0.045f);
                float px = cx + Mathf.Cos(ang) * rad, py = cy + Mathf.Sin(ang) * rad * 0.68f;
                float sz = (3.5f + (i % 3) * 2.0f) * scale;
                float tw = 0.40f + 0.60f * Mathf.Abs(Mathf.Sin(t * 2.8f + i * 1.4f));
                GUI.color = (i % 2 == 0) ? new Color(0.86f, 0.12f, 0.20f, 0.60f * tw * a) : new Color(0.88f, 0.68f, 0.32f, 0.50f * tw * a);
                GUI.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), sparkTex);
            }
        }

        private void DrawMorganaOrbFx(float ox, float oy, float w, float h, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            float pulse = 0.80f + 0.20f * Mathf.Sin(t * 2.7f);
            float orbX = ox + w * 0.38f, orbY = oy + h * 0.33f;

            if (softGlowTex != null)
            {
                float rad = w * 0.145f * pulse;
                DrawCenteredTex(orbX, orbY, rad, new Color(0.62f, 0.26f, 0.84f, 0.28f * pulse * a), softGlowTex);
                DrawCenteredTex(orbX, orbY, rad * 0.58f, new Color(0.96f, 0.78f, 0.38f, 0.26f * pulse * a), softGlowTex);
                DrawCenteredTex(ox + w * 0.62f, oy + h * 0.36f, w * 0.12f, new Color(0.75f, 0.14f, 0.24f, 0.16f * pulse * a), softGlowTex);
            }

            if (_arcaneRingTex != null)
            {
                float r1 = w * 0.115f * (0.94f + 0.06f * pulse), r2 = w * 0.075f;
                DrawRotatedTexture(new Rect(orbX - r1, orbY - r1, r1 * 2f, r1 * 2f), t * 22f, new Color(0.82f, 0.54f, 0.98f, 0.48f * pulse * a), _arcaneRingTex);
                DrawRotatedTexture(new Rect(orbX - r2, orbY - r2, r2 * 2f, r2 * 2f), -t * 34f, new Color(0.98f, 0.82f, 0.42f, 0.45f * a), _arcaneRingTex);
            }

            Texture2D sparkTex = softGlowTex != null ? softGlowTex : whiteTex;
            for (int i = 0; i < 10; i++)
            {
                float ang = t * (1.25f + (i % 3) * 0.35f) + i * 0.63f;
                float rad = w * (0.045f + (i % 4) * 0.022f);
                float sz = (4.0f + (i % 3) * 1.8f) * scale;
                GUI.color = (i % 2 == 0) ? new Color(0.84f, 0.56f, 1.0f, 0.68f * a) : new Color(1.0f, 0.84f, 0.44f, 0.64f * a);
                GUI.DrawTexture(new Rect(orbX + Mathf.Cos(ang) * rad - sz * 0.5f, orbY + Mathf.Sin(ang) * rad * 0.86f - sz * 0.5f, sz, sz), sparkTex);
            }

            for (int i = 0; i < 14; i++)
            {
                float prog = Frac(i * 0.19f + t * (0.095f + (i % 3) * 0.025f));
                float px = ox + w * (0.50f + 0.26f * Frac(i * 0.31f)) + Mathf.Sin(t * 2.2f + i) * 9f * scale;
                float py = oy + h * (0.72f - prog * 0.56f);
                float dw = (3.2f + (i % 2) * 1.6f) * scale;
                GUI.color = new Color(0.76f, 0.09f, 0.18f, 0.58f * Mathf.Sin(prog * Mathf.PI) * a);
                GUI.DrawTexture(new Rect(px, py, dw, dw * 1.9f), sparkTex);
            }
        }

        private void DrawNightMistFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            Texture2D mistTex = _smokeWispTex != null ? _smokeWispTex : softGlowTex;
            if (mistTex != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    float flow = Frac(i * 0.19f + t * (0.026f + i * 0.005f));
                    float mw = w * (0.44f + (i % 3) * 0.12f), mh = h * (0.16f + (i % 2) * 0.06f);
                    float mx = ox - mw * 0.45f + flow * (w + mw * 0.88f);
                    float my = oy + h * (0.42f + i * 0.055f) + Mathf.Sin(t * 0.85f + i * 1.7f) * 9f * scale;
                    GUI.color = new Color(0.84f, 0.78f, 0.67f, 0.17f * a);
                    GUI.DrawTexture(new Rect(mx, my, mw, mh), mistTex);
                }
            }

            if (softGlowTex != null)
            {
                float[] sx = { 0.22f, 0.46f, 0.76f }, sy = { 0.34f, 0.30f, 0.36f };
                for (int i = 0; i < sx.Length; i++)
                {
                    float flk = 0.76f + 0.18f * Mathf.Sin(t * (4.1f + i * 1.3f) + i) + 0.06f * Mathf.Sin(t * 11.7f + i * 2.1f);
                    DrawCenteredTex(ox + w * sx[i], oy + h * sy[i], w * 0.085f * flk, new Color(1.0f, 0.78f, 0.36f, 0.22f * flk * a), softGlowTex);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                float prog = Frac(0.18f * i + pageTime * (0.055f + i * 0.011f));
                float bx = ox + w * (1.06f - prog * 1.16f);
                float by = oy + h * (0.09f + i * 0.048f) + Mathf.Sin(t * 4.4f + i * 2.1f) * 9f * scale;
                DrawInkBat(bx, by, (19f + (i % 2) * 6f) * scale, t * 9.0f + i, 0.66f * a, whiteTex);
            }
        }

        private void DrawCampusLanternsFx(float ox, float oy, float w, float h, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            if (softGlowTex != null)
            {
                float[] lx = { 0.18f, 0.34f, 0.50f, 0.66f, 0.80f, 0.27f }, ly = { 0.28f, 0.22f, 0.26f, 0.23f, 0.30f, 0.42f };
                for (int i = 0; i < lx.Length; i++)
                {
                    float sway = Mathf.Sin(t * (1.7f + i * 0.23f) + i * 1.4f) * 5.5f * scale;
                    float tw = 0.74f + 0.26f * Mathf.Sin(t * (3.1f + i * 0.7f) + i * 1.8f);
                    DrawCenteredTex(ox + w * lx[i] + sway, oy + h * ly[i], w * (0.068f + (i % 2) * 0.02f) * tw, new Color(1.00f, 0.80f, 0.34f, 0.24f * tw * a), softGlowTex);
                }
            }

            Texture2D moteTex = softGlowTex != null ? softGlowTex : whiteTex;
            for (int i = 0; i < 16; i++)
            {
                float prog = Frac(i * 0.13f + t * (0.052f + (i % 3) * 0.018f));
                float fx = ox + w * (0.10f + 0.80f * Frac(i * 0.37f)) + Mathf.Sin(t * 1.9f + i * 1.5f) * 12f * scale;
                float fy = oy + h * (0.70f - prog * 0.52f);
                float sz = (4.0f + (i % 3) * 2.4f) * scale;
                float tw = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 4.5f + i * 2.3f));
                GUI.color = new Color(1.0f, 0.88f, 0.48f, 0.64f * Mathf.Sin(prog * Mathf.PI) * tw * a);
                GUI.DrawTexture(new Rect(fx - sz * 0.5f, fy - sz * 0.5f, sz, sz), moteTex);
            }

            for (int i = 0; i < 9; i++)
            {
                float prog = Frac(i * 0.11f + t * (0.065f + (i % 3) * 0.015f));
                float lx = ox + w * (0.05f + 0.90f * Frac(i * 0.41f + prog * 0.42f)) + Mathf.Sin(t * 2.6f + i * 2.1f) * 18f * scale;
                float ly = oy + h * (0.06f + prog * 0.68f);
                float lw = (8.5f + (i % 3) * 2.5f) * scale, lh = lw * 0.56f;
                float rot = t * (65f + (i % 3) * 28f) * (i % 2 == 0 ? 1f : -1f) + i * 47f;
                float fade = Mathf.Sin(prog * Mathf.PI) * a;
                Color leafCol = (i % 2 == 0) ? new Color(0.76f, 0.14f, 0.20f, 0.68f * fade) : new Color(0.88f, 0.60f, 0.18f, 0.66f * fade);
                DrawRotatedTexture(new Rect(lx - lw * 0.5f, ly - lh * 0.5f, lw, lh), rot, leafCol, moteTex);
            }
        }

        private void DrawVampireGlintFx(float ox, float oy, float w, float h, float pageTime, float t, float a, Texture2D softGlowTex, Texture2D whiteTex, float scale)
        {
            float glint = 0.55f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.8f), 2f);
            float eyeY = oy + h * 0.34f, leftEyeX = ox + w * 0.445f, rightEyeX = ox + w * 0.545f;

            if (softGlowTex != null)
            {
                float eyeRad = 22f * scale * (0.85f + 0.30f * glint);
                Color eyeCol = new Color(0.95f, 0.10f, 0.22f, 0.36f * glint * a);
                DrawCenteredTex(leftEyeX, eyeY, eyeRad, eyeCol, softGlowTex);
                DrawCenteredTex(rightEyeX, eyeY, eyeRad, eyeCol, softGlowTex);

                float flareW = 38f * scale * glint, flareH = 3.0f * scale;
                GUI.color = new Color(1.0f, 0.52f, 0.56f, 0.40f * glint * a);
                GUI.DrawTexture(new Rect(leftEyeX - flareW * 0.5f, eyeY - flareH * 0.5f, flareW, flareH), softGlowTex);
                GUI.DrawTexture(new Rect(rightEyeX - flareW * 0.5f, eyeY - flareH * 0.5f, flareW, flareH), softGlowTex);
            }

            if (_starGlintTex != null)
            {
                float fangY = oy + h * 0.515f;
                float pL = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.6f)), 6f);
                float pR = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.6f - 0.55f)), 6f);
                if (pL > 0.02f)
                {
                    float sL = (16f + 16f * pL) * scale;
                    DrawRotatedTexture(new Rect(ox + w * 0.472f - sL * 0.5f, fangY - sL * 0.5f, sL, sL), t * 28f, new Color(1.0f, 0.96f, 0.86f, 0.92f * pL * a), _starGlintTex);
                }
                if (pR > 0.02f)
                {
                    float sR = (15f + 16f * pR) * scale;
                    DrawRotatedTexture(new Rect(ox + w * 0.528f - sR * 0.5f, fangY - sR * 0.5f, sR, sR), -t * 24f + 15f, new Color(1.0f, 0.96f, 0.86f, 0.90f * pR * a), _starGlintTex);
                }
            }

            for (int i = 0; i < 8; i++)
            {
                float prog = Frac(0.125f * i + pageTime * (0.11f + (i % 3) * 0.024f));
                float bx = ox + w * (0.06f + prog * 0.88f + (i % 2 == 0 ? 0f : -0.08f));
                float by = oy + h * (0.68f - prog * 0.60f) + Mathf.Sin(t * 5.2f + i * 1.9f) * 12f * scale;
                float bw = (22f + (i % 3) * 7f) * scale * (0.74f + 0.36f * (1f - prog));
                DrawInkBat(bx, by, bw, t * 10.8f + i, 0.74f * Mathf.Sin(prog * Mathf.PI) * a, whiteTex);
            }
        }

        private static Vector2 SampleNibPoint(PagePaintProfile profile, float t, float globalTime)
        {
            Vector2[] pts = profile.NibPath;
            float scaled = Mathf.Clamp01(t) * (pts.Length - 1);
            int idx = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(scaled));
            float frac = scaled - idx;
            Vector2 basePos = Vector2.Lerp(pts[idx], pts[idx + 1], frac * frac * (3f - 2f * frac));
            float wx = Mathf.Sin(globalTime * 21f + profile.Seed * 3f) * 0.014f + Mathf.Cos(globalTime * 11f) * 0.008f;
            float wy = Mathf.Cos(globalTime * 18f + profile.Seed * 2f) * 0.011f;
            return new Vector2(Mathf.Clamp01(basePos.x + wx), Mathf.Clamp01(basePos.y + wy));
        }

        private static PagePaintProfile GetPagePaintProfile(StoryPageFxKind fxKind)
        {
            if (TryGetVictoryPaintProfile(fxKind, out PagePaintProfile victoryProfile))
                return victoryProfile;
            return Profiles[Mathf.Clamp((int)fxKind, 0, Profiles.Length - 1)];
        }

        private void EnsureMaterials()
        {
            if (_shaderLookupDone) return;
            _shaderLookupDone = true;
            Shader shader = Resources.Load<Shader>(ShaderResourcePath);
            if (shader != null && shader.isSupported)
            {
                _paintMatIncoming = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _paintMatOutgoing = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
        }

        private void EnsureProceduralTextures()
        {
            if (_blotchTex == null)
            {
                _blotchTex = new Texture2D[3];
                for (int k = 0; k < 3; k++) _blotchTex[k] = BuildWatercolorBlotchTexture(128, 1.9f + k * 2.73f);
            }
            if (_splatterTex == null) _splatterTex = BuildSplatterSprayTexture(128, 4.13f);
            if (_quillSparkTex == null) _quillSparkTex = BuildQuillSparkTexture(64);
            if (_arcaneRingTex == null) _arcaneRingTex = BuildArcaneRingTexture(128);
            if (_smokeWispTex == null) _smokeWispTex = BuildSmokeWispTexture(128);
            if (_beamTex == null) _beamTex = BuildSunBeamTexture(64);
            if (_starGlintTex == null) _starGlintTex = BuildStarGlintTexture(64);
        }

        private static Texture2D BuildWatercolorBlotchTexture(int size, float seed)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float lobe = 0.15f * Mathf.Sin(ang * 5f + seed) + 0.10f * Mathf.Cos(ang * 8f - seed * 1.6f) + 0.06f * Mathf.Sin(ang * 13f + seed * 2.4f);
                    float edgeDist = r - (0.59f + lobe + ValueNoise(nx * 5.5f + seed * 3.1f, ny * 5.5f + seed * 1.7f) * 0.18f);
                    float fill = 1f - SmoothStep(edgeDist / 0.14f + 0.5f);
                    float ring = Mathf.Exp(-Mathf.Pow((edgeDist + 0.055f) / 0.075f, 2f));
                    float gran = 0.72f + 0.28f * ValueNoise(nx * 14f + seed, ny * 14f - seed);
                    float shade = Mathf.Lerp(1.0f, 0.70f, Mathf.Clamp01(ring * 0.85f));
                    tex.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01((fill * 0.52f + ring * 0.58f) * gran) * fill));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSplatterSprayTexture(int size, float seed)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            tex.SetPixels(new Color[size * size]);
            float half = (size - 1) * 0.5f;
            for (int i = 0; i < 46; i++)
            {
                float h1 = Frac(Mathf.Sin(i * 12.9898f + seed * 78.233f) * 43758.5453f);
                float h2 = Frac(Mathf.Sin(i * 39.346f + seed * 11.135f) * 24634.6345f);
                float h3 = Frac(Mathf.Sin(i * 73.156f + seed * 52.235f) * 19384.1234f);
                float ang = h1 * Mathf.PI * 2f;
                float dist = (0.28f + 0.64f * Mathf.Pow(h2, 0.75f)) * half;
                float cx = half + Mathf.Cos(ang) * dist, cy = half + Mathf.Sin(ang) * dist;
                float rad = 1.6f + 4.4f * Mathf.Pow(h3, 1.4f);
                int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rad - 1f)), maxX = Mathf.Min(size - 1, Mathf.CeilToInt(cx + rad + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(cy - rad - 1f)), maxY = Mathf.Min(size - 1, Mathf.CeilToInt(cy + rad + 1f));
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / Mathf.Max(0.5f, rad);
                        if (d < 1f)
                            tex.SetPixel(x, y, new Color(0.92f, 0.92f, 0.92f, Mathf.Max(tex.GetPixel(x, y).a, SmoothStep(1f - d) * (0.55f + 0.45f * h3))));
                    }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildQuillSparkTexture(int size)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float core = Mathf.Exp(-d * d * 18f);
                    float cross = (Mathf.Exp(-Mathf.Abs(nx) * 14f) + Mathf.Exp(-Mathf.Abs(ny) * 14f)) * Mathf.Exp(-d * 3.2f);
                    float dA = (nx + ny) * 0.707f, dB = (nx - ny) * 0.707f;
                    float nib = dA > 0f && dA < 0.72f ? Mathf.Clamp01(1f - Mathf.Abs(dB) / (0.04f + dA * 0.24f)) * (1f - dA / 0.74f) : 0f;
                    float w = Mathf.Clamp01(core + cross * 0.5f);
                    tex.SetPixel(x, y, new Color(Mathf.Lerp(0.24f, 1f, w), Mathf.Lerp(0.14f, 0.92f, w), Mathf.Lerp(0.08f, 0.72f, w), Mathf.Clamp01(core * 0.95f + cross * 0.55f + nib * 0.85f)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildArcaneRingTexture(int size)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny), ang = Mathf.Atan2(ny, nx);
                    float wob = 0.010f * Mathf.Sin(ang * 7f) + 0.006f * Mathf.Cos(ang * 13f);
                    float outer = Mathf.Exp(-Mathf.Pow((r - (0.86f + wob)) / 0.022f, 2f));
                    float inner = Mathf.Exp(-Mathf.Pow((r - (0.76f - wob * 0.7f)) / 0.015f, 2f)) * 0.65f;
                    float ticks = (r > 0.76f && r < 0.92f) ? Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 12f)), 18f) * 0.72f : 0f;
                    float card = (r > 0.68f && r < 0.95f) ? Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f)), 24f) * 0.85f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(outer + inner + ticks + card)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSmokeWispTexture(int size)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float center = 0.5f + 0.16f * Mathf.Sin(ny * Mathf.PI * 2.2f);
                float width = Mathf.Max(0.05f, 0.16f + 0.24f * Mathf.Sin(ny * Mathf.PI));
                float vFade = Mathf.Sin(ny * Mathf.PI);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    float dx = (nx - center) / width;
                    float turb = 0.65f + 0.35f * ValueNoise(nx * 7f + 2.1f, ny * 6f + 4.3f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-dx * dx * 2.2f) * vFade * vFade * turb)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSunBeamTexture(int size)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float vFade = Mathf.Clamp01(ny * 1.15f) * Mathf.Clamp01((1f - ny) * 3.5f + 0.35f);
                for (int x = 0; x < size; x++)
                {
                    float radial = Mathf.Clamp01(1f - Mathf.Abs((float)x / (size - 1) - (0.25f + ny * 0.55f)) / 0.28f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, radial * radial * vFade));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStarGlintTexture(int size)
        {
            Texture2D tex = MakeSmoothTex(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float core = Mathf.Exp(-(nx * nx + ny * ny) * 24f);
                    float rays = Mathf.Exp(-Mathf.Abs(ny) * 18f) * Mathf.Exp(-Mathf.Abs(nx) * 2.4f)
                               + Mathf.Exp(-Mathf.Abs(nx) * 18f) * Mathf.Exp(-Mathf.Abs(ny) * 2.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core + rays * 0.90f)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static void DrawRotatedTexture(Rect rect, float angleDeg, Color tint, Texture2D tex)
        {
            if (tex == null) return;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, rect.center);
            try { GUI.color = tint; GUI.DrawTexture(rect, tex); }
            finally { GUI.matrix = prevMatrix; }
        }

        private static void DrawCenteredTex(float cx, float cy, float radius, Color c, Texture2D tex)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), tex);
        }

        private static void DrawInkBat(float x, float y, float width, float animPhase, float alpha, Texture2D whiteTex)
        {
            Texture2D batTex = LandingArtCatalog.GetBatFrame(Mathf.FloorToInt(animPhase) % LandingArtCatalog.BatFrameCount);
            float height = width * (LandingArtCatalog.BatH / LandingArtCatalog.BatW);
            GUI.color = new Color(SketchInk.r, SketchInk.g, SketchInk.b, alpha);
            if (batTex != null) GUI.DrawTexture(new Rect(x, y, width, height), batTex);
            else GUI.DrawTexture(new Rect(x, y, width * 0.5f, height * 0.3f), whiteTex);
        }

        private static Texture2D MakeSmoothTex(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx), uy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash2(ix, iy), Hash2(ix + 1, iy), ux), Mathf.Lerp(Hash2(ix, iy + 1), Hash2(ix + 1, iy + 1), ux), uy);
        }

        private static float Hash2(int x, int y) => Frac(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f);
        private static float SmoothStep(float t) { float c = Mathf.Clamp01(t); return c * c * (3f - 2f * c); }
        private static float Frac(float v) => v - Mathf.Floor(v);
    }
}
