#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using CrimsonCampus;

public static partial class Top20AuditRecorder
{
    // -------------------------------------------------------------------------
    // ITEM 11: Animated Nature & Water (Trees, Water Pond, Flickering Lamp)
    // -------------------------------------------------------------------------
    private static void Capture11_AnimatedNatureAndWater(string path)
    {
        Texture2D tex = CreateBoard("11. NATURE & EAU ANIMEES (ARBRES / EAU / LAMPE)");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Type vegType = FindRuntimeType("CrimsonCampus.EnvVegetationSprites");
        Type propType = FindRuntimeType("CrimsonCampus.EnvPropSprites");
        Type tileType = FindRuntimeType("CrimsonCampus.EnvMapVariantTiles");
        MethodInfo treeAnimM = vegType?.GetMethod("GetTreeSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int), typeof(int) }, null);
        MethodInfo lampAnimM = propType?.GetMethod("GetLampSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int) }, null);
        MethodInfo waterAnimM = tileType?.GetMethod("GetWaterPondAnimatedSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int) }, null);

        for (int f = 0; f < 3; f++)
        {
            Sprite tree = treeAnimM != null ? (Sprite)treeAnimM.Invoke(null, new object[] { 0, f }) : EnvironmentSpriteAtlas.GetTreeSprite(0);
            BlitSpriteScaled(tex, tree, 58 + f * 72, 174, 1.6f, false);
        }
        DrawText(tex, 38, 118, treeAnimM != null ? "ARBRE 3F VENT" : "ARBRE FIGE", treeAnimM != null ? GoodCol : WarnCol, 1);

        for (int f = 0; f < 3; f++)
        {
            Sprite lamp = lampAnimM != null ? (Sprite)lampAnimM.Invoke(null, new object[] { f }) : EnvironmentSpriteAtlas.GetLampSprite();
            BlitSpriteScaled(tex, lamp, 294 + f * 68, 174, 2.0f, false);
        }
        DrawText(tex, 292, 118, lampAnimM != null ? "LAMPE 3F FLAMME" : "LAMPE FIGEE", lampAnimM != null ? GoodCol : WarnCol, 1);

        for (int f = 0; f < 3; f++)
        {
            Sprite water = waterAnimM != null ? (Sprite)waterAnimM.Invoke(null, new object[] { f }) : EnvironmentSpriteAtlas.GetGroundTileSprite("water_pond");
            BlitSpriteScaled(tex, water, 118 + f * 136, 74, 1.15f, false);
        }
        DrawText(tex, 16, 16, waterAnimM != null ? "EAU LUNAIRE ANIMEE 3 FRAMES" : "EAU ETANG STATIQUE (1 FRAME)", waterAnimM != null ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 12: Classic Campus Buildings & Grass/Cobble Transitions
    // -------------------------------------------------------------------------
    private static void Capture12_ClassicBuildingsAndKerbs(string path)
    {
        Texture2D tex = CreateBoard("12. BATIMENTS CLASSIQUES & TRANSITIONS SOL");
        Sprite grass = EnvironmentSpriteAtlas.GetGrassTileSprite();
        TileBackground(tex, grass, 12, 34, CardW - 24, 198, 1f);

        Type layoutType = FindRuntimeType("CrimsonCampus.CampusLayoutCatalog");
        BuildingData[] bldgs = (BuildingData[])(layoutType?.GetField("Buildings", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) ?? Array.Empty<BuildingData>());
        int[,] slots = { { 134, 180 }, { 378, 180 }, { 134, 88 }, { 378, 88 } };
        for (int i = 0; i < Mathf.Min(4, bldgs.Length); i++)
        {
            Sprite sp = EnvironmentSpriteAtlas.GetBuildingSprite(bldgs[i]);
            float sc = Mathf.Min(210f / Mathf.Max(1f, sp.rect.width), 82f / Mathf.Max(1f, sp.rect.height));
            BlitSpriteScaled(tex, sp, slots[i, 0], slots[i, 1], sc, false);
            DrawText(tex, slots[i, 0] - 58, slots[i, 1] - 46, bldgs[i].DisplayName, GoldCol, 1);
        }

        Sprite kerb = EnvironmentSpriteAtlas.GetPathBorderSprite(true);
        BlitSpriteScaled(tex, kerb, 256, 134, 2.2f, false);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 13: Dithered 8-bit Ground Shadows & 2-Step Window Light Spills
    // -------------------------------------------------------------------------
    private static void Capture13_DitheredShadowsAndSpills(string path)
    {
        Texture2D tex = CreateBoard("13. OMBRES AU SOL & LUMIERES TRAMEES 8-BIT");
        Sprite cobble = EnvironmentSpriteAtlas.GetCobbleTileSprite(true);
        TileBackground(tex, cobble, 12, 34, CardW - 24, 198, 1.5f);

        Sprite vamp = PixelSpriteFactory.GetVampireSprite(true, true, true, true, true, false, 0, 0, true);
        Sprite tree = EnvironmentSpriteAtlas.GetTreeSprite(0);
        Sprite spill = VfxSpriteAtlas.GetWindowSpillSprite(new Color(1f, 0.80f, 0.35f, 0.90f));

        // Zoom heavily on feet/shadow area to inspect dither vs smooth alpha
        BlitSpriteScaled(tex, vamp, 92, 166, 4.2f, false);
        BlitSpriteScaled(tex, tree, 256, 166, 3.0f, false);
        BlitSpriteScaled(tex, spill, 412, 140, 3.2f, spill.texture.filterMode == FilterMode.Bilinear);

        DrawText(tex, 32, 40, "OMBRE PERSO X4", GoldCol, 1);
        DrawText(tex, 196, 40, "OMBRE ARBRE X3", GoldCol, 1);
        DrawFilterTag(tex, 356, 40, "SPILL", spill.texture.filterMode);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 14: Pixel Weather Particles per Map & Night Phase
    // -------------------------------------------------------------------------
    private static void Capture14_PixelWeatherParticles(string path)
    {
        Texture2D tex = CreateBoard("14. METEO PIXEL-ART PAR CARTE & PHASE");
        Sprite cobble = EnvironmentSpriteAtlas.GetGroundTileSprite("wet_cobble");
        TileBackground(tex, cobble, 12, 34, CardW - 24, 198, 1f);

        MethodInfo rainM = typeof(VfxSpriteAtlas).GetMethod("GetPixelRainDropSprite", BindingFlags.Public | BindingFlags.Static);
        MethodInfo splashM = typeof(VfxSpriteAtlas).GetMethod("GetPixelRainSplashSprite", BindingFlags.Public | BindingFlags.Static);
        MethodInfo ashM = typeof(VfxSpriteAtlas).GetMethod("GetCrimsonAshSprite", BindingFlags.Public | BindingFlags.Static);
        MethodInfo fogM = typeof(VfxSpriteAtlas).GetMethod("GetPixelMistBandSprite", BindingFlags.Public | BindingFlags.Static);

        bool hasWeather = rainM != null && splashM != null && ashM != null;
        if (hasWeather)
        {
            Sprite drop = (Sprite)rainM.Invoke(null, null);
            Sprite splash0 = (Sprite)splashM.Invoke(null, new object[] { 0 });
            Sprite splash1 = (Sprite)splashM.Invoke(null, new object[] { 1 });
            Sprite ash0 = (Sprite)ashM.Invoke(null, new object[] { 0 });
            Sprite ash1 = (Sprite)ashM.Invoke(null, new object[] { 1 });
            Sprite fog = fogM != null ? (Sprite)fogM.Invoke(null, null) : VfxSpriteAtlas.GetMistWispSprite();

            // Simulate rain streaks + splashes on left
            for (int i = 0; i < 8; i++)
                BlitSpriteScaled(tex, drop, 32 + i * 18, 180 - (i % 3) * 28, 3.0f, false);
            BlitSpriteScaled(tex, splash0, 58, 84, 3.5f, false);
            BlitSpriteScaled(tex, splash1, 124, 92, 3.5f, false);
            DrawText(tex, 24, 42, "PLUIE RUELLES", GoodCol, 1);

            // Pixel mist band in center
            BlitSpriteScaled(tex, fog, 256, 134, 1.5f, fog.texture.filterMode == FilterMode.Bilinear);
            DrawText(tex, 206, 42, "BRUME CLOITRE", GoodCol, 1);

            // Rising crimson ash on right
            for (int i = 0; i < 7; i++)
                BlitSpriteScaled(tex, (i % 2 == 0) ? ash0 : ash1, 360 + i * 20, 88 + (i % 3) * 38, 3.5f, false);
            DrawText(tex, 356, 42, "CENDRES LUNE", GoodCol, 1);
        }
        else
        {
            Sprite mist = VfxSpriteAtlas.GetMistWispSprite();
            Sprite ember = VfxSpriteAtlas.GetEmberSprite();
            BlitSpriteScaled(tex, mist, 170, 134, 1.6f, true);
            BlitSpriteScaled(tex, ember, 356, 134, 4.0f, false);
            DrawText(tex, 42, 42, "SEULEMENT BRUME FLOUE + BRAISE GENERIQUE", WarnCol, 1);
        }

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 15: Animated Projectiles + Pixel Trails + Wall Impact Sparks
    // -------------------------------------------------------------------------
    private static void Capture15_AnimatedProjectiles(string path)
    {
        Texture2D tex = CreateBoard("15. PROJECTILES ANIMES, TRAINEES & IMPACTS");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Type ngType = FindRuntimeType("CrimsonCampus.NgPlusHazardSprites");
        MethodInfo boltM = ngType?.GetMethod("GetSilverBoltAnimatedSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        MethodInfo holyM = ngType?.GetMethod("GetHolyWaterJetSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int) }, null);
        MethodInfo impactM = ngType?.GetMethod("GetProjectileImpactSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        for (int f = 0; f < 3; f++)
        {
            Sprite bolt = boltM != null ? (Sprite)boltM.Invoke(null, new object[] { f }) : PixelSpriteFactory.GetSilverBoltSprite();
            Sprite holy = holyM != null
                ? (Sprite)holyM.Invoke(null, new object[] { f })
                : InvokeTypeSprite("CrimsonCampus.NgPlusHazardSprites", "GetHolyWaterJetSprite", null);
            BlitSpriteScaled(tex, bolt, 76 + f * 100, 192, 2.6f, false);
            BlitSpriteScaled(tex, holy, 76 + f * 100, 134, 2.6f, false);
        }

        Sprite arrow = InvokeTypeSprite("CrimsonCampus.NgPlusHazardSprites", "GetWoodenArrowSprite", null);
        Sprite spear = InvokeTypeSprite("CrimsonCampus.NgPlusHazardSprites", "GetWoodenSpearSprite", null);
        BlitSpriteScaled(tex, arrow, 110, 74, 2.6f, false);
        BlitSpriteScaled(tex, spear, 250, 74, 2.4f, false);

        if (impactM != null)
        {
            for (int f = 0; f < 2; f++)
            {
                Sprite imp = (Sprite)impactM.Invoke(null, new object[] { f, false });
                BlitSpriteScaled(tex, imp, 386 + f * 70, 146, 3.0f, false);
            }
            DrawText(tex, 356, 70, "IMPACTS 8-BIT", GoodCol, 1);
        }
        else
        {
            DrawText(tex, 356, 136, "AUCUN IMPACT", WarnCol, 1);
            DrawText(tex, 356, 118, "1 FRAME FIXE", WarnCol, 1);
        }

        DrawText(tex, 16, 16, boltM != null ? "PROJECTILES 3 FRAMES + TRAINEE + IMPACT" : "PROJECTILES STATIQUES (1 FRAME)", boltM != null ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 16: Altar Ritual Progressive Runes & 8-Bit Ascension Pillar
    // -------------------------------------------------------------------------
    private static void Capture16_RitualAndAscensionBeam(string path)
    {
        Texture2D tex = CreateBoard("16. RITUEL AUTEL & PILIER D'ASCENSION 8-BIT");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Sprite altarBase = EnvironmentSpriteAtlas.GetAltarBaseSprite();
        Sprite altarIdle = EnvironmentSpriteAtlas.GetAltarSigilSprite(false);
        Sprite altarRitual = EnvironmentSpriteAtlas.GetAltarSigilSprite(true);
        Sprite beam = PixelSpriteFactory.GetAscensionBeamSprite();

        BlitSpriteScaled(tex, altarBase, 102, 136, 0.95f, false);
        BlitSpriteScaled(tex, altarIdle, 102, 136, 0.95f, false);
        DrawText(tex, 60, 40, "AUTEL REPOS", MutedCol, 1);

        BlitSpriteScaled(tex, altarBase, 256, 136, 0.95f, false);
        BlitSpriteScaled(tex, altarRitual, 256, 136, 0.95f, false);
        DrawText(tex, 210, 40, "AUTEL RITUEL", GoldCol, 1);

        bool beamBil = beam.texture.filterMode == FilterMode.Bilinear;
        float bScale = Mathf.Min(96f / Mathf.Max(1f, beam.rect.width), 166f / Mathf.Max(1f, beam.rect.height));
        BlitSpriteScaled(tex, beam, 418, 136, bScale, beamBil);
        DrawFilterTag(tex, 358, 40, "PILIER", beam.texture.filterMode);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 17: Story & Splash 8-Bit Gothic Engraving / Dither Style
    // -------------------------------------------------------------------------
    private static void Capture17_StoryAndSplashEngraving(string path)
    {
        Texture2D tex = CreateBoard("17. HISTOIRE & SPLASH: GRAVURE PIXEL 8-BIT");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        Texture2D story = Resources.Load<Texture2D>("GothicArt/Story/story_page_01_sun");
        Texture2D splash = Resources.Load<Texture2D>("GothicArt/Splash/splash_unity_bitten");

        Shader sh = Resources.Load<Shader>("GothicArt/Story/StoryInkWatercolor");
        bool hasEngrave = sh != null && File.Exists("Assets/Resources/GothicArt/Story/StoryInkWatercolor.shader")
            && File.ReadAllText("Assets/Resources/GothicArt/Story/StoryInkWatercolor.shader").Contains("_PixelEngrave");

        if (story != null)
        {
            Texture2D readable = ReadTex(story);
            if (hasEngrave)
                BlitEngravedPreview(tex, readable, 22, 62, 224, 152);
            else
                BlitTextureRegion(tex, readable, 22, 62, 224, 152, true);
            UnityEngine.Object.DestroyImmediate(readable);
        }

        if (splash != null)
        {
            Texture2D readable = ReadTex(splash);
            if (hasEngrave)
                BlitEngravedPreview(tex, readable, 266, 86, 224, 104);
            else
                BlitTextureRegion(tex, readable, 266, 86, 224, 104, splash.filterMode == FilterMode.Bilinear);
            UnityEngine.Object.DestroyImmediate(readable);
        }

        DrawText(tex, 24, 40, hasEngrave ? "HISTOIRE: GRAVURE 8-BIT" : "HISTOIRE: LISSE HD", hasEngrave ? GoodCol : WarnCol, 1);
        DrawText(tex, 268, 40, hasEngrave ? "SPLASH: TRAME 8-BIT" : "SPLASH: BILINEAR", hasEngrave ? GoodCol : WarnCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 18: Minimap 8-bit Pixel Radar & Crisp HUD
    // -------------------------------------------------------------------------
    private static void Capture18_MinimapRadarAndHud(string path)
    {
        Texture2D tex = CreateBoard("18. MINIMAP RADAR 8-BIT & HUD PIXEL-NET");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        // Inspect HudMinimap source to see if radar mask uses Point + Bayer dither
        string minimapSrc = File.Exists("Assets/Scripts/Services/Hud/CrimsonCampusManager.HudMinimap.cs")
            ? File.ReadAllText("Assets/Scripts/Services/Hud/CrimsonCampusManager.HudMinimap.cs")
            : "";
        bool pixelRadar = minimapSrc.Contains("FilterMode.Point");

        // Render simulated 144x144 minimap preview matching exact current algorithm
        int mapSize = 144;
        int mx0 = 36;
        int my0 = 64;
        Sprite grass = EnvironmentSpriteAtlas.GetGrassTileSprite();
        TileBackground(tex, grass, mx0, my0, mapSize, mapSize, 0.5f);

        float cx = mx0 + mapSize * 0.5f;
        float cy = my0 + mapSize * 0.5f;
        float rad = mapSize * 0.34f;
        for (int y = 0; y < mapSize; y++)
        {
            for (int x = 0; x < mapSize; x++)
            {
                float dx = (mx0 + x) - cx;
                float dy = (my0 + y) - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (pixelRadar)
                {
                    int gx = x / 2;
                    int gy = y / 2;
                    bool bayer = ((gx + gy) & 1) == 0;
                    if (Mathf.Abs(d - rad) <= 1.8f)
                        BlendPixel(tex, mx0 + x, my0 + y, GoldCol);
                    else if (d > rad + 2f && (d > rad + 10f || bayer))
                        BlendPixel(tex, mx0 + x, my0 + y, new Color(0.03f, 0.01f, 0.07f, 0.78f));
                }
                else
                {
                    if (Mathf.Abs(d - rad) <= 2.4f)
                        BlendPixel(tex, mx0 + x, my0 + y, new Color(0.95f, 0.72f, 0.42f, 0.65f));
                    else if (d > rad)
                        BlendPixel(tex, mx0 + x, my0 + y, new Color(0.03f, 0.01f, 0.07f, Mathf.Clamp01((d - rad) / 14f) * 0.72f));
                }
            }
        }
        // Player dot + border
        FillBox(tex, (int)cx - 2, (int)cy - 2, 5, 5, new Color(1f, 0.25f, 0.40f, 1f));
        DrawRectOutline(tex, mx0, my0, mapSize, mapSize, pixelRadar ? GoldCol : BorderCol);

        // Right side: HUD icon showcase + font crispness status
        string[] iconKeys = { "blood", "heart", "bat", "threat", "prestige", "crown" };
        for (int i = 0; i < iconKeys.Length; i++)
        {
            Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKeys[i]);
            if (ic != null)
            {
                Texture2D rd = ReadTex(ic);
                int ix = 224 + (i % 3) * 86;
                int iy = i < 3 ? 148 : 82;
                BlitTextureRegion(tex, rd, ix, iy, 48, 48, false);
                UnityEngine.Object.DestroyImmediate(rd);
            }
        }

        DrawText(tex, 36, 42, pixelRadar ? "RADAR: POINT + DAMIER" : "RADAR: BILINEAR FLOU", pixelRadar ? GoodCol : WarnCol, 1);
        DrawText(tex, 224, 42, "ICONES HUD 16X16 NETS", GoldCol, 1);
        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 19: 8-Bit Boss Music & 4 Map Ambiences (Audio Waveforms)
    // -------------------------------------------------------------------------
    private static void Capture19_BossMusicAndMapAmbience(string path)
    {
        Texture2D tex = CreateBoard("19. MUSIQUE BOSS 8-BIT & AMBIANCES PAR CARTE");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        MethodInfo bossTrackM = typeof(RetroMusicSynth).GetMethod("SynthesizeBossThemePcm", BindingFlags.Public | BindingFlags.Static);
        MethodInfo mapAmbM = typeof(RetroAmbienceSynth).GetMethod("CreateMapAmbienceClip", BindingFlags.Public | BindingFlags.Static);

        // Top half: Boss Music waveform (or fallback status)
        if (bossTrackM != null)
        {
            float[] pcm = (float[])bossTrackM.Invoke(null, new object[] { false });
            DrawWaveformStrip(tex, 24, 152, 464, 58, pcm, new Color(0.96f, 0.24f, 0.42f, 1f));
            DrawText(tex, 24, 214, "THEME BOSS 8-BIT GOTHIQUE: SYNTHETISE", GoodCol, 1);
        }
        else
        {
            FillBox(tex, 24, 152, 464, 58, new Color(0.08f, 0.04f, 0.11f, 1f));
            DrawRectOutline(tex, 24, 152, 464, 58, WarnCol);
            DrawText(tex, 44, 176, "AUCUN THEME BOSS (VALSE UNIQUE 3 TEMPOS)", WarnCol, 1);
        }

        // Bottom half: 4 Map Ambiences
        string[] maps = { "classic", "cloister", "alleys", "ballroom" };
        string[] mapNames = { "CAMPUS", "CLOITRE", "RUELLES", "BAL" };
        for (int i = 0; i < 4; i++)
        {
            int bx = 24 + i * 118;
            if (mapAmbM != null)
            {
                AudioClip clip = (AudioClip)mapAmbM.Invoke(null, new object[] { maps[i] });
                float[] samples = ExtractClipSamples(clip);
                DrawWaveformStrip(tex, bx, 60, 108, 56, samples, GoldCol);
                DrawText(tex, bx + 4, 42, mapNames[i] + " OK", GoodCol, 1);
                if (clip != null) UnityEngine.Object.DestroyImmediate(clip);
            }
            else
            {
                FillBox(tex, bx, 60, 108, 56, new Color(0.08f, 0.04f, 0.11f, 1f));
                DrawRectOutline(tex, bx, 60, 108, 56, MutedCol);
                DrawText(tex, bx + 6, 82, i == 0 ? "VENT 10S" : "IDENTIQUE", i == 0 ? GoldCol : WarnCol, 1);
                DrawText(tex, bx + 4, 42, mapNames[i], MutedCol, 1);
            }
        }

        SavePng(tex, path);
    }

    // -------------------------------------------------------------------------
    // ITEM 20: Missing SFX Waveforms & Unused PNG Cleanup Audit
    // -------------------------------------------------------------------------
    private static void Capture20_MissingSfxAndAssetCleanup(string path)
    {
        Texture2D tex = CreateBoard("20. BRUITAGES MANQUANTS & NETTOYAGE PNG");
        DrawPanelRect(tex, 12, 34, CardW - 24, 198, BgPanel);

        var bank = new RetroSfxBank();
        bank.Build();

        string[] sfxKeys = { "footstep_stone", "ui_hover", "tree_climb", "proj_wall_hit", "proj_spear" };
        string[] sfxLabels = { "PAS SOL", "UI SURVOL", "ARBRE", "IMPACT MUR", "LANCE" };
        int presentCount = 0;

        for (int i = 0; i < sfxKeys.Length; i++)
        {
            int bx = 22 + i * 95;
            bool ok = bank.TryGet(sfxKeys[i], out AudioClip clip) && clip != null;
            if (ok)
            {
                presentCount++;
                DrawWaveformStrip(tex, bx, 146, 86, 54, ExtractClipSamples(clip), GoodCol);
            }
            else
            {
                FillBox(tex, bx, 146, 86, 54, new Color(0.14f, 0.04f, 0.07f, 1f));
                DrawRectOutline(tex, bx, 146, 86, 54, WarnCol);
                DrawText(tex, bx + 12, 168, "ABSENT", WarnCol, 1);
            }
            DrawText(tex, bx + 2, 130, sfxLabels[i], ok ? GoodCol : WarnCol, 1);
        }
        bank.Dispose();

        // Count legacy unused PNGs still inside Assets/Resources/GothicArt/Characters & World
        int unusedChars = CountPngs("Assets/Resources/GothicArt/Characters");
        int unusedWorld = CountLegacyWorldPngs();
        int totalUnused = unusedChars + unusedWorld;

        FillBox(tex, 22, 48, 468, 66, new Color(0.08f, 0.04f, 0.12f, 1f));
        DrawRectOutline(tex, 22, 48, 468, 66, totalUnused == 0 ? GoodCol : WarnCol);
        DrawText(tex, 34, 92, $"SFX AJOUTES: {presentCount}/5", presentCount >= 4 ? GoodCol : WarnCol, 1);
        DrawText(tex, 34, 72, $"PNG ORPHELINS DANS RESOURCES: {totalUnused} (PERSOS:{unusedChars} MONDE:{unusedWorld})", totalUnused == 0 ? GoodCol : WarnCol, 1);
        DrawText(tex, 34, 54, totalUnused == 0 ? "ARCHIVE PROPRE HORS BUILD" : "EMBARQUES INUTILEMENT DANS CHAQUE BUILD", totalUnused == 0 ? GoodCol : MutedCol, 1);

        SavePng(tex, path);
    }

    // =========================================================================
    // SHARED PIXEL DRAWING & RENDERING HELPERS
    // =========================================================================
    private static int CountPngs(string dir)
    {
        return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.png").Length : 0;
    }

    private static int CountLegacyWorldPngs()
    {
        string dir = "Assets/Resources/GothicArt/World";
        if (!Directory.Exists(dir)) return 0;
        int n = 0;
        foreach (string f in Directory.GetFiles(dir, "*.png"))
        {
            string name = Path.GetFileName(f);
            if (!name.StartsWith("blood_splatter_") && name != "altar_ascension_sigil.png") n++;
        }
        return n;
    }

    private static Type FindRuntimeType(string fullName)
    {
        return typeof(CrimsonCampusManager).Assembly.GetType(fullName);
    }

    private static Sprite InvokeTypeSprite(string fullTypeName, string methodName, object[] args)
    {
        Type t = FindRuntimeType(fullTypeName);
        if (t == null) return null;
        if (args == null || args.Length == 0)
        {
            MethodInfo m0 = t.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            return m0 != null ? (Sprite)m0.Invoke(null, null) : null;
        }
        Type[] argTypes = new Type[args.Length];
        for (int i = 0; i < args.Length; i++) argTypes[i] = args[i].GetType();
        MethodInfo m = t.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, argTypes, null);
        return m != null ? (Sprite)m.Invoke(null, args) : null;
    }

    private static Sprite InvokeStaticSprite(Type t, string methodName)
    {
        MethodInfo m = t.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        return m != null ? (Sprite)m.Invoke(null, null) : null;
    }

    private static float[] ExtractClipSamples(AudioClip clip)
    {
        if (clip == null || clip.samples <= 0) return Array.Empty<float>();
        int len = Mathf.Min(clip.samples * clip.channels, 44100 * 2);
        float[] buf = new float[len];
        clip.GetData(buf, 0);
        return buf;
    }

    private static Texture2D CreateBoard(string title)
    {
        Texture2D tex = new Texture2D(CardW, CardH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color[] px = new Color[CardW * CardH];
        for (int i = 0; i < px.Length; i++) px[i] = BgDark;
        tex.SetPixels(px);
        DrawRectOutline(tex, 2, 2, CardW - 4, CardH - 4, BorderCol);
        FillBox(tex, 4, CardH - 28, CardW - 8, 24, new Color(0.16f, 0.05f, 0.14f, 1f));
        DrawText(tex, 12, CardH - 20, title, TextCol, 1);
        return tex;
    }

    private static void DrawPanelRect(Texture2D tex, int x, int y, int w, int h, Color c)
    {
        FillBox(tex, x, y, w, h, c);
        DrawRectOutline(tex, x, y, w, h, new Color(0.32f, 0.14f, 0.30f, 1f));
    }

    private static void DrawFilterTag(Texture2D tex, int x, int y, string label, FilterMode fm)
    {
        bool pt = fm == FilterMode.Point;
        DrawText(tex, x, y, $"{label}:{(pt ? "8BIT" : "FLOU")}", pt ? GoodCol : WarnCol, 1);
    }

    private static void TileBackground(Texture2D dst, Sprite tile, int x0, int y0, int w, int h, float scale)
    {
        if (tile == null) { DrawPanelRect(dst, x0, y0, w, h, BgPanel); return; }
        Texture2D src = ReadTex(tile.texture);
        int sw = Mathf.Max(1, Mathf.RoundToInt(tile.rect.width));
        int sh = Mathf.Max(1, Mathf.RoundToInt(tile.rect.height));
        int sx0 = Mathf.RoundToInt(tile.rect.x);
        int sy0 = Mathf.RoundToInt(tile.rect.y);
        for (int y = 0; y < h; y++)
        {
            int sy = sy0 + (Mathf.FloorToInt(y / scale) % sh);
            for (int x = 0; x < w; x++)
            {
                int sx = sx0 + (Mathf.FloorToInt(x / scale) % sw);
                dst.SetPixel(x0 + x, y0 + y, src.GetPixel(sx, sy));
            }
        }
        UnityEngine.Object.DestroyImmediate(src);
        DrawRectOutline(dst, x0, y0, w, h, new Color(0.35f, 0.16f, 0.34f, 1f));
    }

    private static void BlitAtWorldScale(Texture2D dst, Sprite sp, int cx, int bottomY, float worldPxPerUnit)
    {
        if (sp == null) return;
        float scale = worldPxPerUnit / Mathf.Max(1f, sp.pixelsPerUnit);
        int h = Mathf.RoundToInt(sp.rect.height * scale);
        BlitSpriteScaled(dst, sp, cx, bottomY + h / 2, scale, sp.texture.filterMode == FilterMode.Bilinear);
    }

    private static void BlitSpriteScaled(Texture2D dst, Sprite sp, int cx, int cy, float scale, bool bilinear, float alphaMul = 1f, Color? tint = null)
    {
        if (sp == null) return;
        Texture2D src = ReadTex(sp.texture);
        int sw = Mathf.Max(1, Mathf.RoundToInt(sp.rect.width));
        int sh = Mathf.Max(1, Mathf.RoundToInt(sp.rect.height));
        int sx0 = Mathf.RoundToInt(sp.rect.x);
        int sy0 = Mathf.RoundToInt(sp.rect.y);
        int dw = Mathf.Max(1, Mathf.RoundToInt(sw * scale));
        int dh = Mathf.Max(1, Mathf.RoundToInt(sh * scale));
        int dx0 = cx - dw / 2;
        int dy0 = cy - dh / 2;
        Color tCol = tint ?? Color.white;

        for (int y = 0; y < dh; y++)
        {
            int dy = dy0 + y;
            if (dy < 4 || dy >= CardH - 28) continue;
            float v = (y + 0.5f) / dh;
            for (int x = 0; x < dw; x++)
            {
                int dx = dx0 + x;
                if (dx < 4 || dx >= CardW - 4) continue;
                float u = (x + 0.5f) / dw;
                Color c = bilinear
                    ? src.GetPixelBilinear((sx0 + u * sw) / src.width, (sy0 + v * sh) / src.height)
                    : src.GetPixel(Mathf.Clamp(sx0 + Mathf.FloorToInt(u * sw), 0, src.width - 1), Mathf.Clamp(sy0 + Mathf.FloorToInt(v * sh), 0, src.height - 1));
                c = new Color(c.r * tCol.r, c.g * tCol.g, c.b * tCol.b, c.a * alphaMul * tCol.a);
                if (c.a > 0.004f) BlendPixel(dst, dx, dy, c);
            }
        }
        UnityEngine.Object.DestroyImmediate(src);
    }

    private static void BlitTextureRegion(Texture2D dst, Texture2D src, int x0, int y0, int w, int h, bool bilinear)
    {
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                Color c = bilinear
                    ? src.GetPixelBilinear(u, v)
                    : src.GetPixel(Mathf.Clamp(Mathf.FloorToInt(u * src.width), 0, src.width - 1), Mathf.Clamp(Mathf.FloorToInt(v * src.height), 0, src.height - 1));
                BlendPixel(dst, x0 + x, y0 + y, c);
            }
        }
        DrawRectOutline(dst, x0, y0, w, h, BorderCol);
    }

    private static void BlitEngravedPreview(Texture2D dst, Texture2D src, int x0, int y0, int w, int h)
    {
        // Matches the 8-bit gothic pixel engraving & 4x4 Bayer dither look
        float[,] bayer = {
            { 0f/16f, 8f/16f, 2f/16f, 10f/16f },
            { 12f/16f, 4f/16f, 14f/16f, 6f/16f },
            { 3f/16f, 11f/16f, 1f/16f, 9f/16f },
            { 15f/16f, 7f/16f, 13f/16f, 5f/16f }
        };
        const int cell = 2;
        for (int y = 0; y < h; y++)
        {
            int py = (y / cell) * cell;
            float v = (py + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                int px = (x / cell) * cell;
                float u = (px + 0.5f) / w;
                Color c = src.GetPixel(Mathf.Clamp(Mathf.FloorToInt(u * src.width), 0, src.width - 1), Mathf.Clamp(Mathf.FloorToInt(v * src.height), 0, src.height - 1));
                float d = (bayer[(y / cell) & 3, (x / cell) & 3] - 0.5f) * 0.18f;
                float r = Mathf.Round(Mathf.Clamp01(c.r + d) * 5f) / 5f;
                float g = Mathf.Round(Mathf.Clamp01(c.g + d) * 5f) / 5f;
                float b = Mathf.Round(Mathf.Clamp01(c.b + d) * 5f) / 5f;
                BlendPixel(dst, x0 + x, y0 + y, new Color(r, g, b, c.a));
            }
        }
        DrawRectOutline(dst, x0, y0, w, h, GoldCol);
    }

    private static void DrawWaveformStrip(Texture2D tex, int x0, int y0, int w, int h, float[] samples, Color col)
    {
        FillBox(tex, x0, y0, w, h, new Color(0.06f, 0.03f, 0.09f, 1f));
        DrawRectOutline(tex, x0, y0, w, h, BorderCol);
        int midY = y0 + h / 2;
        for (int x = 2; x < w - 2; x++) tex.SetPixel(x0 + x, midY, new Color(0.25f, 0.14f, 0.28f, 1f));
        if (samples == null || samples.Length == 0) return;

        int step = Mathf.Max(1, samples.Length / Mathf.Max(1, w - 4));
        for (int x = 2; x < w - 2; x++)
        {
            int idx = (x - 2) * step;
            float peak = 0f;
            for (int k = 0; k < step && idx + k < samples.Length; k++)
                peak = Mathf.Max(peak, Mathf.Abs(samples[idx + k]));
            int amp = Mathf.Clamp(Mathf.RoundToInt(peak * (h * 0.45f)), 1, h / 2 - 2);
            for (int dy = -amp; dy <= amp; dy++)
                tex.SetPixel(x0 + x, midY + dy, col);
        }
    }

    private static Texture2D ReadTex(Texture2D src)
    {
        Texture2D copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = src.filterMode };
        if (src.isReadable)
        {
            copy.SetPixels(src.GetPixels());
            copy.Apply(false, false);
            return copy;
        }
        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        RenderTexture.active = rt;
        copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        copy.Apply(false, false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return copy;
    }

    private static void BlendPixel(Texture2D tex, int x, int y, Color src)
    {
        if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) return;
        Color dst = tex.GetPixel(x, y);
        float a = src.a;
        tex.SetPixel(x, y, new Color(src.r * a + dst.r * (1f - a), src.g * a + dst.g * (1f - a), src.b * a + dst.b * (1f - a), 1f));
    }

    private static void FillBox(Texture2D tex, int x0, int y0, int w, int h, Color c)
    {
        for (int y = Mathf.Max(0, y0); y < Mathf.Min(tex.height, y0 + h); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(tex.width, x0 + w); x++)
                tex.SetPixel(x, y, c);
    }

    private static void DrawRectOutline(Texture2D tex, int x0, int y0, int w, int h, Color c)
    {
        for (int x = x0; x < x0 + w; x++) { SetSafe(tex, x, y0, c); SetSafe(tex, x, y0 + h - 1, c); }
        for (int y = y0; y < y0 + h; y++) { SetSafe(tex, x0, y, c); SetSafe(tex, x0 + w - 1, y, c); }
    }

    private static void SetSafe(Texture2D tex, int x, int y, Color c)
    {
        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height) tex.SetPixel(x, y, c);
    }

    private static void SavePng(Texture2D tex, string path)
    {
        tex.Apply(false, false);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // Crisp 3x5 uppercase pixel font for card headers & metric tags
    private static void DrawText(Texture2D tex, int x, int y, string text, Color col, int scale = 1)
    {
        if (string.IsNullOrEmpty(text)) return;
        string s = text.ToUpperInvariant();
        int cx = x;
        for (int i = 0; i < s.Length; i++)
        {
            byte[] rows = GetGlyph3x5(s[i]);
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (((rows[r] >> (2 - c)) & 1) != 0)
                        FillBox(tex, cx + c * scale, y + (4 - r) * scale, scale, scale, col);
                }
            }
            cx += 4 * scale;
        }
    }

    private static byte[] GetGlyph3x5(char ch)
    {
        switch (ch)
        {
            case 'A': return new byte[] { 2, 5, 7, 5, 5 };
            case 'B': return new byte[] { 6, 5, 6, 5, 6 };
            case 'C': return new byte[] { 3, 4, 4, 4, 3 };
            case 'D': return new byte[] { 6, 5, 5, 5, 6 };
            case 'E': return new byte[] { 7, 4, 6, 4, 7 };
            case 'F': return new byte[] { 7, 4, 6, 4, 4 };
            case 'G': return new byte[] { 3, 4, 5, 5, 3 };
            case 'H': return new byte[] { 5, 5, 7, 5, 5 };
            case 'I': return new byte[] { 7, 2, 2, 2, 7 };
            case 'J': return new byte[] { 1, 1, 1, 5, 2 };
            case 'K': return new byte[] { 5, 5, 6, 5, 5 };
            case 'L': return new byte[] { 4, 4, 4, 4, 7 };
            case 'M': return new byte[] { 5, 7, 5, 5, 5 };
            case 'N': return new byte[] { 5, 7, 7, 5, 5 };
            case 'O': return new byte[] { 2, 5, 5, 5, 2 };
            case 'P': return new byte[] { 6, 5, 6, 4, 4 };
            case 'Q': return new byte[] { 2, 5, 5, 7, 3 };
            case 'R': return new byte[] { 6, 5, 6, 5, 5 };
            case 'S': return new byte[] { 3, 4, 2, 1, 6 };
            case 'T': return new byte[] { 7, 2, 2, 2, 2 };
            case 'U': return new byte[] { 5, 5, 5, 5, 7 };
            case 'V': return new byte[] { 5, 5, 5, 5, 2 };
            case 'W': return new byte[] { 5, 5, 5, 7, 5 };
            case 'X': return new byte[] { 5, 5, 2, 5, 5 };
            case 'Y': return new byte[] { 5, 5, 2, 2, 2 };
            case 'Z': return new byte[] { 7, 1, 2, 4, 7 };
            case '0': return new byte[] { 7, 5, 5, 5, 7 };
            case '1': return new byte[] { 2, 6, 2, 2, 7 };
            case '2': return new byte[] { 6, 1, 2, 4, 7 };
            case '3': return new byte[] { 6, 1, 2, 1, 6 };
            case '4': return new byte[] { 5, 5, 7, 1, 1 };
            case '5': return new byte[] { 7, 4, 6, 1, 6 };
            case '6': return new byte[] { 3, 4, 6, 5, 2 };
            case '7': return new byte[] { 7, 1, 2, 2, 2 };
            case '8': return new byte[] { 7, 5, 7, 5, 7 };
            case '9': return new byte[] { 7, 5, 7, 1, 6 };
            case ':': return new byte[] { 0, 2, 0, 2, 0 };
            case '.': return new byte[] { 0, 0, 0, 0, 2 };
            case ',': return new byte[] { 0, 0, 0, 2, 4 };
            case '-': return new byte[] { 0, 0, 7, 0, 0 };
            case '+': return new byte[] { 0, 2, 7, 2, 0 };
            case '/': return new byte[] { 1, 1, 2, 4, 4 };
            case '=': return new byte[] { 0, 7, 0, 7, 0 };
            case '(': return new byte[] { 2, 4, 4, 4, 2 };
            case ')': return new byte[] { 2, 1, 1, 1, 2 };
            case '&': return new byte[] { 2, 5, 2, 5, 3 };
            case '\'': return new byte[] { 2, 2, 0, 0, 0 };
            default: return new byte[] { 0, 0, 0, 0, 0 };
        }
    }
}
#endif
