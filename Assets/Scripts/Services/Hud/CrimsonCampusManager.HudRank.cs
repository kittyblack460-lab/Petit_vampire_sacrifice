using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RANG VAMPIRE (7 AMELIORATIONS = +1 RANG) & COMBO MEUTE EN DIRECT
        // =====================================================================
        private int _lastObservedRank = 1;
        private float _displayedRankFill;
        private float _rankPopT;
        private float _rankUpBannerTimer;
        private int _rankUpBannerRank = 1;

        private bool _rankStylesInit;
        private GUIStyle _rankMiniLabelStyle;
        private GUIStyle _rankMiniCountStyle;
        private GUIStyle _rankBannerTitleStyle;
        private GUIStyle _rankBannerSubStyle;
        private GUIStyle _comboPillStyle;

        private void EnsureRankHudStyles()
        {
            if (_rankStylesInit || !_stylesInit) return;
            _rankStylesInit = true;

            _rankMiniLabelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _rankMiniCountStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false
            };

            _rankBannerTitleStyle = new GUIStyle(_centerBoldStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _rankBannerSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _comboPillStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
        }

        private void ResetRankVisualState()
        {
            _lastObservedRank = CrimsonBalance.CalcVampireRank(_state);
            _displayedRankFill = CrimsonBalance.CalcRankProgress01(_state);
            _rankPopT = 0f;
            _rankUpBannerTimer = 0f;
            _rankUpBannerRank = _lastObservedRank;
        }

        private void UpdateRankHudAnimations(float udt)
        {
            if (_state != null)
            {
                float targetFill = CrimsonBalance.CalcRankProgress01(_state);
                _displayedRankFill = Mathf.Lerp(_displayedRankFill, targetFill, Mathf.Min(1f, udt * 10f));
                if (Mathf.Abs(_displayedRankFill - targetFill) < 0.002f)
                    _displayedRankFill = targetFill;
            }
            if (_rankPopT > 0f)
                _rankPopT = Mathf.Max(0f, _rankPopT - udt * 2.4f);
            if (_rankUpBannerTimer > 0f)
                _rankUpBannerTimer = Mathf.Max(0f, _rankUpBannerTimer - udt);
        }

        private void NotifyRankProgressChanged()
        {
            if (_state == null) return;
            int rank = CrimsonBalance.CalcVampireRank(_state);
            _rankPopT = 1f;

            Rect rankR = GetRankMiniBarRect();
            SpawnHudBloodBurst(new Rect(rankR.x + rankR.width * 0.5f, rankR.y + 6f, 24f, 16f), 5);

            if (rank > _lastObservedRank)
            {
                _lastObservedRank = rank;
                TriggerVampireRankUp(rank);
            }
            else if (rank < _lastObservedRank)
            {
                _lastObservedRank = rank;
            }
        }

        private void TriggerVampireRankUp(int newRank)
        {
            if (_state == null) return;

            if (newRank > _state.runMaxRank) _state.runMaxRank = newRank;
            if (_state.runMaxRank > _state.bestRank) _state.bestRank = _state.runMaxRank;

            _rankUpBannerRank = newRank;
            _rankUpBannerTimer = 3.8f;
            _displayedRankFill = 0f;

            Color accent = CrimsonBalance.GetRankAccentColor(newRank);
            _audio?.Play("threat_up");
            TriggerShake(0.28f, 0.30f);
            _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.32f);
            SpawnBurst(_playerPos + Vector2.up * 0.85f, 16, accent);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.72f, accent, ParticleKind.PerfectDodgeRing, 1.35f);
            int bonusPct = (newRank - 1) * 8;
            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.15f,
                CrimsonLoc.Pick($"RANG {newRank} ! +{bonusPct}% SANG", $"RANK {newRank}! +{bonusPct}% BLOOD", $"RANGO {newRank}! +{bonusPct}% SANGRE"),
                accent);

            string unlockSummary = CrimsonBalance.GetRankUnlockSummary(newRank);
            if (!string.IsNullOrEmpty(unlockSummary))
            {
                ShowToast(CrimsonLoc.Pick(
                    $"RANG {newRank} (+{bonusPct}% Sang) ! {unlockSummary}",
                    $"RANK {newRank} (+{bonusPct}% Blood)! {unlockSummary}",
                    $"RANGO {newRank} (+{bonusPct}% Sangre)! {unlockSummary}"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick(
                    $"RANG {newRank} ! Puissance vampirique +{bonusPct}% Sang !",
                    $"RANK {newRank}! Vampiric power +{bonusPct}% Blood!",
                    $"RANGO {newRank}! Poder vampirico +{bonusPct}% Sangre!"));
            }
        }

        // Barre segmentee 7 crans reutilisee sur le HUD haut-gauche et dans la Boutique
        private void DrawSegmentedRankBar(Rect barR, int filled, int total, Color accent, float popT)
        {
            if (total <= 0) return;
            Color prev = GUI.color;

            // Fond sombre
            GUI.color = new Color(0.06f, 0.02f, 0.08f, 0.94f);
            GUI.DrawTexture(barR, _whiteTex);

            float pad = 2f;
            float gap = 2f;
            float innerW = Mathf.Max(8f, barR.width - pad * 2f - gap * (total - 1));
            float segW = innerW / total;
            float segH = Mathf.Max(3f, barR.height - pad * 2f);

            for (int i = 0; i < total; i++)
            {
                float sx = barR.x + pad + i * (segW + gap);
                Rect segR = new Rect(sx, barR.y + pad, segW, segH);

                if (i < filled)
                {
                    bool isNewest = i == filled - 1 && popT > 0.05f;
                    Color c = isNewest
                        ? Color.Lerp(accent, GameCatalog.Hex("#fde047"), popT * 0.75f)
                        : accent;
                    GUI.color = c;
                    GUI.DrawTexture(segR, _whiteTex);

                    // Fin reflet superieur lumineux
                    GUI.color = new Color(1f, 0.94f, 0.96f, 0.35f);
                    GUI.DrawTexture(new Rect(segR.x, segR.y, segR.width, Mathf.Max(1f, segR.height * 0.30f)), _whiteTex);
                }
                else
                {
                    GUI.color = new Color(0.22f, 0.12f, 0.24f, 0.78f);
                    GUI.DrawTexture(segR, _whiteTex);
                }
            }

            // Fine bordure coloree
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.55f + popT * 0.35f);
            GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(barR.x, barR.yMax - 1f, barR.width, 1f), _whiteTex);
            GUI.color = prev;
        }

        // Plaque compacte Rang Vampire juste sous le Sang/Meute en haut-gauche
        private void DrawTopLeftRankBar()
        {
            if (_state == null || _showVictoryOverlay) return;
            EnsureRankHudStyles();

            Rect r = GetRankMiniBarRect();
            int rank = CrimsonBalance.CalcVampireRank(_state);
            int prog = CrimsonBalance.CalcRankProgressCount(_state);
            int total = CrimsonBalance.UpgradesPerRank;
            Color accent = CrimsonBalance.GetRankAccentColor(rank);

            float hov = TrackHudHover("hud_rank_mini", r, true);
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.55f, false);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                if (!IsPlayerClimbingOrDropping())
                {
                    OpenGrimoireTab(GrimoireTabShop, 0);
                    SpawnHudBloodBurst(r, 6);
                }
            }

            Color prev = GUI.color;
            // Liseret gauche colore selon le Rang
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);

            Texture2D icon = PixelSpriteFactory.GetUiIcon("threat");
            if (icon != null)
            {
                GUI.color = Color.Lerp(Color.white, accent, 0.35f + _rankPopT * 0.45f);
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 6f, 15f, 15f), icon);
            }

            GUI.color = Color.Lerp(accent, Color.white, _rankPopT * 0.5f);
            string rankLbl = CrimsonLoc.Pick($"RANG {rank}", $"RANK {rank}", $"RANGO {rank}");
            GUI.Label(new Rect(r.x + 25f, r.y + 4f, 56f, 19f), rankLbl, _rankMiniLabelStyle);

            Rect barR = new Rect(r.x + 81f, r.y + 8f, r.width - 116f, 12f);
            DrawSegmentedRankBar(barR, prog, total, accent, _rankPopT);

            GUI.color = GameCatalog.Hex("#e8d5dc");
            GUI.Label(new Rect(r.xMax - 33f, r.y + 4f, 27f, 19f), $"{prog}/{total}", _rankMiniCountStyle);
            GUI.color = prev;
        }

        // Banniere ephemere dramatique lors d'un passage de Rang (Rang 2, Rang 3...)
        private void DrawRankUpBanner()
        {
            if (_rankUpBannerTimer <= 0f || _isDead || _showVictoryOverlay) return;
            EnsureRankHudStyles();

            float alpha = Mathf.Clamp01(_rankUpBannerTimer * 1.35f) * Mathf.Clamp01((3.8f - _rankUpBannerTimer) * 5.0f);
            Color accent = CrimsonBalance.GetRankAccentColor(_rankUpBannerRank);
            string unlockSummary = CrimsonBalance.GetRankUnlockSummary(_rankUpBannerRank);
            bool hasUnlock = !string.IsNullOrEmpty(unlockSummary);
            float bw = Mathf.Min(hasUnlock ? 430f : 390f, UiW - 32f);
            float bh = hasUnlock ? 68f : 52f;
            float by = _bossActive ? 138f : 114f;
            Rect br = new Rect((UiW - bw) * 0.5f, by, bw, bh);

            Color prev = GUI.color;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.28f * pulse * alpha);
            GUI.DrawTexture(new Rect(br.x - 4f, br.y - 4f, br.width + 8f, br.height + 8f), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, alpha * 0.97f);
            GUI.Box(br, GUIContent.none, _panelStyle);

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            GUI.DrawTexture(new Rect(br.x + 3f, br.y + 2f, br.width - 6f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(br.x + 3f, br.yMax - 4f, br.width - 6f, 2f), _whiteTex);

            Texture2D icon = PixelSpriteFactory.GetUiIcon("threat");
            if (icon != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(br.x + 12f, br.y + (bh - 22f) * 0.5f, 22f, 22f), icon);
            }

            _rankBannerTitleStyle.normal.textColor = accent;
            _rankBannerSubStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
            GUI.color = new Color(1f, 1f, 1f, alpha);
            string title = CrimsonLoc.Pick(
                $"RANG {_rankUpBannerRank} ATTEINT !",
                $"RANK {_rankUpBannerRank} REACHED!",
                $"RANGO {_rankUpBannerRank} ALCANZADO!");
            int bonusPct = (_rankUpBannerRank - 1) * 8;
            string sub = CrimsonLoc.Pick(
                $"PUISSANCE VAMPIRIQUE  |  +{bonusPct}% SANG",
                $"VAMPIRIC POWER  |  +{bonusPct}% BLOOD",
                $"PODER VAMPIRICO  |  +{bonusPct}% SANGRE");
            GUI.Label(new Rect(br.x + 36f, br.y + 5f, br.width - 48f, 22f), title, _rankBannerTitleStyle);
            GUI.Label(new Rect(br.x + 36f, br.y + 27f, br.width - 48f, 18f), sub, _rankBannerSubStyle);
            if (hasUnlock)
            {
                _rankBannerSubStyle.normal.textColor = GameCatalog.Hex("#fde047");
                GUI.Label(new Rect(br.x + 36f, br.y + 45f, br.width - 48f, 18f), unlockSummary, _rankBannerSubStyle);
            }
            GUI.color = prev;
        }

        // Badge Combo Sang en direct a cote du compteur de Meute (ex: x2.9)
        private void DrawPackComboPill(float x, float y, int followers, double comboMult, bool danger)
        {
            if (followers < 2) return;
            EnsureRankHudStyles();

            Color accent = comboMult >= 4.0
                ? Color.Lerp(GameCatalog.Hex("#ff3855"), GameCatalog.Hex("#fde047"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                : (comboMult >= 2.4 ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#fb7185"));

            float popScale = 1f + _girlsPopT * 0.10f;
            float pillW = 60f;
            float pillH = 22f;
            Rect pillR = new Rect(x, y + 1f - (popScale - 1f) * 6f, pillW, pillH);

            Color prev = GUI.color;
            GUI.color = new Color(accent.r * 0.24f, accent.g * 0.12f, accent.b * 0.18f, 0.92f);
            GUI.DrawTexture(pillR, _whiteTex);

            float borderA = danger ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 9f)) : 0.65f;
            GUI.color = new Color(accent.r, accent.g, accent.b, borderA);
            GUI.DrawTexture(new Rect(pillR.x, pillR.y, pillR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(pillR.x, pillR.y, 1f, pillR.height), _whiteTex);
            GUI.DrawTexture(new Rect(pillR.xMax - 1f, pillR.y, 1f, pillR.height), _whiteTex);

            Texture2D ic = PixelSpriteFactory.GetUiIcon("stat_combo");
            if (ic != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(pillR.x + 4f, pillR.y + 4f, 14f, 14f), ic);
            }

            GUI.color = accent;
            GUI.Label(new Rect(pillR.x + 20f, pillR.y + 1f, pillR.width - 22f, pillR.height - 2f), $"x{comboMult:0.0}", _comboPillStyle);
            GUI.color = prev;
        }
    }
}
