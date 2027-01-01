using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Le premier doigt pilote IMGUI. Intercepter le glissement avant les boutons,
        // y compris si le doigt revient exactement au point de depart.
        private struct TouchMenuList
        {
            private float _startY, _startOffset, _height, _offset, _drawOffset;
            private bool _tracking, _dragging;
            private Rect _view;

            public float Begin(Rect view)
            {
                _view = view;
                float limit = Mathf.Max(0f, _height - view.height);
                Event e = Event.current;
                if (GUI.enabled && e.isMouse && e.button == 0)
                {
                    if (e.type == EventType.MouseDown)
                    {
                        _tracking = limit > 0f && view.Contains(e.mousePosition);
                        _dragging = false;
                        _startY = e.mousePosition.y;
                        _startOffset = _offset;
                    }
                    if (_tracking && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
                    {
                        float delta = _startY - e.mousePosition.y;
                        if (e.type == EventType.MouseUp) _tracking = false;
                        if (_dragging || Mathf.Abs(delta) > 10f)
                        {
                            _dragging = true;
                            GUIUtility.hotControl = 0;
                            _offset = _startOffset + delta;
                            e.Use();
                        }
                    }
                }
                _offset = Mathf.Clamp(_offset, 0f, limit);
                GUI.BeginGroup(view);
                _drawOffset = _offset;
                return -_drawOffset;
            }

            public void Reveal(Rect row)
            {
                if (_tracking) return;
                if (row.yMin < 0f) _offset = _drawOffset + row.yMin;
                else if (row.yMax > _view.height) _offset = _drawOffset + row.yMax - _view.height;
            }

            public void End(float bottom, Texture2D white)
            {
                GUI.EndGroup();
                _height = bottom + _drawOffset;
                if (_height <= _view.height) return;
                Color prev = GUI.color;
                Rect track = new Rect(_view.xMax - 8f, _view.y, 7f, _view.height);
                GUI.color = new Color(0.45f, 0.21f, 0.25f, prev.a);
                GUI.DrawTexture(track, white);
                float thumb = Mathf.Max(40f, track.height * track.height / _height);
                float y = Mathf.Lerp(track.y, track.yMax - thumb, _offset / (_height - track.height));
                GUI.color = new Color(0.97f, 0.77f, 0.44f, prev.a);
                GUI.DrawTexture(new Rect(track.x, y, track.width, thumb), white);
                GUI.color = prev;
            }
        }

        private TouchMenuList _touchPauseList;
        private GUIStyle _touchPauseDark, _touchPauseRed, _touchPauseGold, _touchPauseLabel, _touchPauseValue;
        private const float TouchPauseRow = 90f;

        private GUIStyle TouchPauseButtonStyle(GUIStyle source)
        {
            if (_touchPauseDark == null)
            {
                _touchPauseDark = new GUIStyle(_btnDarkStyle) { fontSize = 25, wordWrap = true };
                _touchPauseGold = new GUIStyle(_btnGoldStyle) { fontSize = 25, wordWrap = true };
                _touchPauseRed = new GUIStyle(_btnRedStyle) { fontSize = 25, wordWrap = true };
                _touchPauseLabel = new GUIStyle(_centerBoldStyle) { fontSize = 26, alignment = TextAnchor.MiddleLeft };
                _touchPauseValue = new GUIStyle(_centerBoldStyle) { fontSize = 24 };
            }
            return source == _btnDarkStyle ? _touchPauseDark : source == _btnGoldStyle ? _touchPauseGold : _touchPauseRed;
        }

        private void DrawTouchPauseOptions()
        {
            float width = Mathf.Min(UiW - 32f, 1180f);
            float height = Mathf.Min(UiH - 32f, 758f);
            Rect r = new Rect((UiW - width) / 2f, (UiH - height) / 2f, width, height);
            DrawSarcophagusPanel(r, showTopCrest: false, showCornerSkulls: true, showBotGem: true, showCross: false);
            TouchPauseButtonStyle(_btnDarkStyle);
            string[] labels = PauseTabLabels();
            const float sidebar = 268f;
            int delta = _optionsSwipe.Track(r, width - sidebar - 76f);
            if (delta != 0) StepPauseSubTab(delta);
            float step = (height - 44f) / (labels.Length + 1);
            for (int i = 0; i < labels.Length; i++)
            {
                Rect tab = new Rect(r.x + 26f, r.y + 26f + i * step, sidebar, step - 8f);
                bool selected = i == _pauseOptionsTab;
                if (GUI.Button(tab, labels[i], selected ? _touchPauseGold : _touchPauseDark) && !selected)
                {
                    SelectPauseOptionsTab(i);
                    _audio?.Play("click");
                }
            }
            Rect back = new Rect(r.x + 26f, r.yMax - 18f - step, sidebar, step - 8f);
            if (_usingGamepad && _pauseFocusIdx == GetPausePageItemCount() - 1) DrawPauseFocusFrame(back, true);
            if (GUI.Button(back, T("RETOUR"), _touchPauseRed))
            {
                if (_pauseHdrCalibrationOpen) SelectPauseOptionsTab(PauseTabHdr);
                else ClosePauseOptionsPage();
                return;
            }

            Rect view = new Rect(r.x + sidebar + 50f, r.y + 26f, width - sidebar - 76f, height - 52f);
            float w = view.width - 22f;
            bool calibration = _pauseHdrCalibrationOpen;
            float y = _touchPauseList.Begin(BeginSwipePanel(view, _optionsSwipe.Offset));
            switch (_pauseOptionsTab)
            {
                case PauseTabAudio:
                    TouchPauseVolume(ref y, w, 0, T("Son general"), _masterVolume);
                    TouchPauseVolume(ref y, w, 1, T("Effets sonores (SFX)"), _sfxVolume);
                    TouchPauseVolume(ref y, w, 2, T("Musique"), _musicVolume);
                    TouchPauseToggle(ref y, w, 3, T("Alertes Ennemis"), _enemyAlertBoostEnabled,
                        _enemyAlertBoostEnabled ? T("Renforce (+25%)") : T("Normal"));
                    TouchPauseToggle(ref y, w, 4, T("Vibrations"), _hapticsEnabled);
                    TouchPauseToggle(ref y, w, 5, CrimsonLoc.Pick6("Sacrifice ascendant", "Rising sacrifice SFX",
                        "Sacrificio ascendente", "Steigender Opfersound", "Sacrificio ascendente", "Sacrificio ascendente"),
                        SacrificeAudioCascade.Enabled);
                    TouchPauseAction(ref y, w, 6, T("Reinitialiser audio"));
                    break;
                case PauseTabDisplay:
                    TouchPauseStep(ref y, w, 2, T("Effets visuels (VFX)"), CrimsonVfxSettings.GetLevelLabel());
                    TouchPauseToggle(ref y, w, 3, T("Secousses & Flashs"), CrimsonVfxSettings.ScreenShakeEnabled);
                    TouchPauseStep(ref y, w, 5, T("Limite FPS"), CrimsonSteamDeck.GetFpsCapLabel());
                    break;
                case PauseTabHdr:
                    DrawTouchPauseHdr(ref y, w);
                    break;
                case PauseTabGame:
                    DrawTouchPauseGame(ref y, w);
                    break;
                case PauseTabControls:
                    DrawTouchPauseControls(ref y, w);
                    break;
                case PauseTabGuide:
                    if (CanReplayFromPauseOptions())
                    {
                        TouchPauseAction(ref y, w, 0, CrimsonLoc.Pick("REVOIR L'HISTOIRE", "REPLAY STORY", "VER HISTORIA"));
                        if (CanReplayVictoryInPause())
                            TouchPauseAction(ref y, w, 1, CrimsonLoc.Pick("REVOIR LA VICTOIRE", "REPLAY VICTORY", "VER VICTORIA"));
                    }
                    for (int i = 0; i < QuickGuideEntries.GetLength(0); i++)
                        TouchPauseCard(ref y, w, T(QuickGuideEntries[i, 1]), T(QuickGuideEntries[i, 2]));
                    break;
                case PauseTabDesign:
                    DrawTouchPauseDesign(ref y, w);
                    break;
            }
            _touchPauseList.End(y, _whiteTex);
            GUI.EndGroup();
            if (calibration != _pauseHdrCalibrationOpen || !_paused) _touchPauseList = default;
        }

        private bool TouchPauseClick(Rect rect, string text, GUIStyle style, int idx)
        {
            if (_usingGamepad && _pauseFocusIdx == idx)
            {
                DrawPauseFocusFrame(rect, true);
                _touchPauseList.Reveal(rect);
            }
            if (!GUI.Button(rect, text, style)) return false;
            _pauseFocusIdx = idx;
            return true;
        }

        private void TouchPauseAction(ref float y, float w, int idx, string title)
        {
            if (TouchPauseClick(new Rect(0f, y, w, 74f), title, _touchPauseDark, idx))
                ActivateFocusedPauseItem();
            y += TouchPauseRow;
        }

        private void TouchPauseToggle(ref float y, float w, int idx, string title, bool active, string value = null)
        {
            GUI.Label(new Rect(0f, y, w - 290f, 74f), title, _touchPauseLabel);
            if (TouchPauseClick(new Rect(w - 275f, y, 275f, 74f), value ?? T(active ? "OUI" : "NON"),
                active ? _touchPauseRed : _touchPauseDark, idx)) ActivateFocusedPauseItem();
            y += TouchPauseRow;
        }

        private void TouchPauseVolume(ref float y, float w, int idx, string title, float volume)
        {
            Rect mute = new Rect(w - 386f, y, 74f, 74f);
            if (TouchPauseClick(mute, "", volume > 0f ? _touchPauseRed : _touchPauseDark, idx))
                ActivateFocusedPauseItem();
            Texture2D icon = PixelSpriteFactory.GetUiIcon(volume > 0f ? "sound_on" : "sound_off");
            if (icon != null) GUI.DrawTexture(new Rect(mute.x + 16f, y + 16f, 42f, 42f), icon);
            TouchPauseStep(ref y, w, idx, title, Mathf.RoundToInt(volume * 100f) + "%", true);
        }

        private void TouchPauseStep(ref float y, float w, int idx, string title, string value, bool volume = false)
        {
            float x = volume ? w - 300f : w * 0.39f;
            GUI.Label(new Rect(0f, y, x - (volume ? 96f : 10f), 74f), title, _touchPauseLabel);
            GUI.Label(new Rect(x + 76f, y, w - x - 152f, 74f), value, _touchPauseValue);
            int dir = 0;
            if (TouchPauseClick(new Rect(x, y, 74f, 74f), volume ? "-" : "<", _touchPauseDark, idx)) dir = -1;
            if (TouchPauseClick(new Rect(w - 74f, y, 74f, 74f), volume ? "+" : ">", _touchPauseDark, idx)) dir = 1;
            if (dir != 0)
            {
                if (_pauseOptionsTab == PauseTabDesign) StepPauseDesignItem(dir);
                else AdjustOptionByStep(idx, dir);
            }
            y += TouchPauseRow;
        }

        private void DrawTouchPauseGame(ref float y, float w)
        {
            GUI.Label(new Rect(0f, y, w, 44f), T("Langue du jeu"), _touchPauseLabel);
            y += 52f;
            string[] langs = CrimsonLoc.LanguageNames;
            float cell = (w - 12f) / 2f;
            for (int i = 0; i < langs.Length; i++)
            {
                Rect button = new Rect((i % 2) * (cell + 12f), y + (i / 2) * 84f, cell, 72f);
                if (TouchPauseClick(button, langs[i], i == _language ? _touchPauseGold : _touchPauseDark, 0))
                    SetLanguageSetting(i);
            }
            y += ((langs.Length + 1) / 2) * 84f + 12f;
            TouchPauseToggle(ref y, w, 1, CrimsonLoc.Pick6("God Mode (Immortel)", "God Mode (Immortal)",
                "God Mode (Inmortal)", "God Mode (Unsterblich)", "God Mode (Immortale)", "God Mode (Imortal)"), _godModeEnabled);
            TouchPauseAction(ref y, w, 2, T("EFFACER PROGRESSION"));
        }

        private void DrawTouchPauseDesign(ref float y, float w)
        {
            int frame = Mathf.FloorToInt(Time.unscaledTime * 10f) % CharacterDesignArt.FrameCount;
            for (int i = 0; i < CharacterDesignArt.ModeCount; i++)
            {
                bool selected = CharacterDesignArt.Mode == i;
                if (TouchPauseClick(new Rect(0f, y, 244f, 84f), CharacterDesignArt.GetLabel(i),
                    selected ? _touchPauseGold : _touchPauseDark, i)) ActivatePauseDesignItem(i);
                float cell = (w - 254f) / DesignPreviewSlots;
                for (int slot = 0; slot < DesignPreviewSlots; slot++)
                {
                    Sprite sprite = GetDesignPreviewSprite(i, slot, frame);
                    if (sprite != null)
                        GUI.DrawTexture(new Rect(254f + slot * cell, y, cell, 84f), sprite.texture, ScaleMode.ScaleToFit);
                }
                y += 98f;
            }
            TouchPauseStep(ref y, w, DesignItemVampire, CrimsonLoc.Pick6("VAMPIRE", "VAMPIRE", "VAMPIRO", "VAMPIR", "VAMPIRO", "VAMPIRO"),
                VampireLookArt.GetLabel(VampireLookArt.Look));
            TouchPauseStep(ref y, w, DesignItemContour, CrimsonLoc.Pick6("CONTOUR", "OUTLINE", "CONTORNO", "KONTUR", "CONTORNO", "CONTORNO"),
                CharacterContour.GetLabel(CharacterContour.Style));
            TouchPauseStep(ref y, w, DesignItemPaper, CrimsonLoc.Pick6("PAPIER", "PAPER", "PAPEL", "PAPIER", "CARTA", "PAPEL"),
                CharacterContour.GetPaperLabel(CharacterContour.Paper));
            TouchPauseStep(ref y, w, DesignItemWorld, CrimsonLoc.Pick6("DECOR", "WORLD", "MUNDO", "WELT", "MONDO", "MUNDO"),
                WorldArtSetting.GetLabel(WorldArtSetting.Mode));
        }

        private void DrawTouchPauseHdr(ref float y, float w)
        {
            if (_pauseHdrCalibrationOpen)
            {
                DrawHdrCalibrationPreview(0f, w, y);
                y += 246f;
            }
            else
            {
                GUI.Label(new Rect(0f, y, w, 80f), CrimsonDisplayProfile.GetDisplaySummaryBadge(), _touchPauseValue);
                y += 90f;
                TouchPauseStep(ref y, w, 0, CrimsonLoc.Pick("Profil d'ecran", "Display Profile", "Perfil de pantalla"),
                    CrimsonDisplayProfile.GetPanelPresetLabel());
                TouchPauseStep(ref y, w, 1, CrimsonLoc.Pick("Sortie HDR / XDR", "HDR / XDR Output", "Salida HDR / XDR"),
                    CrimsonDisplayProfile.GetHdrModeLabel());
            }
            int first = _pauseHdrCalibrationOpen ? 0 : 2;
            TouchPauseStep(ref y, w, first, CrimsonLoc.Pick("Luminosite UI (Paper White)", "UI Paper White", "Blanco papel UI"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePaperWhiteNits) + " nits");
            TouchPauseStep(ref y, w, first + 1, CrimsonLoc.Pick("Pic Lumineux (HDR)", "Peak Brightness", "Brillo maximo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePeakNits) + " nits");
            TouchPauseStep(ref y, w, first + 2, CrimsonLoc.Pick("Bloom & Halos HDR", "HDR Bloom & Glow", "Bloom y Halo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.BloomIntensity * 100f) + "%");
            if (_pauseHdrCalibrationOpen)
                TouchPauseAction(ref y, w, 3, CrimsonLoc.Pick("FERMER LA MIRE", "CLOSE CALIBRATION", "CERRAR CALIBRACION"));
            else
            {
                TouchPauseStep(ref y, w, 5, CrimsonLoc.Pick("Zone HUD Ultrawide", "Ultrawide HUD Zone", "Zona HUD Ultrawide"),
                    CrimsonDisplayProfile.GetUltrawideHudLabel());
                TouchPauseStep(ref y, w, 6, CrimsonLoc.Pick("Camera Ultrawide", "Ultrawide Camera", "Camara Ultrawide"),
                    CrimsonDisplayProfile.GetUltrawideCameraLabel());
                TouchPauseStep(ref y, w, 7, CrimsonLoc.Pick("Luminosite HUD (OLED)", "HUD Brightness (OLED)", "Brillo HUD (OLED)"),
                    Mathf.RoundToInt(CrimsonDisplayProfile.EffectiveHudBrightnessScale * 100f) + "%");
                TouchPauseAction(ref y, w, 8, CrimsonLoc.Pick("MIRE CALIBRAGE", "CALIBRATION", "CALIBRACION"));
                TouchPauseAction(ref y, w, 9, CrimsonLoc.Pick("REINITIALISER", "RESET AUTO", "RESTABLECER"));
            }
        }

        private void TouchPauseCard(ref float y, float w, string title, string body)
        {
            float h = _touchPauseLabel.CalcHeight(new GUIContent(body), w - 36f) + 10f;
            GUI.Box(new Rect(0f, y, w, 56f + h), GUIContent.none, _cardStyle);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(18f, y + 6f, w - 36f, 38f), title, _touchPauseLabel);
            GUI.color = Color.white;
            GUI.Label(new Rect(18f, y + 42f, w - 36f, h), body, _touchPauseLabel);
            y += 70f + h;
        }

        private void DrawTouchPauseControls(ref float y, float w)
        {
            if (CanReplayFromPauseOptions()) TouchPauseAction(ref y, w, 0, T("REJOUER LE TUTORIEL"));
            TouchPauseCard(ref y, w, CrimsonLoc.Pick6("Deplacement", "Movement", "Movimiento", "Bewegung", "Movimento", "Movimento"),
                CrimsonLoc.Pick6("Glisse le pouce sur le stick a gauche pour te deplacer.",
                "Drag the left stick to move.", "Desliza el stick izquierdo para moverte.",
                "Ziehe den linken Stick, um dich zu bewegen.", "Trascina la levetta sinistra per muoverti.",
                "Arraste o controle esquerdo para se mover."));
            TouchPauseCard(ref y, w, CrimsonLoc.Pick6("Charme", "Charm", "Encanto", "Charme", "Fascino", "Encanto"),
                CrimsonLoc.Pick6("Approche-toi des filles. Ton aura les charme automatiquement.",
                "Move close to the girls. Your aura charms them automatically.",
                "Acercate a las chicas. Tu aura las encanta automaticamente.",
                "Geh nah an die Madchen heran. Deine Aura verzaubert sie automatisch.",
                "Avvicinati alle ragazze. La tua aura le incanta automaticamente.",
                "Aproxime-se das garotas. Sua aura as encanta automaticamente."));
            TouchPauseCard(ref y, w, T("Autel Cramoisi"),
                CrimsonLoc.Pick6("Reste dans le cercle avec les filles pour lancer le sacrifice automatiquement.",
                "Stay in the circle with the girls to start the sacrifice automatically.",
                "Quedate en el circulo con las chicas para iniciar el sacrificio automaticamente.",
                "Bleib mit den Madchen im Kreis. Das Opfer startet automatisch.",
                "Resta nel cerchio con le ragazze per iniziare automaticamente il sacrificio.",
                "Fique no circulo com as garotas para iniciar o sacrificio automaticamente."));
            TouchPauseCard(ref y, w, "Dash",
                CrimsonLoc.Pick6("Achete le Dash dans le Grimoire puis touche Dash pour esquiver.",
                "Buy Dash in the Grimoire, then tap Dash to dodge.",
                "Compra Dash en el Grimorio y toca Dash para esquivar.",
                "Kaufe Dash im Grimoire und tippe zum Ausweichen auf Dash.",
                "Compra Dash nel Grimorio e tocca Dash per schivare.",
                "Compre Dash no Grimorio e toque em Dash para desviar."));
            TouchPauseCard(ref y, w, CrimsonLoc.Pick6("Arbre", "Tree", "Arbol", "Baum", "Albero", "Arvore"),
                CrimsonLoc.Pick6("Pres d'un arbre, touche le bouton qui apparait pour grimper.",
                "Near a tree, tap the button that appears to climb.",
                "Cerca de un arbol, toca el boton que aparece para trepar.",
                "Tippe neben einem Baum auf die eingeblendete Taste, um zu klettern.",
                "Vicino a un albero, tocca il pulsante che appare per salire.",
                "Perto de uma arvore, toque no botao que aparece para subir."));
            TouchPauseCard(ref y, w, "Super",
                CrimsonLoc.Pick6("Achete un pouvoir dans le Grimoire pour debloquer Super. Touche >> pour changer de pouvoir.",
                "Buy a power in the Grimoire to unlock Super. Tap >> to switch powers.",
                "Compra un poder en el Grimorio para desbloquear Super. Toca >> para cambiar de poder.",
                "Kaufe eine Kraft im Grimoire, um Super freizuschalten. Mit >> wechselst du die Kraft.",
                "Compra un potere nel Grimorio per sbloccare Super. Tocca >> per cambiare potere.",
                "Compre um poder no Grimorio para liberar Super. Toque em >> para trocar de poder."));
        }
    }
}
