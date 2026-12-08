using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SUPER POUVOIR 2 : TEMPS RALENTI (CHRONO)
        // =====================================================================
        private float _slowMoTimeLeft;
        private float _slowMoTrailAccum;
        private float _slowMoMoteAccum;
        private float _slowMoTickAccum;
        private float _slowMoClockPulse;
        private int _slowMoTickIndex;

        private SpriteRenderer _slowMoClockFaceSr;
        private SpriteRenderer _slowMoClockHandSr;
        private static Sprite _superSlowMoClockFaceSprite;
        private static Sprite _superSlowMoClockHandSprite;

        private const float SlowMoTrailInterval = 0.11f;
        private const float SlowMoMoteInterval = 0.16f;
        private const float SlowMoClockFadeSec = 0.20f;
        private const int SlowMoClockFaceOrder = 5155;
        private const int SlowMoClockHandOrder = 5158;

        private static readonly Color SlowMoTrailStartTint = new Color(0.99f, 0.88f, 0.48f, 0.42f);
        private static readonly Color SlowMoTrailEndTint = new Color(0.98f, 0.75f, 0.14f, 0f);

        private bool IsSlowMoSuperActive()
        {
            return _slowMoTimeLeft > 0f && !_isDead;
        }

        private void ApplySlowMoAuraVisual(SpriteRenderer auraSr)
        {
            if (auraSr == null) return;
            // Attenuate charm aura so the gothic ground clock dial reads cleanly
            auraSr.color = new Color(1.0f, 0.86f, 0.45f, 0.16f);
        }

        private void TriggerSuperSlowMo()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_slowmo")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Temps Ralenti", "Slow Time", "Tiempo Lento", _superPowerCooldownLeft);
                return;
            }

            _slowMoTimeLeft = GetSuperPowerMaxDuration("super_slowmo");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_slowmo");
            NotifyContextTipSuperPowerUsed();
            _slowMoTrailAccum = 0f;
            _slowMoMoteAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoTickIndex = 1;
            _slowMoClockPulse = 1f;

            _audio?.Play("time_enter");
            _audio?.SetSuperPowerAudioState(false, true, false);
            _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, true);
            SpawnInitialChronoAmbientMotes(3);
            TriggerShake(0.14f, 0.16f);
            Color antiqueGold = GameCatalog.Hex("#fbbf24");
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("TEMPS RALENTI ! (3.0s)", "SLOW TIME! (3.0s)", "TIEMPO LENTO! (3.0s)"),
                antiqueGold);
            ShowToast(CrimsonLoc.Pick(
                "Temps Ralenti : le campus tourne a 50% de vitesse (3.0s) !",
                "Slow Time: campus slowed to 50% speed (3.0s)!",
                "Tiempo Lento: el campus corre al 50% de velocidad (3.0s)!"));
            NotifyVarehimImmuneToSuperPower();
        }

        private void ResetSuperSlowMoState()
        {
            _slowMoTimeLeft = 0f;
            _slowMoTrailAccum = 0f;
            _slowMoMoteAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoClockPulse = 0f;
            _slowMoTickIndex = 0;
        }

        private void UpdateSuperSlowMo(float dt)
        {
            if (_slowMoTimeLeft <= 0f)
            {
                if (_slowMoClockPulse > 0f) _slowMoClockPulse = 0f;
                return;
            }

            _slowMoTimeLeft = Mathf.Max(0f, _slowMoTimeLeft - dt);
            _slowMoClockPulse = Mathf.Max(0f, _slowMoClockPulse - dt * 2.6f);

            // Clean, single-tint pale-gold player trail (~9/s) without saturating Afterimage pool
            if ((_playerMoving || _dashTimer > 0f) && !IsPlayerClimbingOrDropping())
            {
                _slowMoTrailAccum += dt;
                if (_slowMoTrailAccum >= SlowMoTrailInterval)
                {
                    _slowMoTrailAccum = Mathf.Clamp(_slowMoTrailAccum - SlowMoTrailInterval, 0f, SlowMoTrailInterval * 0.5f);
                    if (_playerSr != null && _playerSr.sprite != null && _playerGo != null)
                    {
                        _fx?.SpawnAfterimage(
                            _playerSr.sprite,
                            _playerGo.transform.position,
                            _playerSr.flipX,
                            SlowMoTrailStartTint,
                            0.25f,
                            _playerSr.sortingOrder - 2,
                            _playerGo.transform.localScale,
                            _playerGo.transform.localRotation.eulerAngles.z,
                            SlowMoTrailEndTint);
                    }
                }
            }
            else
            {
                _slowMoTrailAccum = Mathf.Min(_slowMoTrailAccum, SlowMoTrailInterval * 0.5f);
            }

            // World-space suspended gold motes around camera (~8-10 concurrent)
            if (_slowMoTimeLeft > 0.15f && _cam != null)
            {
                _slowMoMoteAccum += dt;
                if (_slowMoMoteAccum >= SlowMoMoteInterval)
                {
                    _slowMoMoteAccum = Mathf.Clamp(_slowMoMoteAccum - SlowMoMoteInterval, 0f, SlowMoMoteInterval * 0.5f);
                    SpawnOneChronoAmbientMoteInView();
                }
            }

            // Horological tick-tock: audio + ground clock hand micro-spring only (no rings/hearts)
            _slowMoTickAccum += dt;
            float tickInterval = _slowMoTimeLeft <= 0.65f ? 0.26f : 0.52f;
            if (_slowMoTickAccum >= tickInterval && _slowMoTimeLeft > 0f)
            {
                _slowMoTickAccum = Mathf.Clamp(_slowMoTickAccum - tickInterval, 0f, tickInterval * 0.5f);
                _slowMoTickIndex++;
                _slowMoClockPulse = 1f;
                _audio?.Play(_slowMoTickIndex % 2 == 0 ? "clock_tock" : "clock_tick");
            }

            if (_slowMoTimeLeft <= 0f)
            {
                _slowMoClockPulse = 0f;
                _audio?.Play("time_exit");
                _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, false);
            }
        }

        private void SpawnInitialChronoAmbientMotes(int count)
        {
            if (_cam == null || _fx == null) return;
            for (int i = 0; i < count; i++)
                SpawnOneChronoAmbientMoteInView();
        }

        private void SpawnOneChronoAmbientMoteInView()
        {
            if (_cam == null || _fx == null) return;
            float halfH = _cam.orthographicSize * 0.90f;
            float halfW = halfH * Mathf.Max(1.2f, _cam.aspect);
            Vector3 cp = _cam.transform.position;
            Vector2 motePos = new Vector2(
                cp.x + Random.Range(-halfW, halfW),
                cp.y + Random.Range(-halfH, halfH));
            _fx.SpawnChronoAmbientMote(motePos);
        }

        private void EnsureSlowMoWorldVeils()
        {
            if (_slowMoClockFaceSr == null)
            {
                GameObject faceGo = new GameObject("SlowMoClockFace");
                faceGo.transform.SetParent(transform, false);
                _slowMoClockFaceSr = faceGo.AddComponent<SpriteRenderer>();
                _slowMoClockFaceSr.sprite = GetSuperSlowMoClockFaceSprite();
                _slowMoClockFaceSr.sortingOrder = SlowMoClockFaceOrder;
                _slowMoClockFaceSr.enabled = false;
            }

            if (_slowMoClockHandSr == null)
            {
                GameObject handGo = new GameObject("SlowMoClockHand");
                handGo.transform.SetParent(transform, false);
                _slowMoClockHandSr = handGo.AddComponent<SpriteRenderer>();
                _slowMoClockHandSr.sprite = GetSuperSlowMoClockHandSprite();
                _slowMoClockHandSr.sortingOrder = SlowMoClockHandOrder;
                _slowMoClockHandSr.enabled = false;
            }
        }

        private void HideSlowMoWorldVeils()
        {
            if (_slowMoClockFaceSr != null) _slowMoClockFaceSr.enabled = false;
            if (_slowMoClockHandSr != null) _slowMoClockHandSr.enabled = false;
        }

        private void UpdateSlowMoWorldVeils(bool slowOn, Vector3 camPos, float camW, float camH, float t)
        {
            if (!slowOn || _isDead || _playerGo == null || IsPlayerClimbingOrDropping())
            {
                HideSlowMoWorldVeils();
                return;
            }

            if (_slowMoClockFaceSr == null || _slowMoClockHandSr == null)
                return;

            float maxDur = Mathf.Max(0.5f, GetSuperPowerMaxDuration("super_slowmo"));
            float elapsed = Mathf.Max(0f, maxDur - _slowMoTimeLeft);
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SlowMoClockFadeSec));
            float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_slowMoTimeLeft / SlowMoClockFadeSec));
            float fade = fadeIn * fadeOut;

            Vector3 clockPos = new Vector3(_playerPos.x, _playerPos.y, 0f);
            float entryScale = Mathf.Lerp(0.88f, 1.0f, fadeIn) * Mathf.Lerp(0.92f, 1.0f, fadeOut);
            float pulse = Mathf.Clamp01(_slowMoClockPulse);

            // Minimalist gothic dial under the vampire (no opaque fill, gentle breathing)
            _slowMoClockFaceSr.enabled = fade > 0.004f;
            _slowMoClockFaceSr.sortingOrder = SlowMoClockFaceOrder;
            _slowMoClockFaceSr.transform.position = clockPos;
            _slowMoClockFaceSr.transform.localRotation = Quaternion.identity;
            _slowMoClockFaceSr.transform.localScale = Vector3.one * (entryScale * (1.0f + pulse * 0.025f));
            float faceAlpha = (0.36f + 0.06f * pulse + 0.02f * Mathf.Sin(t * 2.2f)) * fade;
            _slowMoClockFaceSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(faceAlpha));

            // Single slender hand: clockwise sweep + crisp horological micro-spring on each tick
            float progress01 = Mathf.Clamp01(elapsed / maxDur);
            float baseAngle = -progress01 * 360f;
            float microSpring = -pulse * Mathf.Sin((1f - pulse) * Mathf.PI * 2.5f) * 5.2f;
            _slowMoClockHandSr.enabled = fade > 0.004f;
            _slowMoClockHandSr.sortingOrder = SlowMoClockHandOrder;
            _slowMoClockHandSr.transform.position = clockPos;
            _slowMoClockHandSr.transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle + microSpring);
            _slowMoClockHandSr.transform.localScale = Vector3.one * (entryScale * (1.0f + pulse * 0.04f));
            float handAlpha = (0.60f + 0.11f * pulse) * fade;
            _slowMoClockHandSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(handAlpha));
        }

        private static Sprite GetSuperSlowMoClockFaceSprite()
        {
            if (_superSlowMoClockFaceSprite != null) return _superSlowMoClockFaceSprite;

            const int size = 128;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            const float half = 60.0f;
            const float sectorStep = Mathf.PI / 6f;

            Color paleGold = new Color(1.00f, 0.96f, 0.80f, 1f);
            Color antiqueGold = new Color(0.984f, 0.749f, 0.141f, 1f);
            Color amethystWhisper = new Color(0.545f, 0.310f, 0.945f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y - cy) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.02f) continue;

                    Color col = Color.clear;

                    // 1. Discreet thin gold/amethyst ring at r = 0.88
                    float ameDist = Mathf.Abs(r - 0.905f);
                    if (ameDist < 0.048f)
                    {
                        float ameA = Mathf.Exp(-(ameDist * ameDist) / (0.022f * 0.022f)) * 0.32f;
                        col = BlendClockLayer(col, amethystWhisper, ameA);
                    }

                    float ringDist = Mathf.Abs(r - 0.88f);
                    if (ringDist < 0.038f)
                    {
                        float core = 1f - Mathf.SmoothStep(0.008f, 0.024f, ringDist);
                        float glow = Mathf.Exp(-(ringDist * ringDist) / (0.018f * 0.018f)) * 0.28f;
                        Color ringCol = Color.Lerp(antiqueGold, paleGold, core * 0.45f);
                        col = BlendClockLayer(col, ringCol, Mathf.Clamp01(core * 0.88f + glow));
                    }

                    // 2. 12 crisp hour markers (4 cardinals slightly longer in pale gold)
                    if (r >= 0.675f && r <= 0.875f)
                    {
                        float ang = Mathf.Atan2(ny, nx);
                        float sectorF = Mathf.Round(ang / sectorStep);
                        int hourIdx = ((int)sectorF % 12 + 12) % 12;
                        bool isCardinal = (hourIdx % 3) == 0;
                        float dAng = Mathf.Abs(ang - sectorF * sectorStep);
                        float perp = r * Mathf.Sin(dAng);

                        float rInner = isCardinal ? 0.70f : 0.775f;
                        const float rOuter = 0.856f;
                        float halfW = isCardinal ? 0.0155f : 0.0105f;
                        const float aa = 0.011f;

                        if (perp < halfW + aa && r > rInner - aa && r < rOuter + aa)
                        {
                            float perpMask = 1f - Mathf.SmoothStep(halfW - aa * 0.35f, halfW + aa, perp);
                            float radMask = Mathf.SmoothStep(rInner - aa, rInner + aa, r)
                                * (1f - Mathf.SmoothStep(rOuter - aa, rOuter + aa, r));
                            float tickA = perpMask * radMask * (isCardinal ? 0.96f : 0.72f);
                            Color tickCol = isCardinal ? paleGold : Color.Lerp(antiqueGold, paleGold, 0.25f);
                            col = BlendClockLayer(col, tickCol, tickA);
                        }
                    }

                    // 3. Discreet central pivot point
                    if (r < 0.095f)
                    {
                        float pivotHalo = Mathf.Exp(-(r * r) / (0.048f * 0.048f)) * 0.28f;
                        float pivotCore = 1f - Mathf.SmoothStep(0.026f, 0.048f, r);
                        col = BlendClockLayer(col, antiqueGold, pivotHalo);
                        col = BlendClockLayer(col, paleGold, pivotCore * 0.92f);
                    }

                    if (col.a > 0.001f)
                        tex.SetPixel(x, y, col);
                }
            }

            tex.Apply(false, false);
            _superSlowMoClockFaceSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                44f,
                0,
                SpriteMeshType.FullRect);
            return _superSlowMoClockFaceSprite;
        }

        private static Sprite GetSuperSlowMoClockHandSprite()
        {
            if (_superSlowMoClockHandSprite != null) return _superSlowMoClockHandSprite;

            const int size = 128;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            const float half = 60.0f;

            Color paleGold = new Color(1.00f, 0.975f, 0.86f, 1f);
            Color warmGold = new Color(0.984f, 0.749f, 0.141f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y - cy) / half;
                if (ny < -0.18f || ny > 0.82f) continue;

                float halfW = ny >= 0f
                    ? Mathf.Lerp(0.021f, 0.0045f, Mathf.Clamp01(ny / 0.75f))
                    : Mathf.Lerp(0.021f, 0.007f, Mathf.Clamp01(-ny / 0.12f));
                float yMask = Mathf.SmoothStep(-0.135f, -0.105f, ny)
                    * (1f - Mathf.SmoothStep(0.735f, 0.765f, ny));

                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / half;
                    float dX = Mathf.Abs(nx);
                    if (dX > 0.14f) continue;

                    Color col = Color.clear;

                    if (yMask > 0.001f)
                    {
                        float haloSigma = halfW + 0.026f;
                        float halo = Mathf.Exp(-(dX * dX) / (haloSigma * haloSigma)) * yMask * 0.24f;
                        float core = (1f - Mathf.SmoothStep(halfW - 0.006f, halfW + 0.011f, dX)) * yMask;
                        col = BlendClockLayer(col, warmGold, halo);
                        col = BlendClockLayer(col, paleGold, core * 0.96f);
                    }

                    // Anchor bead at pivot
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r < 0.065f)
                    {
                        float jewel = 1f - Mathf.SmoothStep(0.022f, 0.040f, r);
                        col = BlendClockLayer(col, paleGold, jewel * 0.94f);
                    }

                    if (col.a > 0.001f)
                        tex.SetPixel(x, y, col);
                }
            }

            tex.Apply(false, false);
            _superSlowMoClockHandSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                44f,
                0,
                SpriteMeshType.FullRect);
            return _superSlowMoClockHandSprite;
        }
    }
}
