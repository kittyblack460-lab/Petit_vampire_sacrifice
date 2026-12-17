using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Environmental Post-Game / New Game+ hazards:
    /// - Map 2 (Cloister / HolyFountains): Consecrated fountains spraying lethal holy water jets & splash rings.
    /// - Map 3 (Alleys / HunterSpikes): Floor wooden spikes emerging from the ground (telegraph -> lethal eruption).
    /// - Map 4 (Ballroom / WerewolfBosses): Expanding lethal shockwaves released by roaming Werewolf Bosses.
    /// Every hazard can be dodged via movement or Bat Dash (granting a Perfect Dodge).
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private class HolyFountainTrap
        {
            public GameObject Go;
            public SpriteRenderer FountainSr;
            public SpriteRenderer RingSr;
            public SpriteRenderer InnerSr;
            public Vector2 Pos;
            public float CycleTimer;
            public int Phase; // 0=Idle, 1=Telegraph, 2=Erupting
            public int BurstsFired;
            public float SpinAngleDeg;
            public bool DodgedThisCycle;
            public bool HasOwnPropSprite;
        }

        private class FloorSpikeTrap
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float CycleTimer;
            public int Phase; // 0=Armed, 1=Telegraph, 2=Erupted
            public bool DodgedThisCycle;
        }

        private class NgShockwaveHazard
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float Elapsed;
            public float Duration;
            public float StartRadius;
            public float MaxRadius;
            public bool Dodged;
        }

        private class SolarRayTrap
        {
            public GameObject Go;
            public SpriteRenderer GroundSr;
            public SpriteRenderer InnerSr;
            public SpriteRenderer ColumnSr;
            public Vector2 AnchorPos;
            public Vector2 CurrentPos;
            public Vector2 DriftAxis;
            public float DriftAmp;
            public float DriftSpeed;
            public float DriftPhase;
            public float CycleTimer;
            public int Phase; // 0=Dormant, 1=Telegraph, 2=Active
            public bool DodgedThisCycle;
        }

        private readonly List<HolyFountainTrap> _ngHolyFountains = new List<HolyFountainTrap>();
        private readonly List<FloorSpikeTrap> _ngFloorSpikes = new List<FloorSpikeTrap>();
        private readonly List<NgShockwaveHazard> _ngShockwaves = new List<NgShockwaveHazard>();
        private readonly List<SolarRayTrap> _ngSolarRays = new List<SolarRayTrap>();

        private static readonly Vector2[] BallroomSolarRayCoords =
        {
            // 4 ballroom quadrant rays (gently sweeping across open marble floor, clear of Altar)
            new Vector2(40.20f, 45.20f),
            new Vector2(63.75f, 45.20f),
            new Vector2(40.20f, 29.80f),
            new Vector2(63.75f, 29.80f),
            // North & South grand promenades
            new Vector2(51.98f, 55.20f),
            new Vector2(51.98f, 19.80f),
            // West cemetery & East moonlit woods approaches
            new Vector2(21.40f, 37.54f),
            new Vector2(80.60f, 37.54f),
            new Vector2(22.40f, 56.40f),
            new Vector2(80.20f, 21.80f)
        };

        private static readonly Vector2[] CloisterHolyFountainCoords =
        {
            // Existing grand West & East rose-garden fountains
            new Vector2(16.60f, 37.54f),
            new Vector2(87.35f, 37.54f),
            // 4 consecrated sanctuary quadrant fountains well clear of buildings & Altar
            new Vector2(33.80f, 51.40f),
            new Vector2(70.15f, 51.40f),
            new Vector2(33.80f, 23.60f),
            new Vector2(70.15f, 23.60f)
        };

        private static readonly Vector2[] AlleysFloorSpikeCoords =
        {
            // Cardinal avenues around Central Crossroads Square (clear of Altar & PlayerStart)
            new Vector2(37.60f, 37.50f),
            new Vector2(66.40f, 37.50f),
            new Vector2(51.98f, 52.20f),
            new Vector2(51.98f, 22.40f),
            // Main Victorian alley corridors & intersections
            new Vector2(25.40f, 52.20f),
            new Vector2(78.60f, 52.20f),
            new Vector2(24.80f, 28.60f),
            new Vector2(69.80f, 29.20f),
            new Vector2(51.98f, 62.60f),
            new Vector2(51.98f, 12.60f),
            new Vector2(35.80f, 51.00f),
            new Vector2(68.20f, 44.60f)
        };

        private void ClearNgShockwaves()
        {
            for (int i = 0; i < _ngShockwaves.Count; i++)
                if (_ngShockwaves[i].Go != null) Destroy(_ngShockwaves[i].Go);
            _ngShockwaves.Clear();
        }

        private void ClearNgPlusHazards()
        {
            for (int i = 0; i < _ngHolyFountains.Count; i++)
                if (_ngHolyFountains[i].Go != null) Destroy(_ngHolyFountains[i].Go);
            _ngHolyFountains.Clear();

            for (int i = 0; i < _ngFloorSpikes.Count; i++)
                if (_ngFloorSpikes[i].Go != null) Destroy(_ngFloorSpikes[i].Go);
            _ngFloorSpikes.Clear();

            ClearNgShockwaves();

            for (int i = 0; i < _ngSolarRays.Count; i++)
                if (_ngSolarRays[i].Go != null) Destroy(_ngSolarRays[i].Go);
            _ngSolarRays.Clear();
        }

        private void BuildNgPlusMapHazards()
        {
            ClearNgPlusHazards();

            NgPlusScenarioKind scenario = GetActiveNgPlusScenario();
            if (scenario == NgPlusScenarioKind.HolyFountains)
            {
                BuildCloisterHolyFountains();
            }
            else if (scenario == NgPlusScenarioKind.HunterSpikes)
            {
                BuildAlleysFloorSpikes();
            }
            else if (scenario == NgPlusScenarioKind.SolarRays)
            {
                BuildBallroomSolarRays();
            }
        }

        private void BuildBallroomSolarRays()
        {
            const float rayRadius = 1.95f;
            for (int i = 0; i < BallroomSolarRayCoords.Length; i++)
            {
                Vector2 raw = BallroomSolarRayCoords[i];
                if (Vector2.Distance(raw, WorldConfig.AltarPos) < WorldConfig.AltarSanctuaryRadius + 3.0f)
                    continue;

                Vector2 pos = FindSafeWalkablePos(raw, 1.0f);
                if (Vector2.Distance(pos, WorldConfig.AltarPos) < WorldConfig.AltarSanctuaryRadius + 2.4f)
                    continue;
                if (Vector2.Distance(pos, WorldConfig.PlayerStartPos) < 3.2f)
                    continue;

                GameObject go = new GameObject("NgSolarRay_" + i);
                go.transform.position = new Vector3(pos.x, pos.y, 0f);

                GameObject groundGo = new GameObject("SolarGround");
                groundGo.transform.SetParent(go.transform);
                groundGo.transform.localPosition = Vector3.zero;
                groundGo.transform.localScale = Vector3.one * rayRadius;
                SpriteRenderer groundSr = groundGo.AddComponent<SpriteRenderer>();
                groundSr.sprite = NgPlusHazardSprites.GetSolarRayGroundSprite(false);
                groundSr.color = new Color(1f, 0.96f, 0.72f, 0.22f);
                groundSr.sortingOrder = -9963;

                GameObject innerGo = new GameObject("SolarTelegraphFill");
                innerGo.transform.SetParent(go.transform);
                innerGo.transform.localPosition = Vector3.zero;
                innerGo.transform.localScale = Vector3.one * 0.2f;
                SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
                innerSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "ng_solar_fill",
                    48,
                    new Color(1f, 0.88f, 0.28f, 0.22f),
                    GameCatalog.Hex("#fef08a"),
                    2f);
                innerSr.sortingOrder = -9962;
                innerSr.enabled = false;

                GameObject colGo = new GameObject("SolarColumn");
                colGo.transform.SetParent(go.transform);
                colGo.transform.localPosition = Vector3.zero;
                colGo.transform.localScale = new Vector3(rayRadius * 1.95f, 16.0f, 1f);
                SpriteRenderer colSr = colGo.AddComponent<SpriteRenderer>();
                colSr.sprite = NgPlusHazardSprites.GetSolarRayColumnSprite();
                colSr.sortingOrder = 5220;
                colSr.enabled = false;

                // First 4 ballroom quadrant rays gently drift horizontally/vertically for dynamic dodging
                bool drifts = i < 4;
                Vector2 driftAxis = (i % 2 == 0) ? Vector2.right : Vector2.up;

                _ngSolarRays.Add(new SolarRayTrap
                {
                    Go = go,
                    GroundSr = groundSr,
                    InnerSr = innerSr,
                    ColumnSr = colSr,
                    AnchorPos = pos,
                    CurrentPos = pos,
                    DriftAxis = driftAxis,
                    DriftAmp = drifts ? 2.6f : 0f,
                    DriftSpeed = drifts ? 0.85f : 0f,
                    DriftPhase = i * 1.35f,
                    CycleTimer = 1.0f + (i % 4) * 0.95f,
                    Phase = 0
                });
            }
        }

        private void BuildCloisterHolyFountains()
        {
            for (int i = 0; i < CloisterHolyFountainCoords.Length; i++)
            {
                // First 2 sit directly on Cloister's existing West/East fountains; the other 4 get a fountain sprite
                bool hasOwnSprite = i >= 2;
                Vector2 pos = hasOwnSprite
                    ? FindSafeWalkablePos(CloisterHolyFountainCoords[i], 1.1f)
                    : CloisterHolyFountainCoords[i];

                GameObject go = new GameObject("NgHolyFountain_" + i);
                go.transform.position = new Vector3(pos.x, pos.y, 0f);

                SpriteRenderer fountainSr = null;
                if (hasOwnSprite)
                {
                    GameObject fGo = new GameObject("FountainBody");
                    fGo.transform.SetParent(go.transform);
                    fGo.transform.localPosition = Vector3.zero;
                    fGo.transform.localScale = Vector3.one * 0.92f;
                    fountainSr = fGo.AddComponent<SpriteRenderer>();
                    fountainSr.sprite = EnvironmentSpriteAtlas.GetPropSprite("fountain", 0);
                    fountainSr.color = new Color(0.84f, 0.96f, 1f, 1f);
                    fountainSr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
                }

                GameObject ringGo = new GameObject("SprayRing");
                ringGo.transform.SetParent(go.transform);
                ringGo.transform.localPosition = Vector3.zero;
                ringGo.transform.localScale = Vector3.one * 2.55f;
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = NgPlusHazardSprites.GetHolyFountainRingSprite(false);
                ringSr.color = new Color(1f, 1f, 1f, 0.25f);
                ringSr.sortingOrder = -9965;

                GameObject innerGo = new GameObject("TelegraphFill");
                innerGo.transform.SetParent(go.transform);
                innerGo.transform.localPosition = Vector3.zero;
                innerGo.transform.localScale = Vector3.one * 0.2f;
                SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
                innerSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "ng_fountain_fill",
                    48,
                    new Color(0.22f, 0.78f, 0.98f, 0.20f),
                    GameCatalog.Hex("#bae6fd"),
                    2f);
                innerSr.sortingOrder = -9964;
                innerSr.enabled = false;

                _ngHolyFountains.Add(new HolyFountainTrap
                {
                    Go = go,
                    FountainSr = fountainSr,
                    RingSr = ringSr,
                    InnerSr = innerSr,
                    Pos = pos,
                    CycleTimer = 1.2f + (i % 3) * 1.15f,
                    Phase = 0,
                    SpinAngleDeg = i * 30f,
                    HasOwnPropSprite = hasOwnSprite
                });
            }
        }

        private void BuildAlleysFloorSpikes()
        {
            for (int i = 0; i < AlleysFloorSpikeCoords.Length; i++)
            {
                Vector2 raw = AlleysFloorSpikeCoords[i];
                if (Vector2.Distance(raw, WorldConfig.AltarPos) < WorldConfig.AltarSanctuaryRadius + 2.5f)
                    continue;

                Vector2 pos = FindSafeWalkablePos(raw, 0.9f);
                if (Vector2.Distance(pos, WorldConfig.AltarPos) < WorldConfig.AltarSanctuaryRadius + 2.0f)
                    continue;
                if (Vector2.Distance(pos, WorldConfig.PlayerStartPos) < 3.0f)
                    continue;

                GameObject go = new GameObject("NgFloorSpikes_" + i);
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = NgPlusHazardSprites.GetFloorSpikeTrapSprite(0);
                sr.sortingOrder = -9962;

                _ngFloorSpikes.Add(new FloorSpikeTrap
                {
                    Go = go,
                    Sr = sr,
                    Pos = pos,
                    CycleTimer = 1.0f + (i % 4) * 0.85f,
                    Phase = 0
                });
            }
        }

        private void SpawnWerewolfBossShockwave(Vector2 pos)
        {
            GameObject go = new GameObject("NgWolfBossShockwave");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.8f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetShockwaveRingSprite("ng_wolf_boss_wave", GameCatalog.Hex("#fb923c"), 96);
            sr.sortingOrder = 5150;

            _ngShockwaves.Add(new NgShockwaveHazard
            {
                Go = go,
                Sr = sr,
                Pos = pos,
                Elapsed = 0f,
                Duration = 0.62f,
                StartRadius = 0.85f,
                MaxRadius = 4.65f,
                Dodged = false
            });

            TriggerShake(0.16f, 0.20f);
            _audio?.PlayAt("wolf_boss_shockwave", pos);
            SpawnBurst(pos, 8, GameCatalog.Hex("#fb923c"));
        }

        private void UpdateNgPlusHazards(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            UpdateHolyFountainTraps(dt, frozen);
            UpdateFloorSpikeTraps(dt, frozen);
            UpdateSolarRayTraps(dt, frozen);
            UpdateNgShockwaves(dt, frozen);
        }

        private void UpdateSolarRayTraps(float dt, bool frozen)
        {
            const float dormantDur = 2.85f;
            const float teleDur = 1.25f;
            const float activeDur = 1.85f;
            const float rayRadius = 1.95f;

            for (int i = 0; i < _ngSolarRays.Count; i++)
            {
                SolarRayTrap r = _ngSolarRays[i];
                if (r.Go == null) continue;
                if (frozen) continue;

                // Gentle sweeping motion for patrolling ballroom sunbeams
                if (r.DriftAmp > 0.01f)
                {
                    r.DriftPhase += dt * r.DriftSpeed;
                    Vector2 cand = r.AnchorPos + r.DriftAxis * (Mathf.Sin(r.DriftPhase) * r.DriftAmp);
                    if (Vector2.Distance(cand, WorldConfig.AltarPos) > WorldConfig.AltarSanctuaryRadius + 2.0f)
                        r.CurrentPos = cand;
                    r.Go.transform.position = new Vector3(r.CurrentPos.x, r.CurrentPos.y, 0f);
                }

                r.CycleTimer -= dt;
                if (r.Phase == 0)
                {
                    if (r.GroundSr != null)
                    {
                        float shimmer = 0.14f + 0.08f * Mathf.Sin(Time.time * 4.5f + i);
                        r.GroundSr.color = new Color(1f, 0.94f, 0.64f, shimmer);
                        r.GroundSr.transform.Rotate(0f, 0f, dt * 8f);
                    }
                    if (r.InnerSr != null) r.InnerSr.enabled = false;
                    if (r.ColumnSr != null) r.ColumnSr.enabled = false;

                    if (r.CycleTimer <= 0f)
                    {
                        r.Phase = 1;
                        r.CycleTimer = teleDur;
                        r.DodgedThisCycle = false;
                        if (r.GroundSr != null) r.GroundSr.sprite = NgPlusHazardSprites.GetSolarRayGroundSprite(false);
                        if (r.InnerSr != null)
                        {
                            r.InnerSr.enabled = true;
                            r.InnerSr.transform.localScale = Vector3.one * 0.20f;
                        }
                        if (r.ColumnSr != null)
                        {
                            r.ColumnSr.enabled = true;
                            r.ColumnSr.color = new Color(1f, 0.95f, 0.70f, 0.16f);
                        }
                    }
                }
                else if (r.Phase == 1)
                {
                    float prog = 1f - Mathf.Clamp01(r.CycleTimer / teleDur);
                    if (r.InnerSr != null)
                        r.InnerSr.transform.localScale = Vector3.one * Mathf.Lerp(0.20f, rayRadius * 0.98f, prog);
                    if (r.GroundSr != null)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 22f);
                        r.GroundSr.color = new Color(1f, 0.96f, 0.72f, pulse);
                        r.GroundSr.transform.Rotate(0f, 0f, dt * 36f);
                    }
                    if (r.ColumnSr != null)
                    {
                        r.ColumnSr.enabled = true;
                        float colW = Mathf.Lerp(rayRadius * 0.35f, rayRadius * 1.15f, prog);
                        r.ColumnSr.transform.localScale = new Vector3(colW, 16.0f, 1f);
                        r.ColumnSr.color = new Color(1f, 0.95f, 0.72f, Mathf.Lerp(0.14f, 0.34f, prog));
                    }

                    if (r.CycleTimer <= 0f)
                    {
                        r.Phase = 2;
                        r.CycleTimer = activeDur;
                        if (r.GroundSr != null)
                        {
                            r.GroundSr.sprite = NgPlusHazardSprites.GetSolarRayGroundSprite(true);
                            r.GroundSr.color = Color.white;
                        }
                        if (r.InnerSr != null) r.InnerSr.enabled = false;
                        if (r.ColumnSr != null)
                        {
                            r.ColumnSr.enabled = true;
                            r.ColumnSr.transform.localScale = new Vector3(rayRadius * 2.05f, 16.0f, 1f);
                            r.ColumnSr.color = Color.white;
                        }
                        if (Vector2.Distance(r.CurrentPos, _playerPos) < 16f)
                        {
                            SpawnBurst(r.CurrentPos + Vector2.up * 0.5f, 7, GameCatalog.Hex("#fde047"));
                            _audio?.PlayAt("solar_ray_ignite", r.CurrentPos);
                        }
                    }
                }
                else
                {
                    float fade = r.CycleTimer < 0.28f ? Mathf.Clamp01(r.CycleTimer / 0.28f) : 1f;
                    float flicker = 0.88f + 0.12f * Mathf.Sin(Time.time * 26f + i * 1.9f);
                    if (r.GroundSr != null)
                    {
                        r.GroundSr.transform.Rotate(0f, 0f, dt * 42f);
                        r.GroundSr.color = new Color(1f, 0.98f, 0.88f, fade * flicker);
                    }
                    if (r.ColumnSr != null)
                    {
                        float beamPulse = 1f + 0.06f * Mathf.Sin(Time.time * 18f + i);
                        r.ColumnSr.transform.localScale = new Vector3(rayRadius * 2.05f * beamPulse, 16.0f, 1f);
                        r.ColumnSr.color = new Color(1f, 0.98f, 0.86f, fade * flicker);
                    }

                    // Lethal sunbeam contact check (Bat Dash grants Perfect Dodge)
                    if (!IsPlayerInTree() && !HasPostTreeDropInvuln() && !IsPlayerInAltarSanctuary())
                    {
                        float d = Vector2.Distance(_playerPos, r.CurrentPos);
                        if (d <= rayRadius * 0.88f)
                        {
                            if (_dashInvulnTimer > 0f)
                            {
                                if (!r.DodgedThisCycle)
                                {
                                    r.DodgedThisCycle = true;
                                    TriggerPerfectDodge(r.CurrentPos + Vector2.up * 0.5f, null);
                                }
                            }
                            else if (IsGodModeActive())
                            {
                                TriggerGodModeBlockFx(r.CurrentPos + Vector2.up * 0.5f);
                            }
                            else
                            {
                                TriggerDeath(EnemyKind.Exorcist, "solar_ray", null, r.CurrentPos);
                                return;
                            }
                        }
                    }

                    if (r.CycleTimer <= 0f)
                    {
                        r.Phase = 0;
                        r.CycleTimer = dormantDur;
                        if (r.GroundSr != null)
                        {
                            r.GroundSr.sprite = NgPlusHazardSprites.GetSolarRayGroundSprite(false);
                            r.GroundSr.color = new Color(1f, 0.94f, 0.64f, 0.16f);
                        }
                        if (r.ColumnSr != null) r.ColumnSr.enabled = false;
                    }
                }
            }
        }

        private void UpdateHolyFountainTraps(float dt, bool frozen)
        {
            const float idleDur = 3.4f;
            const float teleDur = 1.15f;
            const float eruptDur = 1.65f;
            const float splashRadius = 2.45f;

            for (int i = 0; i < _ngHolyFountains.Count; i++)
            {
                HolyFountainTrap f = _ngHolyFountains[i];
                if (f.Go == null) continue;

                if (f.HasOwnPropSprite && f.FountainSr != null)
                {
                    int animF = Mathf.FloorToInt(Time.time * 4.5f + i) % 3;
                    f.FountainSr.sprite = EnvironmentSpriteAtlas.GetPropSprite("fountain", animF);
                }

                if (frozen) continue;

                f.CycleTimer -= dt;
                if (f.Phase == 0)
                {
                    if (f.RingSr != null)
                    {
                        float shimmer = 0.16f + 0.08f * Mathf.Sin(Time.time * 4f + i);
                        f.RingSr.color = new Color(0.55f, 0.90f, 1f, shimmer);
                        f.RingSr.transform.Rotate(0f, 0f, dt * 10f);
                    }
                    if (f.InnerSr != null) f.InnerSr.enabled = false;

                    if (f.CycleTimer <= 0f)
                    {
                        f.Phase = 1;
                        f.CycleTimer = teleDur;
                        f.DodgedThisCycle = false;
                        f.BurstsFired = 0;
                        if (f.RingSr != null) f.RingSr.sprite = NgPlusHazardSprites.GetHolyFountainRingSprite(false);
                        if (f.InnerSr != null)
                        {
                            f.InnerSr.enabled = true;
                            f.InnerSr.transform.localScale = Vector3.one * 0.25f;
                        }
                        if (Vector2.Distance(f.Pos, _playerPos) < 16f)
                            SpawnBurst(f.Pos + Vector2.up * 0.7f, 4, GameCatalog.Hex("#bae6fd"));
                    }
                }
                else if (f.Phase == 1)
                {
                    float prog = 1f - Mathf.Clamp01(f.CycleTimer / teleDur);
                    if (f.InnerSr != null)
                        f.InnerSr.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, splashRadius * 0.98f, prog);
                    if (f.RingSr != null)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 22f);
                        f.RingSr.color = new Color(1f, 1f, 1f, pulse);
                    }

                    if (f.CycleTimer <= 0f)
                    {
                        f.Phase = 2;
                        f.CycleTimer = eruptDur;
                        if (f.RingSr != null)
                        {
                            f.RingSr.sprite = NgPlusHazardSprites.GetHolyFountainRingSprite(true);
                            f.RingSr.color = Color.white;
                        }
                        if (f.InnerSr != null) f.InnerSr.enabled = false;

                        FireHolyFountainVolley(f, 6);
                        f.BurstsFired = 1;
                    }
                }
                else
                {
                    if (f.RingSr != null)
                    {
                        f.RingSr.transform.Rotate(0f, 0f, dt * 55f);
                        float fade = f.CycleTimer < 0.35f ? Mathf.Clamp01(f.CycleTimer / 0.35f) : 1f;
                        f.RingSr.color = new Color(1f, 1f, 1f, fade);
                    }

                    // Second offset spray burst midway through eruption
                    if (f.BurstsFired == 1 && f.CycleTimer <= eruptDur * 0.50f)
                    {
                        f.SpinAngleDeg += 30f;
                        FireHolyFountainVolley(f, 6);
                        f.BurstsFired = 2;
                    }

                    // Lethal holy water eruption ring around the fountain base
                    if (!IsPlayerInTree() && !HasPostTreeDropInvuln() && !IsPlayerInAltarSanctuary())
                    {
                        float d = Vector2.Distance(_playerPos, f.Pos);
                        if (d <= splashRadius * 0.92f)
                        {
                            if (_dashInvulnTimer > 0f)
                            {
                                if (!f.DodgedThisCycle)
                                {
                                    f.DodgedThisCycle = true;
                                    TriggerPerfectDodge(_playerPos + Vector2.up * 0.5f, null);
                                }
                            }
                            else if (IsGodModeActive())
                            {
                                TriggerGodModeBlockFx(_playerPos + Vector2.up * 0.5f);
                            }
                            else
                            {
                                TriggerDeath(EnemyKind.Exorcist, "holy_fountain", null, f.Pos);
                                return;
                            }
                        }
                    }

                    if (f.CycleTimer <= 0f)
                    {
                        f.Phase = 0;
                        f.CycleTimer = idleDur;
                        f.SpinAngleDeg = (f.SpinAngleDeg + 22f) % 360f;
                        if (f.RingSr != null)
                        {
                            f.RingSr.sprite = NgPlusHazardSprites.GetHolyFountainRingSprite(false);
                            f.RingSr.color = new Color(0.55f, 0.90f, 1f, 0.20f);
                        }
                    }
                }
            }
        }

        private void FireHolyFountainVolley(HolyFountainTrap f, int jetCount)
        {
            bool nearPlayer = Vector2.Distance(f.Pos, _playerPos) < 22f;
            if (!nearPlayer) return;

            SpawnBurst(f.Pos + Vector2.up * 0.8f, 7, GameCatalog.Hex("#7dd3fc"));
            if (Vector2.Distance(f.Pos, _playerPos) < 15f)
                _audio?.PlayAt("holy_water_throw", f.Pos, 0.85f);

            float step = 360f / jetCount;
            for (int k = 0; k < jetCount; k++)
            {
                float rad = (f.SpinAngleDeg + k * step) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                SpawnTypedProjectile(
                    ProjectileKind.HolyWaterJet,
                    f.Pos + dir * 0.95f + Vector2.up * 0.35f,
                    dir,
                    8.6f,
                    1.35f,
                    0.78f,
                    false);
            }
        }

        private void UpdateFloorSpikeTraps(float dt, bool frozen)
        {
            const float armedDur = 3.1f;
            const float teleDur = 0.95f;
            const float eruptDur = 1.45f;
            const float hitRadius = 1.62f;

            for (int i = 0; i < _ngFloorSpikes.Count; i++)
            {
                FloorSpikeTrap t = _ngFloorSpikes[i];
                if (t.Go == null || t.Sr == null) continue;
                if (frozen) continue;

                t.CycleTimer -= dt;
                if (t.Phase == 0)
                {
                    t.Sr.color = new Color(0.92f, 0.88f, 0.90f, 0.82f);
                    if (t.CycleTimer <= 0f)
                    {
                        t.Phase = 1;
                        t.CycleTimer = teleDur;
                        t.DodgedThisCycle = false;
                        t.Sr.sprite = NgPlusHazardSprites.GetFloorSpikeTrapSprite(1);
                        t.Sr.sortingOrder = -9960;
                        if (Vector2.Distance(t.Pos, _playerPos) < 12f)
                            SpawnBurst(t.Pos, 3, GameCatalog.Hex("#fbbf24"));
                    }
                }
                else if (t.Phase == 1)
                {
                    float jitter = Mathf.Sin(Time.time * 42f + i) * 0.05f;
                    t.Go.transform.position = new Vector3(t.Pos.x + jitter, t.Pos.y, 0f);
                    float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 24f);
                    t.Sr.color = new Color(1f, pulse, pulse, 1f);

                    if (t.CycleTimer <= 0f)
                    {
                        t.Phase = 2;
                        t.CycleTimer = eruptDur;
                        t.Go.transform.position = new Vector3(t.Pos.x, t.Pos.y, 0f);
                        t.Sr.sprite = NgPlusHazardSprites.GetFloorSpikeTrapSprite(2);
                        t.Sr.color = Color.white;
                        t.Sr.sortingOrder = Mathf.RoundToInt(-t.Pos.y * 100f);
                        if (Vector2.Distance(t.Pos, _playerPos) < 14f)
                        {
                            SpawnBurst(t.Pos + Vector2.up * 0.5f, 6, GameCatalog.Hex("#f59e0b"));
                            _audio?.PlayAt("wood_spikes_erupt", t.Pos);
                        }
                    }
                }
                else
                {
                    float fade = t.CycleTimer < 0.22f ? Mathf.Clamp01(t.CycleTimer / 0.22f) : 1f;
                    t.Sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 1f, fade));

                    if (!IsPlayerInTree() && !HasPostTreeDropInvuln() && !IsPlayerInAltarSanctuary())
                    {
                        float d = Vector2.Distance(_playerPos, t.Pos);
                        if (d <= hitRadius)
                        {
                            if (_dashInvulnTimer > 0f)
                            {
                                if (!t.DodgedThisCycle)
                                {
                                    t.DodgedThisCycle = true;
                                    TriggerPerfectDodge(t.Pos + Vector2.up * 0.5f, null);
                                }
                            }
                            else if (IsGodModeActive())
                            {
                                TriggerGodModeBlockFx(t.Pos + Vector2.up * 0.5f);
                            }
                            else
                            {
                                TriggerDeath(EnemyKind.Hunter, "wood_spikes", null, t.Pos);
                                return;
                            }
                        }
                    }

                    if (t.CycleTimer <= 0f)
                    {
                        t.Phase = 0;
                        t.CycleTimer = armedDur;
                        t.Sr.sprite = NgPlusHazardSprites.GetFloorSpikeTrapSprite(0);
                        t.Sr.sortingOrder = -9962;
                    }
                }
            }
        }

        private void UpdateNgShockwaves(float dt, bool frozen)
        {
            for (int i = _ngShockwaves.Count - 1; i >= 0; i--)
            {
                NgShockwaveHazard sw = _ngShockwaves[i];
                if (sw.Go == null)
                {
                    _ngShockwaves.RemoveAt(i);
                    continue;
                }
                if (frozen) continue;

                sw.Elapsed += dt;
                float prog = Mathf.Clamp01(sw.Elapsed / sw.Duration);
                float curRad = Mathf.Lerp(sw.StartRadius, sw.MaxRadius, prog);
                sw.Go.transform.localScale = Vector3.one * curRad;
                if (sw.Sr != null)
                    sw.Sr.color = new Color(1f, 0.72f, 0.38f, (1f - prog) * 0.92f);

                if (prog >= 0.08f && prog <= 0.92f && !IsPlayerInTree() && !HasPostTreeDropInvuln() && !IsPlayerInAltarSanctuary())
                {
                    float d = Vector2.Distance(_playerPos, sw.Pos);
                    if (Mathf.Abs(d - curRad) <= 0.68f)
                    {
                        if (_dashInvulnTimer > 0f)
                        {
                            if (!sw.Dodged)
                            {
                                sw.Dodged = true;
                                TriggerPerfectDodge(_playerPos + Vector2.up * 0.4f, null);
                            }
                        }
                        else if (IsGodModeActive())
                        {
                            TriggerGodModeBlockFx(_playerPos + Vector2.up * 0.4f);
                        }
                        else
                        {
                            TriggerDeath(EnemyKind.WerewolfBoss, "werewolf_boss_shockwave", null, sw.Pos);
                            return;
                        }
                    }
                }

                if (sw.Elapsed >= sw.Duration)
                {
                    Destroy(sw.Go);
                    _ngShockwaves.RemoveAt(i);
                }
            }
        }

        private void DrawNgPlusMinimapMarkers(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            // Varehim Altar Lock pulsing violet marker (Map 1)
            if (IsAltarBlockedByVarehim())
            {
                float ax = ix + WorldConfig.AltarPos.x * sx;
                float ay = iy + ih - WorldConfig.AltarPos.y * sy;
                float s = 8f + Mathf.Sin(Time.unscaledTime * 12f) * 2.2f;
                GUI.color = new Color(0.86f, 0.24f, 0.96f, 0.88f * alphaMult);
                GUI.DrawTexture(new Rect(ax - s * 0.5f, ay - s * 0.5f, s, s), _whiteTex);
            }

            if (!IsNgPlusMapActive()) return;

            // Holy water fountains on Cloister
            for (int i = 0; i < _ngHolyFountains.Count; i++)
            {
                HolyFountainTrap f = _ngHolyFountains[i];
                if (!IsWithinRadarRange(f.Pos)) continue;
                float fx = ix + f.Pos.x * sx;
                float fy = iy + ih - f.Pos.y * sy;
                float sz = f.Phase == 2 ? 5.5f : (f.Phase == 1 ? 4.2f : 3.0f);
                GUI.color = f.Phase == 2
                    ? new Color(0.22f, 0.86f, 1f, 0.95f * alphaMult)
                    : (f.Phase == 1
                        ? new Color(0.98f, 0.90f, 0.40f, 0.80f * alphaMult)
                        : new Color(0.22f, 0.65f, 0.85f, 0.45f * alphaMult));
                GUI.DrawTexture(new Rect(fx - sz * 0.5f, fy - sz * 0.5f, sz, sz), _whiteTex);
            }

            // Floor wooden spikes on Alleys (show when telegraphing or erupted)
            for (int i = 0; i < _ngFloorSpikes.Count; i++)
            {
                FloorSpikeTrap t = _ngFloorSpikes[i];
                if (t.Phase == 0 || !IsWithinRadarRange(t.Pos)) continue;
                float tx = ix + t.Pos.x * sx;
                float ty = iy + ih - t.Pos.y * sy;
                float sz = t.Phase == 2 ? 4.8f : 3.4f;
                GUI.color = t.Phase == 2
                    ? new Color(0.96f, 0.34f, 0.22f, 0.92f * alphaMult)
                    : new Color(0.98f, 0.78f, 0.28f, 0.72f * alphaMult);
                GUI.DrawTexture(new Rect(tx - sz * 0.5f, ty - sz * 0.5f, sz, sz), _whiteTex);
            }

            // Solar Rays on Ballroom (Map 4)
            for (int i = 0; i < _ngSolarRays.Count; i++)
            {
                SolarRayTrap r = _ngSolarRays[i];
                if (r.Phase == 0 || !IsWithinRadarRange(r.CurrentPos)) continue;
                float rx = ix + r.CurrentPos.x * sx;
                float ry = iy + ih - r.CurrentPos.y * sy;
                float sz = r.Phase == 2 ? 5.8f : 4.0f;
                GUI.color = r.Phase == 2
                    ? new Color(1f, 0.94f, 0.35f, 0.96f * alphaMult)
                    : new Color(0.98f, 0.76f, 0.22f, 0.70f * alphaMult);
                GUI.DrawTexture(new Rect(rx - sz * 0.5f, ry - sz * 0.5f, sz, sz), _whiteTex);
            }
        }
    }
}
