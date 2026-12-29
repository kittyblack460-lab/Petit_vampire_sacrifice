using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public enum AudioBus
    {
        Ui = 0,
        Player = 1,
        Hazard = 2,
        EnemySpawn = 3,
        EnemyAttack = 4,
        EnemyTelegraph = 5,
        BossAndRitual = 6
    }

    public readonly struct SfxProfile
    {
        public readonly AudioBus Bus;
        public readonly float Gain;
        public readonly int Priority;
        public readonly float MinInterval;
        public readonly float PitchJitter;
        public readonly float VolJitter;
        public readonly float ComboWindow;
        public readonly float[] ComboSemitones;
        public readonly float TensionPulse;
        public readonly float DuckMusic;
        public readonly float DuckLowPrioSfx;
        public readonly bool IgnoreGlobalPitch;
        public readonly int MaxConcurrentKey;
        public readonly float SpatialMinGain;
        public readonly float TargetRmsDb;

        public SfxProfile(
            AudioBus bus,
            float gain,
            int priority,
            float minInterval,
            float pitchJitter,
            float volJitter,
            float comboWindow = 0f,
            float[] comboSemitones = null,
            float tensionPulse = 0f,
            float duckMusic = 0f,
            float duckLowPrioSfx = 0f,
            bool ignoreGlobalPitch = false,
            int maxConcurrentKey = 2,
            float spatialMinGain = 0.45f,
            float targetRmsDb = -14.5f)
        {
            Bus = bus;
            Gain = gain;
            Priority = priority;
            MinInterval = minInterval;
            PitchJitter = pitchJitter;
            VolJitter = volJitter;
            ComboWindow = comboWindow;
            ComboSemitones = comboSemitones;
            TensionPulse = tensionPulse;
            DuckMusic = duckMusic;
            DuckLowPrioSfx = duckLowPrioSfx;
            IgnoreGlobalPitch = ignoreGlobalPitch;
            MaxConcurrentKey = Mathf.Max(1, maxConcurrentKey);
            SpatialMinGain = Mathf.Clamp(spatialMinGain, 0.35f, 1f);
            TargetRmsDb = targetRmsDb;
        }
    }

    // Configuration centrale du mixage audio: bus, plafonds de voix, spatialisation 2D et profils SFX.
    public static class RetroAudioMixConfig
    {
        // Spatialisation 2D (Option A - Equilibree)
        public const float PanMax = 0.65f;
        public const float PanSpanWorld = 14.0f;
        public const float DistFullGain = 5.0f;
        public const float DistMaxAtten = 22.0f;

        private const int PrioLow = 25;
        private const int PrioNormal = 50;
        private const int PrioHigh = 75;
        private const int PrioCritical = 100;

        private static readonly float[] WooComboScale = { 0f, 2f, 4f, 5f, 7f, 9f, 11f, 12f };
        private static readonly float[] SacrificeComboScale = { 0f, 1f, 2f, 3.5f, 5f };
        private static readonly float[] BossHitComboScale = { 0f, 1f, 2f, 3f, 4f, 5f, 6f };
        private static readonly float[] DodgeComboScale = { 0f, 2f, 4f, 7f };
        private static readonly float[] BuyComboScale = { 0f, 2f, 4f, 5f, 7f };

        public static readonly SfxProfile DefaultProfile = new SfxProfile(
            AudioBus.Player, 0.85f, PrioNormal, 0.04f, 0.02f, 0.05f);

        private static readonly Dictionary<string, SfxProfile> CachedProfiles = BuildProfiles();

        public static IReadOnlyDictionary<string, SfxProfile> AllProfiles => CachedProfiles;

        public static bool TryGetProfile(string key, out SfxProfile profile)
        {
            if (!string.IsNullOrEmpty(key) && CachedProfiles.TryGetValue(key, out profile))
                return true;
            profile = DefaultProfile;
            return false;
        }

        public static float GetBusGain(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Ui: return 0.80f;
                case AudioBus.Player: return 0.86f;
                case AudioBus.Hazard: return 0.84f;
                case AudioBus.EnemySpawn: return 0.96f;
                case AudioBus.EnemyAttack: return 0.98f;
                case AudioBus.EnemyTelegraph: return 1.06f;
                case AudioBus.BossAndRitual: return 1.08f;
                default: return 0.86f;
            }
        }

        public static int GetBusMaxVoices(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Ui: return 2;
                case AudioBus.Player: return 4;
                case AudioBus.Hazard: return 3;
                case AudioBus.EnemySpawn: return 3;
                case AudioBus.EnemyAttack: return 4;
                case AudioBus.EnemyTelegraph: return 4;
                case AudioBus.BossAndRitual: return 6;
                default: return 4;
            }
        }

        public static bool IsEnemyAlertBus(AudioBus bus)
        {
            return bus == AudioBus.EnemyTelegraph
                || bus == AudioBus.EnemySpawn
                || bus == AudioBus.EnemyAttack
                || bus == AudioBus.Hazard;
        }

        public static Dictionary<string, SfxProfile> BuildProfiles()
        {
            return new Dictionary<string, SfxProfile>(88)
            {
                // --- Joueur & combos frequents ---
                { "woo", new SfxProfile(AudioBus.Player, 0.62f, PrioLow, 0.055f, 0.018f, 0.06f, 2.4f, WooComboScale, maxConcurrentKey: 2, spatialMinGain: 0.45f, targetRmsDb: -15.5f) },
                { "pulse", new SfxProfile(AudioBus.Player, 0.86f, PrioNormal, 0.080f, 0.025f, 0.05f, maxConcurrentKey: 2, targetRmsDb: -14.5f) },
                { "bat_dash", new SfxProfile(AudioBus.Player, 0.90f, PrioNormal, 0.060f, 0.042f, 0.07f, maxConcurrentKey: 2, targetRmsDb: -14.5f) },
                { "perfect_dodge", new SfxProfile(AudioBus.Player, 0.95f, PrioHigh, 0.070f, 0.015f, 0.05f, 3.5f, DodgeComboScale, maxConcurrentKey: 2, targetRmsDb: -14.0f) },
                { "shield_break", new SfxProfile(AudioBus.Player, 0.90f, 82, 0.120f, 0.022f, 0.04f, tensionPulse: 0.55f, duckMusic: 0.18f, maxConcurrentKey: 1, targetRmsDb: -13.0f) },
                { "boss_hit", new SfxProfile(AudioBus.Player, 0.68f, 42, 0.065f, 0.035f, 0.07f, 1.4f, BossHitComboScale, tensionPulse: 0.25f, maxConcurrentKey: 2, spatialMinGain: 0.55f, targetRmsDb: -14.5f) },

                // --- Super-pouvoirs ---
                { "clock_tick", new SfxProfile(AudioBus.Player, 0.88f, PrioHigh, 0.080f, 0.008f, 0.03f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -15.0f) },
                { "clock_tock", new SfxProfile(AudioBus.Player, 0.86f, PrioHigh, 0.080f, 0.008f, 0.03f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -15.0f) },
                { "time_enter", new SfxProfile(AudioBus.Player, 0.98f, 78, 0.120f, 0.014f, 0.04f, tensionPulse: 0.45f, duckMusic: 0.22f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -13.5f) },
                { "time_exit", new SfxProfile(AudioBus.Player, 0.92f, 76, 0.120f, 0.014f, 0.04f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -14.5f) },
                { "ice_freeze", new SfxProfile(AudioBus.Player, 1.02f, 78, 0.120f, 0.020f, 0.04f, tensionPulse: 0.50f, duckMusic: 0.25f, maxConcurrentKey: 1, targetRmsDb: -13.5f) },
                { "ice_crack", new SfxProfile(AudioBus.Player, 0.86f, PrioHigh, 0.100f, 0.030f, 0.05f, ignoreGlobalPitch: true, maxConcurrentKey: 2, targetRmsDb: -15.0f) },
                { "ice_wind_gust", new SfxProfile(AudioBus.Player, 0.56f, PrioLow, 0.500f, 0.025f, 0.06f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -20.0f) },
                { "ice_shatter", new SfxProfile(AudioBus.Player, 0.96f, 74, 0.120f, 0.025f, 0.05f, tensionPulse: 0.25f, maxConcurrentKey: 2, targetRmsDb: -14.0f) },
                { "invis_enter", new SfxProfile(AudioBus.Player, 0.94f, 78, 0.120f, 0.016f, 0.04f, tensionPulse: 0.35f, duckMusic: 0.18f, maxConcurrentKey: 1, targetRmsDb: -14.0f) },
                { "invis_exit", new SfxProfile(AudioBus.Player, 0.90f, PrioHigh, 0.120f, 0.016f, 0.04f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -14.5f) },
                { "invis_whisper", new SfxProfile(AudioBus.Player, 0.58f, PrioLow, 0.450f, 0.025f, 0.06f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -19.5f) },

                // --- UI, boutique & cinematique ---
                { "click", new SfxProfile(AudioBus.Ui, 0.68f, 55, 0.045f, 0.018f, 0.04f, maxConcurrentKey: 2, targetRmsDb: -17.0f) },
                { "buy", new SfxProfile(AudioBus.Ui, 0.64f, PrioNormal, 0.050f, 0.012f, 0.05f, 1.8f, BuyComboScale, maxConcurrentKey: 2, targetRmsDb: -16.0f) },
                { "meta_buy", new SfxProfile(AudioBus.Ui, 0.90f, 55, 0.060f, 0.010f, 0.04f, maxConcurrentKey: 2, targetRmsDb: -15.5f) },
                { "mystery_chime", new SfxProfile(AudioBus.Ui, 0.86f, 58, 0.085f, 0.014f, 0.05f, maxConcurrentKey: 2, spatialMinGain: 0.60f, targetRmsDb: -15.5f) },
                { "mission_complete", new SfxProfile(AudioBus.Ui, 0.94f, PrioHigh, 0.120f, 0.008f, 0.04f, duckMusic: 0.30f, maxConcurrentKey: 1, targetRmsDb: -14.5f) },
                { "raid_survived", new SfxProfile(AudioBus.Ui, 0.94f, 78, 0.200f, 0.008f, 0.03f, duckMusic: 0.22f, maxConcurrentKey: 1, targetRmsDb: -14.5f) },
                { "altar_sealed_deny", new SfxProfile(AudioBus.Ui, 0.90f, 70, 0.220f, 0.015f, 0.03f, maxConcurrentKey: 1, targetRmsDb: -15.0f) },
                { "altar_tier_up", new SfxProfile(AudioBus.Ui, 0.92f, 72, 0.350f, 0.010f, 0.03f, duckMusic: 0.18f, maxConcurrentKey: 1, targetRmsDb: -14.5f) },
                { "splash_bite", new SfxProfile(AudioBus.Ui, 1.10f, PrioCritical, 0.000f, 0.005f, 0.02f, tensionPulse: 0.55f, duckMusic: 0.50f, maxConcurrentKey: 1, targetRmsDb: -13.5f) },
                { "splash_wind", new SfxProfile(AudioBus.Ui, 0.62f, PrioNormal, 0.000f, 0.000f, 0.02f, maxConcurrentKey: 1, targetRmsDb: -20.0f) },
                { "splash_heartbeat", new SfxProfile(AudioBus.Ui, 0.92f, PrioHigh, 0.200f, 0.000f, 0.02f, maxConcurrentKey: 2, targetRmsDb: -15.0f) },
                { "splash_breath", new SfxProfile(AudioBus.Ui, 0.66f, PrioHigh, 0.200f, 0.000f, 0.02f, maxConcurrentKey: 1, targetRmsDb: -18.0f) },
                { "splash_drip", new SfxProfile(AudioBus.Ui, 0.58f, PrioNormal, 0.100f, 0.020f, 0.04f, maxConcurrentKey: 2, targetRmsDb: -18.0f) },
                { "splash_organ", new SfxProfile(AudioBus.Ui, 0.80f, PrioHigh, 0.300f, 0.000f, 0.02f, maxConcurrentKey: 1, targetRmsDb: -16.0f) },
                { "story_page_turn", new SfxProfile(AudioBus.Ui, 0.48f, PrioNormal, 0.180f, 0.008f, 0.03f, maxConcurrentKey: 1, targetRmsDb: -18.0f) },
                { "story_ink_sketch", new SfxProfile(AudioBus.Ui, 0.54f, PrioNormal, 0.250f, 0.003f, 0.03f, maxConcurrentKey: 1, targetRmsDb: -18.0f) },
                { "story_watercolor_splash", new SfxProfile(AudioBus.Ui, 0.48f, PrioNormal, 0.250f, 0.003f, 0.03f, maxConcurrentKey: 1, targetRmsDb: -18.0f) },
                { "story_ink_reveal", new SfxProfile(AudioBus.Ui, 0.62f, 70, 0.300f, 0.002f, 0.02f, duckMusic: 0.12f, maxConcurrentKey: 1, targetRmsDb: -16.5f) },
                { "victory_overlay_chime", new SfxProfile(AudioBus.Ui, 0.92f, PrioHigh, 0.150f, 0.003f, 0.02f, duckMusic: 0.38f, ignoreGlobalPitch: true, maxConcurrentKey: 1, targetRmsDb: -13.5f) },

                // --- Ennemis: apparitions existantes (calibrees sur RMS mesure) ---
                { "hunter_alert", new SfxProfile(AudioBus.EnemySpawn, 0.90f, 62, 0.095f, 0.032f, 0.07f, tensionPulse: 0.30f, duckMusic: 0.10f, maxConcurrentKey: 2, spatialMinGain: 0.45f, targetRmsDb: -14.0f) },
                { "wolf_howl", new SfxProfile(AudioBus.EnemySpawn, 0.58f, 68, 0.180f, 0.038f, 0.06f, tensionPulse: 0.45f, duckMusic: 0.14f, maxConcurrentKey: 2, spatialMinGain: 0.50f, targetRmsDb: -13.5f) },
                { "alpha_howl", new SfxProfile(AudioBus.EnemySpawn, 0.66f, 80, 0.220f, 0.025f, 0.05f, tensionPulse: 0.72f, duckMusic: 0.24f, duckLowPrioSfx: 0.18f, maxConcurrentKey: 1, spatialMinGain: 0.60f, targetRmsDb: -13.0f) },

                // --- Betes & Varehim (nouveaux) ---
                { "wolf_telegraph", new SfxProfile(AudioBus.EnemyTelegraph, 1.00f, 85, 0.120f, 0.025f, 0.04f, tensionPulse: 0.35f, duckMusic: 0.22f, duckLowPrioSfx: 0.20f, maxConcurrentKey: 2, spatialMinGain: 0.55f, targetRmsDb: -13.0f) },
                { "wolf_lunge", new SfxProfile(AudioBus.EnemyAttack, 0.94f, 70, 0.080f, 0.035f, 0.06f, tensionPulse: 0.20f, maxConcurrentKey: 3, spatialMinGain: 0.45f, targetRmsDb: -14.0f) },
                { "alpha_telegraph", new SfxProfile(AudioBus.EnemyTelegraph, 1.04f, 90, 0.160f, 0.020f, 0.04f, tensionPulse: 0.50f, duckMusic: 0.28f, duckLowPrioSfx: 0.24f, maxConcurrentKey: 1, spatialMinGain: 0.60f, targetRmsDb: -12.5f) },
                { "wolf_boss_shockwave", new SfxProfile(AudioBus.BossAndRitual, 1.06f, 92, 0.180f, 0.015f, 0.03f, tensionPulse: 0.65f, duckMusic: 0.32f, duckLowPrioSfx: 0.22f, maxConcurrentKey: 1, spatialMinGain: 0.65f, targetRmsDb: -12.5f) },
                { "hound_bark", new SfxProfile(AudioBus.EnemySpawn, 0.88f, 65, 0.110f, 0.045f, 0.06f, tensionPulse: 0.22f, maxConcurrentKey: 2, spatialMinGain: 0.45f, targetRmsDb: -14.0f) },
                { "hound_scatter", new SfxProfile(AudioBus.EnemyAttack, 0.94f, 75, 0.120f, 0.030f, 0.05f, tensionPulse: 0.32f, duckMusic: 0.12f, maxConcurrentKey: 2, spatialMinGain: 0.50f, targetRmsDb: -13.5f) },
                { "varehim_spawn", new SfxProfile(AudioBus.BossAndRitual, 1.08f, 98, 0.250f, 0.000f, 0.00f, tensionPulse: 0.90f, duckMusic: 0.52f, duckLowPrioSfx: 0.30f, ignoreGlobalPitch: true, maxConcurrentKey: 1, spatialMinGain: 0.78f, targetRmsDb: -14.9f) },
                { "varehim_chase_far", new SfxProfile(AudioBus.EnemyTelegraph, 1.08f, 80, 0.250f, 0.000f, 0.00f, tensionPulse: 0.25f, duckMusic: 0.14f, ignoreGlobalPitch: true, maxConcurrentKey: 2, spatialMinGain: 0.85f, targetRmsDb: -26.2f) },
                { "varehim_chase_mid", new SfxProfile(AudioBus.EnemyTelegraph, 1.08f, 84, 0.250f, 0.000f, 0.00f, tensionPulse: 0.38f, duckMusic: 0.18f, ignoreGlobalPitch: true, maxConcurrentKey: 2, spatialMinGain: 0.85f, targetRmsDb: -24.0f) },
                { "varehim_chase_near", new SfxProfile(AudioBus.EnemyTelegraph, 1.08f, 88, 0.240f, 0.000f, 0.00f, tensionPulse: 0.52f, duckMusic: 0.24f, ignoreGlobalPitch: true, maxConcurrentKey: 2, spatialMinGain: 0.85f, targetRmsDb: -23.0f) },
                { "varehim_chase_close", new SfxProfile(AudioBus.EnemyTelegraph, 1.08f, 92, 0.170f, 0.000f, 0.00f, tensionPulse: 0.68f, duckMusic: 0.30f, ignoreGlobalPitch: true, maxConcurrentKey: 3, spatialMinGain: 0.88f, targetRmsDb: -23.5f) },
                { "varehim_altar_seal", new SfxProfile(AudioBus.BossAndRitual, 1.06f, 95, 0.200f, 0.010f, 0.03f, tensionPulse: 0.85f, duckMusic: 0.45f, duckLowPrioSfx: 0.28f, maxConcurrentKey: 1, spatialMinGain: 0.75f, targetRmsDb: -12.5f) },

                // --- Chasseurs, Inquisiteur, Exorciste & Raids (nouveaux) ---
                { "hunter_stalk_cue", new SfxProfile(AudioBus.EnemyTelegraph, 0.88f, 72, 0.650f, 0.028f, 0.05f, tensionPulse: 0.25f, duckMusic: 0.10f, maxConcurrentKey: 1, spatialMinGain: 0.40f, targetRmsDb: -14.5f) },
                { "inquisitor_spawn", new SfxProfile(AudioBus.EnemySpawn, 0.96f, 75, 0.200f, 0.018f, 0.04f, tensionPulse: 0.50f, duckMusic: 0.16f, maxConcurrentKey: 1, spatialMinGain: 0.55f, targetRmsDb: -13.5f) },
                { "inquisitor_aim", new SfxProfile(AudioBus.EnemyTelegraph, 1.00f, 86, 0.120f, 0.020f, 0.04f, tensionPulse: 0.42f, duckMusic: 0.24f, duckLowPrioSfx: 0.22f, maxConcurrentKey: 2, spatialMinGain: 0.55f, targetRmsDb: -13.0f) },
                { "silver_bolt_fire", new SfxProfile(AudioBus.EnemyAttack, 0.92f, 72, 0.065f, 0.035f, 0.06f, tensionPulse: 0.18f, maxConcurrentKey: 3, spatialMinGain: 0.45f, targetRmsDb: -14.0f) },
                { "wood_projectile_fire", new SfxProfile(AudioBus.EnemyAttack, 0.88f, 68, 0.065f, 0.040f, 0.06f, tensionPulse: 0.15f, maxConcurrentKey: 3, spatialMinGain: 0.45f, targetRmsDb: -14.5f) },
                { "exorcist_spawn", new SfxProfile(AudioBus.EnemySpawn, 0.96f, 75, 0.200f, 0.016f, 0.04f, tensionPulse: 0.50f, duckMusic: 0.18f, maxConcurrentKey: 1, spatialMinGain: 0.55f, targetRmsDb: -13.5f) },
                { "exorcist_cast", new SfxProfile(AudioBus.EnemyTelegraph, 1.00f, 85, 0.140f, 0.020f, 0.04f, tensionPulse: 0.40f, duckMusic: 0.22f, duckLowPrioSfx: 0.20f, maxConcurrentKey: 2, spatialMinGain: 0.55f, targetRmsDb: -13.0f) },
                { "holy_water_throw", new SfxProfile(AudioBus.EnemyAttack, 0.92f, 72, 0.090f, 0.030f, 0.05f, tensionPulse: 0.20f, maxConcurrentKey: 2, spatialMinGain: 0.45f, targetRmsDb: -14.0f) },
                { "holy_water_sizzle", new SfxProfile(AudioBus.Hazard, 0.86f, 62, 0.350f, 0.035f, 0.06f, maxConcurrentKey: 2, spatialMinGain: 0.40f, targetRmsDb: -15.0f) },
                { "raid_horn", new SfxProfile(AudioBus.BossAndRitual, 1.08f, 95, 0.300f, 0.008f, 0.02f, tensionPulse: 0.95f, duckMusic: 0.48f, duckLowPrioSfx: 0.30f, maxConcurrentKey: 1, spatialMinGain: 0.80f, targetRmsDb: -12.0f) },

                // --- Bosses, Morgana & pieges environnementaux (nouveaux) ---
                { "boss_valen_volley", new SfxProfile(AudioBus.BossAndRitual, 1.00f, 88, 0.120f, 0.022f, 0.04f, tensionPulse: 0.45f, duckMusic: 0.20f, duckLowPrioSfx: 0.16f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -13.0f) },
                { "boss_seraphina_orb", new SfxProfile(AudioBus.BossAndRitual, 0.96f, 84, 0.140f, 0.025f, 0.04f, tensionPulse: 0.38f, duckMusic: 0.14f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -13.5f) },
                { "boss_seraphina_teleport", new SfxProfile(AudioBus.BossAndRitual, 1.04f, 92, 0.200f, 0.015f, 0.03f, tensionPulse: 0.60f, duckMusic: 0.35f, duckLowPrioSfx: 0.22f, maxConcurrentKey: 1, spatialMinGain: 0.70f, targetRmsDb: -12.5f) },
                { "boss_solarius_pillar", new SfxProfile(AudioBus.BossAndRitual, 1.04f, 92, 0.200f, 0.015f, 0.03f, tensionPulse: 0.65f, duckMusic: 0.35f, duckLowPrioSfx: 0.24f, maxConcurrentKey: 2, spatialMinGain: 0.70f, targetRmsDb: -12.5f) },
                { "boss_dawn_lances", new SfxProfile(AudioBus.BossAndRitual, 1.02f, 88, 0.140f, 0.020f, 0.04f, tensionPulse: 0.50f, duckMusic: 0.24f, duckLowPrioSfx: 0.18f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -13.0f) },
                { "morgana_orb_cast", new SfxProfile(AudioBus.BossAndRitual, 0.98f, 86, 0.120f, 0.025f, 0.04f, tensionPulse: 0.40f, duckMusic: 0.18f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -13.5f) },
                { "morgana_curse_warn", new SfxProfile(AudioBus.EnemyTelegraph, 1.04f, 90, 0.160f, 0.018f, 0.04f, tensionPulse: 0.55f, duckMusic: 0.26f, duckLowPrioSfx: 0.22f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -12.5f) },
                { "morgana_curse_boom", new SfxProfile(AudioBus.BossAndRitual, 1.06f, 90, 0.140f, 0.018f, 0.04f, tensionPulse: 0.60f, duckMusic: 0.30f, duckLowPrioSfx: 0.20f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -12.5f) },
                { "solar_ray_ignite", new SfxProfile(AudioBus.Hazard, 0.88f, 66, 0.180f, 0.030f, 0.05f, tensionPulse: 0.22f, maxConcurrentKey: 2, spatialMinGain: 0.40f, targetRmsDb: -14.5f) },
                { "wood_spikes_erupt", new SfxProfile(AudioBus.Hazard, 0.90f, 68, 0.120f, 0.035f, 0.05f, tensionPulse: 0.25f, maxConcurrentKey: 2, spatialMinGain: 0.40f, targetRmsDb: -14.5f) },
                { "weather_thunder", new SfxProfile(AudioBus.Hazard, 0.62f, 32, 2.200f, 0.060f, 0.08f, maxConcurrentKey: 1, spatialMinGain: 0.60f, targetRmsDb: -18.5f) },

                // --- Rituels, Lune de Sang & jalons majeurs (calibres sur RMS mesure) ---
                { "threat_up", new SfxProfile(AudioBus.BossAndRitual, 0.90f, 82, 0.200f, 0.012f, 0.04f, tensionPulse: 0.70f, duckMusic: 0.22f, maxConcurrentKey: 1, spatialMinGain: 0.70f, targetRmsDb: -13.5f) },
                { "sacrifice_start", new SfxProfile(AudioBus.BossAndRitual, 0.68f, PrioHigh, 0.120f, 0.016f, 0.04f, tensionPulse: 0.55f, maxConcurrentKey: 1, spatialMinGain: 0.65f, targetRmsDb: -14.0f) },
                { "sacrifice_harp", new SfxProfile(AudioBus.BossAndRitual, 0.78f, 68, 0.008f, 0.0f, 0.02f, duckMusic: 0.85f, maxConcurrentKey: 4, spatialMinGain: 0.80f, targetRmsDb: -15.5f) },
                { "sacrifice_milestone_bell", new SfxProfile(AudioBus.BossAndRitual, 0.68f, 74, 0.030f, 0.0f, 0.02f, duckMusic: 0.85f, maxConcurrentKey: 2, spatialMinGain: 0.82f, targetRmsDb: -15.5f) },
                { "sacrifice_boom", new SfxProfile(AudioBus.BossAndRitual, 0.88f, 82, 0.080f, 0.020f, 0.05f, 5.5f, SacrificeComboScale, tensionPulse: 0.65f, duckMusic: 0.25f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -12.5f) },
                { "sacrifice_boom_10", new SfxProfile(AudioBus.BossAndRitual, 1.04f, 90, 0.140f, 0.016f, 0.04f, tensionPulse: 0.62f, duckMusic: 0.28f, duckLowPrioSfx: 0.22f, maxConcurrentKey: 1, spatialMinGain: 0.70f, targetRmsDb: -12.5f) },
                { "sacrifice_boom_20", new SfxProfile(AudioBus.BossAndRitual, 1.08f, 94, 0.160f, 0.012f, 0.03f, tensionPulse: 0.78f, duckMusic: 0.38f, duckLowPrioSfx: 0.28f, maxConcurrentKey: 1, spatialMinGain: 0.75f, targetRmsDb: -12.0f) },
                { "sacrifice_boom_30", new SfxProfile(AudioBus.BossAndRitual, 1.12f, 98, 0.200f, 0.008f, 0.02f, tensionPulse: 0.95f, duckMusic: 0.50f, duckLowPrioSfx: 0.34f, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -11.5f) },
                { "moon", new SfxProfile(AudioBus.BossAndRitual, 0.82f, PrioCritical, 0.150f, 0.008f, 0.03f, tensionPulse: 0.90f, duckMusic: 0.45f, duckLowPrioSfx: 0.25f, maxConcurrentKey: 1, spatialMinGain: 0.75f, targetRmsDb: -12.5f) },
                { "moon_offer", new SfxProfile(AudioBus.BossAndRitual, 0.88f, 76, 0.120f, 0.012f, 0.04f, tensionPulse: 0.40f, maxConcurrentKey: 2, spatialMinGain: 0.65f, targetRmsDb: -14.0f) },
                { "boss_spawn", new SfxProfile(AudioBus.BossAndRitual, 0.76f, PrioCritical, 0.250f, 0.010f, 0.03f, tensionPulse: 1.00f, duckMusic: 0.55f, duckLowPrioSfx: 0.30f, maxConcurrentKey: 1, spatialMinGain: 0.80f, targetRmsDb: -12.0f) },
                { "boss_defeat", new SfxProfile(AudioBus.BossAndRitual, 0.98f, PrioCritical, 0.000f, 0.005f, 0.02f, tensionPulse: 0.35f, duckMusic: 0.70f, duckLowPrioSfx: 0.35f, maxConcurrentKey: 1, spatialMinGain: 0.80f, targetRmsDb: -12.0f) },
                { "prestige_ascend", new SfxProfile(AudioBus.BossAndRitual, 1.00f, PrioCritical, 0.000f, 0.005f, 0.02f, tensionPulse: 0.50f, duckMusic: 0.75f, duckLowPrioSfx: 0.35f, maxConcurrentKey: 1, spatialMinGain: 0.80f, targetRmsDb: -12.0f) },
                { "eternal_night", new SfxProfile(AudioBus.BossAndRitual, 0.88f, PrioCritical, 0.000f, 0.004f, 0.02f, tensionPulse: 1.00f, duckMusic: 0.80f, duckLowPrioSfx: 0.40f, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -12.0f) },
                { "victory_moon_quake", new SfxProfile(AudioBus.BossAndRitual, 1.15f, PrioCritical, 0.000f, 0.003f, 0.02f, tensionPulse: 1.00f, duckMusic: 0.85f, duckLowPrioSfx: 0.40f, ignoreGlobalPitch: true, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -12.0f) },
                { "victory_eclipse_shatter", new SfxProfile(AudioBus.BossAndRitual, 1.08f, PrioCritical, 0.000f, 0.004f, 0.02f, tensionPulse: 0.90f, duckMusic: 0.72f, duckLowPrioSfx: 0.35f, ignoreGlobalPitch: true, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -12.0f) },
                { "victory_castle_rumble", new SfxProfile(AudioBus.BossAndRitual, 1.10f, PrioCritical, 0.000f, 0.003f, 0.02f, tensionPulse: 0.85f, duckMusic: 0.78f, duckLowPrioSfx: 0.38f, ignoreGlobalPitch: true, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -12.5f) },
                { "victory_coronation_fanfare", new SfxProfile(AudioBus.BossAndRitual, 1.14f, PrioCritical, 0.000f, 0.002f, 0.02f, tensionPulse: 0.65f, duckMusic: 0.85f, duckLowPrioSfx: 0.42f, ignoreGlobalPitch: true, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -11.5f) },
                { "death", new SfxProfile(AudioBus.BossAndRitual, 1.08f, PrioCritical, 0.000f, 0.008f, 0.02f, duckMusic: 0.90f, duckLowPrioSfx: 0.45f, maxConcurrentKey: 1, spatialMinGain: 0.85f, targetRmsDb: -12.5f) }
            };
        }
    }
}
