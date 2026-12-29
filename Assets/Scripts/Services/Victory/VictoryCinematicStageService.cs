using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    internal enum VictoryEndingKind
    {
        MorganaKingCoronation = 0,   // Main Game (Classic): Red sky + Rising Castle + Happy Vampires + Levitating Crown & Cape
        CloisterBloodFountains = 1,  // Extra Map 1: Holy Fountains turn Crimson Red + Happy Vampires + Nightmare Cat
        AlleysBlackRoses = 2,        // Extra Map 2: Wood Spikes shatter + Black Roses bloom + Happy Vampires + 3 Bats
        BallroomSolarAscension = 3   // Extra Map 3 (Grand Finale): Absorb Solar Rays + Daylight Walk + Golden Gothic Suit
    }

    /// <summary>
    /// Live in-game world choreography service for all 4 endings:
    /// spawns and animates the rising vampire castle, cheerful celebrating vampires, descending crown,
    /// blood-red fountains + Nightmare reveal, shattering wood spikes + blooming black roses + 3 bats,
    /// and golden solar ray absorption into daylight mastery.
    /// </summary>
    internal sealed class VictoryCinematicStageService
    {
        private sealed class HappyVampireActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 StartPos;
            public Vector2 TargetPos;
            public Vector2 CurrentPos;
            public float SpawnDelay;
            public float WalkPhase;
            public float JumpPhase;
            public int Variant;
            public bool Arrived;
        }

        private sealed class RoseBloomActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float Delay;
            public float TargetScale;
            public bool Popped;
        }

        private sealed class SplinterActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float RotSpeed;
            public float Age;
            public float Life;
        }

        private sealed class RedFountainActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject PoolGo;
            public SpriteRenderer PoolSr;
            public float Delay;
            public int FrameOffset;
        }

        private sealed class ConvergeRayActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float BaseAngleDeg;
            public float Phase;
        }

        private sealed class DustPuffActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 OriginPos;
            public Vector2 DriftVel;
            public float StartTime;
            public float Life;
            public float BaseScale;
            public float Phase;
        }

        private sealed class SpiralBatActor
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float AngleOffset;
            public float Delay;
            public float MaxRadius;
            public float PeakLift;
            public float Scale;
        }

        private Transform _root;
        private VictoryEndingKind _kind;
        private Vector2 _centerPos;
        private Vector2 _latestPlayerPos;
        private float _elapsed;
        private bool _active;

        // Main ending: Rising Gothic Castle + Illuminated Windows + Fissure + Dust + Bat Spiral + Descending Crown + Radiance
        private GameObject _castleGo;
        private SpriteRenderer _castleSr;
        private GameObject _castleGlowGo;
        private SpriteRenderer _castleGlowSr;
        private GameObject _fissureGo;
        private SpriteRenderer _fissureSr;
        private GameObject _crownGo;
        private SpriteRenderer _crownSr;
        private bool _crownArt; // couronne du nouveau vampire, ancree a sa base
        private GameObject _kingHaloGo;
        private SpriteRenderer _kingHaloSr;
        private Vector2 _castleAnchorPos;
        private bool _castleArt; // nouveau chateau Blender, a sa vraie taille
        private float _castleScale = 1.24f;

        // Extra Map 1: Nightmare Reveal Actor
        private GameObject _nightmareRevealGo;
        private SpriteRenderer _nightmareRevealSr;
        private Vector2 _nightmareStartPos;

        // Extra Map 2: 3 Royal Bats Reveal Actors
        private readonly List<GameObject> _batRevealGos = new List<GameObject>();
        private readonly List<SpriteRenderer> _batRevealSrs = new List<SpriteRenderer>();

        private readonly List<DustPuffActor> _dustPuffs = new List<DustPuffActor>();
        private readonly List<SpiralBatActor> _spiralBats = new List<SpiralBatActor>();
        private readonly List<HappyVampireActor> _happyVamps = new List<HappyVampireActor>();
        private readonly List<RoseBloomActor> _roses = new List<RoseBloomActor>();
        private readonly List<SplinterActor> _splinters = new List<SplinterActor>();
        private readonly List<RedFountainActor> _redFountains = new List<RedFountainActor>();
        private readonly List<ConvergeRayActor> _solarBeams = new List<ConvergeRayActor>();

        public bool IsActive => _active;
        public VictoryEndingKind Kind => _kind;
        public Vector2 FocusWorldPos
        {
            get
            {
                if (_castleGo != null && _kind == VictoryEndingKind.MorganaKingCoronation)
                {
                    Vector2 castleAltarFocus = Vector2.Lerp(_centerPos, _castleAnchorPos + Vector2.up * (_castleArt ? 6.2f : 1.6f), 0.36f);
                    Vector2 kingCloseFocus = _latestPlayerPos + Vector2.up * (_castleArt ? 3.6f : 1.25f);
                    if (_elapsed < 3.85f)
                        return castleAltarFocus;
                    float u = Mathf.Clamp01((_elapsed - 3.85f) / 1.05f);
                    float smooth = u * u * (3f - 2f * u);
                    return Vector2.Lerp(castleAltarFocus, kingCloseFocus, smooth);
                }
                return _centerPos + Vector2.up * 0.6f;
            }
        }

        public void Begin(
            Transform parentHost,
            VictoryEndingKind kind,
            Vector2 playerPos,
            List<Vector2> mapSiteCoords)
        {
            Cleanup();

            _kind = kind;
            _centerPos = playerPos;
            _latestPlayerPos = playerPos;
            _elapsed = 0f;
            _active = true;

            GameObject rootGo = new GameObject("VictoryLiveStage_" + kind);
            if (parentHost != null)
                rootGo.transform.SetParent(parentHost, false);
            _root = rootGo.transform;

            switch (kind)
            {
                case VictoryEndingKind.MorganaKingCoronation:
                    SetupMorganaCoronationStage(playerPos);
                    break;
                case VictoryEndingKind.CloisterBloodFountains:
                    SetupCloisterRedFountainsStage(playerPos, mapSiteCoords);
                    break;
                case VictoryEndingKind.AlleysBlackRoses:
                    SetupAlleysBlackRosesStage(playerPos, mapSiteCoords);
                    break;
                case VictoryEndingKind.BallroomSolarAscension:
                    SetupBallroomSolarStage(playerPos);
                    break;
            }
        }

        private void SetupMorganaCoronationStage(Vector2 playerPos)
        {
            // Place the emerging Gothic Vampire Castle dramatically right behind the levitating player
            _castleAnchorPos = new Vector2(
                Mathf.Clamp(playerPos.x, 12f, WorldConfig.WorldW - 12f),
                Mathf.Clamp(playerPos.y + 3.2f, 12f, WorldConfig.WorldH - 12f));
            _castleArt = VictoryCastleArt.Available;
            _castleScale = _castleArt ? 1f : 1.24f;
            int castleOrder = Mathf.RoundToInt(-_castleAnchorPos.y * 100f) - 24;

            // Glowing crimson ground fissure where the castle breaks through the floor
            _fissureGo = new GameObject("CastleGroundFissure");
            _fissureGo.transform.SetParent(_root, false);
            _fissureGo.transform.position = new Vector3(_castleAnchorPos.x, _castleAnchorPos.y - (_castleArt ? 0.25f : 0.15f), 0f);
            _fissureGo.transform.localScale = Vector3.zero;
            _fissureSr = _fissureGo.AddComponent<SpriteRenderer>();
            _fissureSr.sprite = _castleArt ? VictoryCastleArt.GetFissure() : VictoryPropsSpriteService.GetGroundFissureSprite();
            _fissureSr.sortingOrder = castleOrder + 6;

            // Gothic Castle emerging via 24 crisp vertical slices at constant scale (zero vertical squash)
            _castleGo = new GameObject("RisingVampireCastle");
            _castleGo.transform.SetParent(_root, false);
            _castleGo.transform.position = new Vector3(_castleAnchorPos.x, _castleAnchorPos.y - 0.25f, 0f);
            _castleGo.transform.localScale = Vector3.one * _castleScale;
            _castleSr = _castleGo.AddComponent<SpriteRenderer>();
            _castleSr.sprite = GetCastleRise(0.04f);
            _castleSr.sortingOrder = castleOrder;
            _castleSr.color = new Color(1f, 0.94f, 0.96f, 0f);

            // Warm golden illuminated windows, rose window, and archway overlay
            _castleGlowGo = new GameObject("RisingVampireCastleGlow");
            _castleGlowGo.transform.SetParent(_root, false);
            _castleGlowGo.transform.position = new Vector3(_castleAnchorPos.x, _castleAnchorPos.y - 0.25f, 0f);
            _castleGlowGo.transform.localScale = Vector3.one * _castleScale;
            _castleGlowSr = _castleGlowGo.AddComponent<SpriteRenderer>();
            _castleGlowSr.sprite = _castleArt ? VictoryCastleArt.GetLights() : VictoryPropsSpriteService.GetGothicCastleWindowsGlowSprite();
            _castleGlowSr.sortingOrder = castleOrder + 2;
            _castleGlowSr.color = new Color(1f, 0.96f, 0.82f, 0f);

            // 8 stone dust puffs billowing left & right along the fissure during castle emergence (t = 1.45s -> 3.55s)
            Sprite dustSprite = VictoryPropsSpriteService.GetStoneDustPuffSprite();
            for (int i = 0; i < 8; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                int pair = i / 2;
                Vector2 origin = _castleAnchorPos + new Vector2(side * (_castleArt ? 1.6f + pair * 1.9f : 0.55f + pair * 0.68f), -0.18f + (pair % 2) * 0.12f);
                GameObject dGo = new GameObject("CastleDustPuff_" + i);
                dGo.transform.SetParent(_root, false);
                dGo.transform.position = new Vector3(origin.x, origin.y, 0f);
                dGo.transform.localScale = Vector3.zero;
                SpriteRenderer dSr = dGo.AddComponent<SpriteRenderer>();
                dSr.sprite = dustSprite;
                dSr.flipX = side < 0f;
                dSr.sortingOrder = castleOrder + 8 + (i % 2);
                dSr.color = new Color(1f, 1f, 1f, 0f);

                float startT = 1.45f + i * 0.15f;
                _dustPuffs.Add(new DustPuffActor
                {
                    Go = dGo,
                    Sr = dSr,
                    OriginPos = origin,
                    DriftVel = new Vector2(side * (1.35f + pair * 0.32f), 0.70f + (i % 3) * 0.24f),
                    StartTime = startT,
                    Life = Mathf.Clamp(3.55f - startT, 0.85f, 1.45f),
                    BaseScale = 1.05f + (i % 3) * 0.22f,
                    Phase = i * 0.95f
                });
            }

            // Radiant golden-crimson coronation halo behind levitating player
            _kingHaloGo = new GameObject("CoronationHalo");
            _kingHaloGo.transform.SetParent(_root, false);
            _kingHaloGo.transform.position = new Vector3(playerPos.x, playerPos.y + 1.4f, 0f);
            _kingHaloGo.transform.localScale = Vector3.zero;
            _kingHaloSr = _kingHaloGo.AddComponent<SpriteRenderer>();
            _kingHaloSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("king_coronation_halo", new Color(1f, 0.72f, 0.28f, 0.85f), 64);
            _kingHaloSr.sortingOrder = 5590;

            // 8 small royal bats for the ascending cape-unfurl spiral flourish (t = 4.85s -> 6.05s)
            for (int i = 0; i < 8; i++)
            {
                GameObject bGo = new GameObject("CoronationSpiralBat_" + i);
                bGo.transform.SetParent(_root, false);
                bGo.transform.position = new Vector3(playerPos.x, playerPos.y + 1.2f, 0f);
                float sc = 0.62f + (i % 3) * 0.08f;
                bGo.transform.localScale = Vector3.one * sc;
                SpriteRenderer bSr = bGo.AddComponent<SpriteRenderer>();
                bSr.sprite = CompanionSpriteService.GetRoyalBatSprite(i);
                bSr.sortingOrder = 5626;
                bSr.color = new Color(1f, 1f, 1f, 0f);
                _spiralBats.Add(new SpiralBatActor
                {
                    Go = bGo,
                    Sr = bSr,
                    AngleOffset = i * (Mathf.PI * 2f / 8f),
                    Delay = (i % 4) * 0.045f,
                    MaxRadius = 2.65f + (i % 3) * 0.55f,
                    PeakLift = 2.85f + (i % 4) * 0.42f,
                    Scale = sc
                });
            }

            // Floating Royal Crown that visibly descends onto the Vampire King's head (t = 5.05s -> 6.08s)
            _crownGo = new GameObject("DescendingRoyalCrown");
            _crownGo.transform.SetParent(_root, false);
            _crownGo.transform.position = new Vector3(playerPos.x, playerPos.y + 5.8f, 0f);
            _crownGo.transform.localScale = Vector3.one * 1.15f;
            _crownSr = _crownGo.AddComponent<SpriteRenderer>();
            Sprite crownArt = VampireCoronationArt.GetCrown();
            _crownArt = crownArt != null;
            _crownSr.sprite = _crownArt ? crownArt : VampireCoronationSpriteService.GetFloatingCrownSprite();
            _crownSr.sortingOrder = 5645;
            _crownSr.color = new Color(1f, 1f, 1f, 0f);

            // 8 cheerful vampires pouring out of the castle gates and celebrating around the player
            Vector2 gatePos = _castleAnchorPos + new Vector2(0f, 0.1f);
            for (int i = 0; i < 8; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                int rank = i / 2;
                float spreadX = side * (2.2f + rank * 1.35f) + UnityEngine.Random.Range(-0.35f, 0.35f);
                float spreadY = -1.6f - (rank % 2) * 1.25f + UnityEngine.Random.Range(-0.3f, 0.3f);
                Vector2 target = playerPos + new Vector2(spreadX, spreadY);
                SpawnHappyVampireActor(gatePos + new Vector2(side * 0.35f, 0f), target, 3.15f + i * 0.20f, i);
            }
        }

        private void SetupCloisterRedFountainsStage(Vector2 playerPos, List<Vector2> fountainCoords)
        {
            // Spawn crimson blood-water jets at nearby fountain coordinates + flanking player for dramatic framing
            List<Vector2> sites = new List<Vector2>();
            sites.Add(playerPos + new Vector2(-3.4f, 1.5f));
            sites.Add(playerPos + new Vector2(3.4f, 1.5f));
            sites.Add(playerPos + new Vector2(0f, 3.3f));
            if (fountainCoords != null)
            {
                for (int i = 0; i < fountainCoords.Count; i++)
                {
                    if (Vector2.Distance(fountainCoords[i], playerPos) <= 13.5f)
                        sites.Add(fountainCoords[i]);
                }
            }

            for (int i = 0; i < sites.Count; i++)
            {
                Vector2 p = sites[i];
                GameObject poolGo = new GameObject("RedFountainPool_" + i);
                poolGo.transform.SetParent(_root, false);
                poolGo.transform.position = new Vector3(p.x, p.y, 0f);
                poolGo.transform.localScale = Vector3.zero;
                SpriteRenderer poolSr = poolGo.AddComponent<SpriteRenderer>();
                poolSr.sprite = VfxSpriteAtlas.GetCrimsonGroundPoolSprite();
                poolSr.sortingOrder = -9952;

                GameObject go = new GameObject("RedFountainJet_" + i);
                go.transform.SetParent(_root, false);
                go.transform.position = new Vector3(p.x, p.y + 0.1f, 0f);
                go.transform.localScale = new Vector3(1.1f, 0.01f, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = VictoryPropsSpriteService.GetRedFountainJetSprite(i);
                sr.sortingOrder = Mathf.RoundToInt(-p.y * 100f) + 25;
                sr.color = new Color(1f, 1f, 1f, 0f);

                _redFountains.Add(new RedFountainActor
                {
                    Go = go,
                    Sr = sr,
                    PoolGo = poolGo,
                    PoolSr = poolSr,
                    Delay = 0.25f + i * 0.16f,
                    FrameOffset = i
                });
            }

            // 6 happy vampires running in to celebrate around the crimson fountains
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f) + 0.35f;
                Vector2 start = playerPos + new Vector2(Mathf.Cos(ang) * 9.5f, Mathf.Sin(ang) * 7.0f);
                Vector2 target = playerPos + new Vector2(Mathf.Cos(ang) * 3.1f, Mathf.Sin(ang) * 2.2f);
                SpawnHappyVampireActor(start, target, 0.9f + i * 0.18f, i);
            }

            // Nightmare black cat bounding in to join the player's side!
            _nightmareStartPos = playerPos + new Vector2(-6.5f, -1.2f);
            _nightmareRevealGo = new GameObject("VictoryNightmareReveal");
            _nightmareRevealGo.transform.SetParent(_root, false);
            _nightmareRevealGo.transform.position = new Vector3(_nightmareStartPos.x, _nightmareStartPos.y, 0f);
            _nightmareRevealGo.transform.localScale = Vector3.one * 1.12f;
            _nightmareRevealSr = _nightmareRevealGo.AddComponent<SpriteRenderer>();
            _nightmareRevealSr.sprite = CompanionSpriteService.GetNightmareCatSprite(0, false);
            _nightmareRevealSr.sortingOrder = 5620;
            _nightmareRevealSr.color = new Color(1f, 1f, 1f, 0f);
        }

        private void SetupAlleysBlackRosesStage(Vector2 playerPos, List<Vector2> spikeCoords)
        {
            // Gather crack/rose positions around the player AND at nearby shattered spike spots
            List<Vector2> bloomPoints = new List<Vector2>();
            for (int i = 0; i < 14; i++)
            {
                float ang = i * (Mathf.PI * 2f / 14f) + UnityEngine.Random.Range(-0.18f, 0.18f);
                float rad = i < 6 ? UnityEngine.Random.Range(1.8f, 3.2f) : UnityEngine.Random.Range(3.6f, 6.2f);
                bloomPoints.Add(playerPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.78f));
            }
            if (spikeCoords != null)
            {
                for (int i = 0; i < spikeCoords.Count; i++)
                {
                    if (Vector2.Distance(spikeCoords[i], playerPos) <= 12.5f)
                        bloomPoints.Add(spikeCoords[i]);
                }
            }

            Sprite splinterSprite = VictoryPropsSpriteService.GetWoodSplinterSprite();
            for (int i = 0; i < bloomPoints.Count; i++)
            {
                Vector2 p = bloomPoints[i];
                // Flying wood splinters shattering out from the spike cracks
                for (int k = 0; k < 2; k++)
                {
                    GameObject sGo = new GameObject("WoodSplinter_" + i + "_" + k);
                    sGo.transform.SetParent(_root, false);
                    sGo.transform.position = new Vector3(p.x, p.y + 0.15f, 0f);
                    SpriteRenderer sSr = sGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = splinterSprite;
                    sSr.sortingOrder = Mathf.RoundToInt(-p.y * 100f) + 30;
                    _splinters.Add(new SplinterActor
                    {
                        Go = sGo,
                        Sr = sSr,
                        Pos = p + new Vector2(0f, 0.15f),
                        Vel = new Vector2(UnityEngine.Random.Range(-3.2f, 3.2f), UnityEngine.Random.Range(2.4f, 5.4f)),
                        RotSpeed = UnityEngine.Random.Range(-420f, 420f),
                        Age = -0.15f - (i % 5) * 0.08f,
                        Life = UnityEngine.Random.Range(0.75f, 1.15f)
                    });
                }

                // Black gothic rose blooming up from the exact shattered wood spot!
                GameObject rGo = new GameObject("BlackRoseBloom_" + i);
                rGo.transform.SetParent(_root, false);
                rGo.transform.position = new Vector3(p.x, p.y, 0f);
                rGo.transform.localScale = Vector3.zero;
                SpriteRenderer rSr = rGo.AddComponent<SpriteRenderer>();
                rSr.sprite = VictoryPropsSpriteService.GetBlackRoseBloomSprite(0);
                rSr.sortingOrder = Mathf.RoundToInt(-p.y * 100f) + 6;
                _roses.Add(new RoseBloomActor
                {
                    Go = rGo,
                    Sr = rSr,
                    Delay = 0.70f + (i % 7) * 0.16f,
                    TargetScale = UnityEngine.Random.Range(0.95f, 1.32f),
                    Popped = false
                });
            }

            // 6 happy vampires celebrating among the blooming black roses
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f) + 0.25f;
                Vector2 start = playerPos + new Vector2(Mathf.Cos(ang) * 9.5f, Mathf.Sin(ang) * 7.0f);
                Vector2 target = playerPos + new Vector2(Mathf.Cos(ang) * 3.2f, Mathf.Sin(ang) * 2.2f);
                SpawnHappyVampireActor(start, target, 1.35f + i * 0.18f, i);
            }

            // 3 royal bats swooping in from above to form the player's entourage
            for (int i = 0; i < 3; i++)
            {
                GameObject bGo = new GameObject("VictoryBatReveal_" + i);
                bGo.transform.SetParent(_root, false);
                bGo.transform.position = new Vector3(playerPos.x, playerPos.y + 7.5f, 0f);
                bGo.transform.localScale = Vector3.one * 0.90f;
                SpriteRenderer bSr = bGo.AddComponent<SpriteRenderer>();
                bSr.sprite = CompanionSpriteService.GetRoyalBatSprite(i);
                bSr.sortingOrder = 5630;
                bSr.color = new Color(1f, 1f, 1f, 0f);
                _batRevealGos.Add(bGo);
                _batRevealSrs.Add(bSr);
            }
        }

        private void SetupBallroomSolarStage(Vector2 playerPos)
        {
            // 6 golden solar rays converging right onto the levitating player to be absorbed!
            Sprite beamSp = VictoryPropsSpriteService.GetSolarConvergeBeamSprite();
            for (int i = 0; i < 6; i++)
            {
                float angleDeg = -52f + i * (104f / 5f);
                GameObject go = new GameObject("SolarAbsorbRay_" + i);
                go.transform.SetParent(_root, false);
                go.transform.position = new Vector3(playerPos.x, playerPos.y + 1.15f, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                go.transform.localScale = new Vector3(0.95f, 1.45f, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = beamSp;
                sr.sortingOrder = 5618;
                sr.color = new Color(1f, 0.94f, 0.65f, 0f);
                CrimsonHdrMaterials.ApplyGlow(sr);
                _solarBeams.Add(new ConvergeRayActor
                {
                    Go = go,
                    Sr = sr,
                    BaseAngleDeg = angleDeg,
                    Phase = i * 1.1f
                });
            }

            // Radiant golden solar halo behind player as they absorb the sun
            _kingHaloGo = new GameObject("SolarMasteryHalo");
            _kingHaloGo.transform.SetParent(_root, false);
            _kingHaloGo.transform.position = new Vector3(playerPos.x, playerPos.y + 1.45f, 0f);
            _kingHaloGo.transform.localScale = Vector3.zero;
            _kingHaloSr = _kingHaloGo.AddComponent<SpriteRenderer>();
            _kingHaloSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("solar_mastery_halo", new Color(1f, 0.88f, 0.42f, 0.92f), 64);
            _kingHaloSr.sortingOrder = 5590;

            // 8 cheerful vampires stepping out to celebrate freely in the warm golden daylight!
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 2f / 8f) + 0.2f;
                Vector2 start = playerPos + new Vector2(Mathf.Cos(ang) * 9.8f, Mathf.Sin(ang) * 7.4f);
                Vector2 target = playerPos + new Vector2(Mathf.Cos(ang) * 3.4f, Mathf.Sin(ang) * 2.4f);
                SpawnHappyVampireActor(start, target, 3.85f + i * 0.16f, i);
            }
        }

        private void SpawnHappyVampireActor(Vector2 start, Vector2 target, float delay, int variant)
        {
            GameObject go = new GameObject("HappyVampire_" + _happyVamps.Count);
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(start.x, start.y, 0f);
            go.transform.localScale = Vector3.one * 0.94f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite guest = VampireCoronationArt.GetGuest(variant, false, 0f);
            sr.sprite = guest != null ? guest : VictoryPropsSpriteService.GetHappyVampireSprite(variant, 0);
            sr.color = new Color(1f, 1f, 1f, 0f);
            sr.sortingOrder = Mathf.RoundToInt(-start.y * 100f) + 4;

            _happyVamps.Add(new HappyVampireActor
            {
                Go = go,
                Sr = sr,
                StartPos = start,
                TargetPos = target,
                CurrentPos = start,
                SpawnDelay = delay,
                WalkPhase = variant * 1.3f,
                JumpPhase = variant * 1.9f,
                Variant = variant,
                Arrived = false
            });
        }

        public void Tick(float dt, float fadeOutMul, Vector2 playerWorldPos, float playerLiftY)
        {
            if (!_active || _root == null) return;
            _elapsed += dt;
            _latestPlayerPos = playerWorldPos;
            float master = Mathf.Clamp01(fadeOutMul);

            switch (_kind)
            {
                case VictoryEndingKind.MorganaKingCoronation:
                    TickMorganaCoronation(dt, master, playerWorldPos, playerLiftY);
                    break;
                case VictoryEndingKind.CloisterBloodFountains:
                    TickCloisterRedFountains(dt, master, playerWorldPos);
                    break;
                case VictoryEndingKind.AlleysBlackRoses:
                    TickAlleysBlackRoses(dt, master, playerWorldPos);
                    break;
                case VictoryEndingKind.BallroomSolarAscension:
                    TickBallroomSolar(dt, master, playerWorldPos, playerLiftY);
                    break;
            }

            TickHappyVampires(dt, master);
        }

        private Sprite GetCastleRise(float progress01) =>
            _castleArt ? VictoryCastleArt.GetRise(progress01) : VictoryPropsSpriteService.GetGothicCastleRiseSlice(progress01);

        private void TickMorganaCoronation(float dt, float master, Vector2 playerPos, float playerLiftY)
        {
            // 1. Ground fissure opens at t = 1.20s..2.05s
            if (_fissureGo != null && _fissureSr != null)
            {
                float ft = Mathf.Clamp01((_elapsed - 1.20f) / 0.85f);
                float fe = 1f - Mathf.Pow(1f - ft, 3f);
                float pulse = 0.94f + 0.06f * Mathf.Sin(_elapsed * 7f);
                _fissureGo.transform.localScale = _castleArt
                    ? new Vector3(fe, Mathf.Clamp01(fe * 1.3f), 1f)
                    : new Vector3(1.45f * fe * pulse, 1.25f * fe, 1f);
                _fissureSr.color = _castleArt ? new Color(1f, 0.94f + pulse * 0.06f, 1f, fe * master) : new Color(1f, 0.9f, 0.92f, fe * master);
            }

            // 2. Gothic Vampire Castle emerges via 24 crisp vertical slices at constant scale (t = 1.45s -> 3.50s)
            Vector3 castlePos = new Vector3(_castleAnchorPos.x, _castleAnchorPos.y - 0.25f, 0f);
            if (_castleGo != null && _castleSr != null)
            {
                float ct = Mathf.Clamp01((_elapsed - 1.45f) / 2.05f);
                float ce = 1f - Mathf.Pow(1f - ct, 2.3f);
                float tremorX = (ct > 0f && ct < 0.98f) ? Mathf.Sin(_elapsed * 50f) * 0.09f * (1f - ct) : 0f;
                castlePos = new Vector3(_castleAnchorPos.x + tremorX, _castleAnchorPos.y - 0.25f, 0f);
                _castleGo.transform.position = castlePos;
                _castleGo.transform.localScale = Vector3.one * _castleScale;
                if (ct > 0f)
                    _castleSr.sprite = GetCastleRise(Mathf.Max(0.04f, ce));
                _castleSr.color = new Color(1f, 0.94f, 0.96f, Mathf.Clamp01(ct * 4.5f) * master);
            }

            // 2b. Illuminated castle windows & archway warm up (t = 3.25s -> 4.45s) with candlelight shimmer
            if (_castleGlowGo != null && _castleGlowSr != null)
            {
                _castleGlowGo.transform.position = castlePos;
                _castleGlowGo.transform.localScale = Vector3.one * _castleScale;
                float gt = Mathf.Clamp01((_elapsed - 3.25f) / 1.20f);
                float ge = gt * gt * (3f - 2f * gt);
                float shimmer = 0.90f + 0.10f * Mathf.Sin(_elapsed * 6.8f) * Mathf.Cos(_elapsed * 2.9f);
                _castleGlowSr.color = _castleArt
                    ? new Color(1f, 1f, 1f, ge * (0.80f + 0.20f * shimmer) * master)
                    : new Color(1f, 0.96f, 0.80f, 0.92f * ge * shimmer * master);
            }

            // 2c. 8 stone dust puffs billowing left/right along fissure during emergence (t = 1.45s -> 3.55s)
            for (int i = 0; i < _dustPuffs.Count; i++)
            {
                DustPuffActor d = _dustPuffs[i];
                float age = _elapsed - d.StartTime;
                if (age <= 0f || _elapsed > 3.60f)
                {
                    d.Sr.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }
                float u = Mathf.Clamp01(age / Mathf.Max(0.1f, d.Life));
                float ease = 1f - Mathf.Pow(1f - u, 2.2f);
                Vector2 pos = d.OriginPos + d.DriftVel * ease
                    + new Vector2(Mathf.Sin(_elapsed * 3.2f + d.Phase) * 0.08f, Mathf.Sin(u * Mathf.PI) * 0.28f);
                float sc = d.BaseScale * Mathf.Lerp(0.45f, 1.48f, ease);
                float alpha = Mathf.Clamp01(u * 4.5f) * Mathf.Clamp01((1f - u) * 2.2f) * Mathf.Clamp01((3.60f - _elapsed) / 0.25f);
                d.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
                d.Go.transform.localScale = Vector3.one * sc;
                d.Sr.color = new Color(0.95f, 0.92f, 0.98f, 0.82f * alpha * master);
            }

            // 3. Coronation golden-crimson halo behind levitating vampire (t >= 4.2s) + crown-settle golden flare at 6.08s
            if (_kingHaloGo != null && _kingHaloSr != null)
            {
                float ht = Mathf.Clamp01((_elapsed - 4.2f) / 1.1f);
                float pulse = 0.90f + 0.14f * Mathf.Sin(_elapsed * 5.2f);
                float crownFlare = _elapsed >= 6.08f ? Mathf.Exp(-(_elapsed - 6.08f) * 3.6f) : 0f;
                _kingHaloGo.transform.position = new Vector3(playerPos.x, playerPos.y + playerLiftY + 1.05f, 0f);
                _kingHaloGo.transform.localScale = Vector3.one * (3.6f * ht * pulse * (1f + 0.58f * crownFlare));
                Color baseHalo = new Color(1f, 0.78f, 0.35f, 1f);
                Color flareGold = new Color(0.992f, 0.878f, 0.278f, 1f); // #fde047
                Color col = Color.Lerp(baseHalo, flareGold, crownFlare);
                float haloA = Mathf.Clamp01((0.76f + 0.24f * crownFlare) * ht) * master;
                _kingHaloSr.color = new Color(col.r, col.g, col.b, haloA);
            }

            // 3b. Ascending bat spiral flourish when the Royal Cape unfurls (t = 4.85s -> 6.05s)
            for (int i = 0; i < _spiralBats.Count; i++)
            {
                SpiralBatActor b = _spiralBats[i];
                float age = _elapsed - (4.85f + b.Delay);
                float dur = Mathf.Max(0.45f, 1.15f - b.Delay);
                if (age <= 0f || age >= dur)
                {
                    b.Sr.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }
                float u = Mathf.Clamp01(age / dur);
                float easeOut = 1f - Mathf.Pow(1f - u, 2.4f);
                float ang = b.AngleOffset + u * Mathf.PI * 2.5f;
                float rad = Mathf.Lerp(0.32f, b.MaxRadius, easeOut);
                float lift = Mathf.Lerp(0.55f, b.PeakLift, u) + 0.18f * Mathf.Sin(u * Mathf.PI * 3f + i);
                Vector3 pos = new Vector3(
                    playerPos.x + Mathf.Cos(ang) * rad,
                    playerPos.y + playerLiftY + lift + Mathf.Sin(ang) * (rad * 0.38f),
                    0f);
                b.Go.transform.position = pos;
                b.Go.transform.localScale = Vector3.one * (b.Scale * Mathf.Lerp(0.75f, 1.08f, easeOut));
                b.Sr.sprite = CompanionSpriteService.GetRoyalBatSprite(Mathf.FloorToInt(_elapsed * 18f + i) % 4);
                b.Sr.flipX = Mathf.Sin(ang) > 0f;
                float alpha = Mathf.Clamp01(u * 5.5f) * Mathf.Clamp01((1f - u) * 3.2f);
                b.Sr.color = new Color(1f, 0.96f, 0.98f, alpha * master);
            }

            // 4. Descending Royal Crown: smooth decel (5.05s..5.78s), regal hover pause (5.78s..5.95s), snappy settle (5.95s..6.08s)
            if (_crownGo != null && _crownSr != null)
            {
                if (_elapsed >= 5.05f && _elapsed < 6.08f)
                {
                    float yStart = playerPos.y + playerLiftY + 4.55f;
                    float yHover = playerPos.y + playerLiftY + 2.18f;
                    float yEnd = playerPos.y + playerLiftY + 1.76f;
                    if (_crownArt)
                    {
                        yEnd = playerPos.y + playerLiftY - VampireCoronationArt.BodyLift + VampireCoronationArt.CrownSeat * 1.08f;
                        yHover = yEnd + 0.42f;
                        yStart = yEnd + 2.8f;
                    }
                    float y;
                    float sc;
                    float alpha;

                    if (_elapsed < 5.78f)
                    {
                        float u = Mathf.Clamp01((_elapsed - 5.05f) / 0.73f);
                        float ease = 1f - Mathf.Pow(1f - u, 3f);
                        y = Mathf.Lerp(yStart, yHover, ease);
                        sc = Mathf.Lerp(1.46f, 1.12f, ease);
                        alpha = Mathf.Clamp01(u * 3.5f);
                    }
                    else if (_elapsed < 5.95f)
                    {
                        // Brief regal hover pause right above the head
                        float hoverT = (_elapsed - 5.78f) / 0.17f;
                        y = yHover + Mathf.Sin(hoverT * Mathf.PI) * 0.05f;
                        sc = 1.12f + 0.04f * Mathf.Sin(hoverT * Mathf.PI);
                        alpha = 1f;
                    }
                    else
                    {
                        // Snappy settle onto the King's head at t = 6.08s
                        float s = Mathf.Clamp01((_elapsed - 5.95f) / 0.13f);
                        float easeSettle = s * s * (3f - 2f * s);
                        y = Mathf.Lerp(yHover, yEnd, easeSettle);
                        sc = Mathf.Lerp(1.12f, _crownArt ? 1.08f : 1.04f, easeSettle);
                        alpha = 1f;
                    }

                    _crownGo.transform.position = new Vector3(playerPos.x, y, 0f);
                    _crownGo.transform.localScale = Vector3.one * sc;
                    _crownSr.color = new Color(1f, 0.98f, 0.90f, alpha * master);
                }
                else
                {
                    // Once seated at t >= 6.08s, crown is rendered directly on the King sprite
                    _crownSr.color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        private void TickCloisterRedFountains(float dt, float master, Vector2 playerPos)
        {
            for (int i = 0; i < _redFountains.Count; i++)
            {
                RedFountainActor f = _redFountains[i];
                float age = _elapsed - f.Delay;
                if (age <= 0f) continue;

                float u = Mathf.Clamp01(age / 0.65f);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                int frame = Mathf.FloorToInt(_elapsed * 12f + f.FrameOffset) % 4;
                f.Sr.sprite = VictoryPropsSpriteService.GetRedFountainJetSprite(frame);
                f.Go.transform.localScale = new Vector3(1.12f * ease, Mathf.Lerp(0.05f, 1.18f, ease), 1f);
                f.Sr.color = new Color(1f, 0.95f, 0.96f, ease * master);

                f.PoolGo.transform.localScale = new Vector3(1.35f * ease, 1.05f * ease, 1f);
                f.PoolSr.color = new Color(1f, 0.25f, 0.35f, 0.72f * ease * master);
            }

            // Nightmare black cat bounding happily to the player's side (t >= 2.2s)
            if (_nightmareRevealGo != null && _nightmareRevealSr != null && _elapsed >= 2.2f)
            {
                float u = Mathf.Clamp01((_elapsed - 2.2f) / 1.55f);
                float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                Vector2 target = playerPos + new Vector2(-1.35f, -0.25f);
                Vector2 cur = Vector2.Lerp(_nightmareStartPos, target, ease);
                bool arrived = u >= 0.98f;
                int catFrame = arrived
                    ? (Mathf.FloorToInt(_elapsed * 2.4f) % 2)
                    : (Mathf.FloorToInt(_elapsed * 12f) % 4);
                float hop = arrived
                    ? Mathf.Abs(Mathf.Sin(_elapsed * 5.2f)) * 0.14f
                    : Mathf.Abs(Mathf.Sin(_elapsed * 13f)) * 0.24f;
                _nightmareRevealSr.sprite = CompanionSpriteService.GetNightmareCatSprite(catFrame, arrived);
                _nightmareRevealSr.flipX = false;
                _nightmareRevealGo.transform.position = new Vector3(cur.x, cur.y + hop, 0f);
                _nightmareRevealSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 4f) * master);
            }
        }

        private void TickAlleysBlackRoses(float dt, float master, Vector2 playerPos)
        {
            // 1. Flying shattered wood splinters
            for (int i = 0; i < _splinters.Count; i++)
            {
                SplinterActor sp = _splinters[i];
                sp.Age += dt;
                if (sp.Age < 0f || sp.Age > sp.Life)
                {
                    sp.Sr.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }
                sp.Vel.y -= 11.5f * dt;
                sp.Pos += sp.Vel * dt;
                sp.Go.transform.position = new Vector3(sp.Pos.x, sp.Pos.y, 0f);
                sp.Go.transform.Rotate(0f, 0f, sp.RotSpeed * dt);
                float a = Mathf.Clamp01(1f - sp.Age / sp.Life) * master;
                sp.Sr.color = new Color(1f, 0.92f, 0.85f, a);
            }

            // 2. Black gothic roses blooming from the shattered wood cracks
            for (int i = 0; i < _roses.Count; i++)
            {
                RoseBloomActor r = _roses[i];
                float age = _elapsed - r.Delay;
                if (age <= 0f) continue;

                float u = Mathf.Clamp01(age / 0.85f);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                int stage = u < 0.35f ? 0 : (u < 0.72f ? 1 : 2);
                r.Sr.sprite = VictoryPropsSpriteService.GetBlackRoseBloomSprite(stage);
                float sway = Mathf.Sin(_elapsed * 3.0f + i) * 0.04f;
                r.Go.transform.localScale = new Vector3(r.TargetScale * ease, r.TargetScale * ease * (1f + sway), 1f);
                r.Sr.color = new Color(1f, 1f, 1f, ease * master);
            }

            // 3. 3 royal bats swooping down into orbit around the player (t >= 2.4s)
            if (_elapsed >= 2.4f)
            {
                float u = Mathf.Clamp01((_elapsed - 2.4f) / 1.35f);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                for (int i = 0; i < _batRevealGos.Count; i++)
                {
                    float phase = i * (Mathf.PI * 2f / 3f);
                    float ang = _elapsed * 2.5f + phase;
                    float rx = Mathf.Lerp(6.2f, 1.55f, ease);
                    float ry = Mathf.Lerp(3.2f, 0.78f, ease);
                    float lift = Mathf.Lerp(5.8f, 1.15f, ease) + 0.22f * Mathf.Sin(_elapsed * 4.2f + phase);
                    _batRevealGos[i].transform.position = new Vector3(
                        playerPos.x + Mathf.Cos(ang) * rx,
                        playerPos.y + lift + Mathf.Sin(ang) * ry,
                        0f);
                    _batRevealSrs[i].sprite = CompanionSpriteService.GetRoyalBatSprite(Mathf.FloorToInt(_elapsed * 15f + i) % 4);
                    _batRevealSrs[i].flipX = Mathf.Sin(ang) > 0f;
                    _batRevealSrs[i].color = new Color(1f, 1f, 1f, ease * master);
                }
            }
        }

        private void TickBallroomSolar(float dt, float master, Vector2 playerPos, float playerLiftY)
        {
            // 1. Golden solar beams converge into the levitating vampire (t = 0.2s -> 4.3s), then fade into warm daylight
            float absorbFade = _elapsed < 4.15f
                ? Mathf.Clamp01((_elapsed - 0.15f) / 0.75f)
                : Mathf.Clamp01(1f - (_elapsed - 4.15f) / 1.15f);

            for (int i = 0; i < _solarBeams.Count; i++)
            {
                ConvergeRayActor b = _solarBeams[i];
                float tighten = Mathf.Clamp01((_elapsed - 0.8f) / 3.1f);
                float ang = Mathf.Lerp(b.BaseAngleDeg, b.BaseAngleDeg * 0.28f, tighten)
                    + Mathf.Sin(_elapsed * 3.4f + b.Phase) * 3.2f;
                float pulse = 0.85f + 0.20f * Mathf.Sin(_elapsed * 11f + b.Phase);
                b.Go.transform.position = new Vector3(playerPos.x, playerPos.y + playerLiftY + 0.95f, 0f);
                b.Go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                b.Go.transform.localScale = new Vector3(Mathf.Lerp(0.85f, 1.35f, tighten) * pulse, 1.6f, 1f);
                b.Sr.color = new Color(1f, 0.94f, 0.62f, absorbFade * 0.85f * master);
            }

            // 2. Radiant golden solar-mastery halo growing around the vampire
            if (_kingHaloGo != null && _kingHaloSr != null)
            {
                float ht = Mathf.Clamp01((_elapsed - 1.2f) / 2.8f);
                float burst = _elapsed >= 4.1f ? (1f + 0.35f * Mathf.Exp(-(_elapsed - 4.1f) * 3.2f)) : 1f;
                float pulse = 0.92f + 0.10f * Mathf.Sin(_elapsed * 4.8f);
                _kingHaloGo.transform.position = new Vector3(playerPos.x, playerPos.y + playerLiftY + 1.05f, 0f);
                _kingHaloGo.transform.localScale = Vector3.one * (4.4f * ht * burst * pulse);
                _kingHaloSr.color = new Color(1f, 0.90f, 0.45f, 0.86f * ht * master);
            }
        }

        private void TickHappyVampires(float dt, float master)
        {
            for (int i = 0; i < _happyVamps.Count; i++)
            {
                HappyVampireActor v = _happyVamps[i];
                if (_elapsed < v.SpawnDelay) continue;

                float age = _elapsed - v.SpawnDelay;
                float appear = Mathf.Clamp01(age / 0.35f);
                Vector2 toTarget = v.TargetPos - v.CurrentPos;
                float dist = toTarget.magnitude;

                if (dist > 0.22f)
                {
                    float spd = 5.4f;
                    v.CurrentPos += (toTarget / dist) * Mathf.Min(dist, spd * dt);
                    v.WalkPhase += dt * 11f;
                    v.Sr.flipX = toTarget.x < -0.05f;
                    v.Arrived = false;
                }
                else
                {
                    v.Arrived = true;
                    v.JumpPhase += dt * 7.2f;
                    v.Sr.flipX = (_centerPos.x < v.CurrentPos.x);
                }

                float bounce = v.Arrived
                    ? Mathf.Abs(Mathf.Sin(v.JumpPhase)) * 0.46f
                    : Mathf.Abs(Mathf.Sin(v.WalkPhase * 0.5f)) * 0.18f;
                int frame = v.Arrived
                    ? ((Mathf.FloorToInt(v.JumpPhase * 1.6f) & 1) == 0 ? 1 : 3)
                    : (Mathf.FloorToInt(v.WalkPhase) % 4);

                Sprite guest = VampireCoronationArt.GetGuest(v.Variant, v.Arrived, v.Arrived ? v.JumpPhase : v.WalkPhase * 1.3f);
                v.Sr.sprite = guest != null ? guest : VictoryPropsSpriteService.GetHappyVampireSprite(v.Variant, frame);
                v.Go.transform.position = new Vector3(v.CurrentPos.x, v.CurrentPos.y + bounce, 0f);
                v.Sr.sortingOrder = Mathf.RoundToInt(-v.CurrentPos.y * 100f) + 8;
                v.Sr.color = new Color(1f, 0.96f, 0.98f, appear * master);
            }
        }

        public void Cleanup()
        {
            _active = false;
            _elapsed = 0f;
            _dustPuffs.Clear();
            _spiralBats.Clear();
            _happyVamps.Clear();
            _roses.Clear();
            _splinters.Clear();
            _redFountains.Clear();
            _solarBeams.Clear();
            _batRevealGos.Clear();
            _batRevealSrs.Clear();

            _castleGo = null;
            _castleSr = null;
            _castleGlowGo = null;
            _castleGlowSr = null;
            _fissureGo = null;
            _fissureSr = null;
            _crownGo = null;
            _crownSr = null;
            _kingHaloGo = null;
            _kingHaloSr = null;
            _nightmareRevealGo = null;
            _nightmareRevealSr = null;

            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
                _root = null;
            }
        }
    }
}
