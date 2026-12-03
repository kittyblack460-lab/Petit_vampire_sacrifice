using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art props specific to the 3 map variants
    /// (Cloister rose arches &amp; angels, Urban alleys carriages/kiosks/double lamps,
    /// Ballroom candelabras/columns/banquet tables/tombstones/boulders).
    /// </summary>
    internal static class EnvMapVariantProps
    {
        public static bool IsAnimatedVariantProp(string kind)
        {
            return kind == "candelabra";
        }

        public static Sprite TryGetVariantPropSprite(string kind, int animFrame = 0)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            Sprite bespoke = EnvCloisterArt.TryGetPropSprite(kind, animFrame)
                ?? EnvAlleysArt.TryGetPropSprite(kind, animFrame)
                ?? EnvBallroomArt.TryGetPropSprite(kind, animFrame);
            if (bespoke != null) return bespoke;

            int frame = IsAnimatedVariantProp(kind) ? Mod(animFrame, 3) : 0;
            string key = $"env_vprop_{kind}_{frame}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sp;
            switch (kind)
            {
                case "rose_arch": sp = CreateRoseArch(); break;
                case "angel_statue": sp = CreateAngelStatue(); break;
                case "hanging_lantern": sp = CreateHangingLantern(); break;
                case "double_lamp": sp = CreateDoubleLamp(); break;
                case "vintage_carriage": sp = CreateVintageCarriage(); break;
                case "kiosk": sp = CreateKiosk(); break;
                case "steam_grate": sp = CreateSteamGrate(); break;
                case "street_cart": sp = CreateStreetCart(); break;
                case "candelabra": sp = CreateCandelabra(frame); break;
                case "broken_column": sp = CreateBrokenColumn(); break;
                case "banquet_table": sp = CreateBanquetTable(); break;
                case "tombstone": sp = CreateTombstone(); break;
                case "boulder": sp = CreateBoulder(); break;
                case "glow_mushroom": sp = CreateGlowMushroom(); break;
                case "ball_mask_decal": sp = CreateBallMaskDecal(); break;
                case "lily_pad": sp = CreateLilyPad(); break;
                case "fallen_mirror": sp = CreateFallenMirror(); break;
                default: return null;
            }

            SpriteCache[key] = sp;
            return sp;
        }

        private static Sprite CreateRoseArch()
        {
            Texture2D tex = PixelDraw.CreateBlank(44, 46);
            Color iron = PixelDraw.Hex("#1e1b2e");
            Color vine = PixelDraw.Hex("#164a32");
            Color vineLit = PixelDraw.Hex("#287851");
            Color rose = PixelDraw.Hex("#e11d48");
            Color roseLit = PixelDraw.Hex("#fb7185");

            DrawSoftOvalShadow(tex, 7f, 3f, 5f, 2f, 0.42f);
            DrawSoftOvalShadow(tex, 37f, 3f, 5f, 2f, 0.42f);
            // Left and right wrought-iron posts
            PixelDraw.FillRect(tex, 5, 3, 4, 26, iron);
            PixelDraw.FillRect(tex, 35, 3, 4, 26, iron);
            // Arch curve
            for (int a = 0; a <= 180; a += 6)
            {
                float rad = a * Mathf.Deg2Rad;
                int ax = Mathf.RoundToInt(22f + Mathf.Cos(rad) * 15f);
                int ay = Mathf.RoundToInt(28f + Mathf.Sin(rad) * 14f);
                PixelDraw.FillRect(tex, ax - 2, ay - 2, 4, 4, vine);
                if (a % 18 == 0) PixelDraw.FillRect(tex, ax - 1, ay - 1, 2, 2, rose);
                else if (a % 12 == 0) PixelDraw.SetPx(tex, ax, ay + 1, vineLit);
            }
            // Climber vines & blossoms on posts
            for (int y = 6; y < 28; y += 4)
            {
                PixelDraw.FillRect(tex, 4, y, 6, 3, vine);
                PixelDraw.FillRect(tex, 34, y, 6, 3, vine);
                if ((y / 4) % 2 == 0)
                {
                    PixelDraw.FillRect(tex, 5, y + 1, 2, 2, roseLit);
                    PixelDraw.FillRect(tex, 36, y + 1, 2, 2, rose);
                }
            }
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite CreateAngelStatue()
        {
            Texture2D tex = PixelDraw.CreateBlank(28, 42);
            Color sDark = PixelDraw.Hex("#47495c");
            Color sMid = PixelDraw.Hex("#7c8096");
            Color sLit = PixelDraw.Hex("#b8bdd4");
            DrawSoftOvalShadow(tex, 14f, 3.5f, 9f, 3f, 0.45f);
            // Plinth
            PixelDraw.FillRect(tex, 6, 3, 16, 8, sDark);
            PixelDraw.FillRect(tex, 7, 4, 14, 6, sMid);
            PixelDraw.FillRect(tex, 8, 10, 12, 2, sLit);
            // Sweeping wings
            FillTriangle(tex, 12, 28, 2, 34, 6, 14, sMid);
            FillTriangle(tex, 16, 28, 26, 34, 22, 14, sDark);
            FillTriangle(tex, 12, 29, 4, 33, 8, 19, sLit);
            // Robed figure + veiled head
            PixelDraw.FillRect(tex, 10, 12, 8, 17, sMid);
            PixelDraw.FillRect(tex, 11, 12, 4, 16, sLit);
            PixelDraw.FillEllipse(tex, 14, 32, 4f, 4.5f, sLit, false);
            PixelDraw.FillRect(tex, 12, 30, 4, 3, sDark);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.1f));
        }

        private static Sprite CreateHangingLantern()
        {
            Texture2D tex = PixelDraw.CreateBlank(22, 40);
            Color iron = PixelDraw.Hex("#201a30");
            Color ironLit = PixelDraw.Hex("#4a4263");
            Color glow = PixelDraw.Hex("#fcd34d");
            Color core = PixelDraw.Hex("#fffbeb");
            DrawSoftOvalShadow(tex, 9f, 3f, 5f, 2f, 0.4f);
            PixelDraw.FillRect(tex, 7, 3, 4, 29, iron);
            PixelDraw.FillRect(tex, 8, 3, 1, 29, ironLit);
            // Curved arm to right
            PixelDraw.FillRect(tex, 9, 32, 8, 2, iron);
            PixelDraw.FillRect(tex, 15, 29, 2, 3, iron);
            // Hanging lantern
            PixelDraw.FillRect(tex, 13, 21, 6, 8, iron);
            PixelDraw.FillRect(tex, 14, 22, 4, 6, glow);
            PixelDraw.FillRect(tex, 15, 23, 2, 4, core);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 16f, 25f, 8f, new Color(1f, 0.85f, 0.45f, 0.35f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.45f, 0.08f));
        }

        private static Sprite CreateDoubleLamp()
        {
            Texture2D tex = PixelDraw.CreateBlank(34, 48);
            Color iron = PixelDraw.Hex("#181524");
            Color ironLit = PixelDraw.Hex("#4b4966");
            Color warm = PixelDraw.Hex("#f59e0b");
            Color core = PixelDraw.Hex("#fef9c3");
            DrawSoftOvalShadow(tex, 17f, 3f, 7f, 2.5f, 0.45f);
            PixelDraw.FillRect(tex, 14, 3, 6, 6, iron);
            PixelDraw.FillRect(tex, 16, 9, 2, 26, iron);
            PixelDraw.FillRect(tex, 16, 9, 1, 26, ironLit);
            // Crossbar
            PixelDraw.FillRect(tex, 6, 33, 22, 2, iron);
            PixelDraw.FillRect(tex, 7, 34, 20, 1, ironLit);
            // Two globes
            foreach (int gx in new[] { 8, 26 })
            {
                PixelDraw.FillEllipse(tex, gx, 38, 4f, 4.5f, warm, false);
                PixelDraw.FillEllipse(tex, gx, 38, 2.4f, 2.8f, core, false);
                PixelDraw.FillRect(tex, gx - 3, 42, 6, 2, iron);
            }
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 8f, 38f, 8f, new Color(1f, 0.72f, 0.30f, 0.34f), 2f);
            PixelDraw.AddRadialGlow(tex, 26f, 38f, 8f, new Color(1f, 0.72f, 0.30f, 0.34f), 2f);
            return PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite CreateVintageCarriage()
        {
            Texture2D tex = PixelDraw.CreateBlank(52, 34);
            Color body = PixelDraw.Hex("#261224");
            Color bodyLit = PixelDraw.Hex("#472042");
            Color trim = PixelDraw.Hex("#d4a448");
            Color win = PixelDraw.Hex("#fde68a");
            Color wheel = PixelDraw.Hex("#140d18");
            DrawSoftOvalShadow(tex, 26f, 4f, 21f, 4f, 0.50f);
            // Cabin
            PixelDraw.FillRect(tex, 10, 10, 32, 16, body);
            PixelDraw.FillRect(tex, 12, 24, 28, 5, bodyLit);
            PixelDraw.FillRect(tex, 10, 23, 32, 1, trim);
            // Glowing cabin windows
            PixelDraw.FillRect(tex, 14, 15, 9, 7, win);
            PixelDraw.FillRect(tex, 29, 15, 9, 7, win);
            PixelDraw.FillRect(tex, 25, 11, 2, 12, trim);
            // Spoked wheels
            foreach (int wx in new[] { 15, 37 })
            {
                PixelDraw.FillEllipse(tex, wx, 8, 5.5f, 5.5f, wheel, false);
                PixelDraw.FillEllipse(tex, wx, 8, 3.2f, 3.2f, bodyLit, false);
                PixelDraw.SetPx(tex, wx, 8, trim);
            }
            // Front lantern
            PixelDraw.FillRect(tex, 42, 19, 3, 4, win);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.14f));
        }

        private static Sprite CreateKiosk()
        {
            Texture2D tex = PixelDraw.CreateBlank(36, 44);
            Color wood = PixelDraw.Hex("#3d1c2e");
            Color woodLit = PixelDraw.Hex("#5c2a44");
            Color roof = PixelDraw.Hex("#173b3a");
            Color gold = PixelDraw.Hex("#eab308");
            Color paper = PixelDraw.Hex("#fef3c7");
            DrawSoftOvalShadow(tex, 18f, 4f, 13f, 4f, 0.48f);
            PixelDraw.FillRect(tex, 8, 5, 20, 22, wood);
            PixelDraw.FillRect(tex, 10, 6, 16, 20, woodLit);
            // Posters / newspapers on kiosk face
            PixelDraw.FillRect(tex, 11, 11, 6, 8, paper);
            PixelDraw.FillRect(tex, 19, 12, 6, 7, PixelDraw.Hex("#fda4af"));
            // Domed Morris-column roof
            PixelDraw.FillEllipse(tex, 18, 29, 13f, 6f, roof, false);
            PixelDraw.FillRect(tex, 7, 26, 22, 3, gold);
            PixelDraw.FillRect(tex, 17, 35, 2, 6, gold);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        private static Sprite CreateSteamGrate()
        {
            Texture2D tex = PixelDraw.CreateBlank(24, 16);
            Color iron = PixelDraw.Hex("#1e2433");
            Color hole = PixelDraw.Hex("#080a10");
            Color mist = new Color(0.75f, 0.82f, 0.95f, 0.28f);
            PixelDraw.FillRect(tex, 2, 2, 20, 12, iron);
            for (int x = 4; x < 20; x += 3)
                PixelDraw.FillRect(tex, x, 4, 2, 8, hole);
            PixelDraw.FillEllipse(tex, 12, 9, 8f, 4.5f, mist, true);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateStreetCart()
        {
            Texture2D tex = PixelDraw.CreateBlank(38, 28);
            Color wood = PixelDraw.Hex("#4a2920");
            Color awningA = PixelDraw.Hex("#9f1239");
            Color awningB = PixelDraw.Hex("#f5e6d3");
            Color goods = PixelDraw.Hex("#fb7185");
            DrawSoftOvalShadow(tex, 19f, 4f, 14f, 3.5f, 0.45f);
            PixelDraw.FillRect(tex, 7, 7, 24, 9, wood);
            PixelDraw.FillRect(tex, 9, 15, 20, 4, goods);
            // Striped awning
            for (int x = 5; x < 33; x += 4)
                PixelDraw.FillRect(tex, x, 20, 4, 5, ((x / 4) % 2 == 0) ? awningA : awningB);
            PixelDraw.FillEllipse(tex, 12, 6, 4f, 4f, OutlineDark, false);
            PixelDraw.FillEllipse(tex, 26, 6, 4f, 4f, OutlineDark, false);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.14f));
        }

        private static Sprite CreateCandelabra(int frame)
        {
            Texture2D tex = PixelDraw.CreateBlank(26, 42);
            Color goldDark = PixelDraw.Hex("#8a611c");
            Color gold = PixelDraw.Hex("#e0b248");
            Color goldLit = PixelDraw.Hex("#fef08a");
            Color wax = PixelDraw.Hex("#f8fafc");
            Color flame = frame == 1 ? PixelDraw.Hex("#fb923c") : PixelDraw.Hex("#fde047");
            DrawSoftOvalShadow(tex, 13f, 3f, 7f, 2.5f, 0.42f);
            PixelDraw.FillRect(tex, 8, 3, 10, 3, goldDark);
            PixelDraw.FillRect(tex, 12, 6, 2, 23, gold);
            // Three candle arms
            PixelDraw.FillRect(tex, 5, 26, 16, 2, gold);
            int[] cx = { 6, 13, 20 };
            int[] cy = { 28, 30, 28 };
            for (int i = 0; i < 3; i++)
            {
                PixelDraw.FillRect(tex, cx[i] - 1, cy[i], 2, 5, wax);
                int sway = ((frame + i) % 3) - 1;
                PixelDraw.FillRect(tex, cx[i] - 1 + sway, cy[i] + 5, 2, 3, flame);
                PixelDraw.SetPx(tex, cx[i] + sway, cy[i] + 6, goldLit);
            }
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 13f, 34f, 10f, new Color(1f, 0.78f, 0.30f, 0.35f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite CreateBrokenColumn()
        {
            Texture2D tex = PixelDraw.CreateBlank(26, 36);
            Color mDark = PixelDraw.Hex("#524b5c");
            Color mMid = PixelDraw.Hex("#887f96");
            Color mLit = PixelDraw.Hex("#c4bcd1");
            DrawSoftOvalShadow(tex, 13f, 4f, 9f, 3.2f, 0.48f);
            PixelDraw.FillRect(tex, 5, 4, 16, 5, mDark);
            PixelDraw.FillRect(tex, 7, 9, 12, 20, mMid);
            // Fluting lines
            PixelDraw.FillRect(tex, 9, 9, 2, 18, mLit);
            PixelDraw.FillRect(tex, 14, 9, 2, 16, mDark);
            // Jagged broken top
            FillTriangle(tex, 7, 29, 13, 34, 19, 26, mLit);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        private static Sprite CreateBanquetTable()
        {
            Texture2D tex = PixelDraw.CreateBlank(46, 26);
            Color wood = PixelDraw.Hex("#3b1f1a");
            Color cloth = PixelDraw.Hex("#881337");
            Color clothLit = PixelDraw.Hex("#be123c");
            Color gold = PixelDraw.Hex("#eab308");
            DrawSoftOvalShadow(tex, 23f, 4f, 20f, 4f, 0.45f);
            PixelDraw.FillRect(tex, 4, 5, 38, 14, cloth);
            PixelDraw.FillRect(tex, 5, 13, 36, 6, clothLit);
            PixelDraw.FillRect(tex, 4, 11, 38, 2, gold);
            // Fallen goblets & wood corner
            PixelDraw.FillRect(tex, 6, 5, 4, 5, wood);
            PixelDraw.FillRect(tex, 36, 5, 4, 5, wood);
            PixelDraw.FillRect(tex, 14, 16, 3, 4, gold);
            PixelDraw.FillRect(tex, 28, 15, 4, 3, gold);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.18f));
        }

        private static Sprite CreateTombstone()
        {
            Texture2D tex = PixelDraw.CreateBlank(22, 28);
            Color sDark = PixelDraw.Hex("#313542");
            Color sMid = PixelDraw.Hex("#555b6e");
            Color sLit = PixelDraw.Hex("#828aa1");
            Color moss = PixelDraw.Hex("#26523d");
            DrawSoftOvalShadow(tex, 11f, 3.5f, 7.5f, 2.5f, 0.45f);
            PixelDraw.FillRect(tex, 5, 4, 12, 16, sMid);
            PixelDraw.FillEllipse(tex, 11, 20, 6f, 4.5f, sLit, false);
            PixelDraw.FillRect(tex, 12, 4, 5, 15, sDark);
            // Carved cross
            PixelDraw.FillRect(tex, 10, 11, 2, 7, sDark);
            PixelDraw.FillRect(tex, 8, 15, 6, 2, sDark);
            // Moss patches
            PixelDraw.FillRect(tex, 5, 4, 5, 3, moss);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.14f));
        }

        private static Sprite CreateBoulder()
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 24);
            Color rDark = PixelDraw.Hex("#242936");
            Color rMid = PixelDraw.Hex("#3d4559");
            Color rLit = PixelDraw.Hex("#636e8a");
            Color moss = PixelDraw.Hex("#1f4d3b");
            DrawSoftOvalShadow(tex, 16f, 4f, 13f, 3.5f, 0.48f);
            FillDitherEllipse(tex, 16f, 11f, 12f, 8.5f, rMid, rDark, rLit, 911);
            PixelDraw.FillEllipse(tex, 12f, 16f, 5f, 2.5f, moss, false);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.18f));
        }

        private static Sprite CreateGlowMushroom()
        {
            Texture2D tex = PixelDraw.CreateBlank(18, 16);
            Color stem = PixelDraw.Hex("#cbd5e1");
            Color cap = PixelDraw.Hex("#38bdf8");
            Color spot = PixelDraw.Hex("#e0f2fe");
            PixelDraw.FillRect(tex, 5, 2, 2, 5, stem);
            PixelDraw.FillEllipse(tex, 6, 8, 4f, 2.5f, cap, false);
            PixelDraw.SetPx(tex, 5, 9, spot);
            PixelDraw.FillRect(tex, 11, 2, 2, 4, stem);
            PixelDraw.FillEllipse(tex, 12, 7, 3f, 2f, cap, false);
            PixelDraw.AddRadialGlow(tex, 9f, 8f, 7f, new Color(0.25f, 0.80f, 1f, 0.30f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.18f));
        }

        private static Sprite CreateBallMaskDecal()
        {
            Texture2D tex = PixelDraw.CreateBlank(20, 14);
            Color gold = PixelDraw.Hex("#eab308");
            Color crim = PixelDraw.Hex("#be123c");
            PixelDraw.FillEllipse(tex, 10, 7, 6f, 3.2f, gold, false);
            PixelDraw.FillRect(tex, 6, 7, 2, 2, OutlineDark);
            PixelDraw.FillRect(tex, 12, 7, 2, 2, OutlineDark);
            PixelDraw.FillRect(tex, 15, 8, 3, 2, crim);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateLilyPad()
        {
            Texture2D tex = PixelDraw.CreateBlank(18, 14);
            Color pad = PixelDraw.Hex("#1f6147");
            Color lit = PixelDraw.Hex("#348c68");
            Color flower = PixelDraw.Hex("#fda4af");
            PixelDraw.FillEllipse(tex, 9, 7, 6f, 4f, pad, false);
            PixelDraw.FillEllipse(tex, 8, 8, 4f, 2.5f, lit, false);
            PixelDraw.FillRect(tex, 9, 7, 3, 3, flower);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateFallenMirror()
        {
            Texture2D tex = PixelDraw.CreateBlank(28, 18);
            Color frame = PixelDraw.Hex("#ca8a04");
            Color glass = PixelDraw.Hex("#94a3b8");
            Color glint = PixelDraw.Hex("#e2e8f0");
            PixelDraw.FillEllipse(tex, 14, 9, 11f, 6f, frame, false);
            PixelDraw.FillEllipse(tex, 14, 9, 8.5f, 4.2f, glass, false);
            PixelDraw.DrawLine(tex, 9, 6, 18, 12, OutlineDark);
            PixelDraw.DrawLine(tex, 11, 11, 16, 7, glint);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }
    }
}
