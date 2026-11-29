#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Headless batchmode recorder for the pixel-exact "Petit Vampires" landing screen GIF.
/// Renders the exact 1024x550 layered GothicArt/Landing composition (15 fps, 120 frames = 8s):
/// clean gothic campus backdrop, pulsing moon + twinkling stars, 14 flapping sky bats,
/// floating title crest + 8 exact crimson blood drips, 4-frame animated Vampire + 8 Charmed
/// Students with floating hearts passing BEHIND the right coffin panel, 4 exact interactive
/// coffin buttons (SOLO active at frame 0), gargoyle/skull eye glints, and stone border on top.
/// </summary>
public static class LandingDemoRecorder
{
    private const int Width = 1024;
    private const int Height = 550;
    private const float Fps = 15f;
    private const int TotalFrames = 120; // 8.0s at 15 fps

    private const float RunSpeed = 115f;
    private const float WalkFps = 9.5f;
    private const float TurnClearMargin = 60f;
    private const float TurnSpawnOffset = 55f;
    private const float BatWrapMinX = -40f;
    private const float BatWrapMaxX = 660f;

    private struct SkyBatState
    {
        public SpriteRenderer Sr;
        public float X, BaseY, SpeedX, SwoopAmp, SwoopFreq, SwoopPhase, Scale, FlapFps, FlapPhase, DepthAlpha;
    }

