using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art castle chamber architecture & gothic furniture for the Castle Wardrobe:
    /// fluted gothic arch vault with blazoned keystone, 4-frame animated wrought-iron chandelier,
    /// carved gothic bookshelf with grimoires/blood-vial/skull, gilded ancestral mirror with
    /// vampiric reflection, 4-frame standing floor candelabras, draped velvet curtains,
    /// perspective royal carpet, delicate corner cobweb, and seamless nocturnal ground mist.
    /// Zero imported assets, zero emoji.
    /// </summary>
    internal static class WardrobeCastleFurniture
    {
        public const int ChandelierFrameCount = 4;
        public const int CandelabraFrameCount = 4;

        // Normalized anchor points (GUI space: u = 0..1 left-right, vGui = 0..1 top-bottom)
        internal const float BookshelfVialU = 32.5f / 46f;
        internal const float BookshelfVialVGui = 1f - (39.5f / 78f);
        internal const float MirrorLeftEyeU = 19.5f / 44f;
        internal const float MirrorRightEyeU = 24.5f / 44f;
        internal const float MirrorEyeVGui = 1f - (33.5f / 64f);

        // Shared gothic chamber palette (matching WardrobeCastleBackdrop)
        private static readonly Color ColOutline = PixelDraw.Hex("#0d0814");
        private static readonly Color StDark = PixelDraw.Hex("#1b1326");
        private static readonly Color StMid = PixelDraw.Hex("#271c36");
        private static readonly Color StWarm = PixelDraw.Hex("#322245");
        private static readonly Color StHi = PixelDraw.Hex("#47355e");
        private static readonly Color IronDark = PixelDraw.Hex("#171124");
        private static readonly Color IronMid = PixelDraw.Hex("#2c223e");
        private static readonly Color IronHi = PixelDraw.Hex("#564473");
        private static readonly Color GoldDark = PixelDraw.Hex("#92400e");
        private static readonly Color GoldDeep = PixelDraw.Hex("#78350f");
        private static readonly Color GoldMid = PixelDraw.Hex("#f59e0b");
        private static readonly Color GoldWarm = PixelDraw.Hex("#d97706");
        private static readonly Color GoldHi = PixelDraw.Hex("#fef08a");
        private static readonly Color RubyDark = PixelDraw.Hex("#880e2b");
        private static readonly Color RubyMid = PixelDraw.Hex("#be123c");
        private static readonly Color RubyBright = PixelDraw.Hex("#e11d48");
        private static readonly Color RubyHi = PixelDraw.Hex("#ff4d7d");

        private static Texture2D _archVaultTex;
        private static Texture2D[] _chandelierFrames;
        private static Texture2D _bookshelfTex;
        private static Texture2D _ancestralMirrorTex;
        private static Texture2D[] _candelabraFrames;
        private static Texture2D _curtainLeftTex;
        private static Texture2D _curtainRightTex;
        private static Texture2D _royalCarpetTex;
        private static Texture2D _cobwebTex;
        private static Texture2D _groundMistTex;

        /// <summary>
        /// Fluted stone gothic columns along left/right edges joined by a sculpted ogival vault
        /// and blazoned keystone at the top apex. Center stays widely transparent.
        /// </summary>
        public static Texture2D GetGothicArchVault()
        {
            if (_archVaultTex != null) return _archVaultTex;
            const int w = 160;
            const int h = 180;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            // Fluted columns, stepped plinths & carved gothic capitals on left & right borders
            DrawFlutedColumn(tex, 0, 12, 12, 138, true);
            DrawFlutedColumn(tex, w - 13, w - 1, 12, 138, false);
            DrawColumnPlinth(tex, 0, 17, true);
            DrawColumnPlinth(tex, w - 18, w - 1, false);
            DrawColumnCapital(tex, 0, 19, true);
            DrawColumnCapital(tex, w - 20, w - 1, false);

            // Pointed ogival vault arch spanning top from left capital to right capital
            float halfW = (w - 1) * 0.5f;
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs(x - halfW) / halfW;
                float archDrop = Mathf.Pow(Mathf.Clamp01(nx / 0.88f), 1.65f) * 33f;
                int innerY = nx > 0.88f ? 136 : Mathf.RoundToInt(169f - archDrop);

                for (int y = innerY; y < h; y++)
                {
                    int d = y - innerY;
                    Color c;
                    if (d == 0) c = ColOutline;
                    else if (d == 1) c = StHi;
                    else if (d == 2) c = ((x / 3) % 2 == 0) ? GoldWarm : GoldDeep;
                    else if (d == 3) c = StDark;
                    else
                    {
                        bool seam = (y % 9 == 0) || ((x + (y / 9) * 5) % 14 == 0);
                        int blk = (x / 10 + y / 7) & 3;
                        c = seam ? ColOutline : (y >= h - 2 ? StDark : (blk == 0 ? StDark : (blk < 3 ? StMid : StWarm)));
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            // Blazoned keystone shield at top center apex
            int kx = w / 2;
            PixelDraw.FillRect(tex, kx - 6, 167, 12, 11, ColOutline);
            PixelDraw.FillRect(tex, kx - 5, 168, 10, 9, StMid);
            PixelDraw.FillRect(tex, kx - 4, 166, 8, 2, ColOutline);
            PixelDraw.FillRect(tex, kx - 3, 167, 6, 1, GoldDeep);
            PixelDraw.FillRect(tex, kx - 2, 165, 4, 2, ColOutline);
            PixelDraw.DrawRectOutline(tex, kx - 5, 168, 10, 9, GoldWarm);
            PixelDraw.SetPx(tex, kx - 5, 176, GoldHi);
            PixelDraw.SetPx(tex, kx + 4, 176, GoldHi);
            PixelDraw.FillRect(tex, kx - 3, 170, 6, 5, RubyDark);
            PixelDraw.FillRect(tex, kx - 2, 171, 4, 3, RubyMid);
            PixelDraw.SetPx(tex, kx - 1, 173, RubyHi);
            PixelDraw.SetPx(tex, kx, 173, GoldHi);

            tex.Apply();
            _archVaultTex = tex;
            return _archVaultTex;
        }

        /// <summary>
        /// 4-frame animated hanging wrought-iron gothic chandelier with 5 flickering candles.
        /// </summary>
        public static Texture2D GetChandelierFrame(int frame)
        {
            if (_chandelierFrames == null)
            {
                _chandelierFrames = new Texture2D[ChandelierFrameCount];
                for (int f = 0; f < ChandelierFrameCount; f++)
                    _chandelierFrames[f] = BuildChandelierFrame(f);
            }
            return _chandelierFrames[Mathf.Abs(frame) % ChandelierFrameCount];
        }

        /// <summary>
        /// Carved dark gothic bookshelf with 4 shelves of grimoires, glowing blood vial, and decorative skull.
        /// </summary>
        public static Texture2D GetGothicBookshelf()
        {
            if (_bookshelfTex != null) return _bookshelfTex;
            const int w = 46;
            const int h = 78;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color woodDark = PixelDraw.Hex("#1b1024");
            Color woodMid = PixelDraw.Hex("#2e1a36");
            Color woodHi = PixelDraw.Hex("#472b52");
            Color cavity = PixelDraw.Hex("#11091a");

            PixelDraw.FillEllipse(tex, 23f, 2f, 21f, 2.2f, new Color(0f, 0f, 0f, 0.45f));
            PixelDraw.FillRect(tex, 2, 2, 42, 66, ColOutline);
            PixelDraw.FillRect(tex, 3, 3, 40, 64, woodMid);
            PixelDraw.FillRect(tex, 6, 7, 34, 57, cavity);

            // Base plinth & fluted stiles
            PixelDraw.FillRect(tex, 1, 2, 44, 5, woodDark);
            PixelDraw.FillRect(tex, 2, 6, 42, 1, woodHi);
            PixelDraw.FillRect(tex, 5, 2, 36, 1, ColOutline);
            PixelDraw.FillRect(tex, 8, 4, 30, 1, GoldDark);
            PixelDraw.FillRect(tex, 3, 7, 3, 59, woodMid);
            PixelDraw.FillRect(tex, 4, 7, 1, 59, woodHi);
            PixelDraw.FillRect(tex, 40, 7, 3, 59, woodMid);
            PixelDraw.FillRect(tex, 41, 7, 1, 59, woodDark);

            // Pointed gothic cornice pediment at top (y=66..77)
            PixelDraw.FillRect(tex, 1, 66, 44, 3, woodDark);
            PixelDraw.FillRect(tex, 2, 68, 42, 1, woodHi);
            PixelDraw.FillRect(tex, 4, 67, 38, 1, GoldMid);
            for (int dy = 0; dy < 8; dy++)
            {
                int y = 69 + dy;
                int inset = 4 + dy * 2;
                int span = w - inset * 2;
                if (span <= 0) break;
                PixelDraw.FillRect(tex, inset, y, span, 1, dy == 7 ? GoldMid : woodMid);
                PixelDraw.SetPx(tex, inset, y, ColOutline);
                PixelDraw.SetPx(tex, inset + span - 1, y, ColOutline);
                if (dy < 6 && span > 4)
                    PixelDraw.FillRect(tex, inset + 2, y, span - 4, 1, dy % 2 == 0 ? woodDark : woodHi);
            }
            PixelDraw.FillRect(tex, 22, 74, 2, 4, GoldMid);
            PixelDraw.SetPx(tex, 22, 77, GoldHi);
            PixelDraw.FillRect(tex, 21, 70, 4, 3, RubyDark);
            PixelDraw.SetPx(tex, 22, 71, RubyHi);

            // 4 shelf boards
            int[] shelfY = { 6, 20, 34, 48 };
            for (int i = 0; i < shelfY.Length; i++)
            {
                PixelDraw.FillRect(tex, 6, shelfY[i], 34, 2, woodDark);
                PixelDraw.FillRect(tex, 6, shelfY[i] + 1, 34, 1, woodHi);
            }

            Color[] bookColors =
            {
                RubyDark, PixelDraw.Hex("#4c1d95"), PixelDraw.Hex("#b45309"), PixelDraw.Hex("#1e1b2e"),
                RubyMid, PixelDraw.Hex("#cbb896"), PixelDraw.Hex("#312e59"), PixelDraw.Hex("#6b0922")
            };

            DrawBookRow(tex, 7, 39, 8, 11, bookColors, 0);
            DrawBookRow(tex, 7, 34, 22, 11, bookColors, 3);
            for (int dy = 0; dy < 9; dy++)
            {
                int lx = 34 + dy / 3;
                PixelDraw.FillRect(tex, lx, 22 + dy, 3, 1, bookColors[4]);
                PixelDraw.SetPx(tex, lx, 22 + dy, ColOutline);
            }
            DrawBookRow(tex, 7, 26, 36, 11, bookColors, 5);
            DrawBloodVial(tex, 32, 36);
            DrawBookRow(tex, 7, 23, 50, 12, bookColors, 2);
            DrawShelfSkull(tex, 32, 50);

            tex.Apply();
            _bookshelfTex = tex;
            return _bookshelfTex;
        }

        /// <summary>
        /// Tall gothic ancestral mirror with sculpted gilded frame, top ruby,
        /// nocturnal glass reflecting a cloaked vampiric silhouette, and diagonal moonlight sheen.
        /// </summary>
        public static Texture2D GetAncestralMirror()
        {
            if (_ancestralMirrorTex != null) return _ancestralMirrorTex;
            const int w = 44;
            const int h = 64;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            PixelDraw.FillRectBlend(tex, 6, 1, 34, 51, new Color(0f, 0f, 0f, 0.40f));

            // Sculpted gilded rectangular frame & corner bosses
            PixelDraw.FillRect(tex, 4, 3, 36, 49, ColOutline);
            PixelDraw.FillRect(tex, 5, 4, 34, 47, GoldDeep);
            PixelDraw.FillRect(tex, 6, 5, 32, 45, GoldWarm);
            PixelDraw.DrawRectOutline(tex, 6, 5, 32, 45, GoldMid);
            PixelDraw.FillRect(tex, 7, 49, 30, 1, GoldHi);
            PixelDraw.FillRect(tex, 7, 6, 30, 43, StDark);
            DrawGoldBoss(tex, 4, 3);
            DrawGoldBoss(tex, 36, 3);
            DrawGoldBoss(tex, 4, 48);
            DrawGoldBoss(tex, 36, 48);

            // Pointed gothic pediment crest & top ruby medallion
            for (int dy = 0; dy <= 11; dy++)
            {
                int y = 51 + dy;
                int halfSpan = Mathf.Max(0, 15 - Mathf.RoundToInt(dy * 1.32f));
                PixelDraw.FillRect(tex, 20 - halfSpan, y, halfSpan * 2 + 3, 1, ColOutline);
                if (halfSpan > 0)
                {
                    PixelDraw.FillRect(tex, 21 - halfSpan, y, halfSpan * 2 + 1, 1, dy % 2 == 0 ? GoldWarm : GoldMid);
                    if (halfSpan > 2)
                        PixelDraw.FillRect(tex, 23 - halfSpan, y, (halfSpan - 2) * 2 + 1, 1, GoldDeep);
                }
            }
            PixelDraw.SetPx(tex, 21, 62, GoldHi);
            PixelDraw.SetPx(tex, 22, 62, GoldHi);
            PixelDraw.FillRect(tex, 19, 54, 6, 5, ColOutline);
            PixelDraw.FillRect(tex, 20, 55, 4, 3, RubyDark);
            PixelDraw.FillRect(tex, 21, 55, 2, 3, RubyBright);
            PixelDraw.SetPx(tex, 21, 57, PixelDraw.Hex("#ff6b93"));

            // Dark nocturnal glass gradient
            Color glassBot = PixelDraw.Hex("#0b0716");
            Color glassMid = PixelDraw.Hex("#161029");
            Color glassTop = PixelDraw.Hex("#251b40");
            for (int y = 7; y <= 47; y++)
            {
                float t = (y - 7f) / 40f;
                Color gc = t < 0.5f ? Color.Lerp(glassBot, glassMid, t * 2f) : Color.Lerp(glassMid, glassTop, (t - 0.5f) * 2f);
                for (int x = 8; x <= 35; x++) tex.SetPixel(x, y, gc);
            }

            // Cloaked vampiric silhouette reflected inside the glass
            Color silDark = PixelDraw.Hex("#0c0717");
            Color silMid = PixelDraw.Hex("#1c1430");
            Color silCollar = PixelDraw.Hex("#2f173c");
            Color silRim = PixelDraw.Hex("#473869");
            Color silFace = PixelDraw.Hex("#30254a");

            PixelArtShapes.FillTrapezoid(tex, 7, 10f, 33f, 24, 14f, 29f, silDark);
            PixelArtShapes.FillTrapezoid(tex, 8, 12f, 31f, 23, 15f, 28f, silMid);
            PixelDraw.FillRect(tex, 20, 12, 4, 11, PixelDraw.Hex("#2e0e26"));
            PixelArtShapes.FillTriangle(tex, 14f, 23f, 11f, 34f, 18f, 27f, silCollar);
            PixelArtShapes.FillTriangle(tex, 29f, 23f, 32f, 34f, 25f, 27f, silCollar);
            PixelDraw.DrawLine(tex, 12, 33, 14, 24, silRim);
            PixelDraw.DrawLine(tex, 31, 33, 29, 24, silRim);

            PixelDraw.FillEllipse(tex, 21.5f, 34f, 4.6f, 5.6f, silDark);
            PixelDraw.FillEllipse(tex, 21.5f, 33.2f, 3.3f, 4.0f, silFace);
            PixelDraw.FillEllipse(tex, 21.5f, 37.5f, 4.8f, 3.0f, silDark);
            PixelDraw.FillRect(tex, 17, 34, 2, 4, silDark);
            PixelDraw.FillRect(tex, 25, 34, 2, 4, silDark);
            PixelDraw.DrawLine(tex, 17, 36, 19, 39, silRim);
            PixelDraw.SetPx(tex, 18, 33, silRim);

            // Subtle diagonal moonlit reflection streaks
            Color sheenA = new Color(0.82f, 0.80f, 1f, 0.16f);
            Color sheenB = new Color(0.92f, 0.90f, 1f, 0.10f);
            for (int y = 7; y <= 47; y++)
                for (int x = 8; x <= 35; x++)
                {
                    int d = x + y;
                    if (d == 47 || d == 48) PixelDraw.BlendPx(tex, x, y, sheenA);
                    else if (d == 49 || d == 61 || d == 62) PixelDraw.BlendPx(tex, x, y, sheenB);
                }

            tex.Apply();
            _ancestralMirrorTex = tex;
            return _ancestralMirrorTex;
        }

        /// <summary>
        /// 4-frame animated freestanding gothic floor candelabra in wrought iron & gold with 3 candles.
        /// </summary>
        public static Texture2D GetStandingCandelabra(int frame)
        {
            if (_candelabraFrames == null)
            {
                _candelabraFrames = new Texture2D[CandelabraFrameCount];
                for (int f = 0; f < CandelabraFrameCount; f++)
                    _candelabraFrames[f] = BuildCandelabraFrame(f);
            }
            return _candelabraFrames[Mathf.Abs(frame) % CandelabraFrameCount];
        }

        /// <summary>
        /// Richly draped crimson velvet curtain with golden trim and tieback cord sweeping it open.
        /// </summary>
        public static Texture2D GetVelvetCurtain(bool rightSide)
        {
            if (!rightSide && _curtainLeftTex != null) return _curtainLeftTex;
            if (rightSide && _curtainRightTex != null) return _curtainRightTex;
            Texture2D tex = BuildVelvetCurtain(rightSide);
            if (rightSide) _curtainRightTex = tex;
            else _curtainLeftTex = tex;
            return tex;
        }

        /// <summary>
        /// Perspective trapezoidal royal crimson & gold castle floor carpet with diamond motif and gold fringes.
        /// </summary>
        public static Texture2D GetRoyalFloorCarpet()
        {
            if (_royalCarpetTex != null) return _royalCarpetTex;
            const int w = 156;
            const int h = 36;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color deepVelvet = PixelDraw.Hex("#450616");
            Color brightVelvet = PixelDraw.Hex("#d41946");

            PixelArtShapes.FillTrapezoid(tex, 1, 3f, 152f, 32, 24f, 131f, new Color(0f, 0f, 0f, 0.45f), blend: true);

            const int yBot = 3;
            const int yTop = 33;
            float cx = (w - 1) * 0.5f;

            for (int y = yBot; y <= yTop; y++)
            {
                float tv = (y - yBot) / (float)(yTop - yBot);
                float leftEdge = Mathf.Lerp(7f, 27f, tv);
                float rightEdge = Mathf.Lerp(148f, 128f, tv);
                int lx = Mathf.RoundToInt(leftEdge);
                int rx = Mathf.RoundToInt(rightEdge);
                float span = Mathf.Max(1f, rightEdge - leftEdge);

                // Golden fringes along slanted ends
                if (y > yBot && y < yTop)
                {
                    bool longFringe = (y % 2 == 0);
                    PixelDraw.FillRect(tex, lx - (longFringe ? 3 : 2), y, longFringe ? 3 : 2, 1, longFringe ? GoldMid : GoldDark);
                    PixelDraw.FillRect(tex, rx + 1, y, longFringe ? 3 : 2, 1, longFringe ? GoldMid : GoldDark);
                    if (longFringe)
                    {
                        PixelDraw.SetPx(tex, lx - 3, y, GoldDark);
                        PixelDraw.SetPx(tex, rx + 3, y, GoldDark);
                    }
                }

                for (int x = lx; x <= rx; x++)
                {
                    float distEdgeH = Mathf.Min(x - lx, rx - x);
                    int distEdgeV = Mathf.Min(y - yBot, yTop - y);
                    Color col;
                    if (distEdgeV == 0 || distEdgeH <= 0.5f) col = deepVelvet;
                    else if (distEdgeV <= 2 || distEdgeH <= 2.5f)
                        col = ((x + y) % 5 == 0) ? GoldHi : (distEdgeV == 1 || distEdgeH <= 1.5f ? GoldMid : GoldDark);
                    else if (distEdgeV == 4 || Mathf.Abs(distEdgeH - 4.5f) < 0.6f)
                        col = ((x + y) % 2 == 0) ? GoldDark : RubyDark;
                    else
                    {
                        float normX = Mathf.Abs(x - cx) / (span * 0.5f);
                        bool weave = ((x + y * 2) & 3) == 0;
                        col = normX < 0.42f ? (weave ? brightVelvet : RubyMid)
                            : (normX < 0.78f ? (weave ? RubyMid : RubyDark) : (weave ? RubyDark : deepVelvet));
                    }
                    tex.SetPixel(x, y, col);
                }
            }

            // Central gothic diamond medallion woven in gold & deep ruby
            for (int y = 9; y <= 27; y++)
                for (int x = 52; x <= 104; x++)
                {
                    float manh = Mathf.Abs(x - cx) / 22f + Mathf.Abs(y - 18f) / 8.5f;
                    if (manh > 1.02f) continue;
                    Color mc = manh >= 0.86f ? (((x + y) % 3 == 0) ? GoldHi : GoldMid)
                        : (manh >= 0.72f ? deepVelvet
                        : (manh >= 0.58f ? GoldDark
                        : (manh < 0.24f ? (manh < 0.12f ? GoldHi : GoldMid)
                        : (((x + y) & 1) == 0 ? deepVelvet : RubyDark))));
                    tex.SetPixel(x, y, mc);
                }

            tex.Apply();
            _royalCarpetTex = tex;
            return _royalCarpetTex;
        }

        /// <summary>
        /// Delicate translucent gothic spider cobweb anchored to the upper-left corner.
        /// </summary>
        public static Texture2D GetCornerCobweb()
        {
            if (_cobwebTex != null) return _cobwebTex;
            const int sz = 32;
            Texture2D tex = PixelDraw.CreateBlank(sz, sz);

            float ox = 0.5f;
            float oy = sz - 1.5f;
            float[] anglesDeg = { -4f, -20f, -37f, -54f, -71f, -86f };
            float[] lengths = { 29f, 27f, 30f, 28f, 26f, 28f };

            for (int i = 0; i < anglesDeg.Length; i++)
            {
                float rad = anglesDeg[i] * Mathf.Deg2Rad;
                int steps = Mathf.CeilToInt(lengths[i] * 1.5f);
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    int px = Mathf.RoundToInt(ox + Mathf.Cos(rad) * lengths[i] * t);
                    int py = Mathf.RoundToInt(oy + Mathf.Sin(rad) * lengths[i] * t);
                    PixelDraw.BlendPx(tex, px, py, new Color(0.86f, 0.84f, 0.96f, Mathf.Lerp(0.46f, 0.08f, t * t)));
                }
            }

            float[] ringRadii = { 6.5f, 12.5f, 18.5f, 24.5f };
            for (int rIdx = 0; rIdx < ringRadii.Length; rIdx++)
            {
                float r = ringRadii[rIdx];
                float baseAlpha = Mathf.Lerp(0.40f, 0.16f, rIdx / 3f);
                for (int i = 0; i < anglesDeg.Length - 1; i++)
                {
                    float a0 = anglesDeg[i] * Mathf.Deg2Rad;
                    float a1 = anglesDeg[i + 1] * Mathf.Deg2Rad;
                    Vector2 p0 = new Vector2(ox + Mathf.Cos(a0) * r, oy + Mathf.Sin(a0) * r);
                    Vector2 p1 = new Vector2(ox + Mathf.Cos(a1) * r, oy + Mathf.Sin(a1) * r);
                    Vector2 ctrl = Vector2.Lerp((p0 + p1) * 0.5f, new Vector2(ox, oy), 0.18f);
                    for (int s = 0; s <= 12; s++)
                    {
                        float t = s / 12f;
                        float u = 1f - t;
                        Vector2 pt = (u * u) * p0 + (2f * u * t) * ctrl + (t * t) * p1;
                        PixelDraw.BlendPx(tex, Mathf.RoundToInt(pt.x), Mathf.RoundToInt(pt.y), new Color(0.84f, 0.82f, 0.95f, baseAlpha));
                    }
                }
            }

            tex.Apply();
            _cobwebTex = tex;
            return _cobwebTex;
        }

        /// <summary>
        /// Horizontally seamless creeping nocturnal floor mist strip (64x24, Bilinear, Repeat).
        /// </summary>
        public static Texture2D GetGroundMistTile()
        {
            if (_groundMistTex != null) return _groundMistTex;
            const int w = 64;
            const int h = 24;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear, TextureWrapMode.Repeat);

            for (int x = 0; x < w; x++)
            {
                float ang = (x / (float)w) * Mathf.PI * 2f;
                float crest = 0.55f
                    + 0.25f * (0.5f + 0.5f * Mathf.Sin(ang + 0.4f))
                    + 0.14f * (0.5f + 0.5f * Mathf.Cos(ang * 2f - 0.8f))
                    + 0.06f * (0.5f + 0.5f * Mathf.Sin(ang * 3f + 1.7f));

                for (int y = 0; y < h; y++)
                {
                    float ny = (y + 0.5f) / h;
                    if (ny >= crest) continue;
                    float topFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((crest - ny) / (crest * 0.65f)));
                    float botFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ny / 0.22f));
                    float wisps = 0.72f + 0.28f * Mathf.Sin(ang * 2f + ny * 5.2f) * Mathf.Cos(ang * 3f - ny * 3.1f);
                    float a = Mathf.Clamp01(topFade * botFade * wisps * 0.62f);
                    if (a > 0.004f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            _groundMistTex = tex;
            return _groundMistTex;
        }

        // ---- Private procedural builders ----

        private static Texture2D BuildChandelierFrame(int frame)
        {
            const int w = 84;
            const int h = 44;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            int cx = w / 2;

            // Central hanging chain
            for (int y = 26; y < h; y++)
            {
                if (y % 4 <= 1)
                {
                    PixelDraw.FillRect(tex, cx - 2, y, 4, 1, ColOutline);
                    PixelDraw.SetPx(tex, cx - 1, y, IronHi);
                    PixelDraw.SetPx(tex, cx, y, IronMid);
                }
                else
                {
                    PixelDraw.FillRect(tex, cx - 1, y, 2, 1, IronDark);
                    PixelDraw.SetPx(tex, cx - 1, y, IronMid);
                }
            }

            // Suspension struts & gothic scrollwork
            PixelDraw.DrawLine(tex, cx - 1, 27, 13, 18, ColOutline, 2);
            PixelDraw.DrawLine(tex, cx - 1, 27, 13, 18, IronMid, 1);
            PixelDraw.DrawLine(tex, cx, 27, 70, 18, ColOutline, 2);
            PixelDraw.DrawLine(tex, cx, 27, 70, 18, IronMid, 1);
            PixelDraw.DrawLine(tex, cx - 1, 25, 26, 17, IronDark, 1);
            PixelDraw.DrawLine(tex, cx, 25, 57, 17, IronDark, 1);
            PixelDraw.DrawLine(tex, 15, 14, 28, 10, IronDark);
            PixelDraw.DrawLine(tex, 28, 10, cx - 2, 13, IronMid);
            PixelDraw.DrawLine(tex, 68, 14, 55, 10, IronDark);
            PixelDraw.DrawLine(tex, 55, 10, cx + 1, 13, IronMid);

            // Wide wrought-iron crown hoop + gold studs
            PixelDraw.FillRect(tex, 8, 14, 68, 5, ColOutline);
            PixelDraw.FillRect(tex, 9, 15, 66, 3, IronMid);
            PixelDraw.FillRect(tex, 10, 17, 64, 1, IronHi);
            PixelDraw.FillRect(tex, 10, 15, 64, 1, IronDark);
            for (int x = 14; x <= 70; x += 7)
            {
                PixelDraw.SetPx(tex, x, 16, GoldMid);
                PixelDraw.SetPx(tex, x, 13, IronDark);
            }

            // Central hub & ruby finial drop
            PixelDraw.FillRect(tex, cx - 3, 12, 6, 15, ColOutline);
            PixelDraw.FillRect(tex, cx - 2, 13, 4, 13, IronMid);
            PixelDraw.FillRect(tex, cx - 2, 24, 4, 2, GoldMid);
            PixelDraw.FillRect(tex, cx - 2, 14, 4, 2, GoldMid);
            PixelDraw.SetPx(tex, cx - 1, 25, GoldHi);
            PixelDraw.FillRect(tex, cx - 2, 8, 4, 4, ColOutline);
            PixelDraw.FillRect(tex, cx - 1, 9, 2, 3, GoldMid);
            PixelDraw.FillRect(tex, cx - 1, 6, 2, 3, RubyMid);
            PixelDraw.SetPx(tex, cx - 1, 8, RubyHi);
            PixelDraw.FillRect(tex, cx - 1, 4, 2, 2, ColOutline);
            PixelDraw.SetPx(tex, cx - 1, 4, GoldDark);

            // 5 Candles with animated flickering flames
            int[] candleX = { 11, 26, cx, 58, 73 };
            int[] candleY = { 19, 18, 21, 18, 19 };
            int[] candleH = { 7, 8, 8, 8, 7 };
            for (int i = 0; i < candleX.Length; i++)
                DrawCandleAndFlame(tex, candleX[i], candleY[i], candleH[i], (frame + i * 3) % ChandelierFrameCount, i % 2 == 0);

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCandelabraFrame(int frame)
        {
            const int w = 26;
            const int h = 56;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            const int cx = 13;

            PixelDraw.FillEllipse(tex, cx, 2f, 9.5f, 2f, new Color(0f, 0f, 0f, 0.45f));

            // Tripod claw base
            PixelDraw.DrawLine(tex, cx - 1, 9, 5, 2, ColOutline, 2);
            PixelDraw.DrawLine(tex, cx - 1, 9, 5, 2, IronMid, 1);
            PixelDraw.DrawLine(tex, cx, 9, 20, 2, ColOutline, 2);
            PixelDraw.DrawLine(tex, cx, 9, 20, 2, IronMid, 1);
            PixelDraw.FillRect(tex, cx - 2, 2, 4, 8, ColOutline);
            PixelDraw.FillRect(tex, cx - 1, 3, 2, 7, IronMid);
            PixelDraw.FillRect(tex, 4, 2, 2, 2, GoldMid);
            PixelDraw.FillRect(tex, 19, 2, 2, 2, GoldMid);
            PixelDraw.FillRect(tex, cx - 1, 2, 2, 2, GoldDark);

            // Turned iron & brass shaft
            PixelDraw.FillRect(tex, cx - 2, 9, 4, 31, ColOutline);
            PixelDraw.FillRect(tex, cx - 1, 9, 2, 31, IronMid);
            PixelDraw.FillRect(tex, cx - 1, 10, 1, 29, IronHi);
            int[] ringY = { 10, 19, 29, 36 };
            for (int i = 0; i < ringY.Length; i++)
            {
                PixelDraw.FillRect(tex, cx - 3, ringY[i], 6, 2, ColOutline);
                PixelDraw.FillRect(tex, cx - 2, ringY[i], 4, 2, GoldMid);
                PixelDraw.SetPx(tex, cx - 1, ringY[i] + 1, GoldHi);
            }

            // Curved branches & 3 animated candles
            DrawCurvedArm(tex, cx - 2, 32, 5, 38);
            DrawCurvedArm(tex, cx + 1, 32, 20, 38);
            DrawCandleAndFlame(tex, 5, 39, 6, (frame + 1) % CandelabraFrameCount, true);
            DrawCandleAndFlame(tex, cx, 41, 6, frame % CandelabraFrameCount, false);
            DrawCandleAndFlame(tex, 20, 39, 6, (frame + 2) % CandelabraFrameCount, true);

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildVelvetCurtain(bool rightSide)
        {
            const int w = 28;
            const int h = 88;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color outline = PixelDraw.Hex("#1a040c");
            Color vDeep = PixelDraw.Hex("#450616");
            Color vDark = PixelDraw.Hex("#690a22");
            Color vBright = PixelDraw.Hex("#de1f4c");
            Color rod = PixelDraw.Hex("#3a2b4a");

            const int tieY = 29;
            for (int y = 4; y <= h - 5; y++)
            {
                float innerXf = y >= tieY
                    ? Mathf.Lerp(11f, 24.5f, Mathf.Pow((y - tieY) / (float)(h - 5 - tieY), 0.72f))
                    : Mathf.Lerp(11f, 18.5f, Mathf.Pow((tieY - y) / (float)(tieY - 4), 0.85f));
                int innerX = Mathf.Clamp(Mathf.RoundToInt(innerXf), 6, w - 2);

                for (int x = 0; x <= innerX; x++)
                {
                    Color col;
                    if (x == innerX || x == 0) col = outline;
                    else if (x == innerX - 1) col = (y % 3 == 0) ? GoldHi : GoldMid;
                    else if (x == innerX - 2) col = GoldDark;
                    else
                    {
                        float u = x / Mathf.Max(1f, (float)(innerX - 2));
                        float pleat = Mathf.Sin(u * Mathf.PI * 5.2f + (y < tieY ? -0.35f : 0.25f));
                        float pinch = 1f - 0.22f * Mathf.Exp(-Mathf.Abs(y - tieY) * 0.14f);
                        col = pleat > 0.55f ? (pinch > 0.86f ? vBright : RubyMid)
                            : (pleat > 0.05f ? RubyMid : (pleat > -0.45f ? RubyDark : (pleat > -0.78f ? vDark : vDeep)));
                    }
                    SetMirroredPx(tex, w, x, y, col, rightSide);
                }
            }

            // Bottom gold fringe
            for (int x = 1; x <= 18; x++)
            {
                SetMirroredPx(tex, w, x, 3, (x % 2 == 0) ? GoldMid : GoldDark, rightSide);
                if (x % 3 != 0) SetMirroredPx(tex, w, x, 2, GoldDark, rightSide);
                if (x % 4 == 0) SetMirroredPx(tex, w, x, 4, GoldHi, rightSide);
            }

            // Braided gold tieback cord & tassel
            for (int x = 0; x <= 12; x++)
            {
                int cy = tieY + (x > 8 ? 1 : 0);
                SetMirroredPx(tex, w, x, cy + 1, outline, rightSide);
                SetMirroredPx(tex, w, x, cy, (x % 2 == 0) ? GoldHi : GoldMid, rightSide);
                SetMirroredPx(tex, w, x, cy - 1, GoldDark, rightSide);
            }
            for (int ty = tieY - 7; ty <= tieY - 2; ty++)
            {
                SetMirroredPx(tex, w, 10, ty, ty == tieY - 2 ? GoldHi : GoldMid, rightSide);
                SetMirroredPx(tex, w, 11, ty, GoldDark, rightSide);
            }

            // Top rod, finial & brass curtain rings
            int rodX = rightSide ? 2 : 0;
            int finialX = rightSide ? 0 : w - 3;
            PixelDraw.FillRect(tex, rodX, h - 4, w - 2, 2, rod);
            PixelDraw.FillRect(tex, rodX, h - 3, w - 2, 1, PixelDraw.Hex("#64507a"));
            PixelDraw.FillRect(tex, finialX, h - 5, 3, 4, GoldMid);
            PixelDraw.SetPx(tex, finialX + 1, h - 2, GoldHi);
            for (int x = 3; x <= 21; x += 5)
            {
                SetMirroredPx(tex, w, x, h - 5, GoldMid, rightSide);
                SetMirroredPx(tex, w, x, h - 4, GoldHi, rightSide);
            }

            tex.Apply();
            return tex;
        }

        private static void DrawFlutedColumn(Texture2D tex, int x0, int x1, int y0, int y1, bool isLeft)
        {
            for (int y = y0; y <= y1; y++)
            {
                bool joint = (y % 18 == 0);
                for (int x = x0; x <= x1; x++)
                {
                    int lx = isLeft ? (x - x0) : (x1 - x);
                    int f = lx % 4;
                    Color c = (lx == 0 || lx == (x1 - x0)) ? ColOutline
                        : (joint ? StDark : (f == 1 ? StDark : (f == 2 ? StHi : (f == 3 ? StWarm : StMid))));
                    tex.SetPixel(x, y, c);
                }
            }
            int[] bandY = { 46, 94 };
            for (int i = 0; i < bandY.Length; i++)
            {
                PixelDraw.FillRect(tex, x0 + 1, bandY[i], x1 - x0 - 1, 2, GoldDeep);
                PixelDraw.FillRect(tex, x0 + 2, bandY[i] + 1, x1 - x0 - 3, 1, GoldWarm);
                PixelDraw.SetPx(tex, isLeft ? x0 + 4 : x1 - 4, bandY[i] + 1, GoldHi);
            }
        }

        private static void DrawColumnPlinth(Texture2D tex, int x0, int x1, bool isLeft)
        {
            int w = x1 - x0 + 1;
            PixelDraw.FillRect(tex, x0, 0, w, 7, ColOutline);
            PixelDraw.FillRect(tex, x0 + 1, 1, w - 2, 5, StMid);
            PixelDraw.FillRect(tex, x0 + 1, 5, w - 2, 1, StHi);
            PixelDraw.FillRect(tex, x0 + 1, 1, w - 2, 1, StDark);

            int sx = isLeft ? x0 : x0 + 2;
            int sw = w - 2;
            PixelDraw.FillRect(tex, sx, 7, sw, 6, ColOutline);
            PixelDraw.FillRect(tex, sx + 1, 8, sw - 2, 4, StMid);
            PixelDraw.FillRect(tex, sx + 1, 11, sw - 2, 1, StHi);
            PixelDraw.FillRect(tex, sx + 1, 9, sw - 2, 1, GoldDeep);
            PixelDraw.SetPx(tex, sx + sw / 2, 9, GoldWarm);
        }

        private static void DrawColumnCapital(Texture2D tex, int x0, int x1, bool isLeft)
        {
            for (int dy = 0; dy < 12; dy++)
            {
                int y = 135 + dy;
                int extra = dy / 2;
                int rx0 = isLeft ? x0 : Mathf.Max(0, x1 - (13 + extra));
                int rx1 = isLeft ? Mathf.Min(tex.width - 1, x0 + 13 + extra) : x1;
                int span = rx1 - rx0 + 1;
                PixelDraw.FillRect(tex, rx0, y, span, 1, ColOutline);
                if (span > 2)
                {
                    Color fill = (dy == 1 || dy == 9) ? GoldWarm : (dy == 2 || dy == 8 ? GoldDeep : (dy % 2 == 0 ? StHi : StMid));
                    PixelDraw.FillRect(tex, rx0 + 1, y, span - 2, 1, fill);
                    if (dy == 9 && span > 6) PixelDraw.FillRect(tex, rx0 + 3, y, span - 6, 1, GoldHi);
                }
            }
        }

        private static void DrawCurvedArm(Texture2D tex, int x0, int y0, int x1, int y1)
        {
            float midX = (x0 + x1) * 0.5f;
            float midY = Mathf.Min(y0, y1) - 3.5f;
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                float u = 1f - t;
                int px = Mathf.RoundToInt(u * u * x0 + 2f * u * t * midX + t * t * x1);
                int py = Mathf.RoundToInt(u * u * y0 + 2f * u * t * midY + t * t * y1);
                PixelDraw.FillRect(tex, px - 1, py - 1, 3, 2, ColOutline);
                PixelDraw.SetPx(tex, px, py, i == 8 ? GoldDark : IronMid);
                PixelDraw.SetPx(tex, px, py + 1, IronHi);
            }
        }

        private static void DrawCandleAndFlame(Texture2D tex, int cx, int baseY, int candleH, int frame, bool crimsonDrip)
        {
            Color waxMid = PixelDraw.Hex("#f1e8d6");
            Color waxShade = PixelDraw.Hex("#c7baa3");
            Color waxDrip = crimsonDrip ? RubyMid : PixelDraw.Hex("#fffaf0");
            Color flameOut = PixelDraw.Hex("#f97316");
            Color flameMid = PixelDraw.Hex("#fbbf24");
            Color flameCore = PixelDraw.Hex("#fef9c3");

            PixelDraw.FillRect(tex, cx - 3, baseY - 1, 7, 2, ColOutline);
            PixelDraw.FillRect(tex, cx - 2, baseY, 5, 1, GoldMid);
            PixelDraw.SetPx(tex, cx, baseY, GoldHi);
            PixelDraw.FillRect(tex, cx - 1, baseY - 1, 3, 1, GoldDark);

            PixelDraw.FillRect(tex, cx - 1, baseY + 1, 3, candleH, waxMid);
            PixelDraw.FillRect(tex, cx + 1, baseY + 1, 1, candleH, waxShade);
            PixelDraw.SetPx(tex, cx - 1, baseY + candleH - 1, waxDrip);
            PixelDraw.SetPx(tex, cx - 1, baseY + candleH - 2, waxDrip);

            int topY = baseY + candleH + 1;
            PixelDraw.SetPx(tex, cx, topY, ColOutline);
            int[] sways = { 0, 1, 0, -1 };
            int[] extraH = { 0, 1, 2, 1 };
            int sway = sways[frame & 3];
            int eh = extraH[frame & 3];

            PixelDraw.FillRect(tex, cx - 1, topY + 1, 3, 3, flameOut);
            PixelDraw.FillRect(tex, cx + sway - 1, topY + 3, 2, 2 + eh, flameOut);
            PixelDraw.FillRect(tex, cx, topY + 2, 1, 2 + eh, flameMid);
            PixelDraw.SetPx(tex, cx + sway, topY + 4 + eh, flameMid);
            PixelDraw.SetPx(tex, cx, topY + 2, flameCore);
        }

        private static void DrawBookRow(Texture2D tex, int xStart, int xEnd, int yBase, int maxH, Color[] palette, int seed)
        {
            int x = xStart;
            int idx = seed;
            while (x < xEnd - 2)
            {
                int bw = Mathf.Min(3 + ((idx * 5) % 2), xEnd - x);
                if (bw < 2) break;
                int bh = maxH - ((idx * 3 + 1) % 3);
                Color baseCol = palette[idx % palette.Length];
                PixelDraw.FillRect(tex, x, yBase, bw, bh, baseCol);
                PixelDraw.FillRect(tex, x, yBase, 1, bh, PixelDraw.Tint(baseCol, Color.white, 0.22f));
                PixelDraw.FillRect(tex, x + bw - 1, yBase, 1, bh, PixelDraw.Shade(baseCol, 0.58f));
                if (bh >= 8)
                {
                    PixelDraw.FillRect(tex, x + 1, yBase + 2, bw - 2, 1, GoldMid);
                    PixelDraw.FillRect(tex, x + 1, yBase + bh - 3, bw - 2, 1, GoldMid);
                }
                x += bw + ((idx % 4 == 0) ? 1 : 0);
                idx++;
            }
        }

        private static void DrawBloodVial(Texture2D tex, int cx, int yBase)
        {
            PixelDraw.AddRadialGlow(tex, cx + 0.5f, yBase + 4f, 7.5f, new Color(0.95f, 0.14f, 0.34f, 0.38f), 1.8f);
            PixelDraw.FillEllipse(tex, cx + 0.5f, yBase + 3.5f, 3.8f, 3.6f, ColOutline);
            PixelDraw.FillEllipse(tex, cx + 0.5f, yBase + 3.5f, 2.9f, 2.8f, RubyDark);
            PixelDraw.FillEllipse(tex, cx + 0.5f, yBase + 3.8f, 2.2f, 2.0f, RubyBright);
            PixelDraw.SetPx(tex, cx - 1, yBase + 4, PixelDraw.Hex("#ff6b93"));
            PixelDraw.SetPx(tex, cx - 1, yBase + 5, Color.white);
            PixelDraw.FillRect(tex, cx - 1, yBase + 7, 3, 2, new Color(0.75f, 0.80f, 0.94f, 0.72f));
            PixelDraw.FillRect(tex, cx, yBase + 9, 1, 2, PixelDraw.Hex("#a16207"));
            PixelDraw.SetPx(tex, cx - 1, yBase + 9, ColOutline);
            PixelDraw.SetPx(tex, cx + 1, yBase + 9, ColOutline);
        }

        private static void DrawShelfSkull(Texture2D tex, int cx, int yBase)
        {
            Color boneDark = PixelDraw.Hex("#8f827c");
            Color boneMid = PixelDraw.Hex("#d6cdc0");
            Color boneHi = PixelDraw.Hex("#f5efe4");

            PixelDraw.FillEllipse(tex, cx + 0.5f, yBase + 6.5f, 4.8f, 4.3f, ColOutline);
            PixelDraw.FillEllipse(tex, cx + 0.5f, yBase + 6.5f, 3.9f, 3.5f, boneMid);
            PixelDraw.FillEllipse(tex, cx - 0.5f, yBase + 7.8f, 2.4f, 1.8f, boneHi);
            PixelDraw.FillRect(tex, cx - 3, yBase + 1, 7, 4, ColOutline);
            PixelDraw.FillRect(tex, cx - 2, yBase + 2, 5, 3, boneDark);
            PixelDraw.FillRect(tex, cx - 2, yBase + 2, 1, 2, boneMid);
            PixelDraw.FillRect(tex, cx, yBase + 2, 1, 2, boneMid);
            PixelDraw.FillRect(tex, cx + 2, yBase + 2, 1, 2, boneMid);
            PixelDraw.FillRect(tex, cx - 2, yBase + 5, 2, 2, ColOutline);
            PixelDraw.FillRect(tex, cx + 1, yBase + 5, 2, 2, ColOutline);
            PixelDraw.SetPx(tex, cx, yBase + 4, ColOutline);
        }

        private static void DrawGoldBoss(Texture2D tex, int x, int y)
        {
            PixelDraw.FillRect(tex, x, y, 4, 4, GoldDeep);
            PixelDraw.FillRect(tex, x + 1, y + 1, 2, 2, GoldMid);
            PixelDraw.SetPx(tex, x + 1, y + 2, GoldHi);
        }

        private static void SetMirroredPx(Texture2D tex, int w, int x, int y, Color c, bool mirror)
        {
            PixelDraw.SetPx(tex, mirror ? (w - 1 - x) : x, y, c);
        }
    }
}
