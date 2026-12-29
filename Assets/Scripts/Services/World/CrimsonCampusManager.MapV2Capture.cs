#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Audit de placement, essai du changement de decor et vues de CrimsonCI.CaptureMapV2.</summary>
    public partial class CrimsonCampusManager
    {
        private struct MapV2Shot
        {
            public string File;
            public int Art;       // 0 = original, 1 = v2
            public Vector2 Center;
            public float Size;    // demi-hauteur de la camera
            public int Night;     // 0 = temps calme, 2 = pluie
            public float Moon;    // > 0 = Lune de Sang
            public Vector2 Player;
            public int Tier;      // palier de l'autel, 0 a 3
            public int Sacrifice; // 0 = aucun, 1 = rituel en cours, 2 = impact
            public int Cast;      // 0 = personne, sinon CastGirls, CastEnemies, CastBosses, CastSeals, CastMorgana
            public bool LowFx;    // effets "Bas" : sans la couche de lumiere
        }

        private static readonly MapV2Shot[] MapV2Shots =
        {
            Shot("01_vue_ensemble", 1, 51.975f, 37.54f, 39f),
            Shot("02_place_centrale", 1, 51.975f, 35.8f, 9.8f),
            Shot("03_bibliotheque", 1, 19.64f, 58.6f, 9.8f),
            Shot("04_cafe", 1, 83.16f, 58.6f, 9.8f),
            Shot("05_sororite", 1, 20.21f, 13.4f, 9.8f),
            Shot("06_observatoire", 1, 83.48f, 13.4f, 9.8f),
            Shot("07_pelouse_ouest", 1, 17.6f, 31.5f, 9.8f),
            Shot("08_pelouse_est", 1, 86.4f, 44.0f, 9.8f),
            Shot("09_pluie", 1, 51.975f, 33.0f, 9.8f, 2),
            Shot("10_lune_de_sang", 1, 51.975f, 33.0f, 9.8f, 0, 60f),
            Shot("11_original_place_centrale", 0, 51.975f, 35.8f, 9.8f),
            Shot("12_original_bibliotheque", 0, 19.64f, 58.6f, 9.8f),
            ShotAt("13_autel_palier_0", 51.975f, 37.9f, 5.6f, 54.4f, 33.4f, 0),
            ShotAt("14_autel_palier_1", 51.975f, 37.9f, 5.6f, 54.4f, 33.4f, 1),
            ShotAt("15_autel_palier_2", 51.975f, 37.9f, 5.6f, 54.4f, 33.4f, 2),
            ShotAt("16_autel_palier_3", 51.975f, 37.9f, 5.6f, 54.4f, 33.4f, 3),
            ShotAt("17_sacrifice_rituel", 51.975f, 39.0f, 7.6f, 51.975f, 37.2f, 2, 1),
            ShotAt("18_sacrifice_impact", 51.975f, 39.0f, 7.6f, 51.975f, 37.2f, 2, 2),
            ShotAt("19_lampadaire_vampire", 42.16f, 46.5f, 3.4f, 42.75f, 44.9f, 0),
            ShotAt("20_allee_de_nuit", 51.975f, 22.4f, 9.8f, 51.975f, 19.6f, 0),
            CastShot("21_etudiantes", CastGirls, 51.975f, 29.0f, 7.0f),
            CastShot("22_etudiantes_allee", CastGirls, 51.975f, 17.0f, 7.0f),
            CastShot("23_ennemis_nuit", CastEnemies, 51.975f, 29.0f, 7.0f),
            CastShot("24_ennemis_lune_de_sang", CastEnemies, 51.975f, 29.0f, 7.0f, 0, 60f),
            CastShot("25_ennemis_pluie", CastEnemies, 51.975f, 17.0f, 7.0f, 2),
            CastShot("26_boss", CastBosses, 51.975f, 29.0f, 7.0f),
            CastShot("27_boss_des_sceaux", CastSeals, 51.975f, 29.0f, 7.0f),
            CastShot("28_morgana_poses", CastMorgana, 51.975f, 29.0f, 7.0f),
            LowFx(ShotAt("29_effets_bas_place", 51.975f, 35.8f, 9.8f, 54.4f, 33.4f, 0)),
            LowFx(Shot("30_effets_bas_pluie", 1, 51.975f, 17.0f, 9.8f, 2)),
            LowFx(Shot("31_effets_bas_lune_de_sang", 1, 51.975f, 33.0f, 9.8f, 0, 60f)),
            // Quartiers de la v3
            Shot("32_jardin_des_lecteurs", 1, 19.6f, 49.2f, 9.8f),
            Shot("33_terrasse_du_cafe", 1, 83.2f, 51.4f, 9.8f),
            Shot("34_verger", 1, 93.4f, 47.6f, 7.5f),
            Shot("35_cimetiere", 1, 13.0f, 28.6f, 8.0f),
            Shot("36_roseraie", 1, 29.0f, 28.6f, 8.0f),
            Shot("37_cour_des_sciences", 1, 74.0f, 28.6f, 8.0f),
            Shot("38_terrain_de_sport", 1, 93.0f, 28.6f, 8.0f),
            Shot("39_jardin_sororite", 1, 20.2f, 8.4f, 9.8f),
            Shot("40_allee_nord", 1, 51.975f, 62.6f, 9.8f),
            Shot("41_portail_nord", 1, 51.975f, 69.0f, 9.8f)
        };

        private static readonly double[] MapV2TierBlood = { 0.0, 1e5, 1e9, 3e12 };

        private static MapV2Shot ShotAt(string file, float x, float y, float size, float playerX, float playerY, int tier, int sacrifice = 0)
        {
            MapV2Shot shot = Shot(file, 1, x, y, size);
            shot.Player = new Vector2(playerX, playerY);
            shot.Tier = tier;
            shot.Sacrifice = sacrifice;
            return shot;
        }

        private static MapV2Shot LowFx(MapV2Shot shot)
        {
            shot.LowFx = true;
            return shot;
        }

        private static MapV2Shot CastShot(string file, int cast, float x, float y, float size, int night = 0, float moon = 0f)
        {
            MapV2Shot shot = Shot(file, 1, x, y, size, night, moon);
            shot.Player = new Vector2(x, y - 1f);
            shot.Cast = cast;
            return shot;
        }

        private static MapV2Shot Shot(string file, int art, float x, float y, float size, int night = 0, float moon = 0f)
        {
            return new MapV2Shot
            {
                File = file, Art = art, Center = new Vector2(x, y), Size = size, Night = night, Moon = moon,
                Player = new Vector2(x + 1.8f, y - 5.2f)
            };
        }

        // Suites d'images pour juger le mouvement : 12 images par seconde
        private static readonly string[] MapV2WindViews =
        {
            "34_verger", "36_roseraie", "37_cour_des_sciences", "39_jardin_sororite", "35_cimetiere", "33_terrasse_du_cafe", "41_portail_nord", "09_pluie"
        };
        private const int MapV2WindFrames = 42;
        public static int MapV2WindStepCount => MapV2WindViews.Length * MapV2WindFrames;
        public static string GetMapV2WindName(int step) => $"vent_{MapV2WindViews[step / MapV2WindFrames]}_{step % MapV2WindFrames:00}";

        public void PrepareMapV2WindStep(int step)
        {
            int index = Array.FindIndex(MapV2Shots, s => s.File == MapV2WindViews[step / MapV2WindFrames]);
            if (step % MapV2WindFrames == 0)
            {
                PrepareMapV2Shot(index);
                return;
            }
            AtmosphereFrameState frame = BuildAtmosphereFrameState(false);
            for (int i = 0; i < 5; i++) TickMapV2Shot(MapV2Shots[index], in frame);
        }

        public static int MapV2ShotCount => MapV2Shots.Length;
        public static string GetMapV2ShotName(int i) => MapV2Shots[i].File;

        /// <summary>Prepare la partie, controle le placement et le changement de decor. Renvoie les erreurs bloquantes.</summary>
        public List<string> SetupMapV2Capture()
        {
            List<string> errors = new List<string>();
            UnityEngine.Random.InitState(2026);
            Time.timeScale = 1f;
            enabled = false;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelNormal);
            CrimsonVfxSettings.SetScreenShakeEnabled(true); // sans secousses, le mode confort baisse aussi les halos
            if (_state != null)
            {
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                _state.selectedMapId = "classic";
            }

            AuditMapV2(errors);
            CheckWorldArtSwitch(errors);

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearRitualsAndParticles();
            CancelAscensionAnim();
            // Une visite de Morgana commencee au demarrage teinte la nuit et bloque l'autel
            ResetMorganaAntagonistState();
            if (_state != null) _state.morganaFinalDuelPending = false;
            _fx?.ClearTransientFx();
            return errors;
        }

        private void AuditMapV2(List<string> errors)
        {
            MapVariantDefinition original = ClassicMapVariant.Get();
            MapVariantDefinition v2 = ClassicMapVariantV2.Get();
            List<Vector2> solar = new List<Vector2>();
            for (int i = 0; i < _solarSpotlights.Count; i++) solar.Add(_solarSpotlights[i].Pivot);
            if (solar.Count == 0) errors.Add("faisceaux solaires introuvables : audit incomplet");

            MapVariantDefinition active = _activeMap;
            _activeMap = original;
            WorldPlacementAudit auditV1 = WorldPlacementAudit.Run(original, solar, IsPointBlocked, null, null);
            _activeMap = v2;
            WorldPlacementAudit auditV2 = WorldPlacementAudit.Run(v2, solar, IsPointBlocked, original, auditV1);
            CheckStandingIsSolid(v2, errors);
            _activeMap = active;

            LogAudit("ORIGINAL, defaut existant", auditV1.Errors);
            LogAudit("V2, defaut repris de l'original", auditV2.Inherited);
            LogAudit("V2, a verifier a l'oeil", auditV2.Warnings);
            LogAudit("V2, ERREUR", auditV2.Errors);
            errors.AddRange(auditV2.Errors);
        }

        // Ce qui est debout arrete le vampire, ce qui est a plat non : le joueur ne doit jamais avoir a deviner
        private void CheckStandingIsSolid(MapVariantDefinition map, List<string> errors)
        {
            int solid = map.Trees.Length + map.Lamps.Length;
            foreach (CampusSceneryData.ExtraTree t in map.Trees)
                if (!IsPointBlocked(t.Pos.x, t.Pos.y, 0.55f)) errors.Add($"arbre ({t.Pos.x:0.0} ; {t.Pos.y:0.0}) se traverse");
            foreach (Vector2 l in map.Lamps)
                if (!IsPointBlocked(l.x, l.y, 0.55f)) errors.Add($"lampadaire ({l.x:0.0} ; {l.y:0.0}) se traverse");
            foreach (CampusSceneryData.PropPlacement p in map.Props)
            {
                if (ClassicMapVariantV2.IsBorderProp(p.Kind)) continue;
                bool blocked = IsPointBlocked(p.Pos.x, p.Pos.y, 0.55f);
                if (!p.IsGroundDecal) solid++;
                if (blocked == p.IsGroundDecal) errors.Add($"{p.Kind} ({p.Pos.x:0.0} ; {p.Pos.y:0.0}) " + (blocked ? "arrete le vampire" : "se traverse"));
            }
            Debug.Log($"[MapV2Audit] obstacles hors batiments : {solid}");
        }

        private static void LogAudit(string title, List<string> lines)
        {
            Debug.Log($"[MapV2Audit] {title} : {lines.Count}");
            foreach (string line in lines) Debug.Log($"[MapV2Audit] {title} : {line}");
        }

        // Original -> v2 -> original -> v2 avec du monde sur la carte : rien ne doit disparaitre, ni finir dans un obstacle
        private void CheckWorldArtSwitch(List<string> errors)
        {
            SetMapV2Art(0);
            double blood = _state != null ? _state.runBlood : 0.0;
            int followers = _followers.Count, girls = _roamingGirls.Count, enemies = _enemies.Count;
            CampusSceneryData.ExtraTree[] trees = ClassicMapVariantV2.Get().Trees;
            Vector2 insideTree = trees[0].Pos;
            _playerPos = insideTree;
            for (int i = 0; i < _roamingGirls.Count; i++) _roamingGirls[i].Pos = trees[(i + 1) % trees.Length].Pos;
            for (int i = 0; i < _enemies.Count; i++) _enemies[i].Pos = trees[(i + 9) % trees.Length].Pos;

            for (int pass = 0; pass < 3; pass++)
            {
                SetMapV2Art(1 - pass % 2);
                string step = "changement de decor " + (pass + 1);
                if (_worldV2Active != (pass % 2 == 0)) errors.Add(step + " : mauvais decor affiche");
                if (_campusWorldRoot == null || _altarRingSr == null || _altarChargeSr == null || _altarSanctuarySr == null)
                    errors.Add(step + " : autel ou monde perdu");
                if (_followers.Count != followers || _roamingGirls.Count != girls || _enemies.Count != enemies)
                    errors.Add(step + " : des personnages ont disparu");
                if (_state != null && _state.runBlood != blood) errors.Add(step + " : la partie a change");
                if (IsPointBlocked(_playerPos.x, _playerPos.y, 0.45f)) errors.Add(step + " : joueur dans un obstacle");
                foreach (GirlEntity g in _roamingGirls)
                    if (g != null && IsPointBlocked(g.Pos.x, g.Pos.y, 0.55f)) errors.Add(step + " : etudiante dans un obstacle");
                foreach (EnemyEntity e in _enemies)
                    if (e != null && IsPointBlocked(e.Pos.x, e.Pos.y, 0.65f)) errors.Add(step + " : ennemi dans un obstacle");
            }
            if ((_playerPos - insideTree).sqrMagnitude < 0.01f) errors.Add("le joueur n'a pas ete sorti de l'arbre");
            Debug.Log($"[MapV2Audit] changement de decor : {girls} etudiantes, {enemies} ennemis, {_worldFades.Count} feuillages et toits estompables");
        }

        private void SetMapV2Art(int art)
        {
            WorldArtSetting.SetMode(art, false); // le reglage du joueur n'est pas touche
            ApplyWorldArtChange();
        }

        public void PrepareMapV2Shot(int index)
        {
            MapV2Shot shot = MapV2Shots[index];
            CrimsonVfxSettings.SetVfxLevel(shot.LowFx ? CrimsonVfxSettings.LevelLow : CrimsonVfxSettings.LevelNormal, false);
            SetMapV2Art(shot.Art);
            _currentNightPhase = shot.Night;
            if (_state != null)
            {
                _state.moonTimeLeft = shot.Moon;
                _state.runBlood = MapV2TierBlood[shot.Tier];
            }
            ClearRitualsAndParticles();
            // Noeuds, lignes et petales au sol : de plus en plus nombreux avec le palier
            _altarGroundMemory.RebuildFromSave(WorldConfig.AltarPos, shot.Tier * 12, shot.Tier >= 2 ? 4 : 0, shot.Tier >= 3 ? 2 : 0);

            _playerPos = FindSafeWalkablePos(shot.Player, 0.6f);
            _prevPlayerPosForVel = _playerPos;
            if (_playerGo != null) _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            PlaceMapV2Cast(shot.Cast, shot.Center);
            RefreshPlayerSprite();
            UpdateAuraVisual(0f);
            if (_auraSr != null) _auraSr.enabled = false; // le grand cercle de charme cache le decor

            _cam.orthographicSize = shot.Size;
            _baseCamOrthoSize = shot.Size;
            _cam.transform.position = new Vector3(shot.Center.x, shot.Center.y, -10f);

            // 4 s d'ambiance : la pluie, la Lune de Sang et la couche de lumiere atteignent leur niveau
            AtmosphereFrameState frame = BuildAtmosphereFrameState(false);
            for (int i = 0; i < 240; i++) TickMapV2Shot(shot, in frame);

            if (_altarEvolution.CurrentTier != shot.Tier)
                Debug.LogException(new InvalidOperationException(shot.File + " : palier " + _altarEvolution.CurrentTier));
            if (_fx.LightLayerVisible != (shot.Art == 1 && !shot.LowFx))
                Debug.LogException(new InvalidOperationException(shot.File + " : couche de lumiere " + (shot.Art == 1 && !shot.LowFx ? "absente" : "visible")));
            if (shot.Sacrifice > 0) PlayMapV2Sacrifice(shot, in frame);
            FinishMapV2Contours();
        }

        private void TickMapV2Shot(MapV2Shot shot, in AtmosphereFrameState frame)
        {
            const float dt = 1f / 60f;
            _fx?.Tick(dt, shot.Center, in frame);
            _altarRingSr.transform.Rotate(0f, 0f, dt * 14f);
            AltarVisualService.TickSanctuaryAura(_altarSanctuarySr, IsAltarSanctuaryActive(), false, false, ref _altarSanctuaryPulse, dt);
            UpdateAltarAscensionVisual(false);
            UpdateAltarDesign();
            _altarGroundMemory.Tick(dt, 0f);
            _altarEvolution.Tick(dt, CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood), false, _fx, out _);
            LateUpdateWorldV2(dt);
            AnimateMapV2Cast(dt);
        }

        // 20 fideles autour de l'autel : cercle, faisceaux et sceau, puis ondes et eclats
        private void PlayMapV2Sacrifice(MapV2Shot shot, in AtmosphereFrameState frame)
        {
            ClearList(_followers);
            for (int i = 0; i < 20; i++)
            {
                int type = i % GameCatalog.GirlTypes.Length;
                float angle = i * Mathf.PI * 0.1f;
                Vector2 pos = WorldConfig.AltarPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f) * (3.2f + i % 3);
                _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[type], pos, true));
                _state.girlCounts[type]++;
            }
            SacrificeCrowd(true);
            if (_ritualFx.Count == 0)
            {
                Debug.LogException(new InvalidOperationException(shot.File + " : le sacrifice n'a pas demarre (Varehim "
                    + IsAltarBlockedByVarehim() + ", Morgana " + IsAltarBlockedByMorgana() + ")"));
                return;
            }
            RitualSigilFx ritual = _ritualFx[_ritualFx.Count - 1];
            float end = shot.Sacrifice == 1 ? ritual.ClimaxTime * 0.55f : ritual.ClimaxTime + 0.2f;
            while (ritual.Elapsed < end)
            {
                UpdateSacrificeAnimations(1f / 60f);
                TickMapV2Shot(shot, in frame);
            }
        }

        public string DescribeMissingMapV2Images()
        {
            return EnvArtV2.DescribeMissing() + "\n" + EnvArtV2.DescribeRequestedMissing();
        }
    }
}
#endif
