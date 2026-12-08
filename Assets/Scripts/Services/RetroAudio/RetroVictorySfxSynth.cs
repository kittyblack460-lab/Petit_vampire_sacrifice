using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale dediee a la cinematique de victoire et au couronnement du Roi Vampire:
    // eclatement de l'eclipse de Morgana, emergence sismique du Chateau, fanfare de couronnement
    // (progression Dm -> Bb -> C -> Re majeur Picardy) et carillon veloute de l'ecran de victoire.
    internal static class RetroVictorySfxSynth
    {
        // 1. Eclatement cristallin de l'eclipse de Morgana (~1.15s):
        // onde de liberation sub-basse + fracture vitree haute frequence + cascade d'eclats metalliques
        // + cloche de cathedrale grave qui ancre la dissipation des tenebres.
        public static AudioClip CreateVictoryEclipseShatterClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 0.80f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(94101);
            var crackHiSvf = new ProceduralDsp.StateVariableFilter();
            var crackMidSvf = new ProceduralDsp.StateVariableFilter();
            var crackAirSvf = new ProceduralDsp.StateVariableFilter();
            var whooshSvf = new ProceduralDsp.StateVariableFilter();

            float subPhase = 0f;
            float subOctPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n1 = rng.NextSigned();
                float n2 = rng.NextSigned();

                // Onde sub-basse de liberation (142 Hz -> 36 Hz)
                float subF = 36f + 106f * Mathf.Exp(-t * 5.8f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                subOctPhase += ProceduralDsp.TwoPi * (subF * 2f) / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.0025f, 0.72f, 1.85f);
                float punchEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.20f, 2.5f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.86f
                    + ProceduralDsp.Sine(subOctPhase) * punchEnv * 0.24f;

                // Transitoire sec de fracture de cristal / verre arcane
                float crackEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.095f, 2.9f);
                float crackHi = crackHiSvf.ProcessBandPass(n1, Mathf.Lerp(5400f, 2800f, Mathf.Clamp01(t / 0.095f)), 4.2f, sr) * 0.65f;
                float crackMid = crackMidSvf.ProcessBandPass(n2, Mathf.Lerp(2900f, 1250f, Mathf.Clamp01(t / 0.11f)), 2.8f, sr) * 0.52f;
                float crackAir = crackAirSvf.ProcessBandPass(n1, 7400f, 5.5f, sr) * ProceduralDsp.AttackDecayEnv(t, 0.0006f, 0.045f, 3.2f) * 0.36f;

                // Onde de dissipation sombre qui reflue
                float whooshEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.025f), 0.028f, 0.52f, 1.9f);
                float whoosh = whooshSvf.ProcessBandPass(n2, Mathf.Lerp(1750f, 240f, p), 1.45f, sr) * whooshEnv * 0.34f;

                data[i] = sub + (crackHi + crackMid) * crackEnv + crackAir + whoosh;
            }

            // Cloche de cathedrale grave en Re pour ancrer la brisure gothique
            RetroToneSynth.AddCathedralBell(data, sr, 0.006f, 0.76f, 146.83f, 0.44f, 94110);

            // Cascade d'eclats de verre / cloches metalliques aigues (harmoniques cristallines)
            float[] shardFreqs = { 1174.66f, 1479.98f, 1760.00f, 1318.51f, 2217.46f, 1975.53f, 2349.32f, 1567.98f, 2959.96f };
            float[] shardTimes = { 0.008f, 0.032f, 0.062f, 0.105f, 0.148f, 0.198f, 0.255f, 0.318f, 0.382f };
            float[] shardAmps  = { 0.32f, 0.30f, 0.28f, 0.25f, 0.24f, 0.21f, 0.20f, 0.17f, 0.15f };
            for (int k = 0; k < shardFreqs.Length; k++)
            {
                AddCrystalShard(
                    data, sr,
                    startSec: shardTimes[k],
                    durationSec: Mathf.Max(0.24f, dryDuration - shardTimes[k]),
                    freq: shardFreqs[k],
                    amp: shardAmps[k],
                    seed: 94120 + k * 13);
            }

            ProceduralDsp.ApplyChorus(data, sr, 9.5f, 1.8f, 2.6f, 0.22f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.35f, 0.68f, 0.34f, 0.36f, 14f);
            ProceduralDsp.NormalizeLoudness(wet, sr, targetRmsDb: -12.0f, maxPeak: 0.90f, highPassHz: 28f, fadeInSec: 0.002f, fadeOutSec: 0.055f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // 2. Emergence sismique du Chateau Vampire (~1.85s):
        // grondement de pierre filtre + quinte solennelle d'orgue gothique (D2 + A2 + D3 avec harmoniques chaudes)
        // + cloche cathedrale grave tandis que les tours s'elevent de la terre.
        public static AudioClip CreateVictoryCastleRumbleClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 1.42f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(94201);
            var rumbleLp = new ProceduralDsp.OnePoleLowPass();
            var rumbleHp = new ProceduralDsp.OnePoleHighPass();
            var stoneSvf = new ProceduralDsp.StateVariableFilter();
            var organLp = new ProceduralDsp.StateVariableFilter();

            float pSub = 0f;
            float pSubFifth = 0f;

            // Quinte solennelle d'orgue gothique: D2, A2, D3 + harmoniques superieures A3, D4
            float[] organFreqs = { 73.42f, 110.00f, 146.83f, 220.00f, 293.66f };
            float[] organWeights = { 0.30f, 0.26f, 0.22f, 0.13f, 0.09f };
            float[] organPhaseA = new float[organFreqs.Length];
            float[] organPhaseB = new float[organFreqs.Length];

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Grondement sismique profond (D1 ~36.7 Hz qui monte lentement sous la poussee tellurique)
                float subFreq = Mathf.Lerp(36.71f, 44.0f, p * 0.65f) + Mathf.Sin(t * 9.4f) * 1.4f;
                pSub += ProceduralDsp.TwoPi * subFreq / sr;
                pSubFifth += ProceduralDsp.TwoPi * (subFreq * 1.5f) / sr;

                float surge1 = Mathf.Exp(-Mathf.Pow((t - 0.14f) / 0.16f, 2f)) * 0.45f;
                float surge2 = Mathf.Exp(-Mathf.Pow((t - 0.58f) / 0.22f, 2f)) * 0.55f;
                float surge3 = Mathf.Exp(-Mathf.Pow((t - 1.02f) / 0.24f, 2f)) * 0.40f;
                float quakeEnv = Mathf.Clamp01(ProceduralDsp.AdsrEnv(t, dryDuration, 0.06f, 0.28f, 0.58f, 0.42f) + surge1 + surge2 + surge3);

                float noise = rng.NextSigned();
                float deepNoise = rumbleLp.Process(noise, Mathf.Lerp(110f, 185f, Mathf.Sin(Mathf.PI * p)), sr);
                deepNoise = rumbleHp.Process(deepNoise, 24f, sr);

                // Frottement massif des blocs de pierre ancienne
                float stoneFc = Mathf.Lerp(210f, 420f, p) + 45f * Mathf.Sin(t * 14f);
                float stone = stoneSvf.ProcessBandPass(rng.NextSigned(), stoneFc, 1.35f, sr) * (0.28f + surge2 * 0.45f);

                float subTone = ProceduralDsp.Sine(pSub) * 0.72f + ProceduralDsp.Triangle(pSubFifth) * 0.22f;
                float seismic = (subTone * 0.52f + deepNoise * 1.55f + stone * 0.62f) * quakeEnv * 0.66f;

                // Enflure majestueuse d'orgue gothique (entre a 0.10s et s'ouvre vers la fin)
                float organSample = 0f;
                if (t >= 0.10f)
                {
                    float ot = t - 0.10f;
                    float oDur = dryDuration - 0.10f;
                    float oProgress = Mathf.Clamp01(ot / oDur);
                    float oEnv = ProceduralDsp.AdsrEnv(ot, oDur, 0.34f, 0.22f, 0.82f, 0.44f);
                    float vib = 1f + Mathf.Sin(ProceduralDsp.TwoPi * 4.6f * ot) * 0.0022f;

                    float chord = 0f;
                    for (int k = 0; k < organFreqs.Length; k++)
                    {
                        float f = organFreqs[k] * vib;
                        organPhaseA[k] += ProceduralDsp.TwoPi * (f * 0.9972f) / sr;
                        organPhaseB[k] += ProceduralDsp.TwoPi * (f * 1.0029f) / sr;
                        float pipe = ProceduralDsp.GothicOrgan(organPhaseA[k]) * 0.64f
                            + ProceduralDsp.WarmSaw(organPhaseB[k]) * 0.24f
                            + ProceduralDsp.Sine(organPhaseA[k] * 2f) * 0.12f;
                        chord += pipe * organWeights[k];
                    }

                    float lpCut = Mathf.Lerp(420f, 2450f, Mathf.SmoothStep(0f, 1f, oProgress));
                    organSample = organLp.ProcessLowPass(chord, lpCut, 1.25f, sr) * oEnv * 0.72f;
                }

                data[i] = seismic + organSample;
            }

            // Cloche de beffroi en bronze grave quand les fleches du chateau percent le sol
            RetroToneSynth.AddCathedralBell(data, sr, 0.32f, 1.08f, 146.83f, 0.34f, 94215);

            ProceduralDsp.ApplyChorus(data, sr, 13.5f, 1.8f, 1.5f, 0.24f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.43f, 0.72f, 0.44f, 0.38f, 18f);
            ProceduralDsp.NormalizeLoudness(wet, sr, targetRmsDb: -12.5f, maxPeak: 0.90f, highPassHz: 24f, fadeInSec: 0.008f, fadeOutSec: 0.075f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // 3. Fanfare royale de couronnement (~2.15s):
        // progression d'orgue de cathedrale (Dm -> Bb -> C -> Re majeur tierce picarde triomphale!)
        // couronnee par des carillons d'or descendants puis ascendants lorsque la Couronne se pose.
        public static AudioClip CreateVictoryCoronationFanfareClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 1.65f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            // Progression harmonique royale: Dm -> Bb -> C -> D majeur (Picardy triumph)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.00f, 0.38f,
                new float[] { 73.42f, 110.00f, 146.83f, 174.61f, 220.00f, 293.66f },
                amp: 0.56f, attackSec: 0.032f, lpStartHz: 1450f, lpEndHz: 2150f, resonanceQ: 1.15f);

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.33f, 0.38f,
                new float[] { 58.27f, 87.31f, 116.54f, 146.83f, 174.61f, 233.08f },
                amp: 0.58f, attackSec: 0.030f, lpStartHz: 1550f, lpEndHz: 2350f, resonanceQ: 1.15f);

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.66f, 0.38f,
                new float[] { 65.41f, 98.00f, 130.81f, 164.81f, 196.00f, 261.63f },
                amp: 0.62f, attackSec: 0.030f, lpStartHz: 1750f, lpEndHz: 2750f, resonanceQ: 1.20f);

            // Resolution finale majestueuse en Re majeur (tierce picarde F#3 / F#4 rayonnante)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.97f, 0.68f,
                new float[] { 73.42f, 110.00f, 146.83f, 185.00f, 220.00f, 293.66f, 369.99f, 440.00f },
                amp: 0.78f, attackSec: 0.045f, lpStartHz: 1950f, lpEndHz: 3900f, resonanceQ: 1.25f);

            // Pedale grave de couronnement qui soutient la cadence finale
            float pedalPhase = 0f;
            int pedalStart = Mathf.RoundToInt(0.96f * sr);
            for (int i = pedalStart; i < total; i++)
            {
                float t = (i - pedalStart) / (float)sr;
                float dur = dryDuration - 0.96f;
                pedalPhase += ProceduralDsp.TwoPi * 73.42f / sr;
                float env = ProceduralDsp.AdsrEnv(t, dur, 0.04f, 0.18f, 0.72f, 0.28f);
                data[i] += ProceduralDsp.Sine(pedalPhase) * env * 0.30f;
            }

            // Cloches de cathedrale royales: impulsion d'ouverture puis grand bourdon sur Re majeur
            RetroToneSynth.AddCathedralBell(data, sr, 0.01f, 0.55f, 146.83f, 0.30f, 94301);
            RetroToneSynth.AddCathedralBell(data, sr, 0.98f, 0.66f, 146.83f, 0.42f, 94302);
            RetroToneSynth.AddCathedralBell(data, sr, 0.99f, 0.64f, 293.66f, 0.30f, 94303);

            // Carillons d'or descendants (preparation) puis arpege ascendant etincelant (couronne posee)
            float[] chimeFreqs =
            {
                880.00f, 698.46f, 587.33f,  // A5 -> F5 -> D5 (descente noble sur Dm -> Bb)
                659.25f, 783.99f,           // E5 -> G5 (elan sur C)
                739.99f, 880.00f, 1174.66f, 1479.98f, 1760.00f // F#5 -> A5 -> D6 -> F#6 -> A6 (triomphe Re majeur)
            };
            float[] chimeTimes =
            {
                0.08f, 0.26f, 0.45f,
                0.70f, 0.85f,
                1.00f, 1.09f, 1.18f, 1.27f, 1.37f
            };
            float[] chimeAmps =
            {
                0.24f, 0.23f, 0.24f,
                0.25f, 0.26f,
                0.30f, 0.31f, 0.33f, 0.32f, 0.29f
            };

            for (int n = 0; n < chimeFreqs.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: chimeTimes[n],
                    durationSec: Mathf.Max(0.28f, dryDuration - chimeTimes[n]),
                    freq: chimeFreqs[n],
                    amp: chimeAmps[n],
                    modRatio: 2.0f,
                    modIndex: n >= 5 ? 1.45f : 1.15f,
                    decayCurve: 2.0f,
                    sparkleNoise: n >= 5 ? 0.045f : 0.025f,
                    rngSeed: 94310 + n);
            }

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.4f, 1.85f, 0.30f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.50f, 0.74f, 0.34f, 0.40f, 18f);
            ProceduralDsp.NormalizeLoudness(wet, sr, targetRmsDb: -11.5f, maxPeak: 0.90f, highPassHz: 30f, fadeInSec: 0.005f, fadeOutSec: 0.085f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // 4. Carillon veloute d'ouverture de l'ecran de victoire (~1.05s):
        // arpege lumineux de harpe & celesta (D4 - F#4 - A4 - D5 - F#5) pose sur un choeur de velours en Re majeur.
        public static AudioClip CreateVictoryOverlayChimeClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 0.72f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            // Arpege triomphal exact: D4, F#4, A4, D5, F#5
            float[] notes = { 293.66f, 369.99f, 440.00f, 587.33f, 739.99f };
            float[] starts = { 0.012f, 0.084f, 0.158f, 0.236f, 0.318f };
            float[] amps = { 0.30f, 0.29f, 0.29f, 0.31f, 0.28f };

            for (int n = 0; n < notes.Length; n++)
            {
                AddWarmHarpCelestaNote(
                    data, sr,
                    startSec: starts[n],
                    durationSec: Mathf.Max(0.36f, dryDuration - starts[n]),
                    freq: notes[n],
                    amp: amps[n]);
            }

            // Choeur veloute en Re majeur (D3, A3, F#4, A4) filtre par deux formants vocaux chauds
            float[] choirFreqs = { 146.83f, 220.00f, 369.99f, 440.00f };
            float[] choirWeights = { 0.32f, 0.28f, 0.24f, 0.16f };
            float[] cPhases = new float[choirFreqs.Length];
            var form1 = new ProceduralDsp.StateVariableFilter();
            var form2 = new ProceduralDsp.StateVariableFilter();
            var padLp = new ProceduralDsp.OnePoleLowPass();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float vib = 1f + Mathf.Sin(ProceduralDsp.TwoPi * 4.8f * t) * 0.0032f;

                float raw = 0f;
                for (int k = 0; k < choirFreqs.Length; k++)
                {
                    cPhases[k] += ProceduralDsp.TwoPi * choirFreqs[k] * vib / sr;
                    float voice = ProceduralDsp.WarmSaw(cPhases[k]) * 0.55f
                        + ProceduralDsp.Sine(cPhases[k]) * 0.45f;
                    raw += voice * choirWeights[k];
                }

                float choirEnv = ProceduralDsp.AdsrEnv(t, dryDuration, 0.085f, 0.18f, 0.62f, 0.28f);
                float f1 = form1.ProcessBandPass(raw, Mathf.Lerp(470f, 620f, p), 2.4f, sr);
                float f2 = form2.ProcessBandPass(raw, Mathf.Lerp(1120f, 1480f, p), 3.0f, sr);
                float velvet = padLp.Process(raw * 0.35f + f1 * 0.95f + f2 * 0.55f, 2600f, sr);
                data[i] += velvet * choirEnv * 0.36f;
            }

            ProceduralDsp.ApplyChorus(data, sr, 11.5f, 2.0f, 1.6f, 0.24f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.33f, 0.64f, 0.40f, 0.34f, 14f);

            // Adoucissement final pour un carillon d'interface chaleureux et jamais strident
            var silkLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < wet.Length; i++)
                wet[i] = silkLp.Process(wet[i], 5600f, sr);

            ProceduralDsp.NormalizeLoudness(wet, sr, targetRmsDb: -13.5f, maxPeak: 0.88f, highPassHz: 60f, fadeInSec: 0.008f, fadeOutSec: 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Eclat cristallin de verre/cloche FM a partiels metalliques inharmoniques (pour eclipse_shatter).
        private static void AddCrystalShard(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float freq,
            float amp,
            int seed)
        {
            if (data == null || durationSec <= 0.01f || freq <= 40f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var rng = new ProceduralDsp.DeterministicRng(seed);
            var pingSvf = new ProceduralDsp.StateVariableFilter();
            float p1 = 0f, p2 = 0f, p3 = 0f, pMod = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)len;
                float env = ProceduralDsp.AttackDecayEnv(t, 0.0012f, durationSec, 2.4f);
                float modEnv = Mathf.Exp(-t * 18f);

                // Leger glissement cristallin a l'impact
                float fNow = freq * (1f + 0.018f * Mathf.Exp(-t * 36f));
                p1 += ProceduralDsp.TwoPi * fNow / sr;
                p2 += ProceduralDsp.TwoPi * Mathf.Min(sr * 0.42f, fNow * 2.756f) / sr;
                p3 += ProceduralDsp.TwoPi * Mathf.Min(sr * 0.42f, fNow * 4.18f) / sr;
                pMod += ProceduralDsp.TwoPi * Mathf.Min(sr * 0.42f, fNow * 2.41f) / sr;

                float fm = ProceduralDsp.FmTone(p1, pMod, 1.35f * modEnv) * 0.56f;
                float partials = ProceduralDsp.Sine(p2) * 0.28f * Mathf.Exp(-t * 6.5f)
                    + ProceduralDsp.Sine(p3) * 0.16f * Mathf.Exp(-t * 11.5f);

                float ping = 0f;
                if (t < 0.020f)
                {
                    float nEnv = Mathf.Exp(-t * 165f);
                    ping = pingSvf.ProcessBandPass(rng.NextSigned(), Mathf.Min(sr * 0.40f, fNow * 2.2f), 5.0f, sr) * nEnv * 0.26f;
                }

                float tailFade = u > 0.85f ? (0.5f + 0.5f * Mathf.Cos(Mathf.PI * ((u - 0.85f) / 0.15f))) : 1f;
                data[start + i] += ((fm + partials) * env + ping) * tailFade * amp;
            }
        }

        // Note chaleureuse de harpe / celesta (attaque veloutee, corps pur + legere etincelle harmonique).
        private static void AddWarmHarpCelestaNote(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float freq,
            float amp)
        {
            if (data == null || durationSec <= 0.01f || freq <= 40f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var lp = new ProceduralDsp.OnePoleLowPass();
            float p1 = 0f, p1b = 0f, p2 = 0f, p3 = 0f, pMod = 0f;
            float fStartLp = Mathf.Min(4800f, freq * 5.2f);
            float fEndLp = Mathf.Min(2300f, freq * 2.1f);

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)len;

                float att = t < 0.007f
                    ? (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (t / 0.007f)))
                    : 1f;
                float decay = Mathf.Exp(-t * 3.15f);
                float tailFade = u > 0.80f
                    ? (0.5f + 0.5f * Mathf.Cos(Mathf.PI * ((u - 0.80f) / 0.20f)))
                    : 1f;
                float env = att * decay * tailFade;

                p1 += ProceduralDsp.TwoPi * freq / sr;
                p1b += ProceduralDsp.TwoPi * (freq * 1.0024f) / sr;
                p2 += ProceduralDsp.TwoPi * (freq * 2.0f) / sr;
                p3 += ProceduralDsp.TwoPi * (freq * 3.0f) / sr;
                pMod += ProceduralDsp.TwoPi * (freq * 2.0f) / sr;

                float celestaBell = ProceduralDsp.FmTone(p1, pMod, 0.72f * Mathf.Exp(-t * 14f)) * 0.24f;
                float harpBody = ProceduralDsp.Sine(p1) * 0.52f
                    + ProceduralDsp.Sine(p1b) * 0.16f
                    + ProceduralDsp.Sine(p2) * 0.18f * Mathf.Exp(-t * 5.2f)
                    + ProceduralDsp.Sine(p3) * 0.07f * Mathf.Exp(-t * 9.5f);

                float cutoff = Mathf.Lerp(fStartLp, fEndLp, u);
                float warm = lp.Process(harpBody + celestaBell, cutoff, sr);
                data[start + i] += warm * env * amp;
            }
        }
    }
}
