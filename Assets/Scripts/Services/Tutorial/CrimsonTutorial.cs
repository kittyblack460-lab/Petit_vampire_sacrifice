using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // TUTORIEL VISUEL INTERACTIF EN 10 ETAPES ("SHOW, DON'T TELL")
        // 0: Bouger -> 1: Charmer -> 2: Sacrifier (Autel) -> 3: Acheter Dash
        // -> 4: Tester Dash -> 5: Baiser de Charme (Acheter & Lancer)
        // -> 6: Refuge dans un Arbre -> 7: Optimiser Vampire (Look)
        // -> 8: Auto-Sacrifice / Ascension (+2 Roses) -> 9: Relique Permanente
        // =====================================================================
        private enum TutorialStep
        {
            Move = 0,
            CharmGirl = 1,
            SacrificeAtAltar = 2,
            UnlockDash = 3,
            UseDash = 4,
            CharmKiss = 5,
            ClimbTree = 6,
            UpgradeLook = 7,
            AscendAtAltar = 8,
            BuyRelic = 9,
            Count = 10
        }

        private const int TutorialTotalSteps = (int)TutorialStep.Count;
        private const float TutorialMoveTarget = 3.5f;
        private const double TutorialLookBloodTarget = 180.0;
        private const double TutorialWelcomeBlood = 150.0;

        private GameObject _tutorialArrowGo;
        private SpriteRenderer _tutorialArrowSr;
        private float _tutorialMoveAccum;
        private Vector2 _tutorialLastPlayerPos;
        private bool _tutorialPosInit;
        private float _tutorialStepElapsed;
        private float _tutorialStepAnimT;
        private bool _tutorialWasDashing;
        private bool _tutorialSkipChordPrev;
        private bool _tutorialAutoNavigatedStep;
        private float _tutorialWolfSpawnTimer;
        private float _tutorialHunterSpawnTimer;

        // Les indices de sauvegarde restent communs au PC et au mobile.
        private int ResolveTutorialStep(int step)
        {
            if (_touchMode && step == (int)TutorialStep.CharmKiss)
                return (int)TutorialStep.ClimbTree;
            return Mathf.Clamp(step, 0, TutorialTotalSteps - 1);
        }

        private void InitTutorial()
        {
            _tutorialMoveAccum = 0f;
            _tutorialLastPlayerPos = _playerPos;
            _tutorialPosInit = true;
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = false;
            _tutorialSkipChordPrev = false;
            _tutorialAutoNavigatedStep = false;
            _tutorialWolfSpawnTimer = 0.65f;
            _tutorialHunterSpawnTimer = 5.0f;
            ResetTutorialCameraGlance();
            ResetTutorialContextTipsSession();

            if (_state != null && !_state.tutorialCompleted)
            {
                _state.tutorialStep = ResolveTutorialStep(_state.tutorialStep);
            }

            _usingGamepad = CrimsonSteamDeck.ShouldDefaultToGamepad() || DetectConnectedJoystick();
            EnsureTutorialArrow();
            SetTutorialArrowVisible(false);
        }

        private void EnsureTutorialArrow()
        {
            if (_tutorialArrowGo != null) return;

            _tutorialArrowGo = new GameObject("TutorialAltarArrow");
            _tutorialArrowSr = _tutorialArrowGo.AddComponent<SpriteRenderer>();
            _tutorialArrowSr.sprite = BossMysterySpriteAtlas.GetArrowPointerSprite();
            _tutorialArrowSr.sortingOrder = 5000;
            _tutorialArrowGo.SetActive(false);
        }

        private void SetTutorialArrowVisible(bool visible)
        {
            if (_tutorialArrowGo != null && _tutorialArrowGo.activeSelf != visible)
            {
                _tutorialArrowGo.SetActive(visible);
            }
        }

        private bool IsTutorialActive()
        {
            return _state != null && !_state.tutorialCompleted;
        }

        private bool IsTutorialSafePhase()
        {
            return _state != null && !_state.tutorialCompleted;
        }

        private bool IsTutorialEnemiesMode()
        {
            return _state != null && !_state.tutorialCompleted;
        }

        private bool IsTutorialClimbTreeStep()
        {
            return _state != null && !_state.tutorialCompleted && _state.tutorialStep == (int)TutorialStep.ClimbTree;
        }

        private int GetTutorialMaxEnemies(int followersCount = -1)
        {
            if (_state == null || _state.tutorialCompleted) return 1;
            int step = ResolveTutorialStep(_state.tutorialStep);
            int baseMax = (step >= (int)TutorialStep.UseDash && step <= (int)TutorialStep.AscendAtAltar) ? 2 : 1;
            int girls = followersCount >= 0 ? followersCount : GetTotalGirls();
            if (girls > 5 && step >= (int)TutorialStep.CharmGirl && step <= (int)TutorialStep.AscendAtAltar)
            {
                return Mathf.Min(5, baseMax + 1 + (girls - 6) / 5);
            }
            return baseMax;
        }

        private bool CanTutorialWolfLeap()
        {
            if (_state == null || _state.tutorialCompleted) return true;
            int step = ResolveTutorialStep(_state.tutorialStep);
            return step >= (int)TutorialStep.UseDash && step <= (int)TutorialStep.AscendAtAltar;
        }

        private float GetTutorialWolfSpeedRatio(int followersCount = -1)
        {
            if (_state == null || _state.tutorialCompleted) return 0.42f;
            int step = ResolveTutorialStep(_state.tutorialStep);
            float baseRatio = step <= (int)TutorialStep.UnlockDash
                ? 0.37f
                : (step <= (int)TutorialStep.AscendAtAltar ? 0.43f : 0.40f);
            int girls = followersCount >= 0 ? followersCount : GetTotalGirls();
            if (girls > 5 && step >= (int)TutorialStep.CharmGirl && step <= (int)TutorialStep.AscendAtAltar)
                baseRatio += Mathf.Min(0.17f, (girls - 5) * 0.007f);
            return baseRatio;
        }

        private float GetTutorialHunterSpeedRatio(int followersCount = -1)
        {
            float baseRatio = 0.45f;
            if (_state == null || _state.tutorialCompleted) return baseRatio;
            int step = ResolveTutorialStep(_state.tutorialStep);
            int girls = followersCount >= 0 ? followersCount : GetTotalGirls();
            if (girls > 5 && step >= (int)TutorialStep.CharmGirl && step <= (int)TutorialStep.AscendAtAltar)
                baseRatio += Mathf.Min(0.17f, (girls - 5) * 0.007f);
            return baseRatio;
        }

        private void ReconcileTutorialAfterReset()
        {
            if (_state == null || _state.tutorialCompleted) return;

            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = false;
            _tutorialAutoNavigatedStep = false;
            _tutorialWolfSpawnTimer = 0.85f;
            _tutorialHunterSpawnTimer = 5.5f;
            _tutorialLastPlayerPos = _playerPos;
            _tutorialPosInit = true;

            int step = ResolveTutorialStep(_state.tutorialStep);
            _state.tutorialStep = step;
            if (step == (int)TutorialStep.UseDash && !IsDashUnlocked())
            {
                _state.tutorialStep = (int)TutorialStep.UnlockDash;
                if (CanGrantTutorialStarterGift())
                    EnsureTutorialBloodAtLeast(BatDashUnlockCost);
            }
            else if (step == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked())
            {
                if (CanGrantTutorialStarterGift())
                    EnsureTutorialBloodAtLeast(CharmPulseUnlockCost);
            }
            else if (step == (int)TutorialStep.BuyRelic && _state.roses < 1 && !HasAffordableMetaUpgrade())
            {
                _state.tutorialStep = (int)TutorialStep.AscendAtAltar;
                if (_state.semesters == 0)
                    _state.tutorialStarterGiftsGranted = false;
            }
        }

        private bool IsTutorialAscensionStepOrBeyond()
        {
            return _state != null && !_state.tutorialCompleted && _state.tutorialStep >= (int)TutorialStep.AscendAtAltar;
        }

        private int GetTutorialGuaranteedAscensionRoses()
        {
            if (_state == null || _state.tutorialCompleted) return 0;
            if (_state.tutorialStep == (int)TutorialStep.AscendAtAltar && !_state.tutorialStarterGiftsGranted && _state.semesters == 0)
                return 2;
            return 0;
        }

        private bool CanGrantTutorialStarterGift()
        {
            return _state != null && !_state.tutorialCompleted && !_state.tutorialStarterGiftsGranted;
        }

        private void EnsureTutorialBloodAtLeast(double minBlood, string floatLabel = null)
        {
            if (_state == null || _state.blood >= minBlood) return;
            double delta = minBlood - _state.blood;
            _state.blood += delta;
            _state.runBlood += delta;
            _state.lifetimeBlood += delta;
            if (_state.runBlood > _state.bestRunBlood)
                _state.bestRunBlood = _state.runBlood;

            SpawnBurst(_playerPos + Vector2.up * 0.7f, 10, GameCatalog.Hex("#f2cc72"));
            if (!string.IsNullOrEmpty(floatLabel))
                SpawnFloatLabel(_playerPos + Vector2.up * 1.85f, floatLabel, GameCatalog.Hex("#f2cc72"));
        }

        private void UpdateTutorial(float dt, bool inDrawer = false)
        {
            if (!_touchMode) CrimsonInputPrompt.SampleKeyboardLayout();
            if (_state == null) return;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            UpdateTutorialContextTips(udt, inDrawer);

            if (_state.tutorialCompleted)
            {
                SetTutorialArrowVisible(false);
                ResetTutorialCameraGlance();
                return;
            }

            if (IsAscensionAnimActive() || IsMorganaOpeningVisitBlocking())
            {
                SetTutorialArrowVisible(false);
                return;
            }

            _tutorialStepElapsed += udt;
            _tutorialStepAnimT = Mathf.MoveTowards(_tutorialStepAnimT, 1f, udt * 4.8f);
            UpdateTutorialCameraGlance(udt);

            // Select + Start sur manette : passer le tutoriel
            bool selectHeld = PadHeld(PadButton.Select);
            bool startHeld = PadHeld(PadButton.Start);
            bool skipChord = selectHeld && startHeld;
            if (skipChord && !_tutorialSkipChordPrev)
            {
                _tutorialSkipChordPrev = true;
                SkipTutorial();
                return;
            }
            _tutorialSkipChordPrev = skipChord;

            int step = ResolveTutorialStep(_state.tutorialStep);
            _state.tutorialStep = step;

            // Anti-blocage manette / clavier en mode Rejouer le tutoriel ([Y] ou [Entree] si l'etape n'est pas achetable)
            if (CanShowReplayNextButton(step) && !inDrawer && (PadDown(PadButton.Y) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                if (step >= TutorialTotalSteps - 1) CompleteTutorial();
                else AdvanceTutorialStep(step + 1);
                return;
            }

            // Ouverture guidee automatique sur le bon onglet la premiere fois dans les etapes Grimoire
            if (_drawerOpen && !_tutorialAutoNavigatedStep)
            {
                if (step == (int)TutorialStep.UnlockDash || (step == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked()))
                {
                    _activeTab = GrimoireTabShop;
                    _shopSubTab = 0;
                    _shopScroll.y = 0f;
                    _grimoireAutoFocusFirstAffordable = true;
                    _tutorialAutoNavigatedStep = true;
                }
                else if (step == (int)TutorialStep.UpgradeLook)
                {
                    _activeTab = GrimoireTabShop;
                    _shopSubTab = 1;
                    _shopScroll.y = 0f;
                    _grimoireAutoFocusFirstAffordable = true;
                    _tutorialAutoNavigatedStep = true;
                }
                else if (step == (int)TutorialStep.AscendAtAltar || step == (int)TutorialStep.BuyRelic)
                {
                    _activeTab = GrimoireTabEternal;
                    _prestigeSubTab = 0;
                    _shopScroll.y = 0f;
                    _grimoireAutoFocusFirstAffordable = true;
                    _tutorialAutoNavigatedStep = true;
                }
            }

            if (inDrawer)
            {
                SetTutorialArrowVisible(false);
                return;
            }

            if (!_tutorialPosInit)
            {
                _tutorialLastPlayerPos = _playerPos;
                _tutorialPosInit = true;
            }
            float movedDist = Vector2.Distance(_playerPos, _tutorialLastPlayerPos);
            _tutorialLastPlayerPos = _playerPos;
            if (movedDist > 0.08f)
                CancelTutorialCameraGlanceOnInput();

            switch ((TutorialStep)step)
            {
                case TutorialStep.Move:
                    SetTutorialArrowVisible(false);
                    if (movedDist > 0.0001f && movedDist < 8f)
                        _tutorialMoveAccum += movedDist;
                    if (_tutorialMoveAccum >= TutorialMoveTarget)
                        AdvanceTutorialStep((int)TutorialStep.CharmGirl);
                    break;

                case TutorialStep.CharmGirl:
                    UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    if (GetTotalGirls() > 0)
                        AdvanceTutorialStep((int)TutorialStep.SacrificeAtAltar);
                    break;

                case TutorialStep.SacrificeAtAltar:
                    if (_touchMode && IsTutorialAltarRitualPending())
                        SetTutorialArrowVisible(false);
                    else if (GetTotalGirls() > 0)
                        UpdateTutorialTargetArrow(WorldConfig.AltarPos, GameCatalog.Hex("#f2cc72"));
                    else
                        UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    break;

                case TutorialStep.UnlockDash:
                    if (IsDashUnlocked())
                    {
                        AdvanceTutorialStep((int)TutorialStep.UseDash);
                    }
                    else if (_state.blood >= BatDashUnlockCost)
                    {
                        SetTutorialArrowVisible(false);
                    }
                    else if (GetTotalGirls() > 0)
                    {
                        UpdateTutorialTargetArrow(WorldConfig.AltarPos, GameCatalog.Hex("#f2cc72"));
                    }
                    else
                    {
                        UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    }
                    break;

                case TutorialStep.UseDash:
                    SetTutorialArrowVisible(false);
                    bool dashingNow = _dashTimer > 0f;
                    if (dashingNow && !_tutorialWasDashing)
                    {
                        _tutorialWasDashing = true;
                        NotifyTutorialDashed();
                    }
                    else if (!dashingNow)
                    {
                        _tutorialWasDashing = false;
                    }
                    break;

                case TutorialStep.CharmKiss:
                    if (!IsCharmPulseUnlocked())
                    {
                        if (_state.blood >= CharmPulseUnlockCost)
                            SetTutorialArrowVisible(false);
                        else if (GetTotalGirls() > 0)
                            UpdateTutorialTargetArrow(WorldConfig.AltarPos, GameCatalog.Hex("#f2cc72"));
                        else
                            UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    }
                    else
                    {
                        Vector2? girlPos = FindNearestCharmableGirlPos();
                        if (girlPos.HasValue && Vector2.Distance(_playerPos, girlPos.Value) > GetCharmAuraRadius() * 1.9f)
                            UpdateTutorialTargetArrow(girlPos, GameCatalog.Hex("#ff8095"));
                        else
                            SetTutorialArrowVisible(false);
                    }
                    break;

                case TutorialStep.ClimbTree:
                    if (_climbableTrees == null || _climbableTrees.Count == 0)
                    {
                        if (CanGrantTutorialStarterGift())
                            EnsureTutorialBloodAtLeast(TutorialLookBloodTarget);
                        AdvanceTutorialStep((int)TutorialStep.UpgradeLook);
                        break;
                    }

                    ClimbableTreeNode nearestTree = FindNearestClimbableTree(_playerPos, 999f, out float treeDist);
                    if (nearestTree == null)
                    {
                        if (CanGrantTutorialStarterGift())
                            EnsureTutorialBloodAtLeast(TutorialLookBloodTarget);
                        AdvanceTutorialStep((int)TutorialStep.UpgradeLook);
                    }
                    else if (treeDist <= TreeClimbInteractRadius || IsPlayerClimbingOrDropping())
                    {
                        SetTutorialArrowVisible(false);
                    }
                    else
                    {
                        UpdateTutorialTargetArrow(nearestTree.Pos, GameCatalog.Hex("#34d399"));
                    }
                    break;

                case TutorialStep.UpgradeLook:
                    if (HasAffordableSexy() || HasAffordableRepeatable())
                    {
                        SetTutorialArrowVisible(false);
                    }
                    else if (GetTotalGirls() > 0)
                    {
                        UpdateTutorialTargetArrow(WorldConfig.AltarPos, GameCatalog.Hex("#f2cc72"));
                    }
                    else
                    {
                        UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    }
                    break;

                case TutorialStep.AscendAtAltar:
                    SetTutorialArrowVisible(false);
                    break;

                case TutorialStep.BuyRelic:
                    SetTutorialArrowVisible(false);
                    break;
            }
        }

        private Vector2? FindNearestCharmableGirlPos()
        {
            if (_roamingGirls == null || _roamingGirls.Count == 0) return null;
            int allure = GetAllure();
            float bestDist = float.MaxValue;
            Vector2? best = null;
            float fallbackDist = float.MaxValue;
            Vector2? fallback = null;
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null || g.Type == null) continue;
                // Le tutoriel ne doit jamais cibler l'etudiante a la Rose Blanche (Rose Scellee / Varehim)
                if (g.IsTeddyBearGirl || g.TeddyIndicatorSr != null) continue;
                float d = Vector2.Distance(_playerPos, g.Pos);
                if (g.Type.ReqAllure <= allure)
                {
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = g.Pos;
                    }
                }
                else if (d < fallbackDist)
                {
                    fallbackDist = d;
                    fallback = g.Pos;
                }
            }
            return best ?? fallback;
        }

        private void UpdateTutorialTargetArrow(Vector2? targetOpt, Color baseTint)
        {
            if (!targetOpt.HasValue)
            {
                SetTutorialArrowVisible(false);
                return;
            }

            EnsureTutorialArrow();
            if (_tutorialArrowGo == null || _tutorialArrowSr == null) return;

            if (_tutorialArrowSr.sprite == null)
                _tutorialArrowSr.sprite = BossMysterySpriteAtlas.GetArrowPointerSprite();

            Vector2 target = targetOpt.Value;
            Vector2 origin = _playerPos + Vector2.up * 0.45f;
            Vector2 toTarget = target - _playerPos;
            float dist = toTarget.magnitude;

            SetTutorialArrowVisible(true);
            if (dist < 1.85f)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 7f) * 0.16f;
                _tutorialArrowGo.transform.position = new Vector3(target.x, target.y + 2.05f + bob, 0f);
                _tutorialArrowGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            }
            else
            {
                Vector2 dir = toTarget / dist;
                float orbitR = 1.65f + 0.16f * Mathf.Sin(Time.unscaledTime * 6f);
                Vector2 pos = origin + dir * orbitR;
                float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                _tutorialArrowGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                _tutorialArrowGo.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            float pulse = 1.0f + 0.16f * Mathf.Sin(Time.unscaledTime * 6.5f);
            _tutorialArrowGo.transform.localScale = new Vector3(pulse, pulse, 1f);
            _tutorialArrowSr.color = Color.Lerp(baseTint, Color.white, 0.22f + 0.22f * Mathf.Sin(Time.unscaledTime * 7f));
            _tutorialArrowSr.sortingOrder = _playerSr != null ? _playerSr.sortingOrder + 25 : 5000;
        }

        private void AdvanceTutorialStep(int nextStep)
        {
            if (_state == null || _state.tutorialCompleted) return;
            if (nextStep <= _state.tutorialStep) return;

            _state.tutorialStep = ResolveTutorialStep(nextStep);
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = _dashTimer > 0f;
            _tutorialAutoNavigatedStep = false;
            if (_state.tutorialStep == (int)TutorialStep.UseDash)
                _tutorialHunterSpawnTimer = 4.8f;
            else if (_state.tutorialStep == (int)TutorialStep.ClimbTree)
                _tutorialWolfSpawnTimer = Mathf.Min(_tutorialWolfSpawnTimer, 0.45f);

            _audio?.Play("woo");
            SaveGame(false);
        }

        private void CompleteTutorial()
        {
            if (_state == null || _state.tutorialCompleted) return;

            bool grantWelcome = !_state.tutorialStarterGiftsGranted;
            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            _state.tutorialStarterGiftsGranted = true;

            if (grantWelcome)
            {
                _state.blood += TutorialWelcomeBlood;
                _state.runBlood += TutorialWelcomeBlood;
                _state.lifetimeBlood += TutorialWelcomeBlood;
                if (_state.runBlood > _state.bestRunBlood)
                    _state.bestRunBlood = _state.runBlood;
            }

            SetTutorialArrowVisible(false);
            ResetTutorialCameraGlance();
            _audio?.Play("mission_complete");
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 16, GameCatalog.Hex("#f2cc72"));
            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.0f,
                CrimsonLoc.Pick("TU REVIENS PLUS FORT !", "YOU RETURN STRONGER!", "REGRESAS MAS FUERTE!"),
                GameCatalog.Hex("#f2cc72"));
            SaveGame(false);
        }

        private void SkipTutorial()
        {
            if (_state == null || _state.tutorialCompleted) return;

            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            _state.tutorialStarterGiftsGranted = true;
            SetTutorialArrowVisible(false);
            ResetTutorialCameraGlance();
            SaveGame(false);
        }

        private void NotifyTutorialCharmed()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == (int)TutorialStep.CharmGirl)
                AdvanceTutorialStep((int)TutorialStep.SacrificeAtAltar);
        }

        // La foule disparaît dès le début du rituel, avant la remise du Sang.
        private bool IsTutorialAltarRitualPending()
        {
            for (int i = 0; i < _ritualFx.Count; i++)
                if (_ritualFx[i].AtAltar && !_ritualFx[i].ClimaxDone) return true;
            return false;
        }

        private void NotifyTutorialSacrificed()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.SacrificeAtAltar) return;
            if (CanGrantTutorialStarterGift())
                EnsureTutorialBloodAtLeast(BatDashUnlockCost);
            AdvanceTutorialStep((int)TutorialStep.UnlockDash);
        }

        private void NotifyTutorialDashUnlocked()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.UnlockDash) return;
            CloseDrawerAndMerchant();
            AdvanceTutorialStep((int)TutorialStep.UseDash);
        }

        private void NotifyTutorialDashed()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.UseDash) return;
            if (!_touchMode && CanGrantTutorialStarterGift() && !IsCharmPulseUnlocked())
                EnsureTutorialBloodAtLeast(CharmPulseUnlockCost);
            AdvanceTutorialStep((int)TutorialStep.CharmKiss);
        }

        private void NotifyTutorialUpgradeBought()
        {
            if (_state == null || _state.tutorialCompleted) return;
            if (_state.tutorialStep == (int)TutorialStep.UnlockDash && IsDashUnlocked())
            {
                CloseDrawerAndMerchant();
                AdvanceTutorialStep((int)TutorialStep.UseDash);
                return;
            }
            if (_state.tutorialStep == (int)TutorialStep.CharmKiss && IsCharmPulseUnlocked())
            {
                CloseDrawerAndMerchant();
                _tutorialStepAnimT = 0f;
                _tutorialAutoNavigatedStep = false;
                _audio?.Play("woo");
                return;
            }
            if (_state.tutorialStep == (int)TutorialStep.UpgradeLook)
            {
                CloseDrawerAndMerchant();
                AdvanceTutorialStep((int)TutorialStep.AscendAtAltar);
                SpawnBurst(_playerPos + Vector2.up * 0.8f, 16, GameCatalog.Hex("#f2cc72"));
            }
        }

        private void NotifyTutorialCharmPulseUsed()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.CharmKiss) return;
            if (_climbableTrees == null || _climbableTrees.Count == 0)
            {
                if (CanGrantTutorialStarterGift())
                    EnsureTutorialBloodAtLeast(TutorialLookBloodTarget);
                AdvanceTutorialStep((int)TutorialStep.UpgradeLook);
                return;
            }
            AdvanceTutorialStep((int)TutorialStep.ClimbTree);
        }

        private void NotifyTutorialTreeClimbed()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.ClimbTree) return;
            if (CanGrantTutorialStarterGift())
                EnsureTutorialBloodAtLeast(TutorialLookBloodTarget);
            AdvanceTutorialStep((int)TutorialStep.UpgradeLook);
        }

        private void NotifyTutorialMoonOffered()
        {
            // Etape Lune retiree
        }

        private void NotifyTutorialAscended()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.AscendAtAltar) return;
            AdvanceTutorialStep((int)TutorialStep.BuyRelic);
        }

        private void NotifyTutorialMetaBought()
        {
            if (_state == null || _state.tutorialCompleted || _state.tutorialStep != (int)TutorialStep.BuyRelic) return;
            CompleteTutorial();
        }

        private void RestartTutorial()
        {
            if (_state == null) return;

            _state.tutorialCompleted = false;
            _state.tutorialStep = (int)TutorialStep.Move;
            _tutorialMoveAccum = 0f;
            _tutorialLastPlayerPos = _playerPos;
            _tutorialPosInit = true;
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = _dashTimer > 0f;
            _tutorialAutoNavigatedStep = false;
            _tutorialWolfSpawnTimer = 0.65f;
            _tutorialHunterSpawnTimer = 5.0f;
            ResetTutorialCameraGlance();

            EnsureTutorialArrow();
            SetTutorialArrowVisible(false);
            SaveGame(false);
        }
    }
}
