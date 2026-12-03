#if UNITY_EDITOR
using System;
using UnityEngine;
using CrimsonCampus;

public static partial class SpiderChartDemoRecorder
{
    private static void BuildCampusBackdrop(Sprite whiteSp, Sprite glowSp)
    {
        // Sol dallage gothique violet sombre + allees
        MakeQuad("CampusBase", whiteSp, 0f, 0f, 412f, Height, GameCatalog.Hex("#130a1c"), 0);
        Color tileAlt = GameCatalog.Hex("#1a0f26");
        for (int ty = 0; ty < Height; ty += 28)
        {
            for (int tx = 0; tx < 412; tx += 28)
            {
                if (((tx / 28) + (ty / 28)) % 2 == 0)
                    MakeQuad($"Tile_{tx}_{ty}", whiteSp, tx, ty, 27f, 27f, tileAlt, 1);
            }
        }
        // Allee centrale vers l'autel
        MakeQuad("PathV", whiteSp, 180f, 0f, 50f, Height, new Color(0.22f, 0.10f, 0.24f, 0.55f), 2);
        MakeQuad("PathH", whiteSp, 0f, 254f, 412f, 48f, new Color(0.22f, 0.10f, 0.24f, 0.55f), 2);
        // Autel cramoisi au nord du campus
        MakeQuad("AltarGlow", glowSp, 165f, 70f, 80f, 80f, new Color(0.90f, 0.12f, 0.28f, 0.28f), 3);
        MakeQuad("AltarIc", ToSprite(PixelSpriteFactory.GetUiIcon("altar")), 189f, 94f, 32f, 32f, Color.white, 5);
    }

    private static StudentActor[] CreateStudents(float cx, float cy)
    {
        var arr = new StudentActor[10];
        Sprite heartSp = ToSprite(PixelSpriteFactory.GetUiIcon("heart"));
        for (int i = 0; i < arr.Length; i++)
        {
            GirlArchetype g = GameCatalog.GirlTypes[i % Math.Min(5, GameCatalog.GirlTypes.Length)];
            int varId = GirlDiversity.PickDiverseVariant(i);
            arr[i] = new StudentActor
            {
                Archetype = g,
                Variant = varId,
                BaseAngle = i * (Mathf.PI * 2f / arr.Length) + 0.3f,
                Dist = 92f + (i % 3) * 26f,
                Seed = i * 1.7f,
                Sr = MakeQuad("Girl_" + i, PixelSpriteFactory.GetGirlSprite(g, false, 0, 0, varId), cx, cy, 32f, 44f, Color.white, 18),
                HeartSr = MakeQuad("GHeart_" + i, heartSp, cx, cy, 12f, 12f, Color.white, 19)
            };
        }
        return arr;
    }

