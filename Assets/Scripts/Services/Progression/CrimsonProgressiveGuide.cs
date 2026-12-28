using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // DEBLOCAGE PROGRESSIF DES SECTIONS & MARCHANDES
        // =====================================================================
        private bool _prevVesperaAwake;
        private bool _prevMissionsUnlocked;
        private bool _prevMoonUnlocked;
        private bool _prevSeleneAwake;
        private bool _prevFirstSelfSacrificeReady;
        private bool _progressiveUnlocksInit;

        private bool IsVesperaAwake()
        {
            return _state != null && (
                _state.lifetimeSacrificed >= 1
                || _state.blood >= 60.0
                || _state.runBlood >= 60.0
                || _state.tutorialStep >= (int)TutorialStep.UnlockDash
                || _state.tutorialCompleted
                || _state.totalRuns > 0
                || _state.semesters > 0);
        }

        private bool IsMissionsTabUnlocked()
        {
            return _state != null && (
                IsDashUnlocked()
                || IsCharmPulseUnlocked()
                || (_state.upgrades != null && _state.upgrades.Count > 0)
                || _state.repGlamour > 0
                || _state.completedStoryMissions > 0
                || _state.tutorialStep >= (int)TutorialStep.UpgradeLook
                || _state.tutorialCompleted
                || _state.totalRuns > 0
                || _state.semesters > 0);
        }

        private bool IsMoonTabUnlocked()
        {
            return false;
        }

        private bool IsSeleneAwake()
        {
            return _state != null && (
                _state.roses > 0
                || _state.lifetimeRoses > 0
                || _state.semesters > 0
                || _state.totalRuns > 0
                || CrimsonBalance.CalcRunPrestigePoints(_state, true, false) >= 1
                || IsTutorialAscensionStepOrBeyond());
        }

        private void InitProgressiveUnlocks()
        {
            _prevVesperaAwake = IsVesperaAwake();
            _prevMissionsUnlocked = IsMissionsTabUnlocked();
            _prevMoonUnlocked = IsMoonTabUnlocked();
            _prevSeleneAwake = IsSeleneAwake();
            _prevFirstSelfSacrificeReady = IsFirstSelfSacrificeReady();
            _progressiveUnlocksInit = true;
        }

        private void UpdateProgressiveUnlocks()
        {
            if (_state == null) return;
            if (!_progressiveUnlocksInit)
            {
                InitProgressiveUnlocks();
                return;
            }

            bool silent = IsTutorialActive();

            bool vesperaAwake = IsVesperaAwake();
            if (vesperaAwake && !_prevVesperaAwake)
            {
                _prevVesperaAwake = true;
                if (!silent)
                {
                    _audio?.Play("woo");
                    ShowToast(CrimsonLoc.Pick(
                        "Boutique prete ! Ouvre le Grimoire [B / SEL] pour debloquer Pouvoirs et Look avec ton Sang.",
                        "Shop ready! Open the Grimoire [B / SEL] to unlock Powers and Looks with your Blood.",
                        "Tienda lista! Abre el Grimorio [B / SEL] para desbloquear Poderes y Estilo con tu Sangre."));
                }
            }

            bool missionsUnlocked = IsMissionsTabUnlocked();
            if (missionsUnlocked && !_prevMissionsUnlocked)
            {
                _prevMissionsUnlocked = true;
                if (!silent)
                {
                    _audio?.Play("mission_complete");
                    ShowToast(CrimsonLoc.Pick(
                        "Objectifs actifs ! Accomplis des defis en jouant pour gagner du Sang bonus et des Roses.",
                        "Objectives active! Complete challenges as you play to earn bonus Blood and Roses.",
                        "Objetivos activos! Completa desafios al jugar para ganar Sangre extra y Rosas."));
                }
            }

            bool moonUnlocked = IsMoonTabUnlocked();
            if (moonUnlocked && !_prevMoonUnlocked)
            {
                _prevMoonUnlocked = true;
                if (!silent)
                {
                    _audio?.Play("mission_complete");
                    ShowToast(CrimsonLoc.Pick(
                        "Onglet LUNE debloque ! Parle a Morgana ou ouvre le Grimoire [B / SEL] pour charger la Lune.",
                        "MOON tab unlocked! Talk to Morgana or open the Grimoire [B / SEL] to charge the Moon.",
                        "Pestana LUNA desbloqueada! Habla con Morgana o abre el Grimorio [B / SEL] para cargar la Luna."));
                }
            }

            bool seleneAwake = IsSeleneAwake();
            bool firstSelfSacReady = IsFirstSelfSacrificeReady();
            if (firstSelfSacReady && !_prevFirstSelfSacrificeReady)
            {
                _prevFirstSelfSacrificeReady = true;
                _prevSeleneAwake = seleneAwake;
                if (!silent)
                    TriggerFirstAscensionReadyCue();
            }
            else if (seleneAwake && !_prevSeleneAwake)
            {
                _prevSeleneAwake = true;
                if (!silent)
                {
                    _audio?.Play("mission_complete");
                    ShowToast(CrimsonLoc.Pick(
                        "Onglet debloque : ETERNEL dans le Grimoire [B / SEL] ! Convertis ton Sang en Roses Eternelles.",
                        "Tab unlocked: ETERNAL in Grimoire [B / SEL]! Convert Blood into permanent Eternal Roses.",
                        "Pestana desbloqueada: ETERNO en el Grimorio [B / SEL]! Convierte Sangre en Rosas Eternas."));
                }
            }
            else if (!firstSelfSacReady)
            {
                _prevFirstSelfSacrificeReady = false;
            }
        }

        private string GetLockedTabReason(int grimoireTabIndex, out float progress01)
        {
            if (grimoireTabIndex == GrimoireTabEternal)
            {
                if (IsSeleneAwake())
                {
                    progress01 = 1f;
                    return "";
                }

                double runBlood = _state != null ? _state.runBlood : 0.0;
                double nextTarget = _state != null ? CrimsonBalance.CalcNextRoseBloodTarget(_state) : 1000.0;
                progress01 = nextTarget > 0.0 ? Mathf.Clamp01((float)(runBlood / nextTarget)) : 0f;
                string cur = GameCatalog.FormatNumber(runBlood);
                string tgt = GameCatalog.FormatNumber(nextTarget);
                return CrimsonLoc.Pick6(
                    "Accumule " + tgt + " Sang sur une run (" + cur + " / " + tgt + ") pour debloquer l'Ascension et ta 1ere Rose Eternelle.",
                    "Gather " + tgt + " Blood in a run (" + cur + " / " + tgt + ") to unlock Ascension and your 1st Eternal Rose.",
                    "Acumula " + tgt + " Sangre en una partida (" + cur + " / " + tgt + ") para desbloquear la Ascension y tu 1a Rosa Eterna.",
                    "Sammle " + tgt + " Blut in einem Lauf (" + cur + " / " + tgt + ") fur den Aufstieg und deine 1. Ewige Rose.",
                    "Accumula " + tgt + " Sangue in una partita (" + cur + " / " + tgt + ") per sbloccare l'Ascensione e la tua prima Rosa Eterna.",
                    "Junte " + tgt + " Sangue em uma partida (" + cur + " / " + tgt + ") para desbloquear a Ascensao e sua 1a Rosa Eterna.");
            }

            progress01 = 1f;
            return "";
        }
    }
}
