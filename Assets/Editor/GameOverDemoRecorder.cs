#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Headless overlay compositor for recording the animated Game Over sequence GIF.
/// Renders the real Play-mode world camera (fallen vampire + blood pool) underneath an
/// orthographic UI camera reproducing HudGameOverBloodPainter &amp; DrawDeathOverlay at 1280x800.
/// </summary>
public sealed class GameOverDemoOverlay
{
    private const float UiW = 1280f;
    private const float UiH = 800f;
    private const int UiLayer = 31;

    private readonly Camera _uiCam;
    private readonly SpriteRenderer _darkVigSr;
    private readonly SpriteRenderer _bloodVigSr;
    private readonly SpriteRenderer _curtainSr;
    private readonly SpriteRenderer _topRimSr;
    private readonly SpriteRenderer _botRimSr;
    private readonly SpriteRenderer _glowSr;
    private readonly SpriteRenderer _splatSr;

    private readonly SpriteRenderer[] _dripShadowSrs;
    private readonly SpriteRenderer[] _dripCoreSrs;
    private readonly SpriteRenderer[] _dripSpecSrs;
    private readonly SpriteRenderer[] _dripBeadSrs;

    private readonly TextMesh[] _titleShadowTms;
    private readonly TextMesh[] _titleOutlineTms;
    private readonly TextMesh _titleLowerTm;
    private readonly TextMesh _titleMainTm;
    private readonly TextMesh _titleHiTm;

    // Bottom recap panel elements
    private readonly SpriteRenderer _panelOuterSr;
    private readonly SpriteRenderer _panelInnerBgSr;
    private readonly SpriteRenderer _panelVelvetSr;
    private readonly SpriteRenderer _panelDarkWashSr;
    private readonly SpriteRenderer _panelTopBarSr;
    private readonly SpriteRenderer[] _panelSkullSrs;
    private readonly SpriteRenderer _panelBotGemSr;
    private readonly SpriteRenderer _statsBgSr;
    private readonly SpriteRenderer _statsTopLineSr;
    private readonly SpriteRenderer _statsBotLineSr;
    private readonly SpriteRenderer _btnBorderSr;
    private readonly SpriteRenderer _btnFillSr;
    private readonly TextMesh _reasonTm;
    private readonly TextMesh _stats0Tm;
    private readonly TextMesh _stats1Tm;
    private readonly TextMesh _lostTm;
    private readonly TextMesh _hintTm;
    private readonly TextMesh _btnTm;

    private readonly GameObject _root;

