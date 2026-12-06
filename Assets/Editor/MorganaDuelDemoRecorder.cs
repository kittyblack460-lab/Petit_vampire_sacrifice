#if UNITY_EDITOR
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Headless orthographic HUD compositor for the Morgana Final Duel GIF preview.
/// Renders Morgana's Lunar Shield bar (4 seals) and sarcastic Spanish dialogue banner
/// cleanly on top of the live Play-mode world camera.
/// </summary>
public sealed class MorganaDuelDemoOverlay
{
    private const float UiW = 640f;
    private const float UiH = 400f;
    private const int UiLayer = 31;

    private readonly GameObject _root;
    private readonly Camera _uiCam;
    private readonly SpriteRenderer _barBg;
    private readonly SpriteRenderer _barTopRim;
    private readonly SpriteRenderer _barBotRim;
    private readonly SpriteRenderer[] _segBg = new SpriteRenderer[4];
    private readonly SpriteRenderer[] _segFill = new SpriteRenderer[4];
    private readonly TextMesh _titleTm;
    private readonly TextMesh _phaseTm;
    private readonly TextMesh _shieldTm;
    private readonly TextMesh _hintTm;

    private readonly SpriteRenderer _dlgBg;
    private readonly SpriteRenderer _dlgTopRim;
    private readonly SpriteRenderer _dlgBotRim;
    private readonly SpriteRenderer _dlgLeftRim;
    private readonly SpriteRenderer _portBg;
    private readonly SpriteRenderer _portSr;
    private readonly TextMesh _dlgSpeakerTm;
    private readonly TextMesh _dlgQuoteTm;

    public MorganaDuelDemoOverlay()
    {
        _root = new GameObject("MorganaDemoUiRoot");
        var camGo = new GameObject("MorganaDemoUiCam");
        camGo.transform.SetParent(_root.transform, false);
        _uiCam = camGo.AddComponent<Camera>();
        _uiCam.orthographic = true;
        _uiCam.orthographicSize = UiH * 0.5f;
        _uiCam.aspect = UiW / UiH;
        _uiCam.clearFlags = CameraClearFlags.Depth;
        _uiCam.cullingMask = 1 << UiLayer;
        _uiCam.depth = 10f;
        _uiCam.nearClipPlane = 0.1f;
        _uiCam.farClipPlane = 50f;
        _uiCam.transform.position = new Vector3(0f, 0f, -20f);

        Texture2D whiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        whiteTex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        whiteTex.Apply();
        Sprite whiteSp = Sprite.Create(whiteTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);

        Font boldFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold") ?? PixelSpriteFactory.GetGothicFont("Almendra-Bold");

        _barBg = MakeQuad("BarBg", whiteSp, 10);
        _barTopRim = MakeQuad("BarTop", whiteSp, 12);
        _barBotRim = MakeQuad("BarBot", whiteSp, 12);
        for (int i = 0; i < 4; i++)
        {
            _segBg[i] = MakeQuad("SegBg_" + i, whiteSp, 14);
            _segFill[i] = MakeQuad("SegFill_" + i, whiteSp, 16);
        }

        _titleTm = MakeText("Title", boldFont, 12, TextAnchor.MiddleLeft, 20);
        _phaseTm = MakeText("Phase", boldFont, 11, TextAnchor.MiddleRight, 20);
        _shieldTm = MakeText("Shield", boldFont, 11, TextAnchor.MiddleCenter, 22);
        _hintTm = MakeText("Hint", boldFont, 9, TextAnchor.MiddleCenter, 20);

        _dlgBg = MakeQuad("DlgBg", whiteSp, 30);
        _dlgTopRim = MakeQuad("DlgTop", whiteSp, 32);
        _dlgBotRim = MakeQuad("DlgBot", whiteSp, 32);
        _dlgLeftRim = MakeQuad("DlgLeft", whiteSp, 32);
        _portBg = MakeQuad("PortBg", whiteSp, 32);
        _portSr = MakeQuad("PortSr", null, 34);
        _dlgSpeakerTm = MakeText("DlgSpk", boldFont, 10, TextAnchor.MiddleLeft, 36);
        _dlgQuoteTm = MakeText("DlgQuote", boldFont, 10, TextAnchor.UpperLeft, 36);
    }

