using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// In-game Map Variant Selector (compact HUD quick-switcher + full interactive modal
    /// with mouse, keyboard and gamepad navigation). Zero emoji, retina-responsive UiW/UiH.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _showMapSelectorModal;
        private bool _mapSelectorClosedThisFrame;
        private int _mapSelectorFocusIdx;
        private float _mapSelectorPadRepeat;
        private bool _mapSelectorHoverLocked;
        private Vector2 _mapSelectorLastMousePos;
        private bool _mapSelectorReturnToPause;

        private bool IsMapSwitcherAvailable()
        {
            return HasUnlockedPostGame();
        }

        private Rect GetMapQuickSwitcherRect()
        {
            Rect timerR = GetSurvivalTimerRect();
            return new Rect(timerR.x, timerR.yMax + 6f, timerR.width, 34f);
        }

        private void OpenMapSelectorModal(bool returnToPause = false)
        {
            if (!IsMapSwitcherAvailable()) return;
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive() || IsAscensionAnimActive() || IsMorganaIntroLocked()) return;
            CloseDrawerAndMerchant();
            _showMapSelectorModal = true;
            _mapSelectorReturnToPause = returnToPause;
            _mapSelectorFocusIdx = MapVariantCatalog.GetIndex(GetActiveMap().Id);
            _mapSelectorPadRepeat = 0.18f;
            _mapSelectorHoverLocked = false;
            _pointerTarget = null;
            _audio?.Play("click");
        }

        private void CloseMapSelectorModal(bool restorePause = true)
        {
            _showMapSelectorModal = false;
            _mapSelectorClosedThisFrame = true;
            _pointerTarget = null;
            _audio?.Play("click");
            bool goPause = restorePause && _mapSelectorReturnToPause;
            _mapSelectorReturnToPause = false;
            if (goPause)
            {
                SetPaused(true);
                _pauseFocusIdx = PauseItemMaps;
            }
        }

        private void HandleMapSelectorModalInput()
        {
            if (!_showMapSelectorModal) return;

            MapVariantDefinition[] maps = MapVariantCatalog.All;
            if (maps == null || maps.Length == 0)
            {
                CloseMapSelectorModal();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M) ||
                PadDown(PadButton.B) || PadDown(PadButton.Start))
            {
                CloseMapSelectorModal();
                return;
            }

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_mapSelectorPadRepeat > 0f)
                _mapSelectorPadRepeat = Mathf.Max(0f, _mapSelectorPadRepeat - udt);

            Vector2 stick = CrimsonGamepad.MoveVector;
            int navH = 0;
            int navV = 0;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || PadDown(PadButton.DpadLeft))
            {
                navH = -1;
                _mapSelectorPadRepeat = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || PadDown(PadButton.DpadRight))
            {
                navH = 1;
                _mapSelectorPadRepeat = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            {
                navV = -1;
                _mapSelectorPadRepeat = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || PadDown(PadButton.DpadDown))
            {
                navV = 1;
                _mapSelectorPadRepeat = 0.22f;
            }
            else
            {
                float ax = Mathf.Abs(stick.x);
                float ay = Mathf.Abs(stick.y);
                if (ax > 0.55f && ax >= ay)
                {
                    if (_mapSelectorPadRepeat <= 0f)
                    {
                        navH = stick.x > 0f ? 1 : -1;
                        _mapSelectorPadRepeat = 0.20f;
                    }
                }
                else if (ay > 0.55f && ay > ax)
                {
                    if (_mapSelectorPadRepeat <= 0f)
                    {
                        navV = stick.y > 0f ? -1 : 1;
                        _mapSelectorPadRepeat = 0.20f;
                    }
                }
                else
                {
                    _mapSelectorPadRepeat = 0f;
                }
            }

            if (navH != 0 || navV != 0)
            {
                const int cols = 2;
                int cur = Mathf.Clamp(_mapSelectorFocusIdx, 0, maps.Length - 1);
                int row = cur / cols;
                int col = cur % cols;
                int rows = Mathf.CeilToInt(maps.Length / (float)cols);
                if (navH != 0)
                    col = (col + navH + cols) % cols;
                if (navV != 0)
                    row = (row + navV + rows) % rows;
                int nextIdx = Mathf.Clamp(row * cols + col, 0, maps.Length - 1);
                _mapSelectorFocusIdx = nextIdx;
                _mapSelectorHoverLocked = true;
                _audio?.Play("click");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
            {
                int idx = Mathf.Clamp(_mapSelectorFocusIdx, 0, maps.Length - 1);
                ActivateMapSelection(maps[idx]);
            }
        }

        // Carte en cours deja gagnee : la choisir propose de la rejouer a zero
        private bool CanReplayActiveMap(MapVariantDefinition m)
        {
            return m != null && _state != null && _state.eternalNightAchieved
                && string.Equals(m.Id, GetActiveMap().Id, System.StringComparison.OrdinalIgnoreCase);
        }

        private void ActivateMapSelection(MapVariantDefinition m)
        {
            bool returnToPause = _mapSelectorReturnToPause;
            if (!CanReplayActiveMap(m))
            {
                SwitchMapVariant(m.Id, true);
                CloseMapSelectorModal(restorePause: false);
                return;
            }

            CloseMapSelectorModal(restorePause: false);
            OpenConfirm(
                CrimsonLoc.Pick6(
                    "Rejouer cette carte ?", "Replay this map?", "Volver a jugar este mapa?",
                    "Diese Karte neu spielen?", "Rigiocare questa mappa?", "Jogar este mapa de novo?"),
                CrimsonLoc.Pick6(
                    "Lancer une nouvelle partie sur cette carte ? Sang, Ameliorations, Roses et Reliques repartent a zero (tes recompenses et ton Armoire sont conservees).",
                    "Start a fresh run on this map? Blood, Upgrades, Roses and Relics reset to zero (your rewards and Wardrobe are kept).",
                    "Empezar una nueva partida en este mapa? Sangre, Mejoras, Rosas y Reliquias vuelven a cero (tus premios y Armario se conservan).",
                    "Neuen Lauf auf dieser Karte starten? Blut, Upgrades, Rosen und Relikte werden zuruckgesetzt (Belohnungen und Garderobe bleiben erhalten).",
                    "Avviare una nuova partita su questa mappa? Sangue, Potenziamenti, Rose e Reliquie tornano a zero (premi e Guardaroba restano salvati).",
                    "Iniciar uma nova partida neste mapa? Sangue, Melhorias, Rosas e Reliquias voltam a zero (recompensas e Guarda-Roupa sao mantidos)."),
                () =>
                {
                    ResetMapChallengeKeepRewards();
                    SaveGame(false);
                    ShowToast(CrimsonLoc.Pick(
                        "Nouvelle partie commencee !",
                        "New run started!",
                        "Partida reiniciada!"));
                },
                () => OpenMapSelectorModal(returnToPause),
                defaultCancel: true);
        }

        private void DrawMapQuickSwitcherPill()
        {
            if (!IsMapSwitcherAvailable()) return;
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive() || IsAscensionAnimActive() || IsMorganaIntroLocked()) return;

            MapVariantDefinition active = GetActiveMap();
            Rect r = GetMapQuickSwitcherRect();
            float hov = TrackHudHover("hud_map_switcher", r, !_paused && !_showConfirmModal && !_showMapSelectorModal && !_showWardrobeModal);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.90f + hov * 0.10f);
            GUI.Box(r, GUIContent.none, _panelStyle);

            // Colored accent strip on the left matching current map vibe
            GUI.color = new Color(active.AccentColor.r, active.AccentColor.g, active.AccentColor.b, 0.92f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);
            GUI.color = Color.white;

            float arrowW = 22f;
            Rect prevR = new Rect(r.x + 6f, r.y + 5f, arrowW, r.height - 10f);
            Rect nextR = new Rect(r.xMax - 6f - arrowW, r.y + 5f, arrowW, r.height - 10f);
            Rect midR = new Rect(prevR.xMax + 2f, r.y + 2f, nextR.x - prevR.xMax - 4f, r.height - 4f);

            if (GUI.Button(prevR, "<", _btnDarkStyle))
            {
                SwitchMapVariant(MapVariantCatalog.GetAdjacentId(active.Id, -1), true);
                SpawnHudBloodBurst(prevR, 4);
            }
            if (GUI.Button(nextR, ">", _btnDarkStyle))
            {
                SwitchMapVariant(MapVariantCatalog.GetAdjacentId(active.Id, 1), true);
                SpawnHudBloodBurst(nextR, 4);
            }

            if (GUI.Button(midR, GUIContent.none, GUIStyle.none))
            {
                OpenMapSelectorModal();
                SpawnHudBloodBurst(midR, 6);
            }

            int idx = MapVariantCatalog.GetIndex(active.Id) + 1;
            int total = MapVariantCatalog.All.Length;
            GUIStyle topLbl = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = active.AccentColor }
            };
            GUIStyle nameLbl = new GUIStyle(_smallStyle)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.LowerCenter,
                clipping = TextClipping.Clip,
                normal = { textColor = GameCatalog.Hex("#f5e6e8") }
            };

            string header = active.IsNgPlus
                ? $"{active.GetLocalizedNgPlusBadge()} [M]"
                : CrimsonLoc.Pick6($"HISTOIRE {idx}/{total} [M]", $"STORY {idx}/{total} [M]", $"HISTORIA {idx}/{total} [M]", $"STORY {idx}/{total} [M]", $"STORIA {idx}/{total} [M]", $"HISTORIA {idx}/{total} [M]");
            GUI.Label(new Rect(midR.x, midR.y + 1f, midR.width, 13f), header, topLbl);
            GUI.Label(new Rect(midR.x, midR.y + 12f, midR.width, 16f), active.GetLocalizedName(), nameLbl);

            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.55f, false);
            GUI.color = prev;
        }

        private void DrawMapSelectorModal()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.02f, 0.01f, 0.04f, 0.80f);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            MapVariantDefinition[] maps = MapVariantCatalog.All;
            MapVariantDefinition active = GetActiveMap();

            float w = Mathf.Min(700f, UiW - 28f);
            float h = Mathf.Min(500f, UiH - 28f);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            GUIStyle titleStyle = new GUIStyle(_titleStyle) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            string title = CrimsonLoc.Pick(
                "HISTOIRE PRINCIPALE & 3 CARTES EXTRA",
                "MAIN STORY & 3 EXTRA MAPS",
                "HISTORIA PRINCIPAL Y 3 MAPAS EXTRA");
            GUI.Label(new Rect(r.x + 18f, r.y + 12f, w - 36f, 28f), title, titleStyle);

            GUIStyle subStyle = new GUIStyle(_smallStyle) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            string sub = CrimsonLoc.Pick(
                "Vaincs Morgana puis brise ses 3 derniers sortileges (Fontaines, Piques, Soleil) pour debloquer tous les prix.",
                "Defeat Morgana then shatter her 3 lingering curses (Fountains, Spikes, Sun) to unlock every reward.",
                "Vence a Morgana y rompe sus 3 ultimos hechizos (Fuentes, Picos, Sol) para desbloquear todos los premios.");
            GUI.Label(new Rect(r.x + 18f, r.y + 39f, w - 36f, 20f), sub, subStyle);

            // Gold rule
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.35f);
            GUI.DrawTexture(new Rect(r.x + 24f, r.y + 62f, w - 48f, 1.5f), _whiteTex);
            GUI.color = Color.white;

            float padX = 22f;
            float gap = 12f;
            float gridTop = r.y + 74f;
            float footerH = 62f;
            float gridH = r.height - (gridTop - r.y) - footerH;
            float cardW = (w - padX * 2f - gap) * 0.5f;
            float cardH = (gridH - gap) * 0.5f;

            if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 mp = Event.current.mousePosition;
                if ((mp - _mapSelectorLastMousePos).sqrMagnitude >= 4f)
                {
                    _mapSelectorLastMousePos = mp;
                    _mapSelectorHoverLocked = false;
                }
            }

            for (int i = 0; i < maps.Length; i++)
            {
                MapVariantDefinition m = maps[i];
                int col = i % 2;
                int row = i / 2;
                Rect cardR = new Rect(
                    r.x + padX + col * (cardW + gap),
                    gridTop + row * (cardH + gap),
                    cardW,
                    cardH);

                if (!_usingGamepad && !_mapSelectorHoverLocked &&
                    Event.current != null && Event.current.type == EventType.Repaint &&
                    cardR.Contains(Event.current.mousePosition))
                {
                    _mapSelectorFocusIdx = i;
                }

                bool isCurrent = string.Equals(m.Id, active.Id, System.StringComparison.OrdinalIgnoreCase);
                bool isFocused = _mapSelectorFocusIdx == i;
                float cardHov = TrackHudHover("map_card_" + m.Id, cardR, true);

                GUI.Box(cardR, GUIContent.none, isCurrent ? _cardBuyStyle : _cardStyle);

                // Accent left border
                GUI.color = new Color(m.AccentColor.r, m.AccentColor.g, m.AccentColor.b, isCurrent ? 1f : 0.72f);
                GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 2f, 4f, cardR.height - 4f), _whiteTex);
                GUI.color = Color.white;

                // Mini tactical schematic preview on the right side of the card
                float prevW = Mathf.Clamp(cardW * 0.31f, 76f, 102f);
                float prevH = prevW * (WorldConfig.WorldH / WorldConfig.WorldW);
                Rect prevR = new Rect(cardR.xMax - prevW - 10f, cardR.y + 10f, prevW, prevH);
                DrawMapMiniSchematic(prevR, m);

                // Text column on left
                float tx = cardR.x + 12f;
                float tw = prevR.x - tx - 8f;

                GUIStyle cardTitle = new GUIStyle(_boldStyle)
                {
                    fontSize = 14,
                    wordWrap = true,
                    normal = { textColor = isCurrent ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f5e6e8") }
                };
                GUI.Label(new Rect(tx, cardR.y + 9f, tw, 34f), $"{i + 1}. {m.GetLocalizedName()}", cardTitle);

                bool mapCleared = IsMapCompleted(m);
                string clearedTag = mapCleared
                    ? CrimsonLoc.Pick("  [CONQUIS]", "  [CLEARED]", "  [COMPLETADO]")
                    : "";
                string badgeTxt = m.GetLocalizedNgPlusBadge() + clearedTag;

                GUIStyle vibeStyle = new GUIStyle(_keyStyle)
                {
                    fontSize = 10,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    normal = { textColor = mapCleared ? GameCatalog.Hex("#fde047") : (m.IsNgPlus ? GameCatalog.Hex("#f472b6") : m.AccentColor) }
                };
                GUI.Label(new Rect(tx, cardR.y + 44f, tw, 18f), badgeTxt, vibeStyle);

                GUIStyle descStyle = new GUIStyle(_smallStyle)
                {
                    fontSize = 10,
                    wordWrap = true,
                    normal = { textColor = new Color(0.92f, 0.86f, 0.90f, 0.96f) }
                };
                string featureTxt = !string.IsNullOrEmpty(m.GetLocalizedNgPlusFeature())
                    ? m.GetLocalizedNgPlusFeature()
                    : m.GetLocalizedTagline();
                float featureY = Mathf.Max(cardR.y + 62f, prevR.yMax + 4f);
                Rect btnR = new Rect(cardR.x + 12f, cardR.yMax - 33f, cardR.width - 24f, 25f);
                float featureH = Mathf.Max(18f, btnR.y - featureY - 3f);
                GUI.Label(new Rect(tx, featureY, cardR.width - 24f, featureH), featureTxt, descStyle);

                // Bottom action button / active pill
                string btnLbl = CanReplayActiveMap(m)
                    ? CrimsonLoc.Pick6("REJOUER CETTE CARTE", "REPLAY THIS MAP", "VOLVER A JUGAR",
                        "NEU SPIELEN", "RIGIOCA QUESTA MAPPA", "JOGAR DE NOVO")
                    : isCurrent
                    ? CrimsonLoc.Pick("CARTE ACTIVE (RECENTRER)", "ACTIVE MAP (RECENTER)", "MAPA ACTIVO (CENTRAR)")
                    : CrimsonLoc.Pick6("JOUER CETTE CARTE", "PLAY THIS MAP", "JUGAR ESTE MAPA",
                        "DIESE KARTE SPIELEN", "GIOCA QUESTA MAPPA", "JOGAR ESTE MAPA");

                if (DrawBloodyButton("map_pick_" + m.Id, btnR, btnLbl, isCurrent ? _btnGoldStyle : (isFocused ? _btnRedStyle : _btnDarkStyle)))
                {
                    _blockWorldMouseUntilRelease = true;
                    ActivateMapSelection(m);
                }

                // Allow clicking anywhere on the card body on MouseUp (prevents held LMB click-to-move leak)
                if (Event.current.type == EventType.MouseUp && Event.current.button == 0 &&
                    cardR.Contains(Event.current.mousePosition) && !btnR.Contains(Event.current.mousePosition))
                {
                    _blockWorldMouseUntilRelease = true;
                    ActivateMapSelection(m);
                    Event.current.Use();
                }

                if (isFocused) DrawPauseFocusFrame(cardR, true);
                if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * 0.45f, false);
            }

            // Close button (clean centered button — Map 1 is Main Story, Maps 2..4 are the 3 Extra Maps)
            {
                float closeW = 190f;
                Rect closeR = new Rect(r.x + (w - closeW) * 0.5f, r.yMax - 48f, closeW, 28f);
                string closeLbl = _usingGamepad
                    ? $"[{CrimsonGamepadLabels.CancelShort()}] " + T("FERMER")
                    : T("FERMER") + CrimsonLoc.Pick6(" [M / Echap]", " [M / Esc]", " [M / Esc]", " [M / Esc]", " [M / Esc]", " [M / Esc]");
                if (DrawBloodyButton("map_modal_close", closeR, closeLbl, _btnDarkStyle))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseMapSelectorModal(restorePause: true);
                }
            }

            string footer = _usingGamepad
                ? CrimsonLoc.Pick6(
                    $"[{CrimsonGamepadLabels.Confirm()}] Charger la carte   [{CrimsonGamepadLabels.Cancel()}] Fermer",
                    $"[{CrimsonGamepadLabels.Confirm()}] Load map   [{CrimsonGamepadLabels.Cancel()}] Close",
                    $"[{CrimsonGamepadLabels.Confirm()}] Cargar mapa   [{CrimsonGamepadLabels.Cancel()}] Cerrar",
                    $"[{CrimsonGamepadLabels.Confirm()}] Karte laden   [{CrimsonGamepadLabels.Cancel()}] Schliessen",
                    $"[{CrimsonGamepadLabels.Confirm()}] Carica mappa   [{CrimsonGamepadLabels.Cancel()}] Chiudi",
                    $"[{CrimsonGamepadLabels.Confirm()}] Carregar mapa   [{CrimsonGamepadLabels.Cancel()}] Fechar")
                : CrimsonLoc.Pick(
                    "Astuce : utilise aussi les fleches < > sous le chrono en haut a droite.",
                    "Tip: you can also use the < > arrows under the top-right timer.",
                    "Consejo: tambien puedes usar las flechas < > bajo el reloj arriba a la derecha.");
            GUI.Label(new Rect(r.x + 16f, r.yMax - 19f, w - 32f, 16f), footer,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 10 });

            GUI.color = prev;
        }

        private bool IsMapCompleted(MapVariantDefinition m)
        {
            if (_state == null || m == null) return false;
            switch (m.NgPlusScenario)
            {
                case NgPlusScenarioKind.HolyFountains: return _state.mapCloisterCompleted;
                case NgPlusScenarioKind.HunterSpikes: return _state.mapAlleysCompleted;
                case NgPlusScenarioKind.SolarRays: return _state.mapBallroomCompleted;
                default: return _state.vampireKingUnlocked || _state.gameCompletedOnce;
            }
        }

        private void DrawMapMiniSchematic(Rect r, MapVariantDefinition m)
        {
            Color prev = GUI.color;
            // Base terrain background
            GUI.color = new Color(
                Mathf.Clamp01(m.CameraBgColor.r + 0.06f),
                Mathf.Clamp01(m.CameraBgColor.g + 0.06f),
                Mathf.Clamp01(m.CameraBgColor.b + 0.08f),
                0.95f);
            GUI.DrawTexture(r, _whiteTex);

            float sx = r.width / WorldConfig.WorldW;
            float sy = r.height / WorldConfig.WorldH;

            // Major surfaces
            if (m.Surfaces != null)
            {
                for (int i = 0; i < m.Surfaces.Length; i++)
                {
                    MapSurfaceRect s = m.Surfaces[i];
                    if (s.SurfaceKind == "kerb_h" || s.SurfaceKind == "kerb_v") continue;
                    Color sc = s.SurfaceKind == "crimson_carpet"
                        ? new Color(0.75f, 0.12f, 0.25f, 0.72f)
                        : (s.SurfaceKind == "water_pond"
                            ? new Color(0.16f, 0.36f, 0.56f, 0.78f)
                            : new Color(0.45f, 0.40f, 0.50f, 0.36f));
                    GUI.color = sc;
                    float x0 = r.x + (s.Center.x - s.Size.x * 0.5f) * sx;
                    float y0 = r.yMax - (s.Center.y + s.Size.y * 0.5f) * sy;
                    GUI.DrawTexture(new Rect(x0, y0, s.Size.x * sx, s.Size.y * sy), _whiteTex);
                }
            }
            else if (m.UseClassicCrossLayout)
            {
                GUI.color = new Color(0.45f, 0.40f, 0.50f, 0.36f);
                GUI.DrawTexture(new Rect(r.x + r.width * 0.46f, r.y + 3f, r.width * 0.08f, r.height - 6f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x + 3f, r.y + r.height * 0.46f, r.width - 6f, r.height * 0.08f), _whiteTex);
            }

            // Rect obstacles
            if (m.RectObstacles != null)
            {
                for (int i = 0; i < m.RectObstacles.Length; i++)
                {
                    MapObstacleRect obs = m.RectObstacles[i];
                    if (!obs.DrawOnMinimap) continue;
                    GUI.color = obs.MinimapColor;
                    float ox = r.x + obs.Bounds.x * sx;
                    float oy = r.yMax - obs.Bounds.yMax * sy;
                    GUI.DrawTexture(new Rect(ox, oy, Mathf.Max(2f, obs.Bounds.width * sx), Mathf.Max(2f, obs.Bounds.height * sy)), _whiteTex);
                }
            }

            // Buildings
            if (m.Buildings != null)
            {
                for (int i = 0; i < m.Buildings.Length; i++)
                {
                    BuildingData b = m.Buildings[i];
                    GUI.color = new Color(
                        Mathf.Clamp01(b.RoofColor.r * 1.45f + 0.10f),
                        Mathf.Clamp01(b.RoofColor.g * 1.45f + 0.10f),
                        Mathf.Clamp01(b.RoofColor.b * 1.45f + 0.10f),
                        0.95f);
                    float bx = r.x + b.Bounds.x * sx;
                    float by = r.yMax - b.Bounds.yMax * sy;
                    GUI.DrawTexture(new Rect(bx, by, b.Bounds.width * sx, b.Bounds.height * sy), _whiteTex);
                }
            }

            // Altar crimson dot
            float ax = r.x + m.AltarPos.x * sx;
            float ay = r.yMax - m.AltarPos.y * sy;
            GUI.color = GameCatalog.Hex("#ff2a55");
            GUI.DrawTexture(new Rect(ax - 2.5f, ay - 2.5f, 5f, 5f), _whiteTex);

            // Thin frame
            GUI.color = new Color(m.AccentColor.r, m.AccentColor.g, m.AccentColor.b, 0.55f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), _whiteTex);
            GUI.color = prev;
        }
    }
}
