#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Exports 4 crisp pixel-art PNG previews of the redesigned 3-tab visual Castle Wardrobe:
/// 1) 01_armario_trajes.png       - Castle room + visual Outfits grid
/// 2) 02_armario_accesorios.png   - Castle room + visual Accessories grid (necklace, glasses, gothic hats)
/// 3) 03_armario_peinado.png      - Castle room + visual Hairstyles grid + circular Hair Color swatches
/// 4) 04_accesorios_en_vampiro.png - Close-up showcase of every accessory worn on the vampire
/// </summary>
public static class WardrobePreviewExporter
{
    private static readonly Color BgDark = new Color(0.055f, 0.025f, 0.085f, 1f);
    private static readonly Color PanelBg = new Color(0.075f, 0.036f, 0.112f, 1f);
    private static readonly Color TileBg = new Color(0.118f, 0.064f, 0.168f, 1f);
    private static readonly Color TileActiveBg = new Color(0.255f, 0.082f, 0.158f, 1f);
    private static readonly Color TileLockedBg = new Color(0.064f, 0.042f, 0.092f, 1f);
    private static readonly Color Gold = new Color(0.96f, 0.78f, 0.32f, 1f);
    private static readonly Color Crimson = new Color(0.88f, 0.11f, 0.28f, 1f);
    private static readonly Color TextLight = new Color(0.96f, 0.92f, 0.95f, 1f);
    private static readonly Color TextMuted = new Color(0.72f, 0.64f, 0.76f, 1f);
    private static readonly Color LockRose = new Color(0.98f, 0.44f, 0.52f, 1f);

    public static void Export(string outDir)
    {
        Directory.CreateDirectory(outDir);
        ExportWardrobeScreen(Path.Combine(outDir, "01_armario_trajes.png"), 0,
            new VampireAppearance("crimson_noble", "long_goth", "moon_silver", false, "bat_necklace"));
        ExportWardrobeScreen(Path.Combine(outDir, "02_armario_accesorios.png"), 1,
            new VampireAppearance("classic", "messy", "midnight", false, "top_hat"));
        ExportWardrobeScreen(Path.Combine(outDir, "03_armario_peinado.png"), 2,
            new VampireAppearance("amethyst_goth", "long_goth", "crimson", false, "gothic_glasses"));
        ExportAccessoriesShowcase(Path.Combine(outDir, "04_accesorios_en_vampiro.png"));
        ExportGamePlusOutfitsShowcase(Path.Combine(outDir, "05_trajes_game_plus.png"));
        Debug.Log("[WardrobePreviewExporter] Exported 5 visual preview PNGs to " + outDir);
    }

    private static void ExportGamePlusOutfitsShowcase(string path)
    {
        const int W = 960;
        const int H = 420;
        Texture2D dst = NewCanvas(W, H, BgDark);
        DrawRectOutline(dst, 4, 4, W - 8, H - 8, Gold, 2);

        FillRect(dst, 8, H - 42, W - 16, 34, new Color(0.16f, 0.05f, 0.14f, 1f));
        DrawTextCentered(dst, W / 2, H - 32, "3 TRAJES ESPECIALES DE MAPAS EXTRA (GAME+)", Gold, 2);

        int cellW = (W - 36) / 3;
        for (int j = 0; j < 3; j++)
        {
            WardrobeOutfitDef o = WardrobeCatalog.Outfits[5 + j];
            int cx = 18 + j * cellW;
            int cy = 20;
            int ch = H - 78;
            FillRect(dst, cx + 6, cy, cellW - 12, ch, new Color(0.14f, 0.07f, 0.16f, 1f));
            DrawRectOutline(dst, cx + 6, cy, cellW - 12, ch, Gold, 2);

            // Hanger icon at top
            Texture2D hangerIcon = InvokeIcon("GetOutfitThumbnail", o.Id);
            BlitTex(dst, hangerIcon, cx + (cellW - 76) / 2, cy + ch - 86, 76, 76, false);

            // Front + Side + Back on vampire
            bool isGold = o.Id == "golden_gothic";
            VampireAppearance app = new VampireAppearance(o.Id, "classic", "midnight", false, "none");
            Sprite front = PixelSpriteFactory.GetVampireSprite(true, true, true, true, false, false, 0, 0, true, false, true, isGold, app);
            Sprite side = PixelSpriteFactory.GetVampireSprite(true, true, true, true, false, false, 3, 0, true, false, true, isGold, app);
            Sprite back = PixelSpriteFactory.GetVampireSprite(true, true, true, true, false, false, 1, 0, true, false, true, isGold, app);
            BlitSprite(dst, front, cx + cellW / 2 - 74, cy + 62, 3.0f);
            BlitSprite(dst, side, cx + cellW / 2 + 2, cy + 62, 2.9f);
            BlitSprite(dst, back, cx + cellW / 2 + 78, cy + 62, 3.0f);

            DrawTextCentered(dst, cx + cellW / 2, cy + 34, o.NameEs.ToUpperInvariant(), Gold, 1);
            DrawTextCentered(dst, cx + cellW / 2, cy + 16, GetShortOutfitLock(o), TextLight, 1);
        }

        SavePng(dst, path);
    }

