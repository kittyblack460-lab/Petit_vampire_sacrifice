using System;
using System.Collections.Generic;

namespace CrimsonCampus
{
    [Serializable]
    public class EnemyTelemetrySnapshot
    {
        public string kind;
        public float distance;
        public float angleDeg;         // 0 = directly in front of player facing, +/-180 = directly behind
        public bool isBehindPlayer;    // |angleDeg| > 90
        public string aiState;         // chasing, telegraphing, lunging, stunned
        public bool isRaidUnit;
        public float lifeLeftSec;
        public float posX;
        public float posY;
    }

    [Serializable]
    public class MovementSample
    {
        public float tSec;
        public float x;
        public float y;
        public float speed;
        public bool moving;
        public int followers;
        public int activeEnemies;
        public float nearestEnemyDist; // -1 if none
        public double bloodInPocket;
        public bool inMenu;
        public string zone;
    }

    [Serializable]
    public class MenuSessionRecord
    {
        public string menuType;        // "grimoire", "pause", "mystery", "confirm"
        public float openedAtSec;
        public float closedAtSec;
        public float realDurationSec;  // wall-clock seconds spent in menu
        public int enemiesAtOpen;
        public float nearestEnemyAtOpen;
        public double bloodAtOpen;
        public int followersAtOpen;
        public string itemsBought;     // comma-separated itemIds bought in this session
    }

    [Serializable]
    public class PurchaseRecord
    {
        public float tSec;
        public string itemId;
        public string category;        // "power", "look", "repeatable", "meta_relic"
        public double cost;
        public string currency;        // "blood", "roses"
        public int newLevel;
        public double bloodAfter;
        public bool inMenu;
    }

    [Serializable]
    public class SacrificeRecord
    {
        public float tSec;
        public int followersSacrificed;
        public double bloodGained;
        public double bloodBefore;
        public bool atAltar;
        public bool wasHunted;
        public int activeEnemies;
        public float nearestEnemyDist;
        public float hunterHeat;
        public float timeSincePrevSacrificeSec;
    }

    [Serializable]
    public class RunTimelineSample
    {
        public float tSec;
        public double bloodInPocket;
        public double runBloodTotal;
        public int followers;
        public int threatTier;
        public int nightPhase;
        public int activeEnemies;
        public int enemiesWithin10u;
        public float nearestEnemyDist; // -1 if none
        public float hunterHeat;
        public int shieldsLeft;
        public bool raidActive;
        public bool bloodMoonActive;
        public string zone;
        public float distToAltar;
        public float playerSpeed;
        public float wolfSpeed;
        public float wolfToPlayerSpeedRatio;
        public int maxTotalEnemiesCap;
    }

    [Serializable]
    public class RunEventRecord
    {
        public float tSec;
        public string type;
        public string detail;
        public double bloodInPocket;
        public int followers;
        public int activeEnemies;
        public float nearestEnemyDist;
    }

    [Serializable]
    public class RunHistoryEntry
    {
        // Schema & metadata
        public int schemaVersion = 2;
        public string runId;
        public string startedAtUtc;
        public string endedAtUtc;
        public string outcome;             // "death", "ascension"
        public int runNumberInLog;
        public int totalRunsSaveCounter;

        // Core timing (target: ~1200s / 20 min)
        public float survivalTimeSec;
        public string survivalTimeFormatted;
        public int nightPhase;
        public string nightPhaseLabel;
        public float timeInMenuSlowMoSec;

        // Death cause & context
        public string killerKind;
        public string deathSource;         // "melee", "silver_bolt", "holy_water", "boss", "none"
        public string bossName;
        public string zoneAtEnd;
        public float playerPosX;
        public float playerPosY;
        public float distToAltarAtEnd;
        public bool inAltarSanctuaryAtEnd;
        public bool inHolyWaterAtEnd;
        public bool inSolarBeamAtEnd;
        public bool inTreeAtEnd;
        public bool channelingAltarAtEnd;
        public bool raidActiveAtEnd;
        public bool bloodMoonActiveAtEnd;

        // Economy & threat state at end
        public double bloodInPocket;
        public double runBloodTotal;
        public double werewolfBloodThreshold;
        public float bloodToThresholdRatio;
        public int followersAtEnd;
        public int hunterThreshold;
        public float hunterHeatAtEnd;
        public int threatTierAtEnd;
        public int bloodThreatTierAtEnd;
        public int nightThreatTierAtEnd;
        public int upgradeEnemyStageAtEnd;
        public int activeBloodPactsMask;
        public string activeBloodPactsNames;

