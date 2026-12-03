#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Enregistreur headless batchmode (780x540 @ 15fps, 120 frames = 8s) du graphe
/// araignee 8-bit et des cartes d'amelioration simplifiees.
/// Utilise directement HudSpiderChartRenderer, SpiderStatsSnapshot, PixelSpriteFactory
/// et les polices gothiques du jeu.
/// </summary>
public static partial class SpiderChartDemoRecorder
{
    private const int Width = 780;
    private const int Height = 540;
    private const float Fps = 15f;
    private const int TotalFrames = 120;

    private struct CardView
    {
        public GameObject Root;
        public SpriteRenderer BgSr;
        public SpriteRenderer StripeSr;
        public SpriteRenderer IconSr;
        public TextMesh TitleTm;
        public SpriteRenderer[] SegSrs;
        public SpriteRenderer[] BadgeBgSrs;
        public SpriteRenderer[] BadgeIconSrs;
        public TextMesh[] BadgeTms;
        public SpriteRenderer BtnSr;
        public TextMesh BtnTm;
        public float TopY;
        public float CardH;
    }

    private struct AxisView
    {
        public SpriteRenderer IconSr;
        public TextMesh LabelTm;
        public TextMesh ValTm;
    }

    private struct StudentActor
    {
        public SpriteRenderer Sr;
        public SpriteRenderer HeartSr;
        public float X, Y;
        public float BaseAngle, Dist, Seed;
        public GirlArchetype Archetype;
        public int Variant;
    }