    public GameOverDemoOverlay()
    {
        HudGameOverBloodPainter.EnsureAssetsForEditor();

        _root = new GameObject("GameOverDemoUiRoot");

        var camGo = new GameObject("GameOverDemoUiCam");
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

        Texture2D whiteTex = MakeSolid(Color.white);
        Sprite whiteSp = ToSprite(whiteTex);
        Sprite darkVigSp = ToSprite(HudGameOverBloodPainter.EditorDarkVignetteTex);
        Sprite bloodVigSp = ToSprite(PixelSpriteFactory.GetUiTexture("blood_vignette"));
        Sprite curtainSp = ToSprite(HudGameOverBloodPainter.EditorBloodCurtainTex);
        Sprite glowSp = ToSprite(HudGameOverBloodPainter.EditorBloodGlowTex);
        Sprite splatSp = ToSprite(HudGameOverBloodPainter.EditorBloodSplatterTex);
        Sprite beadSp = ToSprite(HudGameOverBloodPainter.EditorBloodBeadTex);

        _darkVigSr = MakeQuad("DarkVig", darkVigSp, 10);
        _bloodVigSr = MakeQuad("BloodVig", bloodVigSp, 12);
        _curtainSr = MakeQuad("BloodCurtain", curtainSp, 14);
        _topRimSr = MakeQuad("TopRim", whiteSp, 16);
        _botRimSr = MakeQuad("BotRim", whiteSp, 16);

        _glowSr = MakeQuad("TitleGlow", glowSp, 20);
        _splatSr = MakeQuad("TitleSplat", splatSp, 22);

        int dripCount = HudGameOverBloodPainter.EditorDripCount;
        _dripShadowSrs = new SpriteRenderer[dripCount];
        _dripCoreSrs = new SpriteRenderer[dripCount];
        _dripSpecSrs = new SpriteRenderer[dripCount];
        _dripBeadSrs = new SpriteRenderer[dripCount];
        for (int i = 0; i < dripCount; i++)
        {
            _dripShadowSrs[i] = MakeQuad("DripSh_" + i, whiteSp, 24);
            _dripCoreSrs[i] = MakeQuad("DripCr_" + i, whiteSp, 25);
            _dripSpecSrs[i] = MakeQuad("DripSp_" + i, whiteSp, 26);
            _dripBeadSrs[i] = MakeQuad("DripBd_" + i, beadSp, 27);
        }

        Font displayFont = PixelSpriteFactory.GetGothicFont("Almendra-Bold");
        Font bodyBoldFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold") ?? displayFont;
        Font bodyFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-SemiBold") ?? bodyBoldFont;

        _titleShadowTms = new[]
        {
            MakeText("TitleSh0", displayFont, 72, "GAME OVER", 30),
            MakeText("TitleSh1", displayFont, 72, "GAME OVER", 31)
        };
        _titleOutlineTms = new TextMesh[8];
        for (int i = 0; i < 8; i++)
            _titleOutlineTms[i] = MakeText("TitleOut_" + i, displayFont, 72, "GAME OVER", 32);
        _titleLowerTm = MakeText("TitleLow", displayFont, 72, "GAME OVER", 34);
        _titleMainTm = MakeText("TitleMain", displayFont, 72, "GAME OVER", 35);
        _titleHiTm = MakeText("TitleHi", displayFont, 72, "GAME OVER", 36);

        // Bottom recap sarcophagus card
        Texture2D velvetTex = PixelSpriteFactory.GetUiTexture("sarc_velvet_tile");
        Texture2D skullTex = PixelSpriteFactory.GetUiTexture("sarc_corner_skull");
        Texture2D gemTex = PixelSpriteFactory.GetUiTexture("sarc_bot_gem");

        _panelOuterSr = MakeQuad("PanelOuter", whiteSp, 40);
        _panelInnerBgSr = MakeQuad("PanelInnerBg", whiteSp, 41);
        _panelVelvetSr = MakeQuad("PanelVelvet", velvetTex != null ? ToSprite(velvetTex) : whiteSp, 42);
        _panelDarkWashSr = MakeQuad("PanelDarkWash", whiteSp, 43);
        _panelTopBarSr = MakeQuad("PanelTopBar", whiteSp, 44);

        Sprite skullSp = skullTex != null ? ToSprite(skullTex) : null;
        _panelSkullSrs = new SpriteRenderer[4];
        for (int i = 0; i < 4; i++)
        {
            _panelSkullSrs[i] = MakeQuad("PanelSkull_" + i, skullSp, 46);
            if (i == 1 || i == 3) _panelSkullSrs[i].flipX = true;
        }
        _panelBotGemSr = MakeQuad("PanelBotGem", gemTex != null ? ToSprite(gemTex) : null, 46);

        _statsBgSr = MakeQuad("StatsBg", whiteSp, 45);
        _statsTopLineSr = MakeQuad("StatsTopL", whiteSp, 46);
        _statsBotLineSr = MakeQuad("StatsBotL", whiteSp, 46);

        _btnBorderSr = MakeQuad("BtnBorder", whiteSp, 46);
        _btnFillSr = MakeQuad("BtnFill", whiteSp, 47);

        _reasonTm = MakeText("ReasonTxt", bodyBoldFont, 15, "A Werewolf drawn by your blood devoured you.\nSpend your blood or trigger an Ascension!", 50);
        _stats0Tm = MakeText("Stats0Txt", bodyBoldFont, 15, "Survived: 01:20  |  Best: 01:26", 50);
        _stats1Tm = MakeText("Stats1Txt", bodyBoldFont, 14, "Blood: 6.90K  |  Threat Lv.3  |  Dodges: 0", 50);
        _lostTm = MakeText("LostTxt", bodyBoldFont, 14, "ALL LOST: 3 Rose(s) and all upgrades", 50);
        _hintTm = MakeText("HintTxt", bodyFont, 13, "Trigger a voluntary Ascension before dying to keep your Roses & Relics!", 50);
        _btnTm = MakeText("BtnTxt", bodyBoldFont, 15, "NEW RUN [R]", 52);
    }

