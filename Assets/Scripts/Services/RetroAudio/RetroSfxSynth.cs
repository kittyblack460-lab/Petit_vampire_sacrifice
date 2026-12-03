using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale multicouche des SFX coeur du gameplay et v3.
    public static partial class RetroSfxSynth
    {
        // =====================================================================
        // CHARME / CLIN D'OEIL / ECONOMIE
        // =====================================================================

        // Carillon de charme vampirique: harpe/celesta chaude + etincelle FM + souffle soyeux.
        public static AudioClip CreateWooClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.36f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            float[][] patterns =
            {
                new float[] { 659.25f, 830.61f, 987.77f },   // E5 - G#5 - B5
                new float[] { 659.25f, 783.99f, 987.77f },   // E5 - G5 - B5 (doux mineur)
                new float[] { 587.33f, 739.99f, 880.00f }    // D5 - F#5 - A5
            };
            float[] notes = patterns[Mathf.Abs(variant) % patterns.Length];

            for (int n = 0; n < notes.Length; n++)
            {
                float start = n * 0.042f;
                float noteDur = 0.24f - n * 0.02f;
                RetroToneSynth.AddBellNote(
                    data, sr, start, noteDur, notes[n],
                    amp: 0.42f + n * 0.05f,
                    modRatio: 2.0f,
                    modIndex: 1.15f + variant * 0.15f,
                    decayCurve: 2.3f,
                    sparkleNoise: 0.035f,
                    rngSeed: 100 + variant * 17 + n);
            }

            // Doux souffle rose/velours en couche d'air
            var rng = new ProceduralDsp.DeterministicRng(211 + variant * 29);
            var bp = new ProceduralDsp.StateVariableFilter();
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float airEnv = ProceduralDsp.AttackDecayEnv(t, 0.015f, 0.22f, 2.0f);
                float air = bp.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1800f, 3800f, p), 2.4f, sr);
                data[i] += air * airEnv * 0.10f;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.15f, 0.84f, 0.002f, 0.025f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Onde de charme (Clin d'oeil): souffle de soie ascendant + choeur hypnotique + eclat.
        public static AudioClip CreatePulseClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.42f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(307 + variant * 41);
            var airSvf = new ProceduralDsp.StateVariableFilter();
            var bodySvf = new ProceduralDsp.StateVariableFilter();

            float baseShift = variant == 1 ? 1.03f : (variant == 2 ? 0.97f : 1.0f);
            float[] chord = { 261.63f * baseShift, 329.63f * baseShift, 392.00f * baseShift, 493.88f * baseShift, 587.33f * baseShift };
            float[] phases = new float[chord.Length];
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Sous-basse douce qui pulse puis retombe
                float subF = Mathf.Lerp(118f, 72f, p) * baseShift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.012f, 0.24f, 1.8f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.36f;

                // Onde veloutee + harmoniques
                float bodySum = 0f;
                for (int k = 0; k < chord.Length; k++)
                {
                    float det = 1f + (k - 2) * 0.0025f;
                    phases[k] += ProceduralDsp.TwoPi * (chord[k] * det) / sr;
                    bodySum += ProceduralDsp.Triangle(phases[k]) * 0.55f + ProceduralDsp.Sine(phases[k] * 2f) * 0.25f;
                }
                float bodyEnv = ProceduralDsp.AdsrEnv(t, duration, 0.02f, 0.12f, 0.48f, 0.22f);
                float cutoff = Mathf.Lerp(700f, 3400f, Mathf.Sin(Mathf.Min(1f, p * 1.4f) * Mathf.PI * 0.5f));
                float body = bodySvf.ProcessLowPass(bodySum / chord.Length, cutoff, 1.6f, sr) * bodyEnv * 0.62f;

                // Souffle d'onde magnetique balaye
                float whooshEnv = ProceduralDsp.AttackDecayEnv(t, 0.025f, 0.34f, 1.7f);
                float whooshFreq = Mathf.Lerp(520f, 2600f, Mathf.Pow(p, 0.7f));
                float whoosh = airSvf.ProcessBandPass(rng.NextSigned(), whooshFreq, 2.2f, sr) * whooshEnv * 0.42f;

                data[i] = sub + body + whoosh;
            }

            // Eclat cristallin en tete d'onde
            RetroToneSynth.AddBellNote(data, sr, 0.01f, 0.26f, 987.77f * baseShift, 0.28f, 2.0f, 1.2f, 2.6f, 0.03f, 350 + variant);
            ProceduralDsp.ApplyChorus(data, sr, 9f, 2.1f, 3.2f, 0.28f);
            ProceduralDsp.FinalizeBuffer(data, sr, 1.2f, 0.86f, 0.003f, 0.025f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Achat boutique: tintement metallique de piece + arpege clavecin/cloche brillant.
        public static AudioClip CreateBuyClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.38f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Petit clic metallique initial (piece / fermoir de grimoire)
            var rng = new ProceduralDsp.DeterministicRng(419);
            var bp = new ProceduralDsp.StateVariableFilter();
            for (int i = 0; i < Mathf.Min(total, Mathf.RoundToInt(sr * 0.05f)); i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 95f);
                float clink = bp.ProcessBandPass(rng.NextSigned(), 4200f, 4.5f, sr) * 0.45f
                            + Mathf.Sin(ProceduralDsp.TwoPi * 2637f * t) * 0.25f;
                data[i] += clink * env * 0.5f;
            }

            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: 0.008f + n * 0.044f,
                    durationSec: 0.22f,
                    freq: notes[n],
                    amp: 0.36f + n * 0.04f,
                    modRatio: 2.0f,
                    modIndex: 1.4f,
                    decayCurve: 2.5f,
                    sparkleNoise: 0.04f,
                    rngSeed: 430 + n);
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.18f, 0.85f, 0.002f, 0.02f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // =====================================================================
        // DASH & ESQUIVE / BOUCLIER
        // =====================================================================

        // Dash chauve-souris: 3 battements d'ailes organiques + souffle grave + cri nocturne subtil.
        public static AudioClip CreateBatDashClip(string name)
        {
            return CreateBatDashClip(name, 0);
        }

        public static AudioClip CreateBatDashClip(string name, int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.27f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(42 + variant * 131);
            var wingSvf = new ProceduralDsp.StateVariableFilter();
            var airSvf = new ProceduralDsp.StateVariableFilter();

            float pitchMul = variant == 1 ? 1.07f : (variant == 2 ? 0.94f : 1.0f);
            float flapFreq = variant == 1 ? 15.5f : (variant == 2 ? 12.8f : 14.0f);
            float chirpPhase = 0f;
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n1 = rng.NextSigned();
                float n2 = rng.NextSigned();

                // 2-3 battements d'ailes de cuir bien articules (amplitude modulee + filtre balaye)
                float flapWave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ProceduralDsp.TwoPi * flapFreq * t + 0.35f)), 1.6f);
                float wingEnv = ProceduralDsp.AttackDecayEnv(t, 0.008f, duration, 1.35f) * (0.28f + 0.72f * flapWave);
                float wingFc = Mathf.Lerp(620f, 240f, p) * (0.8f + 0.55f * flapWave);
                float wingLeather = wingSvf.ProcessBandPass(n1, wingFc, 1.4f, sr) * wingEnv * 1.15f;

                // Sillage d'ombre aerien (haute frequence soyeuse)
                float trailEnv = ProceduralDsp.AttackDecayEnv(t, 0.012f, duration, 1.8f);
                float trail = airSvf.ProcessBandPass(n2, Mathf.Lerp(2600f, 950f, p), 1.7f, sr) * trailEnv * 0.42f;

                // Impact d'air grave au decollage
                float subF = Mathf.Lerp(145f, 52f, Mathf.Pow(p, 0.65f)) * pitchMul;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.11f, 2.2f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.44f;

                // Bref cri/ultrason stylise de chauve-souris (fin et organique, pas un bip brut)
                float chirpF = (Mathf.Lerp(1750f, 760f, Mathf.Pow(p, 0.75f)) + Mathf.Sin(p * 34f) * 85f) * pitchMul;
                chirpPhase += ProceduralDsp.TwoPi * chirpF / sr;
                float chirpEnv = ProceduralDsp.AttackDecayEnv(t, 0.005f, 0.14f, 2.4f);
                float chirp = (ProceduralDsp.Sine(chirpPhase) * 0.7f + ProceduralDsp.Triangle(chirpPhase * 1.5f) * 0.3f) * chirpEnv * 0.22f;

                data[i] = wingLeather + trail + sub + chirp;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.35f, 0.88f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Esquive parfaite: etincelle metallique de parade + carillon ascendant cristallin + sub rapide.
        public static AudioClip CreatePerfectDodgeClip(string name)
        {
            return CreatePerfectDodgeClip(name, 0);
        }

        public static AudioClip CreatePerfectDodgeClip(string name, int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.32f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(523 + variant * 19);
            var sparkSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Etincelle d'argent (deflexion nette)
                if (t < 0.075f)
                {
                    float sEnv = Mathf.Exp(-t * 62f);
                    float spark = sparkSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(5400f, 2200f, t / 0.075f), 3.6f, sr);
                    data[i] += spark * sEnv * 0.65f;
                }

                // Impulsion grave de dilatation temporelle
                float sf = Mathf.Lerp(210f, 75f, p);
                subPhase += ProceduralDsp.TwoPi * sf / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.13f, 2.1f);
                data[i] += ProceduralDsp.Sine(subPhase) * subEnv * 0.38f;
            }

            float shift = variant == 1 ? 1.0595f : 1.0f;
            float[] notes = { 880f * shift, 1318.51f * shift, 1760f * shift };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.036f,
                    durationSec: 0.22f,
                    freq: notes[n],
                    amp: 0.36f + n * 0.05f,
                    modRatio: 2.5f,
                    modIndex: 1.8f,
                    decayCurve: 2.6f,
                    sparkleNoise: 0.05f,
                    rngSeed: 550 + variant * 7 + n);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.18f, 0.52f, 0.32f, 0.24f, 10f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.25f, 0.88f, 0.002f, 0.025f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Bris du bouclier de sang: eclats de cristal/verre + onde de choc grave + dissipation magique.
        public static AudioClip CreateShieldBreakClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.44f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(1337);
            var shatterSvf = new ProceduralDsp.StateVariableFilter();
            var lowSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Onde de choc grave defensive
                float f = Mathf.Lerp(260f, 44f, Mathf.Pow(p, 0.55f));
                subPhase += ProceduralDsp.TwoPi * f / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.36f, 1.8f);
                float bass = lowSvf.ProcessLowPass(
                    ProceduralDsp.Sine(subPhase) * 0.72f + ProceduralDsp.SoftPulse(subPhase, 0.45f, 3.0f) * 0.28f,
                    Mathf.Lerp(900f, 140f, p), 1.4f, sr) * subEnv * 0.75f;

                // Bruit de bris haute frequence
                float crackEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.26f, 2.4f);
                float crack = shatterSvf.ProcessHighPass(rng.NextSigned(), Mathf.Lerp(1600f, 4200f, p), 1.8f, sr) * crackEnv * 0.62f;

                data[i] = bass + crack;
            }

            // Plusieurs eclats cristallins decales (verre cramoisi qui vole en morceaux)
            float[] shardFreqs = { 2349f, 3136f, 1865f, 2793f, 3951f, 1480f };
            float[] shardTimes = { 0.002f, 0.018f, 0.038f, 0.062f, 0.095f, 0.125f };
            for (int s = 0; s < shardFreqs.Length; s++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr, shardTimes[s], 0.14f, shardFreqs[s],
                    amp: 0.26f * (1f - s * 0.1f),
                    modRatio: 2.756f,
                    modIndex: 2.6f,
                    decayCurve: 3.4f,
                    sparkleNoise: 0.08f,
                    rngSeed: 1400 + s);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.26f, 0.58f, 0.38f, 0.28f, 12f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.4f, 0.90f, 0.002f, 0.03f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
