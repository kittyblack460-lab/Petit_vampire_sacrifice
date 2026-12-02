using System;
using UnityEngine;

namespace CrimsonCampus
{
    [Flags]
    public enum BloodPactFlags
    {
        None = 0,
        NoShield = 1 << 0,       // Repurposed as Enraged Pack (+25% Roses, +1 max enemy & tighter flanking); enum name kept for save compatibility
        FastDawn = 1 << 1,       // +35% Roses : paliers de nuit acceleres (165s au lieu de 270s)
        PermanentHunt = 1 << 2   // +40% Roses : menace min N.1, jauge Chasseur >= 35%, traque constante
    }

    /// <summary>Equilibrage des paliers de nuit, Battues de l'Inquisition, Pactes de Sang et nouveaux ennemis.</summary>
    internal static class CrimsonNightPactBalance
    {
        public const float NormalNightPhaseDurationSec = 270f;  // 4m30 : Minuit -> 2h (4:30) -> 4h (9:00) -> Pre-Aube (13:30)
        public const float FastDawnPhaseDurationSec = 165f;     // 2m45 avec Pacte Aube Rapide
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
            float baseCd = nightPhase >= 3 ? 72f : (nightPhase == 2 ? 88f : 105f);
            if (fastDawn) baseCd *= 0.80f;
            if (permHunt) baseCd *= 0.85f;
            return Mathf.Max(52f, baseCd);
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

        public static float CalcAdaptiveHoundSpeed(float playerSpeed, int threatTier, int rank = 1)
        {
            int clamped = Math.Max(0, Math.Min(8, threatTier));
            int rankTier = Math.Max(0, Math.Min(7, rank - 1));
            float flat = 7.8f + rankTier * 0.55f + clamped * 0.16f;
            float ratio = Mathf.Min(1.18f, 1.02f + rankTier * 0.036f + clamped * 0.012f);
            return Mathf.Max(flat, playerSpeed * ratio);
        }

        public static float CalcAdaptiveExorcistSpeed(float playerSpeed, int threatTier, int rank = 1)
        {
            int clamped = Math.Max(0, Math.Min(8, threatTier));
            int rankTier = Math.Max(0, Math.Min(7, rank - 1));
            float flat = 5.2f + rankTier * 0.36f + clamped * 0.12f;
            float ratio = Mathf.Min(0.88f, 0.72f + rankTier * 0.032f + clamped * 0.010f);
            return Mathf.Max(flat, playerSpeed * ratio);
        }
    }
}
