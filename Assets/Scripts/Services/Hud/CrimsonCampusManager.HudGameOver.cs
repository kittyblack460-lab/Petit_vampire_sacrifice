using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GUIStyle _gameOverReasonStyle;
        private GUIStyle _gameOverHintStyle;
        private GUIStyle _gameOverLogNoteStyle;

        private Rect GetGameOverTitleRect()
        {
            float titleW = Mathf.Min(540f, UiW - 40f);
            float titleH = Mathf.Clamp(UiH * 0.145f, 62f, 92f);
            float titleY = Mathf.Clamp(UiH * 0.065f, 26f, 56f);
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
            if (_gameOverLogNoteStyle == null)
            {
                _gameOverLogNoteStyle = new GUIStyle(_smallStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 10
                };
            }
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
            float panelW = Mathf.Min(540f, UiW - 32f);
            bool hasTelemetryNote = !string.IsNullOrEmpty(_telemetryLastStatusNote);
            float panelH = hasTelemetryNote ? 248f : 232f;
            float panelY = Mathf.Max(UiH * 0.54f, UiH - panelH - 22f) + slideY;
            panelH = Mathf.Min(panelH, UiH - panelY - 12f);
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
            GUI.Label(new Rect(r.x + 22f, r.y + 14f, r.width - 44f, 36f), _deathReason, _gameOverReasonStyle);

            // Bilan compact de la run
            Rect statsBox = new Rect(r.x + 22f, r.y + 54f, r.width - 44f, 66f);
            GUI.color = new Color(0.08f, 0.02f, 0.04f, 0.78f * pe);
            if (_whiteTex != null)
                GUI.DrawTexture(statsBox, _whiteTex);
            GUI.color = new Color(0.68f, 0.08f, 0.18f, 0.45f * pe);
            if (_whiteTex != null)
            {
                GUI.DrawTexture(new Rect(statsBox.x, statsBox.y, statsBox.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(statsBox.x, statsBox.yMax - 1f, statsBox.width, 1f), _whiteTex);
            }

            string line0 = CrimsonLoc.Pick6(
                $"Survie : {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Record : {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Survived: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Best: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Supervivencia: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Record: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Uberlebt: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Rekord: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Sopravvivenza: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Record: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Sobrevivencia: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Recorde: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}");
            string line1 = CrimsonLoc.Pick6(
                $"Sang : {GameCatalog.FormatNumber(_state.runBlood)}  |  Menace N.{_state.runMaxThreatTier}  |  Esquives : {_state.runPerfectDodges}",
                $"Blood: {GameCatalog.FormatNumber(_state.runBlood)}  |  Threat Lv.{_state.runMaxThreatTier}  |  Dodges: {_state.runPerfectDodges}",
                $"Sangre: {GameCatalog.FormatNumber(_state.runBlood)}  |  Amenaza Nv.{_state.runMaxThreatTier}  |  Esquives: {_state.runPerfectDodges}",
                $"Blut: {GameCatalog.FormatNumber(_state.runBlood)}  |  Gefahr St.{_state.runMaxThreatTier}  |  Ausgewichen: {_state.runPerfectDodges}",
                $"Sangue: {GameCatalog.FormatNumber(_state.runBlood)}  |  Minaccia Liv.{_state.runMaxThreatTier}  |  Schivate: {_state.runPerfectDodges}",
                $"Sangue: {GameCatalog.FormatNumber(_state.runBlood)}  |  Ameaca Nv.{_state.runMaxThreatTier}  |  Esquivas: {_state.runPerfectDodges}");

            GUI.color = new Color(0.95f, 0.82f, 0.48f, pe);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 6f, statsBox.width - 16f, 24f), line0, _centerBoldStyle);
            GUI.color = new Color(0.94f, 0.84f, 0.86f, pe);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 34f, statsBox.width - 16f, 24f), line1, _centerBoldStyle);

            // Rappel de perte totale & conseil d'Ascension volontaire
            bool retryDuel = _deathRetriesMorganaDuel;
            string lostLine = retryDuel ? GetMorganaRetryKeptLine() : BuildDeathLossLine();
            GUI.color = retryDuel ? new Color(0.99f, 0.88f, 0.42f, pe) : new Color(1f, 0.42f, 0.52f, pe);
            GUI.Label(new Rect(r.x + 20f, r.y + 124f, r.width - 40f, 22f), lostLine, _centerBoldStyle);

            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.92f * pe);
            string hintLine = retryDuel ? GetMorganaRetryHintLine() : CrimsonLoc.Pick(
                "Fais une Ascension volontaire avant de mourir pour tout garder !",
                "Trigger a voluntary Ascension before dying to keep your Roses & Relics!",
                "Haz una Ascension voluntaria antes de morir para conservarlo todo!");
            GUI.Label(new Rect(r.x + 20f, r.y + 146f, r.width - 40f, 22f), hintLine, _gameOverHintStyle);

            if (hasTelemetryNote)
            {
                GUI.color = new Color(0.68f, 0.62f, 0.72f, 0.82f * pe);
                GUI.Label(new Rect(r.x + 20f, r.yMax - 74f, r.width - 40f, 16f), _telemetryLastStatusNote, _gameOverLogNoteStyle);
            }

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

        private string BuildDeathLossLine()
        {
            if (_deathLostRoses > 0 && _deathLostRelics > 0)
            {
                return CrimsonLoc.Pick6(
                    $"TOUT PERDU : {_deathLostRoses} Rose(s)  |  {_deathLostRelics} niv. Relique(s)",
                    $"ALL LOST: {_deathLostRoses} Rose(s)  |  {_deathLostRelics} Relic Lv.",
                    $"TODO PERDIDO: {_deathLostRoses} Rosa(s)  |  {_deathLostRelics} Nv. Reliquia",
                    $"ALLES VERLOREN: {_deathLostRoses} Rose(n)  |  {_deathLostRelics} Reliktstufe(n)",
                    $"TUTTO PERSO: {_deathLostRoses} Rosa(e)  |  {_deathLostRelics} liv. Reliquie",
                    $"TUDO PERDIDO: {_deathLostRoses} Rosa(s)  |  {_deathLostRelics} nv. Reliquia(s)");
            }
            if (_deathLostRoses > 0)
            {
                return CrimsonLoc.Pick6(
                    $"TOUT PERDU : {_deathLostRoses} Rose(s) et toutes les ameliorations",
                    $"ALL LOST: {_deathLostRoses} Rose(s) and all upgrades",
                    $"TODO PERDIDO: {_deathLostRoses} Rosa(s) y todas las mejoras",
                    $"ALLES VERLOREN: {_deathLostRoses} Rose(n) und alle Upgrades",
                    $"TUTTO PERSO: {_deathLostRoses} Rosa(e) e tutti i potenziamenti",
                    $"TUDO PERDIDO: {_deathLostRoses} Rosa(s) e todas as melhorias");
            }
            if (_deathLostRelics > 0)
            {
                return CrimsonLoc.Pick6(
                    $"TOUT PERDU : {_deathLostRelics} niv. Relique(s) et ameliorations",
                    $"ALL LOST: {_deathLostRelics} Relic Lv. and all upgrades",
                    $"TODO PERDIDO: {_deathLostRelics} Nv. Reliquia y mejoras",
                    $"ALLES VERLOREN: {_deathLostRelics} Reliktstufe(n) und alle Upgrades",
                    $"TUTTO PERSO: {_deathLostRelics} liv. Reliquie e potenziamenti",
                    $"TUDO PERDIDO: {_deathLostRelics} nv. Reliquia(s) e melhorias");
            }
            return CrimsonLoc.Pick(
                "Toutes les ameliorations et Roses ont ete perdues",
                "All upgrades and Roses have been lost",
                "Todas las mejoras y Rosas se han perdido");
        }
    }
}
