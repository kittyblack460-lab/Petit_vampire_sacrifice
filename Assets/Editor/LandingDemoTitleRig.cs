#if UNITY_EDITOR
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Headless SpriteRenderer mirror of LandingGothicTitle + LandingGothicTitleFx
/// for LandingDemoRecorder so captured PNG/GIF frames match runtime OnGUI 1:1.
/// </summary>
internal sealed class LandingDemoTitleRig
{
    private const float Width = 1024f;
    private const float Height = 550f;

    private readonly SpriteRenderer _haloOuter;
    private readonly SpriteRenderer _haloInner;
    private readonly SpriteRenderer[] _mistSrs;
    private readonly SpriteRenderer[] _emberCoreSrs;
    private readonly SpriteRenderer[] _emberHaloSrs;
    private readonly SpriteRenderer _leftWingSr;
    private readonly SpriteRenderer _rightWingSr;
    private readonly SpriteRenderer _bodySr;
    private readonly SpriteRenderer _sheenSr;
    private Sprite _sheenSprite;

    private readonly SpriteRenderer[] _eyeOuterSrs = new SpriteRenderer[2];
    private readonly SpriteRenderer[] _eyeCoreSrs = new SpriteRenderer[2];
    private readonly SpriteRenderer[] _eyePinSrs = new SpriteRenderer[2];
    private readonly SpriteRenderer[] _eyeStreakSrs = new SpriteRenderer[2];

    private readonly SpriteRenderer[] _sparkleGlowSrs = new SpriteRenderer[4];
    private readonly SpriteRenderer[] _sparkleStarSrs = new SpriteRenderer[4];

    public LandingDemoTitleRig(Sprite whiteSp)
    {
        LandingGothicTitleFx.EnsureAssets();

        Sprite haloSp = ToSprite(LandingGothicTitleFx.HaloTex);
        Sprite eyeGlowSp = ToSprite(LandingGothicTitleFx.EyeGlowTex);
        Sprite mistSp = ToSprite(LandingGothicTitleFx.MistTex);
        Sprite sparkleSp = ToSprite(LandingGothicTitleFx.SparkleTex);

        // Orders 11..19 fit right between sky bats (10) and characters (20)
        _haloOuter = MakeQuad("TitleHaloOuter", haloSp, Color.clear, 11);
        _haloInner = MakeQuad("TitleHaloInner", haloSp, Color.clear, 12);

        _mistSrs = new SpriteRenderer[LandingGothicTitleFx.MistCount];
        for (int i = 0; i < _mistSrs.Length; i++)
        {
            bool front = (i == LandingGothicTitleFx.MistCount - 1);
            _mistSrs[i] = MakeQuad("TitleMist_" + i, mistSp, Color.clear, front ? 21 : 13);
        }

        int pCount = LandingGothicTitleFx.Particles.Length;
        _emberHaloSrs = new SpriteRenderer[pCount];
        _emberCoreSrs = new SpriteRenderer[pCount];
        for (int i = 0; i < pCount; i++)
        {
            bool front = LandingGothicTitleFx.Particles[i].InFront;
            int baseOrd = front ? 20 : 14;
            _emberHaloSrs[i] = MakeQuad("TitleEmberHalo_" + i, eyeGlowSp, Color.clear, baseOrd);
            _emberCoreSrs[i] = MakeQuad("TitleEmberCore_" + i, whiteSp, Color.clear, baseOrd);
        }

        if (LandingGothicTitleFx.HasSplitWings)
        {
            _leftWingSr = MakeWingQuad("TitleLeftWing", LandingGothicTitleFx.LeftWingTex, LandingGothicTitle.LeftWingPivot, 17);
            _rightWingSr = MakeWingQuad("TitleRightWing", LandingGothicTitleFx.RightWingTex, LandingGothicTitle.RightWingPivot, 17);
            _bodySr = MakeQuad("TitleBody", ToSprite(LandingGothicTitleFx.BodyTex), Color.white, 18);
        }
        else if (LandingArtCatalog.TitleCrest != null)
        {
            _bodySr = MakeQuad("TitleBody", ToSprite(LandingArtCatalog.TitleCrest), Color.white, 18);
        }

        _sheenSr = MakeQuad("TitleSheen", whiteSp, Color.clear, 19);
        _sheenSr.enabled = false;

        for (int i = 0; i < 2; i++)
        {
            _eyeOuterSrs[i] = MakeQuad("TitleEyeOuter_" + i, eyeGlowSp, Color.clear, 19);
            _eyeCoreSrs[i] = MakeQuad("TitleEyeCore_" + i, eyeGlowSp, Color.clear, 19);
            _eyePinSrs[i] = MakeQuad("TitleEyePin_" + i, whiteSp, Color.clear, 19);
            _eyeStreakSrs[i] = MakeQuad("TitleEyeStreak_" + i, whiteSp, Color.clear, 19);
        }

        for (int i = 0; i < 4; i++)
        {
            _sparkleGlowSrs[i] = MakeQuad("TitleSpGlow_" + i, eyeGlowSp, Color.clear, 19);
            _sparkleStarSrs[i] = MakeQuad("TitleSpStar_" + i, sparkleSp, Color.clear, 19);
        }
    }

