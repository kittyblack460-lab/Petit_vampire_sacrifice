using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANTAGONISTE PRINCIPALE : MORGANA, LA SORCIERE LUNAIRE
        // - 3 apparitions sarcastiques en personne (25%, 50%, 75%) via portail
        // - Duel final de rituel a 100% (10T Sang) brise par sacrifices a l'Autel
        // =====================================================================
        private enum MorganaMode
        {
            Inactive = 0,
            CampusTaunt = 1,
            DuelIntro = 2,
            DuelActive = 3,
            DuelDefeat = 4
        }

        private sealed class MorganaOrb
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float LifeLeft;
            public float HitRadius;
        }

        private sealed class MorganaCurseCircle
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject InnerGo;
            public SpriteRenderer InnerSr;
            public Vector2 Pos;
            public float Elapsed;
            public float WarningDuration;
            public float ActiveDuration;
            public float Radius;
            public bool Detonated;
            public bool HitPlayer;
        }

        private sealed class MorganaBloodStrikeFx
        {
            public GameObject BeamGo;
            public SpriteRenderer BeamSr;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public float Elapsed;
            public float Duration;
        }

        private const int MorganaShieldMaxSeals = 4;
        private const float MorganaTauntArriveSec = 0.55f;
        private const float MorganaTauntCastSec = 1.55f;
        private const float MorganaTauntHoldSec = 4.35f;
        private const float MorganaTauntTotalSec = 5.05f;
        private const float MorganaDuelIntroSec = 2.30f;
        private const float MorganaDuelDefeatSec = 2.25f;

        private static readonly float[] MorganaTauntThresholds = { 0.25f, 0.50f, 0.75f };

        private MorganaMode _morganaMode = MorganaMode.Inactive;
        private GameObject _morganaAntagGo;
        private SpriteRenderer _morganaAntagSr;
        private GameObject _morganaPortalGo;
        private SpriteRenderer _morganaPortalSr;
        private GameObject _morganaAntagAuraGo;
        private SpriteRenderer _morganaAntagAuraSr;

        private readonly List<GameObject> _morganaCrystalGos = new List<GameObject>();
        private readonly List<SpriteRenderer> _morganaCrystalSrs = new List<SpriteRenderer>();
        private readonly List<MorganaOrb> _morganaOrbs = new List<MorganaOrb>();
        private readonly List<MorganaCurseCircle> _morganaCurseCircles = new List<MorganaCurseCircle>();
        private readonly List<MorganaBloodStrikeFx> _morganaStrikeBeams = new List<MorganaBloodStrikeFx>();

        private Vector2 _morganaPos;
        private float _morganaAnimT;
        private int _morganaAnimFrame;
        private float _morganaModeElapsed;
        private int _morganaActiveTauntStage;
        private bool _morganaTauntSummoned;

        // Etat du Duel Final de Rituel
        private int _morganaShieldSeals;
        private int _morganaDuelPhase; // 1, 2, 3
        private float _morganaHitFlashTimer;
        private float _morganaOrbitAngle;
        private float _morganaOrbCooldown;
        private float _morganaCurseCooldown;
        private float _morganaSummonCooldown;
        private float _morganaCastPoseTimer;

        // Dialogue sarcastique affiche dans le bandeau HUD
        private string _morganaDialogueText = "";
        private string _morganaDialogueSub = "";
        private float _morganaDialogueTimer;
        private float _morganaDialogueDuration;
        private bool _morganaDialogueFurious;

        private bool IsMorganaVisibleInWorld()
        {
            return _morganaMode != MorganaMode.Inactive && _morganaAntagGo != null;
        }

        private bool IsMorganaDuelActive()
        {
            return _morganaMode == MorganaMode.DuelIntro
                || _morganaMode == MorganaMode.DuelActive
                || _morganaMode == MorganaMode.DuelDefeat;
        }

        private bool IsMorganaBlockingVictory()
        {
            return IsMorganaDuelActive() || (_state != null && _state.morganaFinalDuelPending && !_state.eternalNightAchieved);
        }

        private void InitMorganaAntagonist()
        {
            ResetMorganaAntagonistState();
            if (_state != null && _state.morganaFinalDuelPending && !_state.eternalNightAchieved && !_isDead && !IsNgPlusMapActive())
            {
                // Si la partie a ete sauvegardee a 10T avant la defaite de Morgana, relance le duel proprement
                TryStartMorganaFinalDuel();
            }
        }

        private void ResetMorganaAntagonistState()
        {
            DestroyMorganaVisuals();
            ClearMorganaDuelHazards();
            _morganaMode = MorganaMode.Inactive;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = 0;
            _morganaTauntSummoned = false;
            _morganaShieldSeals = MorganaShieldMaxSeals;
            _morganaDuelPhase = 1;
            _morganaHitFlashTimer = 0f;
            _morganaOrbitAngle = 0f;
            _morganaOrbCooldown = 1.6f;
            _morganaCurseCooldown = 3.2f;
            _morganaSummonCooldown = 2.6f;
            _morganaCastPoseTimer = 0f;
            _morganaDialogueText = "";
            _morganaDialogueSub = "";
            _morganaDialogueTimer = 0f;
            _morganaDialogueDuration = 1f;
            _morganaDialogueFurious = false;
        }

        private void ClearMorganaHazardsOnlyForVictory()
        {
            ClearMorganaDuelHazards();
            DestroyMorganaVisuals();
            _morganaMode = MorganaMode.Inactive;
            _morganaDialogueTimer = 0f;
        }

        private void DestroyMorganaVisuals()
        {
            if (_morganaAntagGo != null) Destroy(_morganaAntagGo);
            if (_morganaPortalGo != null) Destroy(_morganaPortalGo);
            if (_morganaAntagAuraGo != null) Destroy(_morganaAntagAuraGo);
            _morganaAntagGo = null;
            _morganaAntagSr = null;
            _morganaPortalGo = null;
            _morganaPortalSr = null;
            _morganaAntagAuraGo = null;
            _morganaAntagAuraSr = null;
            DestroyMorganaShieldCrystals();
        }

        private void DestroyMorganaShieldCrystals()
        {
            for (int i = 0; i < _morganaCrystalGos.Count; i++)
            {
                if (_morganaCrystalGos[i] != null) Destroy(_morganaCrystalGos[i]);
            }
            _morganaCrystalGos.Clear();
            _morganaCrystalSrs.Clear();
        }

        private void ClearMorganaDuelHazards()
        {
            for (int i = 0; i < _morganaOrbs.Count; i++)
            {
                if (_morganaOrbs[i]?.Go != null) Destroy(_morganaOrbs[i].Go);
            }
            _morganaOrbs.Clear();

            for (int i = 0; i < _morganaCurseCircles.Count; i++)
            {
                if (_morganaCurseCircles[i]?.Go != null) Destroy(_morganaCurseCircles[i].Go);
                if (_morganaCurseCircles[i]?.InnerGo != null) Destroy(_morganaCurseCircles[i].InnerGo);
            }
            _morganaCurseCircles.Clear();

            for (int i = 0; i < _morganaStrikeBeams.Count; i++)
            {
                if (_morganaStrikeBeams[i]?.BeamGo != null) Destroy(_morganaStrikeBeams[i].BeamGo);
            }
            _morganaStrikeBeams.Clear();
        }

        private void EnsureMorganaVisualsSpawned(Vector2 pos, bool withShieldCrystals)
        {
            _morganaPos = pos;

            if (_morganaPortalGo == null)
            {
                _morganaPortalGo = new GameObject("MorganaArcanePortal");
                _morganaPortalSr = _morganaPortalGo.AddComponent<SpriteRenderer>();
                _morganaPortalSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_portal_ring",
                    64,
                    new Color(0.24f, 0.05f, 0.42f, 0.54f),
                    GameCatalog.Hex("#c084fc"),
                    4.0f);
                _morganaPortalSr.sortingOrder = -9948;
            }
            _morganaPortalGo.transform.position = new Vector3(pos.x, pos.y - 0.15f, 0f);

            if (_morganaAntagAuraGo == null)
            {
                _morganaAntagAuraGo = new GameObject("MorganaLunarAura");
                _morganaAntagAuraSr = _morganaAntagAuraGo.AddComponent<SpriteRenderer>();
                _morganaAntagAuraSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_lunar_aura",
                    64,
                    new Color(0.68f, 0.25f, 0.96f, 0.18f),
                    GameCatalog.Hex("#e879f9"),
                    3.0f);
                _morganaAntagAuraSr.sortingOrder = -9944;
            }
            _morganaAntagAuraGo.transform.position = new Vector3(pos.x, pos.y + 0.35f, 0f);

            if (_morganaAntagGo == null)
            {
                _morganaAntagGo = new GameObject("MorganaAntagonist");
                _morganaAntagSr = _morganaAntagGo.AddComponent<SpriteRenderer>();
                _morganaAntagSr.sprite = MorganaMageSprite.GetSprite(0);
            }
            _morganaAntagGo.transform.position = new Vector3(pos.x, pos.y, 0f);

            if (withShieldCrystals)
                BuildMorganaShieldCrystals();
            else
                DestroyMorganaShieldCrystals();
        }

        private void BuildMorganaShieldCrystals()
        {
            DestroyMorganaShieldCrystals();
            Sprite orbSprite = PixelSpriteFactory.GetRingSprite(
                "morgana_shield_crystal",
                24,
                GameCatalog.Hex("#c084fc"),
                GameCatalog.Hex("#fef08a"),
                2.6f);

            for (int i = 0; i < MorganaShieldMaxSeals; i++)
            {
                GameObject cGo = new GameObject("MorganaShieldCrystal_" + i);
                cGo.transform.localScale = Vector3.one * 0.56f;
                SpriteRenderer cSr = cGo.AddComponent<SpriteRenderer>();
                cSr.sprite = orbSprite;
                cSr.sortingOrder = 5480;
                _morganaCrystalGos.Add(cGo);
                _morganaCrystalSrs.Add(cSr);
            }
        }

        private void ShowMorganaDialogue(string quote, string subLabel, float duration, bool furious)
        {
            _morganaDialogueText = quote ?? "";
            _morganaDialogueSub = subLabel ?? "";
            _morganaDialogueDuration = Mathf.Max(1.8f, duration);
            _morganaDialogueTimer = _morganaDialogueDuration;
            _morganaDialogueFurious = furious;
        }

        private void UpdateMorganaAntagonist(float worldDt, float realDt = -1f)
        {
            float uiDt = realDt >= 0f ? realDt : worldDt;
            if (_morganaDialogueTimer > 0f)
                _morganaDialogueTimer = Mathf.Max(0f, _morganaDialogueTimer - Mathf.Min(0.06f, Time.unscaledDeltaTime));

            if (_morganaHitFlashTimer > 0f)
                _morganaHitFlashTimer = Mathf.Max(0f, _morganaHitFlashTimer - uiDt);
            if (_morganaCastPoseTimer > 0f)
                _morganaCastPoseTimer = Mathf.Max(0f, _morganaCastPoseTimer - uiDt);

            UpdateMorganaBloodStrikeBeams(uiDt);

            if (_state == null || _isDead || IsVictorySequenceActive())
                return;

            _morganaAnimT += uiDt;
            _morganaAnimFrame = ((int)(_morganaAnimT * 3.2f)) & 1;

            switch (_morganaMode)
            {
                case MorganaMode.CampusTaunt:
                    UpdateMorganaCampusTaunt(worldDt);
                    break;
                case MorganaMode.DuelIntro:
                case MorganaMode.DuelActive:
                case MorganaMode.DuelDefeat:
                    UpdateMorganaFinalDuel(worldDt, uiDt);
                    break;
            }
        }

        // =====================================================================
        // APPARITIONS EN PERSONNE PENDANT LA RUN (25%, 50%, 75%)
        // =====================================================================
        private void CheckMorganaProgressTaunts(float bloodProgress01)
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsNgPlusMapActive()) return;
            if (IsTutorialSafePhase() || _bossActive || IsAscensionAnimActive()) return;
            if (_morganaMode != MorganaMode.Inactive) return;
            if (bloodProgress01 >= 0.995f) return;

            int reachedStage = 0;
            for (int i = 0; i < MorganaTauntThresholds.Length; i++)
            {
                if (bloodProgress01 >= MorganaTauntThresholds[i])
                    reachedStage = i + 1;
            }

            if (reachedStage > _state.morganaTauntStage)
            {
                _state.morganaTauntStage = reachedStage;
                StartMorganaCampusTaunt(reachedStage);
            }
        }

        private Vector2 FindMorganaPortalSpotNearPlayer()
        {
            float minDist = 6.2f;
            float maxDist = 9.4f;
            Vector2 best = _playerPos + new Vector2(0f, 7.0f);
            bool found = false;

            for (int tries = 0; tries < 28; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(minDist, maxDist);
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (cand.x < 6f || cand.x > WorldConfig.WorldW - 6f || cand.y < 6f || cand.y > WorldConfig.WorldH - 6f)
                    continue;
                if (IsPointBlocked(cand.x, cand.y, 1.15f)) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < 4.0f) continue;
                best = cand;
                found = true;
                break;
            }

            if (!found)
                best = WorldConfig.AltarPos + new Vector2(0f, 5.8f);
            return best;
        }

        private void StartMorganaCampusTaunt(int stage)
        {
            _morganaMode = MorganaMode.CampusTaunt;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = Mathf.Clamp(stage, 1, 3);
            _morganaTauntSummoned = false;

            Vector2 spot = FindMorganaPortalSpotNearPlayer();
            EnsureMorganaVisualsSpawned(spot, false);

            _audio?.Play("boss_spawn");
            TriggerShake(0.18f, 0.22f);
            SpawnBurst(spot + Vector2.up * 0.6f, 16, GameCatalog.Hex("#c084fc"));
            SpawnParticle(spot, Vector2.zero, 0.65f, GameCatalog.Hex("#c084fc"), ParticleKind.PerfectDodgeRing, 1.45f);

            string quote;
            string sub;
            bool furious = _morganaActiveTauntStage >= 3;
            if (_morganaActiveTauntStage == 1)
            {
                quote = CrimsonLoc.Pick(
                    "\"Toujours debout ? Quelle mignonne obstination... voyons l'avis de mes loups-garous.\"",
                    "\"Still alive? How adorable... let's see what my werewolves think.\"",
                    "\"Sigues vivo? Que adorable... veamos que opinan mis hombres lobo.\"");
                sub = CrimsonLoc.Pick("25% SANG - MORGANA SE MOQUE", "25% BLOOD - MORGANA MOCKS YOU", "25% SANGRE - MORGANA SE BURLA");
            }
            else if (_morganaActiveTauntStage == 2)
            {
                quote = CrimsonLoc.Pick(
                    "\"Tiens donc, plus tetu que prevu. Chasseurs, faites-lui passer l'envie !\"",
                    "\"Well, more stubborn than I thought. Hunters, cure him of this ambition!\"",
                    "\"Vaya, eres mas terco de lo que creia. Cazadores, quitadle las ganas!\"");
                sub = CrimsonLoc.Pick("50% SANG - MORGANA S'AGACE", "50% BLOOD - MORGANA GROWS ANNOYED", "50% SANGRE - MORGANA SE MOLESTA");
            }
            else
            {
                quote = CrimsonLoc.Pick(
                    "\"Assez joue ! Cette lune est a MOI ! Inquisition, reduisez-le en cendres !\"",
                    "\"Enough games! That moon is MINE! Inquisition, reduce him to ashes!\"",
                    "\"Basta de juegos! Esa luna es MIA! Inquisicion, acabad con el!\"");
                sub = CrimsonLoc.Pick("75% SANG - FUREUR DE MORGANA", "75% BLOOD - MORGANA'S WRATH", "75% SANGRE - FURIA DE MORGANA");
            }

            ShowMorganaDialogue(quote, sub, 5.4f, furious);
            SpawnFloatLabel(spot + Vector2.up * 2.5f, "MORGANA !", furious ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#d8b4fe"));
        }

        private void UpdateMorganaCampusTaunt(float dt)
        {
            _morganaModeElapsed += dt;

            float arriveT = Mathf.Clamp01(_morganaModeElapsed / MorganaTauntArriveSec);
            float leaveT = _morganaModeElapsed > MorganaTauntHoldSec
                ? Mathf.Clamp01((_morganaModeElapsed - MorganaTauntHoldSec) / Mathf.Max(0.1f, MorganaTauntTotalSec - MorganaTauntHoldSec))
                : 0f;
            float vis = EaseOutCubic(arriveT) * (1f - leaveT * leaveT);

            if (!_morganaTauntSummoned && _morganaModeElapsed >= MorganaTauntCastSec)
            {
                _morganaTauntSummoned = true;
                _morganaCastPoseTimer = 0.65f;
                ExecuteMorganaTauntSummon(_morganaActiveTauntStage);
            }

            float hoverY = Mathf.Sin(_morganaAnimT * 3.4f) * 0.18f + (1f - arriveT) * 0.9f + leaveT * 0.85f;
            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + hoverY, 0f);
                _morganaAntagGo.transform.localScale = Vector3.one * (1.18f * Mathf.Lerp(0.35f, 1f, vis));
                _morganaAntagSr.sprite = MorganaMageSprite.GetSprite(_morganaCastPoseTimer > 0f ? 1 : _morganaAnimFrame);
                _morganaAntagSr.flipX = _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 6;
                Color baseTint = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#ffd6e7") : Color.white;
                _morganaAntagSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, vis);
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                _morganaPortalGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y - 0.12f, 0f);
                _morganaPortalGo.transform.Rotate(0f, 0f, dt * 85f);
                float ps = (1.35f + 0.14f * Mathf.Sin(_morganaAnimT * 5f)) * vis;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.62f, 1f);
                Color pCol = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
                _morganaPortalSr.color = new Color(pCol.r, pCol.g, pCol.b, 0.85f * vis);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + 0.35f + hoverY * 0.5f, 0f);
                float auraS = (1.85f + 0.25f * Mathf.Sin(_morganaAnimT * 6f)) * vis;
                _morganaAntagAuraGo.transform.localScale = Vector3.one * auraS;
                Color aCol = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#a855f7");
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, 0.45f * vis);
            }

            if (_morganaModeElapsed >= MorganaTauntTotalSec)
            {
                SpawnBurst(_morganaPos + Vector2.up * 0.6f, 14, GameCatalog.Hex("#c084fc"));
                DestroyMorganaVisuals();
                _morganaMode = MorganaMode.Inactive;
            }
        }

        private void ExecuteMorganaTauntSummon(int stage)
        {
            Color fxCol = stage >= 3 ? GameCatalog.Hex("#ff3855") : GameCatalog.Hex("#c084fc");
            SpawnBurst(_morganaPos + Vector2.up * 0.8f, 18, fxCol);
            SpawnParticle(_morganaPos + Vector2.up * 0.3f, Vector2.zero, 0.72f, fxCol, ParticleKind.PerfectDodgeRing, 2.0f);
            TriggerShake(0.22f, 0.26f);

            Vector2 spawnBase = FindSafeSummonPointAround(_morganaPos, 2.4f, 4.4f);
            if (stage == 1)
            {
                SpawnEnemyAt(EnemyKind.Werewolf, spawnBase, -1f, false, false);
            }
            else if (stage == 2)
            {
                SpawnEnemyAt(EnemyKind.Hunter, spawnBase, -1f, false, false);
            }
            else
            {
                SpawnEnemyAt(EnemyKind.HunterElite, spawnBase, -1f, false, false);
                Vector2 wolfSpot = FindSafeSummonPointAround(_morganaPos, 2.8f, 5.2f);
                SpawnEnemyAt(EnemyKind.WerewolfAlpha, wolfSpot, -1f, false, false);
            }
        }

        private Vector2 FindSafeSummonPointAround(Vector2 origin, float minR, float maxR)
        {
            for (int tries = 0; tries < 24; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(minR, maxR);
                Vector2 cand = origin + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (cand.x < 4f || cand.x > WorldConfig.WorldW - 4f || cand.y < 4f || cand.y > WorldConfig.WorldH - 4f)
                    continue;
                if (IsPointBlocked(cand.x, cand.y, 0.75f)) continue;
                if (Vector2.Distance(cand, _playerPos) < 4.5f) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < AltarEnemyBarrierRadius + 1.2f) continue;
                return cand;
            }
            Vector2 away = (_playerPos - WorldConfig.AltarPos).sqrMagnitude > 0.1f
                ? (WorldConfig.AltarPos - _playerPos).normalized
                : Vector2.up;
            return WorldConfig.AltarPos + away * (AltarEnemyBarrierRadius + 3.0f);
        }

        private void SpawnMorganaBloodStrikeBeam(Vector2 startPos, Vector2 endPos)
        {
            Vector2 delta = endPos - startPos;
            float dist = Mathf.Max(0.5f, delta.magnitude);
            float ang = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            GameObject go = new GameObject("MorganaBloodStrikeBeam");
            go.transform.position = new Vector3((startPos.x + endPos.x) * 0.5f, (startPos.y + endPos.y) * 0.5f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
            go.transform.localScale = new Vector3(1.15f, dist * 0.34f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetLightBeamSprite();
            sr.color = GameCatalog.Hex("#ff2a55");
            sr.sortingOrder = 5520;

            _morganaStrikeBeams.Add(new MorganaBloodStrikeFx
            {
                BeamGo = go,
                BeamSr = sr,
                StartPos = startPos,
                EndPos = endPos,
                Elapsed = 0f,
                Duration = 0.62f
            });
        }

        private void UpdateMorganaBloodStrikeBeams(float dt)
        {
            for (int i = _morganaStrikeBeams.Count - 1; i >= 0; i--)
            {
                MorganaBloodStrikeFx b = _morganaStrikeBeams[i];
                if (b == null || b.BeamGo == null)
                {
                    _morganaStrikeBeams.RemoveAt(i);
                    continue;
                }
                b.Elapsed += dt;
                float t = Mathf.Clamp01(b.Elapsed / b.Duration);
                float widthScale = Mathf.Lerp(1.35f, 0.18f, t);
                Vector3 ls = b.BeamGo.transform.localScale;
                b.BeamGo.transform.localScale = new Vector3(widthScale, ls.y, 1f);
                if (b.BeamSr != null)
                {
                    Color c = Color.Lerp(GameCatalog.Hex("#fde047"), GameCatalog.Hex("#ef1d42"), t);
                    b.BeamSr.color = new Color(c.r, c.g, c.b, 1f - t * t);
                }
                if (t >= 1f)
                {
                    Destroy(b.BeamGo);
                    _morganaStrikeBeams.RemoveAt(i);
                }
            }
        }
    }
}