    public void UpdateAndRender(
        RenderTexture rt,
        float simTime,
        float darkAlpha,
        float titleT,
        float panelT,
        float sinceTitle)
    {
        UpdateBackdrop(simTime, darkAlpha, titleT);
        UpdateTitle(simTime, titleT, sinceTitle);
        UpdatePanel(panelT);

        RenderTexture prevTarget = _uiCam.targetTexture;
        _uiCam.targetTexture = rt;
        _uiCam.Render();
        _uiCam.targetTexture = prevTarget;
    }

    public void Dispose()
    {
        if (_root != null) Object.DestroyImmediate(_root);
    }

    private void UpdateBackdrop(float t, float darkAlpha, float curtainT)
    {
        bool vis = darkAlpha > 0.005f;
        _darkVigSr.enabled = vis && _darkVigSr.sprite != null;
        if (_darkVigSr.enabled)
        {
            SetRect(_darkVigSr, 0f, 0f, UiW, UiH);
            _darkVigSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(darkAlpha));
        }

        _bloodVigSr.enabled = vis && _bloodVigSr.sprite != null;
        if (_bloodVigSr.enabled)
        {
            float pulse = 0.86f + 0.14f * Mathf.Sin(t * 2.4f);
            SetRect(_bloodVigSr, 0f, 0f, UiW, UiH);
            _bloodVigSr.color = new Color(0.92f, 0.08f, 0.16f, Mathf.Clamp01(darkAlpha * 0.88f * pulse));
        }

        bool showCurtain = vis && curtainT > 0.01f && _curtainSr.sprite != null;
        _curtainSr.enabled = showCurtain;
        if (showCurtain)
        {
            float ease = EaseOutCubic(curtainT);
            float dripSlide = Mathf.Lerp(-38f, 0f, ease);
            float curtainH = Mathf.Clamp(UiH * 0.14f, 64f, 108f);
            float pulse = 0.90f + 0.10f * Mathf.Sin(t * 1.9f);
            SetRect(_curtainSr, 0f, dripSlide, UiW, curtainH);
            _curtainSr.color = new Color(1f, 0.94f, 0.95f, Mathf.Clamp01(ease * 0.92f * pulse));
        }