    public void Update(float t)
    {
        LandingGothicTitle.TitleMotionState m = LandingGothicTitle.EvaluateMotion(t);
        Rect crestRef = LandingGothicTitle.ComputeScaledCrestRefRect(m);

        // 1. Breathing dark-crimson heartbeat halo
        float expand = 1f + 0.035f * m.HaloBreath + 0.055f * m.HeartbeatPulse;
        float cx = crestRef.x + crestRef.width * 0.5f;
        float cy = crestRef.y + crestRef.height * 0.48f;
        float hw = 590f * expand;
        float hh = 210f * expand;
        SetRefRect(_haloOuter, cx - hw * 0.5f, cy - hh * 0.5f, hw, hh);
        _haloOuter.color = new Color(0.62f, 0.05f, 0.13f, 0.17f + 0.07f * m.HaloBreath + 0.14f * m.HeartbeatPulse);

        float iw = 470f * (1f + 0.06f * m.HeartbeatPulse);
        float ih = 128f * (1f + 0.06f * m.HeartbeatPulse);
        SetRefRect(_haloInner, cx - iw * 0.5f, cy - ih * 0.5f, iw, ih);
        _haloInner.color = new Color(0.88f, 0.10f, 0.20f, 0.08f + 0.12f * m.HeartbeatPulse);

        // 2. Very light mist ribbons
        for (int i = 0; i < _mistSrs.Length; i++)
        {
            LandingGothicTitleFx.MistRibbonState r = LandingGothicTitleFx.EvaluateMist(i, t);
            SetRefRect(_mistSrs[i], r.X, r.Y, r.Width, r.Height);
            _mistSrs[i].color = r.Color;
        }

        // 3. Rising crimson embers & lunar dust
        for (int i = 0; i < _emberCoreSrs.Length; i++)
        {
            LandingGothicTitleFx.EmberFrameState p = LandingGothicTitleFx.EvaluateParticle(i, t);
            bool show = p.Alpha > 0.02f;
            _emberCoreSrs[i].enabled = show;
            _emberHaloSrs[i].enabled = show && LandingGothicTitleFx.Particles[i].IsEmber;
            if (!show) continue;

            SetRefRect(_emberCoreSrs[i], p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size);
            _emberCoreSrs[i].color = p.Color;

            if (_emberHaloSrs[i].enabled)
            {
                float hs = p.Size * 3.4f;
                SetRefRect(_emberHaloSrs[i], p.X - hs * 0.5f, p.Y - hs * 0.5f, hs, hs);
                _emberHaloSrs[i].color = new Color(p.Color.r, p.Color.g * 0.45f, p.Color.b * 0.35f, p.Alpha * 0.34f);
            }
        }

        // 4. Articulated wings & body
        if (_leftWingSr != null)
            PlacePivotedWing(_leftWingSr, crestRef, LandingGothicTitle.LeftWingPivot, -m.WingFlexDeg);
        if (_rightWingSr != null)
            PlacePivotedWing(_rightWingSr, crestRef, LandingGothicTitle.RightWingPivot, m.WingFlexDeg);
        if (_bodySr != null)
            SetRefRect(_bodySr, crestRef.x, crestRef.y, crestRef.width, crestRef.height);

        // 5. Masked diagonal light sheen
        if (m.SheenProgress > 0f && m.SheenProgress < 1f)
        {
            Texture2D sheenTex = LandingGothicTitleFx.GetUpdatedSheenTexture(m.SheenProgress);
            if (sheenTex != null)
            {
                if (_sheenSprite == null)
                    _sheenSprite = ToSprite(sheenTex);
                _sheenSr.sprite = _sheenSprite;
                _sheenSr.enabled = true;
                _sheenSr.color = Color.white;
                SetRefRect(_sheenSr, crestRef.x, crestRef.y, crestRef.width, crestRef.height);
            }
            else
            {
                _sheenSr.enabled = false;
            }
        }
        else
        {
            _sheenSr.enabled = false;
        }

        // 6. Incandescent skull eyes
        UpdateEye(0, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.LeftSkullEye), m);
        UpdateEye(1, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.RightSkullEye), m);

        // 7. Side rubies & fleur-de-lis sparkles
        UpdateRubySparkle(0, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.LeftRubyPos), m.LeftRubySparkle);
        UpdateRubySparkle(1, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.RightRubyPos), m.RightRubySparkle);
        UpdateSilverSparkle(2, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.FleurSparkleA), m.FleurSparklePrimary, 14f);
        UpdateSilverSparkle(3, LandingGothicTitle.CrestLocalToRef(crestRef, LandingGothicTitle.FleurSparkleB), m.FleurSparkleSecondary, 11f);
    }

    private void UpdateEye(int idx, Vector2 c, LandingGothicTitle.TitleMotionState m)
    {
        float fb = 1f + 0.55f * m.EyeFlare;

        float gw = 14f * fb;
        float gh = 11f * fb;
        SetRefRect(_eyeOuterSrs[idx], c.x - gw * 0.5f, c.y - gh * 0.5f, gw, gh);
        _eyeOuterSrs[idx].color = new Color(0.98f, 0.08f, 0.20f, (0.34f + 0.36f * m.EyeGlowAlpha) * Mathf.Clamp01(0.85f + 0.4f * m.EyeFlare));

        float cw = 6.5f * (1f + 0.25f * m.EyeFlare);
        float ch = 5.0f * (1f + 0.22f * m.EyeFlare);
        SetRefRect(_eyeCoreSrs[idx], c.x - cw * 0.5f, c.y - ch * 0.5f, cw, ch);
        _eyeCoreSrs[idx].color = new Color(1.0f, 0.24f, 0.34f, 0.72f + 0.28f * m.EyeGlowAlpha);

        float pw = 2.1f + 0.9f * m.EyeFlare;
        float ph = 1.7f + 0.6f * m.EyeFlare;
        SetRefRect(_eyePinSrs[idx], c.x - pw * 0.5f, c.y - ph * 0.5f, pw, ph);
        _eyePinSrs[idx].color = new Color(1.0f, 0.84f + 0.14f * m.EyeFlare, 0.88f + 0.10f * m.EyeFlare, 0.65f + 0.35f * m.EyeGlowAlpha);

        bool showStreak = m.EyeFlare > 0.08f;
        _eyeStreakSrs[idx].enabled = showStreak;
        if (showStreak)
        {
            float sw = 13f * m.EyeFlare;
            SetRefRect(_eyeStreakSrs[idx], c.x - sw * 0.5f, c.y - 0.7f, sw, 1.4f);
            _eyeStreakSrs[idx].color = new Color(1.0f, 0.55f, 0.65f, 0.78f * m.EyeFlare);
        }
    }

    private void UpdateRubySparkle(int idx, Vector2 c, float intensity)
    {
        float gw = 11f + 7f * intensity;
        _sparkleGlowSrs[idx].enabled = true;
        SetRefRect(_sparkleGlowSrs[idx], c.x - gw * 0.5f, c.y - gw * 0.5f, gw, gw);
        _sparkleGlowSrs[idx].color = new Color(0.96f, 0.14f, 0.28f, 0.20f + 0.45f * intensity);

        bool show = intensity > 0.02f;
        _sparkleStarSrs[idx].enabled = show;
        if (show)
        {
            float sz = 10f + 9f * intensity;
            SetRefRect(_sparkleStarSrs[idx], c.x - sz * 0.5f, c.y - sz * 0.5f, sz, sz);
            _sparkleStarSrs[idx].color = new Color(1.0f, 0.88f, 0.92f, intensity);
        }
    }

    private void UpdateSilverSparkle(int idx, Vector2 c, float intensity, float maxSize)
    {
        bool show = intensity > 0.02f;
        _sparkleGlowSrs[idx].enabled = show;
        _sparkleStarSrs[idx].enabled = show;
        if (!show) return;

        float gw = maxSize * 1.1f;
        SetRefRect(_sparkleGlowSrs[idx], c.x - gw * 0.5f, c.y - gw * 0.5f, gw, gw);
        _sparkleGlowSrs[idx].color = new Color(0.84f, 0.90f, 1.0f, 0.28f * intensity);

        float sz = maxSize * (0.45f + 0.55f * intensity);
        SetRefRect(_sparkleStarSrs[idx], c.x - sz * 0.5f, c.y - sz * 0.5f, sz, sz);
        _sparkleStarSrs[idx].color = new Color(0.95f, 0.97f, 1.0f, 0.92f * intensity);
    }

    private static SpriteRenderer MakeWingQuad(string name, Texture2D tex, Vector2 localPivot, int order)
    {
        if (tex == null) return null;
        Vector2 pivotNorm = new Vector2(localPivot.x / tex.width, 1f - localPivot.y / tex.height);
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivotNorm, 1f, 0, SpriteMeshType.FullRect);
        return MakeQuad(name, sp, Color.white, order);
    }

    private static void PlacePivotedWing(SpriteRenderer sr, Rect crestRef, Vector2 localPivot, float zDeg)
    {
        Vector2 refPivot = LandingGothicTitle.CrestLocalToRef(crestRef, localPivot);
        float wx = refPivot.x - Width * 0.5f;
        float wy = Height * 0.5f - refPivot.y;
        sr.transform.position = new Vector3(wx, wy, 0f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, zDeg);
        float sx = crestRef.width / LandingArtCatalog.TitleRect.width;
        float sy = crestRef.height / LandingArtCatalog.TitleRect.height;
        sr.transform.localScale = new Vector3(sx, sy, 1f);
    }

    private static SpriteRenderer MakeQuad(string name, Sprite sp, Color col, int order)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = col;
        sr.sortingOrder = order;
        return sr;
    }

    private static void SetRefRect(SpriteRenderer sr, float rx, float ry, float rw, float rh)
    {
        if (sr == null || sr.sprite == null) return;
        float wx = (rx + rw * 0.5f) - Width * 0.5f;
        float wy = Height * 0.5f - (ry + rh * 0.5f);
        sr.transform.position = new Vector3(wx, wy, 0f);
        Vector2 b = sr.sprite.bounds.size;
        sr.transform.localScale = new Vector3(b.x > 0.001f ? rw / b.x : 1f, b.y > 0.001f ? rh / b.y : 1f, 1f);
    }

    private static Sprite ToSprite(Texture2D tex)
    {
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }
}
#endif
