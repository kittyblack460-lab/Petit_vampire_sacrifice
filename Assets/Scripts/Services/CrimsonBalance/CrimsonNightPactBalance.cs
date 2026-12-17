using System;
using UnityEngine;

namespace CrimsonCampus
{
    [Flags]
    public enum BloodPactFlags
    {
        None = 0,
        NoShield = 1 << 0,       // Repurposed as Enraged Pack (+25% Roses, +1 max enemy & tighter flanking); enum name kept for save compatibility
        FastDawn = 1 << 1,       // +35% Roses : paliers de nuit acceleres (180s au lieu de 300s)
        PermanentHunt = 1 << 2   // +40% Roses : menace min N.1, jauge Chasseur >= 35%, traque constante
    }

    /// <summary>Equilibrage des paliers de nuit, Battues de l'Inquisition, Pactes de Sang et nouveaux ennemis.</summary>
    internal static class CrimsonNightPactBalance
    {
        public const float NormalNightPhaseDurationSec = 300f;  // 5m00 : Minuit -> 2h (5:00) -> 4h (10:00) -> Pre-Aube (15:00)
        public const float FastDawnPhaseDurationSec = 180f;     // 3m00 avec Pacte Aube Rapide
        public const float InquisitionRaidDurationSec = 20f;

        public static bool HasPact(SaveState s, BloodPactFlags flag)
        {
            if (s == null || flag == BloodPactFlags.None) return false;
            return ((BloodPactFlags)s.activeBloodPacts & flag) == flag;
        }

        public static bool HasPendingPact(SaveState s, BloodPactFlags flag)
        {
            if (s == null || flag == BloodPactFlags.None) return false;
            return ((BloodPactFlags)s.pendingBloodPacts & flag) == flag;
        }

        public static int CalcBloodPactBonusPct(int pactMask)
        {
            BloodPactFlags f = (BloodPactFlags)pactMask;
            int pct = 0;
            if ((f & BloodPactFlags.NoShield) != 0) pct += 25;
            if ((f & BloodPactFlags.FastDawn) != 0) pct += 35;
            if ((f & BloodPactFlags.PermanentHunt) != 0) pct += 40;
            return pct;
        }

        public static double CalcBloodPactRoseMult(SaveState s)
        {
            if (s == null) return 1.0;
            return 1.0 + CalcBloodPactBonusPct(s.activeBloodPacts) / 100.0;
        }

        public static int CountActivePacts(int pactMask)
        {
            BloodPactFlags f = (BloodPactFlags)pactMask;
            int n = 0;
            if ((f & BloodPactFlags.NoShield) != 0) n++;
            if ((f & BloodPactFlags.FastDawn) != 0) n++;
            if ((f & BloodPactFlags.PermanentHunt) != 0) n++;
            return n;
        }

        public static float GetNightPhaseDurationSec(SaveState s)
        {
            return HasPact(s, BloodPactFlags.FastDawn) ? FastDawnPhaseDurationSec : NormalNightPhaseDurationSec;
        }

        /// <summary>0 = Minuit, 1 = 2h, 2 = 4h, 3 = Pre-Aube.</summary>
        public static int CalcNightPhase(SaveState s)
        {
            if (s == null || s.eternalNightAchieved) return 0;
            float dur = GetNightPhaseDurationSec(s);
            if (dur <= 1f) return 0;
            int phase = Mathf.FloorToInt(Mathf.Max(0f, s.runSurvivalTimeSec) / dur);
            return Mathf.Clamp(phase, 0, 3);
        }

        /// <summary>Reduit les delais d'attaque ennemis (bonds Alphas, tirs Inquisiteurs, cercles Exorcistes).</summary>
        public static float CalcNightAttackIntervalMult(int nightPhase)
        {
            switch (Mathf.Clamp(nightPhase, 0, 3))
            {
                case 1: return 0.88f; // 2h : -12%
                case 2: return 0.78f; // 4h : -22%
                case 3: return 0.68f; // Pre-Aube : -32%
                default: return 1.00f;
            }
        }

