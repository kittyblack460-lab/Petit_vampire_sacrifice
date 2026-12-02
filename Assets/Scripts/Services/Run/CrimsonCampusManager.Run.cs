using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void TriggerDeath(EnemyKind killer, string deathSource = "melee", string bossName = null)
        {
            RecordRunEndTelemetry("death", killer, deathSource, bossName);
            ResetTreeClimbState();
            _isDead = true;
            _pointerTarget = null;
            _dashTimer = 0f;
            _crimsonFlashAlpha = 0.7f;
            TriggerShake(0.45f, 0.55f);
            _audio.Play("death");

            _deathTitle = T("VOUS ETES MORT");
            if (killer == EnemyKind.HunterElite)
                _deathReason = CrimsonLoc.Pick(
                    "Un Inquisiteur d'Argent vous a transperce. Esquivez ses salves d'argent au Bat Dash !",
                    "A Silver Inquisitor pierced you. Dodge his silver volleys with Bat Dash!",
                    "Un Inquisidor de Plata te atraveso. Esquiva sus rafagas de plata con el Bat Dash!");
            else if (killer == EnemyKind.Exorcist)
                _deathReason = CrimsonLoc.Pick(
                    "Un Exorciste vous a purifie par l'eau benite. Contournez ou survolez les cercles au Bat Dash !",
                    "An Exorcist purified you with holy water. Curve around or Bat Dash over the circles!",
                    "Un Exorcista te purifico con agua bendita. Rodea o cruza los circulos con Bat Dash!");
            else if (killer == EnemyKind.Hunter)
                _deathReason = CrimsonLoc.Pick(
                    "Un Chasseur de Vampire vous a rattrape. Sacrifiez votre meute avant que la notoriete n'explose !",
                    "A Vampire Hunter caught you. Sacrifice your pack before notoriety explodes!",
                    "Un Cazador de Vampiros te alcanzo. Sacrifica tu manada antes de que explote la notoriedad!");
            else if (killer == EnemyKind.WerewolfAlpha)
                _deathReason = CrimsonLoc.Pick(
                    "Un Loup-Garou Alpha vous a dechiquete. Esquivez ses bonds telegraphies ou tentez l'Ascension !",
                    "An Alpha Werewolf tore you apart. Dodge its telegraphed leaps or try Ascension!",
                    "Un Hombre Lobo Alfa te desgarro. Esquiva sus saltos telegrafiados o intenta la Ascension!");
            else
                _deathReason = CrimsonLoc.Pick(
                    "Un Loup-Garou attire par votre sang vous a devore. Depensez votre sang ou declenchez une Ascension !",
                    "A Werewolf drawn by your blood devoured you. Spend your blood or trigger an Ascension!",
                    "Un Hombre Lobo atraido por tu sangre te devoro. Gasta tu sangre o inicia una Ascension!");

            int potential = CrimsonBalance.CalcRunPrestigePoints(_state, false, false);
            int salvaged = CrimsonBalance.CalcRunPrestigePoints(_state, false, true);
            _state.roses += salvaged;
            _state.lifetimeRoses += salvaged;
            _state.totalRuns++;
            _state.runInProgressAlive = false;
            _state.EnsureValid();
            _deathSalvagedRoses = salvaged;
            _deathLostRoses = Math.Max(0, potential - salvaged);

            SaveGame(false);
        }

        private void RestartAfterDeath(bool openEternalGrimoire = false)
        {
            _isDead = false;
            ResetRunKeepMeta();
            SaveGame(false);
            if (openEternalGrimoire)
            {
                _activeMerchantPanel = 0;
                _activeTab = 1;
                _prestigeSubTab = 1;
                _drawerOpen = true;
                _grimoireFocusIdx = 0;
                _shopScroll.y = 0f;
                ShowToast(CrimsonLoc.Pick("Grimoire Eternel ouvert. Investis tes Roses Eternelles !", "Eternal Grimoire opened. Invest your Eternal Roses!", "Grimorio Eterno abierto. Invierte tus Rosas Eternas!"));
            }
            else
            {
                ShowToast(IsDashUnlocked()
                    ? CrimsonLoc.Pick("Nouvelle run commencee. Utilise le Dash Chauve-Souris pour esquiver !", "New run started. Use Bat Dash to dodge!", "Nueva partida iniciada. Usa el Dash Murcielago para esquivar!")
                    : CrimsonLoc.Pick("Nouvelle run commencee. Sacrifie a l'Autel pour debloquer le Dash !", "New run started. Sacrifice at the Altar to unlock Dash!", "Nueva partida iniciada. Sacrifica en el Altar para desbloquear el Dash!"));
            }
        }

        private void ResetRunKeepMeta()
        {
            _state.EnsureValid();
            _state.blood = CrimsonBalance.CalcStartBlood(_state);
            _state.runBlood = 0.0;
            for (int i = 0; i < _state.girlCounts.Length; i++)
            {
                _state.girlCounts[i] = 0;
                _state.sacrificedCounts[i] = 0;
            }
            _state.upgrades.Clear();
            _state.repGlamour = 0;
            _state.repBoots = 0;
            _state.repParty = 0;
            _state.repRitual = 0;
            _state.repWard = 0;
            _state.repTithe = 0;
            _state.moonCharge = 0f;
            _state.moonTimeLeft = 0f;
            _state.runMaxThreatTier = 0;
            _state.runMaxRank = 1;
            _state.runHuntedSacrifices = 0;
            _state.runPerfectDodges = 0;
            _state.runSurvivalTimeSec = 0f;
            _state.runInProgressAlive = false;
            _state.activeBloodPacts = _state.pendingBloodPacts;
            _state.bloodShieldsLeft = 0;
            _state.EnsureValid();

            ClearList(_followers);
            ClearList(_roamingGirls);
            _girlSpawnSeq = 0;
            ClearEnemies();
            ClearHolyWaterZones();
            ClearProjectiles();
            ClearBossEntities();
            ClearMysteryNpcEntities();
            ClearRitualsAndParticles();
            ResetTreeClimbState();
            ResetTreeReactionsState();
            ResetNightAndRaidsState();
            ResetSolarSpotlightsForRun();
            _specialEnemyCheckTimer = 8f;

            _playerPos = WorldConfig.PlayerStartPos;
            _pointerTarget = null;
            _altarTimer = 0f;
            _pulseCooldown = 0f;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _dashCooldown = 0f;
            _hunterHeat = 0f;
            _hunterCheckTimer = hunterCheckInterval;
            _werewolfCheckTimer = werewolfCheckInterval;
            _passiveBloodAccum = 0.0;
            _passiveBloodTickTimer = 0f;
            _lastThreatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            _followerRedIntensity = 0f;
            _isDead = false;
            _deathSalvagedRoses = 0;
            _deathLostRoses = 0;

            UpdateAltarAscensionVisual(true);
            UpdateBloodShieldVisual(0f);
            ResetHudAnimationsOnRestart();
            ResetRankVisualState();

            for (int i = 0; i < 14; i++) SpawnRoamingGirl();
            RefreshPlayerSprite();
            ResetRunTelemetry();
        }

        private void ResetEverythingInternal()
        {
            PlayerPrefs.DeleteKey(WorldConfig.SaveKey);
            PlayerPrefs.DeleteKey(WorldConfig.LegacySaveKeyV3);
            PlayerPrefs.DeleteKey(WorldConfig.LegacySaveKeyV2);
            PlayerPrefs.Save();

            bool keepSound = _state != null ? _state.soundOn : true;
            _state = new SaveState { soundOn = keepSound };
            _state.EnsureValid();
            ResetRunKeepMeta();
            InitTutorial();
            InitEternalMoon();
            InitMissions();
            InitBossSystem();
            InitMysteryNpcs();
            InitCampusMerchants();
            InitProgressiveUnlocks();
        }

        private void ClearList(List<GirlEntity> list)
        {
            foreach (GirlEntity g in list) if (g.Go != null) Destroy(g.Go);
            list.Clear();
        }

        private void ClearEnemies()
        {
            foreach (EnemyEntity e in _enemies) if (e.Go != null) Destroy(e.Go);
            _enemies.Clear();
        }

        private void ClearProjectiles()
        {
            foreach (ProjectileEntity p in _projectiles) if (p.Go != null) Destroy(p.Go);
            _projectiles.Clear();
        }

        private void ClearRitualsAndParticles()
        {
            foreach (SacrificeGhost g in _sacrificeGhosts) { if (g.Go) Destroy(g.Go); if (g.BeamGo) Destroy(g.BeamGo); }
            _sacrificeGhosts.Clear();
            foreach (RitualSigilFx fx in _ritualFx) { if (fx.Go) Destroy(fx.Go); if (fx.Wave1Go) Destroy(fx.Wave1Go); if (fx.Wave2Go) Destroy(fx.Wave2Go); }
            _ritualFx.Clear();
            foreach (ParticleFx p in _particles) if (p.Go) Destroy(p.Go);
            _particles.Clear();
            _floatLabels.Clear();
            _fx?.ClearTransientFx();
        }

        private string GetCurrentZoneName()
        {
            if (_playerPos.x < 34f && _playerPos.y > 38f) return "BIBLIOTHEQUE";
            if (_playerPos.x > 56f && _playerPos.y > 38f) return "CAFE LUNAIRE";
            if (_playerPos.x < 34f && _playerPos.y < 27f) return "SORORITE";
            if (_playerPos.x > 56f && _playerPos.y < 27f) return "OBSERVATOIRE";
            return "COUR CENTRALE";
        }

        private bool HasAffordableUpgrade()
        {
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost) return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost) return true;
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
            {
                if (GetRepLevel(rep.Id) < rep.MaxLevel && _state.blood >= GetRepCost(rep)) return true;
            }
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
            {
                if (!_state.upgrades.Contains(u.Id) && _state.blood >= u.Cost) return true;
            }
            if (IsCurrentSealReadyForBoss()) return true;
            if (CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false) >= 1) return true;
            foreach (MetaUpgradeDef m in GameCatalog.MetaUpgrades)
            {
                int lvl = CrimsonBalance.GetMetaLevel(_state, m.Id);
                if (lvl < m.MaxLevel && _state.roses >= CrimsonBalance.GetMetaUpgradeCost(m, lvl)) return true;
            }
            return false;
        }

        private Rect GetTopLeftHudRect()
        {
            double passive = _state != null ? CrimsonBalance.CalcPassiveBloodPerSec(_state, GetBloodMultiplier()) : 0.0;
            int girls = _state != null ? GetTotalGirls() : 0;

            float w = 188f;
            if (passive > 0.0) w += 68f;
            if (girls >= 2) w += 66f;

            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return new Rect(14f, 14f + introSlide, w, 46f);
        }

        private Rect GetRankMiniBarRect()
        {
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return new Rect(14f, 64f + introSlide, 188f, 28f);
        }

        private Rect GetEternalMoonMiniBarRect()
        {
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return new Rect(14f, 96f + introSlide, 188f, 26f);
        }

        private Rect GetBottomDockRect()
        {
            float dockW = 232f;
            float dockH = 84f;
            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * 98f;
            return new Rect(cx - dockW * 0.5f, UiH - dockH - 14f + introSlide, dockW, dockH);
        }

        private bool IsPointerOverUi()
        {
            if (_onLandingScreen) return true;
            float s = GetUiScale();
            Vector2 m = new Vector2(Input.mousePosition.x / s, (Screen.height - Input.mousePosition.y) / s);
            if (_drawerAnimT > 0.05f)
            {
                float shopW = GetDrawerWidth();
                if (m.x >= UiW - shopW * _drawerAnimT - 14f) return true;
            }
            if (GetTopLeftHudRect().Contains(m)) return true;
            if (GetRankMiniBarRect().Contains(m)) return true;
            if (!_isDead && !_showVictoryOverlay && GetSurvivalTimerRect().Contains(m)) return true;
            if (GetEternalMoonMiniBarRect().Contains(m)) return true;
            if (GetBottomDockRect().Contains(m)) return true;
            if (!_drawerOpen && !IsPlayerClimbingOrDropping() && HasAffordableBloodUpgrade() && GetUpgradeIncentiveRect(GetBottomDockRect()).Contains(m)) return true;
            if (new Rect(UiW - 154f, 12f, 144f, 152f).Contains(m)) return true;
            return false;
        }
    }
}
