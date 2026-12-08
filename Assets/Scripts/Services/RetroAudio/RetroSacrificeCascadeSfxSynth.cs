using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des carillons ascendants de sacrifice ("cascade dopamine"):
    // 3 registres natifs en Re mineur (D4 / D5 / D6) pour monter sur 3 octaves sans artefact de pitch-shift.
    public static class RetroSacrificeCascadeSfxSynth
    {
        private const float FreqD4 = 293.66f;
        private const float FreqD5 = 587.33f;
        private const float FreqD6 = 1174.66f;

        // Registre bas (D4 = 293.66 Hz, couvre 0..+11 demi-tons):
        // attaque "goutte / pop" veloutee + celesta/rubis chaleureux + leger halo cathedrale.
        public static AudioClip CreateSacrificeChimeLowClip(string name, int variant = 0)
        {
            return CreateRegisterChimeClip(
                name,
                baseFreq: FreqD4,
                duration: 0.21f,
                reverbTail: 0.12f,
                popStartMul: 0.72f,
                popEndMul: 1.95f,
                popAmp: 0.34f,
                bellAmp: 0.54f,
                octaveHarmAmp: 0.20f,
                subWarmthAmp: 0.14f,
                modIndex: 1.25f,
                sparkleAmp: 0.045f,
                seed: 6101 + (variant & 1) * 47,
                variant: variant & 1);
        }

        // Registre medium (D5 = 587.33 Hz, couvre +12..+23 demi-tons):
        // eclat cristallin plus vif + harpe/celesta brillante + scintillation harmonique.
        public static AudioClip CreateSacrificeChimeMidClip(string name, int variant = 0)
        {
            return CreateRegisterChimeClip(
                name,
                baseFreq: FreqD5,
                duration: 0.19f,
                reverbTail: 0.13f,
                popStartMul: 0.78f,
                popEndMul: 2.05f,
                popAmp: 0.30f,
                bellAmp: 0.56f,
                octaveHarmAmp: 0.24f,
                subWarmthAmp: 0.16f,
                modIndex: 1.10f,
                sparkleAmp: 0.055f,
                seed: 6203 + (variant & 1) * 53,
                variant: variant & 1);
        }

        // Registre aigu (D6 = 1174.66 Hz, couvre +24..+36 demi-tons):
        // cristal pur et lumineux (harmoniques douces sans agressivite) + soutien sous-octave chaleureux.
        public static AudioClip CreateSacrificeChimeHighClip(string name, int variant = 0)
        {
            return CreateRegisterChimeClip(
                name,
                baseFreq: FreqD6,
                duration: 0.18f,
                reverbTail: 0.14f,
                popStartMul: 0.82f,
                popEndMul: 1.65f,
                popAmp: 0.24f,
                bellAmp: 0.54f,
                octaveHarmAmp: 0.12f,
                subWarmthAmp: 0.24f,
                modIndex: 0.78f,
                sparkleAmp: 0.040f,
                seed: 6307 + (variant & 1) * 59,
                variant: variant & 1);
        }

        private static AudioClip CreateRegisterChimeClip(
            string name,
            float baseFreq,
            float duration,
            float reverbTail,
            float popStartMul,
            float popEndMul,
            float popAmp,
            float bellAmp,
            float octaveHarmAmp,
            float subWarmthAmp,
            float modIndex,
            float sparkleAmp,
            int seed,
            int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            int total = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(seed);
            var shimmerSvf = new ProceduralDsp.StateVariableFilter();

            // Micro-variation de timbre entre variantes 0 et 1 tout en gardant la justesse exacte
            float detune = variant == 1 ? 1.0028f : 0.9978f;
            float popPhase = 0f;
            float subPhase = 0f;
            float octPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // 1. Transitoire "pop / goutte d'ame" ascendant (0..22ms) -> retour tactile addictif
                float pop = 0f;
                if (t < 0.026f)
                {
                    float pt = t / 0.026f;
                    float popF = Mathf.Lerp(baseFreq * popStartMul, baseFreq * popEndMul, Mathf.Pow(pt, 0.58f));
                    popPhase += ProceduralDsp.TwoPi * popF / sr;
                    float popEnv = ProceduralDsp.AttackDecayEnv(t, 0.0018f, 0.026f, 2.3f);
                    pop = ProceduralDsp.Sine(popPhase) * popEnv * popAmp;
                }

                // 2. Corps sous-octave veloute pour garder de la rondeur meme dans l'aigu
                float subF = baseFreq * 0.5f * detune;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, duration * 0.82f, 2.2f);
                float sub = (ProceduralDsp.Sine(subPhase) * 0.78f + ProceduralDsp.Triangle(subPhase) * 0.22f) * subEnv * subWarmthAmp;

                // 3. Eclat d'octave superieure doux (plafonne loin de Nyquist pour zero dureté)
                float oct = 0f;
                float octF = baseFreq * 2.0f;
                if (octF < sr * 0.22f)
                {
                    octPhase += ProceduralDsp.TwoPi * octF / sr;
                    float octEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, duration * 0.55f, 2.8f);
                    oct = ProceduralDsp.Sine(octPhase) * octEnv * octaveHarmAmp;
                }

                // 4. Fine etincelle d'air cristallin a l'attaque
                float air = 0f;
                if (t < 0.045f)
                {
                    float airEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.045f, 2.6f);
                    float airFc = Mathf.Clamp(baseFreq * 3.2f, 1600f, 5400f);
                    air = shimmerSvf.ProcessBandPass(rng.NextSigned(), airFc, 3.4f, sr) * airEnv * sparkleAmp * 1.6f;
                }

                data[i] = pop + sub + oct + air;
            }

            // 5. Note principale de cloche/celesta FM accordee avec precision sur la fondamentale du registre
            RetroToneSynth.AddBellNote(
                data,
                sr,
                startSec: 0.002f,
                durationSec: duration - 0.004f,
                freq: baseFreq,
                amp: bellAmp,
                modRatio: 2.0f,
                modIndex: modIndex + variant * 0.08f,
                decayCurve: 2.35f,
                sparkleNoise: sparkleAmp,
                rngSeed: seed + 17);

            // Micro-quinte harmonique legere a l'attaque pour la richesse gothique
            float fifthF = baseFreq * 1.4983f;
            if (fifthF < sr * 0.26f)
            {
                RetroToneSynth.AddBellNote(
                    data,
                    sr,
                    startSec: 0.005f,
                    durationSec: duration * 0.65f,
                    freq: fifthF,
                    amp: bellAmp * 0.22f,
                    modRatio: 2.0f,
                    modIndex: 0.65f,
                    decayCurve: 2.9f,
                    sparkleNoise: 0.01f,
                    rngSeed: seed + 31);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, reverbTail, 0.54f, 0.42f, 0.24f, 10f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.14f, 0.85f, 0.0025f, 0.026f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
