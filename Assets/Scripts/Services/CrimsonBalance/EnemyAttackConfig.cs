using System;

namespace CrimsonCampus
{
    /// <summary>
    /// Constantes de patterns d'attaque ennemis (durees de telegraphe, cooldowns, angles, portees, seuils).
    /// Garantie absolue : aucune constante ni multiplicateur de vitesse de deplacement ennemi ici.
    /// </summary>
    internal static class EnemyAttackConfig
    {
        // Chasseur de Vampire (Fleche en bois)
        public const float HunterFirstShotSurvivalSec = 45.0f;
        public const float HunterMinShootDist = 4.4f;
        public const float HunterMaxShootDist = 12.6f;
        public const float HunterAimTelegraphSec = 0.62f;
        public const float HunterAimLockBeforeShotSec = 0.28f;
        public const float HunterDoubleShotDelaySec = 0.32f;
        public const float HunterArrowSpeed = 10.8f;
        public const float HunterArrowLife = 2.2f;
        public const float HunterArrowHitRadius = 0.65f;
        public const float HunterBaseShootCooldown = 4.2f;
        public const float HunterMinShootCooldown = 2.4f;

        // Inquisiteur d'Argent (rotation 3 patterns : Eventail / Double Salve / Lance Sniper)
        public const float EliteStaggerDelaySec = 0.38f;
        public const float EliteStaggerShiftDeg = 13.0f;
        public const float EliteSniperTelegraphSec = 0.78f;
        public const float EliteSniperLockBeforeShotSec = 0.36f;
        public const float EliteSniperSpearSpeed = 17.5f;
        public const float EliteSniperSpearLife = 2.1f;
        public const float EliteSniperSpearHitRadius = 0.68f;

        // Loup-Garou / Loup Alpha / Chef Fenrir
        public const float WolfLeadSec = 0.25f;
        public const float WolfLeadMaxOffset = 2.4f;
        public const float WolfLockBeforeLeapSec = 0.26f;
        public const float WolfClawArcRadius = 2.15f;
        public const float WolfClawArcHalfAngleDeg = 60.0f;
        public const float WolfClawArcDurationSec = 0.18f;
        public const float WolfPincerAngleDeg = 22.0f;

        public const float AlphaSecondLeapTelegraphSec = 0.38f;
        public const float AlphaHowlTelegraphSec = 0.68f;
        public const float AlphaHowlShockwaveStartRadius = 0.65f;
        public const float AlphaHowlShockwaveRadius = 3.60f;
        public const float AlphaHowlShockwaveDurationSec = 0.50f;
        public const float AlphaHowlPackSyncRadius = 14.0f;
        public const float AlphaHowlPackSyncTimerCap = 0.35f;

        public const float BossDelayedWaveDelaySec = 0.30f;
        public const float BossCrossShardSpeed = 9.2f;
        public const float BossCrossShardLife = 1.5f;
        public const float BossCrossShardHitRadius = 0.65f;

        // Exorciste (rotation 3 sorts : Eventail / Cercle Consacre / Chapelet de Sceaux)
        public const float ExorcistCastTelegraphSec = 0.55f;
        public const float ExorcistJetSpeed = 9.2f;
        public const float ExorcistJetLife = 1.65f;
        public const float ExorcistJetHitRadius = 0.78f;
        public const float ExorcistFanSpreadDeg = 18.0f;
        public const float ExorcistDoubleWaveSpreadDeg = 9.0f;
        public const float ExorcistDoubleWaveDelaySec = 0.32f;
        public const float ExorcistZoneRadius = 2.45f;
        public const float ExorcistZoneDurationSec = 5.5f;
        public const float ExorcistZoneTelegraphSec = 1.15f;
        public const float ExorcistChainCircleRadius = 2.05f;
        public const float ExorcistChainDelaySec = 0.30f;

        /// <summary>
        /// Calcule le palier visuel et tactique (0 = Base, 1 = Renforce, 2 = Surpuissant)
        /// d'un ennemi selon son type (ordinal de EnemyKind), la menace, le rang et la phase de nuit.
        /// Ordinaux EnemyKind : 0=Hunter, 1=HunterElite, 2=Werewolf, 3=WerewolfAlpha,
        /// 4=PackHound, 5=Exorcist, 6=Varehim, 7=WerewolfBoss.
        /// </summary>
        public static int CalcEnemyPatternPowerTier(
            int kindOrdinal,
            int threatTier,
            int rank,
            int nightPhase,
            bool isTutorial,
            float survivalTime,
            bool isRaidOrHunt = false)
        {
            switch (kindOrdinal)
            {
                case 0: // Hunter
                    if (isTutorial || (survivalTime < HunterFirstShotSurvivalSec && !isRaidOrHunt))
                        return 0;
                    if (threatTier >= 3 || nightPhase >= 2 || rank >= 4)
                        return 2;
                    return 1;

                case 1: // HunterElite (Inquisitor)
                {
                    int volleyTier = Math.Max(threatTier, rank + 1);
                    if (volleyTier >= 5) return 2;
                    if (volleyTier >= 3) return 1;
                    return 0;
                }

                case 2: // Werewolf
                    if (isTutorial || threatTier <= 1)
                        return 0;
                    if (threatTier >= 4 || nightPhase >= 2 || rank >= 4)
                        return 2;
                    return 1;

                case 3: // WerewolfAlpha
                    if (threatTier >= 6 || nightPhase >= 3 || rank >= 5)
                        return 2;
                    if (threatTier >= 4 || nightPhase >= 2)
                        return 1;
                    return 0;

                case 5: // Exorcist
                    if (threatTier >= 4 || nightPhase >= 2 || rank >= 4)
                        return 2;
                    if (threatTier >= 3)
                        return 1;
                    return 0;

                case 7: // WerewolfBoss (Fenrir)
                    if (threatTier >= 6 || rank >= 5)
                        return 2;
                    if (threatTier >= 4 || isRaidOrHunt)
                        return 1;
                    return 0;

                default:
                    return 0;
            }
        }
    }
}
