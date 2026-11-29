using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Dock minimal centre en bas : fine barre Lune de Sang animee + 3 icones gothiques a hoover sanglant
        private void DrawMinimalBottomDock()
        {
            Rect dock = GetBottomDockRect();

            // Fine jauge Lune de Sang (7px) lissee avec reflet mobile
            float barW = 212f;
            float barX = dock.x + (dock.width - barW) * 0.5f;
            float barY = dock.y + 2f;
            float fillW = (barW - 2f) * Mathf.Clamp01(_displayedMoonFill);

            GUI.color = new Color(0.06f, 0.02f, 0.07f, 0.88f);
            GUI.DrawTexture(new Rect(barX, barY, barW, 7f), _whiteTex);
            if (_state.moonTimeLeft > 0f)
            {
                float glowA = 0.22f + 0.16f * Mathf.Sin(Time.unscaledTime * 8f);
                GUI.color = new Color(0.95f, 0.12f, 0.26f, glowA);
                GUI.DrawTexture(new Rect(barX - 3f, barY - 2f, barW + 6f, 11f), _whiteTex);
            }
            GUI.color = _state.moonTimeLeft > 0f
                ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f))
                : GameCatalog.Hex("#b8102d");
            GUI.DrawTexture(new Rect(barX + 1f, barY + 1f, fillW, 5f), _whiteTex);

            // Reflet clair glissant sur la jauge de Lune de Sang
            if (fillW > 10f)
            {
                float shimT = Mathf.Repeat(Time.unscaledTime * 0.95f, 1.4f);
                if (shimT < 1f)
                {
                    float sx = barX + 1f + shimT * Mathf.Max(0f, fillW - 14f);
                    GUI.color = new Color(1f, 0.72f, 0.78f, 0.55f * Mathf.Sin(shimT * Mathf.PI));
                    GUI.DrawTexture(new Rect(sx, barY + 1f, Mathf.Min(14f, fillW), 5f), _whiteTex);
                }
            }
            GUI.color = Color.white;

            if (_state.moonTimeLeft > 0f)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 1.5f;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(barX, barY - 19f + bob, barW, 17f), "x2  " + _state.moonTimeLeft.ToString("0.0") + "s", _keyStyle);
                GUI.color = Color.white;
            }

            // 3 slots carres 64x64 : Dash, Clin d'oeil, Sacrifice
            float slotS = 64f;
            float gap = 12f;
            float startX = dock.x + (dock.width - (slotS * 3f + gap * 2f)) * 0.5f;
            float slotY = dock.y + 15f;

            // 1. Bat Dash [SHIFT / B] — verrouille tant que "Forme Chauve-Souris" n'est pas debloquee
            bool dashUnlocked = IsDashUnlocked();
            float dashMaxCd = CrimsonBalance.CalcDashCooldown(_state, batDashCooldown, batDashWingsCooldown);
            bool dashReady = dashUnlocked && _dashCooldown <= 0f && _dashTimer <= 0f;
            if (dashUnlocked)
            {
                if (DrawGothicActionSlot("slot_bat", new Rect(startX, slotY, slotS, slotS), "bat", GetActionHint("dash"), dashReady, _dashCooldown, dashMaxCd, null, Color.white, _slotDashRecoil, _slotDashReadyFlash))
                    TriggerBatDash();
            }
            else
            {
                bool canAffordDash = _state.blood >= BatDashUnlockCost;
                string lockBadge = GameCatalog.FormatNumber(BatDashUnlockCost) + " " + T("Sang");
                Color lockTint = canAffordDash
                    ? Color.Lerp(new Color(0.55f, 0.35f, 0.65f, 0.90f), GameCatalog.Hex("#f2cc72"), 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f))
                    : new Color(0.32f, 0.26f, 0.36f, 0.72f);
                if (DrawGothicActionSlot("slot_bat", new Rect(startX, slotY, slotS, slotS), "bat", CrimsonLoc.Pick("VERR.", "LOCK", "BLOQ."), true, 0f, 1f, lockBadge, lockTint, 0f, canAffordDash ? 0.35f : 0f))
                {
                    if (!IsPlayerClimbingOrDropping())
                    {
                        _activeMerchantPanel = 0;
                        _activeTab = 0;
                        _shopSubTab = 0;
                        _drawerOpen = true;
                        _grimoireFocusIdx = 0;
                        _shopScroll.y = 0f;
                    }
                }
            }

            // 2. Baiser / Charm Pulse [ESPACE / A] — verrouille tant que "Baiser de Charme" n'est pas debloque
            bool pulseUnlocked = IsCharmPulseUnlocked();
            float pulseMaxCd = _state.upgrades.Contains("fangs") ? 1.8f : 2.8f;
            bool pulseReady = pulseUnlocked && _pulseCooldown <= 0f;
            if (pulseUnlocked)
            {
                if (DrawGothicActionSlot("slot_eye", new Rect(startX + slotS + gap, slotY, slotS, slotS), "eye", GetActionHint("wink"), pulseReady, _pulseCooldown, pulseMaxCd, null, Color.white, _slotPulseRecoil, _slotPulseReadyFlash))
                    TriggerCharmPulse();
            }
            else
            {
                bool canAffordPulse = _state.blood >= CharmPulseUnlockCost;
                string lockBadge = GameCatalog.FormatNumber(CharmPulseUnlockCost) + " " + T("Sang");
                Color lockTint = canAffordPulse
                    ? Color.Lerp(new Color(0.65f, 0.28f, 0.44f, 0.90f), GameCatalog.Hex("#f2cc72"), 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f))
                    : new Color(0.32f, 0.26f, 0.36f, 0.72f);
                if (DrawGothicActionSlot("slot_eye", new Rect(startX + slotS + gap, slotY, slotS, slotS), "eye", CrimsonLoc.Pick("VERR.", "LOCK", "BLOQ."), true, 0f, 1f, lockBadge, lockTint, 0f, canAffordPulse ? 0.35f : 0f))
                {
                    if (!IsPlayerClimbingOrDropping())
                    {
                        _activeMerchantPanel = 0;
                        _activeTab = 0;
                        _shopSubTab = 0;
                        _drawerOpen = true;
                        _grimoireFocusIdx = 0;
                        _shopScroll.y = 0f;
                    }
                }
            }

            // 3. Sacrifice [F / X]
            bool atAltar = IsPlayerAtAltar();
            int girls = GetTotalGirls();
            bool canSacrifice = girls > 0 && CanSacrificeAt(atAltar);
            double sacVal = GetCrowdSacrificeValue(atAltar || !WorldConfig.SacrificeOutsideAltarEnabled);
            string sacBadge = girls > 0 ? "+" + GameCatalog.FormatNumber(sacVal) : null;
            Color sacTint = (atAltar && girls > 0)
                ? Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 8f))
                : (canSacrifice ? GameCatalog.Hex("#ffccd5") : new Color(0.5f, 0.45f, 0.5f, 0.7f));
            if (DrawGothicActionSlot("slot_sacrifice", new Rect(startX + (slotS + gap) * 2f, slotY, slotS, slotS), "sacrifice", GetActionHint("sacrifice"), canSacrifice, 0f, 1f, sacBadge, sacTint, _slotSacRecoil, (atAltar && girls > 0) ? (0.4f + 0.4f * Mathf.Sin(Time.unscaledTime * 7f)) : 0f))
                SacrificeCrowd(atAltar);

            // Rappel contextuel ultra-court sur l'Autel (sans texte permanent ailleurs)
            if (atAltar && girls == 0 && !_state.eternalNightAchieved && (_state.tutorialCompleted || _state.tutorialStep >= 5) && IsMoonTabUnlocked())
            {
                bool bossReady = IsCurrentSealReadyForBoss();
                if (bossReady)
                {
                    Rect pill = new Rect(dock.x + (dock.width - 154f) * 0.5f, dock.y - 28f, 154f, 24f);
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUI.Box(pill, $"[{GetActionHint("sacrifice")}] BOSS", _cardStyle);
                    GUI.color = prev;
                }
                else if (_state.blood > 0.0)
                {
                    Rect pill = new Rect(dock.x + (dock.width - 168f) * 0.5f, dock.y - 28f, 168f, 24f);
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#ff8095");
                    GUI.Box(pill, $"[{GetActionHint("offer")}] {T("OFFRIR")} 50%", _cardStyle);
                    GUI.color = prev;
                }
            }

            // Bouton d'incitation a depenser son sang en ameliorations (hors arbre et hors Grimoire)
            DrawUpgradeIncentiveButton(dock);
        }

        private bool HasAffordableBloodUpgrade()
        {
            if (_state == null) return false;
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost) return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost) return true;
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
            {
                if (GetRepLevel(rep.Id) < rep.MaxLevel && _state.blood >= GetRepCost(rep)) return true;
            }
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
            {
                if (!_state.upgrades.Contains(u.Id) && _state.blood >= u.Cost) return true;
            }
            return false;
        }

        private Rect GetUpgradeIncentiveRect(Rect dock)
        {
            float w = 236f;
            float h = 28f;
            return new Rect(dock.x + (dock.width - w) * 0.5f, dock.y - 34f, w, h);
        }

        private void DrawUpgradeIncentiveButton(Rect dock)
        {
            if (_drawerOpen || _paused || _isDead || _showVictoryOverlay || IsPlayerClimbingOrDropping()) return;
            if (!HasAffordableBloodUpgrade()) return;
            // Evite de chevaucher la pilule d'offrande/boss quand on est sur l'Autel sans meute
            if (IsPlayerAtAltar() && GetTotalGirls() == 0 && IsMoonTabUnlocked() && !_state.eternalNightAchieved) return;

            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            bool urgentBlood = wolfThresh > 0.0 && _state.blood >= wolfThresh * 0.75;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (urgentBlood ? 8.5f : 4.5f));

            Rect r = GetUpgradeIncentiveRect(dock);
            r.y -= pulse * 2.5f;

            string keyHint = _usingGamepad ? "SELECT" : "TAB";
            string bloodTxt = GameCatalog.FormatNumber(_state.blood);
            string label = urgentBlood
                ? CrimsonLoc.Pick($"[{keyHint}] DEPENSE ! ({bloodTxt} Sang)", $"[{keyHint}] SPEND! ({bloodTxt} Blood)", $"[{keyHint}] GASTA! ({bloodTxt} Sangre)")
                : CrimsonLoc.Pick($"[{keyHint}] AMELIORER ({bloodTxt} Sang)", $"[{keyHint}] UPGRADE ({bloodTxt} Blood)", $"[{keyHint}] MEJORAR ({bloodTxt} Sangre)");

            Color prev = GUI.color;
            Color accent = urgentBlood
                ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), pulse)
                : Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, pulse * 0.35f);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.96f);
            if (GUI.Button(r, label, urgentBlood ? _btnRedStyle : _btnGoldStyle))
            {
                _activeMerchantPanel = 0;
                _activeTab = 0;
                _shopSubTab = 0;
                _drawerOpen = true;
                _grimoireFocusIdx = 0;
                _shopScroll.y = 0f;
            }
            GUI.color = prev;
        }

        private bool DrawGothicActionSlot(string id, Rect baseR, string iconKey, string keyHint, bool ready, float cdLeft, float cdMax, string topBadge, Color tint, float recoilT, float readyFlashT)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && ready;

            float hov = TrackHudHover(id, baseR, prevEn && ready);
            float recoilY = Mathf.Sin(Mathf.Clamp01(recoilT) * Mathf.PI) * 5f;
            Rect r = ApplyHoverTransform(baseR, hov, 3.5f, 2.5f);
            r.y += recoilY;

            bool clicked = GUI.Button(r, GUIContent.none, _btnDarkStyle);

            GUI.color = ready ? tint : new Color(0.45f, 0.38f, 0.45f, 0.85f);
            if (_hudSlotTex != null) GUI.DrawTexture(r, _hudSlotTex);
            float iconGrow = hov * 4f + Mathf.Sin(Mathf.Clamp01(readyFlashT) * Mathf.PI) * 3f;
            float iconS = 36f + iconGrow;
            GUI.DrawTexture(new Rect(r.x + (r.width - iconS) * 0.5f, r.y + 8f - iconGrow * 0.5f, iconS, iconS), PixelSpriteFactory.GetUiIcon(iconKey));
            GUI.color = Color.white;

            // Flash sanglant quand la competence redevient prete
            if (readyFlashT > 0.02f)
            {
                float fp = Mathf.Clamp01(readyFlashT);
                float pad = (1f - fp) * 7f;
                GUI.color = new Color(1f, 0.25f, 0.38f, fp * 0.55f);
                GUI.DrawTexture(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f), _whiteTex);
                GUI.color = Color.white;
            }

            // Hoover sanglant intense sur le slot survole
            DrawBloodyHoverOverlay(r, hov, true);

            // Voile sombre de recharge
            if (cdLeft > 0.01f && cdMax > 0.01f)
            {
                float ratio = Mathf.Clamp01(cdLeft / cdMax);
                float h = (r.height - 8f) * ratio;
                GUI.color = new Color(0.04f, 0.01f, 0.05f, 0.72f);
                GUI.DrawTexture(new Rect(r.x + 4f, r.yMax - 4f - h, r.width - 8f, h), _whiteTex);
                GUI.color = GameCatalog.Hex("#ff8095");
                GUI.Label(new Rect(r.x, r.y + 18f, r.width, 24f), cdLeft.ToString("0.0"), _centerBoldStyle);
                GUI.color = Color.white;
            }

            // Rappel de touche discret en bas du slot
            GUI.color = hov > 0.1f ? GameCatalog.Hex("#ff8095") : Color.white;
            GUI.Label(new Rect(r.x, r.yMax - 17f, r.width, 16f), keyHint, _keyStyle);
            GUI.color = Color.white;

            // Badge valeur de sacrifice au-dessus du slot si > 0 (flotte doucement)
            if (!string.IsNullOrEmpty(topBadge))
            {
                float floatY = Mathf.Sin(Time.unscaledTime * 5f) * 1.6f - hov * 3f;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(r.x - 16f, r.y - 19f + floatY, r.width + 32f, 17f), topBadge, _keyStyle);
                GUI.color = Color.white;
            }

            GUI.enabled = prevEn;
            return clicked;
        }
    }
}
