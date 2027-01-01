using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // AVIS UNIQUES SUR LA PROGRESSION (apres le tutoriel, une seule fois chacun)
        // =====================================================================
        private const int ContextTipBitRunRestart = 1 << 3;
        private const int ContextTipBitAscendReady = 1 << 4;
        private const int ContextTipBitDeathRisk = 1 << 5;
        private const int ProgressTipMinRoses = 3;
        private const float ProgressTipDangerRadius = 5f;

        private static bool IsProgressTip(TutorialContextTipKind kind)
        {
            return kind == TutorialContextTipKind.RunRestart
                || kind == TutorialContextTipKind.AscendReady
                || kind == TutorialContextTipKind.DeathRisk;
        }

        private void TryTriggerProgressTips()
        {
            const int all = ContextTipBitRunRestart | ContextTipBitAscendReady | ContextTipBitDeathRisk;
            if ((_state.tutorialContextTipsSeen & all) == all) return;
            if (_contextTipActive != TutorialContextTipKind.None || !_state.tutorialCompleted) return;
            if (_isDead || _showVictoryOverlay || _state.eternalNightAchieved || _bossActive) return;
            if (IsAscensionAnimActive() || IsMorganaDuelActive() || IsMorganaOpeningVisitBlocking() || ShouldDrawTutorialOverlay()) return;

            if (!IsTutorialContextTipSeen(ContextTipBitDeathRisk) && HasPermanentProgressToLose() && IsPredatorClose())
            {
                TryTriggerContextTip(TutorialContextTipKind.DeathRisk, ContextTipBitDeathRisk);
                return;
            }

            if (_state.semesters <= 0) return;

            if (_state.runBlood < 500.0)
            {
                TryTriggerContextTip(TutorialContextTipKind.RunRestart, ContextTipBitRunRestart);
                return;
            }

            if (!IsTutorialContextTipSeen(ContextTipBitAscendReady)
                && !IsAscensionBlockedByVarehim()
                && CrimsonBalance.CalcRunPrestigePoints(_state, false, false) >= ProgressTipMinRoses)
                TryTriggerContextTip(TutorialContextTipKind.AscendReady, ContextTipBitAscendReady);
        }

        private bool HasPermanentProgressToLose()
        {
            return _state.roses > 0 || CrimsonBalance.CalcTotalMetaLevelsBought(_state) > 0;
        }

        private bool IsPredatorClose()
        {
            if (IsGodModeActive() || IsPeacefulEternalNightActive()) return false;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || e.IsVictoryFleeing) continue;
                if ((e.Pos - _playerPos).sqrMagnitude <= ProgressTipDangerRadius * ProgressTipDangerRadius) return true;
            }
            return false;
        }

        private void DrawProgressTipContent(Rect r, Color accent, float alpha)
        {
            string icon;
            string title;
            string sub;
            switch (_contextTipActive)
            {
                case TutorialContextTipKind.RunRestart:
                    icon = "blood_anim";
                    title = CrimsonLoc.Pick6("Nouvelle run : la lune recommence", "New run: the moon starts over", "Nueva partida: la luna vuelve a empezar", "Neuer Lauf: Der Mond beginnt von vorn", "Nuova run: la luna ricomincia", "Nova partida: a lua recomeca");
                    sub = CrimsonLoc.Pick6("Tes Roses et reliques te rendent plus fort.", "Your Roses and relics make you stronger.", "Tus Rosas y reliquias te hacen mas fuerte.", "Deine Rosen und Relikte machen dich starker.", "Le tue Rose e reliquie ti rendono piu forte.", "Suas Rosas e reliquias deixam voce mais forte.");
                    break;
                case TutorialContextTipKind.AscendReady:
                {
                    int gain = Mathf.Max(1, CrimsonBalance.CalcRunPrestigePoints(_state, false, false));
                    string key = GetActionHint("grimoire");
                    icon = "rose_anim";
                    title = CrimsonLoc.Pick6($"Ascension possible : +{gain} Roses", $"You can ascend: +{gain} Roses", $"Ya puedes ascender: +{gain} Rosas", $"Aufstieg moglich: +{gain} Rosen", $"Puoi ascendere: +{gain} Rose", $"Voce ja pode ascender: +{gain} Rosas");
                    sub = _touchMode
                        ? CrimsonLoc.Pick6("Livre > Éternel. Bonus à l’autel.", "Book > Eternal. Bonus at the altar.", "Libro > Eterno. Bonificación en el altar.",
                            "Buch > Ewig. Bonus am Altar.", "Libro > Eterno. Bonus all’altare.", "Livro > Eterno. Bônus no altar.")
                        : CrimsonLoc.Pick6($"[{key}] -> ETERNEL. Bonus a l'autel.", $"[{key}] -> ETERNAL. Bonus at the altar.", $"[{key}] -> ETERNO. Ganas mas en el altar.", $"[{key}] -> EWIG. Bonus am Altar.", $"[{key}] -> ETERNO. Bonus all'altare.", $"[{key}] -> ETERNO. Bonus no altar.");
                    break;
                }
                default:
                    icon = "threat";
                    title = CrimsonLoc.Pick6("Attention : mourir te fait perdre tes Roses", "Careful: if you die, you lose your Roses", "Cuidado: si mueres, pierdes tus Rosas", "Vorsicht: Beim Tod verlierst du deine Rosen", "Attento: se muori, perdi le tue Rose", "Cuidado: se morrer, voce perde suas Rosas");
                    sub = CrimsonLoc.Pick6("Et tes reliques. L'Ascension les garde.", "And your relics. Ascending keeps them.", "Y tus reliquias. Al ascender las conservas.", "Und deine Relikte. Der Aufstieg bewahrt sie.", "E le reliquie. Ascendendo le conservi.", "E suas reliquias. Ao ascender, voce as mantem.");
                    break;
            }

            if (_touchMode)
            {
                DrawTouchTutorialContent(r, TutorialPromptAction.None, icon, title, sub, accent, alpha);
                return;
            }

            GUI.color = Color.white;
            DrawTutorialSpriteIcon(icon, new Rect(r.x + 14f, r.y + (r.height - 30f) * 0.5f, 26f, 26f), alpha);
            float tx = r.x + 50f;
            float tw = Mathf.Max(60f, r.xMax - tx - 30f);
            DrawShadowedLabel(new Rect(tx, r.y + 6f, tw, 22f), title, _boldStyle, new Color(accent.r, accent.g, accent.b, alpha), 0.86f * alpha);
            DrawShadowedLabel(new Rect(tx, r.y + 28f, tw, 18f), sub, _tutorialFlowLabelStyle, new Color(0.96f, 0.90f, 0.91f, alpha), 0.82f * alpha);
        }

        // Etape Ascension du tutoriel : la regle essentielle, en une ligne
        private void DrawTutorialAscensionRuleLine(Rect area, float alpha)
        {
            GUI.color = Color.white;
            Color bad = GameCatalog.Hex("#fb7185");
            Color good = GameCatalog.Hex("#86efac");
            float leftW = area.width * 0.42f;
            DrawShadowedLabel(new Rect(area.x, area.y, leftW, area.height),
                CrimsonLoc.Pick6("Mort : Roses perdues", "Death: Roses lost", "Si mueres: pierdes Rosas", "Tod: Rosen verloren", "Morte: Rose perse", "Morte: perde as Rosas"),
                _tutorialFlowLabelStyle, new Color(bad.r, bad.g, bad.b, alpha), 0.84f * alpha);
            DrawShadowedLabel(new Rect(area.x + leftW, area.y, area.width - leftW, area.height),
                CrimsonLoc.Pick6("Ascension : lune a 0, Roses gardees", "Ascend: moon to 0, Roses kept", "Si asciendes: luna a 0, guardas Rosas", "Aufstieg: Mond auf 0, Rosen bleiben", "Ascendi: luna a 0, Rose conservate", "Ao ascender: lua a 0, Rosas mantidas"),
                _tutorialFlowLabelStyle, new Color(good.r, good.g, good.b, alpha), 0.84f * alpha);
        }
    }
}
