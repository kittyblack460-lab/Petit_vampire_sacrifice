using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Ce qui bouge dans la salle : ciel, miroir, fiole, brume, flammes, braises, chauves-souris, petales et poussieres.</summary>
    internal sealed partial class WardrobeRoomRenderer
    {
        private const int SkyLeft = 72, SkyTop = 74;        // coin du ciel dans la salle
        private const int MoonU = 66, MoonV = 27;           // centre de la lune dans le ciel, depuis le haut
        private const int MistBottom = 8, MistHeight = 80;
        private const float MirrorEyesX = 185f, MirrorEyesY = 193f;
        private const int PetalCount = 13, FrontPetals = 3, EmberCount = 14, MoteCount = 30, BatCount = 2;

        // Bouts de meche des bougies, depuis le haut a gauche de l'image (sortis de Blender)
        private static readonly float[] CandleTips = { 20.6f, 195.2f, 5.1f, 207.6f, 36.1f, 207.6f, 219.4f, 195.2f, 203.9f, 207.6f, 234.9f, 207.6f };
        private static readonly float[] TorchTips = { 43.3f, 135.6f, 196.7f, 135.6f };
        // Les 8 bougies du lustre pour chacune des 12 positions de son balancement
        private static readonly float[] ChandelierTips =
        {
            144.6f,25.3f,129.8f,30.4f,110.2f,30.4f,95.4f,25.3f,94.2f,17.6f,108.9f,11.6f,131.1f,11.6f,145.8f,17.6f,
            143.2f,26.1f,128.3f,30.6f,108.6f,30.0f,94.1f,24.4f,93.2f,16.6f,108.2f,11.1f,130.3f,11.9f,144.7f,18.3f,
            142.3f,26.5f,127.2f,30.8f,107.5f,29.7f,93.1f,23.7f,92.4f,15.7f,107.6f,10.5f,129.7f,11.8f,144.0f,18.7f,
            141.9f,26.6f,126.9f,30.9f,107.1f,29.6f,92.8f,23.3f,92.2f,15.2f,107.4f,9.9f,129.6f,11.4f,143.7f,18.6f,
            142.3f,26.2f,127.3f,30.8f,107.5f,29.7f,93.1f,23.4f,92.4f,15.1f,107.6f,9.6f,129.8f,10.9f,144.1f,18.1f,
            143.3f,25.6f,128.4f,30.6f,108.6f,29.9f,94.0f,24.0f,93.1f,15.6f,108.2f,9.6f,130.4f,10.4f,144.9f,17.3f,
            144.7f,24.8f,129.9f,30.3f,110.1f,30.3f,95.3f,24.8f,94.1f,16.4f,108.9f,9.9f,131.1f,9.9f,145.9f,16.4f,
            146.0f,24.0f,131.4f,29.9f,111.6f,30.6f,96.7f,25.6f,95.1f,17.3f,109.6f,10.4f,131.8f,9.6f,146.9f,15.6f,
            146.9f,23.4f,132.5f,29.7f,112.7f,30.8f,97.7f,26.2f,95.9f,18.1f,110.2f,10.9f,132.4f,9.6f,147.6f,15.1f,
            147.2f,23.3f,132.9f,29.6f,113.1f,30.9f,98.1f,26.6f,96.3f,18.6f,110.4f,11.4f,132.6f,9.9f,147.8f,15.2f,
            146.9f,23.7f,132.5f,29.7f,112.8f,30.8f,97.7f,26.5f,96.0f,18.7f,110.3f,11.8f,132.4f,10.5f,147.6f,15.7f,
            145.9f,24.4f,131.4f,30.0f,111.7f,30.6f,96.8f,26.1f,95.3f,18.3f,109.7f,11.9f,131.8f,11.1f,146.8f,16.6f
        };

        private struct Particle
        {
            public float X, Y, Vx, Vy, Age, Life, Phase;
        }

        private readonly Particle[] _petals = new Particle[PetalCount];
        private readonly Particle[] _embers = new Particle[EmberCount];
        private readonly Particle[] _motes = new Particle[MoteCount];
        private readonly Particle[] _bats = new Particle[BatCount];
        private readonly int[] _sky = new int[WardrobeRoomArt.SkyWidth * WardrobeRoomArt.SkyHeight * 3];
        private uint _seed = 7919;
        private Texture2D _petalTex;

        private float Rnd()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return (_seed >> 8) / 16777216f;
        }

        private void InitActors()
        {
            for (int i = 0; i < PetalCount; i++) { _petals[i] = NewPetal(i); _petals[i].Y = Rnd() * 220f; }
            for (int i = 0; i < EmberCount; i++) { _embers[i] = NewEmber(i); _embers[i].Age = Rnd() * _embers[i].Life; }
            for (int i = 0; i < MoteCount; i++)
                _motes[i] = new Particle { X = 66f + Rnd() * 92f, Y = 146f + Rnd() * 92f, Vx = (Rnd() - 0.5f) * 3f, Vy = -1.2f - Rnd() * 2.4f, Phase = Rnd() * 6.28f };
            for (int i = 0; i < BatCount; i++) _bats[i] = NewBat(1.5f + i * 5f);
        }

        private Particle NewPetal(int i) => new Particle { X = 30f + Rnd() * 190f, Y = 34f + Rnd() * 20f, Vx = -5f + Rnd() * 7f, Vy = 11f + Rnd() * 9f, Phase = Rnd() * 6.28f, Life = 5f + Rnd() * 4f };

        private Particle NewEmber(int i) => new Particle { X = TorchTips[i % 2 * 2] + Rnd() * 8f - 4f, Y = TorchTips[1] - 8f, Vx = Rnd() * 8f - 4f, Vy = -14f - Rnd() * 16f, Life = 0.9f + Rnd() * 1.2f, Phase = Rnd() * 6.28f };

        // Age negatif : la chauve-souris attend son tour, cachee sous la voute
        private Particle NewBat(float wait) => new Particle { Age = -wait, Life = 3.4f + Rnd() * 1.4f, Y = 66f + Rnd() * 60f, Vx = Rnd() < 0.5f ? -1f : 1f, Vy = 16f + Rnd() * 22f, Phase = Rnd() * 6.28f };

        private void UpdateActors(float dt)
        {
            for (int i = 0; i < PetalCount; i++)
            {
                Particle p = _petals[i];
                p.X += (p.Vx + Mathf.Sin(_time * 1.9f + p.Phase) * 9f) * dt;
                p.Y += (p.Vy + Mathf.Sin(_time * 3.8f + p.Phase) * 4f) * dt;
                _petals[i] = p.Y > 292f ? NewPetal(i) : p;
            }
            for (int i = 0; i < EmberCount; i++)
            {
                Particle p = _embers[i];
                p.Age += dt;
                p.X += (p.Vx + Mathf.Sin(_time * 5f + p.Phase) * 7f) * dt;
                p.Y += p.Vy * dt;
                _embers[i] = p.Age >= p.Life ? NewEmber(i) : p;
            }
            for (int i = 0; i < MoteCount; i++)
            {
                Particle p = _motes[i];
                p.X += (p.Vx + Mathf.Sin(_time * 0.8f + p.Phase) * 2f) * dt;
                p.Y += p.Vy * dt;
                if (p.Y < 144f || p.X < 62f || p.X > 162f) { p.X = 66f + Rnd() * 92f; p.Y = 200f + Rnd() * 38f; }
                _motes[i] = p;
            }
            for (int i = 0; i < BatCount; i++)
            {
                _bats[i].Age += dt;
                if (_bats[i].Age >= _bats[i].Life) _bats[i] = NewBat(3f + Rnd() * 6f);
            }
        }

        // ---------- fenetre ----------
        private static int StripAlpha(WardrobeRoomArt.Strip s, int x, int y)
        {
            if (y < 0 || y >= s.CellH) return 0;
            x %= s.SheetW;
            return s.Px[y * s.SheetW + (x < 0 ? x + s.SheetW : x)].a;
        }

        private int CloudAt(int u, int v)
        {
            WardrobeRoomArt.Strip c = WardrobeRoomArt.Clouds;
            int far = StripAlpha(c, u + Mathf.FloorToInt(_time * 2.2f), 44 - v) * 3 >> 2;
            int near = StripAlpha(c, u + 71 + Mathf.FloorToInt(_time * 4.1f), 74 - v);
            return Mathf.Min(255, far + near);
        }

        private float MoonCover()
        {
            int sum = 0;
            for (int dy = -8; dy <= 8; dy += 8)
                for (int dx = -8; dx <= 8; dx += 8) sum += CloudAt(MoonU + dx, MoonV + dy);
            return sum / (9f * 255f);
        }

        private int[] FindStars()
        {
            System.Collections.Generic.List<int> found = new System.Collections.Generic.List<int>();
            int[] sky = WardrobeRoomArt.Sky;
            for (int v = 2; v < 50; v++)
                for (int u = 2; u < WardrobeRoomArt.SkyWidth - 2; u++)
                {
                    if ((u - MoonU) * (u - MoonU) + (v - MoonV) * (v - MoonV) < 200) continue;
                    int i = ((WardrobeRoomArt.SkyHeight - 1 - v) * WardrobeRoomArt.SkyWidth + u) * 3;
                    if (sky[i + 1] > 260) found.Add(i);
                }
            return found.ToArray();
        }

        private void ShadeWindow()
        {
            System.Array.Copy(WardrobeRoomArt.Sky, _sky, _sky.Length);
            for (int s = 0; s < _stars.Length; s++)
            {
                int i = _stars[s];
                float k = 0.65f + 0.55f * Mathf.Sin(_time * (1.7f + s % 5 * 0.6f) + s * 2.1f);
                for (int c = 0; c < 3; c++) _sky[i + c] = 60 + Mathf.RoundToInt(_sky[i + c] * k);
            }
            // Etoile filante, toutes les 13 secondes environ
            float shoot = Mathf.Repeat(_time + 6f, 13f);
            if (shoot < 0.6f)
                for (int k = 0; k < 9; k++) AddSky(8 + Mathf.RoundToInt(shoot * 70f) - k, 14 + Mathf.RoundToInt(shoot * 26f) - k / 2, 900 - k * 95);
            DrawSkyBat(0, 0.071f, 38f, 0f);
            DrawSkyBat(1, -0.052f, 26f, 0.45f);
            DrawSkyBat(2, 0.043f, 52f, 0.8f);

            for (int n = 0; n < _glass.Length; n++)
            {
                int p = _glass[n], x = p % W, y = p / W, u = x - SkyLeft, v = H - 1 - y - SkyTop;
                if (u < 0 || u >= WardrobeRoomArt.SkyWidth || v < 0 || v >= WardrobeRoomArt.SkyHeight) continue;
                int i = ((WardrobeRoomArt.SkyHeight - 1 - v) * WardrobeRoomArt.SkyWidth + u) * 3;
                int cloud = v < 62 ? CloudAt(u, v) * 200 >> 8 : 0;
                int du = u - MoonU, dv = v - MoonV;
                int glow = Mathf.Max(0, 420 - (du * du + dv * dv));     // les nuages s'argentent pres de la lune
                SumAt(p, out int r, out int g, out int b);
                r = (r * 90 >> 8) + (_sky[i] * (255 - cloud) + (150 + glow) * cloud >> 8) * 140 / 256;
                g = (g * 90 >> 8) + (_sky[i + 1] * (255 - cloud) + (120 + glow) * cloud >> 8) * 140 / 256;
                b = (b * 90 >> 8) + (_sky[i + 2] * (255 - cloud) + (320 + glow) * cloud >> 8) * 140 / 256;
                _px[p] = Shade(r, g, b, x, y);
            }
        }

        private void AddSky(int u, int v, int amount)
        {
            if (amount <= 0 || u < 0 || u >= WardrobeRoomArt.SkyWidth || v < 0 || v >= WardrobeRoomArt.SkyHeight) return;
            int i = ((WardrobeRoomArt.SkyHeight - 1 - v) * WardrobeRoomArt.SkyWidth + u) * 3;
            _sky[i] += amount; _sky[i + 1] += amount; _sky[i + 2] += amount;
        }

        private void DrawSkyBat(int n, float speed, float height, float phase)
        {
            WardrobeRoomArt.Strip s = WardrobeRoomArt.BatShadow;
            float u0 = Mathf.Repeat(_time * speed + phase, 1f) * 190f - 45f;
            float v0 = height + Mathf.Sin(_time * (1.6f + n * 0.3f) + n) * 5f;
            int frame = Mathf.FloorToInt(_time * 11f + n * 2) % s.Frames;
            const int step = 3;                                             // vue de loin : une ligne et une colonne sur trois
            for (int y = 0; y < s.CellH; y += step)
                for (int x = 0; x < s.CellW; x += step)
                {
                    if (s.Px[y * s.SheetW + frame * s.CellW + x].a < 128) continue;
                    int u = Mathf.RoundToInt(u0) + x / step, v = Mathf.RoundToInt(v0) - y / step;
                    if (u < 0 || u >= WardrobeRoomArt.SkyWidth || v < 0 || v >= WardrobeRoomArt.SkyHeight) continue;
                    int i = ((WardrobeRoomArt.SkyHeight - 1 - v) * WardrobeRoomArt.SkyWidth + u) * 3;
                    _sky[i] = 12; _sky[i + 1] = 8; _sky[i + 2] = 26;
                }
        }

        // ---------- miroir (le vampire ne s'y reflete pas) et fiole de sang ----------
        private void ShadeMirrorAndVial()
        {
            float sweep = Mathf.Repeat(_time * 26f, 190f) - 30f;            // reflet de lune qui glisse sur la glace
            float blink = Mathf.Repeat(_time, 7.4f);
            float eyes = blink < 1.15f ? Mathf.Clamp01(Mathf.Sin(blink / 1.15f * Mathf.PI) * 2.2f) : 0f;
            for (int n = 0; n < _mirror.Length; n++)
            {
                int p = _mirror[n], x = p % W, y = p / W, top = H - 1 - y;
                SumAt(p, out int r, out int g, out int b);
                float band = Mathf.Abs((x - 165) + (top - 160) * 0.55f - sweep);
                int shine = band < 4f ? 120 : band < 7f || Mathf.Abs(band - 12f) < 1.5f ? 55 : 0;
                r += shine * 7 / 10; g += shine * 8 / 10; b += shine * 13 / 10;
                if (eyes > 0f)
                {
                    float dx = Mathf.Min(Mathf.Abs(x - (MirrorEyesX - 4f)), Mathf.Abs(x - (MirrorEyesX + 4f))), dy = Mathf.Abs(top - MirrorEyesY);
                    float k = dx <= 1f && dy <= 0.5f + eyes * 0.6f ? 1f : Mathf.Max(0f, 0.16f - (dx * dx + dy * dy) * 0.006f);
                    r += Mathf.RoundToInt(2600f * k * eyes);
                    g += Mathf.RoundToInt(170f * k * eyes);
                    b += Mathf.RoundToInt(380f * k * eyes);
                }
                _px[p] = Shade(r, g, b, x, y);
            }
            float pulse = 0.75f + 0.5f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_time * 2.8f), 3f);      // comme un battement de coeur
            for (int n = 0; n < _vial.Length; n++)
            {
                int p = _vial[n];
                SumAt(p, out int r, out int g, out int b);
                _px[p] = Shade(Mathf.RoundToInt(r * pulse), Mathf.RoundToInt(g * pulse * pulse), Mathf.RoundToInt(b * pulse), p % W, p / W);
            }
        }

        private int MistAt(int x, int y)
        {
            WardrobeRoomArt.Strip s = WardrobeRoomArt.Mist;
            int row = y - MistBottom;
            int near = StripAlpha(s, x + _mistNear, row), far = StripAlpha(s, x + _mistFar, row - 38);
            return near + (far >> 1);
        }

        private int _mistNear, _mistFar;

        // ---------- sprites ----------
        private void DrawActors()
        {
            _mistNear = Mathf.FloorToInt(_time * 5f);
            _mistFar = 4096 - Mathf.FloorToInt(_time * 3f) % 4096;
            for (int i = 0; i < MoteCount; i++)
            {
                Particle m = _motes[i];
                float k = 0.5f + 0.5f * Mathf.Sin(_time * 2.2f + m.Phase);
                int beam = LightLevel(Moon, m.X, m.Y);                      // visibles seulement dans le rayon
                Glow(Mathf.RoundToInt(m.X), Mathf.RoundToInt(m.Y), Mathf.RoundToInt(Mathf.Min(beam * 2, 520) * k), 0.85f, 0.9f, 1.2f);
            }
            for (int i = 0; i < BatCount; i++) DrawRoomBat(_bats[i]);
            for (int i = FrontPetals; i < PetalCount; i++)
            {
                Particle p = _petals[i];
                float fade = Mathf.Clamp01((p.Y - 34f) / 24f);
                if (fade < 0.35f) continue;
                int level = Mathf.Clamp(150 + LightLevel(Moon, p.X, p.Y) / 3 + (LightLevel(TorchL, p.X, p.Y) + LightLevel(TorchR, p.X, p.Y) + LightLevel(Candles, p.X, p.Y)) / 2, 120, 256);
                DrawSprite(WardrobeRoomArt.Petal, PetalFrame(p), p.X, p.Y, 0.5f, 1f, false, level);
            }
            if (IsLit(TorchL)) DrawFlame(WardrobeRoomArt.TorchFlame, TorchTips[0], TorchTips[1] + 2f, 0, TorchL, 10.5f);
            if (IsLit(TorchR)) DrawFlame(WardrobeRoomArt.TorchFlame, TorchTips[2], TorchTips[3] + 2f, 3, TorchR, 11.3f);
            if (IsLit(Chandelier))
                for (int c = 0; c < 8; c++)
                {
                    int k = Mathf.Max(0, _shownFrame[2]) * 16 + c * 2;
                    DrawFlame(WardrobeRoomArt.CandleFlame, ChandelierTips[k], ChandelierTips[k + 1], c * 3, Chandelier, 9f);
                }
            if (IsLit(Candles))
                for (int c = 0; c < 6; c++) DrawFlame(WardrobeRoomArt.CandleFlame, CandleTips[c * 2], CandleTips[c * 2 + 1], c * 5 + 1, Candles, 8.4f);
            for (int i = 0; i < EmberCount; i++)
            {
                Particle e = _embers[i];
                if (!IsLit(i % 2 == 0 ? TorchL : TorchR)) continue;
                float k = e.Age / e.Life;
                Plot(Mathf.RoundToInt(e.X), Mathf.RoundToInt(e.Y), k < 0.3f ? new Color32(255, 232, 140, 255) : k < 0.65f ? new Color32(255, 138, 42, 255) : new Color32(190, 40, 44, 255));
            }
        }

        private void DrawFlame(WardrobeRoomArt.Strip s, float x, float y, int phase, int light, float fps)
        {
            float grow = Mathf.Clamp01((_openTime - IgniteAt[light]) / 0.22f) * (1f + 0.35f * _flare);
            DrawSprite(s, (Mathf.FloorToInt(_time * fps) + phase) % s.Frames, x, y, 7f / s.CellH, grow, false, 256);
        }

        private void DrawRoomBat(Particle b)
        {
            if (b.Age <= 0f) return;
            float t = b.Age / b.Life, x = b.Vx > 0f ? Mathf.Lerp(-18f, 258f, t) : Mathf.Lerp(258f, -18f, t);
            float y = b.Y - Mathf.Sin(t * Mathf.PI) * b.Vy + Mathf.Sin(b.Age * 7f) * 2.5f;
            float near = 0.62f + 0.38f * Mathf.Sin(t * Mathf.PI);           // arrive du fond, passe pres de nous, repart
            DrawSprite(WardrobeRoomArt.Bat, Mathf.FloorToInt(b.Age * 12f) % WardrobeRoomArt.Bat.Frames, x, y, 0.5f, near, b.Vx < 0f, 256);
        }

        private int PetalFrame(Particle p) => Mathf.FloorToInt(_time * p.Life + p.Phase * 3f) % WardrobeRoomArt.Petal.Frames;

        /// <summary>Quelques petales passent devant le vampire : a dessiner apres lui.</summary>
        public void DrawFrontPetals(Rect room)
        {
            if (!_ready) return;
            if (_petalTex == null) _petalTex = Resources.Load<Texture2D>("GothicArt/World/Wardrobe/petale");
            if (_petalTex == null) return;
            float s = room.width / W, cell = WardrobeRoomArt.Petal.CellW * s;
            for (int i = 0; i < FrontPetals; i++)
            {
                Particle p = _petals[i];
                float fade = Mathf.Clamp01((p.Y - 40f) / 30f) * Mathf.Clamp01((272f - p.Y) / 20f);
                GUI.color = new Color(1f, 1f, 1f, fade);
                Rect r = new Rect(room.x + Mathf.Round(p.X) * s - cell * 0.5f, room.y + Mathf.Round(p.Y) * s - cell * 0.5f, cell, cell);
                GUI.DrawTextureWithTexCoords(r, _petalTex, new Rect(PetalFrame(p) / (float)WardrobeRoomArt.Petal.Frames, 0f, 1f / WardrobeRoomArt.Petal.Frames, 1f));
            }
            GUI.color = Color.white;
        }

        private int LightLevel(int light, float fx, float fy)
        {
            int x = Mathf.RoundToInt(fx), y = H - 1 - Mathf.RoundToInt(fy);
            return x < 0 || x >= W || y < 0 || y >= H ? 0 : _light[light][(y * W + x) * 3 + 1] * _gain[light] >> 8;
        }

        private void Glow(int x, int top, int amount, float r, float g, float b)
        {
            int y = H - 1 - top;
            if (amount < 24 || x < 0 || x >= W || y < 0 || y >= H) return;
            int p = y * W + x;
            SumAt(p, out int cr, out int cg, out int cb);
            _px[p] = Shade(cr + (int)(amount * r), cg + (int)(amount * g), cb + (int)(amount * b), x, y);
        }

        private void Plot(int x, int top, Color32 c)
        {
            int y = H - 1 - top;
            if (x >= 0 && x < W && y >= 0 && y < H) _px[y * W + x] = c;
        }

        /// <summary>x, y : point d'ancrage depuis le haut a gauche ; pivotY : sa hauteur dans la case, depuis le bas.</summary>
        private void DrawSprite(WardrobeRoomArt.Strip s, int frame, float x, float y, float pivotY, float scale, bool flip, int level)
        {
            int w = Mathf.RoundToInt(s.CellW * scale), h = Mathf.RoundToInt(s.CellH * scale);
            if (w < 2 || h < 2) return;
            int x0 = Mathf.RoundToInt(x - w * 0.5f), y0 = H - Mathf.RoundToInt(y) - Mathf.RoundToInt(h * pivotY);
            for (int j = 0; j < h; j++)
            {
                int py = y0 + j;
                if (py < 0 || py >= H) continue;
                int row = j * s.CellH / h * s.SheetW + frame * s.CellW;
                for (int i = 0; i < w; i++)
                {
                    int px = x0 + i;
                    if (px < 0 || px >= W) continue;
                    int u = i * s.CellW / w;
                    Color32 c = s.Px[row + (flip ? s.CellW - 1 - u : u)];
                    if (c.a < 128) continue;
                    if (level != 256) c = new Color32((byte)(c.r * level >> 8), (byte)(c.g * level >> 8), (byte)(c.b * level >> 8), 255);
                    _px[py * W + px] = c;
                }
            }
        }
    }
}