    private struct HeartP
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public float X, Y, Vx, Vy, Scale, Life, MaxLife, SwayPhase;
    }

    private struct CapeBatP
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public float X, Y, Vx, Vy, Scale, Life, MaxLife, FlapPhase;
    }

    public static void Record(string outDir)
    {
        string framesDir = Path.Combine(outDir, "frames");
        Directory.CreateDirectory(framesDir);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LandingArtCatalog.EnsureLoaded();

        var camGo = new GameObject("DemoCam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Height * 0.5f;
        cam.aspect = Width / (float)Height;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = LandingArtCatalog.LetterboxColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);

        Texture2D whiteTex = MakeSolid(Color.white);
        Sprite whiteSp = ToSprite(whiteTex);

        // 1. Clean gothic campus backdrop (order 0)
        if (LandingArtCatalog.BgClean != null)
            MakeRefQuad("BgClean", ToSprite(LandingArtCatalog.BgClean), 0f, 0f, Width, Height, Color.white, 0);

        // 2. Soft moon glow (order 5) + twinkling stars (order 6)
        Sprite moonGlowSp = ToSprite(BuildSoftGlowTex());
        SpriteRenderer moonGlowSr = MakeRefQuad("MoonGlow", moonGlowSp, 498f - 98f, 114f - 98f, 196f, 196f, new Color(0.72f, 0.14f, 0.20f, 0.14f), 5);

        var stars = new List<(SpriteRenderer Sr, float Freq, float Phase, float BaseAlpha)>(26);
        for (int seed = 0; seed < 80 && stars.Count < 26; seed++)
        {
            float sx = 32f + Mathf.Repeat(seed * 137.5f + 23f, 580f);
            float sy = 26f + Mathf.Repeat(seed * 53.7f + 11f, 132f);
            float dx = sx - 498f;
            float dy = sy - 114f;
            if (dx * dx + dy * dy < 68f * 68f) continue;

            int idx = stars.Count;
            float sz = (idx % 5 == 0) ? 2.2f : 1.4f;
            SpriteRenderer sr = MakeRefQuad("Star_" + idx, whiteSp, sx, sy, sz, sz, Color.white, 6);
            stars.Add((sr, 1.2f + (idx % 6) * 0.35f, idx * 0.93f, 0.22f + (idx % 4) * 0.11f));
        }

        // 3. 14 Flapping sky bats in the exact 3 gothic clusters (order 10)
        Sprite[] batSprites = new Sprite[LandingArtCatalog.BatFrameCount];
        for (int f = 0; f < LandingArtCatalog.BatFrameCount; f++)
        {
            Texture2D bt = LandingArtCatalog.GetBatFrame(f);
            if (bt != null) batSprites[f] = ToSprite(bt);
        }

        SkyBatState[] skyBats = CreateInitialSkyBats(batSprites[0]);

        // 4. Title crest (order 18) + 8 exact crimson blood drips (orders 15..17)
        Sprite titleSp = LandingArtCatalog.TitleCrest != null ? ToSprite(LandingArtCatalog.TitleCrest) : null;
        SpriteRenderer titleSr = titleSp != null
            ? MakeRefQuad("TitleCrest", titleSp, LandingArtCatalog.TitleRect.x, LandingArtCatalog.TitleRect.y, LandingArtCatalog.TitleRect.width, LandingArtCatalog.TitleRect.height, Color.white, 18)
            : null;

        Sprite dropSp = LandingArtCatalog.BloodDrop != null ? ToSprite(LandingArtCatalog.BloodDrop) : whiteSp;
        Color crimsonBorder = GameCatalog.Hex("#42050c");
        Color crimsonCore = GameCatalog.Hex("#a81020");

        int dripCount = LandingArtCatalog.DripAnchors.Length;
        var strandBorderSrs = new SpriteRenderer[dripCount];
        var strandCoreSrs = new SpriteRenderer[dripCount];
        var dropSrs = new SpriteRenderer[dripCount];
        for (int i = 0; i < dripCount; i++)
        {
            strandBorderSrs[i] = MakeRefQuad("DripBorder_" + i, whiteSp, 0f, 0f, 4f, 4f, crimsonBorder, 15);
            strandCoreSrs[i] = MakeRefQuad("DripCore_" + i, whiteSp, 0f, 0f, 2f, 4f, crimsonCore, 16);
            dropSrs[i] = MakeRefQuad("DripDrop_" + i, dropSp, 0f, 0f, LandingArtCatalog.BloodDropW, LandingArtCatalog.BloodDropH, Color.white, 17);
        }

        // 5. Vampire + 8 Charmed Students passing BEHIND the coffin (orders 20..42)
        Sprite shadowSp = ToSprite(BuildSoftShadowTex());
        Sprite heartSp = LandingArtCatalog.Heart != null ? ToSprite(LandingArtCatalog.Heart) : whiteSp;

        Sprite[] vampSprites = new Sprite[LandingArtCatalog.CharFrameCount];
        for (int f = 0; f < LandingArtCatalog.CharFrameCount; f++)
        {
            Texture2D vt = LandingArtCatalog.GetVampFrame(f);
            if (vt != null) vampSprites[f] = ToSprite(vt);
        }

        Sprite[,] girlSprites = new Sprite[LandingArtCatalog.GirlCount, LandingArtCatalog.CharFrameCount];
        for (int g = 0; g < LandingArtCatalog.GirlCount; g++)
        {
            for (int f = 0; f < LandingArtCatalog.CharFrameCount; f++)
            {
                Texture2D gt = LandingArtCatalog.GetGirlFrame(g, f);
                if (gt != null) girlSprites[g, f] = ToSprite(gt);
            }
        }

        // Depth order by footY (orders 22..38)
        int vampSlot = LandingArtCatalog.GirlCount;
        int[] depthOrder = new int[vampSlot + 1];
        for (int i = 0; i <= vampSlot; i++) depthOrder[i] = i;
        Array.Sort(depthOrder, (a, b) =>
        {
            float ya = a == vampSlot ? LandingArtCatalog.VampireSpec.FootY : LandingArtCatalog.GirlSpecs[a].FootY;
            float yb = b == vampSlot ? LandingArtCatalog.VampireSpec.FootY : LandingArtCatalog.GirlSpecs[b].FootY;
            int cmp = ya.CompareTo(yb);
            return cmp != 0 ? cmp : a.CompareTo(b);
        });
        int[] slotSortingOrder = new int[vampSlot + 1];
        for (int k = 0; k < depthOrder.Length; k++)
            slotSortingOrder[depthOrder[k]] = 22 + k * 2;

        SpriteRenderer vampShadowSr = MakeRefQuad("VampShadow", shadowSp, 0f, 0f, 48f, 11f, new Color(0.03f, 0.01f, 0.06f, 0.34f), 20);
        SpriteRenderer vampSr = MakeRefQuad("Vampire", vampSprites[0], 0f, 0f, LandingArtCatalog.VampireSpec.FrameW, LandingArtCatalog.VampireSpec.FrameH, Color.white, slotSortingOrder[vampSlot]);

        var girlShadowSrs = new SpriteRenderer[LandingArtCatalog.GirlCount];
        var girlSrs = new SpriteRenderer[LandingArtCatalog.GirlCount];
        float[] girlLags = new float[LandingArtCatalog.GirlCount];
        float[] girlPhases = { 0.12f, 0.38f, 0.64f, 0.24f, 0.78f, 0.48f, 0.18f, 0.56f };
        float[] girlBobs = { 1.6f, 1.4f, 1.8f, 1.3f, 1.9f, 1.5f, 1.7f, 1.4f };
        float[] heartTimers = new float[LandingArtCatalog.GirlCount];
        float maxLag = 0f;

        for (int i = 0; i < LandingArtCatalog.GirlCount; i++)
        {
            LandingArtCatalog.CharacterSpec spec = LandingArtCatalog.GirlSpecs[i];
            girlLags[i] = LandingArtCatalog.VampireSpec.CenterX - spec.CenterX;
            if (girlLags[i] > maxLag) maxLag = girlLags[i];
            heartTimers[i] = 0.25f + (i % 4) * 0.22f;

            girlShadowSrs[i] = MakeRefQuad("GirlShadow_" + i, shadowSp, 0f, 0f, spec.OrigW * 0.66f, 9f, new Color(0.03f, 0.01f, 0.06f, 0.30f), 20);
            girlSrs[i] = MakeRefQuad("Girl_" + i, girlSprites[i, 0], 0f, 0f, spec.FrameW, spec.FrameH, Color.white, slotSortingOrder[i]);
        }

        // Seed 8 floating hearts for frame 0 fidelity (order 42)
        var hearts = new List<HeartP>(40);
        SeedInitialHearts(hearts, heartSp);
        var capeBats = new List<CapeBatP>(10);

        // 6. Coffin panel (order 50) + 4 exact interactive buttons (order 55) + active rim glow (order 56)
        Texture2D coffinTex = LandingSarcophagusArt.GetSarcophagusTexture();
        if (coffinTex != null)
            MakeRefQuad("CoffinPanel", ToSprite(coffinTex), LandingArtCatalog.CoffinRect.x, LandingArtCatalog.CoffinRect.y, LandingArtCatalog.CoffinRect.width, LandingArtCatalog.CoffinRect.height, Color.white, 50);

        var btnActiveSprites = new Sprite[LandingArtCatalog.ButtonCount];
        var btnDarkSprites = new Sprite[LandingArtCatalog.ButtonCount];
        var btnSrs = new SpriteRenderer[LandingArtCatalog.ButtonCount];
        for (int i = 0; i < LandingArtCatalog.ButtonCount; i++)
        {
            Texture2D act = LandingArtCatalog.GetButtonTex(i, true);
            Texture2D drk = LandingArtCatalog.GetButtonTex(i, false);
            btnActiveSprites[i] = act != null ? ToSprite(act) : whiteSp;
            btnDarkSprites[i] = drk != null ? ToSprite(drk) : whiteSp;
            Rect br = LandingArtCatalog.ButtonRects[i];
            btnSrs[i] = MakeRefQuad("Btn_" + i, i == 0 ? btnActiveSprites[i] : btnDarkSprites[i], br.x, br.y, br.width, br.height, Color.white, 55);
        }

        // 7. Subtle gargoyle & skull eye glints (order 60)
        SpriteRenderer[] gargL = {
            MakeRefQuad("GargLEye0", whiteSp, 245f, 290f, 2.2f, 2.2f, Color.clear, 60),
            MakeRefQuad("GargLEye1", whiteSp, 250f, 290f, 2.2f, 2.2f, Color.clear, 60)
        };
        SpriteRenderer[] gargR = {
            MakeRefQuad("GargREye0", whiteSp, 560f, 290f, 2.2f, 2.2f, Color.clear, 60),
            MakeRefQuad("GargREye1", whiteSp, 565f, 290f, 2.2f, 2.2f, Color.clear, 60)
        };
        SpriteRenderer[] skullEyes = {
            MakeRefQuad("CoffinSkullL", whiteSp, 795.5f, 44.5f, 2.2f, 2.2f, Color.clear, 60),
            MakeRefQuad("CoffinSkullR", whiteSp, 804.5f, 44.5f, 2.2f, 2.2f, Color.clear, 60)
        };

        // 8. Outer stone border frame ON TOP (order 70)
        if (LandingArtCatalog.BorderFrame != null)
            MakeRefQuad("BorderFrame", ToSprite(LandingArtCatalog.BorderFrame), 0f, 0f, Width, Height, Color.white, 70);

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        var outTex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

        float dt = 1f / Fps;
        bool goingRight = true;
        float vampX = LandingArtCatalog.VampireSpec.CenterX;
        float batTimer = 0.55f;

        for (int frame = 0; frame < TotalFrames; frame++)
        {
            float t = frame * dt;
            float step = frame == 0 ? 0f : dt;

            // Advance chase after frame 0 so frame 0 is 100% pixel-exact to the reference image
            if (step > 0f)
            {
                float dirSignStep = goingRight ? 1f : -1f;
                vampX += dirSignStep * RunSpeed * step;

                if (goingRight && (vampX - maxLag) > Width + TurnClearMargin)
                {
                    goingRight = false;
                    vampX = Width + TurnSpawnOffset;
                }
                else if (!goingRight && (vampX + maxLag) < -TurnClearMargin)
                {
                    goingRight = true;
                    vampX = -TurnSpawnOffset;
                }

                // Sky bats glide
                float batSpan = BatWrapMaxX - BatWrapMinX;
                for (int i = 0; i < skyBats.Length; i++)
                {
                    skyBats[i].X += skyBats[i].SpeedX * step;
                    if (skyBats[i].X > BatWrapMaxX) skyBats[i].X -= batSpan;
                    else if (skyBats[i].X < BatWrapMinX) skyBats[i].X += batSpan;
                }

                // Cape mini-bats
                batTimer -= step;
                if (batTimer <= 0f)
                {
                    batTimer = 0.75f + Mathf.Repeat(t * 0.63f, 0.65f);
                    if (vampX > 20f && vampX < 640f && capeBats.Count < 10 && batSprites[0] != null)
                    {
                        var go = new GameObject("CapeBat");
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = batSprites[0];
                        sr.sortingOrder = 40;
                        capeBats.Add(new CapeBatP
                        {
                            Go = go,
                            Sr = sr,
                            X = vampX - dirSignStep * 26f,
                            Y = LandingArtCatalog.VampireSpec.OrigY + 42f + Mathf.Sin(t * 3.1f) * 10f,
                            Vx = -dirSignStep * (24f + Mathf.Repeat(t * 19f, 22f)),
                            Vy = -(28f + Mathf.Repeat(t * 13f, 18f)),
                            Scale = 0.56f + Mathf.Repeat(t * 0.37f, 0.24f),
                            Life = 1.15f,
                            MaxLife = 1.15f,
                            FlapPhase = t * 5f
                        });
                    }
                }

                // Emit hearts above charmed girls
                for (int i = 0; i < LandingArtCatalog.GirlCount; i++)
                {
                    heartTimers[i] -= step;
                    if (heartTimers[i] <= 0f)
                    {
                        heartTimers[i] = 0.70f + ((i * 37 + Mathf.FloorToInt(t * 10f)) % 5) * 0.18f;
                        float gx = vampX - dirSignStep * girlLags[i];
                        if (gx > 18f && gx < 635f && hearts.Count < 36)
                        {
                            float jitterX = ((i % 3) - 1) * 7f;
                            AddHeart(
                                hearts, heartSp,
                                gx + dirSignStep * 6f + jitterX,
                                LandingArtCatalog.GirlSpecs[i].OrigY - 6f,
                                dirSignStep * (14f + (i % 3) * 5f),
                                -(26f + (i % 4) * 5f),
                                0.72f + (i % 4) * 0.10f,
                                1.15f + (i % 3) * 0.18f,
                                1.35f,
                                t * 2.1f + i * 1.1f);
                        }
                    }
                }

                for (int i = hearts.Count - 1; i >= 0; i--)
                {
                    HeartP h = hearts[i];
                    h.Life -= step;
                    if (h.Life <= 0f)
                    {
                        UnityEngine.Object.DestroyImmediate(h.Go);
                        hearts.RemoveAt(i);
                        continue;
                    }
                    h.X += (h.Vx + Mathf.Sin(t * 4.8f + h.SwayPhase) * 14f) * step;
                    h.Y += h.Vy * step;
                    hearts[i] = h;
                }

                for (int i = capeBats.Count - 1; i >= 0; i--)
                {
                    CapeBatP b = capeBats[i];
                    b.Life -= step;
                    if (b.Life <= 0f)
                    {
                        UnityEngine.Object.DestroyImmediate(b.Go);
                        capeBats.RemoveAt(i);
                        continue;
                    }
                    b.X += b.Vx * step;
                    b.Y += (b.Vy + Mathf.Sin(t * 7f + b.FlapPhase) * 12f) * step;
                    capeBats[i] = b;
                }
            }

            // Update moon glow & stars
            float moonPulse = 0.5f + 0.5f * Mathf.Sin(t * 1.15f);
            float glowDiam = 196f + moonPulse * 16f;
            SetRefRect(moonGlowSr, 498f - glowDiam * 0.5f, 114f - glowDiam * 0.5f, glowDiam, glowDiam);
            moonGlowSr.color = new Color(0.72f, 0.14f, 0.20f, 0.12f + 0.06f * moonPulse);

            for (int i = 0; i < stars.Count; i++)
            {
                var s = stars[i];
                float tw = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * s.Freq + s.Phase));
                s.Sr.color = new Color(1.0f, 0.86f, 0.88f, s.BaseAlpha * tw);
            }

            // Update 14 sky bats
            for (int i = 0; i < skyBats.Length; i++)
            {
                SkyBatState b = skyBats[i];
                int bf = Mathf.FloorToInt(t * b.FlapFps + b.FlapPhase) % LandingArtCatalog.BatFrameCount;
                if (batSprites[bf] != null) b.Sr.sprite = batSprites[bf];
                b.Sr.flipX = b.SpeedX < 0f;
                float swoopY = b.BaseY + Mathf.Sin(t * b.SwoopFreq + b.SwoopPhase) * b.SwoopAmp;
                float bw = LandingArtCatalog.BatW * b.Scale;
                float bh = LandingArtCatalog.BatH * b.Scale;
                SetRefRect(b.Sr, b.X - bw * 0.5f, swoopY - bh * 0.5f, bw, bh);
                float tint = Mathf.Lerp(0.84f, 1f, b.DepthAlpha);
                b.Sr.color = new Color(1f, tint * 0.90f, tint * 0.92f, b.DepthAlpha);
            }

            // Update title float & 8 exact crimson blood drips
            float titleDy = LandingGothicTitle.ComputeFloatOffsetY(t);
            if (titleSr != null)
            {
                Rect tr = LandingArtCatalog.TitleRect;
                SetRefRect(titleSr, tr.x, tr.y + titleDy, tr.width, tr.height);
            }

            for (int i = 0; i < dripCount; i++)
            {
                LandingArtCatalog.DripAnchor a = LandingArtCatalog.DripAnchors[i];
                LandingGothicTitle.DripFrameState st = LandingGothicTitle.EvaluateDrip(i, t);
                float ax = a.X;
                float ay = a.Y + titleDy;

                bool showStrand = st.ShowStrand && st.StrandLen > 0.5f;
                strandBorderSrs[i].enabled = showStrand;
                strandCoreSrs[i].enabled = showStrand;
                if (showStrand)
                {
                    SetRefRect(strandBorderSrs[i], ax - 2f, ay, 4f, st.StrandLen);
                    strandBorderSrs[i].color = new Color(crimsonBorder.r, crimsonBorder.g, crimsonBorder.b, st.StrandAlpha * 0.92f);
                    SetRefRect(strandCoreSrs[i], ax - 1f, ay, 2f, st.StrandLen);
                    strandCoreSrs[i].color = new Color(crimsonCore.r, crimsonCore.g, crimsonCore.b, st.StrandAlpha);
                }

                bool showDrop = st.ShowDrop && st.DropAlpha > 0.01f;
                dropSrs[i].enabled = showDrop;
                if (showDrop)
                {
                    float dw = LandingArtCatalog.BloodDropW * st.DropScaleX;
                    float dh = LandingArtCatalog.BloodDropH * st.DropScaleY;
                    SetRefRect(dropSrs[i], ax - dw * 0.5f, ay + st.DropOffsetY - dh * 0.22f, dw, dh);
                    dropSrs[i].color = new Color(1f, 1f, 1f, st.DropAlpha);
                }
            }

            // Update Vampire & 8 Charmed Students
            float dirSign = goingRight ? 1f : -1f;
            float bobRamp = Mathf.Clamp01(t * 5f);

            int vFrame = Mathf.FloorToInt(t * WalkFps) & 3;
            float vBob = Mathf.Abs(Mathf.Sin(t * WalkFps * Mathf.PI * 0.5f)) * 2.0f * bobRamp;
            if (vampSprites[vFrame] != null) vampSr.sprite = vampSprites[vFrame];
            vampSr.flipX = !goingRight;
            PlaceCharacter(vampSr, vampShadowSr, LandingArtCatalog.VampireSpec, vampX, vBob, goingRight, 48f, 11f);

            for (int i = 0; i < LandingArtCatalog.GirlCount; i++)
            {
                LandingArtCatalog.CharacterSpec spec = LandingArtCatalog.GirlSpecs[i];
                float gx = vampX - dirSign * girlLags[i];
                float gt = t * WalkFps + girlPhases[i];
                int gFrame = Mathf.FloorToInt(gt) & 3;
                float gBob = Mathf.Abs(Mathf.Sin(gt * Mathf.PI * 0.5f)) * girlBobs[i] * bobRamp;
                if (girlSprites[i, gFrame] != null) girlSrs[i].sprite = girlSprites[i, gFrame];
                girlSrs[i].flipX = !goingRight;
                PlaceCharacter(girlSrs[i], girlShadowSrs[i], spec, gx, gBob, goingRight, spec.OrigW * 0.66f, 9f);
            }

            // Update cape bats & floating hearts
            for (int i = 0; i < capeBats.Count; i++)
            {
                CapeBatP b = capeBats[i];
                int bf = Mathf.FloorToInt(t * 12f + b.FlapPhase) % LandingArtCatalog.BatFrameCount;
                if (batSprites[bf] != null) b.Sr.sprite = batSprites[bf];
                b.Sr.flipX = b.Vx < 0f;
                float bw = LandingArtCatalog.BatW * b.Scale;
                float bh = LandingArtCatalog.BatH * b.Scale;
                SetRefRect(b.Sr, b.X - bw * 0.5f, b.Y - bh * 0.5f, bw, bh);
                b.Sr.color = new Color(1f, 0.92f, 0.96f, Mathf.Clamp01(b.Life / b.MaxLife) * 0.90f);
            }

            for (int i = 0; i < hearts.Count; i++)
            {
                HeartP h = hearts[i];
                float norm = Mathf.Clamp01(h.Life / Mathf.Max(0.01f, h.MaxLife));
                float a = norm < 0.25f ? (norm / 0.25f) : 1f;
                float hw = LandingArtCatalog.HeartW * h.Scale;
                float hh = LandingArtCatalog.HeartH * h.Scale;
                SetRefRect(h.Sr, h.X - hw * 0.5f, h.Y - hh * 0.5f, hw, hh);
                h.Sr.color = new Color(1f, 1f, 1f, a * 0.96f);
            }

            // Button focus cycle: SOLO active at frame 0..44, cycles cleanly through buttons, returns to SOLO
            int focusIdx = frame < 45 ? 0 : (frame < 65 ? 1 : (frame < 85 ? 2 : (frame < 105 ? 3 : 0)));
            for (int i = 0; i < LandingArtCatalog.ButtonCount; i++)
            {
                btnSrs[i].sprite = (i == focusIdx) ? btnActiveSprites[i] : btnDarkSprites[i];
            }

            // Gargoyle & skull eye glints
            float g1 = 0.14f + 0.28f * (0.5f + 0.5f * Mathf.Sin(t * 1.45f));
            float g2 = 0.14f + 0.28f * (0.5f + 0.5f * Mathf.Sin(t * 1.45f + 1.9f));
            float sk = 0.12f + 0.26f * (0.5f + 0.5f * Mathf.Sin(t * 1.25f + 0.8f));
            gargL[0].color = gargL[1].color = new Color(0.82f, 0.22f, 0.42f, g1);
            gargR[0].color = gargR[1].color = new Color(0.82f, 0.22f, 0.42f, g2);
            skullEyes[0].color = skullEyes[1].color = new Color(0.95f, 0.18f, 0.30f, sk);

            RenderTexture prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            outTex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            outTex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prevActive;

            File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frame:D3}.png"), outTex.EncodeToPNG());
        }

        rt.Release();
    }

    private static void PlaceCharacter(
        SpriteRenderer sr, SpriteRenderer shadowSr, LandingArtCatalog.CharacterSpec spec,
        float cx, float bob, bool goingRight, float shadowW, float shadowH)
    {
        float leftOffsetRight = spec.CenterX - (spec.OrigX - spec.PadX);
        float rx = goingRight ? (cx - leftOffsetRight) : (cx - (spec.FrameW - leftOffsetRight));
        float ry = (spec.OrigY - spec.PadY) - bob;
        SetRefRect(sr, rx, ry, spec.FrameW, spec.FrameH);
        SetRefRect(shadowSr, cx - shadowW * 0.5f, spec.FootY - shadowH * 0.55f, shadowW, shadowH);
    }

    private static SkyBatState[] CreateInitialSkyBats(Sprite initialSprite)
    {
        SkyBatState[] bats = new SkyBatState[14];
        bats[0]  = MakeSkyBat(0,  initialSprite, 104f, 184f,  24f, 5.5f, 1.8f, 0.2f, 0.92f, 10.5f, 0.0f, 0.95f);
        bats[1]  = MakeSkyBat(1,  initialSprite, 124f, 174f,  21f, 4.5f, 2.1f, 1.4f, 0.72f, 11.8f, 1.1f, 0.86f);
        bats[2]  = MakeSkyBat(2,  initialSprite, 142f, 198f,  26f, 6.0f, 1.6f, 2.5f, 0.84f,  9.8f, 2.0f, 0.92f);
        bats[3]  = MakeSkyBat(3,  initialSprite,  96f, 212f,  19f, 4.0f, 2.3f, 3.8f, 0.62f, 12.2f, 0.6f, 0.78f);
        bats[4]  = MakeSkyBat(4,  initialSprite, 148f, 222f,  22f, 5.0f, 1.9f, 5.1f, 0.54f, 11.2f, 1.7f, 0.74f);
        bats[5]  = MakeSkyBat(5,  initialSprite, 398f, 224f,  27f, 6.2f, 1.7f, 0.9f, 1.02f,  9.4f, 0.3f, 0.96f);
        bats[6]  = MakeSkyBat(6,  initialSprite, 422f, 212f,  24f, 5.0f, 2.0f, 2.2f, 0.86f, 10.6f, 1.5f, 0.92f);
        bats[7]  = MakeSkyBat(7,  initialSprite, 446f, 232f,  29f, 6.8f, 1.5f, 3.4f, 0.96f,  9.0f, 2.4f, 0.95f);
        bats[8]  = MakeSkyBat(8,  initialSprite, 412f, 248f, -18f, 4.8f, 2.2f, 4.7f, 0.68f, 11.6f, 0.8f, 0.82f);
        bats[9]  = MakeSkyBat(9,  initialSprite, 462f, 258f,  23f, 5.2f, 1.8f, 1.1f, 0.76f, 10.2f, 1.9f, 0.88f);
        bats[10] = MakeSkyBat(10, initialSprite, 392f, 268f,  20f, 4.2f, 2.4f, 5.5f, 0.56f, 12.6f, 2.7f, 0.76f);
        bats[11] = MakeSkyBat(11, initialSprite, 248f, 152f,  15f, 3.6f, 1.5f, 0.7f, 0.50f, 11.4f, 0.5f, 0.66f);
        bats[12] = MakeSkyBat(12, initialSprite, 332f, 166f, -14f, 3.8f, 1.9f, 2.9f, 0.46f, 12.4f, 1.4f, 0.62f);
        bats[13] = MakeSkyBat(13, initialSprite, 544f, 178f, -17f, 4.4f, 1.7f, 4.1f, 0.58f, 10.8f, 2.2f, 0.72f);
        return bats;
    }

    private static SkyBatState MakeSkyBat(
        int idx, Sprite sp, float x, float baseY, float speedX, float swoopAmp, float swoopFreq,
        float swoopPhase, float scale, float flapFps, float flapPhase, float depthAlpha)
    {
        SpriteRenderer sr = MakeRefQuad("SkyBat_" + idx, sp, x, baseY, LandingArtCatalog.BatW * scale, LandingArtCatalog.BatH * scale, Color.white, 10);
        return new SkyBatState
        {
            Sr = sr, X = x, BaseY = baseY, SpeedX = speedX, SwoopAmp = swoopAmp, SwoopFreq = swoopFreq,
            SwoopPhase = swoopPhase, Scale = scale, FlapFps = flapFps, FlapPhase = flapPhase, DepthAlpha = depthAlpha
        };
    }

    private static void SeedInitialHearts(List<HeartP> hearts, Sprite heartSp)
    {
        float[] hx = { 386f, 344f, 308f, 266f, 214f, 168f, 122f, 68f };
        float[] hy = { 370f, 348f, 364f, 352f, 344f, 362f, 348f, 358f };
        float[] hs = { 0.92f, 0.78f, 1.00f, 0.84f, 0.76f, 0.96f, 0.80f, 0.88f };
        float[] hl = { 1.05f, 0.88f, 1.15f, 0.92f, 0.78f, 1.02f, 0.85f, 0.96f };
        for (int i = 0; i < hx.Length; i++)
            AddHeart(hearts, heartSp, hx[i], hy[i], 16f + (i % 3) * 5f, -26f - (i % 3) * 6f, hs[i], hl[i], 1.25f, i * 0.9f);
    }

    private static void AddHeart(
        List<HeartP> list, Sprite sp, float x, float y, float vx, float vy,
        float scale, float life, float maxLife, float swayPhase)
    {
        var go = new GameObject("FloatHeart");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = 42;
        list.Add(new HeartP { Go = go, Sr = sr, X = x, Y = y, Vx = vx, Vy = vy, Scale = scale, Life = life, MaxLife = maxLife, SwayPhase = swayPhase });
    }

    private static SpriteRenderer MakeRefQuad(string name, Sprite sp, float rx, float ry, float rw, float rh, Color col, int order)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = col;
        sr.sortingOrder = order;
        SetRefRect(sr, rx, ry, rw, rh);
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

    private static Texture2D MakeSolid(Color c)
    {
        Texture2D t = PixelSpriteFactory.CreateBlankTex(2, 2);
        for (int i = 0; i < 4; i++) t.SetPixel(i % 2, i / 2, c);
        t.Apply();
        return t;
    }

    private static Sprite ToSprite(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    private static Texture2D BuildSoftGlowTex()
    {
        const int size = 64;
        Texture2D tex = PixelSpriteFactory.CreateBlankTex(size, size);
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y + 0.5f - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = dist < 1f ? Mathf.Pow(1f - dist, 2.2f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildSoftShadowTex()
    {
        const int w = 24, h = 10;
        Texture2D tex = PixelSpriteFactory.CreateBlankTex(w, h);
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f - h * 0.5f) / (h * 0.5f);
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                float d = nx * nx + ny * ny;
                float a = d < 1f ? Mathf.Pow(1f - d, 1.4f) : 0f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
#endif
