using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Onglet « Reveil » de l'Armoire : choix de la scene jouee apres une Ascension.
    /// Le piedestal joue le reveil choisi, la tuile visee joue le sien.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int WardrobeRebirthTab = 5;
        private const int RebirthCols = 2;
        private const float RebirthLoopPause = 0.9f; // pose finale tenue avant de recommencer

        private string _rebirthShowId;
        private float _rebirthShowStart;
        private int _rebirthTileIdx = -1;
        private float _rebirthTileStart;

        private int GetActiveWardrobeRebirthIndex()
        {
            string id = WardrobeCatalog.ResolveRebirth(_state).Id;
            for (int i = 0; i < WardrobeCatalog.Rebirths.Length; i++)
                if (WardrobeCatalog.Rebirths[i].Id == id) return i;
            return 0;
        }

        private void SelectWardrobeRebirth(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.Rebirths.Length) return;
            _state.wardrobeRebirthId = WardrobeCatalog.Rebirths[index].Id;
            _rebirthShowId = null; // le piedestal repart du debut
            OnWardrobeEquipSuccess();
        }

        // Deux colonnes : renvoie le mouvement vertical qui sort de la grille
        private int StepWardrobeRebirthNavigation(int navH, int navV)
        {
            int count = WardrobeCatalog.Rebirths.Length;
            _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1);
            if (navH != 0)
            {
                _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + count) % count;
                return 0;
            }
            int next = _wardrobeFocusIdx + navV * RebirthCols;
            if (navV == 0 || next < 0 || next >= count) return navV;
            _wardrobeFocusIdx = next;
            return 0;
        }

        private void DrawWardrobeRebirthScroll(Rect viewport)
        {
            const float gap = 8f;
            float headerH = _touchMode ? 40f : 22f;
            float noteH = _touchMode ? 78f : 34f;
            int count = WardrobeCatalog.Rebirths.Length;
            int rows = (count + RebirthCols - 1) / RebirthCols;
            float innerW = viewport.width - 4f;
            float tileW = Mathf.Floor((innerW - gap * (RebirthCols - 1) - 4f) / RebirthCols);
            float tileH = _touchMode ? 196f : Mathf.Clamp((viewport.height - headerH - noteH - 14f - gap * (rows - 1)) / rows, 96f, 190f);
            float gridH = tileH * rows + gap * (rows - 1);
            float totalH = headerH + gridH + noteH + 14f;
            bool scrolls = totalH > viewport.height + 0.5f;
            if (scrolls) innerW -= 14f; // place de la barre
            if (scrolls) tileW = Mathf.Floor((innerW - gap * (RebirthCols - 1) - 4f) / RebirthCols);

            if (scrolls && IsWardrobeGridFocused() && _wardrobeHoverLocked)
            {
                float rowY = headerH + 6f + _wardrobeFocusIdx / RebirthCols * (tileH + gap);
                _wardrobeScroll.y = Mathf.Clamp(_wardrobeScroll.y, rowY + tileH + noteH - viewport.height, rowY - headerH);
            }
            BeginWardrobeGrid(viewport, innerW, totalH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);

            string title = CrimsonLoc.Pick6("REVEIL APRES L'ASCENSION", "AWAKENING AFTER ASCENSION", "DESPERTAR TRAS LA ASCENSION", "ERWACHEN NACH DEM AUFSTIEG", "RISVEGLIO DOPO L'ASCENSIONE", "DESPERTAR APOS A ASCENSAO");
            DrawWardrobeSectionHeader(new Rect(2f, 2f, innerW - 4f, headerH), title, WardrobeCatalog.ResolveRebirth(_state).GetName());

            VampireAppearance look = BuildPedestalPreviewAppearance();
            int active = GetActiveWardrobeRebirthIndex();
            for (int i = 0; i < count; i++)
            {
                WardrobeRebirthDef def = WardrobeCatalog.Rebirths[i];
                Rect tileR = new Rect(2f + i % RebirthCols * (tileW + gap), headerH + 6f + i / RebirthCols * (tileH + gap), tileW, tileH);
                bool clicked = DrawWardrobeTileCard(tileR, def.GetName(), null, true, i == active, false, false, false, "", 0, i, 48f);

                RebirthScene scene = VampireRebirthArt.Find(def.Id);
                bool aimed = IsWardrobeGridFocused() && _wardrobeFocusIdx == i;
                if (aimed && _rebirthTileIdx != i)
                {
                    _rebirthTileIdx = i;
                    _rebirthTileStart = Time.unscaledTime;
                }
                int frame = aimed ? GetRebirthLoopFrame(scene, _rebirthTileStart) : scene.Poster;
                Rect art = new Rect(tileR.x + 6f, tileR.y + 6f, tileR.width - 12f, tileR.height - (_touchMode ? 64f : 34f));
                float scale = Mathf.Min(1.5f, art.width / 140f, art.height / 134f); // les ailes montent a 129 px au-dessus des pieds
                DrawWardrobeDashSprite(VampireDressArt.Get(look, scene.Clip, frame, false), false, art.center.x, art.yMax - 5f * scale, scale, Color.white);
                if (clicked) SelectWardrobeRebirth(i);
            }

            string note = VampireAnimArt.Available
                ? CrimsonLoc.Pick6(
                    "Joue quand vous revenez apres une Ascension. Change seulement l'apparence.",
                    "Plays when you return after an Ascension. Looks only.",
                    "Se ve al volver tras una Ascension. Solo cambia el aspecto.",
                    "Laeuft, wenn du nach einem Aufstieg zurueckkehrst. Nur das Aussehen aendert sich.",
                    "Si vede quando torni dopo un'Ascensione. Cambia solo l'aspetto.",
                    "Aparece ao voltar apos uma Ascensao. Muda apenas a aparencia.")
                : CrimsonLoc.Pick6(
                    "Ces reveils demandent le vampire Ameliore 3 (Options, onglet Design).",
                    "These awakenings need the Enhanced 3 vampire (Options, Design tab).",
                    "Estos despertares requieren el vampiro Mejorado 3 (Opciones, Diseno).",
                    "Dieses Erwachen braucht den Vampir Verbessert 3 (Optionen, Design).",
                    "Questi risvegli richiedono il vampiro Migliorato 3 (Opzioni, Design).",
                    "Estes despertares exigem o vampiro Melhorado 3 (Opcoes, Design).");
            GUI.color = new Color(0.72f, 0.66f, 0.80f, 0.90f);
            GUI.Label(new Rect(6f, headerH + gridH + 10f, innerW - 12f, noteH), note,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.UpperCenter, fontSize = _touchMode ? 21 : 10, wordWrap = true });
            GUI.color = Color.white;
            GUI.EndScrollView();
        }

        private static int GetRebirthLoopFrame(RebirthScene scene, float start)
        {
            return scene.Clip.FrameAt(Mathf.Repeat(Time.unscaledTime - start, scene.Clip.Duration + RebirthLoopPause));
        }

        /// <summary>Onglet Reveil : le reveil choisi, en boucle sur le piedestal.</summary>
        private bool TryDrawRebirthOnPedestal(float cx, float feetY, float stageW)
        {
            if (_wardrobeTab != WardrobeRebirthTab)
            {
                _rebirthShowId = null;
                _rebirthTileIdx = -1;
                return false;
            }
            RebirthScene scene = VampireRebirthArt.Find(WardrobeCatalog.ResolveRebirth(_state).Id);
            if (_rebirthShowId != scene.Id)
            {
                _rebirthShowId = scene.Id;
                _rebirthShowStart = Time.unscaledTime;
            }
            Sprite sp = VampireDressArt.Get(BuildPedestalPreviewAppearance(), scene.Clip, GetRebirthLoopFrame(scene, _rebirthShowStart), false);
            if (sp == null) return false;
            DrawWardrobeDashSprite(sp, false, cx, feetY, Mathf.Min(2f, (stageW - 40f) / 140f), Color.white);
            return true;
        }

        // Onglets : chacun recoit la largeur que demande son libelle
        private static float[] GetWardrobeTabWidths(string[] labels, GUIStyle style, float available)
        {
            float[] widths = new float[labels.Length];
            float total = 0f;
            for (int i = 0; i < labels.Length; i++) total += widths[i] = style.CalcSize(new GUIContent(labels[i])).x;
            float extra = (available - total) / labels.Length;
            for (int i = 0; i < labels.Length; i++) widths[i] = extra >= 0f ? widths[i] + extra : widths[i] * available / total;
            return widths;
        }
    }
}
