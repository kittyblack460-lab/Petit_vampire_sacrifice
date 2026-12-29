using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Salle du vestiaire, recomposee 20 fois par seconde a 240 x 320 : chaque lumiere (lune, torches, lustre, bougies, aura)
    /// a sa propre image, ombres comprises. On les additionne avec leur intensite du moment, puis la palette rend de vrais pixels.
    /// Tourne en temps reel (unscaled) : le jeu est au ralenti pendant les menus.
    /// </summary>
    internal sealed partial class WardrobeRoomRenderer
    {
        public const int FeetX = 120;
        public const int FeetY = 239;                       // pieds du vampire, depuis le haut de l'image
        private const int W = WardrobeRoomArt.Width;
        private const int H = WardrobeRoomArt.Height;
        private const int One = WardrobeRoomArt.One;
        private const int Moon = 1, TorchL = 2, TorchR = 3, Chandelier = 4, Candles = 5, Aura = 6;
        private const float StepSeconds = 1f / 20f;
        private const int Upscale = 4;                      // agrandi net sur la carte graphique, puis lisse au bord : pixels tous egaux

        private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        private static readonly float[] IgniteAt = { 0f, 0f, 0.30f, 0.48f, 0.80f, 1.10f, 0.15f };

        private readonly int[] _gain = new int[WardrobeRoomArt.LightCount];
        private readonly int[] _shownFrame = { -1, -1, -1 };
        private ushort[][] _light;
        private Color32[] _px;
        private int[] _glass, _mirror, _vial, _stars;
        private Texture2D _tex;
        private RenderTexture _rt;
        private bool _ready;
        private float _time, _openTime, _pending, _flare, _moonDim = 1f;
        private Color _aura = Color.white;
        private Color _auraTarget = Color.white;

        public float RightTorchFlicker { get; private set; } = 0.9f;

        /// <summary>Teinte du vampire : dans la penombre bleue de la lune, puis normale quand les feux sont allumes.</summary>
        public Color ActorTint => Color.Lerp(new Color(0.50f, 0.52f, 0.82f, 1f), Color.white, _ready ? Mathf.SmoothStep(0f, 1f, (_openTime - 0.30f) / 0.75f) : 1f);

        public bool Prepare()
        {
            if (_ready) return true;
            if (!WardrobeRoomArt.Load()) return false;
            _light = new ushort[WardrobeRoomArt.LightCount][];
            for (int l = 0; l < _light.Length; l++) _light[l] = (ushort[])WardrobeRoomArt.Lights[l].Clone();
            _px = new Color32[W * H];
            _glass = ListMask(0);
            _mirror = ListMask(1);
            _vial = ListMask(2);
            _stars = FindStars();
            _tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            InitActors();
            _ready = true;
            return true;
        }

        /// <summary>Ouverture : la piece n'est eclairee que par la lune, puis les feux s'allument l'un apres l'autre.</summary>
        public void Open()
        {
            if (!Prepare()) return;
            _openTime = 0f;
            _aura = _auraTarget;
            Compose();
        }

        public void Flare() => _flare = 1f;

        public void SetAura(Color c)
        {
            float max = Mathf.Max(0.05f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            _auraTarget = new Color(Mathf.GammaToLinearSpace(c.r / max), Mathf.GammaToLinearSpace(c.g / max), Mathf.GammaToLinearSpace(c.b / max));
        }

        public void Update(float dt)
        {
            if (!Prepare()) return;
            _time += dt;
            _openTime += dt;
            _pending += dt;
            _flare = Mathf.Max(0f, _flare - dt * 1.5f);
            _aura = Color.Lerp(_aura, _auraTarget, 1f - Mathf.Exp(-dt * 7f));
            UpdateActors(dt);
            if (_pending < StepSeconds && _rt != null && _rt.IsCreated()) return;
            _pending = Mathf.Repeat(_pending, StepSeconds);
            Compose();
        }

        public void Draw(Rect room)
        {
            if (!_ready || _rt == null) return;
            GUI.color = Color.white;
            GUI.DrawTexture(room, _rt, ScaleMode.StretchToFill, false);
        }

        internal void Compose()
        {
            ShowZone(0, WardrobeRoomArt.CurtainLeft, Mathf.FloorToInt(_time * 4.2f));
            ShowZone(1, WardrobeRoomArt.CurtainRight, Mathf.FloorToInt(_time * 3.9f) + 3);
            ShowZone(2, WardrobeRoomArt.Chandelier, Mathf.FloorToInt(_time * 4.4f));
            UpdateGains();
            ShadeRoom();
            ShadeWindow();
            ShadeMirrorAndVial();
            DrawActors();
            Present();
        }

        private void Present()
        {
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            if (_rt == null)
                _rt = new RenderTexture(W * Upscale, H * Upscale, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave };
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(_tex, _rt);
            RenderTexture.active = previous;
        }

        // ---------- lumieres ----------
        private void UpdateGains()
        {
            float cloud = MoonCover();
            _moonDim = Mathf.Lerp(_moonDim, 1f - 0.55f * cloud, 0.12f);
            float heat = 1f + 0.55f * _flare;
            float right = Fire(_time * 1.07f, 2.4f);
            RightTorchFlicker = right * Lit(TorchR);
            SetGain(0, 1f);
            SetGain(Moon, _moonDim * (1f + 0.03f * Mathf.Sin(_time * 1.3f)));
            SetGain(TorchL, 1.10f * Fire(_time, 0f) * heat * Lit(TorchL));
            SetGain(TorchR, 1.10f * right * heat * Lit(TorchR));
            SetGain(Chandelier, 1.35f * Candle(_time, 0.7f) * heat * Lit(Chandelier));
            SetGain(Candles, 1.10f * Candle(_time * 1.05f, 2.1f) * heat * Lit(Candles));
            SetGain(Aura, 1.6f * (1f + 0.16f * Mathf.Sin(_time * 2.4f) + 2.6f * _flare) * Lit(Aura));
        }

        private void SetGain(int light, float value) => _gain[light] = Mathf.Clamp(Mathf.RoundToInt(value * 256f), 0, 2048);

        private bool IsLit(int light) => _openTime > IgniteAt[light];

        // Une meche qui prend : montee rapide, petit eclat, puis regime normal
        private float Lit(int light)
        {
            float t = _openTime - IgniteAt[light];
            return t <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, t / 0.28f) * (1f + 0.55f * Mathf.Exp(-t * 5f));
        }

        private static float Fire(float t, float seed)
        {
            float n = Mathf.Sin(t * 5.7f + seed) + 0.55f * Mathf.Sin(t * 11.9f + seed * 1.7f) + 0.32f * Mathf.Cos(t * 19.3f + seed * 2.4f);
            return 0.94f + n * 0.09f;
        }

        private static float Candle(float t, float seed)
        {
            float n = Mathf.Sin(t * 4.1f + seed) + 0.52f * Mathf.Sin(t * 9.7f + seed * 1.6f) + 0.28f * Mathf.Cos(t * 16.3f + seed * 2.1f);
            return 0.97f + n * 0.05f;
        }

        private void ShowZone(int slot, WardrobeRoomArt.Zone z, int frame)
        {
            frame = (frame % z.Frames + z.Frames) % z.Frames;
            if (_shownFrame[slot] == frame) return;
            _shownFrame[slot] = frame;
            int bottom = H - z.Top - z.H;
            for (int l = 0; l < WardrobeRoomArt.LightCount; l++)
            {
                ushort[] src = z.Data[frame * WardrobeRoomArt.LightCount + l];
                for (int y = 0; y < z.H; y++)
                    System.Array.Copy(src, y * z.W * 3, _light[l], ((bottom + y) * W + z.X) * 3, z.W * 3);
            }
        }

        private void ShadeRoom()
        {
            ushort[] a = _light[0], b = _light[1], c = _light[2], d = _light[3], e = _light[4], f = _light[5], g = _light[6];
            int ka = _gain[0], kb = _gain[1], kc = _gain[2], kd = _gain[3], ke = _gain[4], kf = _gain[5];
            int gr = Mathf.RoundToInt(_gain[Aura] * _aura.r), gg = Mathf.RoundToInt(_gain[Aura] * _aura.g), gb = Mathf.RoundToInt(_gain[Aura] * _aura.b);
            for (int y = 0, p = 0, i = 0; y < H; y++)
            {
                bool misty = y >= MistBottom && y < MistBottom + MistHeight;
                for (int x = 0; x < W; x++, p++, i += 3)
                {
                    int r = (a[i] * ka + b[i] * kb + c[i] * kc + d[i] * kd + e[i] * ke + f[i] * kf + g[i] * gr) >> 8;
                    int v = (a[i + 1] * ka + b[i + 1] * kb + c[i + 1] * kc + d[i + 1] * kd + e[i + 1] * ke + f[i + 1] * kf + g[i + 1] * gg) >> 8;
                    int u = (a[i + 2] * ka + b[i + 2] * kb + c[i + 2] * kc + d[i + 2] * kd + e[i + 2] * ke + f[i + 2] * kf + g[i + 2] * gb) >> 8;
                    if (misty)
                    {
                        int m = MistAt(x, y);                // la brume diffuse la lumiere qui l'entoure
                        r += ((r >> 1) + 16) * m >> 8;
                        v += ((v >> 1) + 18) * m >> 8;
                        u += ((u >> 1) + 40) * m >> 8;
                    }
                    _px[p] = Shade(r, v, u, x, y);
                }
            }
        }

        private void SumAt(int p, out int r, out int g, out int b)
        {
            int i = p * 3;
            r = g = b = 0;
            for (int l = 0; l < Aura; l++)
            {
                r += _light[l][i] * _gain[l];
                g += _light[l][i + 1] * _gain[l];
                b += _light[l][i + 2] * _gain[l];
            }
            r = (r + Mathf.RoundToInt(_light[Aura][i] * _gain[Aura] * _aura.r)) >> 8;
            g = (g + Mathf.RoundToInt(_light[Aura][i + 1] * _gain[Aura] * _aura.g)) >> 8;
            b = (b + Mathf.RoundToInt(_light[Aura][i + 2] * _gain[Aura] * _aura.b)) >> 8;
        }

        private static Color32 Shade(int r, int g, int b, int x, int y)
        {
            ushort[] tone = WardrobeRoomArt.Tone;
            int max = tone.Length - 1;
            int dither = Bayer[((y & 3) << 2) | (x & 3)] - 8;
            int i = (tone[r < 0 ? 0 : r > max ? max : r] + dither) >> 4;
            int j = (tone[g < 0 ? 0 : g > max ? max : g] + dither) >> 4;
            int k = (tone[b < 0 ? 0 : b > max ? max : b] + dither) >> 4;
            if (i < 0) i = 0; else if (i > 63) i = 63;
            if (j < 0) j = 0; else if (j > 63) j = 63;
            if (k < 0) k = 0; else if (k > 63) k = 63;
            return WardrobeRoomArt.Palette[(i << 12) | (j << 6) | k];
        }

        private static int[] ListMask(int channel)
        {
            Color32[] m = WardrobeRoomArt.Masks;
            System.Collections.Generic.List<int> list = new System.Collections.Generic.List<int>(4096);
            for (int i = 0; i < m.Length; i++)
                if ((channel == 0 ? m[i].r : channel == 1 ? m[i].g : m[i].b) > 127) list.Add(i);
            return list.ToArray();
        }
    }
}
