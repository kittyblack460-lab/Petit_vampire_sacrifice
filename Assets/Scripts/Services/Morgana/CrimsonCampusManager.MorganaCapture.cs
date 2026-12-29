using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CAPTURES DU VRAI DUEL DE MORGANA, HUD COMPRIS (option -captureMorgana <dossier>)
        // -capturePart stills|duel|deaths : une seule partie (a lancer cote a cote)
        // -captureMap <id> : carte (classic, cloister, alleys, ballroom)   -captureLang <0-5>
        // 1) planches : chaque etape, chaque annonce d'attaque, changement d'acte, final
        // 2) duel entier joue par un robot avec les vraies regles, journal [MorganaCapture]
        // 3) message de mort de chaque attaque, reprise du duel sans rien perdre, mort hors duel
        // =====================================================================
        private bool _morganaCaptureImmune;
        private readonly Dictionary<string, int> _morganaCaptureHits = new Dictionary<string, int>();

        private void NoteMorganaCaptureHit(string key)
        {
            _morganaCaptureHits.TryGetValue(key, out int n);
            _morganaCaptureHits[key] = n + 1;
        }

        private void PrepareMorganaCapture(string mapId)
        {
            _isDead = false;
            _showVictoryOverlay = false;
            _godModeEnabled = false; // en memoire seulement : la preference du joueur n'est pas touchee
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialStep = TutorialTotalSteps, tutorialContextTipsSeen = ~0, semesters = 3, totalRuns = 4 };
            foreach (string id in new[] { "charm_pulse", "bat_dash", "hair", "eyes", "fangs", "cape" }) _state.upgrades.Add(id);
            _state.eternalNightAchieved = mapId != "classic";
            _state.EnsureValid();
            if (GetActiveMap().Id != mapId) SwitchMapVariant(mapId, false);
            ResetRunKeepMeta();
            foreach (string id in new[] { "charm_pulse", "bat_dash", "hair", "eyes", "fangs", "cape" })
                if (!_state.upgrades.Contains(id)) _state.upgrades.Add(id);
            _state.eternalNightAchieved = false; // sinon le duel refuse de demarrer sur les cartes New Game+
            _state.blood = _state.runBlood = CrimsonBalance.BloodGoalTarget;
            _state.morganaIntroVisitSeen = true;
            _state.morganaTauntStage = _state.morganaPendingTauntStage = 2;
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            _morganaCaptureHits.Clear();
            ClearEnemies();
        }

        private IEnumerator RunMorganaCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            if (!int.TryParse(GetCliArgValue("-captureLang"), out int lang)) lang = 0;
            CrimsonLoc.SetLanguage(lang);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            string mapId = GetCliArgValue("-captureMap");
            if (string.IsNullOrEmpty(mapId)) mapId = "classic";

            string part = GetCliArgValue("-capturePart");
            bool all = string.IsNullOrEmpty(part);
            _morganaCaptureImmune = true;
            if (all || part == "stills") yield return RunMorganaStills(outDir, mapId);
            if (all || part == "duel") yield return RunMorganaBotDuel(Path.Combine(outDir, "duel"), mapId);
            _morganaCaptureImmune = false;
            if (all || part == "deaths") yield return RunMorganaDeathChecks(outDir, mapId);
            Debug.Log("[MorganaCapture] termine");
            Application.Quit();
        }

        private IEnumerator MorganaWait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private IEnumerator MorganaShot(string outDir, string name)
        {
            _toasts.Clear();
            DismissActiveContextTip();
            yield return CaptureScreenshotToFile(Path.Combine(outDir, name + ".png"));
        }

        private void SkipMorganaIntroForCapture()
        {
            _morganaModeElapsed = MorganaDuelIntroSec - 0.05f;
        }

        // Repousse toutes les attaques, pour n'en montrer qu'une a la fois
        private void HoldMorganaAttacks()
        {
            ClearMorganaDuelHazards();
            _morganaOrbCooldown = _morganaCurseCooldown = _morganaTeleportCooldown = 60f;
            _morganaBeamCooldown = _morganaMirageCooldown = _morganaSoulStealCooldown = 60f;
            _morganaLanceStormCooldown = _morganaCometCooldown = _morganaShockwaveCooldown = 60f;
        }

        private void AddFollowersForCapture(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GirlArchetype type = GameCatalog.GirlTypes[(i * 2) % GameCatalog.GirlTypes.Length];
                float ang = i * 2.4f;
                _followers.Add(CreateGirlEntity(type, _playerPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.6f, true));
                _state.girlCounts[type.Index]++;
            }
        }

        private void BreakAllMorganaAnchorsForCapture()
        {
            for (int i = _morganaAnchors.Count - 1; i >= 0; i--) BreakMorganaAnchor(_morganaAnchors[i], "stand");
        }

        private IEnumerator RunMorganaStills(string outDir, string mapId)
        {
            PrepareMorganaCapture(mapId);
            TryStartMorganaFinalDuel();
            yield return MorganaWait(1.6f);
            yield return MorganaShot(outDir, "01_intro_titre");
            yield return MorganaWait(3.9f);
            yield return MorganaShot(outDir, "02_intro_replique");
            yield return MorganaWait(3.0f);
            yield return MorganaShot(outDir, "03_intro_fin");
            while (_morganaMode == MorganaMode.DuelIntro) yield return null;
            HoldMorganaAttacks();
            yield return MorganaWait(1.0f);
            yield return MorganaShot(outDir, "04_etape_orbes");

            // Loin de l'autel : Morgana et le but restent-ils visibles ou indiques ?
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -15f);
            yield return MorganaWait(1.0f);
            yield return MorganaShot(outDir, "05_etape_orbes_loin");
            BreakAllMorganaAnchorsForCapture();
            yield return MorganaWait(1.4f);
            AddFollowersForCapture(3);
            yield return MorganaWait(0.8f);
            yield return MorganaShot(outDir, "06_etape_charme");
            AddFollowersForCapture(GetMorganaMinRitualFollowers());
            yield return MorganaWait(1.0f);
            yield return MorganaShot(outDir, "07_etape_frapper");

            // Annonces d'attaque, une par une, en milieu puis en fin de preparation, puis lancees
            _morganaDuelPhase = 3;
            _morganaAltarSealed = false;
            MorganaPreShootKind[] kinds = { MorganaPreShootKind.OrbFan, MorganaPreShootKind.CurseWave, MorganaPreShootKind.EclipseBeams, MorganaPreShootKind.LanceStorm, MorganaPreShootKind.Shockwave };
            for (int k = 0; k < kinds.Length; k++)
            {
                HoldMorganaAttacks();
                _playerPos = WorldConfig.AltarPos + new Vector2(-3.4f, -4.2f);
                yield return MorganaWait(0.7f);
                BeginMorganaPreShoot(kinds[k], kinds[k] == MorganaPreShootKind.OrbFan ? GetMorganaOrbWarnSec() : 0.95f);
                yield return MorganaWait(0.45f);
                yield return MorganaShot(outDir, $"1{k}a_{kinds[k]}_annonce");
                while (_morganaPreShootKind == kinds[k]) yield return null;
                yield return MorganaWait(0.30f);
                yield return MorganaShot(outDir, $"1{k}b_{kinds[k]}_debut");
                yield return MorganaWait(1.00f);
                yield return MorganaShot(outDir, $"1{k}c_{kinds[k]}_suite");
                yield return MorganaWait(1.4f);
            }
            // Orbes, acte par acte : visee, verrouillage, fin d'annonce, depart, vol
            for (int act = 1; act <= 3; act++)
            {
                HoldMorganaAttacks();
                _morganaDuelPhase = act;
                _playerPos = WorldConfig.AltarPos + new Vector2(2.4f, -4.6f);
                yield return MorganaWait(0.7f);
                BeginMorganaPreShoot(MorganaPreShootKind.OrbFan, GetMorganaOrbWarnSec());
                float[] marks = { 0.25f, 0.45f, 0.92f };
                string[] names = { "visee", "verrou", "plein" };
                for (int m = 0; m < marks.Length; m++)
                {
                    while (_morganaPreShootKind == MorganaPreShootKind.OrbFan && GetMorganaPreShootProgress01() < marks[m]) yield return null;
                    yield return MorganaShot(outDir, $"18_orbes_acte{act}_{m + 1}_{names[m]}");
                }
                while (IsMorganaPreShooting()) yield return null;
                yield return MorganaWait(0.08f);
                yield return MorganaShot(outDir, $"18_orbes_acte{act}_4_depart");
                yield return MorganaWait(0.45f);
                yield return MorganaShot(outDir, $"18_orbes_acte{act}_5_vol");
                yield return MorganaWait(1.2f);
            }
            HoldMorganaAttacks();
            SpawnMorganaTrackingComet();
            yield return MorganaWait(0.8f);
            yield return MorganaShot(outDir, "15_comete");
            HoldMorganaAttacks();
            SpawnMorganaMiragePair();
            yield return MorganaWait(0.8f);
            yield return MorganaShot(outDir, "16_mirages");

            // Teleportation : marque au sol, puis depart et arrivee
            HoldMorganaAttacks();
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -8f);
            _morganaTeleportCooldown = 0f;
            yield return MorganaWait(0.6f);
            yield return MorganaShot(outDir, "17_teleport_marque");
            while (_morganaTeleportTelegraphLeft > 0f) yield return null;
            yield return MorganaWait(0.16f);
            yield return MorganaShot(outDir, "17_teleport_arrivee");
            _morganaDuelPhase = 1;

            // Frappe a l'autel, vue par vue
            HoldMorganaAttacks();
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -0.4f);
            if (_followers.Count < GetMorganaMinRitualFollowers()) AddFollowersForCapture(GetMorganaMinRitualFollowers());
            float start = Time.realtimeSinceStartup;
            for (int f = 0; f < 16; f++)
            {
                yield return MorganaShot(outDir, $"20_frappe_{f:D2}_{(Time.realtimeSinceStartup - start) * 1000f:0000}ms");
                yield return MorganaWait(0.14f);
            }
        }

        // Joue le duel avec les vraies regles : orbes, charme (aura + baiser), autel. Invulnerable, touches comptees.
        private IEnumerator RunMorganaBotDuel(string outDir, string mapId)
        {
            Directory.CreateDirectory(outDir);
            PrepareMorganaCapture(mapId);
            TryStartMorganaFinalDuel();
            SkipMorganaIntroForCapture();
            while (_morganaMode == MorganaMode.DuelIntro) yield return null;

            float start = Time.realtimeSinceStartup;
            float nextShot = 0f, nextLog = 0f;
            int shot = 0, lastSeals = _morganaShieldSeals, lastPhase = _morganaDuelPhase, strikes = 0, orbWaves = 1;
            int lastAnchors = CountActiveMorganaAnchors();
            int sideStep = 1;
            Vector2 stuckPos = _playerPos;
            float stuckT = 0f;
            Debug.Log($"[MorganaCapture] duel carte={mapId} cristaux={_morganaShieldMaxSeals} fidelesMin={GetMorganaMinRitualFollowers()} ancres={lastAnchors}");
            while (IsMorganaDuelActive() && _morganaMode != MorganaMode.DuelDefeat && Time.realtimeSinceStartup - start < 240f)
            {
                float t = Time.realtimeSinceStartup - start;
                int anchors = CountActiveMorganaAnchors();
                if (anchors > lastAnchors) { orbWaves++; Debug.Log($"[MorganaCapture] t={t:0.0} nouvelles ancres={anchors} acte={_morganaDuelPhase}"); }
                lastAnchors = anchors;
                if (_morganaShieldSeals != lastSeals)
                {
                    strikes++;
                    Debug.Log($"[MorganaCapture] t={t:0.0} frappe {strikes} cristaux {lastSeals}->{_morganaShieldSeals} mode={_morganaMode}");
                    lastSeals = _morganaShieldSeals;
                }
                if (_morganaDuelPhase != lastPhase)
                {
                    lastPhase = _morganaDuelPhase;
                    Debug.Log($"[MorganaCapture] t={t:0.0} acte {lastPhase}");
                }

                Vector2 goal = _playerPos;
                float best = float.MaxValue;
                if (anchors > 0)
                {
                    foreach (MorganaEclipseAnchor a in _morganaAnchors)
                        if (a.Active && Vector2.Distance(a.Pos, _playerPos) < best) { best = Vector2.Distance(a.Pos, _playerPos); goal = a.Pos; }
                }
                else if (GetMorganaEffectiveRitualFollowers() >= GetMorganaMinRitualFollowers()) goal = WorldConfig.AltarPos;
                else
                {
                    foreach (GirlEntity g in _roamingGirls)
                    {
                        float d = Vector2.Distance(g.Pos, _playerPos);
                        if (d < best && Vector2.Distance(g.Pos, WorldConfig.AltarPos) < MorganaArenaRadius - 1.5f) { best = d; goal = g.Pos; }
                    }
                    if (best < 4.5f) TriggerCharmPulse();
                }
                // Contourne un obstacle quand il n'avance plus
                stuckT += Time.unscaledDeltaTime;
                if (stuckT > 0.5f)
                {
                    if (Vector2.Distance(stuckPos, _playerPos) < 0.4f && Vector2.Distance(goal, _playerPos) > 1.5f)
                    {
                        sideStep = -sideStep;
                        Vector2 d = (goal - _playerPos).normalized;
                        _playerPos += new Vector2(-d.y, d.x) * (1.4f * sideStep);
                    }
                    stuckPos = _playerPos;
                    stuckT = 0f;
                }
                _pointerTarget = goal;

                if (t >= nextLog)
                {
                    nextLog = t + 5f;
                    Debug.Log($"[MorganaCapture] t={t:0.0} mode={_morganaMode} acte={_morganaDuelPhase} ancres={anchors} fideles={GetTotalGirls()}/{GetMorganaMinRitualFollowers()} libres={_roamingGirls.Count}");
                }
                if (t >= nextShot)
                {
                    nextShot = t + 0.75f;
                    yield return CaptureScreenshotToFile(Path.Combine(outDir, $"{shot++:D3}_acte{_morganaDuelPhase}.png"));
                }
                else yield return null;
            }

            string hits = "";
            foreach (KeyValuePair<string, int> kv in _morganaCaptureHits) hits += $" {kv.Key}={kv.Value}";
            Debug.Log($"[MorganaCapture] fin t={Time.realtimeSinceStartup - start:0.0} frappes={strikes} vaguesAncres={orbWaves} cristaux={_morganaShieldSeals} mode={_morganaMode} touches:{hits}");
            for (int f = 0; f < 26 && _morganaMode == MorganaMode.DuelDefeat; f++)
            {
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"final_{f:D2}.png"));
                yield return MorganaWait(0.16f);
            }
            yield return MorganaWait(1.2f);
            int lamps = 0, lampsOff = 0;
            foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
            {
                if (!sr.name.StartsWith("Lamp_") && !sr.name.StartsWith("Prop_brazier_")) continue;
                lamps++;
                if (!sr.enabled) lampsOff++;
            }
            Debug.Log($"[MorganaCapture] victoire={IsVictorySequenceActive()} mode={_morganaMode} lampes={lamps} eteintes={lampsOff}");
        }

        private IEnumerator RunMorganaDeathChecks(string outDir, string mapId)
        {
            foreach (string key in new[] { "morgana_orb", "morgana_lance", "morgana_curse", "morgana_comet", "morgana_beam", "morgana_shockwave" })
            {
                CancelVictoryForCapture();
                PrepareMorganaCapture(mapId);
                TryStartMorganaFinalDuel();
                SkipMorganaIntroForCapture();
                while (_morganaMode == MorganaMode.DuelIntro) yield return null;
                // Etat entame : la reprise doit rendre tous les cristaux et garder la progression
                _state.roses = 7;
                _morganaDuelPhase = 2;
                _morganaShieldSeals = 2;
                AddFollowersForCapture(3);
                double bloodBefore = _state.runBlood;
                int upgradesBefore = _state.upgrades.Count;
                HandleMorganaPlayerHit(_playerPos, true, key);
                Debug.Log($"[MorganaCapture] mort {key} -> {_isDead} : {_deathReason}");
                // Quitter ici puis CONTINUER : ce que contiendrait le fichier de sauvegarde une fois relu
                MarkDeadRunForSave();
                SaveState reloaded = JsonUtility.FromJson<SaveState>(JsonUtility.ToJson(_state));
                reloaded.EnsureValid();
                Debug.Log($"[MorganaCapture] sauvegarde {key} : continuer={reloaded.runInProgressAlive} duel={reloaded.morganaFinalDuelPending} roses={reloaded.roses} sang={reloaded.runBlood}");
                yield return MorganaWait(0.3f);
                if (key == "morgana_orb")
                {
                    yield return MorganaWait(4.5f);
                    yield return MorganaShot(outDir, "30_mort_en_duel");
                }
                RestartAfterDeath();
                yield return MorganaWait(0.2f);
                Debug.Log($"[MorganaCapture] apres mort : mode={_morganaMode} ancres={_morganaAnchors.Count} orbes={_morganaOrbs.Count} cercles={_morganaCurseCircles.Count} rayons={_morganaEclipseBeams.Count} visible={IsMorganaVisibleInWorld()} etourdie={_morganaStunTimer:0.0}");
                bool kept = _state.roses == 7 && _state.runBlood >= bloodBefore && _state.upgrades.Count == upgradesBefore && _state.runInProgressAlive;
                bool restarted = _morganaMode == MorganaMode.DuelIntro && _morganaDuelPhase == 1 && _morganaShieldSeals == _morganaShieldMaxSeals && GetTotalGirls() == 0 && _followers.Count == 0;
                if (key == "morgana_orb") yield return MorganaShot(outDir, "31_reprise_replique");
                float limit = Time.realtimeSinceStartup + 6f;
                while (_morganaMode == MorganaMode.DuelIntro && Time.realtimeSinceStartup < limit) yield return null;
                bool fighting = _morganaMode == MorganaMode.DuelActive && !_isDead;
                Debug.Log($"[MorganaCapture] reprise {key} : garde={kept} recommence={restarted} combat={fighting} cristaux={_morganaShieldSeals}/{_morganaShieldMaxSeals} ancres={_morganaAnchors.Count}");
                if (key == "morgana_orb")
                {
                    yield return MorganaWait(0.6f);
                    yield return MorganaShot(outDir, "32_reprise_combat");
                }
            }

            // Hors duel, la mort reste punitive
            PrepareMorganaCapture(mapId);
            _state.runBlood = 1000.0;
            _state.roses = 7;
            TriggerDeath(EnemyKind.Hunter);
            bool wiped = _isDead && _state.roses == 0 && !_deathRetriesMorganaDuel && !_state.morganaFinalDuelPending;
            RestartAfterDeath();
            Debug.Log($"[MorganaCapture] mort hors duel : efface={wiped} sang={_state.runBlood} mode={_morganaMode}");
        }

        private void CancelVictoryForCapture()
        {
            if (IsVictorySequenceActive()) CleanupVictorySequence();
        }
    }
}
