using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // APPARITIONS PHYSIQUES DE MORGANA (OUVERTURE + APRES ASCENSION 50% / 80%)
        // - 1 apparition d'ouverture tres courte (4.0s) la toute premiere fois sur le campus,
        //   juste avant le debut du tutoriel
        // - 2 apparitions post-Ascension dans toute la progression : 50% et 80%
        // - Ne coupe jamais la partie en cours : les visites 50%/80% attendent l'Ascension suivante
        // - Texte tres court en 6 langues, aucune invocation d'ennemis, pause des spawns pendant la visite
        // =====================================================================
        private const float MorganaVisitArriveSec = 0.40f;
        private const float MorganaVisitHoldEndSec = 3.50f;
        private const float MorganaVisitTotalSec = 4.00f;
        private const float MorganaVisitPostAscensionDelaySec = 0.25f;
        private const float MorganaOpeningVisitDelaySec = 0.08f;

        private static readonly float[] MorganaVisitThresholds = { 0.50f, 0.80f };

        private bool _morganaPostAscensionVisitArmed;
        private float _morganaPostAscensionDelay;
        private float _morganaOpeningVisitDelay = MorganaOpeningVisitDelaySec;

        private bool IsMorganaCampusVisitActive()
        {
            return _morganaMode == MorganaMode.CampusTaunt;
        }

        private bool IsMorganaOpeningVisitPending()
        {
            return _state != null
                && !_state.morganaIntroVisitSeen
                && !_isDead
                && !_state.eternalNightAchieved
                && !IsNgPlusMapActive();
        }

        private bool IsMorganaOpeningVisitActive()
        {
            return _morganaMode == MorganaMode.CampusTaunt && _morganaActiveTauntStage == 0;
        }

        private bool IsMorganaOpeningVisitBlocking()
        {
            return IsMorganaOpeningVisitActive() || IsMorganaOpeningVisitPending();
        }

        private bool ShouldPauseEnemiesForMorganaVisit()
        {
            return _morganaMode == MorganaMode.CampusTaunt
                || _morganaPostAscensionVisitArmed
                || IsMorganaOpeningVisitPending();
        }

        private void ResetMorganaVisitRuntimeState()
        {
            _morganaPostAscensionVisitArmed = false;
            _morganaPostAscensionDelay = 0f;
            _morganaOpeningVisitDelay = MorganaOpeningVisitDelaySec;
        }

        private void TickPendingMorganaOpeningVisit(float uiDt)
        {
            if (!IsMorganaOpeningVisitPending()) return;

            if (IsVictorySequenceActive() || IsAscensionAnimActive() || _drawerOpen || _paused
                || _showConfirmModal || _showWardrobeModal || _showMapSelectorModal
                || _onLandingScreen || _onSplashScreen || _onStoryScreen || _bossActive || IsMorganaDuelActive())
            {
                _morganaOpeningVisitDelay = MorganaOpeningVisitDelaySec;
                return;
            }

            if (_morganaMode != MorganaMode.Inactive) return;

            _morganaOpeningVisitDelay -= uiDt;
            if (_morganaOpeningVisitDelay > 0f) return;

            _state.morganaIntroVisitSeen = true;
            _morganaOpeningVisitDelay = MorganaOpeningVisitDelaySec;
            StartMorganaCampusVisit(0);
            SaveGame(false);
        }

        private void ArmMorganaVisitIfPendingAfterAscension()
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsNgPlusMapActive())
            {
                _morganaPostAscensionVisitArmed = false;
                _morganaPostAscensionDelay = 0f;
                return;
            }

            if (_state.morganaPendingTauntStage > _state.morganaTauntStage)
            {
                _morganaPostAscensionVisitArmed = true;
                _morganaPostAscensionDelay = MorganaVisitPostAscensionDelaySec;
            }
            else
            {
                _morganaPostAscensionVisitArmed = false;
                _morganaPostAscensionDelay = 0f;
            }
        }

        private void RecordMorganaTauntMilestoneProgress(float bloodProgress01)
        {
            if (_state == null || _state.eternalNightAchieved || IsNgPlusMapActive()) return;

            int reachedStage = 0;
            for (int i = 0; i < MorganaVisitThresholds.Length; i++)
            {
                if (bloodProgress01 >= MorganaVisitThresholds[i])
                    reachedStage = i + 1;
            }

            if (reachedStage > _state.morganaTauntStage && reachedStage > _state.morganaPendingTauntStage)
            {
                _state.morganaPendingTauntStage = reachedStage;
            }
        }

        private void CheckMorganaProgressTaunts(float bloodProgress01)
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsNgPlusMapActive()) return;
            if (bloodProgress01 >= 0.995f) return;

            float peakProg = Mathf.Max(bloodProgress01, CrimsonBalance.CalcBloodGoalProgress01(_state.bestRunBlood));
            RecordMorganaTauntMilestoneProgress(peakProg);
        }

        private void TickPendingMorganaPostAscensionVisit(float uiDt)
        {
            if (!_morganaPostAscensionVisitArmed) return;

            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive() || IsNgPlusMapActive())
            {
                ResetMorganaVisitRuntimeState();
                return;
            }

            if (_state.morganaPendingTauntStage <= _state.morganaTauntStage)
            {
                ResetMorganaVisitRuntimeState();
                return;
            }

            // Attend la fin complete de l'Ascension et la fermeture du Grimoire / des menus
            if (IsAscensionAnimActive() || _drawerOpen || _paused || _showConfirmModal || _showWardrobeModal || _showMapSelectorModal
                || _onLandingScreen || _onSplashScreen || _onStoryScreen || _bossActive || IsMorganaDuelActive() || IsTutorialSafePhase())
            {
                _morganaPostAscensionDelay = MorganaVisitPostAscensionDelaySec;
                return;
            }

            if (_morganaMode != MorganaMode.Inactive) return;

            _morganaPostAscensionDelay -= uiDt;
            if (_morganaPostAscensionDelay > 0f) return;

            int stage = Mathf.Clamp(_state.morganaPendingTauntStage, 1, MorganaVisitThresholds.Length);
            _state.morganaTauntStage = stage;
            _state.morganaPendingTauntStage = stage;
            ResetMorganaVisitRuntimeState();
            StartMorganaCampusVisit(stage);
            SaveGame(false);
        }

        private Vector2 FindMorganaVisitSpotNearPlayer()
        {
            // Place Morgana juste devant/au-dessus du joueur, bien visible au centre de l'ecran
            Vector2[] preferredOffsets =
            {
                new Vector2(0f, 3.55f),
                new Vector2(2.65f, 2.75f),
                new Vector2(-2.65f, 2.75f),
                new Vector2(3.50f, 0.95f),
                new Vector2(-3.50f, 0.95f),
                new Vector2(0f, -3.55f)
            };

            for (int i = 0; i < preferredOffsets.Length; i++)
            {
                Vector2 cand = _playerPos + preferredOffsets[i];
                if (cand.x < 5f || cand.x > WorldConfig.WorldW - 5f || cand.y < 5f || cand.y > WorldConfig.WorldH - 5f)
                    continue;
                if (IsPointBlocked(cand.x, cand.y, 0.85f))
                    continue;
                return cand;
            }

            return new Vector2(
                Mathf.Clamp(_playerPos.x, 5f, WorldConfig.WorldW - 5f),
                Mathf.Clamp(_playerPos.y + 3.4f, 5f, WorldConfig.WorldH - 5f));
        }

        private void StartMorganaCampusVisit(int stage)
        {
            _morganaMode = MorganaMode.CampusTaunt;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = Mathf.Clamp(stage, 0, MorganaVisitThresholds.Length);
            _hunterHeat = 0f;

            Vector2 spot = FindMorganaVisitSpotNearPlayer();
            EnsureMorganaVisualsSpawned(spot, false);

            _audio?.Play("boss_spawn");
            TriggerShake(0.12f, 0.14f);
            Color burstCol = _morganaActiveTauntStage >= 2 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
            SpawnBurst(spot + Vector2.up * 0.6f, 16, burstCol);
            SpawnParticle(spot, Vector2.zero, 0.55f, burstCol, ParticleKind.PerfectDodgeRing, 1.35f);

            string quote;
            bool tense = _morganaActiveTauntStage >= 2;
            if (_morganaActiveTauntStage == 0)
            {
                quote = CrimsonLoc.Pick6(
                    "Tu n'y arriveras jamais... Mes sbires t'arreteront.",
                    "You will never make it... My minions will stop you.",
                    "Jamas lo lograras... Mis secuaces te detendran.",
                    "Du wirst es nie schaffen... Meine Schergen halten dich auf.",
                    "Non ci riuscirai mai... I miei seguaci ti fermeranno.",
                    "Jamais conseguiras... Meus lacaios vao te deter.");
            }
            else if (_morganaActiveTauntStage == 1)
            {
                quote = CrimsonLoc.Pick6(
                    "Deja a moitie ? Amusant...",
                    "Halfway already? How amusing...",
                    "Ya a mitad de camino? Curioso...",
                    "Schon die Haelfte? Amuesant...",
                    "Gia a meta? Divertente...",
                    "Ja na metade? Divertido...");
            }
            else
            {
                quote = CrimsonLoc.Pick6(
                    "Presque... Je t'attends a l'Autel.",
                    "Almost there... I wait at the Altar.",
                    "Ya casi... Te espero en el Altar.",
                    "Fast da... Ich warte am Altar.",
                    "Quasi... Ti aspetto all'Altare.",
                    "Quase la... Espero-te no Altar.");
            }

            ShowMorganaDialogue(quote, "", MorganaVisitTotalSec, tense);
        }

        private float GetMorganaVisitBubbleAlpha()
        {
            if (_morganaMode != MorganaMode.CampusTaunt) return 0f;
            float fadeIn = EaseOutCubic(Mathf.Clamp01((_morganaModeElapsed - 0.15f) / 0.25f));
            float fadeOut = _morganaModeElapsed > MorganaVisitHoldEndSec
                ? 1f - Mathf.Clamp01((_morganaModeElapsed - MorganaVisitHoldEndSec) / Mathf.Max(0.1f, MorganaVisitTotalSec - MorganaVisitHoldEndSec))
                : 1f;
            return fadeIn * fadeOut;
        }

        private void UpdateMorganaCampusVisit(float dt)
        {
            _morganaModeElapsed += dt;

            float arriveT = Mathf.Clamp01(_morganaModeElapsed / MorganaVisitArriveSec);
            float leaveT = _morganaModeElapsed > MorganaVisitHoldEndSec
                ? Mathf.Clamp01((_morganaModeElapsed - MorganaVisitHoldEndSec) / Mathf.Max(0.1f, MorganaVisitTotalSec - MorganaVisitHoldEndSec))
                : 0f;
            float vis = EaseOutCubic(arriveT) * (1f - leaveT * leaveT);
            bool stage2 = _morganaActiveTauntStage >= 2;

            MorganaAnimPose pose = _morganaModeElapsed < MorganaVisitArriveSec
                ? MorganaAnimPose.EntranceDescent
                : MorganaAnimPose.PunchlineTaunt;

            float hoverY = Mathf.Sin(_morganaAnimT * 3.4f) * 0.16f + (1f - arriveT) * 0.95f + leaveT * 0.80f;
            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + hoverY, 0f);
                _morganaAntagGo.transform.localScale = Vector3.one * (1.28f * Mathf.Lerp(0.40f, 1f, vis));
                _morganaAntagSr.sprite = MorganaDuelSpriteAtlas.GetVisitSprite(pose, _morganaAnimFrame, stage2);
                _morganaAntagSr.flipX = _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 6;
                Color baseTint = stage2 ? GameCatalog.Hex("#ffe4f0") : Color.white;
                _morganaAntagSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, vis);
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                _morganaPortalGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y - 0.12f, 0f);
                _morganaPortalSr.transform.Rotate(0f, 0f, dt * 85f);
                float ps = (1.35f + 0.14f * Mathf.Sin(_morganaAnimT * 5f)) * vis;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.62f, 1f);
                Color pCol = stage2 ? GameCatalog.Hex("#fda4af") : Color.white;
                _morganaPortalSr.color = new Color(pCol.r, pCol.g, pCol.b, 0.85f * vis);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + 1.1f + hoverY * 0.5f, 0f);
                float auraS = (0.80f + 0.06f * Mathf.Sin(_morganaAnimT * 6f)) * vis;
                _morganaAntagAuraSr.sprite = MorganaFxArt.Loop("aura", _morganaAnimT, 9f);
                _morganaAntagAuraSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 4;
                _morganaAntagAuraGo.transform.localScale = Vector3.one * auraS;
                Color aCol = stage2 ? GameCatalog.Hex("#fda4af") : Color.white;
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, 0.75f * vis);
            }

            if (_morganaModeElapsed >= MorganaVisitTotalSec)
            {
                bool wasOpeningVisit = _morganaActiveTauntStage == 0;
                Color exitCol = stage2 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
                SpawnBurst(_morganaPos + Vector2.up * 0.6f, 14, exitCol);
                DestroyMorganaVisuals();
                _morganaMode = MorganaMode.Inactive;
                _morganaDialogueTimer = 0f;
                _morganaDialogueText = "";
                if (wasOpeningVisit)
                {
                    _tutorialStepAnimT = 0f;
                    _tutorialStepElapsed = 0f;
                    _tutorialLastPlayerPos = _playerPos;
                    _tutorialPosInit = true;
                }
                // Courte grace apres le depart de Morgana pour eviter une embuscade immediate
                _postSacrificeSpawnGraceTimer = Mathf.Max(_postSacrificeSpawnGraceTimer, 1.8f);
                _werewolfCheckTimer = Mathf.Max(_werewolfCheckTimer, 2.0f);
            }
        }
    }
}
