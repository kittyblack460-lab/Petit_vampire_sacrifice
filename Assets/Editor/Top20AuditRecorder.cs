#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Exports 20 pixel-crisp 512x288 PNG comparison boards (item_01.png .. item_20.png)
/// covering all 20 priority 8-bit gothic asset, VFX, UI, and audio improvements.
/// Uses reflection for newly introduced methods so the exact same exporter runs cleanly
/// both BEFORE and AFTER improvements.
/// </summary>
public static partial class Top20AuditRecorder
{
    private const int CardW = 512;
    private const int CardH = 288;

    private static readonly Color BgDark = new Color(0.063f, 0.035f, 0.094f, 1f);
    private static readonly Color BgPanel = new Color(0.105f, 0.058f, 0.149f, 1f);
    private static readonly Color BorderCol = new Color(0.55f, 0.14f, 0.25f, 1f);
    private static readonly Color GoldCol = new Color(0.95f, 0.78f, 0.36f, 1f);
    private static readonly Color TextCol = new Color(0.94f, 0.88f, 0.90f, 1f);
    private static readonly Color MutedCol = new Color(0.66f, 0.56f, 0.70f, 1f);
    private static readonly Color GoodCol = new Color(0.32f, 0.88f, 0.56f, 1f);
    private static readonly Color WarnCol = new Color(0.96f, 0.42f, 0.32f, 1f);

    public static void ExportAll(string outDir)
    {
        Directory.CreateDirectory(outDir);
        string[] errors = new string[20];

        Action<string>[] jobs =
        {
            Capture01_PpuConsistency,
            Capture02_DitheredLightAndMist,
            Capture03_CharmAura8Bit,
            Capture04_SuperPowerVeils,
            Capture05_MorganaOverhaul,
            Capture06_VampireAnimations,
            Capture07_EnemiesStunAndFlash,
            Capture08_BossPhase2States,
            Capture09_GirlExpressiveCues,
            Capture10_TeddyRoseVarehim,
            Capture11_AnimatedNatureAndWater,
            Capture12_ClassicBuildingsAndKerbs,
            Capture13_DitheredShadowsAndSpills,
            Capture14_PixelWeatherParticles,
            Capture15_AnimatedProjectiles,
            Capture16_RitualAndAscensionBeam,
            Capture17_StoryAndSplashEngraving,
            Capture18_MinimapRadarAndHud,
            Capture19_BossMusicAndMapAmbience,
            Capture20_MissingSfxAndAssetCleanup
        };

        for (int i = 0; i < jobs.Length; i++)
        {
            string filePath = Path.Combine(outDir, $"item_{i + 1:D2}.png");
            try
            {
                jobs[i](filePath);
            }
            catch (Exception ex)
            {
                errors[i] = ex.Message;
                Debug.LogError($"Top20AuditRecorder item_{i + 1:D2} failed: {ex}");
                Texture2D errTex = CreateBoard($"ITEM {i + 1:D2} ERROR");
                DrawText(errTex, 16, 140, ex.Message.Length > 56 ? ex.Message.Substring(0, 56) : ex.Message, WarnCol, 1);
                SavePng(errTex, filePath);
            }
        }

        Debug.Log("Top20AuditRecorder: Exported 20 audit cards to " + outDir);
    }

    // -------------------------------------------------------------------------
    // ITEM 01: Pixel density (PPU) across world entities at true world scale
    // -------------------------------------------------------------------------
    private static void Capture01_PpuConsistency(string path)
    {
        Texture2D tex = CreateBoard("01. DENSITE PIXEL (PPU) A ECHELLE REELLE");
        Sprite grass = EnvironmentSpriteAtlas.GetGrassTileSprite();
        TileBackground(tex, grass, 12, 30, CardW - 24, 192, 1f);

        Sprite vamp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, false, 0, 0, true);
        Sprite girl = PixelSpriteFactory.GetGirlSprite(GameCatalog.GirlTypes[0], false, 0, 0, 0);
        Sprite morgana = InvokeTypeSprite("CrimsonCampus.MorganaMageSprite", "GetSprite", new object[] { 0 });
        Sprite hunter = PixelSpriteFactory.GetHunterSprite(0, false);
        Sprite boss = BossMysterySpriteAtlas.GetBossSprite(0, 0, false);
        Sprite lamp = EnvironmentSpriteAtlas.GetLampSprite();
        Sprite tree = EnvironmentSpriteAtlas.GetTreeSprite(0);

