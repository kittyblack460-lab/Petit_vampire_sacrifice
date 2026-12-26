using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RUNES LUNAIRES D'ARENE
        // =====================================================================
        private int GetTargetBossRuneCount()
        {
            return (_bossSealIndex == 4 && _bossPhase2) ? 3 : 2;
        }

        private void SpawnBossArenaRune()
        {
            Vector2 pos = WorldConfig.AltarPos + new Vector2(8f, 0f);
            for (int tries = 0; tries < 32; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(6f, 15f);
                Vector2 cand = WorldConfig.AltarPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (IsPointBlocked(cand.x, cand.y, 1.0f)) continue;
                if (Vector2.Distance(cand, _playerPos) < 3.8f) continue;

                bool tooClose = false;
                for (int r = 0; r < _bossRunes.Count; r++)
                {
                    if (Vector2.Distance(cand, _bossRunes[r].Pos) < 4.8f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                pos = cand;
                break;
            }

            GameObject go = new GameObject("BossArenaRune");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.1f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BossMysterySpriteAtlas.GetBossRuneSprite(false);
            sr.sortingOrder = -9945;

            _bossRunes.Add(new BossArenaRune
            {
                Go = go,
                Sr = sr,
                Pos = pos,
                AnimTimer = UnityEngine.Random.Range(0f, 6f),
                SpawnAge = 0f
            });
        }

        private void UpdateBossArenaRunes(float dt)
        {
            int targetCount = GetTargetBossRuneCount();
            if (_bossRunes.Count < targetCount)
            {
                _bossRuneRespawnTimer -= dt;
                if (_bossRuneRespawnTimer <= 0f)
                {
                    SpawnBossArenaRune();
                    _bossRuneRespawnTimer = _bossPhase2 ? 4.2f : 5.4f;
                }
            }

            for (int i = _bossRunes.Count - 1; i >= 0; i--)
            {
                BossArenaRune rune = _bossRunes[i];
                if (rune == null || rune.Go == null)
                {
                    _bossRunes.RemoveAt(i);
                    continue;
                }

                rune.AnimTimer += dt;
                rune.SpawnAge += dt;
                float appear = Mathf.Clamp01(rune.SpawnAge * 3.5f);
                float pulse = 0.92f + 0.12f * Mathf.Sin(rune.AnimTimer * 5.2f);
                rune.Go.transform.localScale = Vector3.one * (appear * pulse);
                rune.Go.transform.Rotate(0f, 0f, dt * 32f);

                float dist = Vector2.Distance(_playerPos, rune.Pos);
                if (rune.Sr != null)
                {
                    bool near = dist < 3.6f;
                    rune.Sr.sprite = BossMysterySpriteAtlas.GetBossRuneSprite(near);
                }

                if (dist <= 1.55f)
                {
                    ActivateBossRune(i);
                    if (!_bossActive) return;
                }
            }
        }

        private void ActivateBossRune(int index)
        {
            if (index < 0 || index >= _bossRunes.Count) return;
            BossArenaRune rune = _bossRunes[index];
            Vector2 runePos = rune.Pos;

            if (rune.Go != null) Destroy(rune.Go);
            _bossRunes.RemoveAt(index);

            _bossRuneRespawnTimer = Mathf.Min(_bossRuneRespawnTimer > 0f ? _bossRuneRespawnTimer : 5f, _bossPhase2 ? 4.0f : 5.0f);

            // Eclair lunaire dore-cramoisi vers le Boss
            SpawnBurst(runePos + Vector2.up * 0.4f, 10, GameCatalog.Hex("#fde047"));
            SpawnParticle(runePos, Vector2.zero, 0.50f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.15f);
            for (int k = 0; k < 4; k++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 0.5f;
                Color wCol = (k % 2 == 0) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ef1d42");
                _fx?.SpawnSoulWisp(runePos + jitter, _bossWorldPos + Vector2.up * 0.8f, wCol);
            }

            int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * 0.12f));
            _audio?.Play("boss_hit");
            SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.1f, CrimsonLoc.Pick6("RUNE LUNAIRE !", "LUNAR RUNE!", "RUNA LUNAR!", "MONDRUNE!", "RUNA LUNARE!", "RUNA LUNAR!") + $" -{dmg} HP", GameCatalog.Hex("#38bdf8"));
            DamageBoss(dmg);
        }

        // =====================================================================
        // INTERACTIONS SACRIFICE & CLIN D'OEIL (CHARM PULSE)
        // =====================================================================
        private void OnBossSacrificeTriggered(int sacrificedCount, bool atAltar)
        {
            if (!_bossActive || _bossDef == null || sacrificedCount <= 0) return;

            int dmg = CrimsonBalance.CalcBossSacrificeDamage(_bossMaxHp, sacrificedCount, atAltar);
            if (dmg <= 0) return;

            Vector2 origin = atAltar ? WorldConfig.AltarPos : _playerPos;
            int wispCount = Mathf.Clamp(sacrificedCount + 2, 3, 10);
            for (int i = 0; i < wispCount; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.1f;
                Color col = (i % 3 == 0) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ef1d42");
                _fx?.SpawnSoulWisp(origin + offset + Vector2.up * 0.4f, _bossWorldPos + Vector2.up * 0.8f, col);
            }

            _audio?.Play("boss_hit");
            SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.2f, CrimsonLoc.Pick6("RITUEL !", "RITUAL!", "RITUAL!", "RITUAL!", "RITUALE!", "RITUAL!") + $" -{dmg} HP", GameCatalog.Hex("#ff4563"));
            DamageBoss(dmg);
        }

        private void OnBossCharmPulseTriggered(Vector2 origin, float radius)
        {
            if (!_bossActive || _bossDef == null) return;

            for (int i = _bossRunes.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(origin, _bossRunes[i].Pos) <= radius + 1.5f)
                {
                    ActivateBossRune(i);
                    if (!_bossActive) return;
                }
            }

            if (_bossCharmPulseChipCd <= 0f && Vector2.Distance(origin, _bossWorldPos) <= radius)
            {
                _bossCharmPulseChipCd = 2.4f;
                int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * 0.04f));
                _bossStunTimer = Mathf.Max(_bossStunTimer, 0.45f);
                _audio?.Play("boss_hit");
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 1.9f, CrimsonLoc.Pick6("CHARME !", "CHARM!", "ENCANTO!", "CHARME!", "FASCINO!", "CHARME!") + $" -{dmg} HP", GameCatalog.Hex("#fb7185"));
                DamageBoss(dmg);
            }
        }

        // =====================================================================
        // HUD : BARRE DE VIE DU BOSS & MARQUEURS MINIMAP
        // =====================================================================
        private void DrawBossHealthBar()
        {
            if (!_bossActive || _bossDef == null || _isDead || _whiteTex == null) return;

            if (_bossHintStyle == null && _smallStyle != null)
            {
                _bossHintStyle = new GUIStyle(_smallStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    wordWrap = false
                };
            }

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float w = Mathf.Min(450f, UiW - 28f);
            float h = 82f;
            float x = cx - w * 0.5f;
            float y = 74f;

            Rect panelR = new Rect(x, y, w, h);
            Color prevCol = GUI.color;

            GUI.Box(panelR, GUIContent.none, _panelStyle);

            // Liseret haut & bas gothique (s'intensifie en Phase II)
            float accentPulse = _bossPhase2 ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f)) : 0.85f;
            Color rimCol = _bossPhaseBannerTimer > 0f
                ? GameCatalog.Hex("#fde047")
                : (_bossPhase2 ? GameCatalog.Hex("#ef1d42") : _bossDef.AuraColor);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, accentPulse);
            GUI.DrawTexture(new Rect(x + 4f, y + 2f, w - 8f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(x + 4f, y + h - 4f, w - 8f, 2f), _whiteTex);

            // Ligne 1 : Icone + Nom & Titre + Tag Phase I / II
            float nameX = x + 12f;
            Texture2D bossIcon = BossMysterySpriteAtlas.GetUiIconExtension("boss");
            if (bossIcon != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(nameX, y + 7f, 18f, 18f), bossIcon);
                nameX += 22f;
            }

            GUI.color = GameCatalog.Hex("#f5e6e8");
            string titleLine = $"{T(_bossDef.Name)} - {T(_bossDef.Title)}";
            GUI.Label(new Rect(nameX, y + 5f, w - (nameX - x) - 82f, 22f), titleLine, _boldStyle);

            string phaseTag = (_bossPhase2 ? CrimsonLoc.Pick6("PHASE II", "PHASE II", "FASE II", "PHASE II", "FASE II", "FASE II") : CrimsonLoc.Pick6("PHASE I", "PHASE I", "FASE I", "PHASE I", "FASE I", "FASE I"));
            GUI.color = _bossPhase2
                ? Color.Lerp(GameCatalog.Hex("#ff4563"), GameCatalog.Hex("#fde047"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f))
                : GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(x + w - 82f, y + 6f, 72f, 20f), phaseTag, _centerBoldStyle);

            // Ligne 2 : Jauge de vie cramoisie / or avec encoche 50%
            Rect barR = new Rect(x + 12f, y + 30f, w - 24f, 20f);
            GUI.color = new Color(0.06f, 0.01f, 0.07f, 0.95f);
            GUI.DrawTexture(barR, _whiteTex);

            float hpFrac = _bossMaxHp > 0 ? Mathf.Clamp01(_bossHp / (float)_bossMaxHp) : 0f;
            if (hpFrac > 0.001f)
            {
                Color fillCol = _bossHitFlashTimer > 0f
                    ? GameCatalog.Hex("#fde047")
                    : (_bossPhase2 ? GameCatalog.Hex("#e11d48") : Color.Lerp(GameCatalog.Hex("#b91c1c"), GameCatalog.Hex("#f2cc72"), 0.25f));
                GUI.color = fillCol;
                GUI.DrawTexture(new Rect(barR.x + 2f, barR.y + 2f, (barR.width - 4f) * hpFrac, barR.height - 4f), _whiteTex);

                // Reflet superieur dore
                GUI.color = new Color(1f, 0.90f, 0.65f, 0.28f);
                GUI.DrawTexture(new Rect(barR.x + 2f, barR.y + 2f, (barR.width - 4f) * hpFrac, 4f), _whiteTex);
            }

            // Encoche Phase II (50%)
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.72f);
            GUI.DrawTexture(new Rect(barR.x + barR.width * 0.5f - 1f, barR.y + 1f, 2f, barR.height - 2f), _whiteTex);

            // Texte numerique HP centre
            GUI.color = Color.white;
            GUI.Label(barR, $"{_bossHp} / {_bossMaxHp} HP", _centerBoldStyle);

            // Ligne 3 : Indice concis
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(x + 10f, y + 53f, w - 20f, 18f), CrimsonLoc.Pick(
                "Esquive Parfaite [Dash] / Sacrifice / Runes Lunaires",
                "Perfect Dodge [Dash] / Sacrifice / Lunar Runes",
                "Esquive Perfecto [Dash] / Sacrificio / Runas Lunares"), _bossHintStyle ?? _smallStyle);

            GUI.color = prevCol;
        }

        private void DrawBossMinimapMarkers(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (!_bossActive || _whiteTex == null) return;

            Color prevCol = GUI.color;

            // Points cyan-or pour les Runes Lunaires actives
            float runePulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < _bossRunes.Count; i++)
            {
                BossArenaRune rune = _bossRunes[i];
                if (rune == null) continue;
                float rx = ix + rune.Pos.x * sx;
                float ry = iy + ih - rune.Pos.y * sy;
                GUI.color = new Color(0.22f, 0.74f, 0.97f, 0.45f * runePulse * alphaMult);
                GUI.DrawTexture(new Rect(rx - 3.5f, ry - 3.5f, 7f, 7f), _whiteTex);
                GUI.color = new Color(0.95f, 0.86f, 0.45f, alphaMult);
                GUI.DrawTexture(new Rect(rx - 1.5f, ry - 1.5f, 3f, 3f), _whiteTex);
            }

            // Marqueur or/cramoisi pulsant pour le Boss (si dans le rayon radar)
            if (IsWithinRadarRange(_bossWorldPos))
            {
                float bx = ix + _bossWorldPos.x * sx;
                float by = iy + ih - _bossWorldPos.y * sy;
                float wave = Mathf.Repeat(Time.unscaledTime * 1.8f, 1f);
                float ping = 6f + wave * 11f;
                GUI.color = new Color(0.95f, 0.14f, 0.28f, (1f - wave) * 0.70f * alphaMult);
                GUI.DrawTexture(new Rect(bx - ping * 0.5f, by - ping * 0.5f, ping, ping), _whiteTex);

                GUI.color = new Color(0.90f, 0.10f, 0.24f, alphaMult);
                GUI.DrawTexture(new Rect(bx - 4f, by - 4f, 8f, 8f), _whiteTex);
                GUI.color = new Color(0.96f, 0.82f, 0.44f, alphaMult);
                GUI.DrawTexture(new Rect(bx - 2.5f, by - 2.5f, 5f, 5f), _whiteTex);
            }

            GUI.color = prevCol;
        }
    }
}
