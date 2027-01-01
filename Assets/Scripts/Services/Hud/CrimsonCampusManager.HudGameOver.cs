using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GUIStyle _gameOverReasonStyle;
        private GUIStyle _gameOverHintStyle;
        private GUIStyle _touchDeathText;
        private static readonly char[] DeathSentenceEnds = { '!', '.', '?', '\n' };

        private Rect GetGameOverTitleRect()
        {
            float titleW = Mathf.Min(_touchMode ? 420f : 540f, UiW - 40f);
            float titleH = Mathf.Clamp(UiH * 0.145f, 62f, _touchMode ? 72f : 92f);
            float titleY = Mathf.Clamp(UiH * (_touchMode ? 0.04f : 0.065f), 26f, 56f);
            return new Rect((UiW - titleW) * 0.5f, titleY, titleW, titleH);
        }

        private void SpawnGameOverTitleBloodBurst()
        {
            Rect titleR = GetGameOverTitleRect();
            SpawnHudBloodBurst(titleR, 26);
        }

        private void EnsureGameOverStyles()
        {
            if (_gameOverReasonStyle == null)
            {
                _gameOverReasonStyle = new GUIStyle(_boldStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    wordWrap = true
                };
                _gameOverReasonStyle.normal.textColor = GameCatalog.Hex("#f3dfe3");
            }
            if (_gameOverHintStyle == null)
            {
                _gameOverHintStyle = new GUIStyle(_smallStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    wordWrap = true
                };
            }
        }

        // Les messages de mort localisés donnent la cause puis un conseil.
        private string ShortDeathReason()
        {
            if (string.IsNullOrEmpty(_deathReason)) return "";
            int end = _deathReason.IndexOfAny(DeathSentenceEnds);
            return end < 0 ? _deathReason : _deathReason.Substring(0, end + 1).TrimEnd();
        }

        private void DrawDeathOverlay()
        {
            EnsureGameOverStyles();

            float darkAlpha = GetDeathDarkBackdropAlpha();
            float titleT = GetDeathTitleRevealT();
            float panelT = GetDeathPanelRevealT();
            float sinceTitle = Mathf.Max(0f, _deathElapsed - DeathTitleStart);

            // 1. Fond sombre dramatique + vignette sanglante + rideau de sang degoulinant en haut
            HudGameOverBloodPainter.DrawDarkBackdropAndCurtain(
                UiW, UiH, darkAlpha, titleT, _bloodVignetteTex, _whiteTex);

            // 2. Titre "GAME OVER" geant ensanglante avec eclaboussures et coulees animees
            if (titleT > 0.005f)
            {
                Rect titleR = GetGameOverTitleRect();
                HudGameOverBloodPainter.DrawBloodyGameOverTitle(
                    titleR, titleT, sinceTitle, _gothicDisplayFont, _whiteTex);
            }

            // 3. Panneau recapitulatif sombre compact en partie basse (laisse le vampire tombe visible au centre !)
            if (panelT <= 0.005f)
            {
                GUI.color = Color.white;
                return;
            }

            float pe = EaseOutCubic(panelT);
            float slideY = (1f - pe) * 26f;
            bool retryDuel = _deathRetriesMorganaDuel;
            string time = FormatSurvivalTime(_state.runSurvivalTimeSec, false);
            string best = FormatSurvivalTime(_state.bestSurvivalTimeSec, false);
            string survival = CrimsonLoc.Pick6(
                $"Survie {time}   |   Record {best}", $"Survived {time}   |   Best {best}",
                $"Supervivencia {time}   |   Récord {best}", $"Überlebt {time}   |   Rekord {best}",
                $"Sopravvivenza {time}   |   Record {best}", $"Sobrevivência {time}   |   Recorde {best}");
            string reason = ShortDeathReason();
            string lostLine = retryDuel ? GetMorganaRetryKeptLine() : BuildDeathLossLine();

            if (_touchMode)
            {
                DrawTouchDeathReport(pe, slideY, reason, survival, lostLine);
                return;
            }

            string line1 = CrimsonLoc.Pick6(
                $"Sang : {GameCatalog.FormatNumber(_state.runBlood)}  |  Menace N.{_state.runMaxThreatTier}  |  Esquives : {_state.runPerfectDodges}",
                $"Blood: {GameCatalog.FormatNumber(_state.runBlood)}  |  Threat Lv.{_state.runMaxThreatTier}  |  Dodges: {_state.runPerfectDodges}",
                $"Sangre: {GameCatalog.FormatNumber(_state.runBlood)}  |  Amenaza Nv.{_state.runMaxThreatTier}  |  Esquives: {_state.runPerfectDodges}",
                $"Blut: {GameCatalog.FormatNumber(_state.runBlood)}  |  Gefahr St.{_state.runMaxThreatTier}  |  Ausgewichen: {_state.runPerfectDodges}",
                $"Sangue: {GameCatalog.FormatNumber(_state.runBlood)}  |  Minaccia Liv.{_state.runMaxThreatTier}  |  Schivate: {_state.runPerfectDodges}",
                $"Sangue: {GameCatalog.FormatNumber(_state.runBlood)}  |  Ameaca Nv.{_state.runMaxThreatTier}  |  Esquivas: {_state.runPerfectDodges}");

            string hintLine = retryDuel ? GetMorganaRetryHintLine() : CrimsonLoc.Pick6(
                "L’Ascension préserve tes Roses et tes reliques.", "Ascension keeps your Roses and relics safe.",
                "Al ascender conservas tus Rosas y reliquias.", "Beim Aufstieg behältst du Rosen und Relikte.",
                "Con l’Ascensione conservi Rose e reliquie.", "Ao ascender, você mantém Rosas e relíquias.");

            float panelW = Mathf.Min(540f, UiW - 32f);
            const float panelH = 190f;
            float panelY = UiH - panelH - 22f + slideY;
            Rect r = new Rect((UiW - panelW) * 0.5f, panelY, panelW, panelH);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, pe);
            DrawSarcophagusPanel(
                r,
                showTopCrest: false,
                showCornerSkulls: true,
                showBotGem: true,
                showCross: false,
                velvetDarkenAlpha: 0.62f);

            // Filet cramoisi sanglant en haut de la carte sombre
            if (_whiteTex != null)
            {
                GUI.color = new Color(0.86f, 0.08f, 0.20f, 0.78f * pe);
                GUI.DrawTexture(new Rect(r.x + 26f, r.y + 8f, r.width - 52f, 2f), _whiteTex);
            }

            // Cause de la mort
            GUI.color = new Color(1f, 1f, 1f, pe);
            GUI.Label(new Rect(r.x + 22f, r.y + 10f, r.width - 44f, 29f), reason, _gameOverReasonStyle);

            // Bilan compact de la run
            Rect statsBox = new Rect(r.x + 22f, r.y + 40f, r.width - 44f, 48f);
            GUI.color = new Color(0.08f, 0.02f, 0.04f, 0.78f * pe);
            if (_whiteTex != null)
                GUI.DrawTexture(statsBox, _whiteTex);
            GUI.color = new Color(0.68f, 0.08f, 0.18f, 0.45f * pe);
            if (_whiteTex != null)
            {
                GUI.DrawTexture(new Rect(statsBox.x, statsBox.y, statsBox.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(statsBox.x, statsBox.yMax - 1f, statsBox.width, 1f), _whiteTex);
            }

            GUI.color = new Color(0.95f, 0.82f, 0.48f, pe);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 2f, statsBox.width - 16f, 22f), survival, _centerBoldStyle);
            GUI.color = new Color(0.94f, 0.84f, 0.86f, pe);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 24f, statsBox.width - 16f, 22f), line1, _centerBoldStyle);

            // Rappel de perte totale & conseil d'Ascension volontaire
            GUI.color = retryDuel ? new Color(0.99f, 0.88f, 0.42f, pe) : new Color(1f, 0.42f, 0.52f, pe);
            GUI.Label(new Rect(r.x + 20f, r.y + 90f, r.width - 40f, 21f), lostLine, _centerBoldStyle);

            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.92f * pe);
            GUI.Label(new Rect(r.x + 20f, r.y + 111f, r.width - 40f, 19f), hintLine, _gameOverHintStyle);

            // Boutons principaux : Nouvelle Run + Quitter
            GUI.color = new Color(1f, 1f, 1f, pe);
            bool prevBtnEnabled = GUI.enabled;
            if (_showConfirmModal) GUI.enabled = false;
            float btnAreaW = Mathf.Min(420f, r.width - 44f);
            float btnGap = 10f;
            float quitW = Mathf.Min(138f, btnAreaW * 0.34f);
            float restartW = btnAreaW - quitW - btnGap;
            float btnStartX = r.x + (r.width - btnAreaW) * 0.5f;
            Rect btnR = new Rect(btnStartX, r.yMax - 54f, restartW, 40f);
            Rect quitR = new Rect(btnR.xMax + btnGap, r.yMax - 54f, quitW, 40f);
            bool canRestart = _deathInputGraceTimer <= 0f;
            string restartLbl = _usingGamepad
                ? $"[{CrimsonGamepadLabels.Confirm()}] " + (retryDuel ? GetMorganaRetryButtonLabel() : CrimsonLoc.Pick("NOUVELLE RUN", "NEW RUN", "NUEVA PARTIDA"))
                : (retryDuel ? GetMorganaRetryButtonLabel() + " [R]" : T("NOUVELLE RUN [R]"));
            if (DrawBloodyButton("death_restart", btnR, restartLbl, _btnRedStyle, canRestart))
                RestartAfterDeath(false);
            if (_usingGamepad && canRestart)
                DrawPauseFocusFrame(btnR, true);

            string quitLbl = _usingGamepad
                ? $"[{CrimsonGamepadLabels.CancelShort()}] " + T("QUITTER")
                : T("QUITTER") + " [ESC]";
            if (DrawBloodyButton("death_quit", quitR, quitLbl, _btnDarkStyle, canRestart))
                TriggerQuitConfirm();
            GUI.enabled = prevBtnEnabled;

            GUI.color = prev;
        }

        private void DrawTouchDeathReport(float alpha, float slide, string reason, string survival, string loss)
        {
            if (_touchDeathText == null)
                _touchDeathText = new GUIStyle(_centerBoldStyle)
                {
                    padding = new RectOffset(), wordWrap = false, clipping = TextClipping.Clip
                };
            Color prev = GUI.color;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !_showConfirmModal;
            GUI.color = Color.white;

            // Aucun panneau au-dessus de la chute. Le bouton conserve sa position et sa taille.
            Rect restart = new Rect(UiW * 0.5f - 315f, UiH - 112f + slide, 630f, 72f);
            float width = Mathf.Min(UiW - 44f, 930f);
            float bottom = restart.y - 10f;
            void Line(string text, int size, Color tint)
            {
                if (string.IsNullOrEmpty(text)) return;
                _touchDeathText.fontSize = size;
                float needed = _touchDeathText.CalcSize(new GUIContent(text)).x;
                if (needed > width)
                    _touchDeathText.fontSize = Mathf.FloorToInt(size * width / needed);
                float height = size + 8f;
                bottom -= height;
                tint.a = alpha;
                DrawShadowedLabel(new Rect((UiW - width) * 0.5f, bottom, width, height),
                    text, _touchDeathText, tint, alpha);
            }

            Color gold = new Color(1f, 0.87f, 0.53f);
            if (_deathRetriesMorganaDuel || _deathLostRoses > 0 || _deathLostRelics > 0)
                Line(loss, 21, _deathRetriesMorganaDuel ? gold : new Color(1f, 0.52f, 0.61f));
            Line(survival, 23, gold);
            Line(reason, 26, Color.white);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            string label = _deathRetriesMorganaDuel ? GetMorganaRetryButtonLabel() :
                CrimsonLoc.Pick6("NOUVELLE RUN", "NEW RUN", "NUEVA PARTIDA", "NEUE RUNDE", "NUOVA PARTITA", "NOVA PARTIDA");
            if (DrawBloodyButton("death_restart", restart, label, TouchPauseButtonStyle(_btnRedStyle), _deathInputGraceTimer <= 0f))
                RestartAfterDeath(false);
            GUI.enabled = enabled;
            GUI.color = prev;
        }

        private string BuildDeathLossLine()
        {
            string upgrades = CrimsonLoc.Pick6("Améliorations perdues", "Upgrades lost", "Mejoras perdidas",
                "Upgrades verloren", "Potenziamenti persi", "Melhorias perdidas");
            if (_deathLostRoses == 0 && _deathLostRelics == 0) return upgrades;

            string roses = CrimsonLoc.Pick6("Roses", "Roses", "Rosas", "Rosen", "Rose", "Rosas");
            string relics = CrimsonLoc.Pick6("Niveaux de relique", "Relic levels", "Niveles de reliquia",
                "Reliktstufen", "Livelli reliquia", "Níveis de relíquia");
            if (_deathLostRoses > 0) upgrades += $"   |   {roses} -{_deathLostRoses}";
            if (_deathLostRelics > 0) upgrades += $"   |   {relics} -{_deathLostRelics}";
            return upgrades;
        }
    }
}
