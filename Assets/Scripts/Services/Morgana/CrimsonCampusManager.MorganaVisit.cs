using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // APPARITIONS PHYSIQUES DE MORGANA (3 AVANT LE DUEL FINAL)
        // - Ouverture : la toute premiere fois sur le campus, juste avant le tutoriel (jamais rejouee)
        // - Milieu : 50% atteints puis Ascension -> visite calme ; sans Ascension, elle vient en pleine partie a 65%
        // - Embuscade : 80%, en pleine partie, tout le monde est fige
        // - Seul le Sang de la run en cours compte (pas le record) ; la mort remet les deux dernieres a zero
        // - Texte tres court en 6 langues, aucune invocation d'ennemis, pause des spawns pendant la visite
        // - Morgana fige le monde dans la glace (MorganaIce.cs) jusqu'a ce que le joueur valide "Continuer"
        // =====================================================================
        private const float MorganaVisitArriveSec = 0.40f;
        private const float MorganaVisitCastSec = 0.55f;
        private const float MorganaVisitSpeechSec = 1.15f;
        private const float MorganaVisitButtonSec = 2.05f;
        private const float MorganaVisitLeaveSec = 0.60f;
        private const float MorganaVisitPostAscensionDelaySec = 0.25f;
        private const float MorganaOpeningVisitDelaySec = 0.08f;

        private const float MorganaCalmVisitProgress = 0.50f;
        private const float MorganaImpatientVisitProgress = 0.65f;
        private const float MorganaAmbushVisitProgress = 0.80f;
        private const float MorganaVisitMaxProgress = 0.995f;
        private const float MorganaAmbushDelaySec = 1.5f;
        private const float MorganaAmbushMinGapSec = 45f; // jamais deux visites coup sur coup
        private const int MorganaLastVisitStage = 2;

        private bool _morganaPostAscensionVisitArmed;
        private float _morganaPostAscensionDelay;
        private float _morganaOpeningVisitDelay = MorganaOpeningVisitDelaySec;
        private float _morganaAmbushDelay = MorganaAmbushDelaySec;
        private float _morganaAmbushGapLeft;
        private float _morganaVisitLeaveElapsed = -1f; // < 0 : Morgana attend "Continuer"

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
            _morganaAmbushDelay = MorganaAmbushDelaySec;
            _morganaAmbushGapLeft = 0f;
            _morganaVisitLeaveElapsed = -1f;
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

        // Palier 50% atteint dans la run en cours : la visite calme attend la prochaine Ascension
        private void RecordMorganaTauntMilestoneProgress(float bloodProgress01)
        {
            if (_state == null || _state.eternalNightAchieved || IsNgPlusMapActive()) return;

            if (bloodProgress01 >= MorganaCalmVisitProgress && _state.morganaTauntStage < 1 && _state.morganaPendingTauntStage < 1)
                _state.morganaPendingTauntStage = 1;
        }

        private void CheckMorganaProgressTaunts(float bloodProgress01)
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsNgPlusMapActive()) return;
            if (bloodProgress01 >= MorganaVisitMaxProgress) return;

            RecordMorganaTauntMilestoneProgress(bloodProgress01);
        }

        // Visite en pleine partie due maintenant : 1 = 65% sans avoir fait d'Ascension, 2 = embuscade des 80%, 0 = aucune
        private int GetDueMorganaAmbushStage()
        {
            if (_state == null || _state.morganaTauntStage >= MorganaLastVisitStage) return 0;
            float prog = CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood);
            if (prog >= MorganaVisitMaxProgress) return 0; // le Duel Final prend le relais
            if (_state.morganaTauntStage < 1) return prog >= MorganaImpatientVisitProgress ? 1 : 0;
            return prog >= MorganaAmbushVisitProgress ? 2 : 0;
        }

        private void TickMorganaAmbushVisit(float uiDt)
        {
            _morganaAmbushGapLeft = Mathf.Max(0f, _morganaAmbushGapLeft - uiDt);

            int stage = _morganaPostAscensionVisitArmed ? 0 : GetDueMorganaAmbushStage();
            // Laisse finir sacrifice, menus, arbre, super-pouvoir, duel ou Varehim avant d'apparaitre
            if (stage == 0 || _state.eternalNightAchieved || IsNgPlusMapActive() || _morganaAmbushGapLeft > 0f
                || _sacrificeHitstopLeft > 0f || IsAnySuperPowerActive() || HasActiveVarehim() || IsMorganaVisitContextBlocked())
            {
                _morganaAmbushDelay = MorganaAmbushDelaySec;
                return;
            }

            _morganaAmbushDelay -= uiDt;
            if (_morganaAmbushDelay > 0f) return;

            BeginMorganaProgressVisit(stage, true);
        }

        private bool IsMorganaVisitContextBlocked()
        {
            return IsAscensionAnimActive() || _drawerOpen || _paused || _showConfirmModal || _showWardrobeModal || _showMapSelectorModal
                || _onLandingScreen || _onSplashScreen || _onStoryScreen || _bossActive || IsMorganaDuelActive()
                || IsTutorialSafePhase() || IsPlayerClimbingOrDropping();
        }

        private void BeginMorganaProgressVisit(int stage, bool ambush)
        {
            _state.morganaTauntStage = stage;
            _state.morganaPendingTauntStage = stage;
            ResetMorganaVisitRuntimeState();
            _morganaAmbushGapLeft = MorganaAmbushMinGapSec;
            StartMorganaCampusVisit(stage, ambush);
            SaveGame(false);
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
            if (IsMorganaVisitContextBlocked())
            {
                _morganaPostAscensionDelay = MorganaVisitPostAscensionDelaySec;
                return;
            }

            if (_morganaMode != MorganaMode.Inactive) return;

            _morganaPostAscensionDelay -= uiDt;
            if (_morganaPostAscensionDelay > 0f) return;

            BeginMorganaProgressVisit(1, false);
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

        private void StartMorganaCampusVisit(int stage, bool ambush = false)
        {
            _morganaMode = MorganaMode.CampusTaunt;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = Mathf.Clamp(stage, 0, MorganaLastVisitStage);
            if (!ambush) _hunterHeat = 0f; // en pleine partie, la traque reprend telle quelle
            _morganaVisitLeaveElapsed = -1f;
            ResetMorganaIceState();
            PosePlayerForMorganaIce();

            Vector2 spot = FindMorganaVisitSpotNearPlayer();
            EnsureMorganaVisualsSpawned(spot, false);

            _audio?.Play("boss_spawn");
            TriggerShake(0.12f, 0.14f);
            Color burstCol = _morganaActiveTauntStage >= 2 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
            SpawnBurst(spot + Vector2.up * 0.6f, 16, burstCol);
            SpawnParticle(spot, Vector2.zero, 0.55f, burstCol, ParticleKind.PerfectDodgeRing, 1.35f);

            bool tense = _morganaActiveTauntStage >= 2;
            string quote = GetMorganaVisitQuote(_morganaActiveTauntStage, ambush);
            ShowMorganaDialogue(quote, "", MorganaVisitButtonSec, tense);
        }

        private static string GetMorganaVisitQuote(int stage, bool ambush)
        {
            if (stage == 0)
                return CrimsonLoc.Pick6(
                    "Tu n'y arriveras jamais... Mes sbires t'arreteront.",
                    "You will never make it... My minions will stop you.",
                    "Jamas lo lograras... Mis secuaces te detendran.",
                    "Du wirst es nie schaffen... Meine Schergen halten dich auf.",
                    "Non ci riuscirai mai... I miei seguaci ti fermeranno.",
                    "Jamais conseguiras... Meus lacaios vao te deter.");
            if (stage == 1 && ambush)
                return CrimsonLoc.Pick6(
                    "Tant de pouvoir... et tu n'oses pas l'Ascension ?",
                    "So much power... and you dare not ascend?",
                    "Tanto poder... y no te atreves a ascender?",
                    "So viel Macht... und du wagst den Aufstieg nicht?",
                    "Tanto potere... e non osi ascendere?",
                    "Tanto poder... e nao ousas ascender?");
            if (stage == 1)
                return CrimsonLoc.Pick6(
                    "Deja a moitie ? Amusant...",
                    "Halfway already? How amusing...",
                    "Ya a mitad de camino? Curioso...",
                    "Schon die Haelfte? Amuesant...",
                    "Gia a meta? Divertente...",
                    "Ja na metade? Divertido...");
            return CrimsonLoc.Pick6(
                "Presque... Je t'attends a l'Autel.",
                "Almost there... I wait at the Altar.",
                "Ya casi... Te espero en el Altar.",
                "Fast da... Ich warte am Altar.",
                "Quasi... Ti aspetto all'Altare.",
                "Quase la... Espero-te no Altar.");
        }

        private float GetMorganaVisitBubbleAlpha()
        {
            if (_morganaMode != MorganaMode.CampusTaunt) return 0f;
            float fadeIn = EaseOutCubic(Mathf.Clamp01((_morganaModeElapsed - MorganaVisitSpeechSec) / 0.25f));
            return fadeIn * (1f - Mathf.Clamp01(_morganaVisitLeaveElapsed / 0.22f));
        }

        private float GetMorganaVisitButtonAlpha()
        {
            if (_morganaMode != MorganaMode.CampusTaunt) return 0f;
            return Mathf.Clamp01((_morganaModeElapsed - MorganaVisitButtonSec) / 0.2f)
                * (1f - Mathf.Clamp01(_morganaVisitLeaveElapsed / 0.15f));
        }

        private bool IsMorganaVisitContinuePressed()
        {
            return PadDown(PadButton.A)
                || Input.GetKeyDown(KeyCode.E)
                || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter)
                || (Input.GetMouseButtonDown(0) && !IsPointerOverUi());
        }

        private void UpdateMorganaCampusVisit(float dt)
        {
            _morganaModeElapsed += dt;
            if (_morganaVisitLeaveElapsed >= 0f)
                _morganaVisitLeaveElapsed += dt;
            else if (_morganaModeElapsed >= MorganaVisitButtonSec && IsMorganaVisitContinuePressed())
            {
                _morganaVisitLeaveElapsed = 0f;
                _audio?.Play("click");
            }

            if (!_morganaIceCast && _morganaModeElapsed >= MorganaVisitCastSec)
                CastMorganaIce();
            if (_morganaIceCast)
                UpdateMorganaIceBlocks(dt, Mathf.Clamp01(_morganaVisitLeaveElapsed / MorganaVisitLeaveSec));
            UpdateMorganaIceAmbience(dt);

            float arriveT = Mathf.Clamp01(_morganaModeElapsed / MorganaVisitArriveSec);
            float leaveT = Mathf.Clamp01(_morganaVisitLeaveElapsed / MorganaVisitLeaveSec);
            float vis = EaseOutCubic(arriveT) * (1f - leaveT * leaveT);
            bool stage2 = _morganaActiveTauntStage >= 2;

            MorganaAnimPose pose = _morganaModeElapsed < MorganaVisitArriveSec
                ? MorganaAnimPose.EntranceDescent
                : (_morganaModeElapsed < MorganaVisitSpeechSec ? MorganaAnimPose.SpellCast : MorganaAnimPose.PunchlineTaunt);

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

            if (_morganaVisitLeaveElapsed >= MorganaVisitLeaveSec)
            {
                bool wasOpeningVisit = _morganaActiveTauntStage == 0;
                Color exitCol = stage2 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
                SpawnBurst(_morganaPos + Vector2.up * 0.6f, 14, exitCol);
                DestroyMorganaVisuals();
                _morganaMode = MorganaMode.Inactive;
                _morganaDialogueTimer = 0f;
                _morganaDialogueText = "";
                _morganaVisitLeaveElapsed = -1f;
                ReleaseMorganaIceForPlayer();
                if (wasOpeningVisit)
                {
                    _tutorialStepAnimT = 0f;
                    _tutorialStepElapsed = 0f;
                    _tutorialLastPlayerPos = _playerPos;
                    _tutorialPosInit = true;
                }
                // Courte grace apres le depart de Morgana pour eviter une embuscade immediate
                _postSacrificeSpawnGraceTimer = Mathf.Max(_postSacrificeSpawnGraceTimer, 1.8f + _morganaEnemyIceLeft);
                _werewolfCheckTimer = Mathf.Max(_werewolfCheckTimer, 2.0f + _morganaEnemyIceLeft);
            }
        }
    }
}
