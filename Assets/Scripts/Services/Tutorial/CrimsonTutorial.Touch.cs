using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GUIStyle _touchTutorialText, _touchTutorialClose, _touchTutorialNext;
        private readonly GUIContent _touchTutorialMeasure = new GUIContent();

        private Rect GetTouchTutorialRect(bool diorama, bool contextTip)
        {
            // Les commandes disparaissent quand le tiroir s'ouvre. On garde le
            // bandeau dans l'espace restant, y compris pendant la transition.
            float drawer = GetDrawerWidth() * EaseOutCubic(_drawerAnimT);
            float left = HudLeft + 12f;
            float right = HudRight - drawer - 24f;
            if (ShowTouchControls())
            {
                left = StickCenter.x + 124f;
                right = Mathf.Min(right, HudRight - 290f);
            }
            float width = Mathf.Min(604f, right - left);
            float x = Mathf.Clamp(HudCenterX - (drawer + width) * 0.5f, left, right - width);
            float height = diorama ? 158f : 84f;
            Rect dock = GetBottomDockRect();
            float bottom = Mathf.Min(dock.y, UiH - 26f) - (_state.moonTimeLeft > 0f ? 28f : 12f);
            if (contextTip && !_drawerOpen && (ShouldShowUpgradeIncentive() || _upgradeIncentiveAnimT > 0.01f))
                bottom = Mathf.Min(bottom, GetUpgradeIncentiveRect(dock).y - 12f);
            return new Rect(x, bottom - height, width, height);
        }

        private void EnsureTouchTutorialStyles()
        {
            if (_touchTutorialText != null) return;
            _touchTutorialText = new GUIStyle(_centerBoldStyle)
            {
                padding = new RectOffset(), wordWrap = false, clipping = TextClipping.Clip
            };
            _touchTutorialClose = new GUIStyle(_btnDarkStyle) { fontSize = 23, padding = new RectOffset() };
            _touchTutorialNext = new GUIStyle(_btnGoldStyle) { fontSize = 21, padding = new RectOffset() };
        }

        private void DrawTouchTutorialLine(Rect line, string text, int size, Color tint, float alpha)
        {
            if (string.IsNullOrEmpty(text)) return;
            _touchTutorialMeasure.text = text;
            _touchTutorialText.fontSize = size;
            float width = _touchTutorialText.CalcSize(_touchTutorialMeasure).x;
            if (width > line.width)
                _touchTutorialText.fontSize = Mathf.Max(14, Mathf.FloorToInt(size * line.width / width));
            GUI.color = Color.white;
            tint.a = alpha;
            DrawShadowedLabel(line, text, _touchTutorialText, tint, 0.92f * alpha);
        }

        private void DrawTouchTutorialContent(Rect row, TutorialPromptAction action, string fallback,
            string title, string detail, Color accent, float alpha, bool next = false)
        {
            GUI.color = Color.white;
            Rect icon = new Rect(row.x + 12f, row.center.y - 27f, 54f, 54f);
            if (Event.current.type == EventType.Repaint)
            {
                GUI.BeginClip(icon);
                try
                {
                    Rect local = new Rect(0f, 0f, icon.width, icon.height);
                    if (DrawTouchPrompt(local, action, alpha) < 1f)
                    {
                        if (fallback == "blood_anim" || fallback == "rose_anim")
                            local = new Rect(9f, 9f, 36f, 36f);
                        DrawTutorialSpriteIcon(fallback, local, alpha);
                    }
                }
                finally
                {
                    GUI.EndClip();
                    GUI.color = Color.white;
                }
            }

            float left = icon.xMax + 6f;
            float width = row.xMax - left - (next ? 144f : 72f);
            bool twoLines = !string.IsNullOrEmpty(detail);
            DrawTouchTutorialLine(new Rect(left, row.center.y - (twoLines ? 32f : 18f), width, 36f),
                title, 24, accent, alpha);
            if (twoLines)
                DrawTouchTutorialLine(new Rect(left, row.center.y + 3f, width, 29f),
                    detail, 19, Color.white, alpha);
        }

        private void DrawTouchTutorialStep(Rect r, int step, TutorialStepVisual vis, float alpha, float pulse)
        {
            EnsureTouchTutorialStyles();
            if (TutorialStepHasMiniDiorama(step) && Event.current.type == EventType.Repaint)
            {
                // Seule la scène est découpée. Les particules peuvent traverser la séparation
                // vers le compteur, sans passer sur les instructions ni sur le reste du HUD.
                Rect scene = new Rect(r.x + 10f, r.y + 6f, r.width - 20f, 68f);
                GUI.BeginClip(scene);
                try
                {
                    DrawTutorialDiorama(new Rect(0f, 0f, scene.width, scene.height),
                        step == (int)TutorialStep.AscendAtAltar, alpha);
                }
                finally
                {
                    GUI.EndClip();
                }
            }

            int index = step > (int)TutorialStep.CharmKiss ? step - 1 : step;
            const int count = TutorialTotalSteps - 1;
            Rect row = new Rect(r.x, r.yMax - 84f, r.width, 78f);
            bool next = CanShowReplayNextButton(step);
            string detail = GetTouchTutorialInstruction((TutorialStep)step, ref vis);
            DrawTouchTutorialContent(row, vis.PromptAction, vis.FallbackIconKey, vis.ActionVerb, detail, vis.Accent, alpha, next);
            DrawTouchTutorialLine(new Rect(row.xMax - 64f, row.y + 53f, 54f, 24f),
                $"{index + 1}/{count}", 17, Color.white, alpha);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (GUI.Button(new Rect(row.xMax - 64f, row.y + 5f, 54f, 48f), "x", _touchTutorialClose))
                SkipTutorial();
            else if (next && GUI.Button(new Rect(row.xMax - 136f, row.y + 13f, 64f, 52f), "OK >", _touchTutorialNext))
            {
                if (step >= TutorialTotalSteps - 1) CompleteTutorial();
                else AdvanceTutorialStep(step + 1);
            }
            DrawTutorialProgress(r, index, count, vis.Accent, alpha, pulse);
        }

        private string GetTouchTutorialInstruction(TutorialStep step, ref TutorialStepVisual vis)
        {
            switch (step)
            {
                case TutorialStep.Move:
                    vis.ActionVerb = CrimsonLoc.Pick6("Glisse le joystick pour avancer", "Drag the stick to move", "Mueve el joystick para avanzar",
                        "Zieh den Stick zum Laufen", "Trascina il joystick per muoverti", "Arraste o controle para andar");
                    break;
                case TutorialStep.CharmGirl:
                    return CrimsonLoc.Pick6("Ton aura la charme automatiquement", "Your aura charms her automatically", "Tu aura la encanta al acercarte",
                        "Deine Aura verzaubert sie automatisch", "La tua aura la incanta automaticamente", "Sua aura a encanta automaticamente");
                case TutorialStep.SacrificeAtAltar:
                    if (IsTutorialAltarRitualPending())
                    {
                        vis.PromptAction = TutorialPromptAction.None;
                        vis.FallbackIconKey = "blood_anim";
                        vis.ActionVerb = CrimsonLoc.Pick6("Sacrifice en cours", "Sacrifice in progress", "Sacrificio en curso",
                            "Opferung läuft", "Sacrificio in corso", "Sacrifício em andamento");
                        break;
                    }
                    if (GetTotalGirls() == 0)
                    {
                        vis.ActionVerb = CrimsonLoc.Pick6("Approche une fille", "Approach a girl", "Acércate a una chica",
                            "Geh zu einem Mädchen", "Avvicinati a una ragazza", "Aproxime-se de uma garota");
                        break;
                    }
                    if (!CanSacrificeAt(true))
                    {
                        vis.PromptAction = TutorialPromptAction.None;
                        vis.FallbackIconKey = "altar";
                        vis.ActionVerb = CrimsonLoc.Pick6("Autel bloqué", "Altar blocked", "Altar bloqueado",
                            "Altar gesperrt", "Altare bloccato", "Altar bloqueado");
                        break;
                    }
                    if (IsPlayerAtAltar())
                    {
                        vis.PromptAction = TutorialPromptAction.None;
                        vis.FallbackIconKey = "altar";
                        vis.ActionVerb = CrimsonLoc.Pick6("Reste dans le cercle", "Stay in the circle", "Quédate en el círculo",
                            "Bleib im Kreis", "Resta nel cerchio", "Fique no círculo");
                    }
                    else
                    {
                        vis.ActionVerb = CrimsonLoc.Pick6("Guide la foule vers l’autel", "Lead the crowd to the altar", "Guía al grupo al altar",
                            "Führe die Gruppe zum Altar", "Guida il gruppo all’altare", "Leve o grupo até o altar");
                    }
                    return CrimsonLoc.Pick6("Le sacrifice est automatique dans le cercle", "The sacrifice is automatic inside the circle", "El sacrificio es automático en el círculo",
                        "Im Kreis wird automatisch geopfert", "Il sacrificio è automatico nel cerchio", "O sacrifício é automático no círculo");
                case TutorialStep.UnlockDash:
                    if (vis.PromptAction == TutorialPromptAction.OpenGrimoire)
                        vis.ActionVerb = CrimsonLoc.Pick6("Ouvre le Livre et achète le Dash", "Open the Book and buy Dash", "Abre el Libro y compra Dash",
                            "Öffne das Buch und kaufe Dash", "Apri il Libro e compra Dash", "Abra o Livro e compre Dash");
                    break;
                case TutorialStep.UseDash:
                    vis.ActionVerb = CrimsonLoc.Pick6("Touche Dash pour esquiver", "Tap Dash to dodge", "Toca Dash para esquivar",
                        "Tippe zum Ausweichen auf Dash", "Tocca Dash per schivare", "Toque em Dash para desviar");
                    return CrimsonLoc.Pick6("Tu es invincible pendant le Dash", "You’re invincible during a Dash", "Eres invencible durante el Dash",
                        "Beim Dash bist du unverwundbar", "Sei invincibile durante il Dash", "Você fica invencível durante o Dash");
                case TutorialStep.ClimbTree:
                    if (vis.PromptAction == TutorialPromptAction.ClimbTree)
                        vis.ActionVerb = CrimsonLoc.Pick6("Touche Arbre pour grimper", "Tap Tree to climb", "Toca Árbol para subir",
                            "Tippe zum Klettern auf Baum", "Tocca Albero per salire", "Toque em Árvore para subir");
                    else
                        return CrimsonLoc.Pick6("Le bouton Arbre apparaît à proximité", "The Tree button appears nearby", "El botón Árbol aparece al acercarte",
                            "In der Nähe erscheint die Baumtaste", "Il pulsante Albero appare vicino al tronco", "O botão Árvore aparece ao se aproximar");
                    break;
                case TutorialStep.UpgradeLook:
                    if (IsPlayerClimbingOrDropping())
                    {
                        vis.PromptAction = TutorialPromptAction.ClimbTree;
                        vis.ActionVerb = CrimsonLoc.Pick6("Touche Arbre pour descendre", "Tap Tree to climb down", "Toca Árbol para bajar",
                            "Tippe zum Absteigen auf Baum", "Tocca Albero per scendere", "Toque em Árvore para descer");
                        return CrimsonLoc.Pick6("Après 2 s, ennemis et foule fuient", "After 2s, enemies and followers flee", "Tras 2 s, enemigos y seguidoras huyen",
                            "Nach 2 s fliehen Gegner und Gefolge", "Dopo 2 s fuggono nemici e seguaci", "Após 2 s, inimigos e seguidoras fogem");
                    }
                    if (!_drawerOpen)
                        vis.ActionVerb = CrimsonLoc.Pick6("Ouvre le Livre et achète un Look", "Open the Book and buy a Look", "Abre el Libro y compra un Estilo",
                            "Öffne das Buch und kaufe einen Stil", "Apri il Libro e compra uno Stile", "Abra o Livro e compre um Estilo");
                    break;
                case TutorialStep.BuyRelic:
                    if (!_drawerOpen)
                        vis.ActionVerb = CrimsonLoc.Pick6("Livre > Éternel > Reliques", "Book > Eternal > Relics", "Libro > Eterno > Reliquias",
                            "Buch > Ewig > Relikte", "Libro > Eterno > Reliquie", "Livro > Eterno > Relíquias");
                    break;
                case TutorialStep.AscendAtAltar:
                    if (!_drawerOpen)
                        vis.ActionVerb = CrimsonLoc.Pick6("Livre > Éternel > Ascension", "Book > Eternal > Ascend", "Libro > Eterno > Ascender",
                            "Buch > Ewig > Aufstieg", "Libro > Eterno > Ascendi", "Livro > Eterno > Ascender");
                    return CrimsonLoc.Pick6("La mort efface tes Roses, l’Ascension les garde", "Death costs you Roses. Ascending keeps them.", "Al morir pierdes Rosas, al ascender las guardas",
                        "Tod kostet Rosen. Aufstieg bewahrt sie.", "Perdi le Rose se muori, le tieni se ascendi", "Ao morrer perde Rosas, ao ascender as mantém");
            }
            return null;
        }
    }
}