        bool showRims = vis && curtainT > 0.05f;
        _topRimSr.enabled = showRims;
        _botRimSr.enabled = showRims;
        if (showRims)
        {
            Color rimCol = new Color(0.55f, 0.02f, 0.09f, 0.65f * curtainT);
            SetRect(_topRimSr, 0f, 0f, UiW, 3f);
            SetRect(_botRimSr, 0f, UiH - 3f, UiW, 3f);
            _topRimSr.color = rimCol;
            _botRimSr.color = rimCol;
        }
    }

    private void UpdateTitle(float t, float revealT, float sinceRevealSec)
    {
        bool vis = revealT > 0.005f;
        _glowSr.enabled = vis;
        _splatSr.enabled = vis;
        SetTitleTextVisible(vis);

        if (!vis)
        {
            for (int i = 0; i < _dripShadowSrs.Length; i++)
            {
                _dripShadowSrs[i].enabled = false;
                _dripCoreSrs[i].enabled = false;
                _dripSpecSrs[i].enabled = false;
                _dripBeadSrs[i].enabled = false;
            }
            return;
        }

        float titleW = Mathf.Min(540f, UiW - 40f);
        float titleH = Mathf.Clamp(UiH * 0.145f, 62f, 92f);
        float titleY = Mathf.Clamp(UiH * 0.065f, 26f, 56f);
        Rect titleRect = new Rect((UiW - titleW) * 0.5f, titleY, titleW, titleH);

        float ease = EaseOutCubic(revealT);
        float slamScale = Mathf.Lerp(1.24f, 1.0f, ease);
        float tremor = sinceRevealSec < 0.35f
            ? Mathf.Exp(-sinceRevealSec * 12f) * Mathf.Sin(sinceRevealSec * 65f) * 3.5f
            : 0f;

        float w = titleRect.width * slamScale;
        float h = titleRect.height * slamScale;
        Rect r = new Rect(
            titleRect.x + (titleRect.width - w) * 0.5f + tremor,
            titleRect.y + (titleRect.height - h) * 0.5f + (1f - ease) * -14f,
            w,
            h);

        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);

        SetRect(_glowSr, r.x - r.width * 0.24f, r.y - r.height * 0.38f, r.width * 1.48f, r.height * 1.85f);
        _glowSr.color = new Color(0.76f, 0.03f, 0.12f, (0.52f + 0.14f * pulse) * ease);

        float splatScale = Mathf.Lerp(0.72f, 1.0f, EaseOutCubic(Mathf.Clamp01(revealT * 1.25f)));
        float sw = r.width * 1.18f * splatScale;
        float sh = r.height * 1.65f * splatScale;
        SetRect(_splatSr, r.x + (r.width - sw) * 0.5f, r.y + (r.height - sh) * 0.5f + 4f, sw, sh);
        _splatSr.color = new Color(1f, 0.94f, 0.95f, 0.92f * ease);

        // Animated viscous blood drips (exact same math as HudGameOverBloodPainter, NO underline!)
        float dripElapsed = sinceRevealSec - 0.10f;
        for (int i = 0; i < _dripShadowSrs.Length; i++)
        {
            HudGameOverBloodPainter.EditorGetDripSpec(
                i, out float normX, out float startOffsetY, out float delay,
                out float cycleSec, out float maxStretch, out float fallDist, out float dw);

            float local = dripElapsed - delay;
            if (dripElapsed <= 0f || local <= 0f)
            {
                _dripShadowSrs[i].enabled = false;
                _dripCoreSrs[i].enabled = false;
                _dripSpecSrs[i].enabled = false;
                _dripBeadSrs[i].enabled = false;
                continue;
            }

            float phase = Mathf.Repeat(local, cycleSec) / cycleSec;
            float x = r.x + r.width * normX;
            float y0 = r.y + r.height * startOffsetY;

            float stretchPhase = Mathf.Clamp01(phase / 0.68f);
            float stretchEase = stretchPhase * stretchPhase * (3f - 2f * stretchPhase);
            float strandLen = phase < 0.68f
                ? maxStretch * stretchEase
                : maxStretch * Mathf.Lerp(1.0f, 0.42f, (phase - 0.68f) / 0.32f);

            bool showStrand = strandLen > 1.5f;
            _dripShadowSrs[i].enabled = showStrand;
            _dripCoreSrs[i].enabled = showStrand;
            _dripSpecSrs[i].enabled = showStrand;
            if (showStrand)
            {
                SetRect(_dripShadowSrs[i], x - dw * 0.55f, y0, dw * 1.10f, strandLen);
                _dripShadowSrs[i].color = new Color(0.24f, 0.01f, 0.04f, 0.86f * ease);

                SetRect(_dripCoreSrs[i], x - dw * 0.40f, y0, dw * 0.80f, strandLen);
                _dripCoreSrs[i].color = new Color(0.76f, 0.05f, 0.14f, 0.94f * ease);

                SetRect(_dripSpecSrs[i], x - dw * 0.22f, y0 + 2f, Mathf.Max(1f, dw * 0.22f), Mathf.Max(1f, strandLen - 4f));
                _dripSpecSrs[i].color = new Color(1f, 0.56f, 0.64f, 0.50f * ease);
            }

            float beadY, beadScale, beadAlpha;
            if (phase < 0.68f)
            {
                beadY = y0 + strandLen - 2f;
                beadScale = Mathf.Lerp(0.55f, 1.05f, stretchEase);
                beadAlpha = ease * Mathf.Clamp01(stretchPhase * 2.5f);
            }
            else
            {
                float fallT = (phase - 0.68f) / 0.32f;
                beadY = y0 + maxStretch + fallT * fallT * fallDist;
                beadScale = Mathf.Lerp(1.05f, 0.72f, fallT);
                beadAlpha = ease * (1f - fallT * fallT);
            }
            float bw = dw * 2.1f * beadScale;
            float bh = dw * 2.8f * beadScale;
            _dripBeadSrs[i].enabled = _dripBeadSrs[i].sprite != null && beadAlpha > 0.01f;
            if (_dripBeadSrs[i].enabled)
            {
                SetRect(_dripBeadSrs[i], x - bw * 0.5f, beadY - bh * 0.25f, bw, bh);
                _dripBeadSrs[i].color = new Color(1f, 0.94f, 0.96f, beadAlpha);
            }
        }

        // Multi-pass gothic lettering
        float cx = r.x + r.width * 0.5f;
        float cy = r.y + r.height * 0.5f;
        float textScale = slamScale;

        Color shCol = new Color(0.03f, 0.0f, 0.01f, 0.92f * ease);
        PositionText(_titleShadowTms[0], cx, cy + 6f, textScale, shCol);
        PositionText(_titleShadowTms[1], cx + 2f, cy + 4f, textScale, shCol);

        Color outCol = new Color(0.18f, 0.01f, 0.04f, 0.95f * ease);
        float o = 2.8f;
        float[] ox = { -o, o, 0f, 0f, -o * 0.7f, o * 0.7f, -o * 0.7f, o * 0.7f };
        float[] oy = { 0f, 0f, -o, o, -o * 0.7f, -o * 0.7f, o * 0.7f, o * 0.7f };
        for (int i = 0; i < 8; i++)
            PositionText(_titleOutlineTms[i], cx + ox[i], cy + oy[i], textScale, outCol);

        PositionText(_titleLowerTm, cx, cy + 1.5f, textScale, new Color(0.55f, 0.02f, 0.09f, 0.96f * ease));
        Color bloodMain = Color.Lerp(new Color(0.84f, 0.05f, 0.16f, 1f), new Color(0.98f, 0.14f, 0.24f, 1f), pulse * 0.55f);
        bloodMain.a = ease;
        PositionText(_titleMainTm, cx, cy, textScale, bloodMain);
        PositionText(_titleHiTm, cx, cy - 1.2f, textScale, new Color(1.0f, 0.54f, 0.62f, (0.28f + 0.10f * pulse) * ease));
    }

    private void UpdatePanel(float panelT)
    {
        bool vis = panelT > 0.005f;
        _panelOuterSr.enabled = vis;
        _panelInnerBgSr.enabled = vis;
        _panelVelvetSr.enabled = vis;
        _panelDarkWashSr.enabled = vis;
        _panelTopBarSr.enabled = vis;
        for (int i = 0; i < _panelSkullSrs.Length; i++)
            _panelSkullSrs[i].enabled = vis && _panelSkullSrs[i].sprite != null;
        _panelBotGemSr.enabled = vis && _panelBotGemSr.sprite != null;
        _statsBgSr.enabled = vis;
        _statsTopLineSr.enabled = vis;
        _statsBotLineSr.enabled = vis;
        _btnBorderSr.enabled = vis;
        _btnFillSr.enabled = vis;
        SetMeshEnabled(_reasonTm, vis);
        SetMeshEnabled(_stats0Tm, vis);
        SetMeshEnabled(_stats1Tm, vis);
        SetMeshEnabled(_lostTm, vis);
        SetMeshEnabled(_hintTm, vis);
        SetMeshEnabled(_btnTm, vis);

        if (!vis) return;

        float pe = EaseOutCubic(panelT);
        float slideY = (1f - pe) * 26f;
        float panelW = 540f;
        float panelH = 232f;
        float panelY = Mathf.Max(UiH * 0.54f, UiH - panelH - 22f) + slideY;
        Rect r = new Rect((UiW - panelW) * 0.5f, panelY, panelW, panelH);

        SetRect(_panelOuterSr, r.x, r.y, r.width, r.height);
        _panelOuterSr.color = new Color(0.32f, 0.28f, 0.36f, 0.92f * pe);

        SetRect(_panelInnerBgSr, r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f);
        _panelInnerBgSr.color = new Color(0.08f, 0.02f, 0.04f, 0.96f * pe);

        SetRect(_panelVelvetSr, r.x + 10f, r.y + 10f, r.width - 20f, r.height - 20f);
        _panelVelvetSr.color = new Color(0.65f, 0.20f, 0.28f, 0.34f * pe);

        SetRect(_panelDarkWashSr, r.x + 10f, r.y + 10f, r.width - 20f, r.height - 20f);
        _panelDarkWashSr.color = new Color(0.04f, 0.01f, 0.02f, 0.62f * pe);

        SetRect(_panelTopBarSr, r.x + 26f, r.y + 8f, r.width - 52f, 2f);
        _panelTopBarSr.color = new Color(0.86f, 0.08f, 0.20f, 0.78f * pe);

        const float sw = 20f, sh = 19f;
        SetRect(_panelSkullSrs[0], r.x + 5f, r.y + 5f, sw, sh);
        SetRect(_panelSkullSrs[1], r.xMax - 5f - sw, r.y + 5f, sw, sh);
        SetRect(_panelSkullSrs[2], r.x + 5f, r.yMax - 5f - sh, sw, sh);
        SetRect(_panelSkullSrs[3], r.xMax - 5f - sw, r.yMax - 5f - sh, sw, sh);
        for (int i = 0; i < 4; i++)
            _panelSkullSrs[i].color = new Color(1f, 1f, 1f, pe);

        if (_panelBotGemSr.enabled)
        {
            SetRect(_panelBotGemSr, r.x + (r.width - 24f) * 0.5f, r.yMax - 12f, 24f, 24f);
            _panelBotGemSr.color = new Color(1f, 1f, 1f, pe);
        }

        Rect statsBox = new Rect(r.x + 22f, r.y + 56f, r.width - 44f, 62f);
        SetRect(_statsBgSr, statsBox.x, statsBox.y, statsBox.width, statsBox.height);
        _statsBgSr.color = new Color(0.08f, 0.02f, 0.04f, 0.78f * pe);
        SetRect(_statsTopLineSr, statsBox.x, statsBox.y, statsBox.width, 1f);
        SetRect(_statsBotLineSr, statsBox.x, statsBox.yMax - 1f, statsBox.width, 1f);
        _statsTopLineSr.color = _statsBotLineSr.color = new Color(0.68f, 0.08f, 0.18f, 0.45f * pe);

        float cx = r.x + r.width * 0.5f;
        PositionText(_reasonTm, cx, r.y + 32f, 1f, new Color(0.95f, 0.87f, 0.89f, pe));
        PositionText(_stats0Tm, cx, statsBox.y + 18f, 1f, new Color(0.95f, 0.82f, 0.48f, pe));
        PositionText(_stats1Tm, cx, statsBox.y + 44f, 1f, new Color(0.94f, 0.84f, 0.86f, pe));
        PositionText(_lostTm, cx, r.y + 134f, 1f, new Color(1f, 0.42f, 0.52f, pe));
        PositionText(_hintTm, cx, r.y + 156f, 1f, new Color(0.95f, 0.80f, 0.45f, 0.92f * pe));

        float btnW = 310f;
        Rect btnR = new Rect(cx - btnW * 0.5f, r.yMax - 52f, btnW, 38f);
        SetRect(_btnBorderSr, btnR.x - 1f, btnR.y - 1f, btnR.width + 2f, btnR.height + 2f);
        _btnBorderSr.color = new Color(0.84f, 0.22f, 0.30f, 0.92f * pe);
        SetRect(_btnFillSr, btnR.x, btnR.y, btnR.width, btnR.height);
        _btnFillSr.color = new Color(0.42f, 0.04f, 0.10f, 0.95f * pe);
        PositionText(_btnTm, cx, btnR.y + btnR.height * 0.5f, 1f, new Color(0.98f, 0.92f, 0.93f, pe));
    }

    private void SetTitleTextVisible(bool v)
    {
        for (int i = 0; i < _titleShadowTms.Length; i++) SetMeshEnabled(_titleShadowTms[i], v);
        for (int i = 0; i < _titleOutlineTms.Length; i++) SetMeshEnabled(_titleOutlineTms[i], v);
        SetMeshEnabled(_titleLowerTm, v);
        SetMeshEnabled(_titleMainTm, v);
        SetMeshEnabled(_titleHiTm, v);
    }

    private static void SetMeshEnabled(TextMesh tm, bool v)
    {
        if (tm == null) return;
        var mr = tm.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = v;
    }

    private SpriteRenderer MakeQuad(string name, Sprite sp, int order)
    {
        var go = new GameObject(name) { layer = UiLayer };
        go.transform.SetParent(_root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        sr.enabled = false;
        go.transform.position = new Vector3(0f, 0f, -order * 0.05f);
        return sr;
    }

    private TextMesh MakeText(string name, Font font, int pxSize, string content, int order)
    {
        var go = new GameObject(name) { layer = UiLayer };
        go.transform.SetParent(_root.transform, false);
        var tm = go.AddComponent<TextMesh>();
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        int super = pxSize >= 40 ? 2 : 4;
        tm.fontSize = pxSize * super;
        tm.characterSize = 10f / super;
        tm.text = content;
        if (font != null)
        {
            tm.font = font;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = font.material;
                mr.sortingOrder = order;
                mr.enabled = false;
            }
        }
        go.transform.position = new Vector3(0f, 0f, -order * 0.05f);
        return tm;
    }

    private static void SetRect(SpriteRenderer sr, float rx, float ry, float rw, float rh)
    {
        if (sr == null || sr.sprite == null) return;
        float wx = (rx + rw * 0.5f) - UiW * 0.5f;
        float wy = UiH * 0.5f - (ry + rh * 0.5f);
        float z = sr.transform.position.z;
        sr.transform.position = new Vector3(wx, wy, z);
        Vector2 b = sr.sprite.bounds.size;
        sr.transform.localScale = new Vector3(b.x > 0.001f ? rw / b.x : 1f, b.y > 0.001f ? rh / b.y : 1f, 1f);
    }

    private static void PositionText(TextMesh tm, float gx, float gy, float scale, Color col)
    {
        if (tm == null) return;
        float z = tm.transform.position.z;
        tm.transform.position = new Vector3(gx - UiW * 0.5f, UiH * 0.5f - gy, z);
        tm.transform.localScale = new Vector3(scale, scale, 1f);
        tm.color = col;
    }

    private static Texture2D MakeSolid(Color c)
    {
        Texture2D t = PixelSpriteFactory.CreateBlankTex(2, 2);
        for (int i = 0; i < 4; i++) t.SetPixel(i % 2, i / 2, c);
        t.Apply();
        return t;
    }

    private static Sprite ToSprite(Texture2D tex)
    {
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        return 1f - inv * inv * inv;
    }
}
#endif