    private static void ExportWardrobeScreen(string path, int activeTab, VampireAppearance demoApp)
    {
        const int W = 960;
        const int H = 560;
        Texture2D dst = NewCanvas(W, H, BgDark);
        DrawRectOutline(dst, 4, 4, W - 8, H - 8, Gold, 2);

        // Left Stage: Castle brick room + bats + pedestal + vampire
        DrawCastleStage(dst, 16, 16, 412, 528, demoApp);

        // Right Panel: 3 visual tabs
        int px = 442, py = 16, pw = 502, ph = 528;
        FillRect(dst, px, py, pw, ph, PanelBg);
        DrawRectOutline(dst, px, py, pw, ph, new Color(0.86f, 0.66f, 0.36f, 0.55f), 2);

        // 3 Section Tabs: TRAJES | ACCESORIOS | PEINADO
        int tabY = py + ph - 48;
        int tabW = (pw - 48) / 3;
        string[] tabs = { "TRAJES", "ACCESORIOS", "PEINADO" };
        for (int i = 0; i < 3; i++)
        {
            int tx = px + 16 + i * (tabW + 8);
            DrawButtonBox(dst, tx, tabY, tabW, 32, tabs[i], i == activeTab ? Crimson : TileBg, i == activeTab ? TextLight : TextMuted);
            if (i == activeTab) DrawRectOutline(dst, tx, tabY, tabW, 32, Gold, 1);
        }

        // Visual 3-column item grid
        int gridTop = tabY - 12;
        int tileGap = 10;
        int tileW = (pw - 32 - tileGap * 2) / 3;
        int tileH = activeTab == 2 ? 136 : 128;

        if (activeTab == 0)
        {
            for (int i = 0; i < WardrobeCatalog.Outfits.Length; i++)
            {
                WardrobeOutfitDef o = WardrobeCatalog.Outfits[i];
                int col = i % 3;
                int row = i / 3;
                int tx = px + 16 + col * (tileW + tileGap);
                int ty = gridTop - (row + 1) * tileH - row * tileGap;
                bool unlocked = !o.IsLegendary && o.RequiredLifetimeBlood <= 20000;
                bool equipped = o.Id == demoApp.OutfitId;
                Texture2D icon = InvokeIcon("GetOutfitThumbnail", o.Id);
                string lockTxt = unlocked ? "" : GetShortOutfitLock(o);
                DrawVisualTile(dst, tx, ty, tileW, tileH, icon, o.NameEs.ToUpperInvariant(), unlocked, equipped, o.IsLegendary, lockTxt);
            }
        }
        else if (activeTab == 1)
        {
            for (int i = 0; i < WardrobeCatalog.Accessories.Length; i++)
            {
                WardrobeAccessoryDef a = WardrobeCatalog.Accessories[i];
                int col = i % 3;
                int row = i / 3;
                int tx = px + 16 + col * (tileW + tileGap);
                int ty = gridTop - (row + 1) * tileH - row * tileGap;
                bool unlocked = a.UnlockKind == WardrobeUnlockKind.LifetimeBlood && a.RequiredLifetimeBlood <= 25000;
                bool equipped = a.Id == demoApp.AccessoryId;
                bool isRoyal = a.UnlockKind == WardrobeUnlockKind.VampireKingStory;
                Texture2D icon = InvokeIcon("GetAccessoryThumbnail", a.Id);
                string lockTxt = unlocked ? "" : (isRoyal ? "REY VAMPIRO" : GameCatalog.FormatNumber(a.RequiredLifetimeBlood) + " SANGRE");
                DrawVisualTile(dst, tx, ty, tileW, tileH, icon, a.NameEs.ToUpperInvariant(), unlocked, equipped, isRoyal, lockTxt);
            }
        }
        else
        {
            for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
            {
                WardrobeHairStyleDef hs = WardrobeCatalog.HairStyles[i];
                int col = i % 3;
                int row = i / 3;
                int tx = px + 16 + col * (tileW + tileGap);
                int ty = gridTop - (row + 1) * tileH - row * tileGap;
                bool unlocked = hs.RequiredLifetimeBlood <= 20000;
                bool equipped = hs.Id == demoApp.HairStyleId;
                Texture2D icon = InvokeIcon("GetHairStyleThumbnail", hs.Id, demoApp.HairColorId);
                string lockTxt = unlocked ? "" : GameCatalog.FormatNumber(hs.RequiredLifetimeBlood) + " SANGRE";
                DrawVisualTile(dst, tx, ty, tileW, tileH, icon, hs.NameEs.ToUpperInvariant(), unlocked, equipped, false, lockTxt);
            }

            // Hair Color Circular Swatches tray right underneath Hairstyles!
            int trayX = px + 16;
            int trayY = py + 58;
            int trayW = pw - 32;
            int trayH = 88;
            FillRect(dst, trayX, trayY, trayW, trayH, new Color(0.05f, 0.02f, 0.08f, 1f));
            DrawRectOutline(dst, trayX, trayY, trayW, trayH, new Color(0.86f, 0.66f, 0.36f, 0.45f), 1);
            DrawText(dst, trayX + 12, trayY + trayH - 18, "COLOR DE CABELLO", Gold, 1);
            WardrobeHairColorDef curCol = WardrobeCatalog.FindHairColor(demoApp.HairColorId);
            DrawText(dst, trayX + trayW - 12 - curCol.NameEs.Length * 6, trayY + trayH - 18, curCol.NameEs.ToUpperInvariant(), TextLight, 1);

            int cnt = WardrobeCatalog.HairColors.Length;
            int cSize = 42;
            int cGap = (trayW - 24 - cnt * cSize) / Mathf.Max(1, cnt - 1);
            int startX = trayX + 12;
            int cy = trayY + 14;
            for (int i = 0; i < cnt; i++)
            {
                WardrobeHairColorDef hc = WardrobeCatalog.HairColors[i];
                bool sel = hc.Id == demoApp.HairColorId;
                bool lkd = hc.RequiredLifetimeBlood > 20000;
                Texture2D circle = InvokeIcon("GetColorCircleTexture", hc.Id, sel, lkd);
                BlitTex(dst, circle, startX + i * (cSize + cGap), cy, cSize, cSize, false);
            }
        }

        // Bottom actions
        int bw = (pw - 44) / 2;
        DrawButtonBox(dst, px + 16, py + 12, bw, 32, "VOLVER A PAUSA", TileBg, TextLight);
        DrawButtonBox(dst, px + 28 + bw, py + 12, bw, 32, "SEGUIR JUGANDO", Crimson, TextLight);

        SavePng(dst, path);
    }