        /// <summary>Intervalle entre deux Battues de l'Inquisition (secondes).</summary>
        public static float CalcInquisitionRaidCooldown(int nightPhase, bool fastDawn, bool permHunt)
        {
            float baseCd = nightPhase >= 3 ? 95f : (nightPhase == 2 ? 125f : 150f);
            if (fastDawn) baseCd *= 0.80f;
            if (permHunt) baseCd *= 0.85f;
            return Mathf.Max(65f, baseCd);
        }

        public static string GetNightPhaseShortLabel(int phase)
        {
            switch (Mathf.Clamp(phase, 0, 3))
            {
                case 1: return "02h";
                case 2: return "04h";
                case 3: return CrimsonLoc.Pick("AUBE", "DAWN", "ALBA");
                default: return "00h";
            }
        }

        public static string GetNightPhaseFullLabel(int phase)
        {
            switch (Mathf.Clamp(phase, 0, 3))
            {
                case 1: return CrimsonLoc.Pick("2h00 - Nuit Profonde", "2:00 AM - Deep Night", "2:00 - Noche Profunda");
                case 2: return CrimsonLoc.Pick("4h00 - Heure des Chasseurs", "4:00 AM - Hunter's Hour", "4:00 - Hora de Cazadores");
                case 3: return CrimsonLoc.Pick("PRE-AUBE - Derniere Veille", "PRE-DAWN - Final Watch", "PRE-ALBA - Ultima Guardia");
                default: return CrimsonLoc.Pick("Minuit", "Midnight", "Medianoche");
            }
        }

        public static float CalcAdaptiveHoundSpeed(float nonMoonPlayerSpeed, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false)
        {
            float refSpeed = CrimsonThreatBalance.CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CrimsonThreatBalance.CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CrimsonThreatBalance.CalcOvertimeBonus(survivalTimeSec);
            float ramp = Mathf.Clamp01((survivalTimeSec - 45f) / 75f);
            int highRankTier = CrimsonRankBalance.CalcHighRankDifficultyTier(rank);
            float powerBonus = Mathf.Min(0.14f + highRankTier * 0.03f, (Math.Max(0, rank - 1) * 0.030f + Math.Max(0, threatTier - 1) * 0.009f)) * ramp;
            float ratio = 0.68f + 0.39f * curve + overtime + powerBonus + Mathf.Max(0f, packSpeedBonus);
            float rawSpeed = refSpeed * ratio;
            if (isNgPlus) return rawSpeed;
            return CrimsonThreatBalance.ApplyBaseModeEnemySpeedCap(
                rawSpeed,
                nonMoonPlayerSpeed,
                CrimsonThreatBalance.BaseHoundMaxRelPlayer,
                CrimsonThreatBalance.BaseHoundMaxAbsSpeed);
        }

        public static float CalcAdaptiveExorcistSpeed(float nonMoonPlayerSpeed, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false)
        {
            float refSpeed = CrimsonThreatBalance.CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CrimsonThreatBalance.CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CrimsonThreatBalance.CalcOvertimeBonus(survivalTimeSec);
            float ramp = Mathf.Clamp01((survivalTimeSec - 45f) / 75f);
            int highRankTier = CrimsonRankBalance.CalcHighRankDifficultyTier(rank);
            float powerBonus = Mathf.Min(0.13f + highRankTier * 0.03f, (Math.Max(0, rank - 1) * 0.028f + Math.Max(0, threatTier - 1) * 0.008f)) * ramp;
            float ratio = 0.55f + 0.31f * curve + overtime + powerBonus + Mathf.Max(0f, packSpeedBonus);
            float rawSpeed = refSpeed * ratio;
            if (isNgPlus) return rawSpeed;
            return CrimsonThreatBalance.ApplyBaseModeEnemySpeedCap(
                rawSpeed,
                nonMoonPlayerSpeed,
                CrimsonThreatBalance.BaseExorcistMaxRelPlayer,
                CrimsonThreatBalance.BaseExorcistMaxAbsSpeed);
        }
    }
}
