using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    internal enum MorganaAnimPose
    {
        IdleHover = 0,
        EntranceDescent = 1,
        PunchlineTaunt = 2,
        SpellCast = 3,
        HitStagger = 4,
        AwakenedPhase3 = 5,
        DefeatDissolve = 6,
        PreShootWindup = 7
    }

    /// <summary>
    /// Procedural 36x44 pixel-art sprite atlas and 32x32 cinematic dialogue portrait generator
    /// for Morgana across all 7 duel poses (plus Phase 3 awakened Eclipse Halo and Shadow Wings).
    /// Zero runtime allocations after initial cache population.
    /// </summary>
    internal static class MorganaDuelSpriteAtlas
    {
        // Planche de boss (5 poses et plus) : design Ameliore uniquement
        internal static bool HasBossArt => CharacterDesignArt.HasMorganaBoss;

        private const int CanvasW = 36;
        private const int CanvasH = 44;
        private const float SpritePpu = 16f;
        private const int PortraitSize = 32;

        private static readonly Dictionary<int, Sprite> SpriteCache = new Dictionary<int, Sprite>(64);
        private static readonly Dictionary<int, Texture2D> PortraitCache = new Dictionary<int, Texture2D>(64);
        private static bool _paletteReady;
        private static Palette _cachedPalette;

        private struct Palette
        {
            public Color Outline, Skin, SkinShade;
            public Color HairDark, HairMid, HairLight;
            public Color RobeDark, RobeMid, RobeBright;
            public Color CrimsonDark, CrimsonBright;
            public Color Gold, GoldHi, EyeRed;
            public Color MoonCore, MoonGlow, StaffWood;
            public Color WingDark, WingEdge, WingTip;

            public static Palette Get()
            {
                if (_paletteReady) return _cachedPalette;
                _cachedPalette = new Palette
                {
                    Outline = PixelDraw.Hex("#09040e"),
                    Skin = PixelDraw.Hex("#f2e5f5"),
                    SkinShade = PixelDraw.Hex("#cfb6d8"),
                    HairDark = PixelDraw.Hex("#2a1545"),
                    HairMid = PixelDraw.Hex("#6d4c9e"),
                    HairLight = PixelDraw.Hex("#c4b5fd"),
                    RobeDark = PixelDraw.Hex("#1a0a2e"),
                    RobeMid = PixelDraw.Hex("#3e1766"),
                    RobeBright = PixelDraw.Hex("#6b21a8"),
                    CrimsonDark = PixelDraw.Hex("#881337"),
                    CrimsonBright = PixelDraw.Hex("#e11d48"),
                    Gold = PixelDraw.Hex("#f2cc72"),
                    GoldHi = PixelDraw.Hex("#fef08a"),
                    EyeRed = PixelDraw.Hex("#ff2a55"),
                    MoonCore = PixelDraw.Hex("#e9d5ff"),
                    MoonGlow = PixelDraw.Hex("#c084fc"),
                    StaffWood = PixelDraw.Hex("#472959"),
                    WingDark = PixelDraw.Hex("#140624"),
                    WingEdge = PixelDraw.Hex("#4c1d95"),
                    WingTip = PixelDraw.Hex("#ff2a6d")
                };
                _paletteReady = true;
                return _cachedPalette;
            }
        }

        public static Sprite GetSprite(MorganaAnimPose pose, int frame, bool phase3Awakened = false)
        {
            if (HasBossArt)
            {
                Sprite boss = pose == MorganaAnimPose.PreShootWindup ? GetBossSprite(phase3Awakened ? 5 : 1, frame & 3)
                    : pose == MorganaAnimPose.SpellCast ? GetBossSprite(phase3Awakened ? 5 : 1, 4 + (frame & 3))
                    : GetBossSprite(phase3Awakened ? 3 : 0, frame * 2);
                if (boss != null) return boss;
            }
            return GetVisitSprite(pose, frame, phase3Awakened);
        }

        internal static Sprite GetBossSprite(int row, int frame) => CharacterDesignArt.GetMorganaBoss(row, frame);

        // Gros plan du visage pour le HUD, un par rangee de poses. Centre du visage en pixels depuis le haut a gauche.
        private static readonly Vector2Int[] BossFaceCenters =
        {
            new Vector2Int(55, 40), new Vector2Int(47, 46), new Vector2Int(48, 42), new Vector2Int(53, 41), new Vector2Int(60, 55), new Vector2Int(51, 43)
        };
        private static readonly Texture2D[] BossFaceCache = new Texture2D[6];

        internal static Texture2D GetBossFace(int row)
        {
            if (BossFaceCache[row] != null) return BossFaceCache[row];
            Sprite sp = GetBossSprite(row, row == 0 || row == 3 ? 0 : 2);
            if (sp == null) return null;
            const int size = 40;
            Texture2D src = sp.texture;
            int x = Mathf.Clamp(BossFaceCenters[row].x - size / 2, 0, src.width - size);
            int y = Mathf.Clamp(src.height - BossFaceCenters[row].y - size / 2, 0, src.height - size);
            Texture2D face = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            face.SetPixels(src.GetPixels(x, y, size, size));
            face.Apply(false, false);
            return BossFaceCache[row] = face;
        }

        // Visites avant le duel : petite taille, elle ne se revele qu'au combat final
        internal static Sprite GetVisitSprite(MorganaAnimPose pose, int frame, bool phase3Awakened = false)
        {
            Sprite v2 = CharacterArtV2.GetMorgana(pose, frame);
            if (v2 != null) return v2;
            Sprite design = CharacterDesignArt.GetMorgana(CharacterDesignArt.Mode, frame * 2);
            return design != null ? design : GetOriginalSprite(pose, frame, phase3Awakened);
        }

        // Dessin d'origine : le portrait des dialogues est decoupe dedans
        internal static Sprite GetOriginalSprite(MorganaAnimPose pose, int frame, bool phase3Awakened = false)
        {
            int f = pose == MorganaAnimPose.HitStagger ? (frame & 1) : (frame & 3);
            bool awak = phase3Awakened || pose == MorganaAnimPose.AwakenedPhase3;
            int key = ((int)pose << 4) | (f << 1) | (awak ? 1 : 0);

            if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Texture2D tex = BuildPoseTexture(pose, f, awak);
            Sprite sprite = PixelDraw.ToSprite(tex, SpritePpu, new Vector2(0.5f, 0.1f));
            SpriteCache[key] = sprite;
            return sprite;
        }

        public static Texture2D GetPortraitTexture(MorganaAnimPose pose, int frame, bool phase3Awakened = false)
        {
            int f = pose == MorganaAnimPose.HitStagger ? (frame & 1) : (frame & 3);
            bool awak = phase3Awakened || pose == MorganaAnimPose.AwakenedPhase3;
            int key = ((int)pose << 4) | (f << 1) | (awak ? 1 : 0);

            if (PortraitCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;

            Sprite sourceSprite = GetOriginalSprite(pose, f, awak);
            Texture2D portrait = BuildPortrait(sourceSprite.texture, awak);
            PortraitCache[key] = portrait;
            return portrait;
        }

        private static Texture2D BuildPoseTexture(MorganaAnimPose pose, int f, bool awak)
        {
            Texture2D tex = PixelDraw.CreateBlank(CanvasW, CanvasH, FilterMode.Point);
            Palette p = Palette.Get();

            int cx = 17;
            int bob = ComputeBob(pose, f);
            int headDx = pose == MorganaAnimPose.PunchlineTaunt ? ((f == 1 || f == 2) ? -1 : 0)
                       : (pose == MorganaAnimPose.HitStagger && f == 0 ? -1 : 0);
            int bodyDx = pose == MorganaAnimPose.HitStagger
                ? (f == 0 ? -2 : -1)
                : (pose == MorganaAnimPose.PreShootWindup ? ((f == 1 || f == 2) ? -1 : 0) : 0);

            // Ground shadow (soft, un-outlined because outline starts at minY = 5)
            float shadowRx = pose == MorganaAnimPose.EntranceDescent ? 7.0f : (awak ? 10.5f : 8.5f);
            float shadowAlpha = pose == MorganaAnimPose.DefeatDissolve ? Mathf.Lerp(0.45f, 0.12f, f / 3f) : 0.46f;
            PixelDraw.FillEllipse(tex, cx + bodyDx + 0.5f, 3.0f, shadowRx, 2.0f, new Color(0.05f, 0.01f, 0.10f, shadowAlpha), true);

            // Back layer: Awakened Eclipse Halo & Shadow Wings, or Entrance billowing cloak wings
            if (awak)
            {
                DrawEclipseCrownHalo(tex, cx + headDx, 30 + bob, f, p, true);
                DrawShadowWings(tex, cx + bodyDx, 18 + bob, f, p);
            }
            else if (pose == MorganaAnimPose.EntranceDescent)
            {
                DrawEclipseCrownHalo(tex, cx + headDx, 30 + bob, f, p, false);
            }

            if (pose == MorganaAnimPose.EntranceDescent)
                DrawEntranceCloakWings(tex, cx + bodyDx, 16 + bob, f, p);

            DrawHairBack(tex, cx + bodyDx, bob, pose, f, p);
            DrawGownAndTorso(tex, cx + bodyDx, bob, pose, f, awak, p);
            DrawFaceAndHat(tex, cx + bodyDx + headDx, bob, pose, f, awak, p);
            DrawArmsAndStaff(tex, cx + bodyDx, bob, pose, f, p);

            PixelDraw.AddPixelOutline(tex, p.Outline, 5);
            DrawPostOutlineEffects(tex, cx + bodyDx, cx + bodyDx + headDx, bob, pose, f, awak, p);
            return tex;
        }

        private static int ComputeBob(MorganaAnimPose pose, int f)
        {
            switch (pose)
            {
                case MorganaAnimPose.IdleHover: return (f == 1 || f == 2) ? 1 : 0;
                case MorganaAnimPose.EntranceDescent: return f == 3 ? 2 : 3;
                case MorganaAnimPose.PunchlineTaunt: return (f & 1) == 1 ? 1 : 0;
                case MorganaAnimPose.SpellCast: return (f & 1) == 1 ? 2 : 1;
                case MorganaAnimPose.HitStagger: return f == 0 ? 1 : 0;
                case MorganaAnimPose.AwakenedPhase3: return f == 1 ? 3 : (f == 3 ? 1 : 2);
                case MorganaAnimPose.DefeatDissolve: return f == 0 ? 0 : 1;
                case MorganaAnimPose.PreShootWindup: return f <= 1 ? 0 : (f == 2 ? 1 : 2);
                default: return 0;
            }
        }

        private static void DrawEclipseCrownHalo(Texture2D tex, int cx, int cy, int f, Palette p, bool awakened)
        {
            float outerR = awakened ? 9.6f : 8.2f;
            float innerR = awakened ? 7.3f : 6.4f;
            Color rimA = awakened ? p.CrimsonBright : p.Gold;
            Color rimB = awakened ? p.MoonGlow : p.GoldHi;

            for (int y = -12; y <= 12; y++)
            {
                for (int x = -12; x <= 12; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    if (d >= innerR && d <= outerR)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(y, x) * 4f + f * Mathf.PI * 0.5f);
                        PixelDraw.BlendPx(tex, cx + x, cy + y, PixelDraw.Alpha(PixelDraw.Tint(rimA, rimB, pulse), awakened ? 0.88f : 0.65f));
                    }
                    else if (awakened && d < innerR && d > 4.0f)
                    {
                        PixelDraw.BlendPx(tex, cx + x, cy + y, new Color(0.10f, 0.02f, 0.16f, 0.45f));
                    }
                }
            }

            float baseAng = f * 0.196f;
            for (int i = 0; i < 8; i++)
            {
                float a = baseAng + i * (Mathf.PI * 0.25f);
                float len = ((i & 1) == 0 ? 12.2f : 10.6f) + ((f & 1) == 1 ? 0.6f : 0f);
                PixelDraw.DrawLine(
                    tex,
                    Mathf.RoundToInt(cx + Mathf.Cos(a) * (outerR - 0.5f)),
                    Mathf.RoundToInt(cy + Mathf.Sin(a) * (outerR - 0.5f)),
                    Mathf.RoundToInt(cx + Mathf.Cos(a) * len),
                    Mathf.RoundToInt(cy + Mathf.Sin(a) * len),
                    (i & 1) == 0 ? (awakened ? p.GoldHi : p.Gold) : rimA,
                    1,
                    false
                );
            }
        }

        private static void DrawShadowWings(Texture2D tex, int cx, int cy, int f, Palette p)
        {
            int flap = f == 1 ? 2 : (f == 2 ? 1 : (f == 3 ? -1 : 0));
            for (int side = -1; side <= 1; side += 2)
            {
                int sx = cx + side * 5, sy = cy + 3;
                int midX = cx + side * 12, midY = cy + 7 + flap;
                int tipX = cx + side * 16, tipY = cy + 2 + flap;

                PixelDraw.DrawLine(tex, sx, sy, midX, midY, p.WingDark, 3);
                PixelDraw.DrawLine(tex, midX, midY, tipX, tipY, p.WingDark, 2);

                for (int k = 0; k < 4; k++)
                {
                    float t = k / 3f;
                    int fx0 = Mathf.RoundToInt(Mathf.Lerp(sx + side * 2, tipX, t));
                    int fy0 = Mathf.RoundToInt(Mathf.Lerp(sy + 2, tipY, t));
                    int fx1 = fx0 + side * (1 + k / 2);
                    int fy1 = fy0 - (7 - k) + (flap / 2);
                    PixelDraw.DrawLine(tex, fx0, fy0, fx1, fy1, p.WingDark, 2);
                    PixelDraw.DrawLine(tex, fx0, fy0 - 1, fx1, fy1 + 1, p.WingEdge, 1);
                    PixelDraw.SetPx(tex, fx1, fy1, p.WingTip);
                    PixelDraw.SetPx(tex, fx1, fy1 + 1, p.MoonGlow);
                }
            }
        }

        private static void DrawEntranceCloakWings(Texture2D tex, int cx, int cy, int f, Palette p)
        {
            int billow = (f == 1 || f == 2) ? 1 : 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 12; row++)
                {
                    int y = cy + 4 - row;
                    int innerX = cx + side * 4;
                    int span = Mathf.RoundToInt(Mathf.Lerp(6f, 14f, Mathf.Sin((row / 11f) * Mathf.PI * 0.78f))) + billow;
                    int xMin = side < 0 ? innerX - span : innerX;
                    PixelDraw.FillRect(tex, xMin, y, span, 1, p.RobeDark);
                    if (span > 3)
                        PixelDraw.FillRect(tex, side < 0 ? xMin + 2 : xMin + 1, y, span - 3, 1, p.RobeMid);
                    PixelDraw.SetPx(tex, side < 0 ? xMin : xMin + span - 1, y, row % 3 == 0 ? p.Gold : p.CrimsonDark);
                }
            }
        }

        private static void DrawHairBack(Texture2D tex, int cx, int bob, MorganaAnimPose pose, int f, Palette p)
        {
            int wave = f == 1 ? 1 : (f == 3 ? -1 : 0);
            int windLift = (pose == MorganaAnimPose.SpellCast || (pose == MorganaAnimPose.PreShootWindup && f >= 2)) ? 2
                : (pose == MorganaAnimPose.PreShootWindup ? 1 : 0);
            int spread = (pose == MorganaAnimPose.SpellCast || pose == MorganaAnimPose.DefeatDissolve || (pose == MorganaAnimPose.PreShootWindup && f >= 1)) ? 2
                : (pose == MorganaAnimPose.PreShootWindup ? 1 : 0);

            PixelDraw.FillRect(tex, cx - 7 - spread, 12 + bob + windLift, 15 + spread * 2, 13, p.HairDark);
            PixelDraw.FillRect(tex, cx - 6 - spread, 13 + bob + windLift, 13 + spread * 2, 11, p.HairMid);
            PixelDraw.FillRect(tex, cx - 8 + wave - spread, 8 + bob + windLift, 4, 7, p.HairDark);
            PixelDraw.FillRect(tex, cx - 7 + wave - spread, 9 + bob + windLift, 2, 6, p.HairMid);
            PixelDraw.FillRect(tex, cx + 5 + wave + spread, 8 + bob + windLift, 4, 7, p.HairDark);
            PixelDraw.FillRect(tex, cx + 6 + wave + spread, 9 + bob + windLift, 2, 6, p.HairMid);

            PixelDraw.SetPx(tex, cx - 6 + wave, 15 + bob + windLift, p.HairLight);
            PixelDraw.SetPx(tex, cx - 5 + wave, 18 + bob + windLift, p.HairLight);
            PixelDraw.SetPx(tex, cx + 6 + wave, 16 + bob + windLift, p.HairLight);
            PixelDraw.SetPx(tex, cx + 5 + wave, 19 + bob + windLift, p.HairLight);
        }

        private static void DrawGownAndTorso(Texture2D tex, int cx, int bob, MorganaAnimPose pose, int f, bool awak, Palette p)
        {
            int hemWave = f == 1 ? 1 : (f == 3 ? -1 : 0);
            int flare = (pose == MorganaAnimPose.SpellCast || pose == MorganaAnimPose.PreShootWindup || awak) ? 1 : 0;

            PixelDraw.FillRect(tex, cx - 7 - flare, 6 + bob, 15 + flare * 2, 5, p.RobeDark);
            PixelDraw.FillRect(tex, cx - 6 - flare, 7 + bob, 13 + flare * 2, 4, p.RobeMid);
            for (int dx = -6 - flare; dx <= 6 + flare; dx++)
                PixelDraw.SetPx(tex, cx + dx, 6 + bob + ((((dx + f) & 3) == 0) ? -1 : 0), p.Gold);
            if (hemWave != 0)
            {
                PixelDraw.SetPx(tex, cx - 7 + hemWave, 7 + bob, p.RobeBright);
                PixelDraw.SetPx(tex, cx + 7 + hemWave, 7 + bob, p.RobeBright);
            }

            PixelDraw.FillRect(tex, cx - 5, 10 + bob, 11, 10, p.RobeDark);
            PixelDraw.FillRect(tex, cx - 4, 11 + bob, 9, 9, p.RobeMid);
            PixelDraw.FillRect(tex, cx - 3, 12 + bob, 7, 7, p.RobeBright);

            // Crimson corset, front sash & gold lunar belt
            PixelDraw.FillRect(tex, cx - 2, 7 + bob, 5, 12, p.CrimsonDark);
            PixelDraw.FillRect(tex, cx - 1, 8 + bob, 3, 10, p.CrimsonBright);
            PixelDraw.FillRect(tex, cx - 4, 14 + bob, 9, 1, p.Gold);
            PixelDraw.FillRect(tex, cx - 1, 14 + bob, 3, 1, p.GoldHi);
            PixelDraw.SetPx(tex, cx, 13 + bob, p.GoldHi);

            // High gothic vampire collar & crimson inner lining
            PixelDraw.FillRect(tex, cx - 6, 18 + bob, 13, 3, p.RobeDark);
            PixelDraw.FillRect(tex, cx - 5, 19 + bob, 2, 4, p.RobeDark);
            PixelDraw.FillRect(tex, cx + 4, 19 + bob, 2, 4, p.RobeDark);
            PixelDraw.FillRect(tex, cx - 4, 19 + bob, 2, 3, p.CrimsonDark);
            PixelDraw.FillRect(tex, cx + 3, 19 + bob, 2, 3, p.CrimsonDark);
            PixelDraw.SetPx(tex, cx - 4, 21 + bob, p.Gold);
            PixelDraw.SetPx(tex, cx + 4, 21 + bob, p.Gold);
        }

        private static void DrawFaceAndHat(Texture2D tex, int cx, int bob, MorganaAnimPose pose, int f, bool awak, Palette p)
        {
            int fy = 20 + bob + (pose == MorganaAnimPose.DefeatDissolve ? 1 : 0);

            PixelDraw.FillRect(tex, cx - 3, fy, 7, 7, p.Skin);
            PixelDraw.FillRect(tex, cx - 3, fy, 1, 6, p.SkinShade);
            PixelDraw.FillRect(tex, cx + 3, fy, 1, 6, p.SkinShade);
            PixelDraw.FillRect(tex, cx - 2, fy, 5, 1, p.SkinShade);

            PixelDraw.FillRect(tex, cx - 4, fy + 1, 2, 6, p.HairMid);
            PixelDraw.FillRect(tex, cx + 3, fy + 1, 2, 6, p.HairMid);
            PixelDraw.SetPx(tex, cx - 3, fy + 5, p.HairLight);
            PixelDraw.SetPx(tex, cx + 3, fy + 5, p.HairLight);

            bool flashEyes = (pose == MorganaAnimPose.PunchlineTaunt && (f & 1) == 1)
                || pose == MorganaAnimPose.SpellCast
                || pose == MorganaAnimPose.PreShootWindup
                || awak;
            if (pose == MorganaAnimPose.HitStagger || pose == MorganaAnimPose.DefeatDissolve)
            {
                PixelDraw.FillRect(tex, cx - 2, fy + 3, 2, 1, p.EyeRed);
                PixelDraw.FillRect(tex, cx + 1, fy + 3, 2, 1, p.EyeRed);
                PixelDraw.SetPx(tex, cx, fy + 1, p.CrimsonDark);
            }
            else
            {
                Color pupilCol = flashEyes ? p.EyeRed : Color.white;
                PixelDraw.SetPx(tex, cx - 2, fy + 3, p.EyeRed);
                PixelDraw.SetPx(tex, cx - 1, fy + 3, pupilCol);
                PixelDraw.SetPx(tex, cx + 2, fy + 3, p.EyeRed);
                PixelDraw.SetPx(tex, cx + 1, fy + 3, pupilCol);
                if (flashEyes)
                {
                    PixelDraw.SetPx(tex, cx - 2, fy + 4, Color.white);
                    PixelDraw.SetPx(tex, cx + 2, fy + 4, Color.white);
                }
                PixelDraw.FillRect(tex, cx - 1, fy + 1, 3, 1, p.CrimsonBright);
                if (pose == MorganaAnimPose.PunchlineTaunt)
                    PixelDraw.SetPx(tex, cx + 2, fy + 2, p.CrimsonDark);
            }

            // Pointed Gothic Witch / Lunar Mage Hat
            int ht = cx + (pose == MorganaAnimPose.HitStagger ? -1 : 0);
            int hy = fy + 6;
            PixelDraw.FillRect(tex, ht - 9, hy, 19, 2, p.RobeDark);
            PixelDraw.FillRect(tex, ht - 8, hy + 1, 17, 1, p.RobeMid);
            PixelDraw.SetPx(tex, ht - 9, hy, p.Gold);
            PixelDraw.SetPx(tex, ht + 9, hy, p.Gold);
            PixelDraw.FillRect(tex, ht - 5, hy + 2, 11, 2, p.CrimsonDark);
            PixelDraw.FillRect(tex, ht - 4, hy + 2, 9, 1, p.CrimsonBright);
            PixelDraw.SetPx(tex, ht, hy + 3, p.GoldHi);
            PixelDraw.SetPx(tex, ht - 1, hy + 2, p.Gold);
            PixelDraw.SetPx(tex, ht + 1, hy + 2, p.Gold);

            PixelDraw.FillRect(tex, ht - 4, hy + 4, 9, 2, p.RobeDark);
            PixelDraw.FillRect(tex, ht - 3, hy + 4, 7, 2, p.RobeMid);
            PixelDraw.FillRect(tex, ht - 3, hy + 6, 7, 2, p.RobeDark);
            PixelDraw.FillRect(tex, ht - 2, hy + 6, 5, 2, p.RobeBright);
            PixelDraw.FillRect(tex, ht - 1, hy + 8, 5, 2, p.RobeDark);
            PixelDraw.FillRect(tex, ht, hy + 8, 3, 2, p.RobeMid);
            PixelDraw.FillRect(tex, ht + 1, hy + 10, 4, 2, p.RobeDark);
            PixelDraw.FillRect(tex, ht + 3, hy + 12, 3, 1, p.RobeMid);
            PixelDraw.SetPx(tex, ht + 5, hy + 13, p.GoldHi);
        }

        private static void DrawArmsAndStaff(Texture2D tex, int cx, int bob, MorganaAnimPose pose, int f, Palette p)
        {
            switch (pose)
            {
                case MorganaAnimPose.EntranceDescent:
                {
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 11, 13 + bob, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx - 12, 12 + bob, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 5, 18 + bob, cx + 11, 13 + bob, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx + 11, 12 + bob, 2, 2, p.Skin);
                    int sf = (f & 1) == 1 ? 1 : 0;
                    DrawVerticalStaff(tex, cx + 13, 10 + sf, 31 + sf, 34 + sf, p, true);
                    break;
                }
                case MorganaAnimPose.PunchlineTaunt:
                {
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 10, 24 + bob, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx - 11, 24 + bob, 2, 2, p.Skin);
                    int ex = cx - 10, ey = 30 + bob;
                    PixelDraw.FillCircle(tex, ex, ey, 3.0f, p.MoonGlow);
                    PixelDraw.FillCircle(tex, ex, ey, 2.0f, p.RobeDark);
                    PixelDraw.SetPx(tex, ex, ey, p.CrimsonBright);
                    float ang = f * Mathf.PI * 0.25f;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        int rx = Mathf.RoundToInt(ex + Mathf.Cos(ang) * 4.2f * k);
                        int ry = Mathf.RoundToInt(ey + Mathf.Sin(ang) * 2.5f * k);
                        PixelDraw.SetPx(tex, rx, ry, p.GoldHi);
                        PixelDraw.SetPx(tex, rx, ry + 1, p.Gold);
                    }
                    PixelDraw.FillRect(tex, cx + 5, 15 + bob, 3, 3, p.RobeMid);
                    PixelDraw.FillRect(tex, cx + 8, 15 + bob, 2, 2, p.Skin);
                    DrawVerticalStaff(tex, cx + 10, 6, 30, 33, p, true);
                    break;
                }
                case MorganaAnimPose.SpellCast:
                {
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 12, 21 + bob, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx - 13, 20 + bob, 2, 2, p.Skin);
                    PixelDraw.FillCircle(tex, cx - 13.5f, 22.5f + bob, 1.8f, p.MoonCore);
                    PixelDraw.DrawLine(tex, cx + 5, 19 + bob, cx + 9, 26 + bob, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx + 8, 26 + bob, 2, 2, p.Skin);
                    int lift = (f & 1) == 1 ? 1 : 0;
                    DrawVerticalStaff(tex, cx + 10, 12 + bob, 35 + lift, 38 + lift, p, true);
                    break;
                }
                case MorganaAnimPose.HitStagger:
                {
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 12, 22 + bob + f, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx - 13, 22 + bob + f, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 5, 18 + bob, cx + 11, 15 + bob, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx + 11, 14 + bob, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 9, 7, cx + 15, 29, p.StaffWood, 2);
                    PixelDraw.FillCircle(tex, cx + 15.5f, 31.0f, 2.2f, p.MoonGlow);
                    PixelDraw.SetPx(tex, cx + 15, 31, Color.white);
                    break;
                }
                case MorganaAnimPose.AwakenedPhase3:
                {
                    int pulse = (f & 1) == 1 ? 1 : 0;
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 11, 22 + bob + pulse, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx - 12, 22 + bob + pulse, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 5, 18 + bob, cx + 11, 22 + bob + pulse, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx + 11, 22 + bob + pulse, 2, 2, p.Skin);
                    PixelDraw.FillCircle(tex, cx - 12.5f, 25.5f + bob + pulse, 2.2f, p.CrimsonBright);
                    PixelDraw.SetPx(tex, cx - 12, 26 + bob + pulse, p.GoldHi);
                    PixelDraw.FillCircle(tex, cx + 12.5f, 25.5f + bob + pulse, 2.2f, p.MoonGlow);
                    PixelDraw.SetPx(tex, cx + 12, 26 + bob + pulse, Color.white);
                    DrawVerticalStaff(tex, cx + 14, 11 + bob, 33 + bob, 36 + bob, p, true);
                    break;
                }
                case MorganaAnimPose.PreShootWindup:
                {
                    // Anticipation charge pose: both arms pull energy toward raised staff orb (frames 0..3 intensify)
                    int pull = f <= 1 ? 0 : 1;
                    int orbX = cx + 8 + (f >= 3 ? 1 : 0);
                    int orbY = 30 + bob + f;
                    PixelDraw.DrawLine(tex, cx - 5, 18 + bob, cx - 8 - pull, 23 + bob + pull, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx - 9 - pull, 24 + bob + pull, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 4, 18 + bob, cx + 8, 25 + bob + pull, p.RobeBright, 2);
                    PixelDraw.FillRect(tex, cx + 8, 25 + bob + pull, 2, 2, p.Skin);

                    // Angled lunar staff drawn back and rising to peak
                    PixelDraw.DrawLine(tex, cx + 6, 9 + bob, orbX, orbY - 2, p.StaffWood, 2);
                    PixelDraw.FillRect(tex, orbX - 1, orbY - 3, 2, 2, p.GoldHi);
                    float orbRad = 2.0f + f * 0.55f;
                    Color outerCol = f >= 2 ? p.CrimsonBright : p.MoonGlow;
                    Color midCol = f >= 2 ? p.GoldHi : p.MoonCore;
                    PixelDraw.FillCircle(tex, orbX + 0.5f, orbY + 0.5f, orbRad, outerCol);
                    PixelDraw.FillCircle(tex, orbX + 0.5f, orbY + 0.5f, Mathf.Max(1.1f, orbRad * 0.58f), midCol);
                    if (f >= 2)
                        PixelDraw.SetPx(tex, orbX, orbY + 1, Color.white);
                    break;
                }
                case MorganaAnimPose.DefeatDissolve:
                {
                    PixelDraw.DrawLine(tex, cx - 5, 19 + bob, cx - 12, 24 + bob - f, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx - 13, 24 + bob - f, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 5, 19 + bob, cx + 12, 24 + bob - f, p.RobeMid, 2);
                    PixelDraw.FillRect(tex, cx + 12, 24 + bob - f, 2, 2, p.Skin);
                    PixelDraw.DrawLine(tex, cx + 10, 6, cx + 15, 22 - f, p.StaffWood, 2);
                    PixelDraw.FillCircle(tex, cx + 15.5f, 24.0f - f, 1.8f, p.MoonGlow);
                    break;
                }
                default:
                {
                    PixelDraw.FillRect(tex, cx - 9, 14 + bob, 4, 4, p.RobeMid);
                    PixelDraw.FillRect(tex, cx - 10, 13 + bob, 2, 2, p.Skin);
                    int sparkY = 16 + bob + ((f == 1 || f == 2) ? 1 : 0);
                    PixelDraw.SetPx(tex, cx - 11, sparkY, p.MoonGlow);
                    PixelDraw.SetPx(tex, cx - 11, sparkY - 1, p.GoldHi);
                    PixelDraw.FillRect(tex, cx + 5, 14 + bob, 3, 4, p.RobeMid);
                    PixelDraw.FillRect(tex, cx + 7, 14 + bob, 2, 2, p.Skin);
                    DrawVerticalStaff(tex, cx + 9, 6, 29, 32 + ((f == 1 || f == 2) ? 1 : 0), p, false);
                    break;
                }
            }
        }

        private static void DrawVerticalStaff(Texture2D tex, int sx, int yBot, int yTop, int orbY, Palette p, bool brightCrescent)
        {
            PixelDraw.FillRect(tex, sx, yBot, 2, Mathf.Max(4, yTop - yBot), p.StaffWood);
            PixelDraw.FillRect(tex, sx, yTop - 1, 2, 2, p.Gold);
            Color c1 = brightCrescent ? p.GoldHi : p.Gold;
            PixelDraw.SetPx(tex, sx - 1, yTop + 1, p.Gold);
            PixelDraw.SetPx(tex, sx + 2, yTop + 1, p.Gold);
            PixelDraw.SetPx(tex, sx - 2, yTop + 2, c1);
            PixelDraw.SetPx(tex, sx + 3, yTop + 2, c1);
            PixelDraw.FillCircle(tex, sx + 0.5f, orbY, 2.3f, p.MoonGlow);
            PixelDraw.FillRect(tex, sx, orbY, 2, 2, p.MoonCore);
            PixelDraw.SetPx(tex, sx, orbY + 1, Color.white);
        }

        private static void DrawPostOutlineEffects(Texture2D tex, int cx, int headCx, int bob, MorganaAnimPose pose, int f, bool awak, Palette p)
        {
            if (awak)
            {
                PixelDraw.AddRadialGlow(tex, headCx + 0.5f, 30.5f + bob, 11.5f, PixelDraw.Alpha(p.CrimsonBright, 0.24f), 1.9f);
                for (int i = 0; i < 4; i++)
                {
                    int ex = cx - 7 + i * 5 + ((f + i) & 1);
                    int ey = 6 + ((f * 2 + i * 3) % 7);
                    PixelDraw.AddPx(tex, ex, ey, PixelDraw.Alpha((i & 1) == 0 ? p.CrimsonBright : p.MoonGlow, 0.9f));
                }
            }

            switch (pose)
            {
                case MorganaAnimPose.IdleHover:
                {
                    int orbY = 32 + ((f == 1 || f == 2) ? 1 : 0);
                    PixelDraw.AddRadialGlow(tex, cx + 9.5f, orbY, 5.2f, PixelDraw.Alpha(p.MoonGlow, 0.44f), 1.8f);
                    float a1 = f * Mathf.PI * 0.5f;
                    PixelDraw.AddPx(tex, Mathf.RoundToInt(cx + 9.5f + Mathf.Cos(a1) * 4.2f), Mathf.RoundToInt(orbY + Mathf.Sin(a1) * 3.0f), p.GoldHi);
                    PixelDraw.AddPx(tex, Mathf.RoundToInt(cx + 9.5f - Mathf.Cos(a1) * 4.2f), Mathf.RoundToInt(orbY - Mathf.Sin(a1) * 3.0f), p.MoonCore);
                    PixelDraw.AddRadialGlow(tex, cx - 10.5f, 15.5f + bob, 3.2f, PixelDraw.Alpha(p.GoldHi, 0.30f), 1.8f);
                    break;
                }
                case MorganaAnimPose.EntranceDescent:
                {
                    PixelDraw.AddRadialGlow(tex, cx + 0.5f, 24.5f + bob, 12.0f, PixelDraw.Alpha(p.MoonGlow, 0.24f), 2.0f);
                    for (int i = 0; i < 5; i++)
                    {
                        int sx = 5 + i * 6 + ((f + i) & 1);
                        int sy = 36 - ((f * 3 + i * 5) % 24);
                        PixelDraw.AddPx(tex, sx, sy, PixelDraw.Alpha(p.GoldHi, 0.85f));
                        PixelDraw.AddPx(tex, sx, sy + 1, PixelDraw.Alpha(p.MoonCore, 0.55f));
                    }
                    break;
                }
                case MorganaAnimPose.PunchlineTaunt:
                {
                    PixelDraw.AddRadialGlow(tex, cx - 10f, 30f + bob, 6.0f, PixelDraw.Alpha(p.GoldHi, 0.42f), 1.7f);
                    PixelDraw.AddRadialGlow(tex, cx + 10.5f, 33f, 5.2f, PixelDraw.Alpha(p.MoonGlow, 0.45f), 1.8f);
                    if ((f & 1) == 1)
                    {
                        PixelDraw.AddPx(tex, headCx - 3, 23 + bob, PixelDraw.Alpha(p.EyeRed, 0.85f));
                        PixelDraw.AddPx(tex, headCx + 3, 23 + bob, PixelDraw.Alpha(p.EyeRed, 0.85f));
                    }
                    break;
                }
                case MorganaAnimPose.SpellCast:
                {
                    int apexY = 38 + ((f & 1) == 1 ? 1 : 0);
                    int ax = cx + 10;
                    PixelDraw.AddRadialGlow(tex, ax + 0.5f, apexY, 7.5f, PixelDraw.Alpha(p.GoldHi, 0.55f), 1.6f);
                    PixelDraw.AddRadialGlow(tex, cx - 13f, 22f + bob, 4.5f, PixelDraw.Alpha(p.MoonGlow, 0.48f), 1.8f);
                    float arcR = 4.5f + f * 0.7f;
                    for (int s = -3; s <= 3; s++)
                    {
                        float a = s * 0.28f + 0.3f;
                        Color arcCol = ((s + f) & 1) == 0 ? p.GoldHi : p.MoonCore;
                        PixelDraw.AddPx(tex, Mathf.RoundToInt(ax + Mathf.Cos(a) * arcR), Mathf.RoundToInt(apexY + Mathf.Sin(a) * arcR), arcCol);
                        PixelDraw.AddPx(tex, Mathf.RoundToInt(ax - Mathf.Cos(a) * arcR), Mathf.RoundToInt(apexY - Mathf.Sin(a) * arcR), arcCol);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        int wx = cx - 9 + i * 6;
                        int wy = 8 + ((f * 4 + i * 5) % 16);
                        PixelDraw.AddPx(tex, wx, wy, PixelDraw.Alpha(p.MoonGlow, 0.75f));
                        PixelDraw.AddPx(tex, wx, wy + 1, PixelDraw.Alpha(p.MoonCore, 0.50f));
                    }
                    break;
                }
                case MorganaAnimPose.HitStagger:
                {
                    PixelDraw.DrawLine(tex, cx - 6, 13 + f, cx + 1, 20 + f, Color.white, 1, false);
                    PixelDraw.DrawLine(tex, cx + 1, 20 + f, cx + 6, 16 + f, p.GoldHi, 1, false);
                    PixelDraw.DrawLine(tex, cx - 2, 26, cx + 5, 22 + f, p.GoldHi, 1, false);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.05f + f * 0.5f;
                        PixelDraw.AddPx(tex, Mathf.RoundToInt(cx + Mathf.Cos(a) * (8f + (i & 1) * 3f)), Mathf.RoundToInt(19 + Mathf.Sin(a) * 8f), (i & 1) == 0 ? Color.white : p.CrimsonBright);
                    }
                    PixelDraw.AddRadialGlow(tex, cx, 19, 8.0f, PixelDraw.Alpha(p.GoldHi, 0.34f), 1.8f);
                    break;
                }
                case MorganaAnimPose.AwakenedPhase3:
                {
                    int pulse = (f & 1) == 1 ? 1 : 0;
                    PixelDraw.AddRadialGlow(tex, cx - 12.5f, 25.5f + bob + pulse, 5.2f, PixelDraw.Alpha(p.CrimsonBright, 0.50f), 1.7f);
                    PixelDraw.AddRadialGlow(tex, cx + 12.5f, 25.5f + bob + pulse, 5.2f, PixelDraw.Alpha(p.MoonGlow, 0.50f), 1.7f);
                    PixelDraw.AddRadialGlow(tex, cx + 14.5f, 36 + bob, 5.5f, PixelDraw.Alpha(p.GoldHi, 0.48f), 1.7f);
                    break;
                }
                case MorganaAnimPose.PreShootWindup:
                {
                    // Progressive pre-shoot telegraph glow + converging sparks + peak star flare
                    int ox = cx + 8 + (f >= 3 ? 1 : 0);
                    int oy = 30 + bob + f;
                    float glowR = 5.0f + f * 2.0f;
                    Color glowCol = f >= 2 ? p.GoldHi : p.CrimsonBright;
                    PixelDraw.AddRadialGlow(tex, ox + 0.5f, oy + 0.5f, glowR, PixelDraw.Alpha(glowCol, 0.42f + f * 0.14f), 1.55f);
                    PixelDraw.AddRadialGlow(tex, ox + 0.5f, oy + 0.5f, glowR * 0.55f, PixelDraw.Alpha(p.CrimsonBright, 0.35f + f * 0.10f), 1.6f);

                    // Converging sparks pulled inward toward the staff orb
                    float inR = Mathf.Max(2.2f, 9.8f - f * 2.3f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * (Mathf.PI / 3f) + f * 0.38f;
                        int sx = Mathf.RoundToInt(ox + Mathf.Cos(a) * inR);
                        int sy = Mathf.RoundToInt(oy + Mathf.Sin(a) * inR);
                        PixelDraw.AddPx(tex, sx, sy, (i & 1) == 0 ? p.GoldHi : p.CrimsonBright);
                    }

                    // Crisp cross-star glint & blazing eyes on final windup frames
                    if (f >= 2)
                    {
                        int arm = f == 3 ? 5 : 3;
                        for (int d = -arm; d <= arm; d++)
                        {
                            Color starC = Mathf.Abs(d) <= 1 ? Color.white : p.GoldHi;
                            PixelDraw.AddPx(tex, ox + d, oy, starC);
                            PixelDraw.AddPx(tex, ox, oy + d, starC);
                        }
                        PixelDraw.AddPx(tex, headCx - 2, 23 + bob, Color.white);
                        PixelDraw.AddPx(tex, headCx + 2, 23 + bob, Color.white);
                    }
                    break;
                }
                case MorganaAnimPose.DefeatDissolve:
                {
                    float dissolveRatio = (f + 1) * 0.16f;
                    for (int y = 5; y < CanvasH; y++)
                    {
                        float yWeight = 1f - (y - 5f) / 36f;
                        for (int x = 0; x < CanvasW; x++)
                        {
                            if (tex.GetPixel(x, y).a < 0.2f) continue;
                            float h = PixelDraw.Hash01(x, y, 71 + f * 13);
                            if (h < dissolveRatio * (0.45f + yWeight * 0.85f))
                                tex.SetPixel(x, y, Color.clear);
                            else if (h < dissolveRatio * (0.60f + yWeight * 0.90f))
                                tex.SetPixel(x, y, h > 0.25f ? p.GoldHi : p.MoonCore);
                        }
                    }
                    PixelDraw.DrawLine(tex, cx - 4, 12, cx + 2, 22, p.GoldHi, 1, false);
                    PixelDraw.DrawLine(tex, cx + 2, 22, cx - 3, 30, Color.white, 1, false);
                    for (int i = 0; i < 8; i++)
                    {
                        int ex = cx - 10 + ((i * 5 + f * 3) % 21);
                        int ey = 14 + f * 5 + ((i * 7) % 15);
                        if (ey < CanvasH - 1)
                        {
                            PixelDraw.AddPx(tex, ex, ey, (i & 1) == 0 ? p.GoldHi : p.MoonCore);
                            PixelDraw.AddPx(tex, ex, ey - 1, PixelDraw.Alpha(p.CrimsonBright, 0.65f));
                        }
                    }
                    PixelDraw.AddRadialGlow(tex, cx, 22, 10.5f, PixelDraw.Alpha(p.MoonCore, 0.28f + f * 0.06f), 1.8f);
                    break;
                }
            }
        }

        private static Texture2D BuildPortrait(Texture2D spriteTex, bool awakened)
        {
            Texture2D portrait = PixelDraw.CreateBlank(PortraitSize, PortraitSize, FilterMode.Point);
            Color bgEdge = PixelDraw.Hex("#0d051a");
            Color bgMid = awakened ? PixelDraw.Hex("#360d3d") : PixelDraw.Hex("#251042");
            Color bgCenter = awakened ? PixelDraw.Hex("#591242") : PixelDraw.Hex("#3b1a66");

            float half = (PortraitSize - 1) * 0.5f;
            for (int y = 0; y < PortraitSize; y++)
            {
                int sy = 12 + y;
                float dy = (y - half) / half;
                for (int x = 0; x < PortraitSize; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    Color bg = dist < 0.55f
                        ? Color.Lerp(bgCenter, bgMid, dist / 0.55f)
                        : Color.Lerp(bgMid, bgEdge, (dist - 0.55f) / 0.45f);
                    portrait.SetPixel(x, y, bg);

                    int sx = 2 + x;
                    if (sx >= 0 && sx < spriteTex.width && sy >= 0 && sy < spriteTex.height)
                    {
                        Color src = spriteTex.GetPixel(sx, sy);
                        if (src.a > 0.01f)
                            PixelDraw.BlendPx(portrait, x, y, src);
                    }

                    float edge = Mathf.Clamp01((dist - 0.72f) / 0.45f);
                    if (edge > 0.01f)
                        PixelDraw.BlendPx(portrait, x, y, new Color(0.04f, 0.01f, 0.08f, edge * 0.52f));
                }
            }

            portrait.Apply(false, false);
            return portrait;
        }
    }
}