    private static void ExportAccessoriesShowcase(string path)
    {
        const int W = 960;
        const int H = 400;
        Texture2D dst = NewCanvas(W, H, BgDark);
        DrawRectOutline(dst, 4, 4, W - 8, H - 8, Gold, 2);

        FillRect(dst, 8, H - 42, W - 16, 34, new Color(0.16f, 0.05f, 0.14f, 1f));
        DrawTextCentered(dst, W / 2, H - 32, "ACCESORIOS PUESTOS EN TU VAMPIRO (FRENTE + PERFIL)", Gold, 2);

        int count = WardrobeCatalog.Accessories.Length - 1; // skip "none"
        int cellW = (W - 40) / count;
        for (int i = 0; i < count; i++)
        {
            WardrobeAccessoryDef a = WardrobeCatalog.Accessories[i + 1];
            int cx = 20 + i * cellW;
            int cy = 22;
            int ch = H - 82;
            FillRect(dst, cx + 4, cy, cellW - 8, ch, TileBg);
            DrawRectOutline(dst, cx + 4, cy, cellW - 8, ch, a.UnlockKind == WardrobeUnlockKind.VampireKingStory ? Gold : new Color(0.55f, 0.35f, 0.65f, 0.7f), 1);

            // Standalone accessory icon at top
            Texture2D icon = InvokeIcon("GetAccessoryThumbnail", a.Id);
            BlitTex(dst, icon, cx + (cellW - 56) / 2, cy + ch - 68, 56, 56, false);

            // Vampire wearing the accessory (front + side)
            VampireAppearance app = new VampireAppearance("classic", "classic", "midnight", a.Id == "royal_crown", a.Id);
            Sprite front = PixelSpriteFactory.GetVampireSprite(true, true, true, false, false, false, 0, 0, true, a.Id == "royal_crown", false, false, app);
            Sprite side = PixelSpriteFactory.GetVampireSprite(true, true, true, false, false, false, 3, 0, true, a.Id == "royal_crown", false, false, app);
            BlitSprite(dst, front, cx + cellW / 2 - 28, cy + 62, 2.9f);
            BlitSprite(dst, side, cx + cellW / 2 + 32, cy + 62, 2.7f);

            string req = a.UnlockKind == WardrobeUnlockKind.VampireKingStory
                ? "REY VAMPIRO"
                : (a.RequiredLifetimeBlood <= 0 ? "INICIO" : GameCatalog.FormatNumber(a.RequiredLifetimeBlood) + " SANGRE");
            DrawTextCentered(dst, cx + cellW / 2, cy + 32, a.NameEs.ToUpperInvariant(), TextLight, 1);
            DrawTextCentered(dst, cx + cellW / 2, cy + 14, req, Gold, 1);
        }

        SavePng(dst, path);
    }

