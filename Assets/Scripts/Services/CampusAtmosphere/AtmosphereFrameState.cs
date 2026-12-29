using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Snapshot immuable transmis par frame a CampusAtmosphereController pour synchroniser
    /// meteo gothique, rayons lunaires et ambiance visuelle sans couplage circulaire.
    /// </summary>
    public readonly struct AtmosphereFrameState
    {
        public readonly int NightPhase;
        public readonly bool InquisitionRaidActive;
        public readonly bool BloodMoonActive;
        public readonly bool EternalNightActive;
        public readonly float BloodGoalProgress01;
        public readonly float MorganaProximity01;
        public readonly bool MorganaDuelActive;
        public readonly string MapId;
        public readonly bool InMenuSlowMo;
        /// <summary>Ecran titre, demos, fin de partie : l'image d'origine, sans la mise en scene de la nuit.</summary>
        public readonly bool Scripted;

        public AtmosphereFrameState(
            int nightPhase,
            bool inquisitionRaidActive,
            bool bloodMoonActive,
            bool eternalNightActive,
            float bloodGoalProgress01,
            float morganaProximity01,
            bool morganaDuelActive,
            string mapId,
            bool inMenuSlowMo,
            bool scripted = false)
        {
            NightPhase = Mathf.Clamp(nightPhase, 0, 3);
            InquisitionRaidActive = inquisitionRaidActive;
            BloodMoonActive = bloodMoonActive;
            EternalNightActive = eternalNightActive;
            BloodGoalProgress01 = Mathf.Clamp01(bloodGoalProgress01);
            MorganaProximity01 = Mathf.Clamp01(morganaProximity01);
            MorganaDuelActive = morganaDuelActive;
            MapId = string.IsNullOrEmpty(mapId) ? "classic" : mapId;
            InMenuSlowMo = inMenuSlowMo;
            Scripted = scripted;
        }

        public static AtmosphereFrameState FromLegacy(bool bloodMoonActive)
        {
            return new AtmosphereFrameState(
                nightPhase: 0,
                inquisitionRaidActive: false,
                bloodMoonActive: bloodMoonActive,
                eternalNightActive: false,
                bloodGoalProgress01: 0f,
                morganaProximity01: 0f,
                morganaDuelActive: false,
                mapId: "classic",
                inMenuSlowMo: false,
                scripted: true);
        }
    }
}
