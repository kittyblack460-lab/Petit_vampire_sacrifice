using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Landing chase in 1024x550 reference space. Gameplay sprites share their foot
    /// anchors with the original title artwork, which remains available as a fallback.
    /// </summary>
    internal sealed class LandingChaseAnimation
    {
        private struct ChaserGirl
        {
            public int Index;
            public LandingArtCatalog.CharacterSpec Spec;
            public float LagDistance;
            public float PhaseOffset;
            public float BobAmp;
            public float HeartEmitTimer;
        }

        private struct FloatingHeart
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Scale;
            public float Life;
            public float MaxLife;
            public float SwayPhase;
        }

        private struct CapeBat
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Scale;
            public float Life;
            public float MaxLife;
            public float FlapPhase;
        }

        private const float RunSpeed = 115f;
        private const float WalkFps = 9.5f;
        // Reverse under the opaque part of the coffin, before emerging on its far side.
        private const float RightTurnX = 805f;
        private const float LeftTurnX = -85f;
        private const float VampireScale = 84f; // reference pixels per world unit
        private const float StudentScale = 58f;
        private const float ExtraSpacing = 4f;
        private readonly Texture2D[] _studentRuns = new Texture2D[LandingArtCatalog.GirlCount];

        private readonly ChaserGirl[] _girls = new ChaserGirl[LandingArtCatalog.GirlCount];
        private readonly int[] _drawOrder = new int[LandingArtCatalog.GirlCount + 1];
        private readonly List<FloatingHeart> _hearts = new List<FloatingHeart>(40);
        private readonly List<CapeBat> _capeBats = new List<CapeBat>(12);

        private float _vampireX;
        private bool _goingRight = true;
        private float _animTime;
        private float _batTimer;
        private float _maxLagDistance;
        private bool _initialized;

        private Texture2D _shadowTex;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            Reset();
        }

        public void Reset()
        {
            _initialized = true;
            LandingArtCatalog.EnsureLoaded();

            LandingArtCatalog.CharacterSpec vampSpec = LandingArtCatalog.VampireSpec;
            LandingArtCatalog.CharacterSpec[] girlSpecs = LandingArtCatalog.GirlSpecs;

            // Stagger the strides and leave room for the wider hairstyles.
            float[] phases = { 0.12f, 0.38f, 0.64f, 0.24f, 0.78f, 0.48f, 0.18f, 0.56f };
            float[] bobs = { 1.6f, 1.4f, 1.8f, 1.3f, 1.9f, 1.5f, 1.7f, 1.4f };

            _maxLagDistance = 0f;
            for (int i = 0; i < LandingArtCatalog.GirlCount; i++)
            {
                LandingArtCatalog.CharacterSpec spec = girlSpecs[i];
                _studentRuns[i] = PixelArtCache.LoadArtTex("Landing/Chase/" + GameCatalog.GirlTypes[i].Id);
                float lag = vampSpec.CenterX - spec.CenterX + (i + 1) * ExtraSpacing;
                if (lag > _maxLagDistance) _maxLagDistance = lag;

                _girls[i] = new ChaserGirl
                {
                    Index = i,
                    Spec = spec,
                    LagDistance = lag,
                    PhaseOffset = phases[i],
                    BobAmp = bobs[i],
                    HeartEmitTimer = 0.25f + (i % 4) * 0.22f
                };
            }

            // Precompute static depth sort by footY (smaller footY = further back, drawn first)
            int vampSlot = LandingArtCatalog.GirlCount;
            for (int i = 0; i <= vampSlot; i++) _drawOrder[i] = i;
            Array.Sort(_drawOrder, (a, b) =>
            {
                float ya = a == vampSlot ? vampSpec.FootY : _girls[a].Spec.FootY;
                float yb = b == vampSlot ? vampSpec.FootY : _girls[b].Spec.FootY;
                int cmp = ya.CompareTo(yb);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });

            _goingRight = true;
            _vampireX = vampSpec.CenterX + _girls.Length * ExtraSpacing;
            _animTime = 0f;
            _batTimer = 0.55f;

            _hearts.Clear();
            _capeBats.Clear();
            SeedInitialHearts();

            if (_shadowTex == null)
                _shadowTex = BuildSoftOvalShadowTexture();
        }

        private void SeedInitialHearts()
        {
            // Keep each heart above its student, clear of the second row.
            float[] hs = { 0.92f, 0.78f, 1.00f, 0.84f, 0.76f, 0.96f, 0.80f, 0.88f };
            float[] hl = { 1.05f, 0.88f, 1.15f, 0.92f, 0.78f, 1.02f, 0.85f, 0.96f };

            for (int i = 0; i < _girls.Length; i++)
            {
                _hearts.Add(new FloatingHeart
                {
                    X = _vampireX - _girls[i].LagDistance,
                    Y = _girls[i].Spec.OrigY - 28f,
                    Vx = 16f + (i % 3) * 5f,
                    Vy = -26f - (i % 3) * 6f,
                    Scale = hs[i],
                    Life = hl[i],
                    MaxLife = 1.25f,
                    SwayPhase = i * 0.9f
                });
            }
        }

        public void Update(float dt)
        {
            if (!_initialized) Initialize();
            float step = Mathf.Min(0.06f, Mathf.Max(0f, dt));
            _animTime += step;

            float dirSign = _goingRight ? 1f : -1f;
            _vampireX += dirSign * RunSpeed * step;

            // Turnaround once the trailing student clears the edge (behind coffin & stone frame)
            if (_goingRight)
            {
                float tailX = _vampireX - _maxLagDistance;
                if (tailX > RightTurnX)
                {
                    _goingRight = false;
                    _vampireX = RightTurnX;
                }
            }
            else
            {
                float tailX = _vampireX + _maxLagDistance;
                if (tailX < LeftTurnX)
                {
                    _goingRight = true;
                    _vampireX = LeftTurnX;
                }
            }

            // Occasional tiny trailing bat flapping off the vampire's cape
            _batTimer -= step;
            if (_batTimer <= 0f)
            {
                _batTimer = 0.75f + Mathf.Repeat(_animTime * 0.63f, 0.65f);
                if (_vampireX > 20f && _vampireX < 640f && _capeBats.Count < 10)
                {
                    _capeBats.Add(new CapeBat
                    {
                        X = _vampireX - dirSign * 26f,
                        Y = LandingArtCatalog.VampireSpec.OrigY + 42f + Mathf.Sin(_animTime * 3.1f) * 10f,
                        Vx = -dirSign * (24f + Mathf.Repeat(_animTime * 19f, 22f)),
                        Vy = -(28f + Mathf.Repeat(_animTime * 13f, 18f)),
                        Scale = 0.56f + Mathf.Repeat(_animTime * 0.37f, 0.24f),
                        Life = 1.15f,
                        MaxLife = 1.15f,
                        FlapPhase = _animTime * 5f
                    });
                }
            }

            // Continuous floating pixel hearts rising above each charmed student
            for (int i = 0; i < _girls.Length; i++)
            {
                _girls[i].HeartEmitTimer -= step;
                if (_girls[i].HeartEmitTimer <= 0f)
                {
                    _girls[i].HeartEmitTimer = 0.70f + ((i * 37 + Mathf.FloorToInt(_animTime * 10f)) % 5) * 0.18f;
                    float gx = _vampireX - dirSign * _girls[i].LagDistance;
                    if (gx > 18f && gx < 635f && _hearts.Count < 36)
                    {
                        float jitterX = ((i % 3) - 1) * 7f;
                        _hearts.Add(new FloatingHeart
                        {
                            X = gx + dirSign * 6f + jitterX,
                            Y = _girls[i].Spec.OrigY - 18f,
                            Vx = dirSign * (14f + (i % 3) * 5f),
                            Vy = -(26f + (i % 4) * 5f),
                            Scale = 0.72f + (i % 4) * 0.10f,
                            Life = 1.15f + (i % 3) * 0.18f,
                            MaxLife = 1.35f,
                            SwayPhase = _animTime * 2.1f + i * 1.1f
                        });
                    }
                }
            }

            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                FloatingHeart h = _hearts[i];
                h.Life -= step;
                if (h.Life <= 0f)
                {
                    _hearts.RemoveAt(i);
                    continue;
                }
                h.X += (h.Vx + Mathf.Sin(_animTime * 4.8f + h.SwayPhase) * 14f) * step;
                h.Y += h.Vy * step;
                _hearts[i] = h;
            }

            for (int i = _capeBats.Count - 1; i >= 0; i--)
            {
                CapeBat b = _capeBats[i];
                b.Life -= step;
                if (b.Life <= 0f)
                {
                    _capeBats.RemoveAt(i);
                    continue;
                }
                b.X += b.Vx * step;
                b.Y += (b.Vy + Mathf.Sin(_animTime * 7f + b.FlapPhase) * 12f) * step;
                _capeBats[i] = b;
            }
        }

        public void Draw(Rect stage, SaveState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!_initialized) Initialize();
            if (_shadowTex == null) _shadowTex = BuildSoftOvalShadowTexture();

            Color prev = GUI.color;
            float dirSign = _goingRight ? 1f : -1f;
            float bobRamp = Mathf.Clamp01(_animTime * 5f);
            int vampSlot = LandingArtCatalog.GirlCount;

            // Clip the procession to the stage, including on ultrawide displays.
            GUI.BeginGroup(stage);
            stage.position = Vector2.zero;
            for (int k = 0; k < _drawOrder.Length; k++)
            {
                int slot = _drawOrder[k];
                if (slot == vampSlot)
                {
                    DrawVampire(stage, bobRamp, state);
                }
                else
                {
                    DrawGirl(stage, _girls[slot], dirSign, bobRamp);
                }
            }

            // 2. Trailing mini-bats off the vampire's cape
            for (int i = 0; i < _capeBats.Count; i++)
            {
                CapeBat b = _capeBats[i];
                int frame = Mathf.FloorToInt(_animTime * 12f + b.FlapPhase) % LandingArtCatalog.BatFrameCount;
                Texture2D batTex = LandingArtCatalog.GetBatFrame(frame);
                if (batTex == null) continue;

                float a = Mathf.Clamp01(b.Life / Mathf.Max(0.01f, b.MaxLife)) * 0.90f;
                float bw = LandingArtCatalog.BatW * b.Scale;
                float bh = LandingArtCatalog.BatH * b.Scale;
                Rect br = LandingArtCatalog.RefToGui(stage, b.X - bw * 0.5f, b.Y - bh * 0.5f, bw, bh);
                GUI.color = new Color(1f, 0.92f, 0.96f, a);
                if (b.Vx < 0f)
                    GUI.DrawTextureWithTexCoords(br, batTex, new Rect(1f, 0f, -1f, 1f));
                else
                    GUI.DrawTexture(br, batTex, ScaleMode.StretchToFill);
            }

            // 3. Floating pixel hearts rising above the charmed students
            Texture2D heartTex = PixelArtCache.LoadArtTex("FX/heart_fx") ?? LandingArtCatalog.Heart;
            if (heartTex != null)
            {
                for (int i = 0; i < _hearts.Count; i++)
                {
                    FloatingHeart h = _hearts[i];
                    float norm = Mathf.Clamp01(h.Life / Mathf.Max(0.01f, h.MaxLife));
                    float a = norm < 0.25f ? (norm / 0.25f) : 1f;
                    float hw = LandingArtCatalog.HeartW * h.Scale;
                    float hh = hw * heartTex.height / heartTex.width;
                    Rect hr = LandingArtCatalog.RefToGui(stage, h.X - hw * 0.5f, h.Y - hh * 0.5f, hw, hh);
                    GUI.color = new Color(1f, 1f, 1f, a * 0.96f);
                    GUI.DrawTexture(hr, heartTex, ScaleMode.StretchToFill);
                }
            }

            GUI.EndGroup();
            GUI.color = prev;
        }

        private void DrawVampire(Rect stage, float bobRamp, SaveState state)
        {
            if (_vampireX < LeftTurnX || _vampireX > RightTurnX) return;
            LandingArtCatalog.CharacterSpec spec = LandingArtCatalog.VampireSpec;
            DrawCharacterShadow(stage, _vampireX, spec.FootY, 62f, 13f, 0.53f);

            int frame = Mathf.FloorToInt(_animTime * WalkFps);
            bool left = !_goingRight;
            VampireAppearance appearance = WardrobeCatalog.BuildAppearance(state);
            Sprite vampire = VampireDressArt.GetLandingRun(appearance, _animTime);
            if (vampire != null)
            {
                DrawActor(stage, vampire, _vampireX, spec.FootY, VampireScale, true, true);
                return;
            }
            vampire = VampireDressArt.GetPose(appearance, left ? 2 : 3, false, false, _animTime);
            if (vampire == null) vampire = VampireLookArt.Get(VampireLookArt.Look, left, frame, false, false, _animTime);
            if (vampire == null) vampire = CharacterDesignArt.GetVampire(CharacterDesignArt.Mode, left, frame, false);
            if (DrawActor(stage, vampire, _vampireX, spec.FootY, VampireScale, true)) return;

            float bob = Mathf.Abs(Mathf.Sin(_animTime * WalkFps * Mathf.PI * 0.5f)) * 2.0f * bobRamp;
            Texture2D tex = LandingArtCatalog.GetVampFrame(frame);
            if (tex == null) return;

            DrawCharacterSprite(stage, tex, spec, _vampireX, bob);
        }

        private void DrawGirl(Rect stage, ChaserGirl g, float dirSign, float bobRamp)
        {
            float gx = _vampireX - dirSign * g.LagDistance;
            if (gx < LeftTurnX || gx > RightTurnX) return;
            float t = _animTime * WalkFps + g.PhaseOffset;
            DrawCharacterShadow(stage, gx, g.Spec.FootY, 42f, 10f, 0.46f);

            int frame = Mathf.FloorToInt(t + g.Index * 3);
            Texture2D strip = _studentRuns[g.Index];
            if (CharacterArtV2.Active && strip != null)
            {
                // Same field of view as the 84 px gameplay cell. Sample one
                // 252 px frame directly, reversing its UVs for the return trip.
                float size = 84f * StudentScale / 37.5f;
                Rect r = LandingArtCatalog.RefToGui(stage, gx - size * 0.5f,
                    g.Spec.FootY - size * (78f / 84f), size, size);
                int count = strip.width / strip.height;
                float step = 1f / count;
                float u = (frame % count) * step;
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(r, strip, new Rect(_goingRight ? u : u + step, 0f, _goingRight ? step : -step, 1f));
                return;
            }
            int variant = g.Index * GirlDiversity.StyleCount;
            Sprite girl = GirlArtV3.Get(g.Index, variant, GirlArtV3.Clip.CharmedWalk, frame, !_goingRight);
            if (girl == null) girl = CharacterDesignArt.GetGirl(CharacterDesignArt.Mode, g.Index, true, !_goingRight, frame, false);
            if (DrawActor(stage, girl, gx, g.Spec.FootY, StudentScale, false)) return;

            float bob = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 0.5f)) * g.BobAmp * bobRamp;
            Texture2D tex = LandingArtCatalog.GetGirlFrame(g.Index, Mathf.FloorToInt(t));
            if (tex == null) return;

            DrawCharacterSprite(stage, tex, g.Spec, gx, bob);
        }

        private bool DrawActor(Rect stage, Sprite source, float x, float footY, float scale, bool vampire, bool highRes = false)
        {
            if (source == null) return false;
            Sprite sprite = highRes ? source : CharacterContour.Resolve(source, vampire);
            // Frames are cropped independently. Align the feet even when the cape
            // changes width or the outline adds padding and supersampling.
            float unit = scale / sprite.pixelsPerUnit;
            Rect frame = sprite.rect;
            Vector2 pivot = sprite.pivot;
            bool mirror = highRes && !_goingRight;
            if (mirror) pivot.x = frame.width - pivot.x;
            Rect rect = LandingArtCatalog.RefToGui(stage, x - pivot.x * unit, footY - (frame.height - pivot.y) * unit,
                frame.width * unit, frame.height * unit);
            GUI.color = Color.white;
            if (mirror) GUI.DrawTextureWithTexCoords(rect, sprite.texture, new Rect(1f, 0f, -1f, 1f));
            else GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
            return true;
        }

        private void DrawCharacterSprite(
            Rect stage, Texture2D tex, LandingArtCatalog.CharacterSpec spec, float cx, float bob)
        {
            float leftOffsetRight = spec.CenterX - (spec.OrigX - spec.PadX);
            float rx = _goingRight ? (cx - leftOffsetRight) : (cx - (spec.FrameW - leftOffsetRight));
            float ry = (spec.OrigY - spec.PadY) - bob;

            Rect r = LandingArtCatalog.RefToGui(stage, rx, ry, spec.FrameW, spec.FrameH);
            GUI.color = Color.white;
            if (_goingRight)
                GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
            else
                GUI.DrawTextureWithTexCoords(r, tex, new Rect(1f, 0f, -1f, 1f));
        }

        private void DrawCharacterShadow(Rect stage, float cx, float footY, float w, float h, float alpha)
        {
            if (_shadowTex == null) return;
            GUI.color = new Color(0.03f, 0.01f, 0.06f, alpha);
            Rect sr = LandingArtCatalog.RefToGui(stage, cx - w * 0.5f, footY - h * 0.55f, w, h);
            GUI.DrawTexture(sr, _shadowTex, ScaleMode.StretchToFill);
        }

        private static Texture2D BuildSoftOvalShadowTexture()
        {
            const int w = 24;
            const int h = 10;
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
}
