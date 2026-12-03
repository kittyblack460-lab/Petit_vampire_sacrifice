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
            GUILayout.Box(PixelSpriteFactory.GetUiIcon("pact"), GUIStyle.none, GUILayout.Width(22), GUILayout.Height(22));
            GUILayout.BeginVertical();
            GUILayout.Label(CrimsonLoc.Pick(
                $"PACTES DE SANG  (+{activePct}% Roses actifs)",
                $"BLOOD PACTS  (+{activePct}% active Roses)",
                $"PACTOS DE SANGRE  (+{activePct}% Rosas activas)"), _boldStyle);
            string modeTxt = liveEdit
                ? CrimsonLoc.Pick("Debut de run : les pactes s'appliquent immediatement.", "Run start: pacts apply immediately.", "Inicio de partida: se aplican al instante.")
                : CrimsonLoc.Pick($"En cours de run : selectionne pour la prochaine run (+{pendingPct}%).", $"Mid-run: selections apply on next run (+{pendingPct}%).", $"En curso: se aplican en la proxima partida (+{pendingPct}%).");
            GUILayout.Label(modeTxt, _smallStyle);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(5);

            for (int i = 0; i < BloodPactCatalog.Length; i++)
            {
                BloodPactDef p = BloodPactCatalog[i];
                bool isPendingOn = CrimsonBalance.HasPendingPact(_state, p.Flag);
                bool isActiveOn = CrimsonBalance.HasPact(_state, p.Flag);

                GUILayout.BeginVertical(isPendingOn ? _cardBuyStyle : _cardStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Box(PixelSpriteFactory.GetUiIcon(p.IconKey), GUIStyle.none, GUILayout.Width(24), GUILayout.Height(24));
                GUILayout.BeginVertical();
                string title = CrimsonLoc.Pick(p.NameFr, p.NameEn, p.NameEs) + $"  (+{p.BonusPct}% " + T("Roses") + ")";
                GUILayout.Label(title, _boldStyle);
                GUILayout.Label(CrimsonLoc.Pick(p.DescFr, p.DescEn, p.DescEs), _smallStyle);
                if (!liveEdit && isActiveOn != isPendingOn)
                {
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label(isPendingOn
                        ? CrimsonLoc.Pick("Actif a la prochaine run", "Active next run", "Activo proxima partida")
                        : CrimsonLoc.Pick("Desactive a la prochaine run", "Disabled next run", "Desactivado proxima partida"), _keyStyle);
                    GUI.color = prev;
                }
                GUILayout.EndVertical();

                string btnLbl = isPendingOn ? T("ACTIF") : CrimsonLoc.Pick("ACTIVER", "ENABLE", "ACTIVAR");
                if (DrawGrimoireActionButton("pact_" + i, btnLbl, isPendingOn ? _btnRedStyle : _btnDarkStyle, true, GUILayout.Width(76), GUILayout.Height(34)))
                    ToggleBloodPact(p.Flag);

                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                GUILayout.Space(4);
            }

            if (!liveEdit && _state.pendingBloodPacts != _state.activeBloodPacts)
            {
                GUILayout.Space(4);
                string restartLbl = CrimsonLoc.Pick(
                    $"APPLIQUER & NOUVELLE RUN (+{pendingPct}%)",
                    $"APPLY & NEW RUN (+{pendingPct}%)",
                    $"APLICAR Y NUEVA PARTIDA (+{pendingPct}%)");
                if (DrawGrimoireActionButton("pact_apply_restart", restartLbl, _btnGoldStyle, true, GUILayout.Height(34)))
                {
                    OpenConfirm(
                        T("PACTES DE SANG"),
                        CrimsonLoc.Pick(
                            $"Recommencer une run avec +{pendingPct}% Roses ?\nLe sang de la run en cours sera reinitialise.",
                            $"Start a new run with +{pendingPct}% Roses?\nCurrent run blood will be reset.",
                            $"Reiniciar partida con +{pendingPct}% Rosas?\nSe reiniciara la sangre actual."),
                        () =>
                        {
                            CloseDrawerAndMerchant();
                            ResetRunKeepMeta();
                            SaveGame(false);
                            ShowToast(CrimsonLoc.Pick($"Pactes de Sang scelles (+{pendingPct}% Roses) !", $"Blood Pacts sealed (+{pendingPct}% Roses)!", $"Pactos de Sangre sellados (+{pendingPct}% Rosas)!"));
                        });
                }
            }
        }

        private int _deathPactFocusIdx;
        private float _deathPadRepeatH;
        private float _deathInputGraceTimer;

        private void HandleDeathScreenGamepadInput()
        {
            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_deathInputGraceTimer > 0f)
            {
                _deathInputGraceTimer = Mathf.Max(0f, _deathInputGraceTimer - udt);
                return;
            }
            if (_deathPadRepeatH > 0f)
                _deathPadRepeatH = Mathf.Max(0f, _deathPadRepeatH - udt);

            int navH = 0;
            if (PadDown(PadButton.LB) || PadDown(PadButton.DpadLeft) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                navH = -1;
                _deathPadRepeatH = 0.22f;
            }
            else if (PadDown(PadButton.RB) || PadDown(PadButton.DpadRight) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                navH = 1;
                _deathPadRepeatH = 0.22f;
            }
            else
            {
                float ax = CrimsonGamepad.MoveVector.x;
                if (Mathf.Abs(ax) > 0.55f)
                {
                    if (_deathPadRepeatH <= 0f)
                    {
                        navH = ax > 0f ? 1 : -1;
                        _deathPadRepeatH = 0.20f;
                    }
                }
                else _deathPadRepeatH = 0f;
            }

            if (navH != 0)
            {
                _deathPactFocusIdx = (_deathPactFocusIdx + navH + BloodPactCatalog.Length) % BloodPactCatalog.Length;
                _audio?.Play("woo");
                return;
            }
            if ((PadDown(PadButton.Y) || Input.GetKeyDown(KeyCode.E)) && _state != null)
            {
                int idx = Mathf.Clamp(_deathPactFocusIdx, 0, BloodPactCatalog.Length - 1);
                int bit = (int)BloodPactCatalog[idx].Flag;
                _state.pendingBloodPacts ^= bit;
                _audio?.Play((_state.pendingBloodPacts & bit) != 0 ? "meta_buy" : "buy");
                SaveGame(false);
                return;
            }

            if (PadDown(PadButton.X) || PadDown(PadButton.Select) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab))
                RestartAfterDeath(true);
            else if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A) || PadDown(PadButton.Start))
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
                ? CrimsonLoc.Pick(
                    $"Pactes (+{pendingPct}% Roses)  |  [{lbRb}] Choisir  [{toggleBtn}] Activer",
                    $"Pacts (+{pendingPct}% Roses)  |  [{lbRb}] Select  [{toggleBtn}] Toggle",
                    $"Pactos (+{pendingPct}% Rosas)  |  [{lbRb}] Elegir  [{toggleBtn}] Activar")
                : CrimsonLoc.Pick(
                    $"Pactes de Sang (prochaine run) : +{pendingPct}% Roses",
                    $"Blood Pacts (next run): +{pendingPct}% Roses",
                    $"Pactos de Sangre (proxima): +{pendingPct}% Rosas");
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
