using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // TUTORIEL VISUEL MINIMALISTE ("SHOW, DON'T TELL") & NAVIGATION MANETTE
        // =====================================================================
        private bool _usingGamepad;

        private const int TutorialTotalSteps = 6;
        private const float TutorialMoveTarget = 4.0f;
        private const double TutorialWelcomeBlood = 250.0;
        private const int GrimoireTabCount = 2;

        private GameObject _tutorialArrowGo;
        private SpriteRenderer _tutorialArrowSr;
        private float _tutorialMoveAccum;
        private Vector2 _tutorialLastPlayerPos;
        private bool _tutorialPosInit;
        private float _tutorialStepElapsed;
        private float _tutorialStepAnimT;
        private bool _tutorialWasDashing;
        private bool _tutorialSkipChordPrev;

        // Etat de navigation manette dans le Grimoire (onglets, sous-onglets & focus)
        private float _grimoirePadRepeatH;
        private float _grimoirePadRepeatV;
        private int _grimoireFocusIdx;
        private int _grimoireActionCount;
        private bool _grimoireSubmitRequested;

        private void InitTutorial()
        {
            _tutorialMoveAccum = 0f;
            _tutorialLastPlayerPos = _playerPos;
            _tutorialPosInit = true;
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = false;
            _tutorialSkipChordPrev = false;

            if (_state != null && !_state.tutorialCompleted)
            {
                _state.tutorialStep = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);
            }

            _usingGamepad = DetectConnectedJoystick();
            EnsureTutorialArrow();
            SetTutorialArrowVisible(false);
        }

        private static bool DetectConnectedJoystick()
        {
            if (CrimsonGamepad.IsConnected) return true;
            string[] joysticks = Input.GetJoystickNames();
            if (joysticks == null) return false;
            for (int i = 0; i < joysticks.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(joysticks[i]))
                    return true;
            }
            return false;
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

        private void UpdateInputDeviceDetection()
        {
            bool padUsed = CrimsonGamepad.AnyInputThisFrame;
            bool rawJoyBtnDown = CrimsonGamepad.AnyRawLegacyJoystickButtonDown();
            bool mouseClicked = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);

            if (padUsed || rawJoyBtnDown)
            {
                _usingGamepad = true;
            }
            else if (mouseClicked || (Input.anyKeyDown && !rawJoyBtnDown && !CrimsonGamepad.AnyButtonDownThisFrame))
            {
                _usingGamepad = false;
            }
        }

        private string GetActionHint(string actionKey)
        {
            switch (actionKey)
            {
                case "dash":      return _usingGamepad ? "B/LB" : "SHF";
                case "wink":      return _usingGamepad ? "A" : "ESP";
                case "sacrifice": return _usingGamepad ? "X/Y" : "F";
                case "grimoire":  return _usingGamepad ? "SEL" : "B";
                case "interact":  return _usingGamepad ? "A" : "E";
                case "offer":     return _usingGamepad ? "Y" : "G";
                default:          return "";
            }
        }

        private bool IsTutorialSafePhase()
        {
            return _state != null && !_state.tutorialCompleted && _state.tutorialStep < 4;
        }

        private bool HandleDrawerMenuInput()
        {
            if (_modalClosedThisFrame) return true;

            bool selectHeld = PadHeld(PadButton.Select);
            bool startHeld = PadHeld(PadButton.Start);

            // Evite d'ouvrir le Grimoire si le joueur fait Select+Start pour passer le tutoriel
            bool isSkipChord = _state != null && !_state.tutorialCompleted && selectHeld && startHeld;
            bool toggleKb = Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab);
            bool togglePad = !isSkipChord && PadDown(PadButton.Select);

            if (toggleKb || togglePad)
            {
                if (togglePad) _usingGamepad = true;
                if (_drawerOpen)
                {
                    CloseDrawerAndMerchant();
                }
                else
                {
                    if (IsPlayerClimbingOrDropping())
                    {
                        ShowToast(CrimsonLoc.Pick(
                            "Descends de l'arbre pour ouvrir le Grimoire !",
                            "Climb down from the tree to open the Grimoire!",
                            "Baja del arbol para abrir el Grimorio!"));
                        return true;
                    }
                    _activeMerchantPanel = 0;
                    _drawerOpen = true;
                    _activeTab = Mathf.Clamp(_activeTab, 0, GrimoireTabCount - 1);
                    _grimoireFocusIdx = 0;
                    _shopScroll.y = 0f;
                }
                return true;
            }

            if (!_drawerOpen)
            {
                _grimoireSubmitRequested = false;
                return false;
            }

            // Fermer le Grimoire ou le panneau Marchand via B (manette) ou Echap (clavier)
            if (PadDown(PadButton.B) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (PadDown(PadButton.B)) _usingGamepad = true;
                CloseDrawerAndMerchant();
                return true;
            }

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_grimoirePadRepeatH > 0f) _grimoirePadRepeatH = Mathf.Max(0f, _grimoirePadRepeatH - udt);
            if (_grimoirePadRepeatV > 0f) _grimoirePadRepeatV = Mathf.Max(0f, _grimoirePadRepeatV - udt);

            // LB / RB : onglets principaux dans le Grimoire, ou sous-onglets chez un Marchand
            if (PadDown(PadButton.LB))
            {
                _usingGamepad = true;
                if (_activeMerchantPanel == 0)
                {
                    _activeTab = (_activeTab + GrimoireTabCount - 1) % GrimoireTabCount;
                    _shopScroll.y = 0f;
                    _grimoireFocusIdx = 0;
                }
                else
                {
                    StepGrimoireSubTab(-1);
                }
                return true;
            }

            if (PadDown(PadButton.RB))
            {
                _usingGamepad = true;
                if (_activeMerchantPanel == 0)
                {
                    _activeTab = (_activeTab + 1) % GrimoireTabCount;
                    _shopScroll.y = 0f;
                    _grimoireFocusIdx = 0;
                }
                else
                {
                    StepGrimoireSubTab(1);
                }
                return true;
            }

            // LT / RT : changer de sous-onglet rapidement
            if (PadDown(PadButton.LT))
            {
                _usingGamepad = true;
                StepGrimoireSubTab(-1);
                return true;
            }
            if (PadDown(PadButton.RT))
            {
                _usingGamepad = true;
                StepGrimoireSubTab(1);
                return true;
            }

            Vector2 padMove = CrimsonGamepad.MoveVector;
            // Stick/D-Pad/Clavier Horizontal : changer de sous-onglet
            float h = padMove.x;
            if (PadDown(PadButton.DpadLeft) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                if (PadDown(PadButton.DpadLeft)) _usingGamepad = true;
                StepGrimoireSubTab(-1);
                _grimoirePadRepeatH = 0.22f;
            }
            else if (PadDown(PadButton.DpadRight) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                if (PadDown(PadButton.DpadRight)) _usingGamepad = true;
                StepGrimoireSubTab(1);
                _grimoirePadRepeatH = 0.22f;
            }
            else if (Mathf.Abs(h) > 0.55f)
            {
                _usingGamepad = true;
                if (_grimoirePadRepeatH <= 0f)
                {
                    StepGrimoireSubTab(h > 0f ? 1 : -1);
                    _grimoirePadRepeatH = 0.22f;
                }
            }
            else
            {
                _grimoirePadRepeatH = 0f;
            }

            // Stick/D-Pad/Clavier Vertical : deplacer le focus + scroller
            float v = padMove.y;
            if ((PadDown(PadButton.DpadUp) || Input.GetKeyDown(KeyCode.UpArrow)) && _grimoireActionCount > 0)
            {
                if (PadDown(PadButton.DpadUp)) _usingGamepad = true;
                _grimoireFocusIdx = (_grimoireFocusIdx - 1 + _grimoireActionCount) % _grimoireActionCount;
                _grimoireAutoScrollPending = true;
                _grimoirePadRepeatV = 0.22f;
            }
            else if ((PadDown(PadButton.DpadDown) || Input.GetKeyDown(KeyCode.DownArrow)) && _grimoireActionCount > 0)
            {
                if (PadDown(PadButton.DpadDown)) _usingGamepad = true;
                _grimoireFocusIdx = (_grimoireFocusIdx + 1) % _grimoireActionCount;
                _grimoireAutoScrollPending = true;
                _grimoirePadRepeatV = 0.22f;
            }
            else if (Mathf.Abs(v) > 0.35f)
            {
                _usingGamepad = true;
                _shopScroll.y = Mathf.Max(0f, _shopScroll.y - v * 420f * udt);
                if (Mathf.Abs(v) > 0.55f && _grimoirePadRepeatV <= 0f && _grimoireActionCount > 0)
                {
                    int dir = v < 0f ? 1 : -1;
                    _grimoireFocusIdx = (_grimoireFocusIdx + dir + _grimoireActionCount) % _grimoireActionCount;
                    _grimoireAutoScrollPending = true;
                    _grimoirePadRepeatV = 0.18f;
                }
            }
            else
            {
                _grimoirePadRepeatV = 0f;
            }

            // A / Entree : activer le bouton/carte selectionne dans le Grimoire
            if (PadDown(PadButton.A) || Input.GetKeyDown(KeyCode.Return))
            {
                if (PadDown(PadButton.A)) _usingGamepad = true;
                _grimoireSubmitRequested = true;
                return true;
            }

            return true;
        }

        private void UpdateTutorial(float dt)
        {
            if (_state == null) return;

            if (_state.tutorialCompleted)
            {
                SetTutorialArrowVisible(false);
                return;
            }

            _tutorialStepElapsed += dt;
            _tutorialStepAnimT = Mathf.MoveTowards(_tutorialStepAnimT, 1f, dt * 4.5f);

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

            if (!_tutorialPosInit)
            {
                _tutorialLastPlayerPos = _playerPos;
                _tutorialPosInit = true;
            }
            float movedDist = Vector2.Distance(_playerPos, _tutorialLastPlayerPos);
            _tutorialLastPlayerPos = _playerPos;

            int step = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);
            _state.tutorialStep = step;

            switch (step)
            {
                case 0:
                    if (movedDist > 0.0001f && movedDist < 8f)
                        _tutorialMoveAccum += movedDist;
                    if (_tutorialMoveAccum >= TutorialMoveTarget)
                        AdvanceTutorialStep(1);
                    break;

                case 1:
                    UpdateTutorialTargetArrow(FindNearestCharmableGirlPos(), GameCatalog.Hex("#ff8095"));
                    if (GetTotalGirls() > 0)
                        AdvanceTutorialStep(2);
                    break;

                case 2:
                    UpdateTutorialTargetArrow(WorldConfig.AltarPos, GameCatalog.Hex("#f2cc72"));
                    break;

                case 3:
                    if (IsDashUnlocked())
                    {
                        AdvanceTutorialStep(4);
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

                case 4:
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

                case 5:
                    if (_tutorialStepElapsed > 0.35f &&
                        (PadDown(PadButton.A) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                    {
                        CompleteTutorial();
                    }
                    break;
            }

            if (_state.tutorialCompleted || (step != 1 && step != 2 && step != 3))
            {
                SetTutorialArrowVisible(false);
            }
        }

        private Vector2? FindNearestCharmableGirlPos()
        {
            if (_roamingGirls == null || _roamingGirls.Count == 0) return null;
            int allure = GetAllure();
            float bestDist = float.MaxValue;
            Vector2? best = null;
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null || g.Type == null) continue;
                if (g.Type.ReqAllure > allure) continue;
                float d = Vector2.Distance(_playerPos, g.Pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g.Pos;
                }
            }
            if (!best.HasValue) best = _roamingGirls[0].Pos;
            return best;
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
            if (dist < 1.35f)
            {
                float bob = Mathf.Sin(Time.time * 7f) * 0.16f;
                _tutorialArrowGo.transform.position = new Vector3(target.x, target.y + 1.85f + bob, 0f);
                _tutorialArrowGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            }
            else
            {
                Vector2 dir = toTarget / dist;
                float orbitR = 1.6f + 0.16f * Mathf.Sin(Time.time * 6f);
                Vector2 pos = origin + dir * orbitR;
                float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                _tutorialArrowGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                _tutorialArrowGo.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            float pulse = 1.0f + 0.16f * Mathf.Sin(Time.time * 6.5f);
            _tutorialArrowGo.transform.localScale = new Vector3(pulse, pulse, 1f);
            _tutorialArrowSr.color = Color.Lerp(baseTint, Color.white, 0.22f + 0.22f * Mathf.Sin(Time.time * 7f));
            _tutorialArrowSr.sortingOrder = _playerSr != null ? _playerSr.sortingOrder + 25 : 5000;
        }

        private void AdvanceTutorialStep(int nextStep)
        {
            if (_state == null || _state.tutorialCompleted) return;
            if (nextStep <= _state.tutorialStep) return;

            _state.tutorialStep = Mathf.Clamp(nextStep, 0, TutorialTotalSteps - 1);
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = _dashTimer > 0f;

            _audio?.Play("woo");
            SaveGame(false);
        }

        private void CompleteTutorial()
        {
            if (_state == null || _state.tutorialCompleted) return;

            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;

            _state.blood += TutorialWelcomeBlood;
            _state.runBlood += TutorialWelcomeBlood;
            _state.lifetimeBlood += TutorialWelcomeBlood;
            if (_state.runBlood > _state.bestRunBlood)
                _state.bestRunBlood = _state.runBlood;

            SetTutorialArrowVisible(false);
            _audio?.Play("mission_complete");
            SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, "+250 SANG", GameCatalog.Hex("#f2cc72"));
            SaveGame(false);
        }

        private void SkipTutorial()
        {
            if (_state == null || _state.tutorialCompleted) return;

            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            SetTutorialArrowVisible(false);
            SaveGame(false);
        }

        private void NotifyTutorialCharmed()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 1)
                AdvanceTutorialStep(2);
        }

        private void NotifyTutorialSacrificed()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 2)
                AdvanceTutorialStep(3);
        }

        private void NotifyTutorialDashUnlocked()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 3)
                AdvanceTutorialStep(4);
        }

        private void NotifyTutorialUpgradeBought()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 3 && IsDashUnlocked())
                AdvanceTutorialStep(4);
        }

        private void NotifyTutorialDashed()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 4)
                AdvanceTutorialStep(5);
        }

        private void NotifyTutorialMoonOffered()
        {
            if (_state != null && !_state.tutorialCompleted && _state.tutorialStep == 5)
                CompleteTutorial();
        }

        private void RestartTutorial()
        {
            if (_state == null) return;

            _state.tutorialCompleted = false;
            _state.tutorialStep = 0;
            _tutorialMoveAccum = 0f;
            _tutorialLastPlayerPos = _playerPos;
            _tutorialPosInit = true;
            _tutorialStepElapsed = 0f;
            _tutorialStepAnimT = 0f;
            _tutorialWasDashing = _dashTimer > 0f;

            EnsureTutorialArrow();
            SetTutorialArrowVisible(false);
            SaveGame(false);
        }

        // Badge visuel ultra-minimaliste au-dessus du dock (touche + verbe court, zero mur de texte)
        private void DrawTutorialOverlay()
        {
            if (_state == null || _state.tutorialCompleted || _isDead || _paused || _showConfirmModal)
                return;

            if (!_stylesInit) InitStyles();

            int step = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);
            GetTutorialBadge(step, out string iconKey, out string keyBadge, out string actionVerb, out Color accent, out int padHighlightMask);

            Rect dock = GetBottomDockRect();
            float slide = EaseOutCubic(Mathf.Clamp01(_tutorialStepAnimT));
            float baseW = step == 5 ? 430f : (_usingGamepad ? 336f : 292f);
            float pillW = Mathf.Min(baseW, UiW - 28f);
            float pillH = _usingGamepad ? 48f : 42f;
            float px = dock.x + (dock.width - pillW) * 0.5f;
            float py = dock.y - pillH - 12f + (1f - slide) * 14f;
            Rect r = new Rect(px, py, pillW, pillH);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.96f * slide);
            GUI.Box(r, GUIContent.none, _panelStyle);

            // Liseret d'accent gauche pulsant
            float pulse = 0.70f + 0.30f * Mathf.Sin(Time.unscaledTime * 6f);
            GUI.color = new Color(accent.r, accent.g, accent.b, pulse * slide);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);

            float textLeftX = r.x + 36f;
            if (_usingGamepad && padHighlightMask != 0)
            {
                Texture2D padTex = BossMysterySpriteAtlas.GetGamepadDiagramTex(padHighlightMask);
                if (padTex != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, slide);
                    GUI.DrawTexture(new Rect(r.x + 9f, r.y + 5f, 64f, 34f), padTex, ScaleMode.ScaleToFit);
                    textLeftX = r.x + 78f;
                }
            }
            else
            {
                // Icone d'action
                Texture2D ic = ResolveProgressionIcon(iconKey);
                if (ic != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, slide);
                    GUI.DrawTexture(new Rect(r.x + 11f, r.y + 8f, 20f, 20f), ic);
                }
            }

            // Badge touche + verbe court (cliquable a l'etape 5)
            string line = string.IsNullOrEmpty(keyBadge) ? actionVerb : $"[{keyBadge}]  {actionVerb}";
            Rect textR = new Rect(textLeftX, r.y + (pillH - 28f) * 0.5f, r.xMax - textLeftX - 30f, 24f);
            GUI.color = new Color(accent.r, accent.g, accent.b, slide);
            GUI.Label(textR, line, _boldStyle);

            if (step == 5 && GUI.Button(textR, GUIContent.none, GUIStyle.none))
            {
                CompleteTutorial();
                GUI.color = prev;
                return;
            }

            // Bouton discret [x] pour passer
            GUI.color = new Color(1f, 1f, 1f, 0.85f * slide);
            if (GUI.Button(new Rect(r.xMax - 27f, r.y + 7f, 21f, 21f), "x", _btnDarkStyle))
            {
                SkipTutorial();
                GUI.color = prev;
                return;
            }

            // Fine jauge de deplacement a l'etape 0 OU 6 points discrets d'etape
            if (step == 0)
            {
                float frac = Mathf.Clamp01(_tutorialMoveAccum / TutorialMoveTarget);
                Rect barR = new Rect(r.x + 10f, r.yMax - 6f, r.width - 20f, 3f);
                GUI.color = new Color(0.10f, 0.04f, 0.12f, 0.9f * slide);
                GUI.DrawTexture(barR, _whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, slide);
                GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width * frac, barR.height), _whiteTex);
            }
            else
            {
                float dotGap = 4f;
                float dotW = (r.width - 20f - dotGap * (TutorialTotalSteps - 1)) / TutorialTotalSteps;
                for (int i = 0; i < TutorialTotalSteps; i++)
                {
                    if (i < step)
                        GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.95f * slide);
                    else if (i == step)
                        GUI.color = new Color(accent.r, accent.g, accent.b, pulse * slide);
                    else
                        GUI.color = new Color(0.26f, 0.16f, 0.28f, 0.75f * slide);

                    GUI.DrawTexture(new Rect(r.x + 10f + i * (dotW + dotGap), r.yMax - 5f, dotW, 2.5f), _whiteTex);
                }
            }

            GUI.color = prev;
        }

        private void GetTutorialBadge(int step, out string iconKey, out string keyBadge, out string actionVerb, out Color accent, out int padHighlightMask)
        {
            switch (step)
            {
                case 0:
                    iconKey = "boots";
                    keyBadge = _usingGamepad ? "STICK" : "ZQSD";
                    actionVerb = T("Bouger");
                    accent = GameCatalog.Hex("#f5e6e8");
                    padHighlightMask = 1;
                    break;

                case 1:
                    iconKey = "heart";
                    keyBadge = _usingGamepad ? "STICK" : "ZQSD";
                    actionVerb = CrimsonLoc.Pick("Approche pour Charmer", "Approach to Charm", "Acercate para Encantar");
                    accent = GameCatalog.Hex("#ff8095");
                    padHighlightMask = 1;
                    break;

                case 2:
                    iconKey = "sacrifice";
                    keyBadge = _usingGamepad ? "X/Y" : "F";
                    actionVerb = IsPlayerAtAltar() ? T("Sacrifier") + " +50%" : T("Autel") + " -> " + T("Sacrifier");
                    accent = GameCatalog.Hex("#f2cc72");
                    padHighlightMask = 8;
                    break;

                case 3:
                    iconKey = "grimoire";
                    bool canBuyDash = _state != null && _state.blood >= BatDashUnlockCost;
                    if (_drawerOpen && _activeMerchantPanel == 0 && _activeTab == 0)
                    {
                        keyBadge = _usingGamepad ? "A" : "";
                        actionVerb = CrimsonLoc.Pick("Debloquer Dash (", "Unlock Dash (", "Desbloquear Dash (") + GameCatalog.FormatNumber(BatDashUnlockCost) + ")";
                        padHighlightMask = 2;
                    }
                    else if (canBuyDash)
                    {
                        keyBadge = _usingGamepad ? "SEL" : "B";
                        actionVerb = CrimsonLoc.Pick("Grimoire -> Dash", "Grimoire -> Dash", "Grimorio -> Dash");
                        padHighlightMask = 16;
                    }
                    else
                    {
                        keyBadge = _usingGamepad ? "X/Y" : "F";
                        actionVerb = CrimsonLoc.Pick(
                            "Gagne " + GameCatalog.FormatNumber(BatDashUnlockCost) + " Sang -> Dash",
                            "Earn " + GameCatalog.FormatNumber(BatDashUnlockCost) + " Blood -> Dash",
                            "Gana " + GameCatalog.FormatNumber(BatDashUnlockCost) + " Sangre -> Dash");
                        padHighlightMask = 8;
                    }
                    accent = GameCatalog.Hex("#c084fc");
                    break;

                case 4:
                    iconKey = "bat";
                    keyBadge = _usingGamepad ? "B/LB" : "SHIFT";
                    actionVerb = "Dash";
                    accent = GameCatalog.Hex("#c084fc");
                    padHighlightMask = 4;
                    break;

                default:
                    iconKey = "eternal_moon";
                    keyBadge = _usingGamepad ? "A" : CrimsonLoc.Pick("ENTREE", "ENTER", "ENTRAR");
                    actionVerb = T("Pret") + " (+250)";
                    accent = GameCatalog.Hex("#f2cc72");
                    padHighlightMask = 2;
                    break;
            }
        }
    }
}