    private static void DrawCastleStage(Texture2D dst, int sx, int sy, int sw, int sh, VampireAppearance demoApp)
    {
        Texture2D brickTex = InvokeBackdropTex("GetBrickWallTile");
        Texture2D floorTex = InvokeBackdropTex("GetFloorTile");
        Texture2D winTex = InvokeBackdropTex("GetGothicArchWindow");
        Texture2D pedTex = InvokeBackdropTex("GetCastlePedestal");
        Texture2D banTex = InvokeBackdropTex("GetGothicBanner");
        Texture2D torchTex = InvokeBackdropTex("GetWallTorch", 1);
        Texture2D bat0 = InvokeBackdropTex("GetCastleBat", 0);
        Texture2D bat1 = InvokeBackdropTex("GetCastleBat", 1);

        TileTex(dst, brickTex, sx, sy + 132, sw, sh - 132, 2);
        TileTex(dst, floorTex, sx, sy, sw, 132, 2);
        FillRect(dst, sx, sy + 130, sw, 4, new Color(0.04f, 0.02f, 0.06f, 0.9f));

        int winW = 136, winH = 208;
        int winX = sx + (sw - winW) / 2;
        int winY = sy + sh - 44 - winH;
        BlitTex(dst, winTex, winX, winY, winW, winH, false);

        BlendRect(dst, winX + 18, sy + 115, winW - 36, winY + winH - (sy + 145), new Color(0.84f, 0.78f, 1f, 0.09f));
        BlendRect(dst, winX + 38, sy + 108, winW - 76, winY + winH - (sy + 135), new Color(0.95f, 0.88f, 1f, 0.07f));

        BlitTex(dst, banTex, sx + 16, sy + sh - 52 - 116, 46, 112, false);
        BlitTex(dst, banTex, sx + sw - 16 - 46, sy + sh - 52 - 116, 46, 112, false);

        int lx = sx + 70, rx = sx + sw - 70 - 44, ty = sy + 274;
        DrawSoftGlow(dst, lx + 22, ty + 52, 54, new Color(1f, 0.58f, 0.14f, 0.18f));
        DrawSoftGlow(dst, rx + 22, ty + 52, 54, new Color(1f, 0.58f, 0.14f, 0.18f));
        BlitTex(dst, torchTex, lx, ty, 44, 80, false);
        BlitTex(dst, torchTex, rx, ty, 44, 80, false);

        int[,] bats =
        {
            { sx + 64,  sy + sh - 78, 34, 0, 0 },
            { sx + 140, sy + sh - 122, 28, 1, 1 },
            { sx + 276, sy + sh - 86, 36, 0, 1 },
            { sx + 344, sy + sh - 144, 28, 1, 0 },
            { sx + 202, sy + sh - 66, 26, 1, 0 }
        };
        for (int i = 0; i < bats.GetLength(0); i++)
        {
            Texture2D bt = bats[i, 3] == 0 ? bat0 : bat1;
            int batW = bats[i, 2];
            int batH = Mathf.RoundToInt(batW * ((float)bt.height / bt.width));
            BlitTex(dst, bt, bats[i, 0], bats[i, 1], batW, batH, bats[i, 4] == 1);
        }

        int pedW = 240, pedH = 90;
        int pedX = sx + (sw - pedW) / 2;
        int pedY = sy + 88;
        BlitTex(dst, pedTex, pedX, pedY, pedW, pedH, false);

        bool isGold = demoApp.OutfitId == "golden_gothic";
        Sprite vampSp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, false, false, 0, 0, true, demoApp.ShowCrown, true, isGold, demoApp);
        BlitSprite(dst, vampSp, sx + sw / 2, pedY + 70, 4.5f);

