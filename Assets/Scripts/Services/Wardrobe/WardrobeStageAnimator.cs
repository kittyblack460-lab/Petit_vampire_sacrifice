using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Scene du vestiaire : pilote la salle en pixels (WardrobeRoomRenderer), l'aura au pied du vampire
    /// et les etincelles quand on change de tenue. Tourne en temps reel, le jeu etant au ralenti dans les menus.
    /// </summary>
    internal sealed class WardrobeStageAnimator
    {
        private struct EquipSpark
        {
            public float ActiveTime;
            public float Life;
            public float StartX;
            public float StartY;
            public float Vx;
            public float Vy;
            public float Size;
            public bool GoldTint;
        }

        private readonly EquipSpark[] _equipSparks = new EquipSpark[18];
        private readonly WardrobeRoomRenderer _room = new WardrobeRoomRenderer();
        private static Texture2D _auraRingTex;
        private float _time;

        public WardrobeRoomRenderer Room => _room;
        public float RightTorchFlicker => _room.RightTorchFlicker;

        public void TriggerEquipBurst()
        {
            _room.Flare();
            for (int i = 0; i < _equipSparks.Length; i++)
            {
                float ang = (i / (float)_equipSparks.Length) * Mathf.PI * 2f + Hash01(i * 19 + Mathf.FloorToInt(_time * 10f)) * 0.35f;
                float spd = 32f + Hash01(i * 29 + 7) * 58f;
                _equipSparks[i] = new EquipSpark
                {
                    ActiveTime = 0.001f,
                    Life = 0.55f + Hash01(i * 41 + 3) * 0.45f,
                    StartX = Mathf.Cos(ang) * (10f + (i % 4) * 6f),
                    StartY = -36f + Mathf.Sin(ang) * 26f,
                    Vx = Mathf.Cos(ang) * spd * 0.72f,
                    Vy = Mathf.Sin(ang) * spd * 0.48f - 46f,
                    Size = 2.4f + (i % 3) * 1.1f,
                    GoldTint = (i % 2 == 0)
                };
            }
        }

        public void Update(float unscaledDt)
        {
            float dt = Mathf.Min(0.06f, Mathf.Max(0f, unscaledDt));
            _time += dt;
            _room.Update(dt);
            for (int i = 0; i < _equipSparks.Length; i++)
            {
                if (_equipSparks[i].ActiveTime <= 0f) continue;
                _equipSparks[i].ActiveTime += dt;
                if (_equipSparks[i].ActiveTime >= _equipSparks[i].Life) _equipSparks[i].ActiveTime = 0f;
            }
        }

        public void DrawPedestalAuraAndEquipFx(
            float vampCx, float feetY, float equipFlash, Color auraPrimary, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            Texture2D radial = WardrobeCastleBackdrop.GetRadialLightTexture();

            if (radial != null)
            {
                float pulse = 0.82f + 0.18f * Mathf.Sin(_time * 2.6f);
                // Voile discret derriere le vampire : la vraie lumiere d'aura eclaire deja la salle
                GUI.color = new Color(auraPrimary.r, auraPrimary.g, auraPrimary.b, 0.15f * pulse);
                GUI.DrawTexture(new Rect(vampCx - 62f, feetY - 134f, 124f, 144f), radial);

                // Anneau magique sous ses pieds
                float ringW = 96f * (0.95f + 0.06f * pulse), ringH = 24f * (0.95f + 0.06f * pulse);
                GUI.color = new Color(auraPrimary.r, auraPrimary.g, auraPrimary.b, 0.42f * pulse);
                GUI.DrawTexture(new Rect(vampCx - ringW * 0.5f, feetY - ringH * 0.55f, ringW, ringH), GetAuraRingTexture());

                // Golden-crimson radial equip burst
                if (equipFlash > 0.01f)
                {
                    float rOuter = 96f + (1f - equipFlash) * 48f;
                    GUI.color = new Color(1f, 0.82f, 0.32f, equipFlash * 0.42f);
                    GUI.DrawTexture(new Rect(vampCx - rOuter, feetY - 62f - rOuter * 0.72f, rOuter * 2f, rOuter * 1.55f), radial);

                    float rInner = 54f * equipFlash + 22f;
                    GUI.color = new Color(1f, 0.34f, 0.52f, equipFlash * 0.35f);
                    GUI.DrawTexture(new Rect(vampCx - rInner, feetY - 60f - rInner, rInner * 2f, rInner * 2f), radial);
                }
            }

            // Floating equip celebration sparks
            if (whiteTex != null)
            {
                for (int i = 0; i < _equipSparks.Length; i++)
                {
                    EquipSpark sp = _equipSparks[i];
                    if (sp.ActiveTime <= 0f) continue;
                    float p = Mathf.Clamp01(sp.ActiveTime / sp.Life);
                    float sx = vampCx + sp.StartX + sp.Vx * sp.ActiveTime;
                    float sy = feetY + sp.StartY + sp.Vy * sp.ActiveTime + 26f * sp.ActiveTime * sp.ActiveTime;
                    float a = (1f - p) * Mathf.Clamp01(p * 6f);
                    float sz = sp.Size * (1f - p * 0.5f);
                    GUI.color = sp.GoldTint
                        ? new Color(1f, 0.90f, 0.46f, a * 0.95f)
                        : new Color(1f, 0.42f, 0.58f, a * 0.90f);
                    GUI.DrawTexture(new Rect(sx - sz * 0.5f, sy - sz * 0.5f, sz, sz), whiteTex);
                }
            }

            GUI.color = prev;
        }

        private static Texture2D GetAuraRingTexture()
        {
            if (_auraRingTex != null) return _auraRingTex;
            const int w = 64;
            const int h = 24;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear, TextureWrapMode.Clamp);

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = w * 0.44f;
            float ry = h * 0.40f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Crisp soft-edged elliptical ring around dist == 0.82
                    float ring = Mathf.Exp(-Mathf.Pow((dist - 0.82f) / 0.14f, 2f));
                    // Very soft inner floor glow
                    float inner = dist < 0.85f ? (1f - dist / 0.85f) * 0.25f : 0f;
                    float a = Mathf.Clamp01(ring * 0.82f + inner);
                    if (a > 0.004f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            _auraRingTex = tex;
            return _auraRingTex;
        }

        private static float Hash01(int n)
        {
            int x = (n * 1103515245 + 12345) & 0x7fffffff;
            return (x % 10000) / 10000f;
        }
    }
}
