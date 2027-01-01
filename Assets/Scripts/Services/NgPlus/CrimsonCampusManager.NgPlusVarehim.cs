using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Shared Post-Game / New Game+ threat on Map 1:
    /// Varehim "Despierto" (Awakened) appears every 30 seconds and seals the Crimson Altar
    /// for 15 seconds, preventing sacrifices and suppressing the Altar sanctuary shield.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float VarehimAltarIntervalSec = 35f;
        private const float VarehimAltarLockDurationSec = 10f;
        private const float VarehimAltarPreWarnSec = 5f;

        private float _varehimAltarCycleTimer;
        private float _varehimAltarLockLeft;
        private bool _varehimAltarPreWarnSent;
        private float _varehimAltarAnimTimer;
        private float _varehimAltarBlockToastCd;

        private GameObject _varehimAltarGo;
        private SpriteRenderer _varehimAltarSpriteSr;
        private SpriteRenderer _varehimAltarSealSr;
        private SpriteRenderer _varehimAltarGlowSr;

        private bool IsAltarBlockedByVarehim()
        {
            return IsMap1NgPlusVarehimActive() && _varehimAltarLockLeft > 0f;
        }

        private float GetVarehimAltarLockTimeLeft()
        {
            return IsAltarBlockedByVarehim() ? _varehimAltarLockLeft : 0f;
        }

        private float GetSecondsUntilVarehimAltarLock()
        {
            if (!IsMap1NgPlusVarehimActive()) return 0f;
            if (_varehimAltarLockLeft > 0f) return 0f;
            return Mathf.Max(0f, VarehimAltarIntervalSec - _varehimAltarCycleTimer);
        }

        private void ResetNgPlusVarehimState()
        {
            _varehimAltarCycleTimer = 0f;
            _varehimAltarLockLeft = 0f;
            _varehimAltarPreWarnSent = false;
            _varehimAltarAnimTimer = 0f;
            _varehimAltarBlockToastCd = 0f;
            CleanupNgPlusVarehimVisuals();
        }

        private void CleanupNgPlusVarehimVisuals()
        {
            if (_varehimAltarGo != null)
            {
                Destroy(_varehimAltarGo);
                _varehimAltarGo = null;
            }
            _varehimAltarSpriteSr = null;
            _varehimAltarSealSr = null;
            _varehimAltarGlowSr = null;
        }

        private void SpawnVarehimAltarVisuals()
        {
            CleanupNgPlusVarehimVisuals();

            Vector2 altarPos = WorldConfig.AltarPos;
            _varehimAltarGo = new GameObject("NgPlusVarehimAltarSealer");
            _varehimAltarGo.transform.position = new Vector3(altarPos.x, altarPos.y, 0f);

            // Rotating arcane seal covering the Altar circle
            GameObject sealGo = new GameObject("VarehimSealRing");
            sealGo.transform.SetParent(_varehimAltarGo.transform);
            sealGo.transform.localPosition = Vector3.zero;
            sealGo.transform.localScale = Vector3.one * WorldConfig.AltarSanctuaryRadius;
            _varehimAltarSealSr = sealGo.AddComponent<SpriteRenderer>();
            _varehimAltarSealSr.sprite = NgPlusHazardSprites.GetVarehimAltarSealSprite();
            _varehimAltarSealSr.sortingOrder = -9940;

            // Dark violet pulse glow
            GameObject glowGo = new GameObject("VarehimAltarGlow");
            glowGo.transform.SetParent(_varehimAltarGo.transform);
            glowGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            glowGo.transform.localScale = Vector3.one * 4.8f;
            _varehimAltarGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _varehimAltarGlowSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("ng_varehim_glow", new Color(0.82f, 0.16f, 0.92f, 0.65f), 64);
            _varehimAltarGlowSr.sortingOrder = -9938;

            // Hovering Varehim "Despierto" sprite guarding the Altar
            GameObject bodyGo = new GameObject("VarehimBody");
            bodyGo.transform.SetParent(_varehimAltarGo.transform);
            bodyGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            bodyGo.transform.localScale = Vector3.one * 1.38f;
            _varehimAltarSpriteSr = bodyGo.AddComponent<SpriteRenderer>();
            _varehimAltarSpriteSr.sprite = PixelSpriteFactory.GetVarehimSprite(0);
            _varehimAltarSpriteSr.sortingOrder = Mathf.RoundToInt(-altarPos.y * 100f) + 65;
        }

        private void TriggerVarehimAltarLock()
        {
            _varehimAltarLockLeft = VarehimAltarLockDurationSec;
            _varehimAltarCycleTimer = 0f;
            _varehimAltarPreWarnSent = false;
            _varehimAltarAnimTimer = 0f;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            SpawnVarehimAltarVisuals();

            // Non-lethal pushback if player was standing on the Altar when Varehim awakens
            Vector2 fromAltar = _playerPos - WorldConfig.AltarPos;
            float dist = fromAltar.magnitude;
            if (dist < WorldConfig.AltarSanctuaryRadius + 0.85f)
            {
                Vector2 pushDir = dist > 0.01f ? (fromAltar / dist) : Vector2.down;
                Vector2 safeOut = FindSafeWalkablePos(
                    WorldConfig.AltarPos + pushDir * (WorldConfig.AltarSanctuaryRadius + 1.35f),
                    0.65f);
                _playerPos = safeOut;
                _prevPlayerPosForVel = safeOut;
                if (_playerGo != null)
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }

            TriggerShake(0.28f, 0.34f);
            _audio?.PlayAt("varehim_altar_seal", WorldConfig.AltarPos);
            SpawnBurst(WorldConfig.AltarPos + Vector2.up * 0.6f, 12, GameCatalog.Hex("#d946ef"));
            SpawnFloatLabel(
                WorldConfig.AltarPos + Vector2.up * 2.4f,
                CrimsonLoc.Pick(
                    "VAREHIM EVEILLE : AUTEL BLOQUE (10s) !",
                    "AWAKENED VAREHIM: ALTAR SEALED (10s)!",
                    "VAREHIM DESPIERTO: ALTAR BLOQUEADO (10s)!"),
                GameCatalog.Hex("#f472b6"));
            ShowToast(CrimsonLoc.Pick(
                "Varehim Eveille scelle l'Autel pendant 10s ! Impossible de sacrifier !",
                "Awakened Varehim seals the Altar for 10s! Sacrifices blocked!",
                "Varehim Despierto bloquea el Altar 10s! No puedes sacrificar!"));
        }

        private void NotifyAltarBlockedByVarehim()
        {
            if (_varehimAltarBlockToastCd > 0f) return;
            _varehimAltarBlockToastCd = 1.4f;
            int secs = Mathf.CeilToInt(_varehimAltarLockLeft);
            _audio?.Play("altar_sealed_deny");
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.7f,
                CrimsonLoc.Pick6(
                    $"AUTEL BLOQUE ({secs}s) !",
                    $"ALTAR SEALED ({secs}s)!",
                    $"ALTAR BLOQUEADO ({secs}s)!",
                    $"ALTAR GESPERRT ({secs}s)!",
                    $"ALTARE BLOCCATO ({secs}s)!",
                    $"ALTAR BLOQUEADO ({secs}s)!"),
                GameCatalog.Hex("#f472b6"));
            ShowBlockedAction(CrimsonLoc.Pick6(
                $"Varehim Eveille bloque l'Autel encore {secs}s !",
                $"Awakened Varehim blocks the Altar for {secs}s!",
                $"Varehim Despierto bloquea el Altar {secs}s mas!",
                $"Der Erwachte Varehim sperrt den Altar noch {secs}s!",
                $"Varehim Risvegliato blocca l'Altare per altri {secs}s!",
                $"Varehim Desperto bloqueia o Altar por mais {secs}s!"));
        }

        private void UpdateNgPlusVarehim(float realDt)
        {
            if (_varehimAltarBlockToastCd > 0f)
                _varehimAltarBlockToastCd = Mathf.Max(0f, _varehimAltarBlockToastCd - realDt);

            if (_varehimAltarLockLeft > 0f)
            {
                _varehimAltarLockLeft = Mathf.Max(0f, _varehimAltarLockLeft - realDt);
                _varehimAltarAnimTimer += realDt;

                if (_varehimAltarGo == null)
                    SpawnVarehimAltarVisuals();

                if (_varehimAltarSpriteSr != null)
                {
                    int frame = Mathf.FloorToInt(_varehimAltarAnimTimer * 12f) % 4;
                    _varehimAltarSpriteSr.sprite = PixelSpriteFactory.GetVarehimSprite(frame);
                    Sprite altarArt = CharacterArtV2.Get("varehim", CharacterArtV2.Anim.Idle, Mathf.FloorToInt(_varehimAltarAnimTimer * 7f));
                    if (altarArt != null) _varehimAltarSpriteSr.sprite = altarArt;
                    float bob = Mathf.Sin(_varehimAltarAnimTimer * 4.8f) * 0.22f;
                    _varehimAltarSpriteSr.transform.localPosition = new Vector3(0f, 0.95f + bob, 0f);
                    _varehimAltarSpriteSr.flipX = (_playerPos.x < WorldConfig.AltarPos.x);
                    float fade = _varehimAltarLockLeft < 0.7f ? Mathf.Clamp01(_varehimAltarLockLeft / 0.7f) : 1f;
                    Color pulseCol = Color.Lerp(Color.white, GameCatalog.Hex("#f472b6"), 0.28f + 0.24f * Mathf.Sin(_varehimAltarAnimTimer * 10f));
                    pulseCol.a = fade;
                    _varehimAltarSpriteSr.color = pulseCol;
                }

                if (_varehimAltarSealSr != null)
                {
                    _varehimAltarSealSr.transform.Rotate(0f, 0f, -realDt * 34f);
                    float scalePulse = 1f + 0.035f * Mathf.Sin(_varehimAltarAnimTimer * 7f);
                    _varehimAltarSealSr.transform.localScale = Vector3.one * (WorldConfig.AltarSanctuaryRadius * scalePulse);
                    float fade = _varehimAltarLockLeft < 0.7f ? Mathf.Clamp01(_varehimAltarLockLeft / 0.7f) : 0.92f;
                    _varehimAltarSealSr.color = new Color(1f, 1f, 1f, fade);
                }

                if (_varehimAltarGlowSr != null)
                {
                    float gp = 0.75f + 0.25f * Mathf.Sin(_varehimAltarAnimTimer * 8f);
                    float fade = _varehimAltarLockLeft < 0.7f ? Mathf.Clamp01(_varehimAltarLockLeft / 0.7f) : 1f;
                    _varehimAltarGlowSr.color = new Color(1f, 1f, 1f, gp * fade);
                }

                // Softly repel player from stepping onto the sealed Altar center
                Vector2 fromAltar = _playerPos - WorldConfig.AltarPos;
                float dist = fromAltar.magnitude;
                if (dist < WorldConfig.AltarRadius * 0.85f && _dashTimer <= 0f)
                {
                    Vector2 push = dist > 0.01f ? (fromAltar / dist) : Vector2.down;
                    Vector2 pushed = _playerPos + push * (9.5f * realDt);
                    if (!IsPointBlocked(pushed.x, pushed.y, 0.45f))
                    {
                        _playerPos = pushed;
                        if (_playerGo != null)
                            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                    }
                    NotifyAltarBlockedByVarehim();
                }

                if (_varehimAltarLockLeft <= 0f)
                {
                    CleanupNgPlusVarehimVisuals();
                    SpawnBurst(WorldConfig.AltarPos + Vector2.up * 0.6f, 10, GameCatalog.Hex("#c084fc"));
                    _audio?.Play("mystery_chime");
                    ShowToast(CrimsonLoc.Pick(
                        "Varehim s'efface : l'Autel Cramoisi est de nouveau ouvert !",
                        "Varehim fades: the Crimson Altar is open again!",
                        "Varehim desaparece: el Altar Carmesi esta libre otra vez!"));
                }
                return;
            }

            // Countdown to next awakening (paused while a chase Varehim is already active)
            if (HasActiveVarehim())
                return;

            _varehimAltarCycleTimer += realDt;
            float left = VarehimAltarIntervalSec - _varehimAltarCycleTimer;
            if (!_varehimAltarPreWarnSent && left <= VarehimAltarPreWarnSec && left > 0f)
            {
                _varehimAltarPreWarnSent = true;
                _audio?.Play("mystery_chime");
                ShowToast(CrimsonLoc.Pick(
                    "ALERTE : Varehim Eveille va bloquer l'Autel dans 5s !",
                    "ALERT: Awakened Varehim will seal the Altar in 5s!",
                    "ALERTA: Varehim Despierto bloqueara el Altar en 5s!"));
            }

            if (_varehimAltarCycleTimer >= VarehimAltarIntervalSec)
            {
                TriggerVarehimAltarLock();
            }
        }

        /// <summary>Top-center dramatic banner while Varehim "Despierto" is blocking the Altar.</summary>
        private float DrawVarehimAltarLockBanner(float cx, float y)
        {
            float left = GetVarehimAltarLockTimeLeft();
            if (left <= 0f) return y;

            float w = 310f;
            float h = 30f;
            Rect r = new Rect(cx - w * 0.5f, y, w, h);
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 11f);

            Color prev = GUI.color;
            GUI.color = new Color(0.16f, 0.03f, 0.22f, 0.95f);
            GUI.DrawTexture(r, _whiteTex);

            // Draining magenta progress bar at bottom
            float frac = Mathf.Clamp01(left / VarehimAltarLockDurationSec);
            GUI.color = Color.Lerp(GameCatalog.Hex("#c026d3"), GameCatalog.Hex("#f472b6"), pulse);
            GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 4f, (r.width - 4f) * frac, 3f), _whiteTex);

            // Frame
            GUI.color = new Color(0.92f, 0.34f, 0.96f, 0.85f * pulse);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 3f, r.y, 3f, r.height), _whiteTex);

            Texture2D icon = PixelSpriteFactory.GetUiIcon("threat");
            if (icon != null)
            {
                GUI.color = GameCatalog.Hex("#f472b6");
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 6f, 16f, 16f), icon);
            }

            string label = CrimsonLoc.Pick6(
                $"VAREHIM EVEILLE — AUTEL BLOQUE : {left:0.0}s",
                $"AWAKENED VAREHIM — ALTAR SEALED: {left:0.0}s",
                $"VAREHIM DESPIERTO — ALTAR BLOQUEADO: {left:0.0}s",
                $"ERWACHTER VAREHIM — ALTAR GESPERRT: {left:0.0}s",
                $"VAREHIM RISVEGLIATO — ALTARE BLOCCATO: {left:0.0}s",
                $"VAREHIM DESPERTO — ALTAR BLOQUEADO: {left:0.0}s");
            GUI.color = GameCatalog.Hex("#fdf4ff");
            GUI.Label(new Rect(r.x + 26f, r.y + 2f, r.width - 32f, r.height - 6f), label, _keyStyle);
            GUI.color = prev;
            return y + h + 5f;
        }

        private Rect GetNgPlusVarehimCountdownRect()
        {
            if (!IsMap1NgPlusVarehimActive() || _isDead || _showVictoryOverlay || IsVictorySequenceActive())
                return Rect.zero;
            Rect sw = GetMapQuickSwitcherRect();
            return new Rect(sw.x, sw.yMax + 5f, sw.width, 22f);
        }

        /// <summary>Compact countdown chip below the Map Quick-Switcher when Map 1 NG+ Varehim is active.</summary>
        private void DrawNgPlusVarehimCountdownPill()
        {
            Rect r = GetNgPlusVarehimCountdownRect();
            if (r.width <= 1f) return;

            bool locked = IsAltarBlockedByVarehim();
            float secs = locked ? GetVarehimAltarLockTimeLeft() : GetSecondsUntilVarehimAltarLock();
            bool urgent = locked || secs <= 8f;
            float pulse = urgent ? (0.68f + 0.32f * Mathf.Sin(Time.unscaledTime * 10f)) : 0.88f;

            Color prev = GUI.color;
            GUI.color = locked
                ? new Color(0.24f, 0.04f, 0.28f, 0.94f)
                : new Color(0.08f, 0.04f, 0.12f, 0.88f);
            GUI.DrawTexture(r, _whiteTex);

            Color accent = locked
                ? GameCatalog.Hex("#f472b6")
                : (urgent ? GameCatalog.Hex("#e879f9") : GameCatalog.Hex("#c084fc"));
            GUI.color = new Color(accent.r, accent.g, accent.b, pulse);
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);

            int whole = Mathf.CeilToInt(secs);
            string txt = locked
                ? CrimsonLoc.Pick6($"VAREHIM BLOQUE {whole}s", $"VAREHIM LOCK {whole}s", $"VAREHIM BLOQ. {whole}s", $"VAREHIM SPERRE {whole}s", $"VAREHIM BLOCCO {whole}s", $"VAREHIM BLOQ. {whole}s")
                : CrimsonLoc.Pick6($"Varehim : 0:{whole:00}", $"Varehim: 0:{whole:00}", $"Varehim: 0:{whole:00}", $"Varehim: 0:{whole:00}", $"Varehim: 0:{whole:00}", $"Varehim: 0:{whole:00}");

            GUIStyle lbl = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = locked ? GameCatalog.Hex("#fdf4ff") : accent }
            };
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 4f, r.y + 1f, r.width - 6f, r.height - 2f), txt, lbl);
            GUI.color = prev;
        }
    }
}