        BlendRect(dst, sx + 10, sy + sh - 34, sw - 20, 26, new Color(0.05f, 0.02f, 0.08f, 0.80f));
        DrawTextCentered(dst, sx + sw / 2, sy + sh - 26, "ARMARIO DEL CASTILLO", Gold, 2);

        DrawButtonBox(dst, sx + 106, sy + 48, 34, 26, "<", TileBg, Gold);
        DrawButtonBox(dst, sx + 146, sy + 48, 120, 26, "FRENTE", TileBg, TextLight);
        DrawButtonBox(dst, sx + 272, sy + 48, 34, 26, ">", TileBg, Gold);

        FillRect(dst, sx + 12, sy + 10, sw - 24, 28, new Color(0.05f, 0.02f, 0.08f, 0.88f));
        DrawTextCentered(dst, sx + sw / 2, sy + 20, "SANGRE TOTAL: 25.0K   |   COLECCION: 17/28", TextMuted, 1);
        DrawRectOutline(dst, sx, sy, sw, sh, new Color(0.86f, 0.66f, 0.36f, 0.65f), 2);
    }

    private static void DrawVisualTile(
        Texture2D dst, int x, int y, int w, int h,
        Texture2D icon, string title, bool unlocked, bool equipped, bool isLegendary, string lockTxt)
    {
        Color bg = equipped ? TileActiveBg : (unlocked ? TileBg : TileLockedBg);
        Color bd = equipped ? Gold : (isLegendary ? new Color(0.95f, 0.72f, 0.25f, unlocked ? 0.85f : 0.48f) : new Color(0.55f, 0.38f, 0.65f, 0.45f));
        FillRect(dst, x, y, w, h, bg);
        DrawRectOutline(dst, x, y, w, h, bd, equipped ? 2 : 1);

        int iconSz = Mathf.Min(w - 22, h - 42, 78);
        int ix = x + (w - iconSz) / 2;
        int iy = y + (unlocked ? 28 : 34) + (h - 42 - iconSz) / 2;
        if (icon != null)
            BlitTexAlpha(dst, icon, ix, iy, iconSz, iconSz, unlocked ? 1f : 0.48f);

        if (equipped)
        {
            FillRect(dst, x + w - 26, y + h - 20, 22, 16, Gold);
            DrawTextCentered(dst, x + w - 15, y + h - 16, "OK", BgDark, 1);
        }
        else if (isLegendary)
        {
            FillRect(dst, x + 5, y + h - 18, 42, 14, unlocked ? Gold : new Color(0.60f, 0.42f, 0.14f, 1f));
            DrawTextCentered(dst, x + 26, y + h - 15, "GAME+", BgDark, 1);
        }

        if (unlocked)
        {
            DrawTextCentered(dst, x + w / 2, y + 10, title, equipped ? Gold : TextLight, 1);
        }
        else
        {
            DrawTextCentered(dst, x + w / 2, y + 20, title, TextMuted, 1);
            DrawTextCentered(dst, x + w / 2, y + 7, lockTxt, isLegendary ? Gold : LockRose, 1);
        }
    }

    private static string GetShortOutfitLock(WardrobeOutfitDef o)
    {
        switch (o.UnlockKind)
        {
            case WardrobeUnlockKind.ExtraMapCloister: return "CLAUSTRO (GAME+)";
            case WardrobeUnlockKind.ExtraMapAlleys: return "CALLEJUELAS (GAME+)";
            case WardrobeUnlockKind.ExtraMapBallroom: return "EL BAILE (GAME+)";
            default: return GameCatalog.FormatNumber(o.RequiredLifetimeBlood) + " SANGRE";
        }
    }

    private static Texture2D InvokeBackdropTex(string method, params object[] args)
    {
        Type t = typeof(WardrobeCatalog).Assembly.GetType("CrimsonCampus.WardrobeCastleBackdrop");
        if (t == null) return null;
        MethodInfo m = t.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        return m != null ? (Texture2D)m.Invoke(null, args) : null;
    }

    private static Texture2D InvokeIcon(string method, params object[] args)
    {
        Type t = typeof(WardrobeCatalog).Assembly.GetType("CrimsonCampus.WardrobeItemIconService");
        if (t == null) return null;
        MethodInfo m = t.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        return m != null ? (Texture2D)m.Invoke(null, args) : null;
    }

    private static Texture2D NewCanvas(int w, int h, Color bg)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color[] px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        tex.SetPixels(px);
        return tex;
    }

    private static void SavePng(Texture2D tex, string path)
    {
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void FillRect(Texture2D dst, int x0, int y0, int w, int h, Color c)
    {
        int xMin = Mathf.Max(0, x0), yMin = Mathf.Max(0, y0);
        int xMax = Mathf.Min(dst.width, x0 + w), yMax = Mathf.Min(dst.height, y0 + h);
        for (int y = yMin; y < yMax; y++)
            for (int x = xMin; x < xMax; x++)
                dst.SetPixel(x, y, c);
    }

    private static void BlendRect(Texture2D dst, int x0, int y0, int w, int h, Color c)
    {
        int xMin = Mathf.Max(0, x0), yMin = Mathf.Max(0, y0);
        int xMax = Mathf.Min(dst.width, x0 + w), yMax = Mathf.Min(dst.height, y0 + h);
        for (int y = yMin; y < yMax; y++)
            for (int x = xMin; x < xMax; x++)
                BlendPx(dst, x, y, c);
    }

    private static void DrawRectOutline(Texture2D dst, int x, int y, int w, int h, Color c, int t)
    {
        FillRect(dst, x, y, w, t, c);
        FillRect(dst, x, y + h - t, w, t, c);
        FillRect(dst, x, y, t, h, c);
        FillRect(dst, x + w - t, y, t, h, c);
    }

    private static void DrawSoftGlow(Texture2D dst, int cx, int cy, int rad, Color c)
    {
        for (int dy = -rad; dy <= rad; dy++)
        {
            int y = cy + dy;
            if (y < 0 || y >= dst.height) continue;
            for (int dx = -rad; dx <= rad; dx++)
            {
                int x = cx + dx;
                if (x < 0 || x >= dst.width) continue;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / rad;
                if (d >= 1f) continue;
                float a = c.a * (1f - d) * (1f - d);
                BlendPx(dst, x, y, new Color(c.r, c.g, c.b, a));
            }
        }
    }

    private static void TileTex(Texture2D dst, Texture2D src, int x0, int y0, int w, int h, int scale)
    {
        if (src == null) return;
        for (int y = 0; y < h; y++)
        {
            int sy = (y / scale) % src.height;
            for (int x = 0; x < w; x++)
            {
                int sx = (x / scale) % src.width;
                dst.SetPixel(x0 + x, y0 + y, src.GetPixel(sx, sy));
            }
        }
    }

    private static void BlitTex(Texture2D dst, Texture2D src, int x0, int y0, int dw, int dh, bool flipX)
    {
        BlitTexAlpha(dst, src, x0, y0, dw, dh, 1f, flipX);
    }

    private static void BlitTexAlpha(Texture2D dst, Texture2D src, int x0, int y0, int dw, int dh, float alphaMul, bool flipX = false)
    {
        if (src == null) return;
        for (int y = 0; y < dh; y++)
        {
            int dy = y0 + y;
            if (dy < 0 || dy >= dst.height) continue;
            int sy = Mathf.Clamp((int)((y + 0.5f) / dh * src.height), 0, src.height - 1);
            for (int x = 0; x < dw; x++)
            {
                int dx = x0 + x;
                if (dx < 0 || dx >= dst.width) continue;
                float u = (x + 0.5f) / dw;
                if (flipX) u = 1f - u;
                int sx = Mathf.Clamp((int)(u * src.width), 0, src.width - 1);
                Color c = src.GetPixel(sx, sy);
                c.a *= alphaMul;
                if (c.a > 0.01f) BlendPx(dst, dx, dy, c);
            }
        }
    }

    private static void BlitSprite(Texture2D dst, Sprite sp, int cx, int bottomY, float scale)
    {
        if (sp == null || sp.texture == null) return;
        Texture2D src = sp.texture;
        int dw = Mathf.RoundToInt(src.width * scale);
        int dh = Mathf.RoundToInt(src.height * scale);
        BlitTex(dst, src, cx - dw / 2, bottomY, dw, dh, false);
    }

    private static void DrawButtonBox(Texture2D dst, int x, int y, int w, int h, string label, Color bg, Color fg)
    {
        FillRect(dst, x, y, w, h, bg);
        DrawRectOutline(dst, x, y, w, h, new Color(fg.r, fg.g, fg.b, 0.55f), 1);
        DrawTextCentered(dst, x + w / 2, y + (h - 7) / 2, label, fg, 1);
    }

    private static void BlendPx(Texture2D dst, int x, int y, Color src)
    {
        Color b = dst.GetPixel(x, y);
        float a = src.a;
        dst.SetPixel(x, y, new Color(src.r * a + b.r * (1f - a), src.g * a + b.g * (1f - a), src.b * a + b.b * (1f - a), 1f));
    }

    private static void DrawTextCentered(Texture2D dst, int cx, int y, string text, Color c, int scale)
    {
        if (string.IsNullOrEmpty(text)) return;
        int tw = text.Length * 6 * scale;
        DrawText(dst, cx - tw / 2, y, text, c, scale);
    }

    private static void DrawText(Texture2D dst, int x0, int y0, string text, Color c, int scale)
    {
        if (string.IsNullOrEmpty(text)) return;
        int cursor = x0;
        for (int i = 0; i < text.Length; i++)
        {
            byte[] glyph = GetGlyph(char.ToUpperInvariant(text[i]));
            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                for (int col = 0; col < 5; col++)
                {
                    if (((bits >> (4 - col)) & 1) == 0) continue;
                    FillRect(dst, cursor + col * scale, y0 + (6 - row) * scale, scale, scale, c);
                }
            }
            cursor += 6 * scale;
        }
    }

    private static byte[] GetGlyph(char ch)
    {
        switch (ch)
        {
            case 'A': return new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            case 'B': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E };
            case 'C': return new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E };
            case 'D': return new byte[] { 0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C };
            case 'E': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F };
            case 'F': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 };
            case 'G': return new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0E };
            case 'H': return new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            case 'I': return new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E };
            case 'J': return new byte[] { 0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C };
            case 'K': return new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 };
            case 'L': return new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F };
            case 'M': return new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 };
            case 'N': return new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 };
            case 'O': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            case 'P': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 };
            case 'Q': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D };
            case 'R': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 };
            case 'S': return new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E };
            case 'T': return new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 };
            case 'U': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            case 'V': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 };
            case 'W': return new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 };
            case 'X': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 };
            case 'Y': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 };
            case 'Z': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F };
            case '0': return new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E };
            case '1': return new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E };
            case '2': return new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F };
            case '3': return new byte[] { 0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E };
            case '4': return new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 };
            case '5': return new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E };
            case '6': return new byte[] { 0x0E, 0x10, 0x10, 0x1E, 0x11, 0x11, 0x0E };
            case '7': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 };
            case '8': return new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E };
            case '9': return new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x01, 0x0E };
            case ':': return new byte[] { 0x00, 0x04, 0x04, 0x00, 0x04, 0x04, 0x00 };
            case '.': return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C };
            case ',': return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x04, 0x04, 0x08 };
            case '-': return new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 };
            case '+': return new byte[] { 0x00, 0x04, 0x04, 0x1F, 0x04, 0x04, 0x00 };
            case '/': return new byte[] { 0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10 };
            case '|': return new byte[] { 0x04, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 };
            case '(': return new byte[] { 0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02 };
            case ')': return new byte[] { 0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08 };
            case '[': return new byte[] { 0x0E, 0x08, 0x08, 0x08, 0x08, 0x08, 0x0E };
            case ']': return new byte[] { 0x0E, 0x02, 0x02, 0x02, 0x02, 0x02, 0x0E };
            case '<': return new byte[] { 0x02, 0x04, 0x08, 0x10, 0x08, 0x04, 0x02 };
            case '>': return new byte[] { 0x08, 0x04, 0x02, 0x01, 0x02, 0x04, 0x08 };
            default:  return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        }
    }
}
#endif
