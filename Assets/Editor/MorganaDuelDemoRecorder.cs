#if UNITY_EDITOR
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Headless orthographic HUD compositor for the Morgana Final Duel GIF preview.
/// Renders the sleek boxless "Morgana" gothic life bar cleanly at the top edge
/// with smooth life drain, antique-gold filigree border, and diamond tips.
/// </summary>
public sealed class MorganaDuelDemoOverlay
{
    private const float UiW = 640f;
    private const float UiH = 400f;
    private const int UiLayer = 31;

    private readonly GameObject _root;
    private readonly Camera _uiCam;
    private readonly SpriteRenderer _barShadow;
    private readonly SpriteRenderer _barTrack;
    private readonly SpriteRenderer _barTrail;
    private readonly SpriteRenderer _barFill;
    private readonly SpriteRenderer _barSheen;
    private readonly SpriteRenderer _rimTop;
    private readonly SpriteRenderer _rimBot;
    private readonly SpriteRenderer _rimLeft;
    private readonly SpriteRenderer _rimRight;
    private readonly SpriteRenderer _tipLeft;
    private readonly SpriteRenderer _tipRight;
    private readonly TextMesh _titleShadowTm;
    private readonly TextMesh _titleTm;

    private float _smoothLife01 = 1f;
    private float _trailLife01 = 1f;
    private float _lastSimTime = -1f;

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

        _barShadow = MakeQuad("BarShadow", whiteSp, 10);
        _barTrack = MakeQuad("BarTrack", whiteSp, 12);
        _barTrail = MakeQuad("BarTrail", whiteSp, 14);
        _barFill = MakeQuad("BarFill", whiteSp, 16);
        _barSheen = MakeQuad("BarSheen", whiteSp, 17);
        _rimTop = MakeQuad("RimTop", whiteSp, 18);
        _rimBot = MakeQuad("RimBot", whiteSp, 18);
        _rimLeft = MakeQuad("RimLeft", whiteSp, 18);
        _rimRight = MakeQuad("RimRight", whiteSp, 18);
        _tipLeft = MakeQuad("TipLeft", whiteSp, 19);
        _tipRight = MakeQuad("TipRight", whiteSp, 19);

        _tipLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        _tipRight.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        _titleShadowTm = MakeText("TitleShadow", boldFont, 13, TextAnchor.MiddleCenter, 20);
        _titleTm = MakeText("Title", boldFont, 13, TextAnchor.MiddleCenter, 22);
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
        tm.alignment = TextAlignment.Center;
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
        bool visible = w > 0.25f && h > 0.25f && col.a > 0.002f;
        sr.enabled = visible;
        if (!visible) return;
        float cx = x + w * 0.5f - UiW * 0.5f;
        float cy = UiH * 0.5f - (yTop + h * 0.5f);
        sr.transform.localPosition = new Vector3(cx, cy, 0f);
        sr.transform.localScale = new Vector3(w, h, 1f);
        sr.color = col;
    }

    private static void PlaceDiamond(SpriteRenderer sr, float cxUi, float cyUi, float size, Color col)
    {
        sr.enabled = true;
        sr.transform.localPosition = new Vector3(cxUi - UiW * 0.5f, UiH * 0.5f - cyUi, 0f);
        sr.transform.localScale = new Vector3(size, size, 1f);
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
        float dt = _lastSimTime >= 0f ? Mathf.Clamp(simTime - _lastSimTime, 0f, 0.15f) : (1f / 12f);
        _lastSimTime = simTime;

        int safeMax = Mathf.Max(1, shieldsMax);
        float targetLife01 = defeated ? 0f : Mathf.Clamp01(shieldsLeft / (float)safeMax);
        if (targetLife01 > _smoothLife01 + 0.01f)
        {
            _smoothLife01 = targetLife01;
            _trailLife01 = targetLife01;
        }
        else
        {
            _smoothLife01 = Mathf.MoveTowards(_smoothLife01, targetLife01, dt * 1.45f);
            float trailSpeed = hitFlash > 0.15f ? 0.18f : 0.55f;
            _trailLife01 = Mathf.MoveTowards(_trailLife01, targetLife01, dt * trailSpeed);
        }

        Color antiqueGold = GameCatalog.Hex("#d4af63");
        Color softGold = GameCatalog.Hex("#e6be5c");
        Color crimsonFill = GameCatalog.Hex("#c81e3a");
        Color crimsonTop = GameCatalog.Hex("#e85d75");
        Color nameIvory = GameCatalog.Hex("#f6ebd4");

        // Boxless centered "Morgana" title + sleek slender life bar
        float bw = 248f;
        float bh = 8f;
        float bx = (UiW - bw) * 0.5f;
        float by = 28f;

        PlaceText(_titleShadowTm, UiW * 0.5f + 1f, 16f, "Morgana", new Color(0.03f, 0.01f, 0.06f, 0.85f));
        PlaceText(_titleTm, UiW * 0.5f, 15f, "Morgana", nameIvory);

        PlaceRect(_barShadow, bx - 1f, by + 1f, bw + 2f, bh + 1f, new Color(0.02f, 0.005f, 0.04f, 0.60f));
        PlaceRect(_barTrack, bx, by, bw, bh, new Color(0.06f, 0.02f, 0.10f, 0.78f));

        float innerX = bx + 1f;
        float innerY = by + 1f;
        float innerW = bw - 2f;
        float innerH = bh - 2f;

        float trailW = (_trailLife01 > _smoothLife01 + 0.002f) ? innerW * _trailLife01 : 0f;
        PlaceRect(_barTrail, innerX, innerY, trailW, innerH, new Color(softGold.r, softGold.g, softGold.b, 0.64f));

        float fillW = innerW * _smoothLife01;
        Color fillCol = hitFlash > 0f ? Color.Lerp(crimsonFill, softGold, 0.28f) : crimsonFill;
        PlaceRect(_barFill, innerX, innerY, fillW, innerH, new Color(fillCol.r, fillCol.g, fillCol.b, 0.94f));
        PlaceRect(_barSheen, innerX, innerY, fillW, 1.5f, new Color(crimsonTop.r, crimsonTop.g, crimsonTop.b, 0.55f));

        Color rimCol = hitFlash > 0f ? Color.Lerp(antiqueGold, softGold, 0.5f) : antiqueGold;
        Color rimC = new Color(rimCol.r, rimCol.g, rimCol.b, 0.88f);
        PlaceRect(_rimTop, bx, by, bw, 1f, rimC);
        PlaceRect(_rimBot, bx, by + bh - 1f, bw, 1f, rimC);
        PlaceRect(_rimLeft, bx, by, 1f, bh, rimC);
        PlaceRect(_rimRight, bx + bw - 1f, by, 1f, bh, rimC);

        float tipY = by + bh * 0.5f;
        PlaceDiamond(_tipLeft, bx - 2f, tipY, 5.5f, rimC);
        PlaceDiamond(_tipRight, bx + bw + 2f, tipY, 5.5f, rimC);

        RenderTexture prev = _uiCam.targetTexture;
        _uiCam.targetTexture = target;
        _uiCam.Render();
        _uiCam.targetTexture = prev;
    }

    public void Dispose()
    {
        if (_root != null) Object.Destroy(_root);
    }
}
#endif
