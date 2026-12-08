using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Cascade sonore ascendante de sacrifice ("shoot de dopamine auditif").
    /// Derriere un flag activable/desactivable dans Pause -> Options -> Audio.
    /// Plus le nombre de fideles sacrifiees est eleve, plus la cascade comporte de notes
    /// et plus elle grimpe dans l'aigu sur la gamme gothique de Re (D4 -> D7) jusqu'au climax.
    /// </summary>
    public static class SacrificeAudioCascade
    {
        public const string PrefKey = "cc_flag_sacrifice_dopamine_audio";

        // Petites meutes (1..5): pentatonique Re mineur tres musicale
        private static readonly float[] SmallPackSemitones = { 0f, 3f, 5f, 7f, 10f };

        // Grandes meutes (6..30+): gamme Re dorien gothique sur 3 octaves (D4 = 0 -> D7 = +36)
        private static readonly float[] FullScaleSemitones =
        {
            0f, 2f, 3f, 5f, 7f, 9f, 10f,
            12f, 14f, 15f, 17f, 19f, 21f, 22f,
            24f, 26f, 27f, 29f, 31f, 33f, 34f,
            36f
        };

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

        /// <summary>
        /// Nombre de carillons distincts joues avant le climax (0.78s).
        /// 1 a 10 fideles = 1 note par fille, puis densification fluide plafonnee a 22 notes
        /// pour rester ultra-lisible et cristallin meme sur 30-50+ fideles.
        /// </summary>
        public static int GetTickCount(int sacrificedCount)
        {
            int count = Mathf.Max(1, sacrificedCount);
            if (count <= 10) return count;
            if (count <= 20) return 10 + Mathf.RoundToInt((count - 10) * 0.70f); // 11..17
            return Mathf.Min(22, 17 + Mathf.RoundToInt((count - 20) * 0.50f));   // 18..22
        }

        /// <summary>
        /// Instant exact (en secondes depuis le debut du rituel) du carillon d'index tickIndex.
        /// Courbe accelerando legere qui converge juste avant le climax a 0.78s.
        /// </summary>
        public static float GetTickTimeSec(int tickIndex, int totalTicks)
        {
            if (totalTicks <= 1) return 0.18f;

            float frac = Mathf.Clamp01(tickIndex / (float)(totalTicks - 1));
            float startSec = 0.065f;
            float endSec = Mathf.Lerp(0.46f, 0.735f, Mathf.Clamp01((totalTicks - 2) / 14f));
            // Exposant < 1 => intervalles plus rapproches a l'approche du climax (accelerando)
            float curved = Mathf.Pow(frac, 0.84f);
            return Mathf.Lerp(startSec, endSec, curved);
        }

        /// <summary>
        /// Calcule le clip de registre optimal, le multiplicateur de pitch exact, le volume
        /// et le leger decalage stereo pour le carillon tickIndex.
        /// </summary>
        public static void EvaluateTick(
            int tickIndex,
            int totalTicks,
            int sacrificedCount,
            out string sfxKey,
            out float pitchMultiplier,
            out float volumeScale,
            out float stereoOffsetWorldX)
        {
            int safeTotal = Mathf.Max(1, totalTicks);
            int safeIdx = Mathf.Clamp(tickIndex, 0, safeTotal - 1);
            int safeCount = Mathf.Max(1, sacrificedCount);

            float progress = safeTotal > 1 ? safeIdx / (float)(safeTotal - 1) : 0f;
            float semitones = ComputeSemitones(safeIdx, safeTotal, safeCount, progress);

            // Bascule transparente entre les 3 registres natifs (D4 / D5 / D6)
            // pour garder pitchMultiplier dans [1.0, 2.0] et eviter tout effet metallique/chipmunk.
            if (semitones < 12f)
            {
                sfxKey = "sacrifice_chime_low";
                pitchMultiplier = Mathf.Pow(2f, semitones / 12f);
            }
            else if (semitones < 24f)
            {
                sfxKey = "sacrifice_chime_mid";
                pitchMultiplier = Mathf.Pow(2f, (semitones - 12f) / 12f);
            }
            else
            {
                sfxKey = "sacrifice_chime_high";
                pitchMultiplier = Mathf.Pow(2f, Mathf.Min(14f, semitones - 24f) / 12f);
            }

            // Crescendo progressif + accent brillant sur la derniere note avant l'explosion
            float countPresence = Mathf.Lerp(0.92f, 1.06f, Mathf.Clamp01((safeCount - 1) / 24f));
            float curveVol = Mathf.Lerp(0.76f, 1.02f, progress);
            float finalAccent = (safeTotal >= 2 && safeIdx == safeTotal - 1) ? 1.10f : 1.0f;
            volumeScale = Mathf.Clamp(curveVol * countPresence * finalAccent, 0.65f, 1.18f);

            // Leger tournoiement stereo gauche/droite qui accompagne la spirale des fideles
            float swirlAmp = Mathf.Lerp(1.6f, 4.2f, progress);
            stereoOffsetWorldX = safeTotal <= 1 ? 0f : Mathf.Sin((safeIdx + 1) * 1.65f) * swirlAmp;
        }

        private static float ComputeSemitones(int tickIndex, int totalTicks, int sacrificedCount, float progress)
        {
            if (sacrificedCount == 3)
            {
                // Triade mineure franche (D4 - F4 - A4)
                return tickIndex == 0 ? 0f : (tickIndex == 1 ? 3f : 7f);
            }

            if (sacrificedCount <= 5)
            {
                int idx = Mathf.Clamp(tickIndex, 0, SmallPackSemitones.Length - 1);
                return SmallPackSemitones[idx];
            }

            int maxScaleIdx;
            if (sacrificedCount <= 10)
            {
                // 6 -> D5 (+12), 8 -> F5 (+15), 10 -> A5 (+19)
                maxScaleIdx = Mathf.Clamp(sacrificedCount + 1, 7, 11);
            }
            else if (sacrificedCount <= 20)
            {
                // 11..20 -> monte jusqu'a G6/A6 (+29..+31)
                maxScaleIdx = Mathf.Clamp(11 + Mathf.RoundToInt((sacrificedCount - 10) * 0.70f), 12, 18);
            }
            else
            {
                // 21..30+ -> grimpe jusqu'au sommet D7 (+36)
                maxScaleIdx = Mathf.Clamp(18 + Mathf.RoundToInt((sacrificedCount - 20) * 0.35f), 18, FullScaleSemitones.Length - 1);
            }

            int scaleIdx = Mathf.Clamp(Mathf.RoundToInt(progress * maxScaleIdx), 0, FullScaleSemitones.Length - 1);
            // Garantit une montee strictement croissante d'une note a la suivante
            int minMonotonicIdx = Mathf.Min(scaleIdx < tickIndex ? tickIndex : scaleIdx, FullScaleSemitones.Length - 1);
            float semitones = FullScaleSemitones[minMonotonicIdx];

            // Bonus d'euphorie pour les meutes monumentales (>30 fideles), plafonne a E7 (+38)
            if (sacrificedCount > 30 && progress > 0.75f)
            {
                float overBonus = Mathf.Min(2.0f, (sacrificedCount - 30) * 0.12f);
                float tailT = Mathf.Clamp01((progress - 0.75f) / 0.25f);
                semitones = Mathf.Min(38f, semitones + overBonus * tailT);
            }

            return semitones;
        }
    }
}
