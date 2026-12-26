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
        private float _firstAscensionBannerTimer;
        private bool _firstAscensionStylesInit;
        private GUIStyle _firstAscTitleStyle;
        private GUIStyle _firstAscSubStyle;
        private GUIStyle _firstAscBannerTitleStyle;
        private GUIStyle _firstAscBannerSubStyle;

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
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _firstAscSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _firstAscBannerTitleStyle = new GUIStyle(_centerBoldStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _firstAscBannerSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
        }

        private void ResetFirstAscensionHudState()
        {
            _firstAscensionCardAnimT = 0f;
            _firstAscensionBannerTimer = 0f;
        }

        private void UpdateFirstAscensionHudAnimations(float udt)
        {
            float target = ShouldDrawFirstSelfSacrificeCard() ? 1f : 0f;
            float speed = target > _firstAscensionCardAnimT ? 5.5f : 8.5f;
            _firstAscensionCardAnimT = Mathf.MoveTowards(_firstAscensionCardAnimT, target, udt * speed);

            if (_firstAscensionBannerTimer > 0f)
                _firstAscensionBannerTimer = Mathf.Max(0f, _firstAscensionBannerTimer - udt);
        }

        private void TriggerFirstAscensionReadyCue()
        {
            if (!IsFirstSelfSacrificeReady()) return;

            _firstAscensionBannerTimer = 4.6f;
            _audio?.Play("mission_complete");

            int gain = Math.Max(1, CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false));
            string keyHint = GetActionHint("grimoire");
            string roseWord = FormatRoseWord(gain);
            ShowToast(CrimsonLoc.Pick6(
                $"Premiere Ascension prete ! Sacrifie-toi dans ETERNEL [{keyHint}] (+{gain} {roseWord}).",
                $"First Ascension ready! Sacrifice yourself in ETERNAL [{keyHint}] (+{gain} {roseWord}).",
                $"Primera Ascension lista! Sacrificate en ETERNO [{keyHint}] (+{gain} {roseWord}).",
                $"Erster Aufstieg bereit! Opfere dich unter EWIG [{keyHint}] (+{gain} {roseWord}).",
                $"Prima Ascensione pronta! Sacrificati in ETERNO [{keyHint}] (+{gain} {roseWord}).",
                $"Primeira Ascensao pronta! Sacrifique-se em ETERNO [{keyHint}] (+{gain} {roseWord})."));
        }

        private static string FormatRoseWord(int count)
        {
            if (count == 1)
                return CrimsonLoc.Pick("Rose", "Rose", "Rosa");
            return CrimsonLoc.Pick("Roses", "Roses", "Rosas");
        }

        private Rect GetFirstAscensionIndicatorRect()
        {
            if (_firstAscensionCardAnimT <= 0.01f && !ShouldDrawFirstSelfSacrificeCard())
                return Rect.zero;

            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            float cardSlide = (1f - EaseOutCubic(Mathf.Clamp01(_firstAscensionCardAnimT))) * -270f;
            float topY = 66f;
            return new Rect(HudLeft + 14f + cardSlide, topY + introSlide, 256f, 56f);
        }

        private void OpenFirstAscensionPanel()
        {
            if (IsPlayerClimbingOrDropping())
            {
                ShowToast(CrimsonLoc.Pick(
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

            bool atAltar = IsPlayerAtAltar();
            int gainNow = Math.Max(1, CrimsonBalance.CalcRunPrestigePoints(_state, atAltar, false));
            string roseWord = FormatRoseWord(gainNow).ToUpperInvariant();
            string keyHint = GetActionHint("grimoire");

            string title = CrimsonLoc.Pick6(
                $"SACRIFIE-TOI  (+{gainNow} {roseWord})",
                $"SACRIFICE YOURSELF (+{gainNow} {roseWord})",
                $"SACRIFICATE (+{gainNow} {roseWord})",
                $"OPFERE DICH (+{gainNow} {roseWord})",
                $"SACRIFICATI (+{gainNow} {roseWord})",
                $"SACRIFIQUE-SE (+{gainNow} {roseWord})");

            string sub;
            if (_usingGamepad)
            {
                sub = atAltar
                    ? CrimsonLoc.Pick6($"[{keyHint}] -> ETERNEL (AUTEL +10% !)", $"[{keyHint}] -> ETERNAL (ALTAR +10%!)", $"[{keyHint}] -> ETERNO (ALTAR +10%!)", $"[{keyHint}] -> EWIG (ALTAR +10%!)", $"[{keyHint}] -> ETERNO (ALTARE +10%!)", $"[{keyHint}] -> ETERNO (ALTAR +10%!)")
                    : CrimsonLoc.Pick6($"[{keyHint}] -> ETERNEL (1eres Roses)", $"[{keyHint}] -> ETERNAL (1st Roses)", $"[{keyHint}] -> ETERNO (1as Rosas)", $"[{keyHint}] -> EWIG (erste Rosen)", $"[{keyHint}] -> ETERNO (prime Rose)", $"[{keyHint}] -> ETERNO (1as Rosas)");
            }
            else
            {
                sub = atAltar
                    ? CrimsonLoc.Pick6($"Clique ou [{keyHint}]  |  AUTEL +10% !", $"Click or [{keyHint}]  |  ALTAR +10%!", $"Clic o [{keyHint}]  |  ALTAR +10%!", $"Klick oder [{keyHint}]  |  ALTAR +10%!", $"Clicca o [{keyHint}]  |  ALTARE +10%!", $"Clique ou [{keyHint}]  |  ALTAR +10%!")
                    : CrimsonLoc.Pick6($"Clique ici ou [{keyHint}] -> Eternel", $"Click here or [{keyHint}] -> Eternal", $"Clic aqui o [{keyHint}] -> Eterno", $"Hier klicken oder [{keyHint}] -> Ewig", $"Clicca qui o [{keyHint}] -> Eterno", $"Clique aqui ou [{keyHint}] -> Eterno");
            }

            float textX = r.x + 48f;
            float textW = r.width - 56f;
            DrawShadowedLabel(
                new Rect(textX, r.y + 8f, textW, 20f),
                title,
                _firstAscTitleStyle,
                Color.Lerp(goldAccent, Color.white, 0.20f + hov * 0.25f) * new Color(1f, 1f, 1f, alpha),
                0.88f * alpha);

            Color subCol = atAltar ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f5e6e8");
            DrawShadowedLabel(
                new Rect(textX, r.y + 29f, textW, 18f),
                sub,
                _firstAscSubStyle,
                new Color(subCol.r, subCol.g, subCol.b, 0.94f * alpha),
                0.82f * alpha);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                SpawnHudBloodBurst(r, 9);
                OpenFirstAscensionPanel();
            }

            GUI.color = prev;
        }

        // Banniere doree ephemere des que le 1er auto-sacrifice (Ascension) devient disponible
        private void DrawFirstAscensionReadyBanner()
        {
            if (_firstAscensionBannerTimer <= 0f || !IsFirstSelfSacrificeReady() || IsAscensionBlockedByVarehim()) return;
            if (_isDead || _paused || _showVictoryOverlay || _showConfirmModal) return;
            if (_sealBreakBannerTimer > 0f || _rankUpBannerTimer > 0f || _missionBannerTimer > 0f) return;
            EnsureFirstAscensionStyles();

            float alpha = Mathf.Clamp01(_firstAscensionBannerTimer * 1.25f) * Mathf.Clamp01((4.6f - _firstAscensionBannerTimer) * 4.5f);
            float bw = Mathf.Min(450f, UiW - 32f);
            float bh = 56f;
            float by = _bossActive ? 138f : 114f;
            Rect br = new Rect((UiW - bw) * 0.5f, by, bw, bh);

            Color prev = GUI.color;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
            Color gold = GameCatalog.Hex("#f2cc72");

            GUI.color = new Color(gold.r, gold.g, gold.b, 0.28f * pulse * alpha);
            GUI.DrawTexture(new Rect(br.x - 4f, br.y - 4f, br.width + 8f, br.height + 8f), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, alpha * 0.97f);
            GUI.Box(br, GUIContent.none, _panelStyle);

            GUI.color = new Color(gold.r, gold.g, gold.b, alpha);
            GUI.DrawTexture(new Rect(br.x + 3f, br.y + 2f, br.width - 6f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(br.x + 3f, br.yMax - 4f, br.width - 6f, 2f), _whiteTex);

            HudEternalRosePainter.DrawAnimatedRose(
                new Rect(br.x + 10f, br.y + (bh - 30f) * 0.5f, 30f, 30f),
                _whiteTex,
                alpha,
                _rosesPopT,
                true,
                0.5f);

            int gain = Math.Max(1, CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false));
            string roseWord = FormatRoseWord(gain).ToUpperInvariant();
            string keyHint = GetActionHint("grimoire");

            _firstAscBannerTitleStyle.normal.textColor = gold;
            _firstAscBannerSubStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
            GUI.color = new Color(1f, 1f, 1f, alpha);

            string title = CrimsonLoc.Pick6(
                $"PREMIER AUTO-SACRIFICE PRET !  (+{gain} {roseWord})",
                $"FIRST SELF-SACRIFICE READY!  (+{gain} {roseWord})",
                $"PRIMER AUTOSACRIFICIO LISTO!  (+{gain} {roseWord})",
                $"ERSTES SELBSTOPFER BEREIT!  (+{gain} {roseWord})",
                $"PRIMO AUTOSACRIFICIO PRONTO!  (+{gain} {roseWord})",
                $"PRIMEIRO AUTOSSACRIFICIO PRONTO!  (+{gain} {roseWord})");
            string sub = CrimsonLoc.Pick6(
                $"Ouvre ETERNEL [{keyHint}] ou clique le badge dore pour tes Roses Eternelles",
                $"Open ETERNAL [{keyHint}] or click the gold badge to claim Eternal Roses",
                $"Abre ETERNO [{keyHint}] o haz clic en el aviso dorado por tus Rosas Eternas",
                $"Offne EWIG [{keyHint}] oder klicke auf das goldene Abzeichen fur deine Ewigen Rosen",
                $"Apri ETERNO [{keyHint}] o clicca il distintivo dorato per le tue Rose Eterne",
                $"Abra ETERNO [{keyHint}] ou clique no selo dourado para suas Rosas Eternas");

            GUI.Label(new Rect(br.x + 42f, br.y + 6f, br.width - 52f, 22f), title, _firstAscBannerTitleStyle);
            GUI.Label(new Rect(br.x + 42f, br.y + 29f, br.width - 52f, 19f), sub, _firstAscBannerSubStyle);
            GUI.color = prev;
        }
    }
}