        // Player capabilities & survivability at end
        public float playerSpeedAtEnd;
        public float playerSpeed;
        public float wolfSpeed;
        public float wolfToPlayerSpeedRatio;
        public int maxTotalEnemiesCap;
        public bool dashUnlocked;
        public float dashCooldownLeftSec;
        public bool dashActiveAtEnd;
        public bool charmPulseUnlocked;
        public int startingShields;
        public int shieldsLeftAtEnd;
        public int lunarSealsBroken;
        public int semesters;
        public int totalMetaLevels;
        public int metaShieldLevel;
        public int metaVeilLevel;
        public int metaReflexLevel;
        public int metaSpeedLevel;

        // Run upgrades & repeatables
        public List<string> upgradesOwned = new List<string>();
        public int repGlamour;
        public int repBoots;
        public int repParty;
        public int repLure;
        public int repRitual;
        public int repWard;
        public int repTithe;

        // Movement behavior summary
        public float totalDistanceMoved;
        public float timeMovingSec;
        public float timeStandingStillSec;
        public float pctTimeMoving;
        public float avgMoveSpeedWhileMoving;
        public int directionChangesCount;
        public float timeKitingAwaySec;
        public float timeMovingTowardEnemySec;
        public float timeUsingGamepadSec;
        public float timeUsingMouseClickMoveSec;
        public float timeUsingKeyboardMoveSec;
        public float timeInCourCentraleSec;
        public float timeInBibliothequeSec;
        public float timeInCafeLunaireSec;
        public float timeInSororiteSec;
        public float timeInObservatoireSec;
        public float timeInAltarSanctuarySec;

        // Menu usage summary
        public int totalMenuOpens;
        public int grimoireOpens;
        public int pauseOpens;
        public int mysteryOpens;
        public float totalRealTimeInMenuSec;
        public float totalRealTimeInGrimoireSec;
        public float totalRealTimeInPauseSec;
        public float avgGrimoireSessionRealSec;

        // Follower & sacrifice behavior summary
        public float avgFollowersOverRun;
        public float timeWithZeroFollowersSec;
        public float timeAboveHunterThresholdSec;
        public float avgFollowersPerSacrifice;
        public float avgIntervalBetweenSacrificesSec;
        public float firstSacrificeTimeSec = -1f;
        public float altarSacrificePct;

        // Enemy pressure at exact moment of death / end
        public int activeEnemiesAtEnd;
        public int enemiesBehindPlayerAtEnd;
        public int enemiesWithin5uAtEnd;
        public int enemiesWithin10uAtEnd;
        public int enemiesWithin15uAtEnd;
        public float nearestEnemyDistAtEnd;    // -1 if none
        public float avgEnemyDistAtEnd;        // -1 if none
        public int activeProjectilesAtEnd;
        public int activeHolyWaterZonesAtEnd;
        public int huntersAtEnd;
        public int hunterElitesAtEnd;
        public int werewolvesAtEnd;
        public int werewolfAlphasAtEnd;
        public int packHoundsAtEnd;
        public int exorcistsAtEnd;
        public List<EnemyTelemetrySnapshot> enemiesAtEnd = new List<EnemyTelemetrySnapshot>();

        // Run-wide peaks & counters
        public int peakFollowers;
        public double peakBloodInPocket;
        public int peakActiveEnemies;
        public int peakThreatTier;
        public int totalDashes;
        public int totalPerfectDodges;
        public int totalShieldBreaks;
        public int totalSacrifices;
        public int totalGirlsSacrificed;
        public int totalHuntedSacrifices;
        public int totalRaidsStarted;
        public int totalRaidsSurvived;
        public int totalBloodMoons;
        public int totalUpgradesBought;
        public int totalFollowersDispersedByHounds;
        public float timeInHolyWaterSec;
        public float timeInSolarBeamSec;
        public float timeInTreeSec;
        public int totalTreeClimbs;

        // Milestone timestamps (-1 if never happened)
        public float firstEnemySpawnTimeSec = -1f;
        public float firstShieldBreakTimeSec = -1f;
        public float dashUnlockTimeSec = -1f;
        public float charmPulseUnlockTimeSec = -1f;

        // Detailed trajectories & logs
        public List<MovementSample> movementSamples = new List<MovementSample>();
        public List<MenuSessionRecord> menuSessions = new List<MenuSessionRecord>();
        public List<PurchaseRecord> purchases = new List<PurchaseRecord>();
        public List<SacrificeRecord> sacrifices = new List<SacrificeRecord>();
        public List<RunTimelineSample> timeline = new List<RunTimelineSample>();
        public List<RunEventRecord> events = new List<RunEventRecord>();
    }
}
