using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Mode trailer : le jeu seul a l'image, pour filmer l'ecran. Rien n'est enregistre dans la sauvegarde.
    /// Cameras : CrimsonCampusManager.TrailerCamera.cs.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float TrailerHelpSec = 3f;
        private const float TrailerPadHoldSec = 0.6f;
        private const float TrailerSlowScale = 0.5f;

        private bool _trailerOn;
        private bool _trailerSlow;
        private bool _trailerHideDangers;
        private bool _trailerApplied;       // des reperes du monde sont caches en ce moment
        private float _trailerHelpLeft;
        private float _trailerTimeScale = 1f;
        private float _trailerPadUpHeld;
        private float _trailerPadDownHeld;
        private bool _trailerPadUpDone;
        private bool _trailerPadDownDone;
        private readonly List<Renderer> _trailerHidden = new List<Renderer>(128);
        private static readonly System.Predicate<Renderer> TrailerGone = r => r == null;

        /// <summary>Le tutoriel guide par l'affichage : il faut l'avoir fini.</summary>
        private bool CanUseTrailerMode() => _state != null && !IsTutorialActive() && !_onLandingScreen;

        /// <summary>
        /// Vrai quand l'interface est cachee. Des qu'un menu s'ouvre ou qu'une scene attend le joueur,
        /// l'interface et la camera habituelles reviennent, puis le mode reprend tout seul.
        /// </summary>
        private bool IsTrailerView() => _trailerOn && IsTrailerPlayTime();

        private bool IsTrailerPlayTime()
        {
            return !_isDead && !_paused && !_drawerOpen && _drawerAnimT <= 0.005f
                && !_showConfirmModal && !_showMapSelectorModal && !_showWardrobeModal && !_showVictoryOverlay
                && !_onSplashScreen && !_onStoryScreen && !_onLandingScreen
                && !IsVictorySequenceActive() && !IsMorganaIntroLocked()
                && !IsMorganaIceHoldActive() && !IsMorganaOpeningVisitBlocking();
        }

        /// <summary>Temps reel de l'image, meme au ralenti ; reste regulier quand le jeu est filme image par image.</summary>
        private static float TrailerDt() => Mathf.Min(0.06f, Time.deltaTime / Mathf.Max(0.02f, Time.timeScale));

        private void StartTrailerMode()
        {
            if (_trailerOn || !CanUseTrailerMode()) return;
            _trailerOn = true;
            _trailerSlow = _trailerHideDangers = false;
            _trailerTimeScale = 1f;
            _trailerHelpLeft = TrailerHelpSec;
            _toasts.Clear();
            TrailerSyncCamera();
            TrailerFollow();
            _audio?.Play("click");
        }

        /// <summary>glide : la camera revient en douceur sur le vampire. Sans lui, le mode est coupe net (mort, titre, nouvelle partie).</summary>
        private void StopTrailerMode(bool glide)
        {
            if (!glide) _trailerReturnLeft = 0f;
            if (!_trailerOn) return;
            _trailerOn = false;
            _trailerSlow = false;
            _trailerTimeScale = 1f;
            _trailerHelpLeft = 0f;
            if (glide) BeginTrailerReturn();
            ShowTrailerHiddenRenderers();
        }

        /// <summary>Ralenti doux du mode trailer : tout le jeu ralentit ensemble, vampire et ennemis compris.</summary>
        private float GetTrailerTimeScale()
        {
            if (!_trailerOn) return 1f;
            // Duel et boss : une partie de leurs attaques suit le temps reel, les ralentir changerait la difficulte
            bool slow = _trailerSlow && IsTrailerPlayTime() && !IsMorganaDuelActive() && !_bossActive;
            _trailerTimeScale = Mathf.MoveTowards(_trailerTimeScale, slow ? TrailerSlowScale : 1f, Mathf.Min(0.06f, Time.unscaledDeltaTime) * 1.2f);
            return _trailerTimeScale;
        }

        private void LateUpdateTrailer()
        {
            if (_trailerOn && (_isDead || _onLandingScreen || _onSplashScreen || IsVictorySequenceActive())) StopTrailerMode(false);
            ReadTrailerInput();

            bool view = IsTrailerView();
            if (_trailerApplied && !view)
            {
                ShowTrailerHiddenRenderers();
            }
            if (!view) return;
            _trailerApplied = true;
            if (_trailerHelpLeft > 0f) _trailerHelpLeft = Mathf.Max(0f, _trailerHelpLeft - TrailerDt());
            HideTrailerWorldMarks();
        }

        // =====================================================================
        // TOUCHES : T mode, V camera, G ralenti, H dangers. Manette : croix haut (maintenir), croix bas
        // =====================================================================
        private void ReadTrailerInput()
        {
            if (_isQuitting || !IsTrailerPlayTime() || !CanUseTrailerMode())
            {
                _trailerPadUpHeld = _trailerPadDownHeld = 0f;
                _trailerPadUpDone = _trailerPadDownDone = true; // une croix encore tenue en sortant d'un menu ne compte pas
                return;
            }

            bool toggle = Input.GetKeyDown(KeyCode.T);
            if (!PadHeld(PadButton.DpadUp)) { _trailerPadUpHeld = 0f; _trailerPadUpDone = false; }
            else if (!_trailerPadUpDone && (_trailerPadUpHeld += TrailerDt()) >= TrailerPadHoldSec) { _trailerPadUpDone = true; toggle = true; }
            if (toggle)
            {
                if (_trailerOn) StopTrailerMode(true);
                else StartTrailerMode();
                return;
            }
            if (!_trailerOn) return;

            bool next = Input.GetKeyDown(KeyCode.V);
            if (PadHeld(PadButton.DpadDown))
            {
                if (!_trailerPadDownDone && (_trailerPadDownHeld += TrailerDt()) >= TrailerPadHoldSec)
                {
                    _trailerPadDownDone = true;
                    _trailerSlow = !_trailerSlow;
                }
            }
            else
            {
                if (_trailerPadDownHeld > 0f && !_trailerPadDownDone) next = true; // appui court
                _trailerPadDownHeld = 0f;
                _trailerPadDownDone = false;
            }
            if (next) TrailerNextShot();
            if (Input.GetKeyDown(KeyCode.G)) _trailerSlow = !_trailerSlow;
            if (Input.GetKeyDown(KeyCode.H))
            {
                _trailerHideDangers = !_trailerHideDangers;
                ShowTrailerHiddenRenderers(); // recaches ce qui doit l'etre dans la meme image
            }
        }

        // =====================================================================
        // REPERES DU MONDE : l'interface dessinee dans OnGUI est coupee a part
        // =====================================================================
        private void HideTrailerMark(Renderer r)
        {
            if (ReferenceEquals(r, null) || r == null || r.forceRenderingOff) return;
            r.forceRenderingOff = true; // sans toucher a enabled : chaque systeme garde sa logique
            _trailerHidden.Add(r);
        }

        private void ShowTrailerHiddenRenderers()
        {
            for (int i = 0; i < _trailerHidden.Count; i++)
                if (_trailerHidden[i] != null) _trailerHidden[i].forceRenderingOff = false;
            _trailerHidden.Clear();
            _charmAuraRing?.SetTrailerHidden(false);
            _trailerApplied = false;
        }

        private void HideTrailerWorldMarks()
        {
            if (_trailerHidden.Count > 256) _trailerHidden.RemoveAll(TrailerGone);

            HideTrailerMark(_auraSr);
            _charmAuraRing?.SetTrailerHidden(true);
            HideTrailerMark(_altarChargeSr);
            HideTrailerMark(_tutorialArrowSr);
            HideTrailerGirlMarks(_roamingGirls);
            HideTrailerGirlMarks(_followers);
            for (int i = 0; i < _climbableTrees.Count; i++) HideTrailerMark(_climbableTrees[i].RingSr);
            for (int i = 0; i < _slowMoBadges.Count; i++)
            {
                HideTrailerMark(_slowMoBadges[i].Glow);
                HideTrailerMark(_slowMoBadges[i].Gold);
                HideTrailerMark(_slowMoBadges[i].Watch);
            }
            HideTrailerMark(_morganaGuideCanvas.Renderer);
            HideTrailerMark(_morganaAltarArrowSr);
            for (int i = 0; i < _morganaAnchors.Count; i++) HideTrailerMark(_morganaAnchors[i].PointerArrowSr);

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                HideTrailerMark(e.PowerCrestSr);
                if (!_trailerHideDangers) continue;
                HideTrailerMark(e.AlertRingSr);
                HideTrailerMark(e.TelegraphSr);
                HideTrailerMark(e.AimLineSr);
                HideTrailerMark(e.AuraSr);
                HideTrailerMark(e.SpotlightRig?.HaloSr);
            }
            if (!_trailerHideDangers) return;
            HideTrailerMark(_bossTelegraphSr);
            for (int i = 0; i < _holyWaterZones.Count; i++) HideTrailerMark(_holyWaterZones[i].RingSr);
        }

        private void HideTrailerGirlMarks(List<GirlEntity> girls)
        {
            for (int i = 0; i < girls.Count; i++)
            {
                GirlEntity g = girls[i];
                HideTrailerMark(g.HeartIndicatorSr);
                HideTrailerMark(g.TeddyIndicatorSr);
                if (g.RoseFx != null)
                    foreach (SpriteRenderer part in g.RoseFx.Parts) HideTrailerMark(part);
                HideTrailerMark(g.BarBgSr);
                HideTrailerMark(g.BarFillSr);
            }
        }

        // =====================================================================
        // TEXTES : aide de 3 secondes, ligne du menu Pause
        // =====================================================================
        private static string TrailerPauseLabel(bool on) => on
            ? CrimsonLoc.Pick6("QUITTER LE MODE TRAILER", "EXIT TRAILER MODE", "SALIR DEL MODO TRAILER", "TRAILER-MODUS BEENDEN", "ESCI DALLA MODALITA TRAILER", "SAIR DO MODO TRAILER")
            : CrimsonLoc.Pick6("MODE TRAILER (FILMER)", "TRAILER MODE (RECORD)", "MODO TRAILER (GRABAR)", "TRAILER-MODUS (AUFNAHME)", "MODALITA TRAILER (RIPRESA)", "MODO TRAILER (FILMAR)");

        private void ToggleTrailerFromPause()
        {
            SetPaused(false);
            if (_trailerOn) StopTrailerMode(true);
            else StartTrailerMode();
        }

        private void DrawTrailerHelp()
        {
            if (!_trailerOn || _trailerHelpLeft <= 0f) return;
            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;
            float s = GetUiScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float a = Mathf.Clamp01(_trailerHelpLeft / 0.45f) * Mathf.Clamp01((TrailerHelpSec - _trailerHelpLeft) / 0.2f);

            string keys = _usingGamepad
                ? CrimsonLoc.Pick6(
                    "[Croix haut, maintenir] Quitter    [Croix bas] Camera suivante    [Croix bas, maintenir] Ralenti",
                    "[D-pad up, hold] Exit    [D-pad down] Next camera    [D-pad down, hold] Slow motion",
                    "[Cruceta arriba, mantener] Salir    [Cruceta abajo] Otra camara    [Cruceta abajo, mantener] Camara lenta",
                    "[Steuerkreuz hoch, halten] Beenden    [runter] Kamera    [runter, halten] Zeitlupe",
                    "[Croce su, tieni] Esci    [Croce giu] Altra camera    [Croce giu, tieni] Rallentatore",
                    "[Direcional cima, segurar] Sair    [baixo] Outra camera    [baixo, segurar] Camera lenta")
                : CrimsonLoc.Pick6(
                    "[T] Quitter    [V] Camera suivante    [G] Ralenti    [H] Zones de danger",
                    "[T] Exit    [V] Next camera    [G] Slow motion    [H] Danger zones",
                    "[T] Salir    [V] Otra camara    [G] Camara lenta    [H] Zonas de peligro",
                    "[T] Beenden    [V] Kamera    [G] Zeitlupe    [H] Gefahrenzonen",
                    "[T] Esci    [V] Altra camera    [G] Rallentatore    [H] Zone di pericolo",
                    "[T] Sair    [V] Outra camera    [G] Camera lenta    [H] Zonas de perigo");

            float w = Mathf.Min(660f, UiW - 40f);
            Rect r = new Rect((UiW - w) * 0.5f, UiH - 92f, w, 54f);
            GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.80f * a);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.92f, 0.10f, 0.24f, 0.85f * a);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x, r.y + 6f, r.width, 20f), CrimsonLoc.Pick6("MODE TRAILER", "TRAILER MODE", "MODO TRAILER", "TRAILER-MODUS", "MODALITA TRAILER", "MODO TRAILER"), _centerBoldStyle);
            GUI.Label(new Rect(r.x, r.y + 28f, r.width, 20f), keys, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 12, wordWrap = false });
            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }
    }
}
