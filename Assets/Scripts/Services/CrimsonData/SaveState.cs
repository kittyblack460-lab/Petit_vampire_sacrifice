using System;
using System.Collections.Generic;
using UnityEngine;
namespace CrimsonCampus
{
    [Serializable]
    public class SaveState
    {
        // --- Etat de la Run (reinitialise a chaque Mort ou Ascension) ---
        public double blood;
        public double runBlood;
        public int[] girlCounts = new int[10];
        public int[] sacrificedCounts = new int[10];
        public List<string> upgrades = new List<string>();

        public int repGlamour;
        public int repBoots;
        public int repParty;
        public int repLure;
        public int repRitual;
        public int repWard;
        public int repTithe;

        public float moonCharge;
        public float moonTimeLeft;

        public int runMaxThreatTier;
        public int runMaxRank = 1;
        public int runHuntedSacrifices;
        public int runPerfectDodges;
        public float runSurvivalTimeSec;
        public bool runInProgressAlive;
        public int bloodShieldsLeft;
        public int activeBloodPacts;
        public int pendingBloodPacts;

        // --- Etat Permanent (Meta-progression conservee entre les runs) ---
        public int roses;
        public int lifetimeRoses;
        public int semesters;
        public int totalRuns;
        public double bestRunBlood;
        public int bestThreatTier;
        public int bestRank = 1;
        public float bestSurvivalTimeSec;
        public double lifetimeBlood;
        public int lifetimeGirls;
        public int lifetimeSacrificed;
        public List<MetaUpgradeLevel> metaUpgrades = new List<MetaUpgradeLevel>();
        public bool soundOn = true;

        // --- V4 : Tutoriel Manette & Temps de Jeu ---
        public bool tutorialCompleted;
        public int tutorialStep;
        public bool tutorialStarterGiftsGranted;
        public float totalPlayTimeSec;

        // --- V4 : La Lune Eternelle (objectif incremental 3h -> Nuit Eternelle) ---
        public double eternalMoonBlood;
        public int lunarSealsBroken; // 0..5
        public bool eternalNightAchieved;
        public bool victoryModalDismissed;

        // --- V4 : Missions de Campagne (30) & Contrats de Run ---
        public int currentStoryMissionIndex; // 0..30
        public int completedStoryMissions;
        public int completedRunContracts;
        public int activeContractType; // 0=Sacrifice, 1=Charm, 2=PerfectDodge, 3=BloodMoon
        public int activeContractProgress;
        public int activeContractTarget;
        public int lifetimePerfectDodges;
        public int lifetimeBossesDefeated;
        public int lifetimeBloodMoons;
        public int lifetimeAltarSacrifices;
        public int lifetimeHuntedSacrifices;
        public int bestAltarPackSize;
        public double bestSingleSacrifice;

        // --- V4 : Personnages Mysteres ---
        public int mysteryEncounters;
        public int mysteryAllureBonus; // jusqu'a +6 via l'Archiviste
        public List<string> discoveredMysteries = new List<string>();

        // --- V4 : Cinematique d'Histoire (parchemin a l'encre) ---
        public bool introStorySeen;

        public void EnsureValid()
        {
            int girlTypeCount = GameCatalog.GirlTypes != null ? GameCatalog.GirlTypes.Length : 10;
            if (girlCounts == null) girlCounts = new int[girlTypeCount];
            else if (girlCounts.Length != girlTypeCount) Array.Resize(ref girlCounts, girlTypeCount);
            if (sacrificedCounts == null) sacrificedCounts = new int[girlTypeCount];
            else if (sacrificedCounts.Length != girlTypeCount) Array.Resize(ref sacrificedCounts, girlTypeCount);
            if (upgrades == null) upgrades = new List<string>();
            if (repLure < 0) repLure = 0;
            if (metaUpgrades == null) metaUpgrades = new List<MetaUpgradeLevel>();
            if (discoveredMysteries == null) discoveredMysteries = new List<string>();
            if (roses < 0) roses = 0;
            if (lifetimeRoses < roses) lifetimeRoses = roses;
            if (bestRunBlood < runBlood) bestRunBlood = runBlood;
            if (bestThreatTier < runMaxThreatTier) bestThreatTier = runMaxThreatTier;
            if (runMaxRank < 1) runMaxRank = 1;
            if (bestRank < runMaxRank) bestRank = runMaxRank;
            if (eternalMoonBlood < 0.0 || double.IsNaN(eternalMoonBlood)) eternalMoonBlood = 0.0;
            if (lunarSealsBroken < 0) lunarSealsBroken = 0;
            if (lunarSealsBroken > 5) lunarSealsBroken = 5;
            if (lunarSealsBroken >= 5) eternalNightAchieved = true;
            if (currentStoryMissionIndex < 0) currentStoryMissionIndex = 0;
            if (currentStoryMissionIndex > 30) currentStoryMissionIndex = 30;
            if (completedStoryMissions < currentStoryMissionIndex) completedStoryMissions = currentStoryMissionIndex;
            if (completedStoryMissions > 30) completedStoryMissions = 30;
            if (mysteryAllureBonus < 0) mysteryAllureBonus = 0;
            if (mysteryAllureBonus > 6) mysteryAllureBonus = 6;
            if (activeContractTarget <= 0 || activeContractType < 0 || activeContractType > 3)
            {
                activeContractType = 0;
                activeContractProgress = 0;
                activeContractTarget = 8;
            }
            if (tutorialStep < 0) tutorialStep = 0;
            if (tutorialCompleted || (semesters > 0 && tutorialStep < 8))
                tutorialStarterGiftsGranted = true;
            if (totalPlayTimeSec < 0f || float.IsNaN(totalPlayTimeSec) || float.IsInfinity(totalPlayTimeSec)) totalPlayTimeSec = 0f;
            if (runSurvivalTimeSec < 0f || float.IsNaN(runSurvivalTimeSec) || float.IsInfinity(runSurvivalTimeSec)) runSurvivalTimeSec = 0f;
            if (bestSurvivalTimeSec < 0f || float.IsNaN(bestSurvivalTimeSec) || float.IsInfinity(bestSurvivalTimeSec)) bestSurvivalTimeSec = 0f;
            if (bestSurvivalTimeSec < runSurvivalTimeSec) bestSurvivalTimeSec = runSurvivalTimeSec;
            const int validPactMask = (int)(BloodPactFlags.NoShield | BloodPactFlags.FastDawn | BloodPactFlags.PermanentHunt);
            activeBloodPacts &= validPactMask;
            pendingBloodPacts &= validPactMask;
        }
    }
}
