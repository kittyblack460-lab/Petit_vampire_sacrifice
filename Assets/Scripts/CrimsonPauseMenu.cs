using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Menu pause structure en sous-menus (Reprendre / Commandes / Options / Codex / Quitter).
    // Navigation fluide souris, clavier et manette. Zero emoji.
    public partial class CrimsonCampusManager
    {
        private const string PrefVolume = "cc_volume";
        private const string PrefLang = "cc_lang";
        private const string PrefResW = "cc_resw";
        private const string PrefResH = "cc_resh";
        private const string PrefFull = "cc_full";

        private static readonly string[] LanguageNames = { "Francais", "English", "Espanol" };

        private enum PausePage
        {
            Main = 0,
            Pacts = 1,
            Controls = 2,
            Options = 3,
            Codex = 4
        }

        private bool _paused;
        private PausePage _pausePage = PausePage.Main;
        private int _pauseFocusIdx;
        private float _pausePadRepeatV;
        private float _pausePadRepeatH;

        private float _masterVolume = 1f;
        private int _language;                  // 0 = FR, 1 = EN, 2 = ES
        private bool _fullscreen = true;
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private int _resIndex;

        // Traductions centralisees dans CrimsonLoc
        private string T(string fr)
        {
            return CrimsonLoc.T(fr);
        }

        private void InitSettings()
        {
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolume, 1f));
            _language = Mathf.Clamp(PlayerPrefs.GetInt(PrefLang, 0), 0, LanguageNames.Length - 1);
            CrimsonLoc.SetLanguage(_language);
            _fullscreen = PlayerPrefs.GetInt(PrefFull, Screen.fullScreen ? 1 : 0) == 1;
            AudioListener.volume = _masterVolume;

            BuildResolutionList();
            int w = PlayerPrefs.GetInt(PrefResW, Screen.width);
            int h = PlayerPrefs.GetInt(PrefResH, Screen.height);
            _resIndex = FindResolution(w, h);
            if (PlayerPrefs.HasKey(PrefResW)) ApplyResolution();
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width < 800 || r.height < 480) continue;
                Vector2Int v = new Vector2Int(r.width, r.height);
                if (!_resolutions.Contains(v)) _resolutions.Add(v);
            }
            Vector2Int cur = new Vector2Int(Screen.width, Screen.height);
            if (!_resolutions.Contains(cur)) _resolutions.Add(cur);
            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private int FindResolution(int w, int h)
        {
            for (int i = 0; i < _resolutions.Count; i++)
                if (_resolutions[i].x == w && _resolutions[i].y == h) return i;
            return Mathf.Max(0, _resolutions.Count - 1);
        }

        private void ApplyResolution()
        {
            if (_resolutions.Count == 0) return;
            Vector2Int r = _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)];
            Screen.SetResolution(r.x, r.y, _fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            PlayerPrefs.SetInt(PrefResW, r.x);
            PlayerPrefs.SetInt(PrefResH, r.y);
            PlayerPrefs.SetInt(PrefFull, _fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SetPaused(bool p)
        {
            _paused = p;
            _pausePage = PausePage.Main;
            _pauseFocusIdx = 0;
            _pausePadRepeatV = 0f;
            _pausePadRepeatH = 0f;
            if (!p) PlayerPrefs.Save();
        }

        private int GetPausePageItemCount()
        {
            switch (_pausePage)
            {
                case PausePage.Main: return 7;
                case PausePage.Pacts: return 4;
                case PausePage.Controls: return 2;
                case PausePage.Options: return 7;
                case PausePage.Codex: return 1;
                default: return 1;
            }
        }

        private void HandlePauseInput()
        {
            if (_isDead || _showConfirmModal || _modalClosedThisFrame) return;

            bool toggleKey = Input.GetKeyDown(KeyCode.P) || PadDown(PadButton.Start);
            bool escOrBack = Input.GetKeyDown(KeyCode.Escape) || (_paused && PadDown(PadButton.B));

            if (!_paused)
            {
                if (_drawerOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    CloseDrawerAndMerchant();
                    return;
                }
                if (toggleKey || escOrBack) SetPaused(true);
                return;
            }

            if (toggleKey)
            {
                SetPaused(false);
                return;
            }

            if (escOrBack)
            {
                if (_pausePage != PausePage.Main)
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 0;
                }
                else
                {
                    SetPaused(false);
                }
                return;
            }

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_pausePadRepeatV > 0f) _pausePadRepeatV = Mathf.Max(0f, _pausePadRepeatV - udt);
            if (_pausePadRepeatH > 0f) _pausePadRepeatH = Mathf.Max(0f, _pausePadRepeatH - udt);

            int itemCount = GetPausePageItemCount();
            Vector2 padMove = CrimsonGamepad.MoveVector;

            int navV = 0;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            {
                navV = -1;
                _pausePadRepeatV = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || PadDown(PadButton.DpadDown))
            {
                navV = 1;
                _pausePadRepeatV = 0.22f;
            }
            else
            {
                float av = padMove.y;
                if (Mathf.Abs(av) > 0.55f)
                {
                    if (_pausePadRepeatV <= 0f)
                    {
                        navV = av > 0f ? -1 : 1;
                        _pausePadRepeatV = 0.20f;
                    }
                }
                else _pausePadRepeatV = 0f;
            }

            if (navV != 0 && itemCount > 0)
            {
                _pauseFocusIdx = (_pauseFocusIdx + navV + itemCount) % itemCount;
            }

            int navH = 0;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || PadDown(PadButton.DpadLeft))
            {
                navH = -1;
                _pausePadRepeatH = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || PadDown(PadButton.DpadRight))
            {
                navH = 1;
                _pausePadRepeatH = 0.22f;
            }
            else
            {
                float ah = padMove.x;
                if (Mathf.Abs(ah) > 0.55f)
                {
                    if (_pausePadRepeatH <= 0f)
                    {
                        navH = ah > 0f ? 1 : -1;
                        _pausePadRepeatH = 0.20f;
                    }
                }
                else _pausePadRepeatH = 0f;
            }

            if (navH != 0 && _pausePage == PausePage.Options)
            {
                AdjustOptionByStep(_pauseFocusIdx, navH);
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
            {
                ActivateFocusedPauseItem();
            }
        }

        private void AdjustOptionByStep(int idx, int dir)
        {
            if (idx == 0)
            {
                _masterVolume = Mathf.Clamp01(Mathf.Round((_masterVolume + dir * 0.1f) * 10f) / 10f);
                AudioListener.volume = _masterVolume;
                PlayerPrefs.SetFloat(PrefVolume, _masterVolume);
            }
            else if (idx == 1 && _state != null)
            {
                _state.soundOn = !_state.soundOn;
                if (_audio != null) _audio.SoundEnabled = _state.soundOn;
                SaveGame(false);
            }
            else if (idx == 2 && _resolutions.Count > 0)
            {
                _resIndex = (_resIndex + dir + _resolutions.Count) % _resolutions.Count;
                ApplyResolution();
            }
            else if (idx == 3)
            {
                _fullscreen = !_fullscreen;
                ApplyResolution();
            }
            else if (idx == 4)
            {
                _language = (_language + dir + LanguageNames.Length) % LanguageNames.Length;
                CrimsonLoc.SetLanguage(_language);
            }
        }

        private void ActivateFocusedPauseItem()
        {
            if (_pausePage == PausePage.Main)
            {
                switch (_pauseFocusIdx)
                {
                    case 0: SetPaused(false); break;
                    case 1: TriggerRestartRunFromPause(); break;
                    case 2: _pausePage = PausePage.Pacts; _pauseFocusIdx = 0; break;
                    case 3: _pausePage = PausePage.Controls; _pauseFocusIdx = 0; break;
                    case 4: _pausePage = PausePage.Options; _pauseFocusIdx = 0; break;
                    case 5: _pausePage = PausePage.Codex; _pauseFocusIdx = 0; break;
                    case 6: TriggerQuitConfirm(); break;
                }
            }
            else if (_pausePage == PausePage.Pacts)
            {
                if (_pauseFocusIdx >= 0 && _pauseFocusIdx < BloodPactCatalog.Length)
                    ToggleBloodPact(BloodPactCatalog[_pauseFocusIdx].Flag);
                else
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 1;
                }
            }
            else if (_pausePage == PausePage.Controls)
            {
                if (_pauseFocusIdx == 0)
                {
                    SetPaused(false);
                    RestartTutorial();
                }
                else
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 2;
                }
            }
            else if (_pausePage == PausePage.Options)
            {
                if (_pauseFocusIdx >= 1 && _pauseFocusIdx <= 4) AdjustOptionByStep(_pauseFocusIdx, 1);
                else if (_pauseFocusIdx == 5) TriggerEraseConfirm();
                else if (_pauseFocusIdx == 6) { _pausePage = PausePage.Main; _pauseFocusIdx = 3; }
            }
            else if (_pausePage == PausePage.Codex)
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 4;
            }
        }

        private void TriggerRestartRunFromPause()
        {
            if (_isDead) return;
            SetPaused(false);
            ResetRunKeepMeta();
            SaveGame(false);
            ShowToast(CrimsonLoc.Pick(
                "Nouvelle partie commencee !",
                "New run started!",
                "Partida reiniciada!"));
        }

        private void TriggerEraseConfirm()
        {
            SetPaused(false);
            OpenConfirm(
                T("Reinitialiser ?"),
                T("Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?"),
                () =>
                {
                    ResetEverythingInternal();
                    ShowToast(T("Partie reinitialisee."));
                });
        }

        private void TriggerQuitConfirm()
        {
            SetPaused(false);
            OpenConfirm(
                T("Quitter le jeu ?"),
                T("Ta progression est sauvegardee automatiquement."),
                () =>
                {
                    SaveGame(false);
                    Application.Quit();
                });
        }

        private void DrawPauseFocusFrame(Rect r, bool focused)
        {
            if (!focused) return;
            Color prev = GUI.color;
            float p = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
            GUI.color = new Color(0.92f, 0.78f, 0.80f, p * 0.88f);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x - 2f, r.yMax, r.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, 2f, r.height + 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax, r.y - 2f, 2f, r.height + 4f), _whiteTex);
            GUI.color = prev;
        }

        private bool DrawPauseMenuButton(string id, Rect r, string label, GUIStyle style, int focusIndex)
        {
            if (Event.current != null && Event.current.type == EventType.Repaint && r.Contains(Event.current.mousePosition))
                _pauseFocusIdx = focusIndex;

            bool clicked = DrawBloodyButton(id, r, label, style);
            DrawPauseFocusFrame(r, _pauseFocusIdx == focusIndex);
            return clicked;
        }

        private void DrawPauseMenu()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.76f);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float maxW = UiW - 32f;
            float maxH = UiH - 32f;
            float w = Mathf.Min(
                _pausePage == PausePage.Main ? 400f : (_pausePage == PausePage.Controls ? 710f : 530f),
                maxW);
            float h = Mathf.Min(
                _pausePage == PausePage.Main ? 454f : (_pausePage == PausePage.Controls ? 452f : (_pausePage == PausePage.Options ? 430f : (_pausePage == PausePage.Pacts ? 426f : 464f))),
                maxH);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            GUIStyle titleStyle = new GUIStyle(_titleStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            string pageTitle = _pausePage == PausePage.Main ? T("PAUSE")
                : (_pausePage == PausePage.Pacts ? T("PACTES DE SANG")
                : (_pausePage == PausePage.Controls ? T("COMMANDES")
                : (_pausePage == PausePage.Options ? T("OPTIONS") : T("CODEX"))));
            GUI.Label(new Rect(r.x + 16f, r.y + 12f, w - 32f, 30f), pageTitle, titleStyle);

            // Filet dore discret sous le titre
            Color prev = GUI.color;
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.35f);
            GUI.DrawTexture(new Rect(r.x + 24f, r.y + 46f, w - 48f, 1.5f), _whiteTex);
            GUI.color = prev;

            if (_pausePage == PausePage.Main)
                DrawPauseMainPage(r);
            else if (_pausePage == PausePage.Pacts)
                DrawPausePactsPage(r);
            else if (_pausePage == PausePage.Controls)
                DrawPauseControlsPage(r);
            else if (_pausePage == PausePage.Options)
                DrawPauseOptionsPage(r);
            else
                DrawPauseCodexPage(r);

            // Pied de page discret
            string footer = _usingGamepad
                ? T("[A] Valider   [B] Retour   [START] Reprendre")
                : T("Echap / P : reprendre");
            GUI.Label(new Rect(r.x + 16f, r.yMax - 22f, w - 32f, 18f), footer,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
        }

        private void DrawPauseMainPage(Rect r)
        {
            float bx = r.x + 44f;
            float bw = r.width - 88f;
            float y = r.y + 60f;
            float bh = 38f;
            float gap = 9f;

            if (DrawPauseMenuButton("pm_resume", new Rect(bx, y, bw, bh), T("REPRENDRE"), _pauseFocusIdx == 0 ? _btnRedStyle : _btnDarkStyle, 0))
                SetPaused(false);
            y += bh + gap;

            string restartLbl = CrimsonLoc.Pick("RECOMMENCER PARTIE", "RESTART RUN", "REINICIAR PARTIDA");
            Rect restartRect = new Rect(bx, y, bw, bh);
            if (!_isDead)
            {
                if (DrawPauseMenuButton("pm_restart_run", restartRect, restartLbl, _pauseFocusIdx == 1 ? _btnRedStyle : _btnDarkStyle, 1))
                    TriggerRestartRunFromPause();
            }
            else
            {
                Color prevR = GUI.color;
                GUI.color = new Color(0.55f, 0.48f, 0.56f, 0.42f);
                GUI.Box(restartRect, restartLbl, _btnDarkStyle);
                GUI.color = prevR;
            }
            y += bh + gap;

            int pactPct = _state != null ? CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts) : 0;
            string pactBtnLbl = pactPct > 0 ? $"{T("PACTES DE SANG")} (+{pactPct}%)" : T("PACTES DE SANG");
            GUIStyle pactBtnStyle = _pauseFocusIdx == 2 ? _btnRedStyle : (pactPct > 0 ? _btnGoldStyle : _btnDarkStyle);
            if (DrawPauseMenuButton("pm_pacts", new Rect(bx, y, bw, bh), pactBtnLbl, pactBtnStyle, 2))
            {
                _pausePage = PausePage.Pacts;
                _pauseFocusIdx = 0;
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_controls", new Rect(bx, y, bw, bh), T("COMMANDES"), _pauseFocusIdx == 3 ? _btnRedStyle : _btnDarkStyle, 3))
            {
                _pausePage = PausePage.Controls;
                _pauseFocusIdx = 0;
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_options", new Rect(bx, y, bw, bh), T("OPTIONS"), _pauseFocusIdx == 4 ? _btnRedStyle : _btnDarkStyle, 4))
            {
                _pausePage = PausePage.Options;
                _pauseFocusIdx = 0;
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_codex", new Rect(bx, y, bw, bh), T("CODEX"), _pauseFocusIdx == 5 ? _btnRedStyle : _btnDarkStyle, 5))
            {
                _pausePage = PausePage.Codex;
                _pauseFocusIdx = 0;
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_quit", new Rect(bx, y, bw, bh), T("QUITTER"), _pauseFocusIdx == 6 ? _btnRedStyle : _btnDarkStyle, 6))
                TriggerQuitConfirm();
        }

        private void DrawPausePactsPage(Rect r)
        {
            float x = r.x + 22f;
            float w = r.width - 44f;
            float y = r.y + 56f;
            bool liveEdit = CanEditActiveRunPacts();
            int activePct = _state != null ? CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts) : 0;
            int pendingPct = _state != null ? CrimsonBalance.CalcBloodPactBonusPct(_state.pendingBloodPacts) : 0;

            Color prev = GUI.color;
            Rect hdrR = new Rect(x, y, w, 40f);
            GUI.Box(hdrR, GUIContent.none, _cardBuyStyle);
            GUI.color = GameCatalog.Hex("#f2cc72");
            string hdrLine = liveEdit
                ? CrimsonLoc.Pick($"Bonus actif : +{activePct}% Roses Eternelles (debut de run : immediat)", $"Active bonus: +{activePct}% Eternal Roses (run start: immediate)", $"Bono activo: +{activePct}% Rosas Eternas (inicio: inmediato)")
                : CrimsonLoc.Pick($"Actif : +{activePct}%  |  Prochaine run : +{pendingPct}% Roses", $"Active: +{activePct}%  |  Next run: +{pendingPct}% Roses", $"Activo: +{activePct}%  |  Proxima partida: +{pendingPct}% Rosas");
            GUI.Label(new Rect(hdrR.x + 12f, hdrR.y + 9f, hdrR.width - 24f, 22f), hdrLine, _centerBoldStyle);
            GUI.color = prev;
            y += 48f;

            for (int i = 0; i < BloodPactCatalog.Length; i++)
            {
                BloodPactDef p = BloodPactCatalog[i];
                bool on = _state != null && CrimsonBalance.HasPendingPact(_state, p.Flag);
                Rect rowR = new Rect(x, y, w, 66f);
                GUI.Box(rowR, GUIContent.none, on ? _cardBuyStyle : _cardStyle);
                DrawPauseFocusFrame(rowR, _pauseFocusIdx == i);

                Texture2D ic = PixelSpriteFactory.GetUiIcon(p.IconKey);
                if (ic != null) GUI.DrawTexture(new Rect(rowR.x + 10f, rowR.y + 20f, 24f, 24f), ic);

                GUI.color = on ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#f5e6e8");
                string title = CrimsonLoc.Pick(p.NameFr, p.NameEn, p.NameEs) + $"  (+{p.BonusPct}% " + T("Roses") + ")";
                GUI.Label(new Rect(rowR.x + 42f, rowR.y + 8f, rowR.width - 148f, 20f), title, _boldStyle);
                GUI.color = GameCatalog.Hex("#dfd0d8");
                GUI.Label(new Rect(rowR.x + 42f, rowR.y + 28f, rowR.width - 148f, 32f), CrimsonLoc.Pick(p.DescFr, p.DescEn, p.DescEs), _smallStyle);
                GUI.color = prev;

                string btnLbl = on ? T("ACTIF") : CrimsonLoc.Pick("ACTIVER", "ENABLE", "ACTIVAR");
                if (DrawPauseMenuButton("pp_pact_" + i, new Rect(rowR.xMax - 98f, rowR.y + 16f, 88f, 34f), btnLbl, on ? _btnRedStyle : _btnDarkStyle, i))
                    ToggleBloodPact(p.Flag);

                y += 74f;
            }

            if (DrawPauseMenuButton("pp_back", new Rect(r.x + (r.width - 180f) * 0.5f, r.yMax - 64f, 180f, 34f), T("RETOUR"), _btnDarkStyle, BloodPactCatalog.Length))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 1;
            }
        }

        private void DrawPauseControlsPage(Rect r)
        {
            float x = r.x + 18f;
            float w = r.width - 36f;
            float y = r.y + 54f;

            Color prev = GUI.color;
            // Statut live de detection manette
            Rect padBox = new Rect(x, y, w, 24f);
            GUI.Box(padBox, GUIContent.none, _cardStyle);
            string padStatus = CrimsonGamepad.IsConnected
                ? CrimsonLoc.Pick(
                    $"Manette detectee : {CrimsonGamepad.ConnectedName}" + (CrimsonGamepad.UsingNativeMacGC ? " (macOS)" : "") + "  —  Appuie sur une touche pour la tester",
                    $"Controller detected: {CrimsonGamepad.ConnectedName}" + (CrimsonGamepad.UsingNativeMacGC ? " (macOS)" : "") + "  —  Press any button to test",
                    $"Mando detectado: {CrimsonGamepad.ConnectedName}" + (CrimsonGamepad.UsingNativeMacGC ? " (macOS)" : "") + "  —  Pulsa un boton para probarlo")
                : CrimsonLoc.Pick(
                    "Aucune manette detectee (Xbox / PS / Switch / MFi)  —  Branche ou appaire une manette",
                    "No controller detected (Xbox / PS / Switch / MFi)  —  Plug in or pair a controller",
                    "Ningun mando detectado (Xbox / PS / Switch / MFi)  —  Conecta o empareja un mando");
            GUI.color = CrimsonGamepad.IsConnected ? GameCatalog.Hex("#86efac") : GameCatalog.Hex("#bfa3b3");
            GUI.Label(new Rect(padBox.x + 10f, padBox.y + 2f, padBox.width - 20f, 20f), padStatus, _smallStyle);
            GUI.color = prev;

            // Schema manette style SVG avec touches et actions affichees directement dessus
            float diagTop = y + 30f;
            float btnY = r.yMax - 64f;
            Rect diagramArea = new Rect(x, diagTop, w, Mathf.Max(220f, btnY - diagTop - 8f));
            GamepadVectorDiagram.DrawControlsDiagram(
                diagramArea,
                _whiteTex,
                _cardStyle,
                _boldStyle,
                _smallStyle,
                IsDashUnlocked(),
                BatDashUnlockCost,
                IsCharmPulseUnlocked(),
                CharmPulseUnlockCost);

            float halfW = (w - 12f) * 0.5f;
            if (DrawPauseMenuButton("pc_tuto", new Rect(x, btnY, halfW, 34f), T("REJOUER LE TUTORIEL"), _btnPurpleStyle, 0))
            {
                SetPaused(false);
                RestartTutorial();
            }
            if (DrawPauseMenuButton("pc_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnDarkStyle, 1))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 2;
            }
        }

        private void DrawPauseOptionsPage(Rect r)
        {
            float x = r.x + 24f;
            float lw = 128f;
            float cx = x + lw;
            float cw = r.width - 48f - lw;
            float y = r.y + 60f;
            float stepY = 44f;

            // 0. Volume
            Rect volRow = new Rect(x - 4f, y - 2f, r.width - 40f, 34f);
            DrawPauseFocusFrame(volRow, _pauseFocusIdx == 0);
            GUI.Label(new Rect(x, y, lw, 28f), T("Volume"), _boldStyle);
            float nv = GUI.HorizontalSlider(new Rect(cx, y + 8f, cw - 48f, 20f), _masterVolume, 0f, 1f);
            GUI.Label(new Rect(cx + cw - 42f, y, 42f, 28f), Mathf.RoundToInt(nv * 100f) + "%", _boldStyle);
            if (!Mathf.Approximately(nv, _masterVolume))
            {
                _pauseFocusIdx = 0;
                _masterVolume = nv;
                AudioListener.volume = nv;
                PlayerPrefs.SetFloat(PrefVolume, nv);
            }

            // 1. Son actif / muet
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("SON"), _boldStyle);
            bool soundOn = _state == null || _state.soundOn;
            if (DrawPauseMenuButton("po_sound", new Rect(cx, y, 108f, 30f), soundOn ? T("OUI") : T("MUET"), soundOn ? _btnRedStyle : _btnDarkStyle, 1))
            {
                if (_state != null)
                {
                    _state.soundOn = !_state.soundOn;
                    if (_audio != null) _audio.SoundEnabled = _state.soundOn;
                    SaveGame(false);
                }
            }

            // 2. Resolution
            y += stepY;
            Rect resRow = new Rect(x - 4f, y - 2f, r.width - 40f, 34f);
            DrawPauseFocusFrame(resRow, _pauseFocusIdx == 2);
            GUI.Label(new Rect(x, y, lw, 28f), T("Resolution"), _boldStyle);
            if (DrawBloodyButton("pause_res_prev", new Rect(cx, y, 32f, 30f), "<", _btnDarkStyle) && _resolutions.Count > 0)
            {
                _pauseFocusIdx = 2;
                _resIndex = (_resIndex - 1 + _resolutions.Count) % _resolutions.Count;
                ApplyResolution();
            }
            Vector2Int cur = _resolutions.Count > 0 ? _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)] : new Vector2Int(Screen.width, Screen.height);
            GUI.Label(new Rect(cx + 32f, y, cw - 64f, 30f), cur.x + " x " + cur.y, _centerBoldStyle);
            if (DrawBloodyButton("pause_res_next", new Rect(cx + cw - 32f, y, 32f, 30f), ">", _btnDarkStyle) && _resolutions.Count > 0)
            {
                _pauseFocusIdx = 2;
                _resIndex = (_resIndex + 1) % _resolutions.Count;
                ApplyResolution();
            }

            // 3. Plein ecran
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("Plein ecran"), _boldStyle);
            if (DrawPauseMenuButton("pause_full", new Rect(cx, y, 108f, 30f), _fullscreen ? T("OUI") : T("NON"), _fullscreen ? _btnRedStyle : _btnDarkStyle, 3))
            {
                _fullscreen = !_fullscreen;
                ApplyResolution();
            }

            // 4. Langue
            y += stepY;
            Rect langRow = new Rect(x - 4f, y - 2f, r.width - 40f, 34f);
            DrawPauseFocusFrame(langRow, _pauseFocusIdx == 4);
            GUI.Label(new Rect(x, y, lw, 28f), T("Langue"), _boldStyle);
            float bw = (cw - 8f) / LanguageNames.Length;
            for (int i = 0; i < LanguageNames.Length; i++)
            {
                if (DrawBloodyButton("pause_lang_" + i, new Rect(cx + i * (bw + 4f), y, bw, 30f), LanguageNames[i], _language == i ? _btnRedStyle : _btnDarkStyle))
                {
                    _pauseFocusIdx = 4;
                    _language = i;
                    CrimsonLoc.SetLanguage(i);
                }
            }

            // 5 & 6. Effacer progression + Retour
            float btnY = r.yMax - 68f;
            float totalW = r.width - 48f;
            float halfW = (totalW - 12f) * 0.5f;
            if (DrawPauseMenuButton("pause_erase", new Rect(x, btnY, halfW, 34f), T("EFFACER PROGRESSION"), _btnDarkStyle, 5))
                TriggerEraseConfirm();

            if (DrawPauseMenuButton("po_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnRedStyle, 6))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 3;
            }
        }

        private static readonly string[,] CodexEntries =
        {
            { "blood",        "Les 3 Monnaies",  "Sang (Boutique/Lune) | Charme (etudiantes) | Roses (Reliques perm.)" },
            { "altar",        "Autel Cramoisi",  "Sacrifice +50% Sang (ennemis accelerent)  |  Ascension +10% Roses" },
            { "hunter",       "Inquisition",     "Chasseur, Limier (disperse meute), Exorciste (eau benite), Battues" },
            { "wolf",         "Loup-Garou",      "Attire par trop de Sang  |  Enrage sous Lune de Sang (+12%)" },
            { "moon",         "Lune de Sang",    "Jauge pleine  |  x2 Sang & Vitesse (18s), Loups en frenesie" },
            { "sun",          "Nuit & Soleils",  "Minuit->Pre-Aube accelere attaques | Projecteurs +Chasseur" },
            { "pact",         "Pactes de Sang",  "Malus volontaires en debut de run : +25% a +100% Roses" }
        };

        private void DrawPauseCodexPage(Rect r)
        {
            float x = r.x + 22f;
            float w = r.width - 44f;
            float y = r.y + 60f;
            Color prev = GUI.color;

            for (int i = 0; i < CodexEntries.GetLength(0); i++)
            {
                Rect rowR = new Rect(x, y, w, 42f);
                GUI.Box(rowR, GUIContent.none, _cardStyle);

                Texture2D ic = ResolveProgressionIcon(CodexEntries[i, 0]);
                if (ic != null) GUI.DrawTexture(new Rect(x + 10f, y + 9f, 24f, 24f), ic);

                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(x + 42f, y + 3f, w - 50f, 18f), T(CodexEntries[i, 1]), _boldStyle);
                GUI.color = GameCatalog.Hex("#e6d2da");
                GUI.Label(new Rect(x + 42f, y + 21f, w - 50f, 18f), T(CodexEntries[i, 2]), _smallStyle);
                GUI.color = prev;
                y += 46f;
            }

            if (DrawPauseMenuButton("px_back", new Rect(r.x + (r.width - 180f) * 0.5f, r.yMax - 68f, 180f, 34f), T("RETOUR"), _btnRedStyle, 0))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 4;
            }
        }
    }
}
