using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class AtmosphereLimits
    {
        public const int MaxSakuraPetals = 44;
        public const int MaxBrazierEmbers = 28;
        public const int MaxMistWisps = 12;
        public const int MaxTransientParticles = 190;
        public const int MaxAfterimages = 28;
        public const int MaxRings = 28;
        public const int MaxSoulWisps = 32;
        public const int MaxCueFx = 32;
        public const int MaxPoolSize = 320;
        public const int MaxRainDrops = 96;
        public const int MaxGroundSplashes = 56;
        public const int MaxPuddleRipples = 28;

        // Map v2 : un seul appel de dessin par ligne, quel que soit le nombre
        public const int MaxRainDropsV2 = 560;
        public const int MaxSplashesV2 = 120;
        public const int MaxBloodStains = 64;
        public const int MaxRipplesV2 = 40;
        public const int MaxMoonRays = 22;       // fixes et derivants
        public const int DriftingMoonRays = 5;
        public const int MoonDustPerRay = 6;
        public const int MaxMoths = 16;
        public const int MaxWaterGlints = 24;
    }
}