    public static void Record(string outDir)
    {
        string framesDir = Path.Combine(outDir, "frames");
        Directory.CreateDirectory(framesDir);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("SpiderDemoCam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Height * 0.5f;
        cam.aspect = Width / (float)Height;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = GameCatalog.Hex("#09040e");
        cam.transform.position = new Vector3(0f, 0f, -10f);

        Font displayFont = PixelSpriteFactory.GetGothicFont("Almendra-Bold");
        Font bodyBoldFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold") ?? displayFont;
        Font bodyFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-SemiBold") ?? bodyBoldFont;

        Texture2D whiteTex = MakeSolidTex(Color.white);
        Sprite whiteSp = ToSprite(whiteTex);
        Sprite circleRingSp = ToSprite(BuildRingTex(128));
        Sprite softGlowSp = ToSprite(BuildGlowTex(96));

        // 1. Decor campus gothique a gauche (x = 0..412)
        BuildCampusBackdrop(whiteSp, softGlowSp);

        // Vampire + Aura dynamique au centre gauche (cx = 205, cy = 278)
        float vampCx = 205f;
        float vampCy = 278f;
        SpriteRenderer auraGlowSr = MakeQuad("AuraGlow", softGlowSp, vampCx - 64f, vampCy - 64f, 128f, 128f, new Color(0.84f, 0.20f, 0.56f, 0.24f), 10);
        SpriteRenderer auraRingSr = MakeQuad("AuraRing", circleRingSp, vampCx - 58f, vampCy - 58f, 116f, 116f, new Color(0.95f, 0.44f, 0.72f, 0.80f), 12);
        SpriteRenderer vampSr = MakeQuad("Vampire", PixelSpriteFactory.GetVampireSprite(false, false, false, false, false, false, 0, 0, false), vampCx - 24f, vampCy - 30f, 48f, 60f, Color.white, 20);

        TextMesh floatFxTm = MakeText("FloatFx", displayFont, 15, TextAnchor.MiddleCenter, GameCatalog.Hex("#fde047"), vampCx, vampCy - 52f, 35);
        floatFxTm.text = "";

        // Etudiantes sur le campus (apparaissent & se rapprochent avec rep_party / rep_lure)
        var students = CreateStudents(vampCx, vampCy);

        // Banniere titre compacte en haut a gauche
        MakeQuad("LeftTitleBg", whiteSp, 12f, 12f, 386f, 34f, new Color(0.08f, 0.025f, 0.11f, 0.90f), 30);
        MakeQuad("LeftTitleRim", whiteSp, 12f, 12f, 386f, 2f, GameCatalog.Hex("#c41230"), 31);
        MakeQuad("LeftTitleIc", ToSprite(PixelSpriteFactory.GetUiIcon("stat_aura")), 20f, 20f, 18f, 18f, Color.white, 32);
        TextMesh leftBannerTm = MakeText("LeftTitleTxt", displayFont, 14, TextAnchor.MiddleLeft, GameCatalog.Hex("#f5e6e8"), 44f, 29f, 32);
        leftBannerTm.text = "CRIMSON CAMPUS  -  GRAPHE ARAIGNEE";

        // 2. Panneau Grimoire a droite (x = 412, y = 8, w = 360, h = 524)
        float px = 412f;
        float py = 8f;
        float pw = 360f;
        float ph = 524f;

        MakeQuad("PanelBg", whiteSp, px, py, pw, ph, new Color(0.07f, 0.02f, 0.09f, 0.96f), 40);
        DrawBoxBorder("PanelBorder", whiteSp, px, py, pw, ph, GameCatalog.Hex("#7a1632"), 2f, 41);

        // Onglets principaux
        MakeQuad("Tab0", whiteSp, px + 8f, py + 8f, 152f, 26f, GameCatalog.Hex("#8f0d24"), 42);
        DrawBoxBorder("Tab0B", whiteSp, px + 8f, py + 8f, 152f, 26f, GameCatalog.Hex("#e11d48"), 1f, 43);
        MakeText("Tab0Txt", displayFont, 13, TextAnchor.MiddleCenter, Color.white, px + 84f, py + 21f, 44).text = "BOUTIQUE";

        MakeQuad("Tab1", whiteSp, px + 165f, py + 8f, 152f, 26f, new Color(0.14f, 0.06f, 0.17f, 0.94f), 42);
        DrawBoxBorder("Tab1B", whiteSp, px + 165f, py + 8f, 152f, 26f, new Color(0.36f, 0.16f, 0.34f, 0.9f), 1f, 43);
        MakeText("Tab1Txt", displayFont, 13, TextAnchor.MiddleCenter, GameCatalog.Hex("#b8a3b4"), px + 241f, py + 21f, 44).text = "ETERNEL";

        MakeQuad("CloseBtn", whiteSp, px + pw - 36f, py + 8f, 28f, 26f, new Color(0.14f, 0.06f, 0.17f, 0.94f), 42);
        MakeText("CloseTxt", displayFont, 13, TextAnchor.MiddleCenter, GameCatalog.Hex("#d4b4be"), px + pw - 22f, py + 21f, 44).text = "X";

        // Barre des 3 monnaies
        float cyBar = py + 39f;
        MakeQuad("ResBar", whiteSp, px + 8f, cyBar, pw - 16f, 36f, new Color(0.11f, 0.035f, 0.13f, 0.94f), 42);
        DrawBoxBorder("ResBarB", whiteSp, px + 8f, cyBar, pw - 16f, 36f, new Color(0.45f, 0.14f, 0.28f, 0.7f), 1f, 43);
        MakeQuad("ResBloodHl", whiteSp, px + 9f, cyBar + 34f, 112f, 2f, GameCatalog.Hex("#ff6b8b"), 44);

        MakeQuad("CurBloodIc", ToSprite(PixelSpriteFactory.GetUiIcon("blood")), px + 14f, cyBar + 10f, 16f, 16f, Color.white, 44);
        MakeText("CurBloodLbl", bodyBoldFont, 9, TextAnchor.MiddleLeft, GameCatalog.Hex("#ff8095"), px + 34f, cyBar + 11f, 44).text = "SANG (Run)";
        TextMesh bloodValTm = MakeText("CurBloodVal", displayFont, 13, TextAnchor.MiddleLeft, GameCatalog.Hex("#ff8095"), px + 34f, cyBar + 25f, 44);

        MakeQuad("CurCharmIc", ToSprite(PixelSpriteFactory.GetUiIcon("star")), px + 132f, cyBar + 10f, 16f, 16f, Color.white, 44);
        MakeText("CurCharmLbl", bodyBoldFont, 9, TextAnchor.MiddleLeft, GameCatalog.Hex("#d4b4be"), px + 152f, cyBar + 11f, 44).text = "CHARME";
        TextMesh charmValTm = MakeText("CurCharmVal", displayFont, 13, TextAnchor.MiddleLeft, GameCatalog.Hex("#e8d5dc"), px + 152f, cyBar + 25f, 44);

        MakeQuad("CurRoseIc", ToSprite(PixelSpriteFactory.GetUiIcon("prestige")), px + 244f, cyBar + 10f, 16f, 16f, Color.white, 44);
        MakeText("CurRoseLbl", bodyBoldFont, 9, TextAnchor.MiddleLeft, GameCatalog.Hex("#f2cc72"), px + 264f, cyBar + 11f, 44).text = "ROSES";
        MakeText("CurRoseVal", displayFont, 13, TextAnchor.MiddleLeft, GameCatalog.Hex("#f2cc72"), px + 264f, cyBar + 25f, 44).text = "0";

        // 3. Carte Graphe Araignee Epinglee (y = 87..275, h = 188)
        float sx = px + 8f;
        float sy = py + 79f;
        float sw = pw - 16f;
        float sh = 188f;

        MakeQuad("SpiderBg", whiteSp, sx, sy, sw, sh, new Color(0.10f, 0.03f, 0.12f, 0.96f), 45);
        DrawBoxBorder("SpiderBorder", whiteSp, sx, sy, sw, sh, new Color(0.55f, 0.16f, 0.34f, 0.85f), 1f, 46);
        SpriteRenderer spiderStripeSr = MakeQuad("SpiderStripe", whiteSp, sx + 2f, sy + 3f, 3f, sh - 6f, GameCatalog.Hex("#e11d48"), 47);

        MakeQuad("SpiderHdrIc", ToSprite(PixelSpriteFactory.GetUiIcon("stat_aura")), sx + 10f, sy + 5f, 14f, 14f, Color.white, 48);
        TextMesh spiderHdrTm = MakeText("SpiderHdrTxt", bodyBoldFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#f2e2e4"), sx + 28f, sy + 12f, 48);
        MakeText("SpiderToggle", bodyBoldFont, 11, TextAnchor.MiddleRight, GameCatalog.Hex("#d4b4be"), sx + sw - 8f, sy + 12f, 48).text = "[-]";
        MakeQuad("SpiderDiv", whiteSp, sx + 8f, sy + 23f, sw - 16f, 1f, new Color(0.55f, 0.16f, 0.34f, 0.50f), 47);

        float spiderCx = sx + sw * 0.5f;
        float spiderCy = sy + 95f;
        float hexSize = 104f;

        // SpriteRenderer pour la VRAIE texture 144x144 de HudSpiderChartRenderer !
        float[] initNorms = { 0.25f, 0.25f, 0.25f, 0.25f, 0.25f, 0.25f };
        Texture2D radarTex = HudSpiderChartRenderer.GetOrRenderTexture(initNorms, initNorms, false, 0f);
        Sprite radarSp = ToSprite(radarTex);
        SpriteRenderer radarSr = MakeQuad("SpiderRadarTex", radarSp, spiderCx - hexSize * 0.5f, spiderCy - hexSize * 0.5f, hexSize, hexSize, Color.white, 48);

        // 6 sommets (icones 8-bit + labels + valeurs)
        AxisView[] axisViews = CreateSpiderAxisViews(sx, sy, sw, spiderCx, spiderCy, hexSize, bodyFont, bodyBoldFont);

        // Legende en bas du graphe araignee
        float legY = sy + sh - 15f;
        MakeQuad("LegBase", whiteSp, sx + 52f, legY + 3f, 8f, 8f, new Color(0.84f, 0.88f, 0.96f, 0.95f), 48);
        MakeText("LegBaseT", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#cbd5e1"), sx + 63f, legY + 7f, 48).text = "Base";
        MakeQuad("LegCur", whiteSp, sx + 122f, legY + 3f, 8f, 8f, GameCatalog.Hex("#ff4d7d"), 48);
        MakeText("LegCurT", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#fda4af"), sx + 133f, legY + 7f, 48).text = "Actuel";
        SpriteRenderer legPrevSw = MakeQuad("LegPrev", whiteSp, sx + 204f, legY + 3f, 8f, 8f, GameCatalog.Hex("#fde047"), 48);
        TextMesh legPrevTm = MakeText("LegPrevT", bodyBoldFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#fde047"), sx + 215f, legY + 7f, 48);
        legPrevTm.text = "+Gain";

        // 4. Sous-onglets + Barre Rang compacte + 4 cartes simplifiees
        float subY = sy + sh + 5f;
        SpriteRenderer sub0Sr = MakeQuad("Sub0", whiteSp, sx, subY, 112f, 22f, GameCatalog.Hex("#8f0d24"), 46);
        MakeText("Sub0T", displayFont, 11, TextAnchor.MiddleCenter, Color.white, sx + 56f, subY + 11f, 48).text = "POUVOIRS";
        MakeQuad("Sub1", whiteSp, sx + 116f, subY, 112f, 22f, new Color(0.14f, 0.06f, 0.17f, 0.94f), 46);
        MakeText("Sub1T", displayFont, 11, TextAnchor.MiddleCenter, GameCatalog.Hex("#c4b5c8"), sx + 172f, subY + 11f, 48).text = "SUPER";
        SpriteRenderer sub2Sr = MakeQuad("Sub2", whiteSp, sx + 232f, subY, 112f, 22f, new Color(0.14f, 0.06f, 0.17f, 0.94f), 46);
        MakeText("Sub2T", displayFont, 11, TextAnchor.MiddleCenter, GameCatalog.Hex("#c4b5c8"), sx + 288f, subY + 11f, 48).text = "LOOK";

        // Barre de Rang compacte
        float rankY = subY + 26f;
        MakeQuad("RankCard", whiteSp, sx, rankY, sw, 32f, new Color(0.10f, 0.03f, 0.12f, 0.94f), 46);
        MakeQuad("RankStripe", whiteSp, sx + 2f, rankY + 3f, 3f, 26f, GameCatalog.Hex("#f43f5e"), 47);
        MakeQuad("RankIc", ToSprite(PixelSpriteFactory.GetUiIcon("threat")), sx + 9f, rankY + 4f, 13f, 13f, Color.white, 48);
        TextMesh rankTitleTm = MakeText("RankTitle", displayFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#f43f5e"), sx + 26f, rankY + 10f, 48);
        TextMesh rankCntTm = MakeText("RankCnt", displayFont, 11, TextAnchor.MiddleRight, GameCatalog.Hex("#fb923c"), sx + sw - 8f, rankY + 10f, 48);
        SpriteRenderer[] rankSegs = new SpriteRenderer[7];
        float rSegW = (sw - 18f - 12f) / 7f;
        for (int i = 0; i < 7; i++)
            rankSegs[i] = MakeQuad("RSeg_" + i, whiteSp, sx + 9f + i * (rSegW + 2f), rankY + 20f, rSegW, 7f, new Color(0.22f, 0.12f, 0.24f, 0.8f), 48);

        // 4 Cartes d'ameliorations simplifiees
        float cardsStartY = rankY + 36f;
        CardView[] cardViews = new CardView[4];
        for (int i = 0; i < 4; i++)
            cardViews[i] = CreateCardView(i, sx, cardsStartY + i * 47f, sw, 43f, whiteSp, displayFont, bodyBoldFont);

        // Curseur pixel-art 8-bit dore qui survole et clique les cartes
        Sprite cursorSp = ToSprite(BuildCursorTex());
        SpriteRenderer cursorSr = MakeQuad("Cursor", cursorSp, 500f, 360f, 16f, 20f, Color.white, 90);
        SpriteRenderer clickRingSr = MakeQuad("ClickRing", circleRingSp, 500f, 360f, 24f, 24f, Color.clear, 89);

        // Etat de simulation
        SaveState state = new SaveState();
        state.EnsureValid();
        state.blood = 4500.0;

        float[] dispNorms = { 0.25f, 0.25f, 0.25f, 0.25f, 0.25f, 0.25f };
        float[] prevNorms = new float[6];

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        var outTex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

        float dt = 1f / Fps;
        float floatTimer = 0f;
        float clickFlash = 0f;
        float curX = sx + sw * 0.5f;
        float curY = cardsStartY + 18f;

        // Plan d'animation 8 secondes (120 frames)
        for (int frame = 0; frame < TotalFrames; frame++)
        {
            float t = frame * dt;
            bool showLookTab = frame >= 86;
            string hoveredId = null;
            string hoveredName = null;
            int hoveredSlot = -1;

            // Evenements d'achat & survol scenarises
            if (frame >= 14 && frame < 40)
            {
                hoveredId = "rep_boots";
                hoveredName = "Pas de l'Ombre";
                hoveredSlot = 0;
                if (frame == 28 || frame == 35)
                {
                    state.repBoots++;
                    state.blood -= 100 * state.repBoots;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "+15% VITESSE  +AURA";
                    floatFxTm.color = GameCatalog.Hex("#5eead4");
                }
            }
            else if (frame >= 40 && frame < 56)
            {
                hoveredId = "rep_party";
                hoveredName = "Soiree Etudiante";
                hoveredSlot = 1;
                if (frame == 48 || frame == 53)
                {
                    state.repParty++;
                    state.blood -= 140 * state.repParty;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "+4 ETUDIANTES  SPAWN+";
                    floatFxTm.color = GameCatalog.Hex("#fb7185");
                }
            }
            else if (frame >= 56 && frame < 71)
            {
                hoveredId = "rep_lure";
                hoveredName = "Appel Nocturne";
                hoveredSlot = 2;
                if (frame == 63 || frame == 68)
                {
                    state.repLure++;
                    state.blood -= 160 * state.repLure;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "ATTRACTION +20% !";
                    floatFxTm.color = GameCatalog.Hex("#f9a8d4");
                }
            }
            else if (frame >= 71 && frame < 86)
            {
                hoveredId = "rep_glamour";
                hoveredName = "Eclat Glamour";
                hoveredSlot = 3;
                if (frame == 77 || frame == 81 || frame == 84)
                {
                    state.repGlamour++;
                    state.blood -= 80 * state.repGlamour;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "+10% SANG  +2 CHARME";
                    floatFxTm.color = GameCatalog.Hex("#ff6b8b");
                }
            }
            else if (frame >= 86 && frame < 97)
            {
                hoveredId = "hair";
                hoveredName = "Coiffure Tenebreuse";
                hoveredSlot = 0;
                if (frame == 93 && !state.upgrades.Contains("hair"))
                {
                    state.upgrades.Add("hair");
                    state.blood -= 45;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "+25% PUISS. AURA  +SANG";
                    floatFxTm.color = GameCatalog.Hex("#f472b6");
                }
            }
            else if (frame >= 97 && frame < 107)
            {
                hoveredId = "eyes";
                hoveredName = "Regard Rubis";
                hoveredSlot = 1;
                if (frame == 103 && !state.upgrades.Contains("eyes"))
                {
                    state.upgrades.Add("eyes");
                    state.blood -= 350;
                    clickFlash = 1f;
                    floatTimer = 1.0f;
                    floatFxTm.text = "REGARD RUBIS ACQUIS !";
                    floatFxTm.color = GameCatalog.Hex("#fde047");
                }
            }

            // Calcul reel des stats + interpolation douce des 6 sommets
            SpiderStatsSnapshot curSnap = SpiderStatsSnapshot.Compute(state, 4, null);
            SpiderStatsSnapshot prevSnap = string.IsNullOrEmpty(hoveredId)
                ? curSnap
                : SpiderStatsSnapshot.Compute(state, 4, hoveredId);

            bool hasRealPreview = false;
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                float target = curSnap.GetNorm(i);
                dispNorms[i] = frame == 0 ? target : Mathf.Lerp(dispNorms[i], target, Mathf.Min(1f, dt * 10f));
                prevNorms[i] = prevSnap.GetNorm(i);
                if (prevNorms[i] > curSnap.GetNorm(i) + 0.002f) hasRealPreview = true;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            HudSpiderChartRenderer.GetOrRenderTexture(dispNorms, prevNorms, hasRealPreview, pulse);

            // Mise a jour en-tete & monnaies
            bloodValTm.text = GameCatalog.FormatNumber(Math.Max(0, state.blood));
            charmValTm.text = CrimsonBalance.CalcAllure(state).ToString();

            spiderHdrTm.text = hasRealPreview
                ? "APERCU : " + hoveredName
                : "GRAPHE AMELIORATIONS";
            spiderHdrTm.color = hasRealPreview ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f2e2e4");
            spiderStripeSr.color = hasRealPreview ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#e11d48");
            legPrevSw.color = hasRealPreview ? GameCatalog.Hex("#fde047") : new Color(0.85f, 0.72f, 0.34f, 0.65f);
            legPrevTm.color = legPrevSw.color;

            // Mise a jour des 6 sommets (icones + gains vs base + delta or)
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                string valTxt = curSnap.FormatGainShort(i);
                string deltaTxt = hasRealPreview ? curSnap.FormatDeltaShort(i, prevSnap) : null;
                bool boosted = !string.IsNullOrEmpty(deltaTxt);
                bool aboveBase = curSnap.IsAboveBase(i);
                Color axisCol = HudSpiderChartRenderer.GetAxisColor(i);

                axisViews[i].LabelTm.color = boosted ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#d4b4be");
                axisViews[i].ValTm.text = boosted ? $"{valTxt} {deltaTxt}" : valTxt;
                axisViews[i].ValTm.color = boosted
                    ? GameCatalog.Hex("#fde047")
                    : (aboveBase ? axisCol : GameCatalog.Hex("#94a3b8"));
                float sc = boosted ? (1.14f + 0.06f * pulse) : 1f;
                float iconS = 15f * sc;
                float origW = axisViews[i].IconSr.sprite != null ? axisViews[i].IconSr.sprite.bounds.size.x : 16f;
                axisViews[i].IconSr.transform.localScale = new Vector3(iconS / origW, iconS / origW, 1f);
            }

            // Sous-onglets & Rang
            sub0Sr.color = showLookTab ? new Color(0.14f, 0.06f, 0.17f, 0.94f) : GameCatalog.Hex("#8f0d24");
            sub2Sr.color = showLookTab ? GameCatalog.Hex("#8f0d24") : new Color(0.14f, 0.06f, 0.17f, 0.94f);

            int rank = CrimsonBalance.CalcVampireRank(state);
            int prog = CrimsonBalance.CalcRankProgressCount(state);
            Color rAccent = CrimsonBalance.GetRankAccentColor(rank);
            rankTitleTm.text = $"RANG {rank}  ->  RANG {rank + 1}";
            rankTitleTm.color = rAccent;
            rankCntTm.text = $"{prog}/7";
            for (int i = 0; i < 7; i++)
                rankSegs[i].color = i < prog ? rAccent : new Color(0.22f, 0.12f, 0.24f, 0.8f);

            // Cartes d'ameliorations
            UpdateCards(cardViews, state, showLookTab, hoveredSlot);

            // Curseur anime (masque quand aucun survol pour garder le graphe 100% net)
            float targetCurX = hoveredSlot >= 0 ? (sx + sw - 54f) : (sx + sw - 26f);
            float targetCurY = hoveredSlot >= 0 ? (cardViews[hoveredSlot].TopY + 22f) : (cardsStartY + 18f);
            curX = Mathf.Lerp(curX, targetCurX, Mathf.Min(1f, dt * 12f));
            curY = Mathf.Lerp(curY, targetCurY, Mathf.Min(1f, dt * 12f));
            PositionQuad(cursorSr, curX, curY, 16f, 20f);
            cursorSr.color = hoveredSlot >= 0 ? Color.white : Color.clear;

            clickFlash = Mathf.Max(0f, clickFlash - dt * 3.5f);
            if (clickFlash > 0.02f)
            {
                float ringS = 14f + (1f - clickFlash) * 26f;
                PositionQuad(clickRingSr, curX - ringS * 0.5f + 4f, curY - ringS * 0.5f + 4f, ringS, ringS);
                clickRingSr.color = new Color(0.99f, 0.88f, 0.28f, clickFlash * 0.9f);
            }
            else
            {
                clickRingSr.color = Color.clear;
            }

            // Scene campus a gauche : aura + vampire + etudiantes reagissent en direct !
            float auraScale = (curSnap.AuraRadius / 2.9f);
            float auraDiam = 112f * auraScale * (1f + 0.03f * Mathf.Sin(t * 4f));
            PositionQuad(auraRingSr, vampCx - auraDiam * 0.5f, vampCy - auraDiam * 0.5f, auraDiam, auraDiam);
            PositionQuad(auraGlowSr, vampCx - auraDiam * 0.56f, vampCy - auraDiam * 0.56f, auraDiam * 1.12f, auraDiam * 1.12f);

            int walkFrame = Mathf.FloorToInt(t * (6f * curSnap.SpeedMult)) % 4;
            vampSr.sprite = PixelSpriteFactory.GetVampireSprite(
                state.upgrades.Contains("hair"),
                state.upgrades.Contains("eyes"),
                false, false, false, false,
                0, walkFrame, false);

            int visibleStudents = Mathf.Min(students.Length, 4 + state.repParty * 2);
            float lurePull = state.repLure > 0 ? Mathf.Clamp01((frame - 63) / 45f) * 0.45f : 0f;
            for (int i = 0; i < students.Length; i++)
            {
                bool vis = i < visibleStudents;
                students[i].Sr.enabled = vis;
                students[i].HeartSr.enabled = vis && (lurePull > 0.08f || i < 2);
                if (!vis) continue;

                float ang = students[i].BaseAngle + t * (0.35f + (i % 3) * 0.12f);
                float dist = students[i].Dist * (1f - lurePull);
                float gx = vampCx + Mathf.Cos(ang) * dist;
                float gy = vampCy + Mathf.Sin(ang) * dist * 0.82f;
                PositionQuad(students[i].Sr, gx - 16f, gy - 22f, 32f, 44f);
                students[i].Sr.sprite = PixelSpriteFactory.GetGirlSprite(students[i].Archetype, lurePull > 0.1f, 0, Mathf.FloorToInt(t * 7f + i) % 4, students[i].Variant);
                PositionQuad(students[i].HeartSr, gx - 6f, gy - 32f + Mathf.Sin(t * 6f + i) * 2f, 12f, 12f);
            }

            if (floatTimer > 0f)
            {
                floatTimer = Mathf.Max(0f, floatTimer - dt * 1.2f);
                float fy = vampCy - 56f - (1f - floatTimer) * 28f;
                SetTextPos(floatFxTm, vampCx, fy);
                Color fc = floatFxTm.color;
                fc.a = Mathf.Clamp01(floatTimer * 1.6f);
                floatFxTm.color = fc;
            }
            else
            {
                floatFxTm.text = "";
            }

            // Rendu frame PNG
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            outTex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            outTex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;

            File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frame:D3}.png"), outTex.EncodeToPNG());
        }

        rt.Release();
    }
}
#endif