    private static AxisView[] CreateSpiderAxisViews(float sx, float sy, float sw, float cx, float cy, float hexSize, Font bodyFont, Font bodyBoldFont)
    {
        var views = new AxisView[SpiderStatsSnapshot.AxisCount];
        float topY = sy + 33f;
        float botY = cy + hexSize * 0.5f + 10f;
        float leftEdge = sx + 8f;
        float rightEdge = sx + sw - 8f;
        float hexLeft = cx - hexSize * 0.5f;
        float hexRight = cx + hexSize * 0.5f;
        float sideTopY = cy - hexSize * 0.24f;
        float sideBotY = cy + hexSize * 0.24f;

        // 0: Vitesse (Haut)
        views[0] = new AxisView
        {
            IconSr = MakeQuad("AxIc0", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(0))), cx - 56f, topY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl0", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#d4b4be"), cx - 37f, topY, 50),
            ValTm = MakeText("AxVal0", bodyBoldFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#94a3b8"), cx + 4f, topY, 50)
        };
        views[0].LabelTm.text = "Vitesse";

        // 3: Sang x (Bas)
        views[3] = new AxisView
        {
            IconSr = MakeQuad("AxIc3", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(3))), cx - 54f, botY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl3", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#d4b4be"), cx - 35f, botY, 50),
            ValTm = MakeText("AxVal3", bodyBoldFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#94a3b8"), cx + 4f, botY, 50)
        };
        views[3].LabelTm.text = "Sang x";

        // 5: Attraction (Haut-Gauche)
        views[5] = new AxisView
        {
            IconSr = MakeQuad("AxIc5", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(5))), hexLeft - 18f, sideTopY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl5", bodyFont, 10, TextAnchor.MiddleRight, GameCatalog.Hex("#d4b4be"), hexLeft - 22f, sideTopY - 6f, 50),
            ValTm = MakeText("AxVal5", bodyBoldFont, 11, TextAnchor.MiddleRight, GameCatalog.Hex("#94a3b8"), hexLeft - 22f, sideTopY + 7f, 50)
        };
        views[5].LabelTm.text = "Attraction";

        // 4: Apparition (Bas-Gauche)
        views[4] = new AxisView
        {
            IconSr = MakeQuad("AxIc4", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(4))), hexLeft - 18f, sideBotY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl4", bodyFont, 10, TextAnchor.MiddleRight, GameCatalog.Hex("#d4b4be"), hexLeft - 22f, sideBotY - 6f, 50),
            ValTm = MakeText("AxVal4", bodyBoldFont, 11, TextAnchor.MiddleRight, GameCatalog.Hex("#94a3b8"), hexLeft - 22f, sideBotY + 7f, 50)
        };
        views[4].LabelTm.text = "Apparition";

        // 1: Taille Aura (Haut-Droite)
        views[1] = new AxisView
        {
            IconSr = MakeQuad("AxIc1", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(1))), hexRight + 3f, sideTopY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl1", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#d4b4be"), hexRight + 22f, sideTopY - 6f, 50),
            ValTm = MakeText("AxVal1", bodyBoldFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#94a3b8"), hexRight + 22f, sideTopY + 7f, 50)
        };
        views[1].LabelTm.text = "Taille Aura";

        // 2: Puissance Aura (Bas-Droite)
        views[2] = new AxisView
        {
            IconSr = MakeQuad("AxIc2", ToSprite(PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(2))), hexRight + 3f, sideBotY - 7f, 15f, 15f, Color.white, 50),
            LabelTm = MakeText("AxLbl2", bodyFont, 10, TextAnchor.MiddleLeft, GameCatalog.Hex("#d4b4be"), hexRight + 22f, sideBotY - 6f, 50),
            ValTm = MakeText("AxVal2", bodyBoldFont, 11, TextAnchor.MiddleLeft, GameCatalog.Hex("#94a3b8"), hexRight + 22f, sideBotY + 7f, 50)
        };
        views[2].LabelTm.text = "Puiss. Aura";

        _ = leftEdge;
        _ = rightEdge;
        return views;
    }

    private static CardView CreateCardView(int idx, float x, float y, float w, float h, Sprite whiteSp, Font displayFont, Font bodyBoldFont)
    {
        var root = new GameObject("Card_" + idx);
        var cv = new CardView
        {
            Root = root,
            TopY = y,
            CardH = h,
            BgSr = MakeQuad($"C_{idx}_Bg", whiteSp, x, y, w, h, new Color(0.14f, 0.04f, 0.14f, 0.94f), 46),
            StripeSr = MakeQuad($"C_{idx}_St", whiteSp, x + 2f, y + 3f, 3f, h - 6f, GameCatalog.Hex("#5eead4"), 47),
            IconSr = MakeQuad($"C_{idx}_Ic", ToSprite(PixelSpriteFactory.GetUiIcon("boots")), x + 10f, y + 9f, 24f, 24f, Color.white, 48),
            TitleTm = MakeText($"C_{idx}_Ti", displayFont, 12, TextAnchor.MiddleLeft, GameCatalog.Hex("#f5e6e8"), x + 40f, y + 11f, 48),
            SegSrs = new SpriteRenderer[5],
            BadgeBgSrs = new SpriteRenderer[2],
            BadgeIconSrs = new SpriteRenderer[2],
            BadgeTms = new TextMesh[2],
            BtnSr = MakeQuad($"C_{idx}_Btn", whiteSp, x + w - 68f, y + 7f, 62f, 29f, GameCatalog.Hex("#8f0d24"), 48),
            BtnTm = MakeText($"C_{idx}_BtnT", displayFont, 10, TextAnchor.MiddleCenter, Color.white, x + w - 37f, y + 21f, 49)
        };

        for (int s = 0; s < 5; s++)
            cv.SegSrs[s] = MakeQuad($"C_{idx}_Seg_{s}", whiteSp, x + 40f + s * 44f, y + 19f, 41f, 4f, new Color(0.24f, 0.14f, 0.26f, 0.78f), 48);

        for (int b = 0; b < 2; b++)
        {
            float bx = x + 40f + b * 114f;
            cv.BadgeBgSrs[b] = MakeQuad($"C_{idx}_BBg_{b}", whiteSp, bx, y + 25f, 108f, 14f, new Color(0.20f, 0.08f, 0.22f, 0.92f), 48);
            cv.BadgeIconSrs[b] = MakeQuad($"C_{idx}_BIc_{b}", ToSprite(PixelSpriteFactory.GetUiIcon("stat_speed")), bx + 3f, y + 26f, 12f, 12f, Color.white, 49);
            cv.BadgeTms[b] = MakeText($"C_{idx}_BT_{b}", bodyBoldFont, 9, TextAnchor.MiddleLeft, GameCatalog.Hex("#5eead4"), bx + 18f, y + 32f, 49);
        }

        return cv;
    }

    private static void UpdateCards(CardView[] cards, SaveState state, bool lookTab, int hoveredSlot)
    {
        if (!lookTab)
        {
            ConfigureCard(cards[0], "boots", "Pas de l'Ombre", state.repBoots, 10, GameCatalog.Hex("#5eead4"),
                "stat_speed", "Vitesse +15%", "stat_aura", "Aura +0.5", $"{Math.Floor(100 * Math.Pow(2.25, state.repBoots))} Sang", hoveredSlot == 0);
            ConfigureCard(cards[1], "heart", "Soiree Etudiante", state.repParty, 12, GameCatalog.Hex("#fb7185"),
                "stat_spawn", "Apparition +", "heart", "+4 Filles", $"{Math.Floor(140 * Math.Pow(2.05, state.repParty))} Sang", hoveredSlot == 1);
            ConfigureCard(cards[2], "lure", "Appel Nocturne", state.repLure, 5, GameCatalog.Hex("#f9a8d4"),
                "lure", "Attraction +20%", null, null, $"{Math.Floor(160 * Math.Pow(2.30, state.repLure))} Sang", hoveredSlot == 2);
            ConfigureCard(cards[3], "star", "Eclat Glamour", state.repGlamour, 25, GameCatalog.Hex("#ff6b8b"),
                "blood", "Sang +10%", "star", "Charme +2", $"{Math.Floor(80 * Math.Pow(2.80, state.repGlamour))} Sang", hoveredSlot == 3);
        }
        else
        {
            bool hOwn = state.upgrades.Contains("hair");
            bool eOwn = state.upgrades.Contains("eyes");
            bool cOwn = state.upgrades.Contains("cologne");
            ConfigureCard(cards[0], "star", "Coiffure Tenebreuse", hOwn ? 1 : 0, 1, GameCatalog.Hex("#f472b6"),
                "stat_charm_speed", "Puiss. +25%", "stat_aura", "Aura +0.5", hOwn ? "EQUIPE" : "45 Sang", hoveredSlot == 0);
            ConfigureCard(cards[1], "eye", "Regard Rubis", eOwn ? 1 : 0, 1, GameCatalog.Hex("#d896ff"),
                "stat_aura", "Aura +0.9", "blood", "Sang +16%", eOwn ? "EQUIPE" : "350 Sang", hoveredSlot == 1);
            ConfigureCard(cards[2], "rose", "Parfum de Minuit", cOwn ? 1 : 0, 1, GameCatalog.Hex("#f472b6"),
                "stat_aura", "Aura +0.9", "blood", "Sang +20%", cOwn ? "EQUIPE" : "3K Sang", hoveredSlot == 2);
            ConfigureCard(cards[3], "cape", "Cape de Velours", 0, 1, GameCatalog.Hex("#5eead4"),
                "stat_speed", "Vitesse +22%", "blood", "Sang +25%", "RANG 2", hoveredSlot == 3);
        }
    }

    private static void ConfigureCard(
        CardView cv, string iconKey, string title, int lvl, int maxLvl, Color accent,
        string b0Ic, string b0Txt, string b1Ic, string b1Txt, string btnTxt, bool hovered)
    {
        cv.BgSr.color = hovered
            ? new Color(0.28f, 0.06f, 0.14f, 0.98f)
            : new Color(0.14f, 0.04f, 0.14f, 0.94f);
        cv.StripeSr.color = hovered ? GameCatalog.Hex("#fde047") : accent;
        cv.IconSr.sprite = ToSprite(PixelSpriteFactory.GetUiIcon(iconKey));
        cv.TitleTm.text = maxLvl > 1 ? $"{title}  N.{lvl}/{maxLvl}" : title;

        for (int s = 0; s < cv.SegSrs.Length; s++)
        {
            bool show = maxLvl > 1;
            cv.SegSrs[s].enabled = show;
            if (!show) continue;
            float frac = (float)lvl / Mathf.Max(1, maxLvl);
            bool filled = (s + 0.5f) / cv.SegSrs.Length <= frac + 0.001f && lvl > 0;
            cv.SegSrs[s].color = filled ? accent : new Color(0.24f, 0.14f, 0.26f, 0.78f);
        }

        cv.BadgeBgSrs[0].enabled = !string.IsNullOrEmpty(b0Txt);
        cv.BadgeIconSrs[0].enabled = !string.IsNullOrEmpty(b0Ic);
        if (!string.IsNullOrEmpty(b0Ic)) cv.BadgeIconSrs[0].sprite = ToSprite(PixelSpriteFactory.GetUiIcon(b0Ic));
        cv.BadgeTms[0].text = b0Txt ?? "";
        cv.BadgeTms[0].color = accent;

        bool hasB1 = !string.IsNullOrEmpty(b1Txt);
        cv.BadgeBgSrs[1].enabled = hasB1;
        cv.BadgeIconSrs[1].enabled = hasB1 && !string.IsNullOrEmpty(b1Ic);
        if (hasB1 && !string.IsNullOrEmpty(b1Ic)) cv.BadgeIconSrs[1].sprite = ToSprite(PixelSpriteFactory.GetUiIcon(b1Ic));
        cv.BadgeTms[1].text = b1Txt ?? "";
        cv.BadgeTms[1].color = GameCatalog.Hex("#f2e2e4");

        bool ownedOrLock = btnTxt == "EQUIPE" || btnTxt == "RANG 2";
        cv.BtnSr.color = ownedOrLock
            ? new Color(0.18f, 0.10f, 0.22f, 0.94f)
            : (hovered ? GameCatalog.Hex("#c41230") : GameCatalog.Hex("#8f0d24"));
        cv.BtnTm.text = btnTxt;
    }

    // --- Helpers de rendu 2D en coordonnees GUI (0,0 en haut-gauche) ---
    private static SpriteRenderer MakeQuad(string name, Sprite sp, float gx, float gy, float w, float h, Color col, int order)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = col;
        sr.sortingOrder = order;
        PositionQuad(sr, gx, gy, w, h);
        return sr;
    }

    private static void PositionQuad(SpriteRenderer sr, float gx, float gy, float w, float h)
    {
        float wx = gx + w * 0.5f - Width * 0.5f;
        float wy = Height * 0.5f - (gy + h * 0.5f);
        sr.transform.position = new Vector3(wx, wy, 0f);
        if (sr.sprite != null && sr.sprite.bounds.size.x > 0.0001f && sr.sprite.bounds.size.y > 0.0001f)
            sr.transform.localScale = new Vector3(w / sr.sprite.bounds.size.x, h / sr.sprite.bounds.size.y, 1f);
    }

    private static void DrawBoxBorder(string prefix, Sprite whiteSp, float x, float y, float w, float h, Color col, float t, int order)
    {
        MakeQuad(prefix + "_T", whiteSp, x, y, w, t, col, order);
        MakeQuad(prefix + "_B", whiteSp, x, y + h - t, w, t, col, order);
        MakeQuad(prefix + "_L", whiteSp, x, y, t, h, col, order);
        MakeQuad(prefix + "_R", whiteSp, x + w - t, y, t, h, col, order);
    }

    private static TextMesh MakeText(string name, Font font, int pxSize, TextAnchor anchor, Color col, float gx, float gy, int order)
    {
        var go = new GameObject(name);
        var tm = go.AddComponent<TextMesh>();
        tm.anchor = anchor;
        tm.alignment = anchor == TextAnchor.MiddleRight ? TextAlignment.Right : (anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left);
        tm.fontSize = pxSize * 4;
        tm.characterSize = 2.5f;
        tm.color = col;
        if (font != null)
        {
            tm.font = font;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = font.material;
                mr.sortingOrder = order;
            }
        }
        SetTextPos(tm, gx, gy);
        return tm;
    }

    private static void SetTextPos(TextMesh tm, float gx, float gy)
    {
        tm.transform.position = new Vector3(gx - Width * 0.5f, Height * 0.5f - gy, -0.5f);
    }

    private static Texture2D MakeSolidTex(Color col)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixels(new[] { col, col, col, col });
        t.Apply(false, false);
        return t;
    }

    private static Sprite ToSprite(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
    }

    private static Texture2D BuildRingTex(int s)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color[s * s];
        float c = (s - 1) * 0.5f;
        float r = s * 0.46f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - r);
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1.6f - d));
            }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    private static Texture2D BuildGlowTex(int s)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color[s * s];
        float c = (s - 1) * 0.5f;
        float r = s * 0.48f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n = Mathf.Clamp01(1f - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / r);
                px[y * s + x] = new Color(1f, 1f, 1f, n * n);
            }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    private static Texture2D BuildCursorTex()
    {
        var t = new Texture2D(12, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color[12 * 16];
        Color gold = GameCatalog.Hex("#fde047");
        Color dark = GameCatalog.Hex("#1a0514");
        string[] rows = {
            "X...........",
            "XX..........",
            "XOX.........",
            "XOOX........",
            "XOOOX.......",
            "XOOOOX......",
            "XOOOOOX.....",
            "XOOOOOOX....",
            "XOOOOOOOX...",
            "XOOOOXXXXX..",
            "XOOXOOX.....",
            "XOX.XOOX....",
            "XX..XOOX....",
            "X....XOOX...",
            ".....XXX....",
            "............"
        };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 12; x++)
            {
                char ch = rows[y][x];
                int ty = 15 - y;
                px[ty * 12 + x] = ch == 'X' ? dark : (ch == 'O' ? gold : Color.clear);
            }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }
}
#endif
