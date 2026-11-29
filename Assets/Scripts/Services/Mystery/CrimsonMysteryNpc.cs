using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PERSONNAGES MYSTERES DU CAMPUS (6 PNJ, DEFIS DE NYX & BUFFS)
        // =====================================================================
        private bool _mysteryModalOpen;
        private float _mysteryBloodBuffTimer;
        private float _mysterySlowEnemiesTimer;

        private float _mysterySpawnTimer;
        private float _mysteryDespawnTimer;
        private float _mysteryAnimTimer;
        private int _mysteryAnimFrame;
        private int _mysteryModalOpenedFrame;
        private float _mysteryModalInputLockTimer;

        private MysteryNpcDef _activeMysteryDef;
        private GameObject _activeMysteryGo;
        private SpriteRenderer _activeMysterySr;
        private GameObject _activeMysteryAuraGo;
        private SpriteRenderer _activeMysteryAuraSr;
        private Vector2 _activeMysteryPos;

        // Defi temporise de Nyx (0 = aucun, 1 = Charme 5 fideles, 2 = 2 Esquives Parfaites)
        private int _nyxChallengeType;
        private int _nyxChallengeProgress;
        private int _nyxChallengeTarget;
        private int _nyxChallengeRewardRoses;
        private float _nyxChallengeTimer;
        private float _nyxChallengeMaxDuration = 30f;

        private static readonly Vector2[] MysteryLandmarkSpots = new Vector2[]
        {
            new Vector2(19.25f, 49.72f), // Devant Bibliotheque
            new Vector2(32.45f, 50.82f), // Allee Nord-Ouest
            new Vector2(79.20f, 49.72f), // Devant Cafe Lunaire
            new Vector2(66.00f, 50.82f), // Allee Nord-Est
            new Vector2(19.25f, 22.22f), // Devant Sororite
            new Vector2(33.00f, 21.78f), // Allee Sud-Ouest
            new Vector2(79.20f, 22.22f), // Devant Observatoire
            new Vector2(66.00f, 21.78f), // Allee Sud-Est
            new Vector2(49.50f, 57.20f), // Portail Nord
            new Vector2(49.50f, 15.40f), // Portail Sud
            new Vector2(26.95f, 35.75f), // Allee Ouest
            new Vector2(72.05f, 35.75f), // Allee Est
            new Vector2(36.85f, 35.75f), // Bordure Plaza Ouest
            new Vector2(62.15f, 35.75f), // Bordure Plaza Est
            new Vector2(41.80f, 45.98f), // Coin Nord-Ouest Plaza
            new Vector2(57.20f, 45.98f), // Coin Nord-Est Plaza
            new Vector2(41.80f, 25.52f), // Coin Sud-Ouest Plaza
            new Vector2(57.20f, 25.52f)  // Coin Sud-Est Plaza
        };

        private double GetMysteryBloodBuffMult()
        {
            return _mysteryBloodBuffTimer > 0f ? 1.75 : 1.0;
        }

        private float GetMysteryEnemySpeedMult()
        {
            return _mysterySlowEnemiesTimer > 0f ? 0.5f : 1.0f;
        }

        private void InitMysteryNpcs()
        {
            ClearMysteryNpcEntities();
            _mysteryBloodBuffTimer = 0f;
            _mysterySlowEnemiesTimer = 0f;
            _mysterySpawnTimer = UnityEngine.Random.Range(50f, 75f);
        }

        private void ClearMysteryNpcEntities()
        {
            if (_activeMysteryGo != null) Destroy(_activeMysteryGo);
            if (_activeMysteryAuraGo != null) Destroy(_activeMysteryAuraGo);
            _activeMysteryGo = null;
            _activeMysterySr = null;
            _activeMysteryAuraGo = null;
            _activeMysteryAuraSr = null;
            _activeMysteryDef = null;
            _activeMysteryPos = Vector2.zero;

            _mysteryModalOpen = false;
            _mysteryDespawnTimer = 0f;
            _mysteryAnimTimer = 0f;
            _mysteryAnimFrame = 0;
            _mysteryModalInputLockTimer = 0f;

            _nyxChallengeType = 0;
            _nyxChallengeProgress = 0;
            _nyxChallengeTarget = 0;
            _nyxChallengeRewardRoses = 0;
            _nyxChallengeTimer = 0f;
        }

        private void UpdateMysteryNpc(float dt)
        {
            if (_state == null) return;

            if (_mysteryBloodBuffTimer > 0f)
                _mysteryBloodBuffTimer = Mathf.Max(0f, _mysteryBloodBuffTimer - dt);

            if (_mysterySlowEnemiesTimer > 0f)
                _mysterySlowEnemiesTimer = Mathf.Max(0f, _mysterySlowEnemiesTimer - dt);

            if (_nyxChallengeType > 0 && _nyxChallengeTimer > 0f && !_mysteryModalOpen && !_isDead)
            {
                _nyxChallengeTimer = Mathf.Max(0f, _nyxChallengeTimer - dt);
                if (_nyxChallengeTimer <= 0f)
                {
                    _nyxChallengeType = 0;
                    _nyxChallengeProgress = 0;
                    _nyxChallengeTarget = 0;
                    _nyxChallengeRewardRoses = 0;
                    ShowToast(CrimsonLoc.Pick("Le defi de Nyx a expire...", "Nyx's challenge expired...", "El desafio de Nyx expiro..."));
                }
            }

            if (_mysteryModalOpen)
            {
                if (_activeMysteryDef == null)
                {
                    _mysteryModalOpen = false;
                    return;
                }

                AnimateActiveMysteryNpc(dt);

                if (_mysteryModalInputLockTimer > 0f)
                {
                    _mysteryModalInputLockTimer = Mathf.Max(0f, _mysteryModalInputLockTimer - Mathf.Min(0.06f, Time.unscaledDeltaTime));
                }
                else if (Time.frameCount != _mysteryModalOpenedFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || PadDown(PadButton.A))
                        ExecuteMysteryChoice(1);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || PadDown(PadButton.X) || PadDown(PadButton.Y))
                        ExecuteMysteryChoice(2);
                    else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.Escape) || PadDown(PadButton.B))
                        ExecuteMysteryChoice(3);
                }
                return;
            }

            if (_activeMysteryDef != null && _activeMysteryGo != null)
            {
                AnimateActiveMysteryNpc(dt);

                _mysteryDespawnTimer -= dt;
                if (_mysteryDespawnTimer <= 0f)
                {
                    string vanishedName = T(_activeMysteryDef.Name);
                    DespawnActiveMysteryNpc(false);
                    ShowToast(CrimsonLoc.Pick(vanishedName + " s'est evanoui dans la brume...", vanishedName + " vanished into the mist...", vanishedName + " se desvanecio en la niebla..."));
                    _mysterySpawnTimer = UnityEngine.Random.Range(95f, 130f);
                }
                return;
            }

            if (_isDead || IsTutorialSafePhase() || IsBossActive)
                return;

            _mysterySpawnTimer -= dt;
            if (_mysterySpawnTimer <= 0f)
            {
                if (!TrySpawnMysteryNpc())
                    _mysterySpawnTimer = 12f;
            }
        }

        private void AnimateActiveMysteryNpc(float dt)
        {
            if (_activeMysteryDef == null || _activeMysteryGo == null) return;

            _mysteryAnimTimer += dt;
            int nextFrame = Mathf.FloorToInt(_mysteryAnimTimer * 2.4f) % 2;
            if (nextFrame != _mysteryAnimFrame || (_activeMysterySr != null && _activeMysterySr.sprite == null))
            {
                _mysteryAnimFrame = nextFrame;
                if (_activeMysterySr != null)
                    _activeMysterySr.sprite = BossMysterySpriteAtlas.GetMysteryNpcSprite(_activeMysteryDef.Id, _mysteryAnimFrame);
            }

            float bob = Mathf.Sin(_mysteryAnimTimer * 2.8f) * 0.12f;
            _activeMysteryGo.transform.position = new Vector3(_activeMysteryPos.x, _activeMysteryPos.y + bob, 0f);
            if (_activeMysterySr != null)
                _activeMysterySr.sortingOrder = Mathf.RoundToInt(-_activeMysteryPos.y * 100f);

            if (_activeMysteryAuraGo != null)
            {
                _activeMysteryAuraGo.transform.position = new Vector3(_activeMysteryPos.x, _activeMysteryPos.y + 0.15f, 0f);
                _activeMysteryAuraGo.transform.Rotate(0f, 0f, dt * 34f);
                float pulseScale = 1.0f + 0.12f * Mathf.Sin(_mysteryAnimTimer * 3.8f);
                _activeMysteryAuraGo.transform.localScale = new Vector3(pulseScale, pulseScale, 1f);
                if (_activeMysteryAuraSr != null)
                {
                    Color ac = _activeMysteryDef.AuraColor;
                    ac.a = 0.62f + 0.26f * Mathf.Sin(_mysteryAnimTimer * 4.2f);
                    _activeMysteryAuraSr.color = ac;
                }
            }
        }

        private bool TrySpawnMysteryNpc()
        {
            if (_state == null || GameCatalog.MysteryNpcs == null || GameCatalog.MysteryNpcs.Length == 0)
                return false;

            List<MysteryNpcDef> eligible = new List<MysteryNpcDef>();
            List<float> weights = new List<float>();
            float totalWeight = 0f;

            for (int i = 0; i < GameCatalog.MysteryNpcs.Length; i++)
            {
                MysteryNpcDef def = GameCatalog.MysteryNpcs[i];
                if (_state.lunarSealsBroken >= def.MinSealsBroken)
                {
                    bool discovered = _state.discoveredMysteries != null && _state.discoveredMysteries.Contains(def.Id);
                    float w = discovered ? 1.0f : 2.3f;
                    eligible.Add(def);
                    weights.Add(w);
                    totalWeight += w;
                }
            }

            if (eligible.Count == 0) return false;

            float pick = UnityEngine.Random.Range(0f, totalWeight);
            MysteryNpcDef chosen = eligible[0];
            for (int i = 0; i < eligible.Count; i++)
            {
                pick -= weights[i];
                if (pick <= 0f)
                {
                    chosen = eligible[i];
                    break;
                }
            }

            Vector2 spawnPos;
            if (!FindMysterySpawnPosition(out spawnPos))
                return false;

            _activeMysteryDef = chosen;
            _activeMysteryPos = spawnPos;
            _mysteryDespawnTimer = 60f;
            _mysteryAnimTimer = 0f;
            _mysteryAnimFrame = 0;

            _activeMysteryGo = new GameObject("MysteryNpc_" + chosen.Id);
            _activeMysteryGo.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            _activeMysterySr = _activeMysteryGo.AddComponent<SpriteRenderer>();
            _activeMysterySr.sprite = BossMysterySpriteAtlas.GetMysteryNpcSprite(chosen.Id, 0);
            _activeMysterySr.sortingOrder = Mathf.RoundToInt(-spawnPos.y * 100f);

            _activeMysteryAuraGo = new GameObject("MysteryNpcAura_" + chosen.Id);
            _activeMysteryAuraGo.transform.position = new Vector3(spawnPos.x, spawnPos.y + 0.15f, 0f);
            _activeMysteryAuraSr = _activeMysteryAuraGo.AddComponent<SpriteRenderer>();
            _activeMysteryAuraSr.sprite = BossMysterySpriteAtlas.GetMysteryAuraSprite();
            _activeMysteryAuraSr.sortingOrder = -9966;
            Color ac = chosen.AuraColor;
            ac.a = 0.78f;
            _activeMysteryAuraSr.color = ac;

            SpawnBurst(spawnPos + Vector2.up * 0.6f, 10, chosen.AuraColor);
            _audio?.Play("mystery_chime");
            ShowToast(CrimsonLoc.Pick(
                "Un Personnage Mystere est apparu : " + chosen.Name + ", " + chosen.Title + " !",
                "A Mystery Character appeared: " + T(chosen.Name) + ", " + T(chosen.Title) + "!",
                "Un Personaje Misterioso aparecio: " + T(chosen.Name) + ", " + T(chosen.Title) + "!"));
            return true;
        }

        private bool FindMysterySpawnPosition(out Vector2 result)
        {
            List<Vector2> candidates = new List<Vector2>();
            for (int i = 0; i < MysteryLandmarkSpots.Length; i++)
            {
                Vector2 p = MysteryLandmarkSpots[i];
                float dist = Vector2.Distance(p, _playerPos);
                if (dist >= 12f && dist <= 24f && !IsPointBlocked(p.x, p.y, 1.0f))
                    candidates.Add(p);
            }

            if (candidates.Count > 0)
            {
                result = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                return true;
            }

            float minX = WorldConfig.BorderPad + 2.2f;
            float maxX = WorldConfig.WorldW - WorldConfig.BorderPad - 2.2f;
            float minY = WorldConfig.BorderPad + 2.2f;
            float maxY = WorldConfig.WorldH - WorldConfig.BorderPad - 2.2f;

            for (int tries = 0; tries < 32; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(12f, 24f);
                float x = Mathf.Clamp(_playerPos.x + Mathf.Cos(ang) * rad, minX, maxX);
                float y = Mathf.Clamp(_playerPos.y + Mathf.Sin(ang) * rad, minY, maxY);
                Vector2 p = new Vector2(x, y);
                float dist = Vector2.Distance(p, _playerPos);
                if (dist >= 10f && !IsPointBlocked(x, y, 1.0f))
                {
                    result = p;
                    return true;
                }
            }

            for (int i = 0; i < MysteryLandmarkSpots.Length; i++)
            {
                Vector2 p = MysteryLandmarkSpots[i];
                if (Vector2.Distance(p, _playerPos) >= 8f && !IsPointBlocked(p.x, p.y, 1.0f))
                    candidates.Add(p);
            }

            if (candidates.Count > 0)
            {
                result = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                return true;
            }

            result = Vector2.zero;
            return false;
        }

        private void DespawnActiveMysteryNpc(bool playBurst)
        {
            if (playBurst && _activeMysteryDef != null)
            {
                SpawnBurst(_activeMysteryPos + Vector2.up * 0.7f, 12, _activeMysteryDef.AuraColor);
                SpawnParticle(_activeMysteryPos + Vector2.up * 0.4f, Vector2.zero, 0.55f, _activeMysteryDef.AuraColor, ParticleKind.PerfectDodgeRing, 0.9f);
            }

            if (_activeMysteryGo != null) Destroy(_activeMysteryGo);
            if (_activeMysteryAuraGo != null) Destroy(_activeMysteryAuraGo);
            _activeMysteryGo = null;
            _activeMysterySr = null;
            _activeMysteryAuraGo = null;
            _activeMysteryAuraSr = null;
            _activeMysteryDef = null;
            _mysteryModalOpen = false;
            _mysteryDespawnTimer = 0f;
        }

        private bool TryInteractMysteryNpc()
        {
            if (_state == null || _isDead || _mysteryModalOpen) return false;
            if (_activeMysteryDef == null || _activeMysteryGo == null) return false;

            float dist = Vector2.Distance(_playerPos, _activeMysteryPos);
            if (dist > 3.4f) return false;

            _mysteryModalOpen = true;
            _mysteryModalOpenedFrame = Time.frameCount;
            _mysteryModalInputLockTimer = 0.14f;
            _pointerTarget = null;

            if (_state.discoveredMysteries == null)
                _state.discoveredMysteries = new List<string>();
            if (!_state.discoveredMysteries.Contains(_activeMysteryDef.Id))
                _state.discoveredMysteries.Add(_activeMysteryDef.Id);

            _state.mysteryEncounters++;
            NotifyMissionEvent(MissionEventType.MysteryInteracted, 1);
            _audio?.Play("mystery_chime");
            SaveGame(false);
            return true;
        }

        private void NotifyMysteryChallengeProgress(bool isCharm, bool isDodge)
        {
            if (_state == null || _nyxChallengeType <= 0 || _nyxChallengeTimer <= 0f) return;

            bool matched = (_nyxChallengeType == 1 && isCharm) || (_nyxChallengeType == 2 && isDodge);
            if (!matched) return;

            _nyxChallengeProgress++;
            if (_nyxChallengeProgress >= _nyxChallengeTarget)
            {
                double rewardBlood = Math.Round(Math.Max(500.0, GetBloodMultiplier() * 650.0));
                int rewardRoses = _nyxChallengeRewardRoses > 0 ? _nyxChallengeRewardRoses : 2;

                _nyxChallengeType = 0;
                _nyxChallengeProgress = 0;
                _nyxChallengeTarget = 0;
                _nyxChallengeRewardRoses = 0;
                _nyxChallengeTimer = 0f;

                _state.blood += rewardBlood;
                _state.runBlood += rewardBlood;
                _state.lifetimeBlood += rewardBlood;
                if (_state.runBlood > _state.bestRunBlood)
                    _state.bestRunBlood = _state.runBlood;
                _state.roses += rewardRoses;
                _state.lifetimeRoses += rewardRoses;

                _audio?.Play("mission_complete");
                SpawnBurst(_playerPos + Vector2.up * 0.8f, 12, GameCatalog.Hex("#38bdf8"));
                SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.7f, GameCatalog.Hex("#f2cc72"), ParticleKind.PerfectDodgeRing, 1.25f);
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 2.1f,
                    CrimsonLoc.Pick(
                        "DEFI DE NYX ! +" + GameCatalog.FormatNumber(rewardBlood) + " SANG & +" + rewardRoses + " ROSES",
                        "NYX CHALLENGE! +" + GameCatalog.FormatNumber(rewardBlood) + " BLOOD & +" + rewardRoses + " ROSES",
                        "DESAFIO DE NYX! +" + GameCatalog.FormatNumber(rewardBlood) + " SANGRE & +" + rewardRoses + " ROSAS"),
                    GameCatalog.Hex("#f2cc72"));
                ShowToast(CrimsonLoc.Pick(
                    "Defi de Nyx reussi ! +" + GameCatalog.FormatNumber(rewardBlood) + " Sang & +" + rewardRoses + " Roses Eternelles !",
                    "Nyx's challenge complete! +" + GameCatalog.FormatNumber(rewardBlood) + " Blood & +" + rewardRoses + " Eternal Roses!",
                    "Desafio de Nyx completado! +" + GameCatalog.FormatNumber(rewardBlood) + " Sangre y +" + rewardRoses + " Rosas Eternas!"));
                SaveGame(false);
            }
            else
            {
                string tag = _nyxChallengeType == 1
                    ? CrimsonLoc.Pick("NYX CHARME ", "NYX CHARM ", "NYX ENCANTO ")
                    : CrimsonLoc.Pick("NYX ESQUIVE ", "NYX DODGE ", "NYX ESQUIVE ");
                SpawnFloatLabel(_playerPos + Vector2.up * 1.55f, tag + _nyxChallengeProgress + "/" + _nyxChallengeTarget, GameCatalog.Hex("#38bdf8"));
            }
        }

        private void ExecuteMysteryChoice(int option)
        {
            if (_activeMysteryDef == null || _state == null)
            {
                _mysteryModalOpen = false;
                return;
            }

            string id = _activeMysteryDef.Id;
            Color accent = _activeMysteryDef.AuraColor;

            if (option == 3)
            {
                ShowToast(CrimsonLoc.Pick(
                    _activeMysteryDef.Name + " s'incline et disparait dans la nuit.",
                    T(_activeMysteryDef.Name) + " bows and vanishes into the night.",
                    T(_activeMysteryDef.Name) + " se inclina y desaparece en la noche."));
                DespawnActiveMysteryNpc(true);
                _mysterySpawnTimer = UnityEngine.Random.Range(95f, 130f);
                return;
            }

            if (id == "silas")
            {
                if (option == 1)
                {
                    double cost = Math.Floor(_state.blood * 0.15);
                    _state.blood = Math.Max(0.0, _state.blood - cost);
                    _mysteryBloodBuffTimer = 45f;
                    _audio?.Play("buy");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("RELIQUE ECARLATE : +75% SANG (45s)", "SCARLET RELIC: +75% BLOOD (45s)", "RELIQUIA ESCARLATA: +75% SANGRE (45s)"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Silas : -15% Sang (" + GameCatalog.FormatNumber(cost) + ") -> +75% Sang pendant 45s !",
                        "Silas: -15% Blood (" + GameCatalog.FormatNumber(cost) + ") -> +75% Blood for 45s!",
                        "Silas: -15% Sangre (" + GameCatalog.FormatNumber(cost) + ") -> +75% Sangre por 45s!"));
                }
                else
                {
                    double bonusBlood = Math.Round(Math.Max(150.0, 220.0 * GetBloodMultiplier()));
                    _state.blood += bonusBlood;
                    _state.runBlood += bonusBlood;
                    _state.lifetimeBlood += bonusBlood;
                    if (_state.runBlood > _state.bestRunBlood) _state.bestRunBlood = _state.runBlood;
                    _hunterHeat = 0f;
                    _audio?.Play("meta_buy");
                    string bTxt = GameCatalog.FormatNumber(bonusBlood);
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("+" + bTxt + " SANG & NOTORIETE 0%", "+" + bTxt + " BLOOD & NOTORIETY 0%", "+" + bTxt + " SANGRE Y NOTORIEDAD 0%"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Silas : Voile d'Ombre ! +" + bTxt + " Sang & Notoriete reinitialisee !",
                        "Silas: Shadow Veil! +" + bTxt + " Blood & Notoriety reset!",
                        "Silas: Velo de Sombra! +" + bTxt + " Sangre y Notoriedad reiniciada!"));
                }
            }
            else if (id == "nyx")
            {
                if (option == 1)
                {
                    _nyxChallengeType = 1;
                    _nyxChallengeProgress = 0;
                    _nyxChallengeTarget = 5;
                    _nyxChallengeRewardRoses = 2;
                    _nyxChallengeTimer = 30f;
                    _nyxChallengeMaxDuration = 30f;
                    _audio?.Play("mystery_chime");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("DEFI DE NYX : CHARME 5 FIDELES (30s)", "NYX CHALLENGE: CHARM 5 FOLLOWERS (30s)", "DESAFIO DE NYX: ENCANTA 5 FIELES (30s)"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Nyx : Charme 5 fideles en 30s pour gagner Sang + 2 Roses Eternelles !",
                        "Nyx: Charm 5 followers in 30s to earn Blood + 2 Eternal Roses!",
                        "Nyx: Encanta 5 fieles en 30s para ganar Sangre + 2 Rosas Eternas!"));
                }
                else
                {
                    _nyxChallengeType = 2;
                    _nyxChallengeProgress = 0;
                    _nyxChallengeTarget = 2;
                    _nyxChallengeRewardRoses = 3;
                    _nyxChallengeTimer = 30f;
                    _nyxChallengeMaxDuration = 30f;
                    _audio?.Play("mystery_chime");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("DEFI DE NYX : 2 ESQUIVES PARFAITES (30s)", "NYX CHALLENGE: 2 PERFECT DODGES (30s)", "DESAFIO DE NYX: 2 ESQUIVES PERFECTOS (30s)"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Nyx : Reussis 2 Esquives Parfaites en 30s pour gagner Sang + 3 Roses !",
                        "Nyx: Land 2 Perfect Dodges in 30s to earn Blood + 3 Roses!",
                        "Nyx: Logra 2 Esquives Perfectos en 30s para ganar Sangre + 3 Rosas!"));
                }
            }
            else if (id == "vane")
            {
                if (option == 1)
                {
                    _state.moonCharge = 100f;
                    _state.moonTimeLeft = Mathf.Max(_state.moonTimeLeft, 22f);
                    _state.lifetimeBloodMoons++;
                    NotifyMissionEvent(MissionEventType.BloodMoonStarted, 1);
                    _audio?.Play("moon");
                    _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.35f);
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("ELIXIR DE LUNE : x2 SANG (22s) !", "MOON ELIXIR: x2 BLOOD (22s)!", "ELIXIR DE LUNA: x2 SANGRE (22s)!"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Dr. Vane : Lune de Sang x2 activee pendant 22 secondes !",
                        "Dr. Vane: Blood Moon x2 activated for 22 seconds!",
                        "Dr. Vane: Luna de Sangre x2 activada durante 22 segundos!"));
                }
                else
                {
                    ClearEnemies();
                    ClearProjectiles();
                    _dashCooldown = 0f;
                    _pulseCooldown = 0f;
                    _hunterHeat = 0f;
                    _audio?.Play("mystery_chime");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("SERUM D'APAISEMENT : CAMPUS PURIFIE", "SOOTHING SERUM: CAMPUS PURIFIED", "SUERO CALMANTE: CAMPUS PURIFICADO"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Dr. Vane : Ennemis dissipes et temps de recharge reinitialises !",
                        "Dr. Vane: Enemies cleared and cooldowns reset!",
                        "Dr. Vane: Enemigos disipados y enfriamientos reiniciados!"));
                }
            }
            else if (id == "archiviste")
            {
                if (option == 1)
                {
                    if (_state.mysteryAllureBonus < 6)
                    {
                        _state.mysteryAllureBonus++;
                        _audio?.Play("meta_buy");
                        SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("+1 CHARME PERMANENT (", "+1 PERMANENT CHARM (", "+1 ENCANTO PERMANENTE (") + _state.mysteryAllureBonus + "/6)", accent);
                        ShowToast(CrimsonLoc.Pick(
                            "L'Archiviste : Savoir Interdit ! +1 Charme permanent (" + _state.mysteryAllureBonus + "/6) !",
                            "The Archivist: Forbidden Lore! +1 permanent Charm (" + _state.mysteryAllureBonus + "/6)!",
                            "El Archivista: Saber Prohibido! +1 Encanto permanente (" + _state.mysteryAllureBonus + "/6)!"));
                    }
                    else
                    {
                        _state.roses += 3;
                        _state.lifetimeRoses += 3;
                        _audio?.Play("meta_buy");
                        SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("+3 ROSES ETERNELLES !", "+3 ETERNAL ROSES!", "+3 ROSAS ETERNAS!"), accent);
                        ShowToast(CrimsonLoc.Pick(
                            "L'Archiviste : Savoir deja au maximum -> +3 Roses Eternelles !",
                            "The Archivist: Lore already maxed -> +3 Eternal Roses!",
                            "El Archivista: Saber ya al maximo -> +3 Rosas Eternas!"));
                    }
                }
                else
                {
                    _state.roses += 2;
                    _state.lifetimeRoses += 2;
                    _audio?.Play("meta_buy");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("+2 ROSES ETERNELLES !", "+2 ETERNAL ROSES!", "+2 ROSAS ETERNAS!"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "L'Archiviste : Petale Ancien offert (+2 Roses Eternelles) !",
                        "The Archivist: Ancient Petal gifted (+2 Eternal Roses)!",
                        "El Archivista: Petalo Antiguo otorgado (+2 Rosas Eternas)!"));
                }
            }
            else if (id == "carmilla")
            {
                if (option == 1)
                {
                    if (GetTotalGirls() <= 0)
                    {
                        ShowToast(CrimsonLoc.Pick(
                            "Aucune fidele dans ta meute pour le Sacrifice Royal !",
                            "No followers in your pack for the Royal Sacrifice!",
                            "Ninguna fiel en tu manada para el Sacrificio Real!"));
                        return;
                    }

                    // SacrificeCrowd(true) applique x1.5 (Autel); +2/3 en bonus royal porte le total a x2.5
                    double altarVal = GetCrowdSacrificeValue(true);
                    double royalExtra = Math.Round(altarVal * (2.0 / 3.0));
                    SacrificeCrowd(true);
                    if (royalExtra > 0.0)
                    {
                        _state.blood += royalExtra;
                        _state.runBlood += royalExtra;
                        _state.lifetimeBlood += royalExtra;
                        if (_state.runBlood > _state.bestRunBlood)
                            _state.bestRunBlood = _state.runBlood;
                    }
                    SpawnFloatLabel(_playerPos + Vector2.up * 2.2f, CrimsonLoc.Pick("SACRIFICE ROYAL x2.5 ! (+", "ROYAL SACRIFICE x2.5! (+", "SACRIFICIO REAL x2.5! (+") + GameCatalog.FormatNumber(royalExtra) + " BONUS)", accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Carmilla : Sacrifice Royal x2.5 ! Bonus immediat +" + GameCatalog.FormatNumber(royalExtra) + " Sang !",
                        "Carmilla: Royal Sacrifice x2.5! Instant bonus +" + GameCatalog.FormatNumber(royalExtra) + " Blood!",
                        "Carmilla: Sacrificio Real x2.5! Bono inmediato +" + GameCatalog.FormatNumber(royalExtra) + " Sangre!"));
                }
                else
                {
                    for (int i = 0; i < 5; i++)
                        SpawnRoamingGirl();
                    _audio?.Play("woo");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("COUR D'ELITE : +5 ETUDIANTES !", "ELITE COURT: +5 STUDENTS!", "CORTE DE ELITE: +5 ESTUDIANTES!"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Carmilla : 5 etudiantes supplementaires invoquees sur le campus !",
                        "Carmilla: 5 extra students summoned on campus!",
                        "Carmilla: 5 estudiantes adicionales invocadas en el campus!"));
                }
            }
            else if (id == "chronos")
            {
                if (option == 1)
                {
                    _mysterySlowEnemiesTimer = 30f;
                    _audio?.Play("mystery_chime");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("DISTORSION : ENNEMIS -50% (30s)", "DISTORTION: ENEMIES -50% (30s)", "DISTORSION: ENEMIGOS -50% (30s)"), accent);
                    ShowToast(CrimsonLoc.Pick(
                        "Chronos : Distorsion Temporelle ! Ennemis ralentis de 50% pendant 30s !",
                        "Chronos: Time Distortion! Enemies slowed by 50% for 30s!",
                        "Chronos: Distorsion Temporal! Enemigos ralentizados un 50% por 30s!"));
                }
                else
                {
                    _chronosOfferBuffActive = true;
                    _audio?.Play("moon_offer");
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("SABLIER : PROCHAINE OFFRANDE LUNE x1.4", "HOURGLASS: NEXT MOON OFFERING x1.4", "RELOJ: PROXIMA OFRENDA LUNA x1.4"), GameCatalog.Hex("#f2cc72"));
                    ShowToast(CrimsonLoc.Pick(
                        "Chronos : Sablier d'Eclipse actif ! Ta prochaine offrande Lune Eternelle vaudra x1.4 !",
                        "Chronos: Eclipse Hourglass active! Your next Eternal Moon offering is worth x1.4!",
                        "Chronos: Reloj de Eclipse activo! Tu proxima ofrenda de Luna Eterna valdra x1.4!"));
                }
            }

            DespawnActiveMysteryNpc(true);
            _mysterySpawnTimer = UnityEngine.Random.Range(95f, 130f);
            SaveGame(false);
        }

        // =====================================================================
        // INTERFACE MONDE, BADGES DE BUFFS, MODALE & MINIMAP
        // =====================================================================
        private void DrawMysteryWorldPrompt()
        {
            if (_state == null) return;

            // 1. Etiquette monde au-dessus du Personnage Mystere actif
            if (_activeMysteryDef != null && _activeMysteryGo != null && _cam != null && !_mysteryModalOpen)
            {
                float dist = Vector2.Distance(_playerPos, _activeMysteryPos);
                if (dist <= 14f)
                {
                    Vector3 worldAnchor = new Vector3(_activeMysteryPos.x, _activeMysteryPos.y + 1.95f, 0f);
                    Vector3 sp = _cam.WorldToScreenPoint(worldAnchor);
                    if (sp.z > 0f)
                    {
                        Vector2 uiPt = WorldToUiPoint(worldAnchor);
                        if (dist <= 5.5f)
                        {
                            string interactKey = GetActionHint("interact");
                            string keyBadge = interactKey == "E" ? "[E / A]" : "[" + interactKey + "]";
                            string prompt = keyBadge + " Parler a " + _activeMysteryDef.Name;
                            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
                            Color col = dist <= 3.4f
                                ? Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, 0.3f * pulse)
                                : Color.Lerp(_activeMysteryDef.AuraColor, Color.white, 0.35f);
                            DrawShadowedWorldLabel(new Rect(uiPt.x - 145f, uiPt.y - 14f, 290f, 28f), prompt, col);
                        }
                        else
                        {
                            Color nameCol = new Color(_activeMysteryDef.AuraColor.r, _activeMysteryDef.AuraColor.g, _activeMysteryDef.AuraColor.b, 0.85f);
                            DrawShadowedWorldLabel(new Rect(uiPt.x - 115f, uiPt.y - 13f, 230f, 26f), _activeMysteryDef.Name, nameCol);
                        }
                    }
                }
            }

            // 2. Badges compacts en bas a droite pour les buffs & defis actifs
            DrawMysteryActiveBadges();
        }

        private void DrawMysteryActiveBadges()
        {
            bool hasNyx = _nyxChallengeType > 0 && _nyxChallengeTimer > 0f;
            bool hasBloodBuff = _mysteryBloodBuffTimer > 0f;
            bool hasSlowBuff = _mysterySlowEnemiesTimer > 0f;
            bool hasChronosOffer = _chronosOfferBuffActive;

            if (!hasNyx && !hasBloodBuff && !hasSlowBuff && !hasChronosOffer) return;

            float shopW = GetDrawerWidth();
            float rightEdge = UiW - 14f - shopW * EaseOutCubic(_drawerAnimT);
            float badgeW = 264f;
            float badgeH = 34f;
            float x = rightEdge - badgeW;
            float y = UiH - badgeH - 14f;

            if (hasNyx)
            {
                string kindTxt = _nyxChallengeType == 1 ? T("Charme") : CrimsonLoc.Pick("Esquive", "Dodge", "Esquive");
                string lbl = "NYX : " + kindTxt + " " + _nyxChallengeProgress + "/" + _nyxChallengeTarget + " (" + Mathf.CeilToInt(_nyxChallengeTimer) + "s)";
                float frac = Mathf.Clamp01(_nyxChallengeTimer / Mathf.Max(1f, _nyxChallengeMaxDuration));
                DrawMysteryBadgeRow(new Rect(x, y, badgeW, badgeH), lbl, GameCatalog.Hex("#38bdf8"), frac);
                y -= badgeH + 6f;
            }

            if (hasBloodBuff)
            {
                string lbl = CrimsonLoc.Pick("RELIQUE : +75% SANG (", "RELIC: +75% BLOOD (", "RELIQUIA: +75% SANGRE (") + Mathf.CeilToInt(_mysteryBloodBuffTimer) + "s)";
                float frac = Mathf.Clamp01(_mysteryBloodBuffTimer / 45f);
                DrawMysteryBadgeRow(new Rect(x, y, badgeW, badgeH), lbl, GameCatalog.Hex("#a855f7"), frac);
                y -= badgeH + 6f;
            }

            if (hasSlowBuff)
            {
                string lbl = CrimsonLoc.Pick("CHRONOS : -50% ENNEMIS (", "CHRONOS: -50% ENEMIES (", "CHRONOS: -50% ENEMIGOS (") + Mathf.CeilToInt(_mysterySlowEnemiesTimer) + "s)";
                float frac = Mathf.Clamp01(_mysterySlowEnemiesTimer / 30f);
                DrawMysteryBadgeRow(new Rect(x, y, badgeW, badgeH), lbl, GameCatalog.Hex("#2dd4bf"), frac);
                y -= badgeH + 6f;
            }

            if (hasChronosOffer)
            {
                DrawMysteryBadgeRow(new Rect(x, y, badgeW, badgeH), CrimsonLoc.Pick("SABLIER : Offrande Lune x1.4", "HOURGLASS: Moon Offering x1.4", "RELOJ: Ofrenda Luna x1.4"), GameCatalog.Hex("#f2cc72"), 1f);
            }
        }

        private void DrawMysteryBadgeRow(Rect r, string label, Color accent, float progressFrac)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.94f);
            GUI.Box(r, GUIContent.none, _cardStyle);

            // Liseret d'accent gauche
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x, r.y + 2f, 3f, r.height - 4f), _whiteTex);

            // Fine barre de duree en bas
            float barW = (r.width - 12f) * Mathf.Clamp01(progressFrac);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.25f);
            GUI.DrawTexture(new Rect(r.x + 6f, r.yMax - 5f, r.width - 12f, 3f), _whiteTex);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x + 6f, r.yMax - 5f, barW, 3f), _whiteTex);

            GUI.color = GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(r.x + 10f, r.y + 2f, r.width - 14f, r.height - 8f), label, _smallStyle);
            GUI.color = prev;
        }

        private void DrawMysteryModal()
        {
            if (!_mysteryModalOpen || _activeMysteryDef == null || _state == null) return;

            Color prev = GUI.color;

            // Voile sombre derriere la modale
            GUI.color = new Color(0.03f, 0.01f, 0.05f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(520f, UiW - 28f);
            float h = Mathf.Min(366f, UiH - 28f);
            Rect r = new Rect(UiW * 0.5f - w * 0.5f, UiH * 0.5f - h * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.38f);

            Color accent = _activeMysteryDef.AuraColor;
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 2f), _whiteTex);
            GUI.color = Color.white;

            // En-tete : portrait pixel art + nom + titre + compteur decouverte
            Rect portraitBox = new Rect(r.x + 18f, r.y + 16f, 66f, 66f);
            GUI.Box(portraitBox, GUIContent.none, _cardStyle);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.22f);
            GUI.DrawTexture(new Rect(portraitBox.x + 4f, portraitBox.y + 4f, portraitBox.width - 8f, portraitBox.height - 8f), _whiteTex);
            GUI.color = Color.white;

            Sprite npcSpr = BossMysterySpriteAtlas.GetMysteryNpcSprite(_activeMysteryDef.Id, _mysteryAnimFrame);
            if (npcSpr != null && npcSpr.texture != null)
            {
                Rect tr = npcSpr.textureRect;
                Rect uv = new Rect(
                    tr.x / npcSpr.texture.width,
                    tr.y / npcSpr.texture.height,
                    tr.width / npcSpr.texture.width,
                    tr.height / npcSpr.texture.height);
                GUI.DrawTextureWithTexCoords(new Rect(portraitBox.x + 5f, portraitBox.y + 5f, 56f, 56f), npcSpr.texture, uv);
            }

            float headerX = portraitBox.xMax + 14f;
            float headerW = r.xMax - headerX - 18f;

            GUI.color = Color.Lerp(accent, GameCatalog.Hex("#f5e6e8"), 0.45f);
            GUI.Label(new Rect(headerX, r.y + 16f, headerW - 110f, 26f), T(_activeMysteryDef.Name), _titleStyle);

            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(headerX, r.y + 42f, headerW, 22f), T(_activeMysteryDef.Title), _boldStyle);

            int discCount = _state.discoveredMysteries != null ? _state.discoveredMysteries.Count : 0;
            int totalNpcs = GameCatalog.MysteryNpcs != null ? GameCatalog.MysteryNpcs.Length : 6;
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(r.xMax - 128f, r.y + 18f, 110f, 20f), CrimsonLoc.Pick("MYSTERE ", "MYSTERY ", "MISTERIO ") + discCount + "/" + totalNpcs, _smallStyle);
            GUI.color = Color.white;

            // Encadre dialogue + lore
            Rect loreBox = new Rect(r.x + 18f, r.y + 92f, r.width - 36f, 84f);
            GUI.Box(loreBox, GUIContent.none, _cardStyle);
            GUI.color = GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(loreBox.x + 12f, loreBox.y + 8f, loreBox.width - 24f, 34f), "\"" + T(_activeMysteryDef.Greeting) + "\"", _boldStyle);
            GUI.color = GameCatalog.Hex("#bfa3b3");
            GUI.Label(new Rect(loreBox.x + 12f, loreBox.y + 42f, loreBox.width - 24f, 36f), T(_activeMysteryDef.LoreEntry), _smallStyle);
            GUI.color = Color.white;

            // 3 boutons d'options avec badges [1 / A], [2 / X], [3 / B]
            GetMysteryChoiceUi(_activeMysteryDef.Id, out string opt1Text, out bool opt1Enabled, out GUIStyle opt1Style, out string opt2Text, out GUIStyle opt2Style, out string opt3Text);

            float btnW = r.width - 36f;
            float btnH = 38f;
            float btnY = loreBox.yMax + 14f;

            if (DrawBloodyButton("mystery_opt_1", new Rect(r.x + 18f, btnY, btnW, btnH), "[1 / A]  " + opt1Text, opt1Style, opt1Enabled))
                ExecuteMysteryChoice(1);

            if (DrawBloodyButton("mystery_opt_2", new Rect(r.x + 18f, btnY + btnH + 8f, btnW, btnH), "[2 / X]  " + opt2Text, opt2Style, true))
                ExecuteMysteryChoice(2);

            if (DrawBloodyButton("mystery_opt_3", new Rect(r.x + 18f, btnY + (btnH + 8f) * 2f, btnW, btnH), "[3 / B]  " + opt3Text, _btnDarkStyle, true))
                ExecuteMysteryChoice(3);

            GUI.color = prev;
        }

        private void GetMysteryChoiceUi(
            string npcId,
            out string opt1Text,
            out bool opt1Enabled,
            out GUIStyle opt1Style,
            out string opt2Text,
            out GUIStyle opt2Style,
            out string opt3Text)
        {
            opt1Enabled = true;
            opt1Style = _btnRedStyle;
            opt2Style = _btnPurpleStyle;
            opt3Text = CrimsonLoc.Pick("Partir", "Leave", "Irse");

            if (npcId == "silas")
            {
                double cost = Math.Floor(_state.blood * 0.15);
                opt1Text = CrimsonLoc.Pick(
                    "Relique Ecarlate (-" + GameCatalog.FormatNumber(cost) + " Sang -> +75% Sang 45s)",
                    "Scarlet Relic (-" + GameCatalog.FormatNumber(cost) + " Blood -> +75% Blood 45s)",
                    "Reliquia Escarlata (-" + GameCatalog.FormatNumber(cost) + " Sangre -> +75% Sangre 45s)");
                opt1Style = _btnRedStyle;
                double veilBlood = Math.Round(Math.Max(150.0, 220.0 * GetBloodMultiplier()));
                opt2Text = CrimsonLoc.Pick(
                    "Voile d'Ombre (+" + GameCatalog.FormatNumber(veilBlood) + " Sang & Notoriete 0%)",
                    "Shadow Veil (+" + GameCatalog.FormatNumber(veilBlood) + " Blood & Notoriety 0%)",
                    "Velo de Sombra (+" + GameCatalog.FormatNumber(veilBlood) + " Sangre y Notoriedad 0%)");
                opt2Style = _btnPurpleStyle;
                opt3Text = CrimsonLoc.Pick("Refuser", "Decline", "Rechazar");
            }
            else if (npcId == "nyx")
            {
                opt1Text = CrimsonLoc.Pick(
                    "Defi de Charme (5 fideles en 30s -> Sang + 2 Roses)",
                    "Charm Challenge (5 followers in 30s -> Blood + 2 Roses)",
                    "Desafio de Encanto (5 fieles en 30s -> Sangre + 2 Rosas)");
                opt1Style = _btnPurpleStyle;
                opt2Text = CrimsonLoc.Pick(
                    "Defi d'Esquive (2 Esquives Parfaites en 30s -> Sang + 3 Roses)",
                    "Dodge Challenge (2 Perfect Dodges in 30s -> Blood + 3 Roses)",
                    "Desafio de Esquive (2 Esquives Perfectos en 30s -> Sangre + 3 Rosas)");
                opt2Style = _btnGoldStyle;
                opt3Text = CrimsonLoc.Pick("Partir", "Leave", "Irse");
            }
            else if (npcId == "vane")
            {
                opt1Text = CrimsonLoc.Pick(
                    "Elixir de Lune (Lune de Sang x2 immediat pendant 22s)",
                    "Moon Elixir (Instant Blood Moon x2 for 22s)",
                    "Elixir de Luna (Luna de Sangre x2 inmediata por 22s)");
                opt1Style = _btnRedStyle;
                opt2Text = CrimsonLoc.Pick(
                    "Serum d'Apaisement (Dissipe ennemis & recharge Dash/Pulse)",
                    "Soothing Serum (Clears enemies & resets Dash/Pulse)",
                    "Suero Calmante (Disipa enemigos y recarga Dash/Pulso)");
                opt2Style = _btnPurpleStyle;
                opt3Text = CrimsonLoc.Pick("Refuser", "Decline", "Rechazar");
            }
            else if (npcId == "archiviste")
            {
                if (_state.mysteryAllureBonus < 6)
                    opt1Text = CrimsonLoc.Pick(
                        "Savoir Interdit (+1 Charme permanent, " + _state.mysteryAllureBonus + "/6)",
                        "Forbidden Lore (+1 permanent Charm, " + _state.mysteryAllureBonus + "/6)",
                        "Saber Prohibido (+1 Encanto permanente, " + _state.mysteryAllureBonus + "/6)");
                else
                    opt1Text = CrimsonLoc.Pick(
                        "Savoir Interdit (Max atteint -> +3 Roses Eternelles)",
                        "Forbidden Lore (Max reached -> +3 Eternal Roses)",
                        "Saber Prohibido (Maximo -> +3 Rosas Eternas)");
                opt1Style = _btnGoldStyle;
                opt2Text = CrimsonLoc.Pick(
                    "Petale Ancien (+2 Roses Eternelles)",
                    "Ancient Petal (+2 Eternal Roses)",
                    "Petalo Antiguo (+2 Rosas Eternas)");
                opt2Style = _btnPurpleStyle;
                opt3Text = CrimsonLoc.Pick("Partir", "Leave", "Irse");
            }
            else if (npcId == "carmilla")
            {
                int girls = GetTotalGirls();
                opt1Enabled = girls > 0;
                opt1Text = girls > 0
                    ? CrimsonLoc.Pick("Sacrifice Royal x2.5 (Meute de " + girls + " fidele(s))", "Royal Sacrifice x2.5 (Pack of " + girls + " follower(s))", "Sacrificio Real x2.5 (Manada de " + girls + " fiel(es))")
                    : CrimsonLoc.Pick("Sacrifice Royal x2.5 (Meute requise)", "Royal Sacrifice x2.5 (Pack required)", "Sacrificio Real x2.5 (Manada requerida)");
                opt1Style = _btnRedStyle;
                opt2Text = CrimsonLoc.Pick(
                    "Cour d'Elite (Invoque 5 etudiantes sur le campus)",
                    "Elite Court (Summons 5 students on campus)",
                    "Corte de Elite (Invoca 5 estudiantes en el campus)");
                opt2Style = _btnGoldStyle;
                opt3Text = CrimsonLoc.Pick("Partir", "Leave", "Irse");
            }
            else if (npcId == "chronos")
            {
                opt1Text = CrimsonLoc.Pick(
                    "Distorsion Temporelle (Ennemis -50% vitesse pendant 30s)",
                    "Time Distortion (Enemies -50% speed for 30s)",
                    "Distorsion Temporal (Enemigos -50% velocidad por 30s)");
                opt1Style = _btnPurpleStyle;
                opt2Text = CrimsonLoc.Pick(
                    "Sablier d'Eclipse (Prochaine offrande Lune Eternelle x1.4)",
                    "Eclipse Hourglass (Next Eternal Moon offering x1.4)",
                    "Reloj de Eclipse (Proxima ofrenda Luna Eterna x1.4)");
                opt2Style = _btnGoldStyle;
                opt3Text = CrimsonLoc.Pick("Partir", "Leave", "Irse");
            }
            else
            {
                opt1Text = CrimsonLoc.Pick("Accepter l'offrande", "Accept offering", "Aceptar ofrenda");
                opt2Text = CrimsonLoc.Pick("Recevoir la benediction", "Receive blessing", "Recibir bendicion");
            }
        }

        private void DrawMysteryMinimapMarker(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (_activeMysteryDef == null || _activeMysteryGo == null) return;

            float mx = ix + _activeMysteryPos.x * sx;
            float my = iy + ih - _activeMysteryPos.y * sy;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float wave = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);

            Color cyanPurple = Color.Lerp(GameCatalog.Hex("#38bdf8"), GameCatalog.Hex("#a855f7"), pulse);
            Color prevCol = GUI.color;
            Matrix4x4 prevMat = GUI.matrix;

            GUIUtility.RotateAroundPivot(45f, new Vector2(mx, my));

            float ringS = 4.5f + wave * 7.5f;
            GUI.color = new Color(cyanPurple.r, cyanPurple.g, cyanPurple.b, (1f - wave) * 0.65f * alphaMult);
            GUI.DrawTexture(new Rect(mx - ringS * 0.5f, my - ringS * 0.5f, ringS, ringS), _whiteTex);

            float dotS = 4.8f + pulse * 1.4f;
            GUI.color = new Color(cyanPurple.r, cyanPurple.g, cyanPurple.b, alphaMult);
            GUI.DrawTexture(new Rect(mx - dotS * 0.5f, my - dotS * 0.5f, dotS, dotS), _whiteTex);

            GUI.color = new Color(0.95f, 0.98f, 1f, 0.9f * alphaMult);
            GUI.DrawTexture(new Rect(mx - 1.25f, my - 1.25f, 2.5f, 2.5f), _whiteTex);

            GUI.matrix = prevMat;
            GUI.color = prevCol;
        }
    }
}
