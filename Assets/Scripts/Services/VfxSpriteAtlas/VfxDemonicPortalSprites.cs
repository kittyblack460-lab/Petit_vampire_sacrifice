using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural gothic pixel-art sprites for Varehim's dimensional rift / demonic portal.
    /// Palette matches Varehim &amp; the Black Rose: void black (#09040e), deep/mid/hi violet
    /// (#170a24 / #2e1142 / #581c78), electric magenta (#c026d3), incandescent blood-red
    /// (#9f1239 / #ef1d42 / #ff1e42), and seared white-rose core (#fff1f2).
    /// Zero external assets, zero emoji.
    /// </summary>
    internal static class VfxDemonicPortalSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        private static readonly Color VoidBlack = PixelDraw.Hex("#09040e");
        private static readonly Color VioletDeep = PixelDraw.Hex("#170a24");
        private static readonly Color VioletMid = PixelDraw.Hex("#2e1142");
        private static readonly Color VioletHi = PixelDraw.Hex("#581c78");
        private static readonly Color Magenta = PixelDraw.Hex("#c026d3");
        private static readonly Color MagentaHi = PixelDraw.Hex("#e879f9");
        private static readonly Color CrimsonDark = PixelDraw.Hex("#9f1239");
        private static readonly Color CrimsonMid = PixelDraw.Hex("#ef1d42");
        private static readonly Color CrimsonHot = PixelDraw.Hex("#ff1e42");
        private static readonly Color CoreWhite = PixelDraw.Hex("#fff1f2");

        /// <summary>
        /// 6-frame jagged vertical demonic portal body (72x92, ppu=26, pivot=(0.5, 0.10)).
        /// Features a pitch-black abyssal vortex, swirling violet bands, torn blood-red spatial
        /// edges, dancing gothic flames, and incandescent white-rose inner lip highlights.
        /// </summary>
        public static Sprite GetPortalBodySprite(int frame)
        {
            int f = ((frame % 6) + 6) % 6;
            string key = $"varehim_portal_body_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 72;
            const int h = 92;
            const float cx = 36f;
            const float cy = 46f;
            const float baseRx = 18.5f;
            const float baseRy = 34.5f;
            float phase = f * (Mathf.PI * 2f / 6f);

            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            // Soft crimson-violet outer dimensional bleed behind the jagged rift
            PixelDraw.AddRadialGlow(tex, cx, cy, 34f, PixelDraw.Alpha(VioletHi, 0.30f), 1.9f);
            PixelDraw.AddRadialGlow(tex, cx, cy, 27f, PixelDraw.Alpha(CrimsonMid, 0.28f), 2.0f);
            PixelDraw.AddRadialGlow(tex, cx, cy + 4f, 22f, PixelDraw.Alpha(Magenta, 0.18f), 2.1f);

            // Pixel-by-pixel jagged almond/vesica-piscis spatial tear with swirling abyssal interior
            for (int py = 4; py < h - 4; py++)
            {
                float dy = (py + 0.5f) - cy;
                float ny = dy / baseRy;
                float absNy = Mathf.Abs(ny);
                if (absNy >= 1.08f) continue;

                // Pointed gothic almond profile: pinches sharply at top & bottom cusps
                float taper = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Min(1f, absNy * absNy)), 0.72f);
                float rowRx = Mathf.Max(1.2f, baseRx * taper);

                // Subtle S-curve warp along the vertical spine for torn-space organic tension
                float spineWarp = Mathf.Sin(ny * 4.2f + phase) * 1.45f * (1f - absNy * 0.65f);

                for (int px = 4; px < w - 4; px++)
                {
                    float dx = (px + 0.5f) - (cx + spineWarp);
                    float ang = Mathf.Atan2(dy, dx * 1.65f);

                    // Jagged torn-edge displacement shifting dynamically per frame
                    float jag = Mathf.Sin(ang * 7f + phase) * 0.085f
                        + Mathf.Cos(ang * 13f - phase * 1.5f) * 0.055f
                        + Mathf.Sin(ny * 19f + phase * 2f) * 0.045f;

                    float nx = dx / (rowRx * (1f + jag));
                    float rSq = nx * nx + ny * ny * 0.94f;
                    if (rSq > 1.18f) continue;

                    float r = Mathf.Sqrt(rSq);
                    float swirl = Mathf.Sin(ang * 3f + r * 8.5f - phase * 2f);
                    float swirl2 = Mathf.Cos(ang * 5f - r * 6.0f + phase);
                    float grain = PixelDraw.Hash01(px, py, f + 17);

                    if (r <= 1.0f)
                    {
                        Color col;
                        if (r < 0.30f)
                        {
                            // Pitch-black abyssal void core with faint deep-violet distortion
                            col = (swirl > 0.68f && r > 0.14f) ? VioletDeep : VoidBlack;
                        }
                        else if (r < 0.64f)
                        {
                            // Swirling shadow vortex bands pulling into the Demon World
                            float band = swirl * 0.65f + swirl2 * 0.35f;
                            if (band > 0.48f) col = VioletHi;
                            else if (band > 0.02f) col = VioletMid;
                            else if (band > -0.45f) col = VioletDeep;
                            else col = VoidBlack;

                            // Occasional crimson/magenta rift energy veins inside the vortex
                            if (r > 0.44f && swirl > 0.80f && grain > 0.45f)
                                col = grain > 0.78f ? CrimsonMid : Magenta;
                        }
                        else if (r < 0.82f)
                        {
                            // Inner arcane violet/magenta fire lining the tear
                            float flare = swirl * 0.5f + swirl2 * 0.5f;
                            if (flare > 0.32f) col = Magenta;
                            else if (flare > -0.15f) col = VioletHi;
                            else col = CrimsonDark;

                            if (r > 0.74f && flare > 0.62f)
                                col = CrimsonHot;
                        }
                        else
                        {
                            // Serrated incandescent blood-red torn reality lip
                            float hot = Mathf.Sin(ang * 9f - phase * 2f) * 0.5f + 0.5f;
                            if (r < 0.89f && (hot > 0.72f || absNy > 0.84f))
                                col = CoreWhite;
                            else if (hot > 0.42f)
                                col = CrimsonHot;
                            else if (hot > 0.18f)
                                col = CrimsonMid;
                            else
                                col = CrimsonDark;
                        }

                        tex.SetPixel(px, py, col);
                    }
                    else
                    {
                        // Outer ragged crimson-magenta flame halo pixels right beyond the tear edge
                        float edgeT = 1f - (r - 1.0f) / 0.18f;
                        if (edgeT > 0.15f && (swirl2 > 0.12f || grain > 0.62f))
                        {
                            Color glowCol = grain > 0.52f ? CrimsonMid : Magenta;
                            PixelDraw.BlendPx(tex, px, py, PixelDraw.Alpha(glowCol, edgeT * 0.72f));
                        }
                    }
                }
            }

            // Sharp top and bottom spatial tear needles (extending vertically past the ellipse)
            float topTipY = cy + baseRy + 6.5f + (f % 2 == 0 ? 1.5f : -0.5f);
            float botTipY = cy - baseRy - 5.0f - (f % 2 == 1 ? 1.0f : 0f);
            PixelArtShapes.DrawTaperedLine(tex, cx, cy + baseRy - 3f, cx + Mathf.Sin(phase) * 1.4f, topTipY, 2.2f, 0.5f, CrimsonHot);
            PixelArtShapes.DrawTaperedLine(tex, cx, cy + baseRy - 1f, cx + Mathf.Sin(phase) * 1.1f, topTipY - 2f, 1.0f, 0.4f, CoreWhite);
            PixelArtShapes.DrawTaperedLine(tex, cx, cy - baseRy + 3f, cx - Mathf.Sin(phase) * 1.2f, botTipY, 2.0f, 0.5f, CrimsonHot);
            PixelArtShapes.DrawTaperedLine(tex, cx, cy - baseRy + 1f, cx - Mathf.Sin(phase) * 0.9f, botTipY + 2f, 0.9f, 0.4f, CoreWhite);

            // Jagged reality-rip cracks & demonic flames shooting off the flanks
            int shardCount = 10;
            for (int s = 0; s < shardCount; s++)
            {
                float sAng = (s / (float)shardCount) * Mathf.PI * 2f + 0.25f + (s % 2 == 0 ? 0.12f : -0.10f);
                float wobble = Mathf.Sin(phase + s * 1.7f) * 0.14f;
                float a = sAng + wobble;
                float sy = Mathf.Sin(a);
                float sx = Mathf.Cos(a);
                float startRx = baseRx * Mathf.Pow(Mathf.Clamp01(1f - sy * sy * 0.92f), 0.72f);

                float x0 = cx + sx * (startRx * 0.90f);
                float y0 = cy + sy * (baseRy * 0.90f);
                float len = 4.5f + ((s + f) % 3) * 2.1f;
                float x1 = x0 + sx * len;
                float y1 = y0 + sy * len * 0.75f + 1.8f; // flames/tears lick slightly upward

                Color shardCol = (s + f) % 3 == 0 ? Magenta : CrimsonHot;
                PixelArtShapes.DrawTaperedLine(tex, x0, y0, x1, y1, 1.25f, 0.45f, shardCol, false);
                if ((s + f) % 2 == 0)
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(x1), Mathf.RoundToInt(y1), CoreWhite);
            }

            // Orbiting mini demonic rune dots & seared glints along the inner violet ring
            for (int rIdx = 0; rIdx < 6; rIdx++)
            {
                float rAng = phase + rIdx * (Mathf.PI * 2f / 6f);
                float rxPos = cx + Mathf.Cos(rAng) * (baseRx * 0.66f);
                float ryPos = cy + Mathf.Sin(rAng) * (baseRy * 0.66f);
                int ix = Mathf.RoundToInt(rxPos);
                int iy = Mathf.RoundToInt(ryPos);
                Color runeCol = (rIdx % 2 == 0) ? MagentaHi : CrimsonHot;
                PixelDraw.SetPx(tex, ix, iy, CoreWhite);
                PixelDraw.BlendPx(tex, ix - 1, iy, runeCol);
                PixelDraw.BlendPx(tex, ix + 1, iy, runeCol);
                PixelDraw.BlendPx(tex, ix, iy + 1, runeCol);
                PixelDraw.BlendPx(tex, ix, iy - 1, runeCol);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 4-frame vertical jagged spatial slash (40x88, ppu=26, pivot=(0.5, 0.5))
        /// used during the brutal 0.00s->0.25s tear opening and final pinching closure flash.
        /// </summary>
        public static Sprite GetRiftSlashSprite(int frame)
        {
            int f = ((frame % 4) + 4) % 4;
            string key = $"varehim_rift_slash_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 40;
            const int h = 88;
            const float cx = 20f;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            // Vertical crimson-magenta glow column along the cut
            for (int y = 6; y < h - 6; y += 6)
            {
                float t = (y - 6f) / (h - 12f);
                float midWeight = Mathf.Sin(t * Mathf.PI);
                PixelDraw.AddRadialGlow(tex, cx, y, 7f + midWeight * 7f, PixelDraw.Alpha(CrimsonHot, 0.34f * midWeight), 1.8f);
                PixelDraw.AddRadialGlow(tex, cx, y, 5f + midWeight * 5f, PixelDraw.Alpha(Magenta, 0.24f * midWeight), 1.9f);
            }

            // Build jagged vertical spine waypoints
            const int segs = 10;
            float[] xs = new float[segs + 1];
            float[] ys = new float[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                ys[i] = Mathf.Lerp(5f, h - 5f, t);
                float env = Mathf.Sin(t * Mathf.PI);
                float jitter = (PixelDraw.Hash01(i, f * 7 + 3, 91) - 0.5f) * 6.2f * env;
                xs[i] = cx + jitter;
            }

            // Outer crimson slash body + inner seared white-rose core
            for (int i = 0; i < segs; i++)
            {
                float tMid = (i + 0.5f) / segs;
                float env = Mathf.Sin(tMid * Mathf.PI);
                float rOuter = 0.8f + env * 2.7f;
                float rMid = 0.55f + env * 1.55f;
                float rCore = 0.45f + env * 0.85f;

                PixelArtShapes.DrawTaperedLine(tex, xs[i], ys[i], xs[i + 1], ys[i + 1], rOuter, rOuter * 0.95f, CrimsonDark);
                PixelArtShapes.DrawTaperedLine(tex, xs[i], ys[i], xs[i + 1], ys[i + 1], rMid, rMid * 0.95f, CrimsonHot);
                PixelArtShapes.DrawTaperedLine(tex, xs[i], ys[i], xs[i + 1], ys[i + 1], rCore, rCore * 0.95f, CoreWhite);

                // Jagged electric magenta/crimson side forks
                if (i >= 2 && i <= segs - 2 && ((i + f) % 2 == 0))
                {
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float fx1 = xs[i] + dir * (4.5f + env * 4.5f);
                    float fy1 = ys[i] + ((i % 3 == 0) ? 3.5f : -2.5f);
                    float fx2 = fx1 + dir * 3.0f;
                    float fy2 = fy1 + ((i % 2 == 0) ? 2.5f : -2.0f);
                    PixelArtShapes.DrawTaperedLine(tex, xs[i], ys[i], fx1, fy1, 1.0f, 0.55f, Magenta);
                    PixelArtShapes.DrawTaperedLine(tex, fx1, fy1, fx2, fy2, 0.55f, 0.35f, CrimsonHot);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(fx1), Mathf.RoundToInt(fy1), CoreWhite);
                }
            }

            // Bright central flash star
            PixelArtShapes.DrawSparkle(tex, Mathf.RoundToInt(xs[segs / 2]), Mathf.RoundToInt(ys[segs / 2]), 4, CoreWhite, CrimsonHot);

            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 4-frame outer runic flame ring overlay (68x86, ppu=26, pivot=(0.5, 0.5))
        /// adding animated gothic arcs, violet fire licks, and crackling magenta energy around the portal.
        /// </summary>
        public static Sprite GetPortalRuneRingSprite(int frame)
        {
            int f = ((frame % 4) + 4) % 4;
            string key = $"varehim_portal_runes_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 68;
            const int h = 86;
            const float cx = 34f;
            const float cy = 43f;
            float phaseDeg = f * 90f;

            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            // Broken swirling crimson & magenta arcane arcs orbiting the rift perimeter
            PixelArtShapes.DrawArc(tex, cx, cy, 22.5f, 36.5f, phaseDeg + 15f, phaseDeg + 85f, PixelDraw.Alpha(CrimsonHot, 0.90f), 1.1f, true);
            PixelArtShapes.DrawArc(tex, cx, cy, 22.5f, 36.5f, phaseDeg + 195f, phaseDeg + 265f, PixelDraw.Alpha(Magenta, 0.88f), 1.1f, true);
            PixelArtShapes.DrawArc(tex, cx, cy, 25.5f, 39.0f, -phaseDeg + 55f, -phaseDeg + 120f, PixelDraw.Alpha(VioletHi, 0.72f), 0.9f, true);
            PixelArtShapes.DrawArc(tex, cx, cy, 25.5f, 39.0f, -phaseDeg + 235f, -phaseDeg + 300f, PixelDraw.Alpha(CrimsonMid, 0.75f), 0.9f, true);

            // Crisp floating demonic rune glyphs (small cross/diamond pixel sigils) around the rim
            for (int i = 0; i < 6; i++)
            {
                float ang = (phaseDeg * 0.5f + i * 60f) * Mathf.Deg2Rad;
                int gx = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 24.5f);
                int gy = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 37.5f);
                Color cMain = (i + f) % 2 == 0 ? CrimsonHot : MagentaHi;
                PixelArtShapes.DrawSparkle(tex, gx, gy, 2, CoreWhite, cMain);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 4-frame scorched ground fissure &amp; crimson-violet halo beneath the rift (80x36, ppu=26, pivot=(0.5, 0.5)).
        /// </summary>
        public static Sprite GetPortalGroundPoolSprite(int frame)
        {
            int f = ((frame % 4) + 4) % 4;
            string key = $"varehim_portal_ground_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 80;
            const int h = 36;
            const float cx = 40f;
            const float cy = 18f;
            float phase = f * (Mathf.PI * 0.5f);

            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            // Elliptical dark void shadow & outer crimson glow on campus flagstones
            for (int py = 0; py < h; py++)
            {
                float ny = ((py + 0.5f) - cy) / 15.5f;
                float ny2 = ny * ny;
                for (int px = 0; px < w; px++)
                {
                    float nx = ((px + 0.5f) - cx) / 36.5f;
                    float d2 = nx * nx + ny2;
                    if (d2 >= 1f) continue;

                    float d = Mathf.Sqrt(d2);
                    float pulse = 0.85f + 0.15f * Mathf.Sin(d * 10f - phase);

                    if (d < 0.45f)
                    {
                        Color inner = Color.Lerp(VoidBlack, VioletDeep, d / 0.45f);
                        tex.SetPixel(px, py, PixelDraw.Alpha(inner, 0.86f));
                    }
                    else if (d < 0.72f)
                    {
                        float t = (d - 0.45f) / 0.27f;
                        Color ring = Color.Lerp(VioletMid, CrimsonDark, t);
                        tex.SetPixel(px, py, PixelDraw.Alpha(ring, Mathf.Lerp(0.76f, 0.44f, t) * pulse));
                    }
                    else
                    {
                        float t = (d - 0.72f) / 0.28f;
                        Color rim = Color.Lerp(CrimsonMid, Magenta, t * 0.55f);
                        tex.SetPixel(px, py, PixelDraw.Alpha(rim, (1f - t) * 0.42f * pulse));
                    }
                }
            }

            // Glowing fractured demonic cracks radiating across the ground
            for (int c = 0; c < 8; c++)
            {
                float ang = c * (Mathf.PI * 2f / 8f) + 0.18f;
                float len = (c % 2 == 0) ? 1.0f : 0.74f;
                float midAng = ang + Mathf.Sin(phase + c * 2.1f) * 0.16f;
                float x1 = cx + Mathf.Cos(midAng) * (16f * len);
                float y1 = cy + Mathf.Sin(midAng) * (6.8f * len);
                float x2 = cx + Mathf.Cos(ang) * (31f * len);
                float y2 = cy + Mathf.Sin(ang) * (12.5f * len);
                Color crCol = (c + f) % 2 == 0 ? CrimsonHot : Magenta;
                PixelArtShapes.DrawTaperedLine(tex, cx, cy, x1, y1, 1.1f, 0.65f, PixelDraw.Alpha(crCol, 0.85f), true);
                PixelArtShapes.DrawTaperedLine(tex, x1, y1, x2, y2, 0.65f, 0.35f, PixelDraw.Alpha(CrimsonMid, 0.62f), true);
            }

            // Hot seared center seam where the vertical rift touches the ground
            PixelDraw.FillEllipse(tex, cx, cy, 9.5f, 2.4f, PixelDraw.Alpha(CrimsonHot, 0.85f), true);
            PixelDraw.FillEllipse(tex, cx, cy, 5.2f, 1.2f, PixelDraw.Alpha(CoreWhite, 0.90f), true);

            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 4-variant jagged spatial lightning bolt (36x56, ppu=26, pivot=(0.5, 0.12))
        /// snapping off the demonic rift during opening and instability.
        /// </summary>
        public static Sprite GetPortalLightningSprite(int variant)
        {
            int v = ((variant % 4) + 4) % 4;
            string key = $"varehim_portal_bolt_{v}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 36;
            const int h = 56;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            float x = 18f;
            float y = 5f;
            int steps = 7;
            Color outerCol = (v % 2 == 0) ? CrimsonHot : Magenta;

            for (int i = 0; i < steps; i++)
            {
                float nx = Mathf.Clamp(18f + (PixelDraw.Hash01(i + 1, v * 11, 53) - 0.5f) * 18f, 5f, w - 5f);
                float ny = Mathf.Lerp(5f, h - 5f, (i + 1f) / steps);
                PixelArtShapes.DrawTaperedLine(tex, x, y, nx, ny, 1.8f, 1.3f, PixelDraw.Alpha(outerCol, 0.72f), true);
                PixelArtShapes.DrawTaperedLine(tex, x, y, nx, ny, 0.85f, 0.65f, CoreWhite, false);

                if (i == 2 || i == 4)
                {
                    float bx = Mathf.Clamp(nx + ((i == 2 ? 1f : -1f) * 7.5f), 2f, w - 3f);
                    float by = Mathf.Clamp(ny + 5.5f, 2f, h - 3f);
                    PixelArtShapes.DrawTaperedLine(tex, nx, ny, bx, by, 1.0f, 0.45f, PixelDraw.Alpha(outerCol, 0.85f), true);
                }

                x = nx;
                y = ny;
            }

            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.12f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 3-variant portal ember / magenta shard / dark-violet wisp (12x12, ppu=24, pivot=(0.5, 0.5)).
        /// </summary>
        public static Sprite GetPortalEmberSprite(int variant)
        {
            int v = ((variant % 3) + 3) % 3;
            string key = $"varehim_portal_ember_{v}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(12, 12, FilterMode.Point);
            if (v == 0)
            {
                // Incandescent crimson ember spark
                PixelDraw.AddRadialGlow(tex, 6f, 6f, 5.2f, PixelDraw.Alpha(CrimsonHot, 0.55f), 1.7f);
                PixelArtShapes.DrawSparkle(tex, 6, 6, 3, CoreWhite, CrimsonHot);
            }
            else if (v == 1)
            {
                // Electric magenta crystal shard
                PixelDraw.AddRadialGlow(tex, 6f, 6f, 4.8f, PixelDraw.Alpha(Magenta, 0.50f), 1.8f);
                PixelArtShapes.FillTriangle(tex, 6f, 10f, 3.5f, 6f, 8.5f, 6f, MagentaHi);
                PixelArtShapes.FillTriangle(tex, 6f, 2f, 3.5f, 6f, 8.5f, 6f, Magenta);
                PixelDraw.FillRect(tex, 5, 5, 2, 2, CoreWhite);
            }
            else
            {
                // Sleek ascending dark-violet & crimson shadow flame wisp
                PixelDraw.AddRadialGlow(tex, 6f, 5.5f, 4.4f, PixelDraw.Alpha(VioletHi, 0.45f), 1.8f);
                PixelArtShapes.FillTriangle(tex, 6f, 11f, 3.8f, 4.8f, 8.2f, 4.8f, VioletMid);
                PixelArtShapes.FillTriangle(tex, 6f, 9.5f, 4.6f, 4.6f, 7.4f, 4.6f, Magenta);
                PixelDraw.FillCircle(tex, 6f, 4.4f, 1.8f, CrimsonMid);
                PixelDraw.SetPx(tex, 6, 5, CoreWhite);
                PixelDraw.SetPx(tex, 6, 9, PixelDraw.Alpha(CrimsonHot, 0.85f));
                PixelDraw.SetPx(tex, 5, 10, PixelDraw.Alpha(MagentaHi, 0.65f));
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
