using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale multicouche des SFX coeur du gameplay et v3.
    public static class RetroSfxSynth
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

        // =====================================================================
        // RITUELS / SACRIFICE / LUNE DE SANG / MORT
        // =====================================================================

        // Debut du sacrifice (~0.74s): vortex occulte ascendant + choeur gothique formant + battement.
        public static AudioClip CreateSacrificeStartClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.74f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(601);
            var windSvf = new ProceduralDsp.StateVariableFilter();
            var f1Svf = new ProceduralDsp.StateVariableFilter();
            var f2Svf = new ProceduralDsp.StateVariableFilter();

            float pSub = 0f, pChoir1 = 0f, pChoir2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Ascension de hauteur exponentielle vers le climax
                float fBase = 73.42f * Mathf.Pow(2.85f, p * p); // D2 montant vers ~A3
                pSub += ProceduralDsp.TwoPi * fBase / sr;
                pChoir1 += ProceduralDsp.TwoPi * (fBase * 2.0f) / sr;
                pChoir2 += ProceduralDsp.TwoPi * (fBase * 2.996f) / sr; // quinte gothique

                float swell = Mathf.Pow(p, 0.7f) * ProceduralDsp.AdsrEnv(t, duration, 0.06f, 0.05f, 1.0f, 0.07f);
                float pulse = 0.78f + 0.22f * Mathf.Sin(ProceduralDsp.TwoPi * Mathf.Lerp(4f, 11f, p) * t);

                float sub = ProceduralDsp.Sine(pSub) * 0.48f * swell * pulse;

                // Voix de choeur filtre par 2 formants ("oo" -> "ah")
                float rawChoir = ProceduralDsp.WarmSaw(pChoir1) * 0.55f + ProceduralDsp.GothicOrgan(pChoir2) * 0.45f;
                float form1 = f1Svf.ProcessBandPass(rawChoir, Mathf.Lerp(340f, 760f, p), 3.4f, sr);
                float form2 = f2Svf.ProcessBandPass(rawChoir, Mathf.Lerp(780f, 1480f, p), 4.0f, sr);
                float choir = (form1 + form2 * 0.75f) * swell * 0.62f;

                // Tourbillon de vent occulte
                float windFc = Mathf.Lerp(300f, 2200f, p * p);
                float wind = windSvf.ProcessBandPass(rng.NextSigned(), windFc, 2.6f, sr) * swell * 0.34f;

                data[i] = sub + choir + wind;
            }

            ProceduralDsp.ApplyChorus(data, sr, 12f, 2.8f, 2.2f, 0.32f);
            ProceduralDsp.FinalizeBuffer(data, sr, 1.3f, 0.84f, 0.01f, 0.03f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Climax du sacrifice: morsure nette + boom sous-basse + cloche/orgue gothique en Re mineur + reverb.
        public static AudioClip CreateSacrificeBoomClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.56f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(666 + variant * 53);
            var biteSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Grosse chute de sous-basse viscero-rituelle (125Hz -> 38Hz)
                float subF = 38f + 87f * Mathf.Exp(-t * 14f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.42f, 1.9f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.85f;

                // Transitoire de morsure / eclat de sang filtre
                float biteEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.11f, 2.6f);
                float biteFc = Mathf.Lerp(2400f, 650f, Mathf.Clamp01(t / 0.11f));
                float bite = biteSvf.ProcessBandPass(rng.NextSigned(), biteFc, 1.5f, sr) * biteEnv * 0.72f;

                data[i] = sub + bite;
            }

            // Cloche grave d'autel + accord d'orgue Re mineur (D3, A3, F4, D5)
            float pitchShift = variant == 1 ? 1.025f : 1.0f;
            RetroToneSynth.AddCathedralBell(data, sr, 0.005f, 0.52f, 146.83f * pitchShift, 0.65f, 680 + variant);
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.012f, 0.50f,
                new float[] { 146.83f * pitchShift, 220.00f * pitchShift, 349.23f * pitchShift, 587.33f * pitchShift },
                amp: 0.55f, attackSec: 0.01f, lpStartHz: 2800f, lpEndHz: 580f, resonanceQ: 1.3f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.46f, 0.68f, 0.42f, 0.36f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.45f, 0.92f, 0.002f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Lune de Sang: grondement celeste + quintes d'orgue gothique + cloches lunaires + reverb cathedrale.
        public static AudioClip CreateMoonClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.78f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(709);
            var mistSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float subF = Mathf.Lerp(55f, 110f, Mathf.Sin(Mathf.Min(1f, p * 1.5f) * Mathf.PI * 0.5f));
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.06f, 0.18f, 0.72f, 0.38f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.52f;

                float mistEnv = ProceduralDsp.AdsrEnv(t, duration, 0.08f, 0.2f, 0.45f, 0.36f);
                float mist = mistSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(600f, 1800f, p), 2.2f, sr) * mistEnv * 0.16f;

                data[i] = sub + mist;
            }

            // Orgue celeste (A2, E3, A3, C#4, E4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.02f, 0.72f,
                new float[] { 110f, 164.81f, 220f, 277.18f, 329.63f },
                amp: 0.62f, attackSec: 0.07f, lpStartHz: 620f, lpEndHz: 3100f, resonanceQ: 1.5f);

            // Cloches d'argent lunaires
            RetroToneSynth.AddBellNote(data, sr, 0.04f, 0.52f, 440f, 0.38f, 2.0f, 1.5f, 1.9f, 0.04f, 711);
            RetroToneSynth.AddBellNote(data, sr, 0.13f, 0.52f, 659.25f, 0.34f, 2.0f, 1.3f, 1.9f, 0.04f, 712);
            RetroToneSynth.AddBellNote(data, sr, 0.22f, 0.50f, 880f, 0.36f, 2.0f, 1.2f, 2.0f, 0.05f, 713);

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.5f, 1.8f, 0.30f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.62f, 0.72f, 0.38f, 0.40f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.3f, 0.90f, 0.005f, 0.06f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Mort: glas funebre de cathedrale + chute sombre d'orgue + disparition dans la brume.
        public static AudioClip CreateDeathClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.92f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(999);
            var svf = new ProceduralDsp.StateVariableFilter();
            var mistSvf = new ProceduralDsp.StateVariableFilter();
            float p1 = 0f, p2 = 0f, pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Descente tragique (Re mineur glissant vers les abysses)
                float f = 196f * Mathf.Pow(0.28f, Mathf.Pow(p, 0.85f));
                p1 += ProceduralDsp.TwoPi * f / sr;
                p2 += ProceduralDsp.TwoPi * (f * 1.1892f) / sr; // tierce mineure sombre
                pSub += ProceduralDsp.TwoPi * (f * 0.5f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.015f, 0.25f, 0.52f, 0.48f);
                float groan = ProceduralDsp.GothicOrgan(p1) * 0.55f + ProceduralDsp.WarmSaw(p2) * 0.38f;
                float filt = svf.ProcessLowPass(groan, Mathf.Lerp(1600f, 220f, p), 1.4f, sr);
                float sub = ProceduralDsp.Sine(pSub) * 0.48f;
                float mist = mistSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(950f, 280f, p), 1.6f, sr) * 0.22f;

                data[i] = (filt * 0.72f + sub + mist) * env;
            }

            // Glas funebre de cloche grave
            RetroToneSynth.AddCathedralBell(data, sr, 0.005f, 0.88f, 110f, 0.78f, 1001);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.72f, 0.76f, 0.46f, 0.44f, 20f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.38f, 0.90f, 0.003f, 0.07f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // =====================================================================
        // MENACES & ENNEMIS (CHASSEUR / ARBALETE, LOUPS-GAROUS, MENACE)
        // =====================================================================

        // Chasseur / tir d'arbalete d'argent: claquement sec de corde + sifflement du carreau + cloche d'inquisiteur.
        public static AudioClip CreateHunterAlertClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.32f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(811 + variant * 37);
            var zipSvf = new ProceduralDsp.StateVariableFilter();
            var twangSvf = new ProceduralDsp.StateVariableFilter();

            float pitchMul = variant == 1 ? 1.05f : (variant == 2 ? 0.96f : 1.0f);
            float stringPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Claquement de corde tendue (twang court + transitoire sec)
                float strF = (210f + 160f * Mathf.Exp(-t * 48f)) * pitchMul;
                stringPhase += ProceduralDsp.TwoPi * strF / sr;
                float strEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.085f, 2.4f);
                float twang = twangSvf.ProcessLowPass(
                    ProceduralDsp.SoftPulse(stringPhase, 0.25f, 3.4f),
                    Mathf.Lerp(3600f, 700f, Mathf.Clamp01(t / 0.085f)), 1.6f, sr) * strEnv * 0.65f;

                // Sifflement aerodynamique du carreau d'argent (zip filtre)
                float zipEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.16f, 1.9f);
                float zipFc = Mathf.Lerp(4200f, 1150f, Mathf.Pow(Mathf.Clamp01(t / 0.16f), 0.7f)) * pitchMul;
                float zip = zipSvf.ProcessBandPass(rng.NextSigned(), zipFc, 2.8f, sr) * zipEnv * 0.72f;

                data[i] = twang + zip;
            }

            // Bref motif metallique tendu d'argent (triton/seconde mineure d'alerte)
            RetroToneSynth.AddBellNote(data, sr, 0.012f, 0.16f, 622.25f * pitchMul, 0.34f, 2.41f, 2.0f, 2.8f, 0.03f, 840 + variant);
            RetroToneSynth.AddBellNote(data, sr, 0.088f, 0.20f, 440.00f * pitchMul, 0.30f, 2.41f, 1.7f, 2.6f, 0.02f, 845 + variant);

            ProceduralDsp.FinalizeBuffer(data, sr, 1.32f, 0.86f, 0.0015f, 0.02f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Hurlement de loup-garou: grognement grave + voix formantique vibrante + souffle glacial + echo nocturne.
        public static AudioClip CreateWolfHowlClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.64f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(907 + variant * 23);
            var f1 = new ProceduralDsp.StateVariableFilter();
            var f2 = new ProceduralDsp.StateVariableFilter();
            var breathSvf = new ProceduralDsp.StateVariableFilter();
            var growlLp = new ProceduralDsp.OnePoleLowPass();

            float pitchMul = variant == 1 ? 1.08f : 0.97f;
            float pVoice = 0f, pSub = 0f, pGrowl = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Contour vocal organique: montee -> vibrato expressif -> retombee lugubre
                float freq;
                if (p < 0.30f)
                {
                    float u = p / 0.30f;
                    freq = Mathf.Lerp(210f, 520f, Mathf.SmoothStep(0f, 1f, u));
                }
                else if (p < 0.66f)
                {
                    float u = (p - 0.30f) / 0.36f;
                    freq = 520f + Mathf.Sin(u * ProceduralDsp.TwoPi * 3.8f) * 16f - u * 30f;
                }
                else
                {
                    float u = (p - 0.66f) / 0.34f;
                    freq = Mathf.Lerp(490f, 235f, Mathf.SmoothStep(0f, 1f, u));
                }
                freq *= pitchMul;

                pVoice += ProceduralDsp.TwoPi * freq / sr;
                pSub += ProceduralDsp.TwoPi * (freq * 0.5f) / sr;
                pGrowl += ProceduralDsp.TwoPi * (68f + Mathf.Sin(t * 28f) * 8f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.08f, 0.14f, 0.80f, 0.24f);

                // Source vocale glottique filtre par 2 formants ("oo"/"ou")
                float rawVoice = ProceduralDsp.WarmSaw(pVoice) * 0.72f + ProceduralDsp.SoftPulse(pVoice, 0.34f, 2.8f) * 0.28f;
                float form1 = f1.ProcessBandPass(rawVoice, Mathf.Lerp(380f, 640f, Mathf.Sin(p * Mathf.PI)), 3.2f, sr);
                float form2 = f2.ProcessBandPass(rawVoice, Mathf.Lerp(820f, 1380f, Mathf.Sin(p * Mathf.PI)), 3.8f, sr);
                float vocal = (form1 * 0.95f + form2 * 0.55f + ProceduralDsp.Sine(pSub) * 0.25f);

                // Grognement guttural au demarrage
                float growlEnv = ProceduralDsp.AttackDecayEnv(t, 0.02f, 0.26f, 1.5f);
                float growlAm = 0.55f + 0.45f * Mathf.Sin(ProceduralDsp.TwoPi * 31f * t);
                float growl = growlLp.Process((ProceduralDsp.WarmSaw(pGrowl) + rng.NextSigned() * 0.35f) * growlAm, 360f, sr) * growlEnv * 0.48f;

                // Souffle nocturne
                float breath = breathSvf.ProcessBandPass(rng.NextSigned(), freq * 2.1f, 2.4f, sr) * 0.22f;

                data[i] = (vocal + breath) * env * 0.78f + growl;
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.42f, 0.64f, 0.44f, 0.34f, 22f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.32f, 0.88f, 0.008f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Hurlement du Loup-Garou Alpha: double voix formantique plus grave + gros grognement + echo de foret.
        public static AudioClip CreateAlphaHowlClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.82f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(977);
            var f1 = new ProceduralDsp.StateVariableFilter();
            var f2 = new ProceduralDsp.StateVariableFilter();
            var snarlSvf = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, p2 = 0f, pSub = 0f, pSnarl = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float freq;
                if (p < 0.28f)
                    freq = Mathf.Lerp(125f, 385f, Mathf.SmoothStep(0f, 1f, p / 0.28f));
                else if (p < 0.68f)
                    freq = 385f + Mathf.Sin(p * 44f) * 19f - (p - 0.28f) * 40f;
                else
                    freq = Mathf.Lerp(369f, 140f, Mathf.SmoothStep(0f, 1f, (p - 0.68f) / 0.32f));

                p1 += ProceduralDsp.TwoPi * freq / sr;
                p2 += ProceduralDsp.TwoPi * (freq * 1.498f) / sr; // quinte bestiale
                pSub += ProceduralDsp.TwoPi * (freq * 0.5f) / sr;
                pSnarl += ProceduralDsp.TwoPi * (56f + Mathf.Sin(t * 36f) * 6f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.07f, 0.14f, 0.84f, 0.28f);

                float raw = ProceduralDsp.WarmSaw(p1) * 0.65f + ProceduralDsp.SoftPulse(p2, 0.36f, 3.0f) * 0.32f;
                float vocal = f1.ProcessBandPass(raw, Mathf.Lerp(320f, 580f, Mathf.Sin(p * Mathf.PI)), 2.8f, sr) * 0.95f
                            + f2.ProcessBandPass(raw, Mathf.Lerp(740f, 1280f, Mathf.Sin(p * Mathf.PI)), 3.4f, sr) * 0.55f;
                float sub = ProceduralDsp.Sine(pSub) * 0.52f;

                // Grognement alpha guttural sur la premiere moitie
                float snarlEnv = ProceduralDsp.AttackDecayEnv(t, 0.015f, 0.44f, 1.3f);
                float rumble = (ProceduralDsp.WarmSaw(pSnarl) + rng.NextSigned() * 0.48f) * (0.55f + 0.45f * Mathf.Sin(ProceduralDsp.TwoPi * 26f * t));
                float snarl = snarlSvf.ProcessLowPass(rumble, 460f, 1.5f, sr) * snarlEnv * 0.68f;

                data[i] = (vocal + sub) * env * 0.72f + snarl;
            }

            ProceduralDsp.ApplyChorus(data, sr, 14f, 3.0f, 2.1f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.58f, 0.70f, 0.44f, 0.38f, 24f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.45f, 0.91f, 0.008f, 0.05f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Escalade de menace: cor de guerre sombre / orgue en triton descendant + pulsation sourde.
        public static AudioClip CreateThreatUpClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.52f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            float[] notes = { 220.00f, 155.56f, 110.00f }; // A3 -> Eb3 -> A2 (triton dramatique)
            float step = 0.13f;

            for (int n = 0; n < notes.Length; n++)
            {
                float start = n * step;
                float len = n == notes.Length - 1 ? 0.26f : 0.16f;
                RetroToneSynth.AddGothicOrganChord(
                    data, sr, start, len,
                    new float[] { notes[n] * 0.5f, notes[n], notes[n] * 1.498f },
                    amp: 0.60f + n * 0.08f,
                    attackSec: 0.012f,
                    lpStartHz: 1850f,
                    lpEndHz: 420f,
                    resonanceQ: 1.7f);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.34f, 0.62f, 0.45f, 0.30f, 14f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.42f, 0.89f, 0.004f, 0.035f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // =====================================================================
        // PROGRESSION META & ASCENSION
        // =====================================================================

        // Achat Meta (Roses Eternelles): cloche de bronze doree + quintes harmoniques + halo.
        public static AudioClip CreateMetaBuyClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.46f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            float[] notes = { 587.33f, 880.00f, 1174.66f }; // D5 - A5 - D6
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.068f,
                    durationSec: 0.32f,
                    freq: notes[n],
                    amp: 0.44f + n * 0.04f,
                    modRatio: 2.0f,
                    modIndex: 1.55f,
                    decayCurve: 2.1f,
                    sparkleNoise: 0.05f,
                    rngSeed: 1200 + n);
            }

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.01f, 0.42f,
                new float[] { 293.66f, 440.00f },
                amp: 0.28f, attackSec: 0.025f, lpStartHz: 1900f, lpEndHz: 700f, resonanceQ: 1.1f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.30f, 0.60f, 0.35f, 0.28f, 14f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.22f, 0.87f, 0.003f, 0.03f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Ascension / Prestige: arpege celeste + grand orgue & choeur rayonnant + reverb cathedrale.
        public static AudioClip CreatePrestigeAscendClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float[] notes = { 261.63f, 329.63f, 392.00f, 523.25f, 659.25f, 783.99f, 1046.50f };
            float duration = 1.05f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Arpege harpe/cloche ascendant
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.062f,
                    durationSec: 0.44f,
                    freq: notes[n],
                    amp: 0.32f + n * 0.025f,
                    modRatio: 2.0f,
                    modIndex: 1.35f,
                    decayCurve: 2.0f,
                    sparkleNoise: 0.04f,
                    rngSeed: 1500 + n);
            }

            // Grand accord d'apotheose (orgue + choeur)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.34f, 0.68f,
                new float[] { 130.81f, 261.63f, 329.63f, 392.00f, 523.25f, 659.25f },
                amp: 0.66f, attackSec: 0.09f, lpStartHz: 900f, lpEndHz: 4200f, resonanceQ: 1.35f);

            // Cloche solennelle au sommet
            RetroToneSynth.AddCathedralBell(data, sr, 0.42f, 0.62f, 523.25f, 0.36f, 1550);

            ProceduralDsp.ApplyChorus(data, sr, 12f, 2.6f, 2.0f, 0.32f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.72f, 0.74f, 0.36f, 0.42f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.25f, 0.90f, 0.004f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