        float worldScalePx = 44f; // pixels per world unit on the showcase board
        int baseY = 58;
        BlitAtWorldScale(tex, vamp, 48, baseY, worldScalePx);
        BlitAtWorldScale(tex, girl, 108, baseY, worldScalePx);
        BlitAtWorldScale(tex, morgana, 168, baseY, worldScalePx);
        BlitAtWorldScale(tex, hunter, 232, baseY, worldScalePx);
        BlitAtWorldScale(tex, boss, 312, baseY, worldScalePx);
        BlitAtWorldScale(tex, lamp, 388, baseY, worldScalePx);
        BlitAtWorldScale(tex, tree, 456, baseY, worldScalePx);

        DrawText(tex, 20, 36, $"VAMP:{vamp.pixelsPerUnit:F0}", GoldCol, 1);
        DrawText(tex, 84, 36, $"GIRL:{girl.pixelsPerUnit:F0}", GoldCol, 1);
        DrawText(tex, 142, 36, $"MORG:{morgana.pixelsPerUnit:F0}", morgana.pixelsPerUnit >= 22f ? GoodCol : WarnCol, 1);
        DrawText(tex, 206, 36, $"HUNT:{hunter.pixelsPerUnit:F0}", GoldCol, 1);
        DrawText(tex, 282, 36, $"BOSS:{boss.pixelsPerUnit:F0}", GoldCol, 1);
        DrawText(tex, 360, 36, $"LAMP:{lamp.pixelsPerUnit:F0}", GoldCol, 1);
        DrawText(tex, 428, 36, $"TREE:{tree.pixelsPerUnit:F0}", GoldCol, 1);

