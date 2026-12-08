using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des paliers de sacrifice (10 / 20 / 30+),
    // des eclairs d'orage atmospherique et de l'eveil visuel de l'Autel.
    public static class RetroWeatherAndTierSfxSynth
    {
        // Palier 10+ (~0.68s dry + reverb cathedrale): sub-basse 130->35Hz charnue,
        // morsure nette, cloche cathedrale grave et accord d'orgue Re mineur enrichi.
        public static AudioClip CreateSacrificeBoom10Clip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            int v = variant & 1;
            float duration = 0.68f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(5110 + v * 61);
            var biteSvf = new ProceduralDsp.StateVariableFilter();
            var lowBodySvf = new ProceduralDsp.StateVariableFilter();

            float pitchShift = v == 1 ? 1.022f : 1.0f;
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Sub-basse plus charnue et profonde que sacrifice_boom (130Hz -> 35Hz)
                float subF = (35f + 95f * Mathf.Exp(-t * 11.5f)) * pitchShift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.56f, 1.75f);
                float punchEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.24f, 2.2f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.92f
                    + ProceduralDsp.Sine(subPhase * 2f) * punchEnv * 0.22f;

                // Morsure rituelle nette et ample
                float biteEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.13f, 2.5f);
                float biteFc = Mathf.Lerp(2600f, 620f, Mathf.Clamp01(t / 0.13f));
                float bite = biteSvf.ProcessBandPass(rng.NextSigned(), biteFc, 1.6f, sr) * biteEnv * 0.70f;

                // Souffle grave d'impact qui epaissit l'attaque
                float thumpEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.22f, 2.4f);
                float thump = lowBodySvf.ProcessLowPass(rng.NextSigned(), Mathf.Lerp(320f, 95f, Mathf.Clamp01(t / 0.22f)), 0.9f, sr) * thumpEnv * 0.32f;

                data[i] = sub + bite + thump;
            }

            // Cloche cathedrale grave (D3) + accord d'orgue Re mineur enrichi (D2, D3, A3, F4, D5)
            RetroToneSynth.AddCathedralBell(data, sr, 0.005f, 0.64f, 146.83f * pitchShift, 0.74f, 5120 + v);
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.010f, 0.62f,
                new float[]
                {
                    73.42f * pitchShift,
                    146.83f * pitchShift,
                    220.00f * pitchShift,
                    349.23f * pitchShift,
                    587.33f * pitchShift
                },
                amp: 0.62f, attackSec: 0.010f, lpStartHz: 3100f, lpEndHz: 620f, resonanceQ: 1.35f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.52f, 0.72f, 0.40f, 0.40f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.48f, 0.90f, 0.004f, 0.050f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Palier 20+ (~0.90s dry + reverb cathedrale profonde): double cloche a l'octave,
        // choeur gothique formant, accord d'orgue 4 voix large et sub-basse soutenue.
        public static AudioClip CreateSacrificeBoom20Clip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            int v = variant & 1;
            float duration = 0.90f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(5210 + v * 71);
            var biteSvf = new ProceduralDsp.StateVariableFilter();
            var f1Svf = new ProceduralDsp.StateVariableFilter();
            var f2Svf = new ProceduralDsp.StateVariableFilter();
            var rumbleSvf = new ProceduralDsp.StateVariableFilter();

            float pitchShift = v == 1 ? 1.018f : 1.0f;
            float subPhase = 0f;
            float pCh1 = 0f, pCh2 = 0f, pCh3 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Sub-basse soutenue (138Hz -> 34Hz) avec harmonique de poitrine
                float subF = (34f + 104f * Mathf.Exp(-t * 9.0f)) * pitchShift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.78f, 1.55f);
                float chestEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.34f, 2.0f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.94f
                    + ProceduralDsp.Sine(subPhase * 2f) * chestEnv * 0.25f;

                // Transitoire d'impact et grondement d'onde
                float biteEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.15f, 2.4f);
                float biteFc = Mathf.Lerp(2800f, 580f, Mathf.Clamp01(t / 0.15f));
                float bite = biteSvf.ProcessBandPass(rng.NextSigned(), biteFc, 1.5f, sr) * biteEnv * 0.68f;

                float rEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.38f, 2.0f);
                float rumble = rumbleSvf.ProcessLowPass(rng.NextSigned(), Mathf.Lerp(280f, 88f, p), 0.95f, sr) * rEnv * 0.36f;

                // Choeur gothique formant (D3 + A3 + F4) avec vibrato lent
                float vib = 1f + 0.0045f * Mathf.Sin(ProceduralDsp.TwoPi * 5.2f * t);
                pCh1 += ProceduralDsp.TwoPi * (146.83f * pitchShift * vib) / sr;
                pCh2 += ProceduralDsp.TwoPi * (220.00f * pitchShift * vib) / sr;
                pCh3 += ProceduralDsp.TwoPi * (349.23f * pitchShift * vib) / sr;

                float choirEnv = ProceduralDsp.AdsrEnv(t, duration, 0.035f, 0.16f, 0.74f, 0.34f);
                float rawChoir = ProceduralDsp.WarmSaw(pCh1) * 0.40f
                    + ProceduralDsp.GothicOrgan(pCh2) * 0.35f
                    + ProceduralDsp.WarmSaw(pCh3) * 0.25f;
                float form1 = f1Svf.ProcessBandPass(rawChoir, Mathf.Lerp(360f, 720f, p), 3.3f, sr);
                float form2 = f2Svf.ProcessBandPass(rawChoir, Mathf.Lerp(820f, 1420f, p), 3.9f, sr);
                float choir = (form1 + form2 * 0.72f) * choirEnv * 0.64f;

                data[i] = sub + bite + rumble + choir;
            }

            // Double cloche cathedrale a l'octave (0.005s D3 + 0.095s D4)
            RetroToneSynth.AddCathedralBell(data, sr, 0.005f, 0.82f, 146.83f * pitchShift, 0.72f, 5220 + v);
            RetroToneSynth.AddCathedralBell(data, sr, 0.095f, 0.78f, 293.66f * pitchShift, 0.58f, 5230 + v);

            // Accord d'orgue 4 voix large (D2, D3, A3, F4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.014f, 0.82f,
                new float[]
                {
                    73.42f * pitchShift,
                    146.83f * pitchShift,
                    220.00f * pitchShift,
                    349.23f * pitchShift
                },
                amp: 0.68f, attackSec: 0.014f, lpStartHz: 3300f, lpEndHz: 680f, resonanceQ: 1.40f);

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.4f, 1.9f, 0.24f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.64f, 0.76f, 0.36f, 0.44f, 22f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.52f, 0.91f, 0.004f, 0.055f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Palier 30+ (~1.18s dry + longue queue de reverb majestueuse): coup de tonnerre rituel initial,
        // sub-basse abyssale 32Hz, grand orgue 5 voix, choeur d'eclipse et double glas grave.
        public static AudioClip CreateSacrificeBoom30Clip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            int v = variant & 1;
            float duration = 1.18f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(5310 + v * 83);
            var crackSvf = new ProceduralDsp.StateVariableFilter();
            var seismicSvf = new ProceduralDsp.StateVariableFilter();
            var f1Svf = new ProceduralDsp.StateVariableFilter();
            var f2Svf = new ProceduralDsp.StateVariableFilter();

            float pitchShift = v == 1 ? 1.015f : 1.0f;
            float subPhase = 0f;
            float abyssPhase = 0f;
            float pCh1 = 0f, pCh2 = 0f, pCh3 = 0f, pCh4 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Sub-basse abyssale plongeant jusqu'a 32Hz + fondation sismique constante
                float subF = (32f + 116f * Mathf.Exp(-t * 7.5f)) * pitchShift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                abyssPhase += ProceduralDsp.TwoPi * (32f * pitchShift) / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 1.08f, 1.35f);
                float chestEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.42f, 1.85f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.86f
                    + ProceduralDsp.Sine(abyssPhase) * subEnv * 0.32f
                    + ProceduralDsp.Sine(subPhase * 2f) * chestEnv * 0.24f;

                // Coup de tonnerre rituel initial (claquement + onde sismique grave)
                float noise = rng.NextSigned();
                float crackEnv = ProceduralDsp.AttackDecayEnv(t, 0.0012f, 0.16f, 2.3f);
                float crackFc = Mathf.Lerp(3200f, 700f, Mathf.Clamp01(t / 0.16f));
                float crack = crackSvf.ProcessBandPass(noise, crackFc, 1.35f, sr) * crackEnv * 0.72f;

                float seisEnv = ProceduralDsp.AttackDecayEnv(t, 0.006f, 0.78f, 1.65f);
                float seisMod = 0.78f + 0.22f * Mathf.Sin(ProceduralDsp.TwoPi * 4.5f * t);
                float seismic = seismicSvf.ProcessLowPass(noise, Mathf.Lerp(240f, 78f, p), 1.05f, sr) * seisEnv * seisMod * 0.56f;

                // Choeur d'eclipse sombre (D3, F3, A3, D4) glissant de "ah" vers "oh"
                float vib = 1f + 0.0050f * Mathf.Sin(ProceduralDsp.TwoPi * 4.6f * t);
                pCh1 += ProceduralDsp.TwoPi * (146.83f * pitchShift * vib) / sr;
                pCh2 += ProceduralDsp.TwoPi * (174.61f * pitchShift * vib) / sr;
                pCh3 += ProceduralDsp.TwoPi * (220.00f * pitchShift * vib) / sr;
                pCh4 += ProceduralDsp.TwoPi * (293.66f * pitchShift * vib) / sr;

                float choirEnv = ProceduralDsp.AdsrEnv(t, duration, 0.040f, 0.20f, 0.78f, 0.44f);
                float rawChoir = ProceduralDsp.GothicOrgan(pCh1) * 0.32f
                    + ProceduralDsp.WarmSaw(pCh2) * 0.26f
                    + ProceduralDsp.GothicOrgan(pCh3) * 0.24f
                    + ProceduralDsp.WarmSaw(pCh4) * 0.18f;
                float form1 = f1Svf.ProcessBandPass(rawChoir, Mathf.Lerp(760f, 420f, p), 3.1f, sr);
                float form2 = f2Svf.ProcessBandPass(rawChoir, Mathf.Lerp(1460f, 880f, p), 3.8f, sr);
                float choir = (form1 + form2 * 0.75f) * choirEnv * 0.72f;

                data[i] = sub + crack + seismic + choir;
            }

            // Double glas grave de cathedrale (A2 puis D3) + eclat harmonique D5
            RetroToneSynth.AddCathedralBell(data, sr, 0.005f, 1.12f, 110.00f * pitchShift, 0.74f, 5320 + v);
            RetroToneSynth.AddCathedralBell(data, sr, 0.135f, 1.02f, 146.83f * pitchShift, 0.78f, 5330 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.145f, 0.72f, 587.33f * pitchShift, 0.26f, 2.0f, 1.4f, 2.0f, 0.03f, 5340 + v);

            // Grand orgue 5 voix (D2, D3, A3, F4, D5)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.016f, 1.10f,
                new float[]
                {
                    73.42f * pitchShift,
                    146.83f * pitchShift,
                    220.00f * pitchShift,
                    349.23f * pitchShift,
                    587.33f * pitchShift
                },
                amp: 0.76f, attackSec: 0.016f, lpStartHz: 3600f, lpEndHz: 720f, resonanceQ: 1.45f);

            ProceduralDsp.ApplyChorus(data, sr, 15f, 2.8f, 1.7f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.80f, 0.80f, 0.34f, 0.48f, 26f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.55f, 0.92f, 0.005f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Eclair de Battue (~1.16s total): bref claquement electrique passe-bande (0.01-0.14s)
        // suivi d'un grondement sourd passe-bas doux et organique qui ne masque pas les alertes ennemies.
        public static AudioClip CreateWeatherThunderClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            int v = variant & 1;
            float duration = 0.88f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(5410 + v * 97);
            var crackSvf = new ProceduralDsp.StateVariableFilter();
            var rumbleLp1 = new ProceduralDsp.OnePoleLowPass();
            var rumbleLp2 = new ProceduralDsp.OnePoleLowPass();
            var subBodySvf = new ProceduralDsp.StateVariableFilter();

            float crackTopHz = v == 1 ? 1750f : 1950f;
            float crackLowHz = v == 1 ? 680f : 760f;
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n1 = rng.NextSigned();
                float n2 = rng.NextSigned();

                // Claquement electrique bref et retenu (0.01 - 0.14s)
                float crack = 0f;
                if (t >= 0.010f && t < 0.145f)
                {
                    float ct = t - 0.010f;
                    float cp = Mathf.Clamp01(ct / 0.135f);
                    float cEnv = ProceduralDsp.AttackDecayEnv(ct, 0.004f, 0.135f, 2.2f);
                    // Micro-double decharge organique sans agressivite dans les aigus
                    float flicker = 0.65f + 0.35f * Mathf.Sin(ProceduralDsp.TwoPi * (v == 1 ? 23f : 19f) * ct);
                    float cFc = Mathf.Lerp(crackTopHz, crackLowHz, cp);
                    crack = crackSvf.ProcessBandPass(n1, cFc, 1.4f, sr) * cEnv * flicker * 0.42f;
                }

                // Grondement sourd passe-bas doux et roulant (0.05 - 0.88s)
                float rumble = 0f;
                if (t >= 0.045f)
                {
                    float rt = t - 0.045f;
                    float rDur = duration - 0.045f;
                    float rEnv = ProceduralDsp.AdsrEnv(rt, rDur, 0.075f, 0.24f, 0.52f, 0.42f);
                    float roll = 0.68f
                        + 0.20f * Mathf.Sin(ProceduralDsp.TwoPi * (v == 1 ? 2.6f : 2.2f) * rt + 0.4f)
                        + 0.12f * Mathf.Sin(ProceduralDsp.TwoPi * 4.1f * rt + 1.3f);
                    float lpFc = Mathf.Lerp(175f, 88f, p) * (0.85f + 0.15f * roll);
                    float stage1 = rumbleLp1.Process(n2, lpFc * 1.45f, sr);
                    float stage2 = rumbleLp2.Process(stage1, lpFc, sr);
                    float body = subBodySvf.ProcessLowPass(stage2, 130f, 0.78f, sr);
                    rumble = body * rEnv * roll * 1.45f;
                }

                // Leger soutien sous-basse organique (48Hz -> 34Hz)
                float subF = Mathf.Lerp(48f, 34f, p);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.09f, 0.22f, 0.45f, 0.42f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.26f;

                data[i] = crack + rumble + sub;
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.28f, 0.64f, 0.58f, 0.36f, 22f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.18f, 0.86f, 0.008f, 0.075f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Eveil d'un palier visuel de l'Autel (~0.76s total): accord mystique ascendant
        // (cloches d'argent + quinte d'orgue douce + shimmers cristallins).
        public static AudioClip CreateAltarTierUpClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.52f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(5513);
            var shimmerSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Assise douce montante sur la fondamentale de l'Autel (D2 -> D3)
                float subF = Mathf.Lerp(73.42f, 146.83f, Mathf.SmoothStep(0f, 1f, p));
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.035f, 0.14f, 0.60f, 0.24f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.32f;

                // Shimmers aeriens ascendants
                float shimEnv = ProceduralDsp.AdsrEnv(t, duration, 0.045f, 0.12f, 0.52f, 0.25f);
                float trem = 0.72f + 0.28f * Mathf.Sin(ProceduralDsp.TwoPi * 18f * t);
                float shimFc = Mathf.Lerp(1600f, 3800f, p);
                float shimmer = shimmerSvf.ProcessBandPass(rng.NextSigned(), shimFc, 3.0f, sr) * shimEnv * trem * 0.20f;

                data[i] = sub + shimmer;
            }

            // Quinte d'orgue douce ascendante (D3, A3, D4, A4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.012f, 0.48f,
                new float[] { 146.83f, 220.00f, 293.66f, 440.00f },
                amp: 0.54f, attackSec: 0.035f, lpStartHz: 760f, lpEndHz: 2950f, resonanceQ: 1.25f);

            // Cloches d'argent en arpege mystique ascendant (D5 -> A5 -> D6 + harmonique A6)
            RetroToneSynth.AddBellNote(data, sr, 0.020f, 0.44f, 587.33f, 0.36f, 2.0f, 1.35f, 2.0f, 0.04f, 5521);
            RetroToneSynth.AddBellNote(data, sr, 0.105f, 0.39f, 880.00f, 0.34f, 2.0f, 1.20f, 2.1f, 0.04f, 5522);
            RetroToneSynth.AddBellNote(data, sr, 0.190f, 0.32f, 1174.66f, 0.38f, 2.0f, 1.10f, 2.1f, 0.05f, 5523);
            RetroToneSynth.AddBellNote(data, sr, 0.270f, 0.24f, 1760.00f, 0.22f, 2.0f, 0.90f, 2.3f, 0.04f, 5524);

            ProceduralDsp.ApplyChorus(data, sr, 11f, 2.0f, 2.2f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.24f, 0.66f, 0.35f, 0.34f, 14f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.22f, 0.88f, 0.005f, 0.055f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
