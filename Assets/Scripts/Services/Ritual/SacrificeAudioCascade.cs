using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public readonly struct SacrificeCascadeEvent
    {
        public readonly float TimeSec;
        public readonly int ScaleIndex;        // 0..28 dans RetroSacrificeCascadeSfxSynth.BaroqueDmMidi
        public readonly float Volume;
        public readonly float PanOffsetWorldX;
        public readonly bool IsMilestone;
        public readonly int BellVariantIndex;  // -1 si aucune cloche, sinon 0..4 (A3, D4, A4, D5, F5)
        public readonly int OctaveSupportIdx;  // -1 si aucun soutien, sinon 0..28
        public readonly bool IsGrandFinal;

        public SacrificeCascadeEvent(
            float timeSec,
            int scaleIndex,
            float volume,
            float panOffsetWorldX,
            bool isMilestone,
            int bellVariantIndex,
            int octaveSupportIdx,
            bool isGrandFinal)
        {
            TimeSec = timeSec;
            ScaleIndex = scaleIndex;
            Volume = volume;
            PanOffsetWorldX = panOffsetWorldX;
            IsMilestone = isMilestone;
            BellVariantIndex = bellVariantIndex;
            OctaveSupportIdx = octaveSupportIdx;
            IsGrandFinal = isGrandFinal;
        }
    }

    public sealed class SacrificeCascadePlan
    {
        public readonly List<SacrificeCascadeEvent> Events;
        public readonly float ClimaxTimeSec;

        public SacrificeCascadePlan(List<SacrificeCascadeEvent> events, float climaxTimeSec)
        {
            Events = events;
            ClimaxTimeSec = climaxTimeSec;
        }
    }

    /// <summary>
    /// Planificateur de cascade acoustique au clavecin baroque (GRAVE D2 -> AIGU D6)
    /// utilisant exclusivement les 29 notes natives et 5 cloches de bronze natives (pitch = 1.0).
    /// </summary>
    public static class SacrificeAudioCascade
    {
        public const string PrefKey = "cc_flag_sacrifice_dopamine_audio";
        private const float FirstGirlArrivalSec = 0.20f;

        // Indices dans BaroqueDmMidi (0=D2, 4=A2, 7=D3, 9=F3, 11=A3, 14=D4, 21=D5, 25=A5, 28=D6)
        private static readonly int[] Small5Indices = { 0, 4, 7, 9, 11 };                 // D2 -> A2 -> D3 -> F3 -> A3
        private static readonly int[] TenPackIndices = { 0, 2, 3, 4, 6, 7, 9, 10, 11, 14 }; // D2 -> D4 (10 notes)

        private static bool _initialized;
        private static bool _enabled = true;

        public static bool Enabled
        {
            get
            {
                if (!_initialized) Initialize();
                return _enabled;
            }
        }

        public static void Initialize()
        {
            _enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
            _initialized = true;
        }

        public static void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            _initialized = true;
            PlayerPrefs.SetInt(PrefKey, _enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool Toggle()
        {
            SetEnabled(!Enabled);
            return _enabled;
        }

        public static float GetGhostArrivalTime(int ghostIndex, int totalGhosts, SacrificeCascadePlan plan)
        {
            if (plan == null || plan.Events == null || plan.Events.Count == 0)
                return 0.85f;

            int evCount = plan.Events.Count;
            if (totalGhosts <= 1)
                return plan.Events[evCount - 1].TimeSec;

            if (totalGhosts == evCount)
                return plan.Events[Mathf.Clamp(ghostIndex, 0, evCount - 1)].TimeSec;

            float frac = Mathf.Clamp01(ghostIndex / (float)(totalGhosts - 1));
            int mapped = Mathf.Clamp(Mathf.RoundToInt(frac * (evCount - 1)), 0, evCount - 1);
            return plan.Events[mapped].TimeSec;
        }

        public static SacrificeCascadePlan BuildPlan(int sacrificedCount)
        {
            int count = Mathf.Max(1, sacrificedCount);
            if (count == 1) return BuildSingleGirlPlan();
            if (count <= 5) return BuildSmallPlan(count);
            if (count <= 15) return BuildTenBandPlan(count);
            if (count <= 45) return BuildThirtyBandPlan(count);
            if (count < 200) return BuildHundredBandPlan(count);
            return BuildFiveHundredBandPlan(count);
        }

        private static SacrificeCascadePlan BuildSingleGirlPlan()
        {
            var events = new List<SacrificeCascadeEvent>(1)
            {
                new SacrificeCascadeEvent(0.24f, 7, 0.94f, 0f, false, -1, -1, false) // D3 chaleureux
            };
            return new SacrificeCascadePlan(events, 0.56f);
        }

        // 2..5 filles : notes de clavecin graves -> medium parfaitement comptables (D2 -> A3)
        private static SacrificeCascadePlan BuildSmallPlan(int count)
        {
            var events = new List<SacrificeCascadeEvent>(count);
            float t = FirstGirlArrivalSec;
            for (int i = 0; i < count; i++)
            {
                float frac = count > 1 ? i / (float)(count - 1) : 1f;
                int scaleIdx = Small5Indices[Mathf.Clamp(i, 0, Small5Indices.Length - 1)];
                float vol = Mathf.Lerp(0.86f, 1.04f, frac);
                float pan = Mathf.Lerp(-2.6f, 2.6f, frac);
                events.Add(new SacrificeCascadeEvent(t, scaleIdx, vol, pan, i == count - 1, -1, -1, false));
                if (i < count - 1)
                    t += Mathf.Lerp(0.124f, 0.098f, frac);
            }
            return new SacrificeCascadePlan(events, t + 0.130f);
        }

        // 6..15 filles : 1 note par fille en phrase baroque (5 + 5...), D2 -> D4/F4 + cloche bronze a 10+
        private static SacrificeCascadePlan BuildTenBandPlan(int count)
        {
            var events = new List<SacrificeCascadeEvent>(count);
            float t = FirstGirlArrivalSec;
            for (int i = 0; i < count; i++)
            {
                float frac = i / (float)(count - 1);
                bool isHalf = (i == 4) || (count > 10 && i == 9);
                bool isLast = i == count - 1;

                int scaleIdx = count <= 10
                    ? TenPackIndices[Mathf.Clamp(i, 0, TenPackIndices.Length - 1)]
                    : Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0f, 16f, frac)), 0, 28);

                float vol = Mathf.Lerp(0.84f, 1.06f, frac) * (isLast ? 1.06f : 1f);
                float pan = Mathf.Sin(i * 1.1f) * 3.0f;
                int bellIdx = (isLast && count >= 10) ? 3 : -1; // D5 clair
                int octLow = (isLast && count >= 10) ? Mathf.Max(0, scaleIdx - 7) : -1;

                events.Add(new SacrificeCascadeEvent(t, scaleIdx, vol, pan, isLast || (count > 10 && i == 9), bellIdx, octLow, false));
                if (!isLast)
                {
                    float step = Mathf.Lerp(0.092f, 0.066f, frac);
                    t += step + (isHalf ? 0.032f : 0f);
                }
            }
            return new SacrificeCascadePlan(events, t + 0.120f);
        }

        // 16..45 filles (dont 30) : 3 vagues montantes de 10 (D2 -> D5) avec cloche de bronze a chaque dizaine
        private static SacrificeCascadePlan BuildThirtyBandPlan(int count)
        {
            int totalNotes = Mathf.Clamp(count, 16, 36);
            const int waveCount = 3;
            int[] waveBase = { 0, 5, 11 }; // D2..F3 | A2..C4 | F3..D5
            int[] waveBell = { 1, 2, 3 };  // D4 -> A4 -> D5

            var events = new List<SacrificeCascadeEvent>(totalNotes);
            float t = FirstGirlArrivalSec;

            for (int globalIdx = 0; globalIdx < totalNotes; globalIdx++)
            {
                float frac = globalIdx / (float)(totalNotes - 1);
                int wave = Mathf.Min(waveCount - 1, (globalIdx * waveCount) / totalNotes);
                int nextWave = globalIdx + 1 < totalNotes ? Mathf.Min(waveCount - 1, ((globalIdx + 1) * waveCount) / totalNotes) : waveCount;
                bool isWaveEnd = nextWave != wave;
                int waveStartIdx = (wave * totalNotes) / waveCount;
                int localIdx = globalIdx - waveStartIdx;

                int scaleIdx = (isWaveEnd && wave == 2) ? 21 : Mathf.Clamp(waveBase[wave] + localIdx, 0, 28);
                float vol = Mathf.Lerp(0.84f, 1.08f, frac) * (isWaveEnd ? 1.08f : 1f);
                float pan = Mathf.Sin(globalIdx * 0.9f) * Mathf.Lerp(2.4f, 4.4f, frac);
                int bellIdx = isWaveEnd ? waveBell[wave] : -1;
                int octLow = isWaveEnd ? Mathf.Max(0, scaleIdx - 7) : -1;

                events.Add(new SacrificeCascadeEvent(t, scaleIdx, vol, pan, isWaveEnd, bellIdx, octLow, false));
                if (globalIdx < totalNotes - 1)
                {
                    float step = Mathf.Lerp(0.054f, 0.036f, frac);
                    t += step + (isWaveEnd ? 0.048f : 0f);
                }
            }

            return new SacrificeCascadePlan(events, t + 0.110f);
        }

        // 46..199 filles (dont 100) : 50 pincements regroupes en 10 dizaines montantes (D2 -> A5)
        private static SacrificeCascadePlan BuildHundredBandPlan(int count)
        {
            const int tens = 10;
            const int perTen = 5;
            const int totalNotes = tens * perTen;
            var events = new List<SacrificeCascadeEvent>(totalNotes);
            float t = FirstGirlArrivalSec;

            for (int ten = 0; ten < tens; ten++)
            {
                float tenFrac = ten / (float)(tens - 1);
                int baseIdx = Mathf.RoundToInt(Mathf.Lerp(0f, 21f, tenFrac));

                for (int j = 0; j < perTen; j++)
                {
                    int globalIdx = ten * perTen + j;
                    float frac = globalIdx / (float)(totalNotes - 1);
                    bool isTenEnd = j == perTen - 1;
                    bool isFifty = ten == 4 && isTenEnd;
                    bool isHundred = ten == 9 && isTenEnd;

                    int scaleIdx = Mathf.Clamp(baseIdx + j, 0, 25); // plafond A5 (880 Hz)
                    float vol = Mathf.Lerp(0.82f, 1.10f, frac) * (isTenEnd ? 1.08f : 0.95f);
                    float pan = Mathf.Sin(globalIdx * 0.95f) * Mathf.Lerp(2.6f, 5.0f, frac);

                    int bellIdx = isTenEnd ? Mathf.Clamp(ten / 2, 0, 4) : -1;
                    int octLow = (isFifty || isHundred) ? Mathf.Max(0, scaleIdx - 7) : -1;

                    events.Add(new SacrificeCascadeEvent(t, scaleIdx, vol, pan, isTenEnd, bellIdx, octLow, isHundred));
                    if (globalIdx < totalNotes - 1)
                    {
                        float step = Mathf.Lerp(0.050f, 0.030f, frac);
                        t += step + (isFifty ? 0.056f : (isTenEnd ? 0.030f : 0f));
                    }
                }
            }

            return new SacrificeCascadePlan(events, t + 0.120f);
        }

        // 200+ filles (dont 500) : 5 grandes vagues centenaires (D2 -> D6, 75 pincements virtuoses)
        private static SacrificeCascadePlan BuildFiveHundredBandPlan(int count)
        {
            const int centuries = 5;
            const int perCentury = 15;
            const int totalNotes = centuries * perCentury;
            int[] centuryBase = { 0, 4, 7, 11, 16 }; // D2 -> A2 -> D3 -> A3 -> F4 -> D6

            var events = new List<SacrificeCascadeEvent>(totalNotes);
            float t = FirstGirlArrivalSec;

            for (int cent = 0; cent < centuries; cent++)
            {
                for (int i = 0; i < perCentury; i++)
                {
                    int globalIdx = cent * perCentury + i;
                    float frac = globalIdx / (float)(totalNotes - 1);
                    bool isCentEnd = i == perCentury - 1;
                    bool isFinal = cent == centuries - 1 && isCentEnd;

                    int pat = i < 5 ? i : (i < 10 ? i - 1 : i - 2);
                    int scaleIdx = Mathf.Clamp(centuryBase[cent] + pat, 0, 28);
                    float vol = Mathf.Lerp(0.84f, 1.12f, frac) * (isCentEnd ? 1.10f : 0.95f);
                    float pan = Mathf.Sin(globalIdx * 0.85f) * Mathf.Lerp(2.8f, 5.4f, frac);

                    int bellIdx = isCentEnd ? Mathf.Clamp(cent, 0, 4) : -1;
                    int octLow = isCentEnd ? Mathf.Max(0, scaleIdx - 7) : -1;

                    events.Add(new SacrificeCascadeEvent(t, scaleIdx, vol, pan, isCentEnd, bellIdx, octLow, isFinal));
                    if (globalIdx < totalNotes - 1)
                    {
                        float step = Mathf.Lerp(0.046f, 0.025f, frac);
                        t += step + (isCentEnd ? (cent == 3 ? 0.066f : 0.054f) : 0f);
                    }
                }
            }

            return new SacrificeCascadePlan(events, t + 0.130f);
        }
    }
}