        bool camSnap = typeof(CrimsonCampusManager).GetMethod("SnapCameraToPixelGrid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static) != null;
        string summary = camSnap ? "GRILLE PIXEL SNAP: ACTIF" : "GRILLE PIXEL SNAP: INACTIF";
        DrawText(tex, 16, 16, summary, camSnap ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 02: Smooth Bilinear light/mist/shockwave -> 8-bit dithered Point
    // -------------------------------------------------------------------------
    private static void Capture02_DitheredLightAndMist(string path)
    {
        Texture2D tex = CreateBoard("02. HALOS, BRUME ET ONDES (BILINEAR VS 8-BIT)");
        Sprite cobble = EnvironmentSpriteAtlas.GetCobbleTileSprite(false);
        TileBackground(tex, cobble, 12, 34, CardW - 24, 198, 1f);

        Sprite glow = VfxSpriteAtlas.GetSoftGlowSprite("audit_glow", new Color(1f, 0.52f, 0.20f, 0.90f), 64);
        Sprite spill = VfxSpriteAtlas.GetWindowSpillSprite(new Color(1f, 0.82f, 0.36f, 0.85f));
        Sprite mist = VfxSpriteAtlas.GetMistWispSprite();
        Sprite ring = VfxSpriteAtlas.GetShockwaveRingSprite("audit_ring", new Color(0.95f, 0.22f, 0.38f, 1f), 96);

        BlitSpriteScaled(tex, glow, 72, 136, 1.7f, glow.texture.filterMode == FilterMode.Bilinear);
        BlitSpriteScaled(tex, spill, 192, 136, 2.2f, spill.texture.filterMode == FilterMode.Bilinear);
        BlitSpriteScaled(tex, mist, 316, 136, 1.3f, mist.texture.filterMode == FilterMode.Bilinear);
        BlitSpriteScaled(tex, ring, 438, 136, 1.15f, ring.texture.filterMode == FilterMode.Bilinear);

        DrawFilterTag(tex, 24, 42, "GLOW", glow.texture.filterMode);
        DrawFilterTag(tex, 146, 42, "SPILL", spill.texture.filterMode);
        DrawFilterTag(tex, 268, 42, "MIST", mist.texture.filterMode);
        DrawFilterTag(tex, 392, 42, "RING", ring.texture.filterMode);

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 03: Charm Aura (256 Bilinear -> crisp 8-bit gothic rune ring)
    // -------------------------------------------------------------------------
    private static void Capture03_CharmAura8Bit(string path)
    {
        Texture2D tex = CreateBoard("03. AURA DE CHARME 8-BIT (3 PALIERS)");
        Sprite grass = EnvironmentSpriteAtlas.GetGrassTileSprite();
        TileBackground(tex, grass, 12, 34, CardW - 24, 198, 1f);

        float[] powers = { 0.20f, 0.60f, 1.00f };
        int[] xs = { 96, 256, 416 };
        Sprite vamp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, false, 0, 0, true);

        for (int i = 0; i < 3; i++)
        {
            Sprite aura = VfxSpriteAtlas.GetCharmAuraSprite(powers[i]);
            bool bil = aura.texture.filterMode == FilterMode.Bilinear;
            float scale = 136f / Mathf.Max(1f, aura.rect.width);
            BlitSpriteScaled(tex, aura, xs[i], 136, scale, bil);
            BlitSpriteScaled(tex, vamp, xs[i], 144, 1.8f, false);
            DrawText(tex, xs[i] - 50, 40, $"P={powers[i]:0.0} {aura.texture.filterMode.ToString().ToUpper()}", bil ? WarnCol : GoodCol, 1);
        }

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 04: Super-Power Veils (Invisibility, Slow-Mo, Glacial Freeze)
    // -------------------------------------------------------------------------
    private static void Capture04_SuperPowerVeils(string path)
    {
        Texture2D tex = CreateBoard("04. VOILES SUPER-POUVOIRS (INVIS / TEMPS / GEL)");
        Sprite grass = EnvironmentSpriteAtlas.GetGrassTileSprite();
        TileBackground(tex, grass, 12, 34, CardW - 24, 198, 1f);

        Sprite shroud = InvokeStaticSprite(typeof(CrimsonCampusManager), "GetSuperInvisShroudSprite");
        Sprite lens = InvokeStaticSprite(typeof(CrimsonCampusManager), "GetSuperDistortLensSprite");
        Sprite clock = InvokeStaticSprite(typeof(CrimsonCampusManager), "GetSuperSlowMoClockFaceSprite");
        Sprite ice = InvokeStaticSprite(typeof(CrimsonCampusManager), "GetIcePrisonSprite");

        Sprite vamp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, false, 0, 0, true);
        Sprite wolf = PixelSpriteFactory.GetWerewolfSprite(0, false);

        // Panel 1: Invisibility shroud
        if (shroud != null)
        {
            BlitSpriteScaled(tex, shroud, 92, 136, 118f / Mathf.Max(1f, shroud.rect.width), shroud.texture.filterMode == FilterMode.Bilinear);
            DrawFilterTag(tex, 32, 40, "INVIS", shroud.texture.filterMode);
        }
        BlitSpriteScaled(tex, vamp, 92, 136, 1.9f, false, 0.55f);

        // Panel 2: Slow-Mo lens + clock
        if (lens != null)
        {
            BlitSpriteScaled(tex, lens, 256, 136, 120f / Mathf.Max(1f, lens.rect.width), lens.texture.filterMode == FilterMode.Bilinear);
            DrawFilterTag(tex, 196, 40, "SLOWMO", lens.texture.filterMode);
        }
        if (clock != null)
            BlitSpriteScaled(tex, clock, 256, 136, 112f / Mathf.Max(1f, clock.rect.width), clock.texture.filterMode == FilterMode.Bilinear);

        // Panel 3: Glacial freeze prison
        BlitSpriteScaled(tex, wolf, 420, 132, 1.8f, false);
        if (ice != null)
        {
            BlitSpriteScaled(tex, ice, 420, 136, 118f / Mathf.Max(1f, ice.rect.width), ice.texture.filterMode == FilterMode.Bilinear);
            DrawFilterTag(tex, 368, 40, "GEL", ice.texture.filterMode);
        }

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 05: Morgana Sprite & Duel Animations
    // -------------------------------------------------------------------------
    private static void Capture05_MorganaOverhaul(string path)
    {
        Texture2D tex = CreateBoard("05. MORGANA: IDLE 4 FRAMES + INCANTATION/DUEL");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Type morgType = FindRuntimeType("CrimsonCampus.MorganaMageSprite");
        MethodInfo castMethod = morgType?.GetMethod("GetCastSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        int idleCount = 4;
        for (int f = 0; f < idleCount; f++)
        {
            Sprite sp = InvokeTypeSprite("CrimsonCampus.MorganaMageSprite", "GetSprite", new object[] { f });
            float scale = 88f / Mathf.Max(1f, sp.rect.height);
            BlitSpriteScaled(tex, sp, 70 + f * 120, 184, scale, false);
            DrawText(tex, 48 + f * 120, 132, $"IDLE {f}", GoldCol, 1);
        }

        for (int f = 0; f < 4; f++)
        {
            Sprite sp = castMethod != null
                ? (Sprite)castMethod.Invoke(null, new object[] { f })
                : InvokeTypeSprite("CrimsonCampus.MorganaMageSprite", "GetSprite", new object[] { f });
            float scale = 88f / Mathf.Max(1f, sp.rect.height);
            BlitSpriteScaled(tex, sp, 70 + f * 120, 86, scale, false);
            DrawText(tex, 42 + f * 120, 38, castMethod != null ? $"DUEL {f}" : "NO DUEL", castMethod != null ? GoodCol : WarnCol, 1);
        }

        Sprite s0 = InvokeTypeSprite("CrimsonCampus.MorganaMageSprite", "GetSprite", new object[] { 0 });
        DrawText(tex, 16, 16, $"TAILLE: {(int)s0.rect.width}X{(int)s0.rect.height}  PPU: {s0.pixelsPerUnit:F0}", s0.rect.width >= 34 ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 06: Vampire Idle 4f + Charm Kiss Cast Pose + Bat Transition
    // -------------------------------------------------------------------------
    private static void Capture06_VampireAnimations(string path)
    {
        Texture2D tex = CreateBoard("06. VAMPIRE: IDLE 4F + BAISER CHARME + DASH");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        for (int f = 0; f < 4; f++)
        {
            Sprite sp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, true, 0, f, true);
            BlitSpriteScaled(tex, sp, 66 + f * 92, 182, 2.2f, false);
            DrawText(tex, 46 + f * 92, 126, $"IDLE {f}", GoldCol, 1);
        }

        MethodInfo castM = typeof(CharacterSpriteAtlas).GetMethod("GetVampireCharmCastSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (castM != null)
        {
            for (int f = 0; f < 2; f++)
            {
                Sprite sp = (Sprite)castM.Invoke(null, new object[] { true, true, true, true, true, true, 0, f });
                BlitSpriteScaled(tex, sp, 110 + f * 110, 82, 2.2f, false);
                DrawText(tex, 74 + f * 110, 38, $"BAISER F{f}", GoodCol, 1);
            }
        }
        else
        {
            Sprite fallback = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, true, 0, 0, false);
            BlitSpriteScaled(tex, fallback, 150, 82, 2.2f, false);
            DrawText(tex, 72, 38, "PAS DE POSE BAISER", WarnCol, 1);
        }

        // Bat dash + transition puff
        Sprite bat0 = PixelSpriteFactory.GetBatDashSprite(0);
        Sprite bat2 = PixelSpriteFactory.GetBatDashSprite(2);
        BlitSpriteScaled(tex, bat0, 346, 84, 2.2f, false);
        BlitSpriteScaled(tex, bat2, 438, 84, 2.2f, false);
        DrawText(tex, 322, 38, "BAT DASH", GoldCol, 1);

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 07: Enemies Hit-Flash & 8-bit Stun Cues
    // -------------------------------------------------------------------------
    private static void Capture07_EnemiesStunAndFlash(string path)
    {
        Texture2D tex = CreateBoard("07. ENNEMIS: FLASH IMPACT & ETOURDISSEMENT 8-BIT");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Sprite[] enemies =
        {
            PixelSpriteFactory.GetHunterSprite(0, false),
            PixelSpriteFactory.GetWerewolfSprite(0, false),
            PixelSpriteFactory.GetPackHoundSprite(0, false),
            PixelSpriteFactory.GetExorcistSprite(0, false)
        };
        string[] names = { "CHASSEUR", "LOUP-GAROU", "LIMIER", "EXORCISTE" };

        MethodInfo stunCueM = typeof(VfxSpriteAtlas).GetMethod("GetStunOrbitCueSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        MethodInfo hitFlashM = typeof(VfxSpriteAtlas).GetMethod("GetHitFlashBurstSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        for (int i = 0; i < 4; i++)
        {
            int cx = 70 + i * 124;
            // Top row: normal + hit flash
            BlitSpriteScaled(tex, enemies[i], cx, 180, 1.8f, false);
            if (hitFlashM != null)
            {
                Sprite flash = (Sprite)hitFlashM.Invoke(null, new object[] { i % 2 });
                BlitSpriteScaled(tex, flash, cx, 184, 1.8f, false);
            }

            // Bottom row: stunned state
            BlitSpriteScaled(tex, enemies[i], cx, 84, 1.8f, false, 1f, new Color(0.76f, 0.66f, 1f, 0.95f));
            if (stunCueM != null)
            {
                Sprite stun = (Sprite)stunCueM.Invoke(null, new object[] { i % 4 });
                BlitSpriteScaled(tex, stun, cx, 118, 2.2f, false);
            }
            DrawText(tex, cx - 34, 38, names[i], GoldCol, 1);
        }

        bool hasCues = stunCueM != null && hitFlashM != null;
        DrawText(tex, 16, 16, hasCues ? "STUN + HIT-FLASH 8-BIT ACTIFS" : "ETOURDISSEMENT BASIQUE (TREMBLEMENT SEUL)", hasCues ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 08: 5 Seal Bosses Normal vs Phase 2 / Rage
    // -------------------------------------------------------------------------
    private static void Capture08_BossPhase2States(string path)
    {
        Texture2D tex = CreateBoard("08. 5 BOSS DE SCEAU: NORMAL VS PHASE 2 RAGE");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        MethodInfo rageM = typeof(BossMysterySpriteAtlas).GetMethod(
            "GetBossSprite",
            BindingFlags.Public | BindingFlags.Static,
            null,
            new[] { typeof(int), typeof(int), typeof(bool), typeof(bool) },
            null);

        string[] labels = { "VALEN", "FENRIR", "SERAPH", "SOLAR", "AVATAR" };
        for (int i = 0; i < 5; i++)
        {
            int cx = 56 + i * 100;
            Sprite norm = BossMysterySpriteAtlas.GetBossSprite(i, 0, false);
            Sprite p2 = rageM != null
                ? (Sprite)rageM.Invoke(null, new object[] { i, 1, true, true })
                : BossMysterySpriteAtlas.GetBossSprite(i, 1, true);

            BlitSpriteScaled(tex, norm, cx, 186, 1.35f, false);
            BlitSpriteScaled(tex, p2, cx, 92, 1.35f, false);
            DrawText(tex, cx - 20, 38, labels[i], GoldCol, 1);
        }

        DrawText(tex, 16, 16, rageM != null ? "PHASE 2 RAGE + AURA PIXEL ACTIVE" : "PAS DE VARIANTE PHASE 2 DEDIEE", rageM != null ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 09: Student Girls Expressive Cues (Free, Charmed, Panic, Ritual)
    // -------------------------------------------------------------------------
    private static void Capture09_GirlExpressiveCues(string path)
    {
        Texture2D tex = CreateBoard("09. ETUDIANTES: LIBRE / CHARMEE / PANIQUE");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        int[] archIndices = { 0, 1, 2, 4 };
        for (int i = 0; i < 4; i++)
        {
            int cx = 70 + i * 124;
            GirlArchetype arch = GameCatalog.GirlTypes[Mathf.Min(archIndices[i], GameCatalog.GirlTypes.Length - 1)];
            Sprite freeSp = PixelSpriteFactory.GetGirlSprite(arch, false, 0, 0, i * 3);
            Sprite charmedSp = PixelSpriteFactory.GetGirlSprite(arch, true, 0, 1, i * 3);

            BlitSpriteScaled(tex, freeSp, cx, 186, 2.0f, false);
            BlitSpriteScaled(tex, charmedSp, cx, 88, 2.0f, false);
            DrawText(tex, cx - 32, 134, "LIBRE", MutedCol, 1);
            DrawText(tex, cx - 36, 38, "CHARMEE", GoldCol, 1);
        }

        Type girlSvcType = FindRuntimeType("CrimsonCampus.GirlSpriteService");
        MethodInfo blushM = girlSvcType?.GetMethod("HasExpressiveCharmOverlay", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        bool hasExpr = blushM != null && (bool)blushM.Invoke(null, null);
        DrawText(tex, 16, 16, hasExpr ? "YEUX COEUR + ROUGISSEMENT + HALO CHARME" : "SPRITES LIBRE/CHARMEE QUASI IDENTIQUES", hasExpr ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 10: Cursed Teddy Bear, Sealed Rose & Varehim Animation
    // -------------------------------------------------------------------------
    private static void Capture10_TeddyRoseVarehim(string path)
    {
        Texture2D tex = CreateBoard("10. OURSON MAUDIT, ROSE SCELLEE & VAREHIM");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Type teddySvcType = FindRuntimeType("CrimsonCampus.TeddyVarehimSpriteService");
        MethodInfo animTeddyM = teddySvcType?.GetMethod(
            "GetTeddyBearSprite",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
            null,
            new[] { typeof(bool), typeof(int) },
            null);

        for (int f = 0; f < 4; f++)
        {
            Sprite teddy = animTeddyM != null
                ? (Sprite)animTeddyM.Invoke(null, new object[] { true, f })
                : PixelSpriteFactory.GetTeddyBearSprite(true);
            BlitSpriteScaled(tex, teddy, 62 + f * 72, 184, 2.7f, false);
            DrawText(tex, 42 + f * 72, 138, $"F{f}", animTeddyM != null ? GoodCol : WarnCol, 1);
        }

        for (int f = 0; f < 3; f++)
        {
            Sprite rose = PixelSpriteFactory.GetSealedRoseSprite(f, f);
            BlitSpriteScaled(tex, rose, 356 + f * 58, 184, 2.4f, false);
        }
        DrawText(tex, 344, 138, "ROSE SCELLEE", GoldCol, 1);

        for (int f = 0; f < 4; f++)
        {
            Sprite varSp = PixelSpriteFactory.GetVarehimSprite(f);
            BlitSpriteScaled(tex, varSp, 88 + f * 112, 82, 1.55f, false);
            DrawText(tex, 60 + f * 112, 38, $"VAREHIM {f}", GoldCol, 1);
        }

        DrawText(tex, 16, 16, animTeddyM != null ? "OURSON ANIME 4 FRAMES (YEUX + AURA)" : "OURSON FIXE (1 FRAME STATIQUE)", animTeddyM != null ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }
}
#endif
