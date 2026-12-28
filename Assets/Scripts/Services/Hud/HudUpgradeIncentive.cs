using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // INDICATEUR HAUTE VISIBILITE : AMELIORER SON VAMPIRE (BOUTIQUE / SANG)
        // =====================================================================
        private float _upgradeIncentiveAnimT;
        private bool _upgradeIncentiveStylesInit;
        private GUIStyle _upgradeIncentiveTitleStyle;
        private GUIStyle _upgradeIncentiveSubStyle;
        private GUIStyle _upgradeIncentiveKeyStyle;
        private GUIStyle _upgradeIncentiveCountStyle;

        private void ResetUpgradeIncentiveState()
        {
            _upgradeIncentiveAnimT = 0f;
        }

        private void UpdateUpgradeIncentiveAnimation(float udt)
        {
            float target = ShouldShowUpgradeIncentive() ? 1f : 0f;
            float speed = target > _upgradeIncentiveAnimT ? 6.5f : 9.0f;
            _upgradeIncentiveAnimT = Mathf.MoveTowards(_upgradeIncentiveAnimT, target, udt * speed);
        }

        private void EnsureUpgradeIncentiveStyles()
        {
            if (_upgradeIncentiveStylesInit || !_stylesInit) return;
            _upgradeIncentiveStylesInit = true;

            _upgradeIncentiveTitleStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _upgradeIncentiveSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _upgradeIncentiveKeyStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _upgradeIncentiveCountStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
        }

        private bool HasAffordableBloodUpgrade()
        {
            if (_state == null) return false;
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost) return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost) return true;
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, rep.RequiredRank) && GetRepLevel(rep.Id) < rep.MaxLevel && _state.blood >= GetRepCost(rep))
                    return true;
            }
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, u.RequiredRank) && !_state.upgrades.Contains(u.Id) && _state.blood >= u.Cost)
                    return true;
            }
            for (int i = 0; i < GameCatalog.PowerEvolutions.Length; i++)
            {
                PowerEvolutionDef evo = GameCatalog.PowerEvolutions[i];
                if (!IsPowerEvolutionOwned(evo.Id)
                    && CrimsonBalance.IsRankUnlocked(_state, evo.RequiredRank)
                    && IsPowerEvolutionPrereqMet(evo)
                    && _state.blood >= evo.Cost)
                    return true;
            }
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)
                    && CrimsonBalance.IsRankUnlocked(_state, sp.RequiredRank)
                    && _state.blood >= sp.Cost)
                    return true;
            }
            return false;
        }

        private bool HasPriorityUpgradeIncentive()
        {
            if (_state == null) return false;
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost) return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost) return true;
            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            if (!_state.eternalNightAchieved && wolfThresh > 0.0 && _state.blood >= wolfThresh * 0.75 && HasAffordableBloodUpgrade())
                return true;
            return false;
        }

        private bool ShouldShowUpgradeIncentive()
        {
            return _state != null
                && _state.tutorialCompleted
                && !_drawerOpen
                && !_paused
                && !_isDead
                && !_showVictoryOverlay
                && !_showConfirmModal
                && !IsPlayerClimbingOrDropping()
                && !IsMorganaDuelActive()
                && HasPriorityUpgradeIncentive();
        }

        private bool IsAltarBottomPillVisible()
        {
            return false;
        }

        private Rect GetUpgradeIncentiveRect(Rect dock)
        {
            float w = Mathf.Min(318f, UiW - 28f);
            float h = 48f;
            float lift = 10f;

            if (_state != null && _state.moonTimeLeft > 0f)
                lift = Mathf.Max(lift, 24f);
            if (IsAltarBottomPillVisible())
                lift = Mathf.Max(lift, 34f);

            float y = dock.y - h - lift;

            // Evite tout chevauchement avec le bandeau tutoriel s'il est affiche
            Rect tutoR = GetTutorialOverlayRect();
            if (tutoR.height > 1f)
                y = Mathf.Min(y, tutoR.y - h - 8f);

            y = Mathf.Max(14f, y);
            return new Rect(dock.x + (dock.width - w) * 0.5f, y, w, h);
        }

        private void DrawUpgradeIncentiveButton(Rect dock)
        {
            if (_state == null) return;
            if (!ShouldShowUpgradeIncentive() && _upgradeIncentiveAnimT <= 0.01f) return;
            if (_drawerOpen || _paused || _isDead || _showVictoryOverlay || _showConfirmModal || IsPlayerClimbingOrDropping() || IsMorganaDuelActive()) return;

            EnsureUpgradeIncentiveStyles();

            float t = Time.unscaledTime;
            float alpha = Mathf.Clamp01(_upgradeIncentiveAnimT);
            float ease = EaseOutCubic(alpha);

            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            bool urgentBlood = wolfThresh > 0.0 && _state.blood >= wolfThresh * 0.75;
            int readyCount = Mathf.Max(1, CountAffordableShopTotal());

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (urgentBlood ? 8.2f : 5.2f));
            float bobY = Mathf.Sin(t * (urgentBlood ? 6.4f : 3.8f)) * 2.8f;
            float slideY = (1f - ease) * 16f;

            Rect baseR = GetUpgradeIncentiveRect(dock);
            float hov = TrackHudHover("hud_upgrade_incentive", baseR, GUI.enabled);
            Rect r = ApplyHoverTransform(baseR, hov, 3f, 2f);
            r.y += bobY + slideY;

            Color prev = GUI.color;

            Color goldCol = GameCatalog.Hex("#f2cc72");
            Color brightGold = GameCatalog.Hex("#fde047");
            Color crimsonCol = GameCatalog.Hex("#ff2a55");
            Color primaryAccent = urgentBlood
                ? Color.Lerp(crimsonCol, brightGold, pulse * 0.72f)
                : Color.Lerp(goldCol, brightGold, pulse);

            // 1. Onde de balise expansive periodique (attire immediatement la vision peripherique)
            float wavePeriod = urgentBlood ? 1.15f : 1.55f;
            float wave = Mathf.Repeat(t / wavePeriod, 1.35f);
            if (wave < 1f)
            {
                float expand = wave * 13f;
                float waveA = (1f - wave) * (1f - wave) * (urgentBlood ? 0.82f : 0.68f) * alpha;
                Rect wr = new Rect(r.x - expand, r.y - expand * 0.75f, r.width + expand * 2f, r.height + expand * 1.5f);
                GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, waveA);
                GUI.DrawTexture(new Rect(wr.x, wr.y, wr.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(wr.x, wr.yMax - 2f, wr.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(wr.x, wr.y, 2f, wr.height), _whiteTex);
                GUI.DrawTexture(new Rect(wr.xMax - 2f, wr.y, 2f, wr.height), _whiteTex);
            }

            // 2. Double halo lumineux pulsant autour du bandeau
            float outerPad = 5.5f + pulse * 3.0f;
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, (0.16f + 0.14f * pulse + hov * 0.12f) * alpha);
            GUI.DrawTexture(new Rect(r.x - outerPad, r.y - outerPad, r.width + outerPad * 2f, r.height + outerPad * 2f), _whiteTex);

            float innerPad = 2.5f + pulse * 1.4f;
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, (0.24f + 0.18f * pulse) * alpha);
            GUI.DrawTexture(new Rect(r.x - innerPad, r.y - innerPad, r.width + innerPad * 2f, r.height + innerPad * 2f), _whiteTex);

            // 3. Corps de carte gothique sombre a fort contraste
            GUI.color = new Color(1f, 1f, 1f, 0.98f * alpha);
            GUI.Box(r, GUIContent.none, _cardBuyStyle);

            Color fillTint = urgentBlood
                ? new Color(0.26f, 0.02f, 0.07f, (0.48f + 0.14f * pulse) * alpha)
                : new Color(0.14f, 0.04f, 0.10f, 0.42f * alpha);
            GUI.color = fillTint;
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), _whiteTex);

            // 4. Reflet dore glissant sur la carte
            float shimT = Mathf.Repeat(t * 0.62f, 1.75f);
            if (shimT < 1f)
            {
                float sx = r.x + 4f + shimT * Mathf.Max(0f, r.width - 44f);
                GUI.color = new Color(1f, 0.94f, 0.68f, 0.22f * Mathf.Sin(shimT * Mathf.PI) * alpha);
                GUI.DrawTexture(new Rect(sx, r.y + 2f, 36f, r.height - 4f), _whiteTex);
            }

            // 5. Cadre lumineux 2px + barre d'accent gauche 4px + rivets dores aux coins
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, (0.88f + 0.12f * pulse) * alpha);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), _whiteTex);

            GUI.color = new Color(1f, 0.97f, 0.80f, (0.70f + 0.30f * pulse) * alpha);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y + 3f, 3f, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 6f, r.y + 3f, 3f, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x + 3f, r.yMax - 6f, 3f, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 6f, r.yMax - 6f, 3f, 3f), _whiteTex);

            if (hov > 0.01f)
                DrawBloodyHoverOverlay(r, hov * 0.70f, false);

            // 6. Icone Grimoire/Sang pulsante + chevrons montants animes (zero emoji)
            float iconBoxX = r.x + 11f;
            float iconBoxY = r.y + (r.height - 30f) * 0.5f;
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, (0.24f + 0.18f * pulse) * alpha);
            GUI.DrawTexture(new Rect(iconBoxX - 3f, iconBoxY - 3f, 36f, 36f), _whiteTex);

            if (urgentBlood)
            {
                HudBloodDropPainter.DrawAnimatedBlood(new Rect(iconBoxX, iconBoxY, 30f, 30f), _whiteTex, alpha, _bloodPopT, true, true, 0.25f);
            }
            else
            {
                Texture2D iconTex = PixelSpriteFactory.GetUiIcon("grimoire");
                if (iconTex != null)
                {
                    float iconPop = Mathf.Sin(t * 5.8f) * 1.4f;
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(iconBoxX, iconBoxY - iconPop * 0.5f, 30f, 30f), iconTex);
                }
            }

            // Chevrons pixel-art animes vers le haut ("LEVEL UP / UPGRADE")
            DrawAnimatedUpgradeChevrons(iconBoxX + 34f, r.y + 10f, primaryAccent, alpha, t);

            // 7. Bloc droit : compteur d'ameliorations + badge touche [TAB / VIEW]
            float rightBlockW = 68f;
            float rightX = r.xMax - rightBlockW - 8f;

            // Pastille compteur "+N" en haut a droite
            Rect countR = new Rect(rightX, r.y + 5f, rightBlockW, 18f);
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, (0.88f + 0.12f * pulse) * alpha);
            GUI.DrawTexture(countR, _whiteTex);
            Color countTextCol = new Color(0.08f, 0.02f, 0.07f, alpha);
            GUI.color = countTextCol;
            string countTxt = readyCount > 9 ? "+9" : "+" + readyCount;
            GUI.Label(countR, countTxt + " " + CrimsonLoc.Pick("PRET", "NEW", "NV"), _upgradeIncentiveCountStyle);

            // Pastille touche clavier / manette en bas a droite
            string keyHint = _usingGamepad ? CrimsonGamepadLabels.SelectShort() : "TAB";
            Rect keyR = new Rect(rightX, r.y + 25f, rightBlockW, 17f);
            GUI.color = new Color(0.08f, 0.03f, 0.10f, 0.94f * alpha);
            GUI.DrawTexture(keyR, _whiteTex);
            GUI.color = new Color(primaryAccent.r, primaryAccent.g, primaryAccent.b, 0.85f * alpha);
            GUI.DrawTexture(new Rect(keyR.x, keyR.y, keyR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(keyR.x, keyR.yMax - 1f, keyR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(keyR.x, keyR.y, 1f, keyR.height), _whiteTex);
            GUI.DrawTexture(new Rect(keyR.xMax - 1f, keyR.y, 1f, keyR.height), _whiteTex);
            GUI.color = Color.Lerp(primaryAccent, Color.white, 0.45f) * new Color(1f, 1f, 1f, alpha);
            GUI.Label(keyR, "[" + keyHint + "]", _upgradeIncentiveKeyStyle);

            // 8. Texte 2 lignes haute lisibilite au centre
            float textX = iconBoxX + 49f;
            float textW = Mathf.Max(80f, rightX - textX - 6f);
            string bloodTxt = GameCatalog.FormatNumber(_state.blood);

            string title = urgentBlood
                ? CrimsonLoc.Pick("DEPENSE TON SANG !", "SPEND YOUR BLOOD!", "GASTA TU SANGRE!")
                : CrimsonLoc.Pick("AMELIORER VAMPIRE !", "UPGRADE VAMPIRE!", "MEJORA VAMPIRO!");

            string sub;
            if (urgentBlood)
            {
                sub = CrimsonLoc.Pick6(
                    $"{bloodTxt} Sang  |  Loup proche !",
                    $"{bloodTxt} Blood  |  Wolf near!",
                    $"{bloodTxt} Sangre  |  Lobo cerca!",
                    $"{bloodTxt} Blut  |  Wolf nah!",
                    $"{bloodTxt} Sangue  |  Lupo vicino!",
                    $"{bloodTxt} Sangue  |  Lobo perto!");
            }
            else
            {
                string countLabel = readyCount == 1
                    ? CrimsonLoc.Pick("1 dispo", "1 ready", "1 lista")
                    : CrimsonLoc.Pick6($"{readyCount} dispos", $"{readyCount} ready", $"{readyCount} listas", $"{readyCount} bereit", $"{readyCount} pronti", $"{readyCount} prontas");
                sub = CrimsonLoc.Pick6(
                    $"{countLabel}  |  {bloodTxt} Sang",
                    $"{countLabel}  |  {bloodTxt} Blood",
                    $"{countLabel}  |  {bloodTxt} Sangre",
                    $"{countLabel}  |  {bloodTxt} Blut",
                    $"{countLabel}  |  {bloodTxt} Sangue",
                    $"{countLabel}  |  {bloodTxt} Sangue");
            }

            Color titleCol = Color.Lerp(primaryAccent, Color.white, 0.25f + hov * 0.25f);
            titleCol.a = alpha;
            DrawShadowedLabel(
                new Rect(textX, r.y + 6f, textW, 19f),
                title,
                _upgradeIncentiveTitleStyle,
                titleCol,
                0.92f * alpha);

            Color subCol = urgentBlood ? GameCatalog.Hex("#ffd1d9") : GameCatalog.Hex("#f7e8ec");
            subCol.a = 0.96f * alpha;
            DrawShadowedLabel(
                new Rect(textX, r.y + 25f, textW, 17f),
                sub,
                _upgradeIncentiveSubStyle,
                subCol,
                0.86f * alpha);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                SpawnHudBloodBurst(r, 10);
                _audio?.Play("click");
                int targetSub = (HasAffordableRepeatable() || HasAffordableSuperTab()) ? 0 : (HasAffordableSexy() ? 1 : 0);
                OpenGrimoireTab(GrimoireTabShop, targetSub);
            }

            GUI.color = prev;
        }

        private void DrawAnimatedUpgradeChevrons(float cx, float topY, Color accent, float alpha, float t)
        {
            if (_whiteTex == null) return;
            Color prev = GUI.color;
            // Deux chevrons pixel-art qui montent en boucle pour signaler un upgrade disponible
            for (int c = 0; c < 2; c++)
            {
                float phase = Mathf.Repeat(t * 1.9f + c * 0.5f, 1f);
                float y = topY + (1f - phase) * 18f;
                float fade = Mathf.Sin(phase * Mathf.PI) * alpha;
                GUI.color = Color.Lerp(accent, Color.white, 0.35f) * new Color(1f, 1f, 1f, fade);

                // Pointe du chevron (largeur 10px, hauteur 5px)
                GUI.DrawTexture(new Rect(cx + 4f, y, 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx + 2f, y + 2f, 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx + 6f, y + 2f, 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx, y + 4f, 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx + 8f, y + 4f, 2f, 2f), _whiteTex);
            }
            GUI.color = prev;
        }
    }
}
