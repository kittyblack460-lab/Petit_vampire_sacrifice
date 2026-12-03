using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Voiles, vignettes et halos en espace monde (visibles en jeu + capture GIF, sous le vampire)
        private SpriteRenderer _invisVeilSr;
        private SpriteRenderer _invisVigSr;
        private SpriteRenderer _invisShroudSr;
        private SpriteRenderer _slowMoVeilSr;
        private SpriteRenderer _slowMoDistortSr;
        private SpriteRenderer _bloodFormVeilSr;
        private SpriteRenderer _bloodFormVigSr;
        private static Sprite _superSolidVeilSprite;
        private static Sprite _superInvisVigSprite;
        private static Sprite _superInvisShroudSprite;
        private static Sprite _superDistortLensSprite;
        private static Sprite _superBloodVigSprite;

        private static Sprite GetSuperSolidVeilSprite()
        {
            if (_superSolidVeilSprite != null) return _superSolidVeilSprite;
            Texture2D tex = PixelDraw.CreateBlank(4, 4, FilterMode.Point);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply(false, false);
            _superSolidVeilSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _superSolidVeilSprite;
        }

        private static Sprite GetSuperInvisVigSprite()
        {
            if (_superInvisVigSprite != null) return _superInvisVigSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color deepIndigo = new Color(0.047f, 0.078f, 0.220f, 1f); // #0c1438
            Color electricCyan = new Color(0.220f, 0.741f, 0.973f, 1f); // #38bdf8
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float t = Mathf.Clamp01((r - 0.56f) / 0.66f);
                    float shadowA = t * t * (3f - 2f * t);
                    float innerRim = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.085f, 2f)) * 0.62f;
                    float a = Mathf.Clamp01(shadowA * 0.96f + innerRim * 0.68f);
                    float cyanMix = Mathf.Clamp01(innerRim / Mathf.Max(0.001f, shadowA * 0.85f + innerRim));
                    Color c = Color.Lerp(deepIndigo, electricCyan, cyanMix * 0.88f);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superInvisVigSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return _superInvisVigSprite;
        }

        private static Sprite GetSuperInvisShroudSprite()
        {
            if (_superInvisShroudSprite != null) return _superInvisShroudSprite;
            const int s = 64;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color cloakIndigo = new Color(0.16f, 0.28f, 0.72f, 1f);
            Color ringCyan = new Color(0.220f, 0.741f, 0.973f, 1f);
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float cloak = Mathf.Exp(-Mathf.Pow(r / 0.44f, 2f)) * 0.34f;
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.52f) / 0.055f, 2f)) * 0.46f;
                    float dashWave = Mathf.Sin(ang * 12f);
                    float dashMask = Mathf.Clamp01((dashWave - 0.08f) / 0.24f);
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.055f, 2f)) * (0.16f + 0.84f * dashMask);

                    float a = Mathf.Clamp01(cloak + innerRing + outerRing);
                    float ringMix = Mathf.Clamp01((innerRing + outerRing) / Mathf.Max(0.001f, a));
                    Color c = Color.Lerp(cloakIndigo, ringCyan, ringMix);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superInvisShroudSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return _superInvisShroudSprite;
        }

        private static Sprite GetSuperDistortLensSprite()
        {
            if (_superDistortLensSprite != null) return _superDistortLensSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color chronoCyan = new Color(0.26f, 0.82f, 1.0f, 1f);
            Color chronoViolet = new Color(0.62f, 0.36f, 0.98f, 1f);
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float warp = Mathf.Sin(ang * 4f) * 0.022f;
                    float rw = r + warp;

                    float arc1 = Mathf.Clamp01(0.25f + 0.75f * Mathf.Sin(ang * 2f + 0.6f));
                    float arc2 = Mathf.Clamp01(0.20f + 0.80f * Mathf.Sin(ang * 3f - 1.1f));
                    float arc3 = Mathf.Clamp01(0.15f + 0.85f * Mathf.Sin(ang * 2f + 2.3f));

                    float ring1 = arc1 * Mathf.Exp(-Mathf.Pow((rw - 0.36f) / 0.024f, 2f));
                    float ring2 = 0.82f * arc2 * Mathf.Exp(-Mathf.Pow((rw - 0.60f) / 0.028f, 2f));
                    float ring3 = 0.68f * arc3 * Mathf.Exp(-Mathf.Pow((rw - 0.84f) / 0.032f, 2f));
                    float a = Mathf.Clamp01(ring1 + ring2 + ring3);
                    Color c = Color.Lerp(chronoCyan, chronoViolet, 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 5f));
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superDistortLensSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s * 0.10f);
            return _superDistortLensSprite;
        }

        private static Sprite GetSuperBloodVigSprite()
        {
            if (_superBloodVigSprite != null) return _superBloodVigSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color deepCrimson = new Color(0.431f, 0.024f, 0.086f, 1f); // #6e0616
            Color arterialCrimson = new Color(0.659f, 0.043f, 0.133f, 1f); // #a80b22
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float t = Mathf.Clamp01((r - 0.62f) / 0.64f);
                    float alpha = t * t * (3f - 2f * t);
                    Color c = Color.Lerp(deepCrimson, arterialCrimson, t);
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superBloodVigSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return _superBloodVigSprite;
        }

        private void EnsureSuperWorldVeils()
        {
            if (_cam == null) return;
            if (_invisVeilSr == null)
            {
                GameObject go = new GameObject("SuperInvisVeil");
                _invisVeilSr = go.AddComponent<SpriteRenderer>();
                _invisVeilSr.sprite = GetSuperSolidVeilSprite();
                _invisVeilSr.sortingOrder = 5145;
                _invisVeilSr.enabled = false;
            }
            if (_invisVigSr == null)
            {
                GameObject go = new GameObject("SuperInvisVignette");
                _invisVigSr = go.AddComponent<SpriteRenderer>();
                _invisVigSr.sprite = GetSuperInvisVigSprite();
                _invisVigSr.sortingOrder = 5675;
                _invisVigSr.enabled = false;
            }
            if (_invisShroudSr == null)
            {
                GameObject go = new GameObject("SuperInvisShroud");
                _invisShroudSr = go.AddComponent<SpriteRenderer>();
                _invisShroudSr.sprite = GetSuperInvisShroudSprite();
                _invisShroudSr.sortingOrder = 5595;
                _invisShroudSr.enabled = false;
            }
            if (_slowMoVeilSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoVeil");
                _slowMoVeilSr = go.AddComponent<SpriteRenderer>();
                _slowMoVeilSr.sprite = GetSuperSolidVeilSprite();
                _slowMoVeilSr.sortingOrder = 5150;
                _slowMoVeilSr.enabled = false;
            }
            if (_slowMoDistortSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoDistort");
                _slowMoDistortSr = go.AddComponent<SpriteRenderer>();
                _slowMoDistortSr.sprite = GetSuperDistortLensSprite();
                _slowMoDistortSr.sortingOrder = 5160;
                _slowMoDistortSr.enabled = false;
            }
            if (_bloodFormVeilSr == null)
            {
                GameObject go = new GameObject("SuperBloodFormVeil");
                _bloodFormVeilSr = go.AddComponent<SpriteRenderer>();
                _bloodFormVeilSr.sprite = GetSuperSolidVeilSprite();
                _bloodFormVeilSr.sortingOrder = 5150;
                _bloodFormVeilSr.enabled = false;
            }
            if (_bloodFormVigSr == null)
            {
                GameObject go = new GameObject("SuperBloodFormVignette");
                _bloodFormVigSr = go.AddComponent<SpriteRenderer>();
                _bloodFormVigSr.sprite = GetSuperBloodVigSprite();
                _bloodFormVigSr.sortingOrder = 5680;
                _bloodFormVigSr.enabled = false;
            }
        }

        private void HideSuperWorldVeils()
        {
            if (_invisVeilSr != null) _invisVeilSr.enabled = false;
            if (_invisVigSr != null) _invisVigSr.enabled = false;
            if (_invisShroudSr != null) _invisShroudSr.enabled = false;
            if (_slowMoVeilSr != null) _slowMoVeilSr.enabled = false;
            if (_slowMoDistortSr != null) _slowMoDistortSr.enabled = false;
            if (_bloodFormVeilSr != null) _bloodFormVeilSr.enabled = false;
            if (_bloodFormVigSr != null) _bloodFormVigSr.enabled = false;
        }

        private void UpdateSuperWorldVeils()
        {
            bool invisOn = IsPlayerInvisible();
            bool slowOn = IsSlowMoSuperActive();
            bool bloodOn = IsBloodFormActive();
            if (!invisOn && !slowOn && !bloodOn)
            {
                HideSuperWorldVeils();
                return;
            }
            if (_cam == null) return;
            EnsureSuperWorldVeils();

            Vector3 camPos = _cam.transform.position;
            float camH = _cam.orthographicSize * 2.35f;
            float camW = camH * Mathf.Max(1.2f, _cam.aspect);

            if (_invisVeilSr != null)
            {
                _invisVeilSr.enabled = invisOn;
                if (invisOn)
                {
                    _invisVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    _invisVeilSr.color = new Color(0.06f, 0.12f, 0.28f, 0.22f);
                }
            }

            if (_invisVigSr != null)
            {
                _invisVigSr.enabled = invisOn;
                if (invisOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                    float vigScale = 1.02f - 0.03f * pulse;
                    _invisVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    _invisVigSr.color = new Color(1f, 1f, 1f, 0.62f + 0.12f * pulse);
                }
            }

            if (_invisShroudSr != null)
            {
                _invisShroudSr.enabled = invisOn;
                if (invisOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.6f);
                    float sScale = 1.04f + 0.10f * pulse;
                    _invisShroudSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f, 0f);
                    _invisShroudSr.transform.localScale = new Vector3(sScale, sScale, 1f);
                    _invisShroudSr.transform.rotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 38f);
                    _invisShroudSr.color = new Color(0.86f, 0.96f, 1f, 0.78f + 0.16f * pulse);
                }
            }

            if (_slowMoVeilSr != null)
            {
                _slowMoVeilSr.enabled = slowOn;
                if (slowOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.0f);
                    _slowMoVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _slowMoVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Voile sombre ardoise-indigo desature qui preserve l'ambiance gothique tout en figeant le monde
                    _slowMoVeilSr.color = new Color(0.24f, 0.30f, 0.42f, 0.36f + 0.04f * pulse);
                }
            }

            if (_slowMoDistortSr != null)
            {
                _slowMoDistortSr.enabled = slowOn;
                if (slowOn)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    float scale = 1.05f + 0.13f * wave;
                    _slowMoDistortSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f, 0f);
                    _slowMoDistortSr.transform.localScale = new Vector3(scale, scale, 1f);
                    _slowMoDistortSr.transform.rotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 42f);
                    _slowMoDistortSr.color = new Color(0.76f, 0.86f, 1f, 0.30f + 0.10f * wave);
                }
            }

            if (_bloodFormVeilSr != null)
            {
                _bloodFormVeilSr.enabled = bloodOn;
                if (bloodOn)
                {
                    float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.4f), 2f);
                    _bloodFormVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _bloodFormVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    _bloodFormVeilSr.color = new Color(0.42f, 0.02f, 0.06f, 0.11f + 0.04f * beat);
                }
            }

            if (_bloodFormVigSr != null)
            {
                _bloodFormVigSr.enabled = bloodOn;
                if (bloodOn)
                {
                    float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.4f), 2f);
                    float vigScale = 1.04f - 0.04f * beat;
                    _bloodFormVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _bloodFormVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    _bloodFormVigSr.color = new Color(1f, 0.88f, 0.90f, 0.56f + 0.14f * beat);
                }
            }
        }
    }
}
