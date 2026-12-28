using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Avis "Super Pouvoir pret" : eclat + rebond + son a la fin de la recharge, puis halo doux jusqu'a l'utilisation
        private const float SuperReadyFlashDecay = 1.25f;

        private static Texture2D _superReadyGlowTex;
        private float _superReadyFlash;
        private bool _wasSuperCooling;

        private void ResetSuperReadyCue()
        {
            _superReadyFlash = 0f;
            _wasSuperCooling = false;
            _superTileSizes.Clear();
        }

        private void UpdateSuperReadyCue(float udt)
        {
            _superReadyFlash = Mathf.Max(0f, _superReadyFlash - udt * SuperReadyFlashDecay);

            bool cooling = _superPowerCooldownLeft > 0f;
            if (_wasSuperCooling && !cooling && !_isDead && HasAnySuperPowerOwned())
            {
                _superReadyFlash = 1f;
                _audio?.Play("mystery_chime", 0.85f, 1.25f);
            }
            _wasSuperCooling = cooling;
            UpdateSuperTileSizes(udt);
        }

        private Rect ApplySuperReadyBounce(Rect r)
        {
            if (_superReadyFlash <= 0f) return r;
            float t = 1f - _superReadyFlash;
            float grow = Mathf.Sin(t * Mathf.PI * 3f) * _superReadyFlash * _superReadyFlash * 6f;
            return new Rect(r.x - grow * 0.5f, r.y - grow * 0.5f, r.width + grow, r.height + grow);
        }

        // Halo derriere le slot : respiration lente tant que le pouvoir est pret
        private void DrawSuperReadyHalo(Rect r, Color accent)
        {
            Color prev = GUI.color;
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            float flash = _superReadyFlash * CrimsonVfxSettings.FlashIntensity;
            float pad = 9f + 2.5f * breath + 12f * flash;
            GUI.color = new Color(accent.r, accent.g, accent.b, Mathf.Clamp01(0.50f + 0.24f * breath + 0.35f * flash));
            GUI.DrawTexture(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f), GetSuperReadyGlowTex());
            GUI.color = prev;
        }

        // Eclat blanc sur le slot + cadre qui s'elargit, au moment exact ou la recharge se termine
        private void DrawSuperReadyFlash(Rect r, Color accent)
        {
            float flash = _superReadyFlash * CrimsonVfxSettings.FlashIntensity;
            if (flash <= 0.01f || _whiteTex == null) return;

            Color prev = GUI.color;
            Color bright = Color.Lerp(accent, Color.white, 0.55f);
            GUI.color = new Color(bright.r, bright.g, bright.b, 0.62f * flash * flash);
            GUI.DrawTexture(r, _whiteTex);

            float spread = (1f - _superReadyFlash) * 11f;
            GUI.color = new Color(bright.r, bright.g, bright.b, 0.90f * flash);
            DrawRectOutline(new Rect(r.x - spread, r.y - spread, r.width + spread * 2f, r.height + spread * 2f), 2f);
            GUI.color = prev;
        }

        private static Texture2D GetSuperReadyGlowTex()
        {
            if (_superReadyGlowTex != null) return _superReadyGlowTex;
            const int s = 64;
            _superReadyGlowTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    // Distance a un carre arrondi : le halo suit la forme du slot
                    float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) / s * 2f - 1f) - 0.55f) / 0.45f;
                    float dy = Mathf.Max(0f, Mathf.Abs((y + 0.5f) / s * 2f - 1f) - 0.55f) / 0.45f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            _superReadyGlowTex.SetPixels(px);
            _superReadyGlowTex.Apply(false, true);
            return _superReadyGlowTex;
        }
    }
}
