using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // INDICATEUR VISIBLE DE PREMIERE ASCENSION (PREMIER AUTO-SACRIFICE -> ROSES)
        // =====================================================================
        private float _firstAscensionCardAnimT;
        private bool _firstAscensionStylesInit;
        private GUIStyle _firstAscTitleStyle;

        private bool IsFirstSelfSacrificeReady()
        {
            return _state != null
                && _state.semesters == 0
                && !_state.eternalNightAchieved
                && CrimsonBalance.CalcRunPrestigePoints(_state, true, false) >= 1;
        }

        private bool ShouldDrawFirstSelfSacrificeCard()
        {
            if (IsTutorialActive()) return false;
            if (!IsFirstSelfSacrificeReady() || IsAscensionBlockedByVarehim()) return false;
            if (_isDead || _paused || _showVictoryOverlay || _showConfirmModal) return false;
            // Masque la carte si le joueur regarde deja l'ecran Ascension dans le Grimoire
            if (_drawerOpen && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0)
                return false;
            return true;
        }

        private void EnsureFirstAscensionStyles()
        {
            if (_firstAscensionStylesInit || !_stylesInit) return;
            _firstAscensionStylesInit = true;

            _firstAscTitleStyle = new GUIStyle(_boldStyle)
            {
                fontSize = _touchMode ? 24 : 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
        }

        private void ResetFirstAscensionHudState()
        {
            _firstAscensionCardAnimT = 0f;
        }

        private void UpdateFirstAscensionHudAnimations(float udt)
        {
            float target = ShouldDrawFirstSelfSacrificeCard() ? 1f : 0f;
            float speed = target > _firstAscensionCardAnimT ? 5.5f : 8.5f;
            _firstAscensionCardAnimT = Mathf.MoveTowards(_firstAscensionCardAnimT, target, udt * speed);
        }

        private void TriggerFirstAscensionReadyCue()
        {
            if (IsFirstSelfSacrificeReady()) _audio?.Play("mission_complete");
        }

        // Verbe unique pour le joueur : "ascender" (le mot "sacrifier" est reserve aux filles)
        private static string GetAscendVerbLabel()
        {
            return CrimsonLoc.Pick6("FAIS TON ASCENSION", "ASCEND", "ASCIENDE", "STEIG AUF", "ASCENDI", "ASCENDA");
        }

        private static string FormatRoseWord(int count)
        {
            if (count == 1)
                return CrimsonLoc.Pick6("Rose", "Rose", "Rosa", "Rose", "Rosa", "Rosa");
            return CrimsonLoc.Pick6("Roses", "Roses", "Rosas", "Rosen", "Rose", "Rosas");
        }

        private Rect GetFirstAscensionIndicatorRect()
        {
            if (_firstAscensionCardAnimT <= 0.01f && !ShouldDrawFirstSelfSacrificeCard())
                return Rect.zero;

            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            float cardSlide = (1f - EaseOutCubic(Mathf.Clamp01(_firstAscensionCardAnimT))) * -270f;
            float topY = _touchMode ? 78f : 66f;
            return new Rect(HudLeft + 14f + cardSlide, topY + introSlide, _touchMode ? 280f : 256f, 56f);
        }

        private void OpenFirstAscensionPanel()
        {
            if (IsPlayerClimbingOrDropping())
            {
                ShowBlockedAction(CrimsonLoc.Pick(
                    "Descends de l'arbre pour ouvrir le Grimoire !",
                    "Climb down from the tree to open the Grimoire!",
                    "Baja del arbol para abrir el Grimorio!"));
                return;
            }

            OpenGrimoireTab(GrimoireTabEternal, 0);
            _audio?.Play("click");
        }

        // Carte d'appel doree bien visible en haut-gauche tant que la 1ere Ascension n'est pas faite
        private void DrawFirstSelfSacrificeIndicator()
        {
            if (_firstAscensionCardAnimT <= 0.01f || !IsFirstSelfSacrificeReady()) return;
            if (_isDead || _paused || _showVictoryOverlay || _showConfirmModal) return;
            EnsureFirstAscensionStyles();

            Rect baseR = GetFirstAscensionIndicatorRect();
            if (baseR.width <= 1f || baseR.height <= 1f) return;

            float alpha = Mathf.Clamp01(_firstAscensionCardAnimT);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float hov = TrackHudHover("hud_first_ascension", baseR, GUI.enabled);
            Rect r = ApplyHoverTransform(baseR, hov, 2.5f, 1.5f);

            Color prev = GUI.color;

            // Halo dore pulsant autour de la carte pour attirer immediatement le regard
            float glowPad = 3f + pulse * 2.5f;
            GUI.color = new Color(0.96f, 0.78f, 0.34f, (0.20f + 0.18f * pulse + hov * 0.16f) * alpha);
            GUI.DrawTexture(new Rect(r.x - glowPad, r.y - glowPad, r.width + glowPad * 2f, r.height + glowPad * 2f), _whiteTex);

            // Fond gothique cliquable
            GUI.color = new Color(1f, 1f, 1f, 0.97f * alpha);
            GUI.Box(r, GUIContent.none, _cardBuyStyle);

            // Reflet dore glissant sur la carte
            float shimT = Mathf.Repeat(Time.unscaledTime * 0.55f, 1.75f);
            if (shimT < 1f)
            {
                float sx = r.x + 4f + shimT * Mathf.Max(0f, r.width - 36f);
                GUI.color = new Color(1f, 0.92f, 0.62f, 0.14f * Mathf.Sin(shimT * Mathf.PI) * alpha);
                GUI.DrawTexture(new Rect(sx, r.y + 3f, 28f, r.height - 6f), _whiteTex);
            }

            // Bordures dorees nettes + liseret gauche cramoisi-or
            Color goldAccent = Color.Lerp(GameCatalog.Hex("#f2cc72"), GameCatalog.Hex("#fde047"), pulse);
            GUI.color = new Color(goldAccent.r, goldAccent.g, goldAccent.b, (0.82f + 0.18f * pulse) * alpha);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 3.5f, r.height - 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 1f, r.width - 4f, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 2.5f, r.width - 4f, 1.5f), _whiteTex);

            if (hov > 0.01f)
                DrawBloodyHoverOverlay(r, hov * 0.65f, false);

            // Icone Rose Eternelle de cristal animee a gauche
            float iconX = r.x + 11f;
            float iconY = r.y + (r.height - 32f) * 0.5f;
            HudEternalRosePainter.DrawAnimatedRose(new Rect(iconX, iconY, 32f, 32f), _whiteTex, alpha, _rosesPopT, true, 0f);

            int gain = CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false);
            string title = T("ASCENSION");
            if (gain > 0) title += $"  +{gain}";
            if (!_touchMode) title += $"  [{GetActionHint("grimoire")}]";
            DrawShadowedLabel(new Rect(r.x + 48f, r.y, r.width - 54f, r.height),
                title, _firstAscTitleStyle, goldAccent, 0.88f * alpha);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                SpawnHudBloodBurst(r, 9);
                OpenFirstAscensionPanel();
            }

            GUI.color = prev;
        }

    }
}
