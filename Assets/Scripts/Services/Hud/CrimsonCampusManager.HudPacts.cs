using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PACTES DE SANG OPTIONNELS (+25% A +100% ROSES ETERNELLES)
        // =====================================================================
        private struct BloodPactDef
        {
            public BloodPactFlags Flag;
            public string IconKey;
            public int BonusPct;
            public string NameFr;
            public string NameEn;
            public string NameEs;
            public string DescFr;
            public string DescEn;
            public string DescEs;
        }

        private static readonly BloodPactDef[] BloodPactCatalog =
        {
            new BloodPactDef
            {
                Flag = BloodPactFlags.NoShield,
                IconKey = "wolf",
                BonusPct = 25,
                NameFr = "Meute Enragee",
                NameEn = "Enraged Pack",
                NameEs = "Manada Furiosa",
                DescFr = "+1 ennemi max et encerclement plus serre (+25% Roses).",
                DescEn = "+1 max enemy and tighter flanking encirclement (+25% Roses).",
                DescEs = "+1 enemigo max y flanqueo mas cerrado (+25% Rosas)."
            },
            new BloodPactDef
            {
                Flag = BloodPactFlags.FastDawn,
                IconKey = "sun",
                BonusPct = 35,
                NameFr = "Aube Rapide",
                NameEn = "Fast Dawn",
                NameEs = "Alba Rapida",
                DescFr = "Paliers de nuit acceleres (3m00), Battues et projecteurs plus tot.",
                DescEn = "Night phases advance faster (3m00), earlier Raids and spotlights.",
                DescEs = "Fases nocturnas mas rapidas (3m00), Batidas y focos antes."
            },
            new BloodPactDef
            {
                Flag = BloodPactFlags.PermanentHunt,
                IconKey = "hunter",
                BonusPct = 40,
                NameFr = "Traque Permanente",
                NameEn = "Permanent Hunt",
                NameEs = "Caza Permanente",
                DescFr = "Menace min N.1 (+1), jauge Chasseur >= 35%, traque continue.",
                DescEn = "Threat min Lv.1 (+1), Hunter gauge >= 35%, constant pursuit.",
                DescEs = "Amenaza min Nv.1 (+1), barra Cazador >= 35%, caza continua."
            }
        };

        private bool CanEditActiveRunPacts()
        {
            return _state != null
                && !_isDead
                && !_state.eternalNightAchieved
                && _state.runBlood < 100.0
                && _state.runSurvivalTimeSec < 45f;
        }

        private void ToggleBloodPact(BloodPactFlags flag)
        {
            if (_state == null) return;

            int bit = (int)flag;
            _state.pendingBloodPacts ^= bit;
            bool nowOn = (_state.pendingBloodPacts & bit) != 0;

            if (CanEditActiveRunPacts())
            {
                _state.activeBloodPacts = _state.pendingBloodPacts;
                _state.bloodShieldsLeft = 0;
                if (CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt))
                    _hunterHeat = Mathf.Max(_hunterHeat, 35f);
                _currentNightPhase = CrimsonBalance.CalcNightPhase(_state);
                _lastThreatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            }

            _audio?.Play(nowOn ? "meta_buy" : "buy");
            SaveGame(false);
        }

        private void DrawPrestigePactsSubTab()
        {
            bool liveEdit = CanEditActiveRunPacts();
            int activePct = CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts);
            int pendingPct = CrimsonBalance.CalcBloodPactBonusPct(_state.pendingBloodPacts);

            GUILayout.BeginVertical(_cardBuyStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Box(PixelSpriteFactory.GetUiIcon("pact"), GUIStyle.none, GUILayout.Width(_touchMode ? 40f : 22f), GUILayout.Height(_touchMode ? 40f : 22f));
            GUILayout.BeginVertical();
            GUILayout.Label(CrimsonLoc.Pick6(
                $"PACTES DE SANG  (+{activePct}% Roses actifs)",
                $"BLOOD PACTS  (+{activePct}% active Roses)",
                $"PACTOS DE SANGRE  (+{activePct}% Rosas activas)",
                $"BLUTPAKTE  (+{activePct}% Rosen aktiv)",
                $"PATTI DI SANGUE  (+{activePct}% Rose attive)",
                $"PACTOS DE SANGUE  (+{activePct}% Rosas ativas)"), GrimoireStyle(_boldStyle, 23));
            string modeTxt = liveEdit
                ? CrimsonLoc.Pick("Debut de run : les pactes s'appliquent immediatement.", "Run start: pacts apply immediately.", "Inicio de partida: se aplican al instante.")
                : CrimsonLoc.Pick6($"En cours de run : selectionne pour la prochaine run (+{pendingPct}%).", $"Mid-run: selections apply on next run (+{pendingPct}%).", $"En curso: se aplican en la proxima partida (+{pendingPct}%).", $"Laufender Lauf: Auswahl gilt ab dem nachsten Lauf (+{pendingPct}%).", $"Partita in corso: valgono dalla prossima partita (+{pendingPct}%).", $"Em andamento: valem na proxima partida (+{pendingPct}%).");
            GUILayout.Label(modeTxt, GrimoireStyle(_smallStyle, 21));
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(5);

            EnsureUpgradeCardStyles();
            for (int i = 0; i < BloodPactCatalog.Length; i++)
            {
                BloodPactDef p = BloodPactCatalog[i];
                bool isPendingOn = CrimsonBalance.HasPendingPact(_state, p.Flag);
                bool isActiveOn = CrimsonBalance.HasPact(_state, p.Flag);
                int pactActionIdx = _grimoireFrameActionCursor;
                string pactHoverKey = "card_pact_" + i;
                bool pactSelected = IsGrimoireCardSelected(pactActionIdx, pactHoverKey, out _);

                GUILayout.BeginVertical(pactSelected ? _ucSelectedCardStyle : _ucBlackCardStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Box(PixelSpriteFactory.GetUiIcon(p.IconKey), GUIStyle.none, GUILayout.Width(_touchMode ? 40f : 24f), GUILayout.Height(_touchMode ? 40f : 24f));
                GUILayout.BeginVertical();
                string title = CrimsonLoc.Pick(p.NameFr, p.NameEn, p.NameEs) + $"  (+{p.BonusPct}% " + T("Roses") + ")";
                GUILayout.Label(title, GrimoireStyle(_boldStyle, 23));
                GUILayout.Label(CrimsonLoc.Pick(p.DescFr, p.DescEn, p.DescEs), GrimoireStyle(_smallStyle, 21));
                if (!liveEdit && isActiveOn != isPendingOn)
                {
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label(isPendingOn
                        ? CrimsonLoc.Pick("Actif a la prochaine run", "Active next run", "Activo proxima partida")
                        : CrimsonLoc.Pick("Desactive a la prochaine run", "Disabled next run", "Desactivado proxima partida"), GrimoireStyle(_keyStyle, 19));
                    GUI.color = prev;
                }
                GUILayout.EndVertical();

                string btnLbl = isPendingOn ? T("ACTIF") : CrimsonLoc.Pick("ACTIVER", "ENABLE", "ACTIVAR");
                if (DrawGrimoireActionButton("pact_" + i, btnLbl, pactSelected ? _ucSelectedBtnStyle : _ucBlackBtnStyle, true, false, isPendingOn, true, GUILayout.Width(_touchMode ? 136f : 76f), GUILayout.Height(_touchMode ? 68f : 34f)))
                {
                    BloodPactFlags flag = p.Flag;
                    QueueGrimoireAction(() => ToggleBloodPact(flag));
                }

                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                Rect pactCardR = GUILayoutUtility.GetLastRect();
                if (Event.current != null && Event.current.type == EventType.Repaint && pactSelected)
                {
                    DrawGrimoireCardFocusHighlight(pactCardR);
                }
                bool pactInView = Event.current != null && IsGrimoirePointInViewport(Event.current.mousePosition);
                TrackHudHover(pactHoverKey, pactCardR, pactInView, false);
                GUILayout.Space(4);
            }

            if (!liveEdit && _state.pendingBloodPacts != _state.activeBloodPacts)
            {
                GUILayout.Space(4);
                string restartLbl = CrimsonLoc.Pick6(
                    $"APPLIQUER & NOUVELLE RUN (+{pendingPct}%)",
                    $"APPLY & NEW RUN (+{pendingPct}%)",
                    $"APLICAR Y NUEVA PARTIDA (+{pendingPct}%)",
                    $"ANWENDEN & NEUER LAUF (+{pendingPct}%)",
                    $"APPLICA E NUOVA PARTITA (+{pendingPct}%)",
                    $"APLICAR E NOVA PARTIDA (+{pendingPct}%)");
                if (DrawGrimoireActionButton("pact_apply_restart", restartLbl, _btnGoldStyle, true, GUILayout.Height(_touchMode ? 68f : 34f)))
                {
                    OpenConfirm(
                        T("PACTES DE SANG"),
                        CrimsonLoc.Pick6(
                            $"Recommencer une run avec +{pendingPct}% Roses ?\nLe sang de la run en cours sera reinitialise.",
                            $"Start a new run with +{pendingPct}% Roses?\nCurrent run blood will be reset.",
                            $"Reiniciar partida con +{pendingPct}% Rosas?\nSe reiniciara la sangre actual.",
                            $"Neuen Lauf mit +{pendingPct}% Rosen starten?\nDas Blut des aktuellen Laufs wird zuruckgesetzt.",
                            $"Iniziare una nuova partita con +{pendingPct}% Rose?\nIl sangue della partita attuale sara azzerato.",
                            $"Comecar nova partida com +{pendingPct}% Rosas?\nO sangue da partida atual sera zerado."),
                        () =>
                        {
                            CloseDrawerAndMerchant();
                            ResetRunKeepMeta();
                            SaveGame(false);
                            ShowToast(CrimsonLoc.Pick6($"Pactes de Sang scelles (+{pendingPct}% Roses) !", $"Blood Pacts sealed (+{pendingPct}% Roses)!", $"Pactos de Sangre sellados (+{pendingPct}% Rosas)!", $"Blutpakte besiegelt (+{pendingPct}% Rosen)!", $"Patti di Sangue sigillati (+{pendingPct}% Rose)!", $"Pactos de Sangue selados (+{pendingPct}% Rosas)!"));
                        });
                }
            }
        }

        private int _deathPactFocusIdx;
        private float _deathPadRepeatH;
        private float _deathInputGraceTimer;

        private void HandleDeathScreenGamepadInput()
        {
            if (_showConfirmModal || _modalClosedThisFrame)
                return;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_deathInputGraceTimer > 0f)
            {
                _deathInputGraceTimer = Mathf.Max(0f, _deathInputGraceTimer - udt);
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A) || PadDown(PadButton.Start))
                    SkipDeathFall();
                return;
            }
            if (_deathPadRepeatH > 0f)
                _deathPadRepeatH = Mathf.Max(0f, _deathPadRepeatH - udt);

            if (Input.GetKeyDown(KeyCode.Escape) || PadDown(PadButton.B))
            {
                TriggerQuitConfirm();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Space)
                || PadDown(PadButton.A)
                || PadDown(PadButton.Start)
                || PadDown(PadButton.X))
                RestartAfterDeath(false);
        }

        // Ligne compacte de selection des Pactes de Sang dans l'ecran de Mort (avant Nouvelle Run)
        private void DrawDeathPactSelector(Rect r)
        {
            int pendingPct = CrimsonBalance.CalcBloodPactBonusPct(_state.pendingBloodPacts);
            Color prev = GUI.color;
            GUI.Box(r, GUIContent.none, _cardStyle);

            GUI.color = GameCatalog.Hex("#f2cc72");
            string lbRb = $"{CrimsonGamepadLabels.LeftBumper()}/{CrimsonGamepadLabels.RightBumper()}";
            string toggleBtn = CrimsonGamepadLabels.North();
            string hdr = _usingGamepad
                ? CrimsonLoc.Pick6(
                    $"Pactes (+{pendingPct}% Roses)  |  [{lbRb}] Choisir  [{toggleBtn}] Activer",
                    $"Pacts (+{pendingPct}% Roses)  |  [{lbRb}] Select  [{toggleBtn}] Toggle",
                    $"Pactos (+{pendingPct}% Rosas)  |  [{lbRb}] Elegir  [{toggleBtn}] Activar",
                    $"Pakte (+{pendingPct}% Rosen)  |  [{lbRb}] Wahlen  [{toggleBtn}] Aktivieren",
                    $"Patti (+{pendingPct}% Rose)  |  [{lbRb}] Scegli  [{toggleBtn}] Attiva",
                    $"Pactos (+{pendingPct}% Rosas)  |  [{lbRb}] Escolher  [{toggleBtn}] Ativar")
                : CrimsonLoc.Pick6(
                    $"Pactes de Sang (prochaine run) : +{pendingPct}% Roses",
                    $"Blood Pacts (next run): +{pendingPct}% Roses",
                    $"Pactos de Sangre (proxima): +{pendingPct}% Rosas",
                    $"Blutpakte (nachster Lauf): +{pendingPct}% Rosen",
                    $"Patti di Sangue (prossima partita): +{pendingPct}% Rose",
                    $"Pactos de Sangue (proxima partida): +{pendingPct}% Rosas");
            GUI.Label(new Rect(r.x + 8f, r.y + 3f, r.width - 16f, 18f), hdr, _centerBoldStyle);
            GUI.color = Color.white;

            float gap = 6f;
            float btnW = (r.width - 16f - gap * 2f) / 3f;
            float btnY = r.y + 23f;
            for (int i = 0; i < BloodPactCatalog.Length; i++)
            {
                BloodPactDef p = BloodPactCatalog[i];
                bool on = CrimsonBalance.HasPendingPact(_state, p.Flag);
                string shortLbl = CrimsonLoc.Pick(p.NameFr, p.NameEn, p.NameEs) + $" +{p.BonusPct}%";
                Rect br = new Rect(r.x + 8f + i * (btnW + gap), btnY, btnW, 24f);
                if (DrawBloodyButton("death_pact_" + i, br, shortLbl, on ? _btnRedStyle : _btnDarkStyle))
                {
                    _deathPactFocusIdx = i;
                    int bit = (int)p.Flag;
                    _state.pendingBloodPacts ^= bit;
                    _audio?.Play((_state.pendingBloodPacts & bit) != 0 ? "meta_buy" : "buy");
                    SaveGame(false);
                }
                if (_usingGamepad && _deathPactFocusIdx == i)
                {
                    DrawPauseFocusFrame(br, true);
                }
            }

            GUI.color = prev;
        }
    }
}
