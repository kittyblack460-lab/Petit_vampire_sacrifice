using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Voiles, vignettes et halos en espace monde (visibles en jeu + capture GIF, sous le vampire)
        private SpriteRenderer _invisVeilSr;
        private SpriteRenderer _invisVigSr;
        private SpriteRenderer _invisShroudSr;
        private SpriteRenderer _invisHaloSr;
        private SpriteRenderer _slowMoVeilSr;
        private SpriteRenderer _slowMoDistortSr;
        private SpriteRenderer _slowMoClockFaceSr;
        private SpriteRenderer _slowMoClockHandSr;
        private SpriteRenderer _freezeVeilSr;
        private SpriteRenderer _freezeVigSr;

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
            if (_invisHaloSr == null)
            {
                GameObject go = new GameObject("SuperInvisEtherHalo");
                _invisHaloSr = go.AddComponent<SpriteRenderer>();
                _invisHaloSr.sprite = GetSuperInvisShroudSprite();
                _invisHaloSr.sortingOrder = 5603;
                _invisHaloSr.enabled = false;
            }
            if (_slowMoVeilSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoVeil");
                _slowMoVeilSr = go.AddComponent<SpriteRenderer>();
                _slowMoVeilSr.sprite = GetSuperSolidVeilSprite();
                _slowMoVeilSr.sortingOrder = 5150;
                _slowMoVeilSr.enabled = false;
            }
            if (_slowMoClockFaceSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoClockFace");
                _slowMoClockFaceSr = go.AddComponent<SpriteRenderer>();
                _slowMoClockFaceSr.sprite = GetSuperSlowMoClockFaceSprite();
                _slowMoClockFaceSr.sortingOrder = 5155;
                _slowMoClockFaceSr.enabled = false;
            }
            if (_slowMoClockHandSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoClockHand");
                _slowMoClockHandSr = go.AddComponent<SpriteRenderer>();
                _slowMoClockHandSr.sprite = GetSuperSlowMoClockHandSprite();
                _slowMoClockHandSr.sortingOrder = 5158;
                _slowMoClockHandSr.enabled = false;
            }
            if (_slowMoDistortSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoDistort");
                _slowMoDistortSr = go.AddComponent<SpriteRenderer>();
                _slowMoDistortSr.sprite = GetSuperDistortLensSprite();
                _slowMoDistortSr.sortingOrder = 5160;
                _slowMoDistortSr.enabled = false;
            }
            if (_freezeVeilSr == null)
            {
                GameObject go = new GameObject("SuperFreezeVeil");
                _freezeVeilSr = go.AddComponent<SpriteRenderer>();
                _freezeVeilSr.sprite = GetSuperSolidVeilSprite();
                _freezeVeilSr.sortingOrder = 5150;
                _freezeVeilSr.enabled = false;
            }
            if (_freezeVigSr == null)
            {
                GameObject go = new GameObject("SuperFreezeVignette");
                _freezeVigSr = go.AddComponent<SpriteRenderer>();
                _freezeVigSr.sprite = GetSuperFreezeVigSprite();
                _freezeVigSr.sortingOrder = 5680;
                _freezeVigSr.enabled = false;
            }
        }

        private void HideSuperWorldVeils()
        {
            if (_invisVeilSr != null) _invisVeilSr.enabled = false;
            if (_invisVigSr != null) _invisVigSr.enabled = false;
            if (_invisShroudSr != null) _invisShroudSr.enabled = false;
            if (_invisHaloSr != null) _invisHaloSr.enabled = false;
            if (_slowMoVeilSr != null) _slowMoVeilSr.enabled = false;
            if (_slowMoClockFaceSr != null) _slowMoClockFaceSr.enabled = false;
            if (_slowMoClockHandSr != null) _slowMoClockHandSr.enabled = false;
            if (_slowMoDistortSr != null) _slowMoDistortSr.enabled = false;
            if (_freezeVeilSr != null) _freezeVeilSr.enabled = false;
            if (_freezeVigSr != null) _freezeVigSr.enabled = false;
        }

        private void UpdateSuperWorldVeils()
        {
            bool invisOn = IsPlayerInvisible();
            bool slowOn = IsSlowMoSuperActive();
            bool freezeOn = IsFreezeSuperActive();
            if (!invisOn && !slowOn && !freezeOn)
            {
                HideSuperWorldVeils();
                return;
            }
            if (_cam == null) return;
            EnsureSuperWorldVeils();

            Vector3 camPos = _cam.transform.position;
            float camH = _cam.orthographicSize * 2.35f;
            float camW = camH * Mathf.Max(1.2f, _cam.aspect);
            float t = Time.unscaledTime;

            bool invisWarn = IsInvisWarningPhase();
            float warnT = invisWarn ? Mathf.Clamp01(1f - _invisTimeLeft) : 0f;
            float warnFlicker = invisWarn ? (0.5f + 0.5f * Mathf.Sin(t * (18f + 16f * warnT))) : 0f;

            if (_invisVeilSr != null)
            {
                _invisVeilSr.enabled = invisOn;
                if (invisOn)
                {
                    float drift = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                    _invisVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Lavis bleu-nuit argente (#1e1b4b)
                    _invisVeilSr.color = new Color(0.118f, 0.106f, 0.294f, 0.15f + 0.04f * drift);
                }
            }

            if (_invisVigSr != null)
            {
                _invisVigSr.enabled = invisOn;
                if (invisOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                    float vigScale = 1.04f - 0.03f * pulse;
                    _invisVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    float vigA = 0.48f + 0.13f * pulse;
                    if (invisWarn) vigA *= Mathf.Lerp(1f, 0.55f + 0.45f * warnFlicker, warnT);
                    _invisVigSr.color = new Color(0.89f, 0.94f, 0.96f, vigA);
                }
            }

            if (_invisShroudSr != null)
            {
                _invisShroudSr.enabled = invisOn;
                if (invisOn)
                {
                    float breathe = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);
                    float hoverY = Mathf.Sin(t * 3.6f) * 0.08f;
                    float tight = Mathf.Lerp(1f, 0.56f, warnT);
                    float sScale = (1.18f + 0.16f * breathe) * tight;
                    _invisShroudSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f + hoverY, 0f);
                    _invisShroudSr.transform.localScale = new Vector3(sScale, sScale * 0.92f, 1f);
                    _invisShroudSr.transform.rotation = Quaternion.Euler(0f, 0f, -t * (22f + 28f * warnT));
                    Color baseCol = new Color(0.85f, 0.95f, 0.94f, 0.56f + 0.16f * breathe);
                    if (invisWarn)
                    {
                        Color alertCol = new Color(0.92f, 0.99f, 0.97f, Mathf.Lerp(0.24f, 0.88f, warnFlicker));
                        _invisShroudSr.color = Color.Lerp(baseCol, alertCol, 0.35f + 0.65f * warnT);
                    }
                    else
                    {
                        _invisShroudSr.color = baseCol;
                    }
                }
            }

            if (_invisHaloSr != null)
            {
                _invisHaloSr.enabled = invisOn;
                if (invisOn)
                {
                    float breathe2 = 0.5f + 0.5f * Mathf.Sin(t * 2.3f + 1.6f);
                    float hoverY = Mathf.Sin(t * 3.6f) * 0.08f;
                    float tight = Mathf.Lerp(1f, 0.60f, warnT);
                    float hScale = (0.86f + 0.14f * breathe2) * tight;
                    _invisHaloSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.52f + hoverY, 0f);
                    _invisHaloSr.transform.localScale = new Vector3(hScale, hScale * 1.12f, 1f);
                    _invisHaloSr.transform.rotation = Quaternion.Euler(0f, 0f, t * (18f + 24f * warnT));
                    Color baseCol = new Color(0.89f, 0.92f, 0.96f, 0.34f + 0.14f * breathe2);
                    if (invisWarn)
                    {
                        Color alertCol = new Color(0.60f, 0.96f, 0.89f, Mathf.Lerp(0.18f, 0.74f, warnFlicker));
                        _invisHaloSr.color = Color.Lerp(baseCol, alertCol, 0.35f + 0.65f * warnT);
                    }
                    else
                    {
                        _invisHaloSr.color = baseCol;
                    }
                }
            }

            float clockPulse = Mathf.Clamp01(_slowMoClockPulse);

            if (_slowMoVeilSr != null)
            {
                _slowMoVeilSr.enabled = slowOn;
                if (slowOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5.0f);
                    _slowMoVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _slowMoVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Nuit amethyste / sepia profonde
                    _slowMoVeilSr.color = new Color(0.16f, 0.11f, 0.24f, 0.34f + 0.04f * pulse);
                }
            }

            if (_slowMoClockFaceSr != null)
            {
                _slowMoClockFaceSr.enabled = slowOn;
                if (slowOn)
                {
                    float breathe = 0.02f * Mathf.Sin(t * 3.5f);
                    float faceScale = 1.00f + 0.09f * clockPulse + breathe;
                    _slowMoClockFaceSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.35f, 0f);
                    _slowMoClockFaceSr.transform.localScale = new Vector3(faceScale, faceScale, 1f);
                    _slowMoClockFaceSr.transform.rotation = Quaternion.identity;
                    _slowMoClockFaceSr.color = Color.Lerp(
                        new Color(0.88f, 0.78f, 0.98f, 0.58f),
                        new Color(1f, 0.91f, 0.62f, 0.92f),
                        clockPulse);
                }
            }

            if (_slowMoClockHandSr != null)
            {
                _slowMoClockHandSr.enabled = slowOn;
                if (slowOn)
                {
                    float bounce = Mathf.Sin((1f - clockPulse) * Mathf.PI * 2.2f) * clockPulse * 5.0f;
                    float handAngleDeg = -(_slowMoTickIndex * 30f + bounce);
                    float handScale = 1.00f + 0.11f * clockPulse;
                    _slowMoClockHandSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.35f, 0f);
                    _slowMoClockHandSr.transform.localScale = new Vector3(handScale, handScale, 1f);
                    _slowMoClockHandSr.transform.rotation = Quaternion.Euler(0f, 0f, handAngleDeg);
                    _slowMoClockHandSr.color = Color.Lerp(
                        new Color(0.98f, 0.84f, 0.44f, 0.86f),
                        new Color(1f, 0.94f, 0.72f, 1f),
                        clockPulse);
                }
            }

            if (_slowMoDistortSr != null)
            {
                _slowMoDistortSr.enabled = slowOn;
                if (slowOn)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 7.5f);
                    float scale = 1.05f + 0.12f * wave + 0.06f * clockPulse;
                    float alpha = 0.28f + 0.09f * wave + 0.09f * clockPulse;
                    _slowMoDistortSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f, 0f);
                    _slowMoDistortSr.transform.localScale = new Vector3(scale, scale, 1f);
                    _slowMoDistortSr.transform.rotation = Quaternion.Euler(0f, 0f, t * 42f);
                    _slowMoDistortSr.color = Color.Lerp(
                        new Color(0.75f, 0.52f, 0.98f, alpha),
                        new Color(0.99f, 0.82f, 0.38f, alpha),
                        0.45f + 0.45f * wave);
                }
            }

            if (_freezeVeilSr != null)
            {
                _freezeVeilSr.enabled = freezeOn;
                if (freezeOn)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                    _freezeVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _freezeVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Bleu nuit glacial (#082f49)
                    _freezeVeilSr.color = new Color(0.03f, 0.18f, 0.30f, 0.15f + 0.03f * shimmer);
                }
            }

            if (_freezeVigSr != null)
            {
                _freezeVigSr.enabled = freezeOn;
                if (freezeOn)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                    float vigScale = 1.02f - 0.025f * shimmer;
                    _freezeVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _freezeVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    // Vignette monde allegee (alpha 0.24..0.32) pour equilibrer l'overlay ecran
                    _freezeVigSr.color = new Color(0.84f, 0.98f, 1f, 0.24f + 0.08f * shimmer);
                }
            }
        }
    }
}
