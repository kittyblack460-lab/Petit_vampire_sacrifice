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
        public int runSacrificeCount;
        public int runHuntedSacrifices;
        public int runPerfectDodges;
        public float runSurvivalTimeSec;
        public bool runInProgressAlive;
        public bool hasSavedPlayerPos;
        public float savedPlayerPosX;
        public float savedPlayerPosY;
        public int savedPlayerDir;
        public float savedHunterHeat;
        public long savedAtUnixSec;
        public int saveRevision;
        public int bloodShieldsLeft;
        public int activeBloodPacts;
        public int pendingBloodPacts;
        public string equippedSuperPowerId = "";
        public int runAltarMemoryMinor;
        public int runAltarMemoryMajor;
        public int runAltarMemoryEclipse;

        // --- Etat Permanent (Meta-progression conservee entre les runs) ---
        public int roses;
        public int lifetimeRoses;
        public int semesters;
        public int totalRuns;
        public double bestRunBlood;
        public int bestThreatTier;
        public int bestRank = 1;
        public float bestSurvivalTimeSec;
        public float bestVictoryRunTimeSec;
        public double lifetimeBlood;
        public int lifetimeGirls;
        public int lifetimeSacrificed;
        public List<MetaUpgradeLevel> metaUpgrades = new List<MetaUpgradeLevel>();
        public bool soundOn = true;

        // --- V4 : Tutoriel Manette & Temps de Jeu ---
        public bool tutorialCompleted;
        public int tutorialStep;
        public bool tutorialStarterGiftsGranted;
        public int tutorialContextTipsSeen;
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
        public bool victoryStorySeen;

        // --- Selecteur de variante de carte (test en jeu) ---
        public string selectedMapId = "classic";

        // --- Post-Game / New Game+ (debloque une fois le jeu termine) ---
        public bool gameCompletedOnce;
        public bool ngPlusActive;

        // --- Recompenses Royales & Conquetes Post-Game (permanentes) ---
        public bool vampireKingUnlocked;       // Mapa 1 (Morgana) -> Couronne + Cape Royale
        public bool mapCloisterCompleted;      // Extra 1 (Cloitre) -> Nightmare (+5% Sang)
        public bool nightmareUnlocked;
        public bool mapAlleysCompleted;        // Extra 2 (Ruelles) -> Sequoit 3 Chauves-Souris (+3% Vitesse)
        public bool batEntourageUnlocked;
        public bool mapBallroomCompleted;      // Extra 3 (Bal des Ruines) -> Traje Dorado Gotico + Marche au Soleil
        public bool goldenGothicSuitUnlocked;
        public bool daylightWalkUnlocked;

        // --- Flag de test Ours & Varehim : escalade +10% de duree par survie (conserve en Ascension, reinitialise a la mort) ---
        public int varehimSurvivedCount;

        // --- Antagoniste Morgana : apparition d'ouverture (1 fois), 2 visites post-Ascension (50%, 80%) & duel final ---
        public bool morganaIntroVisitSeen;
        public int morganaTauntStage;
        public int morganaPendingTauntStage;
        public bool morganaFinalDuelPending;

        // --- Armoire du Chateau (personnalisation permanente : tenue, accessoires multi-slots, coiffure, yeux, aura, presets) ---
        public string wardrobeOutfitId = "";
        public string wardrobeAccessoryId = "";
        public string wardrobeHeadAccessoryId = "";
        public string wardrobeFaceAccessoryId = "";
        public string wardrobeNeckAccessoryId = "";
        public string wardrobeHairStyleId = "classic";
        public string wardrobeHairColorId = "midnight";
        public string wardrobeEyeColorId = "default";
        public string wardrobeAuraColorId = "default";
        public string wardrobeDashStyleId = "gothic"; // apparence du Dash : gothic ou neon
        public string wardrobeRebirthId = "headback"; // reveil apres une Ascension : headback, cocoon, statue ou coffin
        public bool wardrobeShowCrown = true;
        public int wardrobeSeenUnlockCount = -1;
        public List<string> wardrobeSeenItemIds = new List<string>();
        public bool wardrobeSeenInitialized;
        public WardrobePresetSlot[] wardrobePresets = new WardrobePresetSlot[3];

        public void EnsureValid()
        {
            int girlTypeCount = GameCatalog.GirlTypes != null ? GameCatalog.GirlTypes.Length : 10;
            if (girlCounts == null) girlCounts = new int[girlTypeCount];
            else if (girlCounts.Length != girlTypeCount) Array.Resize(ref girlCounts, girlTypeCount);
            if (sacrificedCounts == null) sacrificedCounts = new int[girlTypeCount];
            else if (sacrificedCounts.Length != girlTypeCount) Array.Resize(ref sacrificedCounts, girlTypeCount);
            if (upgrades == null) upgrades = new List<string>();

            // Migration retro-compatible : super_bloodform -> super_freeze
            bool hadBloodForm = false;
            for (int i = upgrades.Count - 1; i >= 0; i--)
            {
                if (upgrades[i] == "super_bloodform")
                {
                    upgrades.RemoveAt(i);
                    hadBloodForm = true;
                }
            }
            if (hadBloodForm && !upgrades.Contains("super_freeze"))
                upgrades.Add("super_freeze");

            if (equippedSuperPowerId == "super_bloodform")
                equippedSuperPowerId = "super_freeze";
            if (equippedSuperPowerId == null)
                equippedSuperPowerId = "";
            if (!string.IsNullOrEmpty(equippedSuperPowerId) && !upgrades.Contains(equippedSuperPowerId))
                equippedSuperPowerId = "";
            if (string.IsNullOrEmpty(equippedSuperPowerId) && GameCatalog.SuperPowers != null)
            {
                for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
                {
                    string spId = GameCatalog.SuperPowers[i].Id;
                    if (upgrades.Contains(spId))
                    {
                        equippedSuperPowerId = spId;
                        break;
                    }
                }
            }
            if (repLure < 0) repLure = 0;
            if (metaUpgrades == null) metaUpgrades = new List<MetaUpgradeLevel>();
            if (discoveredMysteries == null) discoveredMysteries = new List<string>();
            if (roses < 0) roses = 0;
            if (lifetimeRoses < roses) lifetimeRoses = roses;
            if (bestRunBlood < runBlood) bestRunBlood = runBlood;
            if (bestThreatTier < runMaxThreatTier) bestThreatTier = runMaxThreatTier;
            if (runMaxRank < 1) runMaxRank = 1;
            if (bestRank < runMaxRank) bestRank = runMaxRank;
            if (runSacrificeCount < 0) runSacrificeCount = 0;
            if (runSacrificeCount < runHuntedSacrifices) runSacrificeCount = runHuntedSacrifices;
            if (eternalMoonBlood < 0.0 || double.IsNaN(eternalMoonBlood)) eternalMoonBlood = 0.0;
            if (lunarSealsBroken < 0) lunarSealsBroken = 0;
            if (lunarSealsBroken > 5) lunarSealsBroken = 5;
            if (lunarSealsBroken >= 5) eternalNightAchieved = true;
            if (eternalNightAchieved) gameCompletedOnce = true;
            if (gameCompletedOnce || eternalNightAchieved) vampireKingUnlocked = true;
            if (mapCloisterCompleted) nightmareUnlocked = true;
            if (mapAlleysCompleted) batEntourageUnlocked = true;
            if (mapBallroomCompleted)
            {
                goldenGothicSuitUnlocked = true;
                daylightWalkUnlocked = true;
            }
            if (!gameCompletedOnce) ngPlusActive = false;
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
            if (tutorialContextTipsSeen < 0) tutorialContextTipsSeen = 0;
            if (tutorialCompleted)
            {
                if (tutorialStep < 10) tutorialStep = 10;
                tutorialStarterGiftsGranted = true;
            }
            else if (semesters > 0 && !tutorialStarterGiftsGranted && tutorialStep < 9)
            {
                tutorialCompleted = true;
                tutorialStep = 10;
                tutorialStarterGiftsGranted = true;
            }
            else if (semesters > 0 && tutorialStep < 9)
            {
                tutorialStarterGiftsGranted = true;
            }
            if (totalPlayTimeSec < 0f || float.IsNaN(totalPlayTimeSec) || float.IsInfinity(totalPlayTimeSec)) totalPlayTimeSec = 0f;
            if (runSurvivalTimeSec < 0f || float.IsNaN(runSurvivalTimeSec) || float.IsInfinity(runSurvivalTimeSec)) runSurvivalTimeSec = 0f;
            if (bestSurvivalTimeSec < 0f || float.IsNaN(bestSurvivalTimeSec) || float.IsInfinity(bestSurvivalTimeSec)) bestSurvivalTimeSec = 0f;
            if (bestSurvivalTimeSec < runSurvivalTimeSec) bestSurvivalTimeSec = runSurvivalTimeSec;
            if (float.IsNaN(bestVictoryRunTimeSec) || float.IsInfinity(bestVictoryRunTimeSec) || bestVictoryRunTimeSec < 0f) bestVictoryRunTimeSec = 0f;
            const int validPactMask = (int)(BloodPactFlags.NoShield | BloodPactFlags.FastDawn | BloodPactFlags.PermanentHunt);
            activeBloodPacts &= validPactMask;
            pendingBloodPacts &= validPactMask;
            if (string.IsNullOrEmpty(selectedMapId)) selectedMapId = "classic";
            if (!gameCompletedOnce && !eternalNightAchieved && !vampireKingUnlocked)
                selectedMapId = "classic";
            if (varehimSurvivedCount < 0) varehimSurvivedCount = 0;
            morganaTauntStage = Mathf.Clamp(morganaTauntStage, 0, 2);
            morganaPendingTauntStage = Mathf.Clamp(morganaPendingTauntStage, morganaTauntStage, 2);
            if (!morganaIntroVisitSeen && (tutorialCompleted || tutorialStep > 0 || semesters > 0 || totalRuns > 0 || eternalNightAchieved || morganaTauntStage > 0 || lifetimeBlood > 0.0 || lifetimeSacrificed > 0))
                morganaIntroVisitSeen = true;
            if (eternalNightAchieved) morganaFinalDuelPending = false;
            if (float.IsNaN(savedPlayerPosX) || float.IsInfinity(savedPlayerPosX) ||
                float.IsNaN(savedPlayerPosY) || float.IsInfinity(savedPlayerPosY))
            {
                hasSavedPlayerPos = false;
                savedPlayerPosX = 0f;
                savedPlayerPosY = 0f;
            }
            savedPlayerDir = Mathf.Clamp(savedPlayerDir, 0, 3);
            if (float.IsNaN(savedHunterHeat) || float.IsInfinity(savedHunterHeat) || savedHunterHeat < 0f)
                savedHunterHeat = 0f;
            else if (savedHunterHeat > 100f)
                savedHunterHeat = 100f;
            if (savedAtUnixSec < 0L) savedAtUnixSec = 0L;
            if (saveRevision < 0) saveRevision = 0;
            if (!runInProgressAlive)
            {
                hasSavedPlayerPos = false;
                savedHunterHeat = 0f;
            }
            bloodShieldsLeft = 0;
            runAltarMemoryMinor = Mathf.Clamp(runAltarMemoryMinor, 0, AltarGroundMemoryService.MaxGroundMarks);
            runAltarMemoryMajor = Mathf.Clamp(runAltarMemoryMajor, 0, 12);
            runAltarMemoryEclipse = Mathf.Clamp(runAltarMemoryEclipse, 0, 6);

            // Migration retro-compatible de l'Armoire du Chateau
            if (string.IsNullOrEmpty(wardrobeOutfitId))
            {
                wardrobeOutfitId = goldenGothicSuitUnlocked ? "golden_gothic" : WardrobeCatalog.DefaultOutfitId;
            }
            WardrobeOutfitDef resolvedOutfit = WardrobeCatalog.FindOutfit(wardrobeOutfitId);
            if (!WardrobeCatalog.IsOutfitUnlocked(this, resolvedOutfit))
                wardrobeOutfitId = WardrobeCatalog.DefaultOutfitId;
            else
                wardrobeOutfitId = resolvedOutfit.Id;

            bool noSlotAccessories = string.IsNullOrEmpty(wardrobeHeadAccessoryId)
                && string.IsNullOrEmpty(wardrobeFaceAccessoryId)
                && string.IsNullOrEmpty(wardrobeNeckAccessoryId);
            if (noSlotAccessories)
            {
                string legacyAcc = wardrobeAccessoryId;
                if (string.IsNullOrEmpty(legacyAcc))
                    legacyAcc = (vampireKingUnlocked && wardrobeShowCrown) ? "royal_crown" : WardrobeCatalog.DefaultAccessoryId;

                wardrobeHeadAccessoryId = WardrobeCatalog.DefaultAccessoryId;
                wardrobeFaceAccessoryId = WardrobeCatalog.DefaultAccessoryId;
                wardrobeNeckAccessoryId = WardrobeCatalog.DefaultAccessoryId;

                if (!string.IsNullOrEmpty(legacyAcc) && legacyAcc != WardrobeCatalog.DefaultAccessoryId)
                {
                    WardrobeAccessoryDef legacyDef = WardrobeCatalog.FindAccessory(legacyAcc);
                    if (legacyDef.Id != WardrobeCatalog.DefaultAccessoryId)
                    {
                        switch (legacyDef.Slot)
                        {
                            case WardrobeAccessorySlot.Head:
                                wardrobeHeadAccessoryId = legacyDef.Id;
                                break;
                            case WardrobeAccessorySlot.Face:
                                wardrobeFaceAccessoryId = legacyDef.Id;
                                break;
                            case WardrobeAccessorySlot.Neck:
                                wardrobeNeckAccessoryId = legacyDef.Id;
                                break;
                        }
                    }
                }
            }

            wardrobeHeadAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, wardrobeHeadAccessoryId, WardrobeAccessorySlot.Head);
            wardrobeFaceAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, wardrobeFaceAccessoryId, WardrobeAccessorySlot.Face);
            wardrobeNeckAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, wardrobeNeckAccessoryId, WardrobeAccessorySlot.Neck);
            wardrobeShowCrown = wardrobeHeadAccessoryId == "royal_crown";
            wardrobeAccessoryId = WardrobeCatalog.ResolvePrimaryLegacyAccessoryId(
                wardrobeHeadAccessoryId, wardrobeFaceAccessoryId, wardrobeNeckAccessoryId);

            WardrobeHairStyleDef resolvedHair = WardrobeCatalog.FindHairStyle(wardrobeHairStyleId);
            if (!WardrobeCatalog.IsHairStyleUnlocked(this, resolvedHair))
                wardrobeHairStyleId = WardrobeCatalog.DefaultHairStyleId;
            else
                wardrobeHairStyleId = resolvedHair.Id;

            WardrobeHairColorDef resolvedColor = WardrobeCatalog.FindHairColor(wardrobeHairColorId);
            if (!WardrobeCatalog.IsHairColorUnlocked(this, resolvedColor))
                wardrobeHairColorId = WardrobeCatalog.DefaultHairColorId;
            else
                wardrobeHairColorId = resolvedColor.Id;

            WardrobeEyeColorDef resolvedEye = WardrobeCatalog.FindEyeColor(wardrobeEyeColorId);
            if (!WardrobeCatalog.IsEyeColorUnlocked(this, resolvedEye))
                wardrobeEyeColorId = WardrobeCatalog.DefaultEyeColorId;
            else
                wardrobeEyeColorId = resolvedEye.Id;

            WardrobeAuraColorDef resolvedAura = WardrobeCatalog.FindAuraColor(wardrobeAuraColorId);
            if (!WardrobeCatalog.IsAuraColorUnlocked(this, resolvedAura))
                wardrobeAuraColorId = WardrobeCatalog.DefaultAuraColorId;
            else
                wardrobeAuraColorId = resolvedAura.Id;

            wardrobeDashStyleId = WardrobeCatalog.ResolveDashStyle(this).Id;
            wardrobeRebirthId = WardrobeCatalog.ResolveRebirth(this).Id;

            if (wardrobePresets == null) wardrobePresets = new WardrobePresetSlot[3];
            else if (wardrobePresets.Length != 3) Array.Resize(ref wardrobePresets, 3);
            for (int i = 0; i < wardrobePresets.Length; i++)
            {
                if (wardrobePresets[i] == null)
                    wardrobePresets[i] = new WardrobePresetSlot();
                WardrobePresetSlot p = wardrobePresets[i];
                if (!p.hasData)
                {
                    if (p.outfitId == null) p.outfitId = "";
                    if (p.headAccessoryId == null) p.headAccessoryId = WardrobeCatalog.DefaultAccessoryId;
                    if (p.faceAccessoryId == null) p.faceAccessoryId = WardrobeCatalog.DefaultAccessoryId;
                    if (p.neckAccessoryId == null) p.neckAccessoryId = WardrobeCatalog.DefaultAccessoryId;
                    if (p.hairStyleId == null) p.hairStyleId = WardrobeCatalog.DefaultHairStyleId;
                    if (p.hairColorId == null) p.hairColorId = WardrobeCatalog.DefaultHairColorId;
                    if (p.eyeColorId == null) p.eyeColorId = WardrobeCatalog.DefaultEyeColorId;
                    if (p.auraColorId == null) p.auraColorId = WardrobeCatalog.DefaultAuraColorId;
                    if (p.dashStyleId == null) p.dashStyleId = "";
                    if (p.rebirthId == null) p.rebirthId = "";
                    continue;
                }

                WardrobeOutfitDef po = WardrobeCatalog.FindOutfit(p.outfitId);
                p.outfitId = WardrobeCatalog.IsOutfitUnlocked(this, po) ? po.Id : WardrobeCatalog.DefaultOutfitId;
                p.headAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, p.headAccessoryId, WardrobeAccessorySlot.Head);
                p.faceAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, p.faceAccessoryId, WardrobeAccessorySlot.Face);
                p.neckAccessoryId = WardrobeCatalog.ResolveUnlockedAccessoryForSlot(this, p.neckAccessoryId, WardrobeAccessorySlot.Neck);

                WardrobeHairStyleDef phs = WardrobeCatalog.FindHairStyle(p.hairStyleId);
                p.hairStyleId = WardrobeCatalog.IsHairStyleUnlocked(this, phs) ? phs.Id : WardrobeCatalog.DefaultHairStyleId;

                WardrobeHairColorDef phc = WardrobeCatalog.FindHairColor(p.hairColorId);
                p.hairColorId = WardrobeCatalog.IsHairColorUnlocked(this, phc) ? phc.Id : WardrobeCatalog.DefaultHairColorId;

                WardrobeEyeColorDef pe = WardrobeCatalog.FindEyeColor(p.eyeColorId);
                p.eyeColorId = WardrobeCatalog.IsEyeColorUnlocked(this, pe) ? pe.Id : WardrobeCatalog.DefaultEyeColorId;

                WardrobeAuraColorDef pa = WardrobeCatalog.FindAuraColor(p.auraColorId);
                p.auraColorId = WardrobeCatalog.IsAuraColorUnlocked(this, pa) ? pa.Id : WardrobeCatalog.DefaultAuraColorId;
                p.dashStyleId = WardrobeCatalog.ResolvePresetDashStyle(this, p.dashStyleId);
                p.rebirthId = WardrobeCatalog.ResolvePresetRebirth(p.rebirthId);
            }

            if (wardrobeSeenItemIds == null)
                wardrobeSeenItemIds = new List<string>();
            if (!wardrobeSeenInitialized)
            {
                List<string> unlockedKeys = WardrobeCatalog.GetAllUnlockedItemKeys(this);
                for (int i = 0; i < unlockedKeys.Count; i++)
                {
                    if (!wardrobeSeenItemIds.Contains(unlockedKeys[i]))
                        wardrobeSeenItemIds.Add(unlockedKeys[i]);
                }
                wardrobeSeenInitialized = true;
            }

            int unlockedNow = WardrobeCatalog.CountUnlockedTotal(this);
            int unseenNow = WardrobeCatalog.CountUnseenTotal(this);
            wardrobeSeenUnlockCount = Mathf.Clamp(unlockedNow - unseenNow, 0, unlockedNow);
        }
    }
}