    private SpriteRenderer MakeQuad(string name, Sprite sp, int order)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        return sr;
    }

    private TextMesh MakeText(string name, Font font, int fontSize, TextAnchor anchor, int order)
    {
        var go = new GameObject(name);
        go.layer = UiLayer;
        go.transform.SetParent(_root.transform, false);
        var tm = go.AddComponent<TextMesh>();
        if (font != null) tm.font = font;
        tm.fontSize = fontSize * 2;
        tm.characterSize = 5.0f;
        tm.anchor = anchor;
        tm.alignment = anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : (anchor == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Left);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingOrder = order;
            if (font != null) mr.sharedMaterial = font.material;
        }
        return tm;
    }

    private static void PlaceRect(SpriteRenderer sr, float x, float yTop, float w, float h, Color col)
    {
        float cx = x + w * 0.5f - UiW * 0.5f;
        float cy = UiH * 0.5f - (yTop + h * 0.5f);
        sr.transform.localPosition = new Vector3(cx, cy, 0f);
        sr.transform.localScale = new Vector3(w, h, 1f);
        sr.color = col;
    }

    private static void PlaceText(TextMesh tm, float x, float yTop, string text, Color col)
    {
        tm.transform.localPosition = new Vector3(x - UiW * 0.5f, UiH * 0.5f - yTop, 0f);
        tm.text = text;
        tm.color = col;
    }

    public void UpdateAndRender(
        RenderTexture target,
        float simTime,
        int shieldsLeft,
        int shieldsMax,
        int phase,
        bool defeated,
        float hitFlash,
        string quote,
        string sub,
        float quoteAlpha,
        Sprite portraitSprite)
    {
        Color rimCol = hitFlash > 0f
            ? GameCatalog.Hex("#fde047")
            : (phase >= 3 || defeated ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#c084fc"));

        // 1. Top Lunar Shield Panel
        float bw = 430f;
        float bh = 66f;
        float bx = (UiW - bw) * 0.5f;
        float by = 10f;

        PlaceRect(_barBg, bx, by, bw, bh, new Color(0.06f, 0.015f, 0.11f, 0.88f));
        PlaceRect(_barTopRim, bx + 2f, by, bw - 4f, 2f, rimCol);
        PlaceRect(_barBotRim, bx + 2f, by + bh - 2f, bw - 4f, 2f, rimCol);

        PlaceText(_titleTm, bx + 12f, by + 13f, "MORGANA - LA BRUJA LUNAR", GameCatalog.Hex("#f5d0fe"));
        string phaseTxt = defeated ? "DERROTADA!" : (phase == 3 ? "FASE III" : (phase == 2 ? "FASE II" : "FASE I"));
        PlaceText(_phaseTm, bx + bw - 12f, by + 13f, phaseTxt, phase >= 3 || defeated ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#f2cc72"));

        float segX = bx + 12f;
        float segY = by + 25f;
        float segTotalW = bw - 24f;
        float gap = 6f;
        float segW = (segTotalW - gap * 3f) / 4f;
        for (int i = 0; i < 4; i++)
        {
            float sx = segX + i * (segW + gap);
            PlaceRect(_segBg[i], sx, segY, segW, 18f, new Color(0.05f, 0.01f, 0.08f, 0.96f));
            bool intact = !defeated && i < shieldsLeft;
            Color fillCol = intact
                ? (hitFlash > 0f ? GameCatalog.Hex("#fde047") : (phase >= 3 ? GameCatalog.Hex("#e11d48") : GameCatalog.Hex("#a855f7")))
                : new Color(0.28f, 0.14f, 0.32f, 0.30f);
            PlaceRect(_segFill[i], sx + 2f, segY + 2f, segW - 4f, 14f, fillCol);
        }

        PlaceText(_shieldTm, bx + bw * 0.5f, segY + 9f, $"ESCUDO LUNAR: {shieldsLeft} / {shieldsMax}", Color.white);
        PlaceText(_hintTm, bx + bw * 0.5f, by + 54f, "Sacrifica en el Altar Carmesi para romper su Escudo Lunar", GameCatalog.Hex("#e9d5ff"));

        // 2. Bottom Dialogue Banner (keeps the center campus action 100% clear!)
        bool showDlg = quoteAlpha > 0.05f && !string.IsNullOrEmpty(quote);
        float a = showDlg ? quoteAlpha : 0f;
        float dw = 500f;
        float dh = 62f;
        float dx = (UiW - dw) * 0.5f;
        float dy = UiH - dh - 10f;

        PlaceRect(_dlgBg, dx, dy, dw, dh, new Color(0.07f, 0.02f, 0.13f, 0.90f * a));
        PlaceRect(_dlgTopRim, dx, dy, dw, 2f, new Color(rimCol.r, rimCol.g, rimCol.b, 0.92f * a));
        PlaceRect(_dlgBotRim, dx, dy + dh - 2f, dw, 2f, new Color(rimCol.r, rimCol.g, rimCol.b, 0.92f * a));
        PlaceRect(_dlgLeftRim, dx, dy, 3f, dh, new Color(rimCol.r, rimCol.g, rimCol.b, 0.95f * a));
        PlaceRect(_portBg, dx + 9f, dy + 7f, 38f, 48f, new Color(0.14f, 0.04f, 0.24f, 0.92f * a));

        _portSr.sprite = portraitSprite;
        float portCx = dx + 28f - UiW * 0.5f;
        float portCy = UiH * 0.5f - (dy + 49f);
        _portSr.transform.localPosition = new Vector3(portCx, portCy, 0f);
        _portSr.transform.localScale = Vector3.one * 20f;
        _portSr.color = new Color(1f, 1f, 1f, a);

        string spkLine = string.IsNullOrEmpty(sub) ? "MORGANA - BRUJA LUNAR" : ("MORGANA  |  " + sub);
        PlaceText(_dlgSpeakerTm, dx + 56f, dy + 14f, showDlg ? spkLine : "", new Color(rimCol.r, rimCol.g, rimCol.b, a));
        PlaceText(_dlgQuoteTm, dx + 56f, dy + 25f, showDlg ? WrapLine(quote, 56) : "", new Color(0.99f, 0.95f, 1f, a));

        RenderTexture prev = _uiCam.targetTexture;
        _uiCam.targetTexture = target;
        _uiCam.Render();
        _uiCam.targetTexture = prev;
    }

    private static string WrapLine(string s, int maxChars)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= maxChars) return s ?? "";
        int split = s.LastIndexOf(' ', maxChars);
        if (split <= 10) split = maxChars;
        return s.Substring(0, split).Trim() + "\n" + s.Substring(split).Trim();
    }

    public void Dispose()
    {
        if (_root != null) Object.Destroy(_root);
    }
}
#endif
