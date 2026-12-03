using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale multicouche v4: Boss, Personnages Mysteres, Missions, Lune & Nuit Eternelle.
    public static class RetroV4SfxSynth
    {
        // Entree de Boss: grondement sismique + accord d'orgue/cuivres sombres + choc de chaines + reverb.
        public static AudioClip CreateBossSpawnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.95f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(2001);
            var clangSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impact sous-basse profond (130Hz -> 42Hz)
                float subF = 42f + 88f * Mathf.Exp(-t * 6.5f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.008f, 0.25f, 0.65f, 0.40f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.76f;

                // Claquement de grille/chaines metalliques a l'apparition
                float clangEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.16f, 2.3f);
                float clang = clangSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1900f, 680f, p), 3.2f, sr) * clangEnv * 0.58f;

                data[i] = sub + clang;
            }

            // Orgue cathedrale colossal (D2, A2, Eb3, D3 — tension gothique menacante)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.02f, 0.88f,
                new float[] { 73.42f, 110.00f, 155.56f, 220.00f },
                amp: 0.72f, attackSec: 0.06f, lpStartHz: 2400f, lpEndHz: 460f, resonanceQ: 1.6f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.01f, 0.85f, 110f, 0.52f, 2010);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.68f, 0.74f, 0.44f, 0.42f, 20f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.48f, 0.92f, 0.003f, 0.06f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Impact sur Boss: punch sous-basse sec + craquement filtre + eclat d'armure metallique.
        public static AudioClip CreateBossHitClip(string name)
        {
            return CreateBossHitClip(name, 0);
        }

        public static AudioClip CreateBossHitClip(string name, int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.21f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(777 + variant * 67);
            var crunchSvf = new ProceduralDsp.StateVariableFilter();
            var metalSvf = new ProceduralDsp.StateVariableFilter();

            float shift = variant == 1 ? 1.06f : (variant == 2 ? 0.94f : 1.0f);
            float subPhase = 0f;
            float bodyPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float fSub = (52f + 150f * Mathf.Exp(-t * 28f)) * shift;
                subPhase += ProceduralDsp.TwoPi * fSub / sr;
                bodyPhase += ProceduralDsp.TwoPi * (fSub * 2.15f) / sr;

                float punchEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.17f, 2.2f);
                float sub = ProceduralDsp.Sine(subPhase) * punchEnv * 0.85f;
                float body = ProceduralDsp.SoftPulse(bodyPhase, 0.35f, 3.2f) * ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.09f, 2.5f) * 0.42f;

                float crunchEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.095f, 2.6f);
                float crunch = crunchSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2100f, 520f, p), 1.6f, sr) * crunchEnv * 0.72f;

                float metalEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.13f, 3.0f);
                float metal = metalSvf.ProcessBandPass(rng.NextSigned(), 3400f * shift, 5.5f, sr) * metalEnv * 0.35f;

                data[i] = sub + body + crunch + metal;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.5f, 0.90f, 0.0015f, 0.015f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Victoire sur Boss: choc de liberation + fanfare gothique heroique + grand accord final reverbere.
        public static AudioClip CreateBossDefeatClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 1.15f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Choc initial de dissipation du boss
            float subPhase = 0f;
            for (int i = 0; i < Mathf.RoundToInt(sr * 0.32f); i++)
            {
                float t = i / (float)sr;
                float f = 44f + 120f * Mathf.Exp(-t * 14f);
                subPhase += ProceduralDsp.TwoPi * f / sr;
                data[i] += ProceduralDsp.Sine(subPhase) * ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.30f, 2.0f) * 0.65f;
            }

            // Cadence heroique Mi mineur -> Mi majeur / quinte ouverte (E4, G4, B4, E5, F#5, G#5, B5)
            float[] notes = { 329.63f, 392.00f, 493.88f, 659.25f, 783.99f, 987.77f, 1318.51f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: 0.03f + n * 0.075f,
                    durationSec: 0.42f,
                    freq: notes[n],
                    amp: 0.34f + n * 0.025f,
                    modRatio: 2.0f,
                    modIndex: 1.5f,
                    decayCurve: 2.1f,
                    sparkleNoise: 0.04f,
                    rngSeed: 2200 + n);
            }

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.48f, 0.65f,
                new float[] { 164.81f, 246.94f, 329.63f, 493.88f, 659.25f },
                amp: 0.64f, attackSec: 0.06f, lpStartHz: 1400f, lpEndHz: 3800f, resonanceQ: 1.3f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.50f, 0.64f, 329.63f, 0.42f, 2250);

            ProceduralDsp.ApplyChorus(data, sr, 11f, 2.2f, 2.2f, 0.28f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.72f, 0.73f, 0.36f, 0.40f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.3f, 0.90f, 0.003f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Carillon mystere: celesta / boite a musique arcane avec echo ethere.
        public static AudioClip CreateMysteryChimeClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.52f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Motif mystique (Sol majeur 9 / Lydien: G5, B5, D6, F#6)
            float[] notes = { 783.99f, 987.77f, 1174.66f, 1479.98f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.068f,
                    durationSec: 0.34f,
                    freq: notes[n],
                    amp: 0.38f,
                    modRatio: 3.0f,
                    modIndex: 0.95f,
                    decayCurve: 2.2f,
                    sparkleNoise: 0.03f,
                    rngSeed: 2400 + n);
            }

            ProceduralDsp.ApplyChorus(data, sr, 9f, 2.4f, 3.0f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.42f, 0.64f, 0.30f, 0.34f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.15f, 0.85f, 0.003f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Mission accomplie: motif baroque vif et gratifiant + cloche brillante.
        public static AudioClip CreateMissionCompleteClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.56f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.056f,
                    durationSec: 0.30f,
                    freq: notes[n],
                    amp: 0.34f + n * 0.03f,
                    modRatio: 2.0f,
                    modIndex: 1.45f,
                    decayCurve: 2.2f,
                    sparkleNoise: 0.045f,
                    rngSeed: 2500 + n);
            }

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.20f, 0.34f,
                new float[] { 261.63f, 392.00f, 523.25f },
                amp: 0.34f, attackSec: 0.025f, lpStartHz: 2400f, lpEndHz: 1100f, resonanceQ: 1.1f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.32f, 0.60f, 0.34f, 0.28f, 12f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.22f, 0.88f, 0.002f, 0.03f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Offrande a la Lune Eternelle: bol de cristal lunaire + choeur ethere + reverb.
        public static AudioClip CreateMoonOfferClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.62f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.01f, 0.58f,
                new float[] { 146.83f, 293.66f, 440.00f, 587.33f },
                amp: 0.50f, attackSec: 0.06f, lpStartHz: 800f, lpEndHz: 2600f, resonanceQ: 1.4f);

            RetroToneSynth.AddBellNote(data, sr, 0.02f, 0.54f, 587.33f, 0.40f, 2.0f, 1.1f, 1.8f, 0.03f, 2601);
            RetroToneSynth.AddBellNote(data, sr, 0.10f, 0.50f, 880.00f, 0.34f, 2.0f, 1.0f, 1.9f, 0.03f, 2602);
            RetroToneSynth.AddBellNote(data, sr, 0.19f, 0.42f, 1174.66f, 0.26f, 2.0f, 0.9f, 2.1f, 0.03f, 2603);

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.4f, 1.9f, 0.30f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.52f, 0.68f, 0.34f, 0.38f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.2f, 0.88f, 0.005f, 0.05f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Nuit Eternelle: apotheose nocturne majestueuse — arpege celeste + grand orgue + cloches d'argent + cathedrale.
        public static AudioClip CreateEternalNightClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 1.48f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Sous-basse majestueuse en La
            float subPhase = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                subPhase += ProceduralDsp.TwoPi * 55f / sr;
                float env = ProceduralDsp.AdsrEnv(t, duration, 0.12f, 0.22f, 0.72f, 0.55f);
                data[i] += ProceduralDsp.Sine(subPhase) * env * 0.46f;
            }

            // Arpege celeste nocturne (La majeur / quintes brillantes)
            float[] notes = { 220f, 277.18f, 329.63f, 440f, 554.37f, 659.25f, 880f, 1108.73f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.072f,
                    durationSec: 0.56f,
                    freq: notes[n],
                    amp: 0.30f + n * 0.02f,
                    modRatio: 2.0f,
                    modIndex: 1.25f,
                    decayCurve: 1.85f,
                    sparkleNoise: 0.04f,
                    rngSeed: 2700 + n);
            }

            // Grand accord d'orgue & choeur nocturne
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.46f, 0.98f,
                new float[] { 110f, 164.81f, 220f, 277.18f, 329.63f, 440f, 659.25f },
                amp: 0.68f, attackSec: 0.12f, lpStartHz: 750f, lpEndHz: 3900f, resonanceQ: 1.4f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.54f, 0.90f, 220f, 0.44f, 2750);

            ProceduralDsp.ApplyChorus(data, sr, 14f, 2.8f, 1.7f, 0.34f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.85f, 0.76f, 0.36f, 0.44f, 20f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.28f, 0.90f, 0.006f, 0.08f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Morsure de crocs de vampire sur le logo Unity (splash screen):
        // claquement sec des crocs + craquement visceral + impact sous-basse + bref accord gothique sombre.
        public static AudioClip CreateSplashBiteClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.72f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(9041);
            var snapSvf = new ProceduralDsp.StateVariableFilter();
            var crunchSvf = new ProceduralDsp.StateVariableFilter();
            var hissSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impact sous-basse sec de la machoire qui se referme
                float subF = 44f + 165f * Mathf.Exp(-t * 24f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.24f, 2.4f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.86f;

                // Claquement incisif des crocs (aigu 3.8kHz -> 1.4kHz)
                float snapEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.055f, 2.8f);
                float snap = snapSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(3800f, 1400f, Mathf.Clamp01(t / 0.06f)), 3.0f, sr) * snapEnv * 0.95f;

                // Craquement / perforation (double impulsion 0.015s et 0.065s)
                float c1 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.012f), 0.002f, 0.11f, 2.5f);
                float c2 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.055f), 0.003f, 0.14f, 2.4f);
                float crunch = crunchSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1800f, 480f, p), 1.7f, sr) * (c1 * 0.72f + c2 * 0.48f);

                // Souffle / sifflement sanglant bref
                float hissEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.04f), 0.015f, 0.28f, 1.9f);
                float hiss = hissSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(4600f, 2200f, p), 2.2f, sr) * hissEnv * 0.28f;

                data[i] = sub + snap + crunch + hiss;
            }

            // Sting gothique mineur bref en arriere-plan (D2, A2, F3)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.03f, 0.62f,
                new float[] { 73.42f, 110.00f, 174.61f },
                amp: 0.42f, attackSec: 0.025f, lpStartHz: 1800f, lpEndHz: 420f, resonanceQ: 1.5f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.42f, 0.62f, 0.36f, 0.28f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.45f, 0.92f, 0.001f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Tourne de page parchemin antique (cinematique d'histoire):
        // froissement passe-bande organique + léger glissement des fibres + repose douce du feuillet (zero clic).
        public static AudioClip CreateStoryPageTurnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.32f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rngSweep = new ProceduralDsp.DeterministicRng(9211);
            var rngGrain = new ProceduralDsp.DeterministicRng(9227);
            var rngSettle = new ProceduralDsp.DeterministicRng(9241);
            var sweepSvf = new ProceduralDsp.StateVariableFilter();
            var grainSvf = new ProceduralDsp.StateVariableFilter();
            var settleSvf = new ProceduralDsp.StateVariableFilter();
            var cleanHp = new ProceduralDsp.OnePoleHighPass();
            var smoothLp = new ProceduralDsp.OnePoleLowPass();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Arc de frequence doux lorsque la page se souleve puis retombe
                float liftArc = Mathf.Sin(Mathf.PI * p);
                float sweepHz = Mathf.Lerp(920f, 2350f, liftArc);
                float sweepEnv = ProceduralDsp.AttackDecayEnv(t, 0.055f, duration, 1.45f);
                float sweep = sweepSvf.ProcessBandPass(rngSweep.NextSigned(), sweepHz, 1.35f, sr) * sweepEnv * 0.78f;

                // Grain subtil de papier ancien (fibres froissees aigus adoucis)
                float flutter = 0.74f + 0.26f * Mathf.Sin(ProceduralDsp.TwoPi * 11.5f * t);
                float grainEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.015f), 0.040f, 0.24f, 1.75f);
                float grainHz = Mathf.Lerp(2600f, 4100f, liftArc);
                float grain = grainSvf.ProcessBandPass(rngGrain.NextSigned(), grainHz, 1.85f, sr) * grainEnv * flutter * 0.30f;

                // Repose douce du feuillet et pli de parchemin en fin de geste
                float settleEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.135f), 0.032f, 0.175f, 1.85f);
                float settleHz = Mathf.Lerp(320f, 175f, Mathf.Clamp01((t - 0.135f) / 0.175f));
                float settle = settleSvf.ProcessBandPass(rngSettle.NextSigned(), settleHz, 1.25f, sr) * settleEnv * 0.40f;

                float sample = sweep + grain + settle;
                sample = cleanHp.Process(sample, 115f, sr);
                sample = smoothLp.Process(sample, 5400f, sr);
                data[i] = sample;
            }

            // Courte reverb de bibliotheque intime (~0.40s total)
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.08f, 0.36f, 0.62f, 0.14f, 6f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.05f, 0.62f, 0.014f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Revelation a l'encre (cinematique d'histoire — Morgana & revelation finale du campus):
        // celesta / harpe gothique en Re mineur 9e avec halo aerien et decroissance cristalline.
        public static AudioClip CreateStoryInkRevealClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.44f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Arpege delicat en Re mineur add9 (D5, F5, A5, C6, E6)
            float[] notes = { 587.33f, 698.46f, 880.00f, 1046.50f, 1318.51f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: 0.01f + n * 0.048f,
                    durationSec: 0.34f - n * 0.025f,
                    freq: notes[n],
                    amp: 0.25f - n * 0.015f,
                    modRatio: 2.0f,
                    modIndex: 0.65f,
                    decayCurve: 2.0f,
                    sparkleNoise: 0.018f,
                    rngSeed: 9300 + n);
            }

            // Voile harmonique doux (D4, A4, F5) + scintillement d'air filtre
            var rngAir = new ProceduralDsp.DeterministicRng(9351);
            var airSvf = new ProceduralDsp.StateVariableFilter();
            float pRoot = 0f, pFifth = 0f, pMinorThird = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                pRoot += ProceduralDsp.TwoPi * 293.66f / sr;
                pFifth += ProceduralDsp.TwoPi * 440.00f / sr;
                pMinorThird += ProceduralDsp.TwoPi * 698.46f / sr;

                float padEnv = ProceduralDsp.AdsrEnv(t, duration, 0.055f, 0.12f, 0.45f, 0.20f);
                float pad = (ProceduralDsp.Sine(pRoot) * 0.48f
                    + ProceduralDsp.Sine(pFifth) * 0.32f
                    + ProceduralDsp.Sine(pMinorThird) * 0.20f) * padEnv * 0.22f;

                float airEnv = ProceduralDsp.AttackDecayEnv(t, 0.045f, duration, 1.8f);
                float air = airSvf.ProcessBandPass(rngAir.NextSigned(), Mathf.Lerp(2600f, 4400f, p), 2.8f, sr) * airEnv * 0.07f;

                data[i] += pad + air;
            }

            ProceduralDsp.ApplyChorus(data, sr, 10f, 2.0f, 2.2f, 0.24f);
            // Queue etheree (~0.80s total)
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.36f, 0.62f, 0.28f, 0.36f, 14f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.08f, 0.72f, 0.008f, 0.06f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Esquisse a la plume d'acier sur parchemin antique (cinematique d'histoire):
        // 4 a 5 traits calligraphiques organiques en friction passe-bande (1800-4200 Hz)
        // + discrete resonance boisee du porte-plume (520-780 Hz), texture artisanale sans clic (~1.25s).
        public static AudioClip CreateStoryInkSketchClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 1.17f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            int v = variant & 1;
            int strokeCount = v == 0 ? 5 : 4;

            float[] starts = v == 0
                ? new float[] { 0.025f, 0.295f, 0.505f, 0.785f, 0.955f }
                : new float[] { 0.030f, 0.345f, 0.605f, 0.920f };
            float[] durs = v == 0
                ? new float[] { 0.220f, 0.170f, 0.240f, 0.150f, 0.190f }
                : new float[] { 0.260f, 0.210f, 0.270f, 0.220f };
            float[] hzFrom = v == 0
                ? new float[] { 2250f, 3350f, 1950f, 3650f, 2150f }
                : new float[] { 2050f, 3550f, 2300f, 3400f };
            float[] hzTo = v == 0
                ? new float[] { 3500f, 2150f, 3950f, 2400f, 3250f }
                : new float[] { 3700f, 2000f, 4050f, 2250f };
            float[] woodHzArr = v == 0
                ? new float[] { 610f, 690f, 555f, 745f, 595f }
                : new float[] { 575f, 720f, 535f, 665f };
            float[] amps = v == 0
                ? new float[] { 0.78f, 0.68f, 0.86f, 0.64f, 0.72f }
                : new float[] { 0.80f, 0.72f, 0.86f, 0.70f };

            // Traits de plume individuels avec grain de fibres et corps boise
            for (int s = 0; s < strokeCount; s++)
            {
                int startIdx = Mathf.Clamp(Mathf.RoundToInt(starts[s] * sr), 0, total - 1);
                int strokeLen = Mathf.Max(1, Mathf.RoundToInt(durs[s] * sr));
                int endIdx = Mathf.Min(total, startIdx + strokeLen);
                float dur = durs[s];

                var rngNib = new ProceduralDsp.DeterministicRng(9411 + v * 173 + s * 41);
                var rngTip = new ProceduralDsp.DeterministicRng(9497 + v * 191 + s * 53);
                var rngWood = new ProceduralDsp.DeterministicRng(9587 + v * 211 + s * 67);
                var nibSvf = new ProceduralDsp.StateVariableFilter();
                var tipSvf = new ProceduralDsp.StateVariableFilter();
                var woodSvf = new ProceduralDsp.StateVariableFilter();

                float toothRateA = 21f + s * 3.1f + v * 2.4f;
                float toothRateB = 49f + s * 4.7f - v * 3.2f;
                float phaseA = s * 1.37f + v * 0.9f;
                float phaseB = s * 2.11f + v * 0.5f;

                for (int i = startIdx; i < endIdx; i++)
                {
                    float u = (i - startIdx) / (float)sr;
                    float sp = Mathf.Clamp01(u / dur);

                    float env = ProceduralDsp.AttackDecayEnv(u, dur * 0.24f, dur, 1.35f);
                    float arc = Mathf.Sin(Mathf.PI * sp);
                    float tooth = 0.78f
                        + 0.14f * Mathf.Sin(ProceduralDsp.TwoPi * toothRateA * u + phaseA)
                        + 0.08f * Mathf.Sin(ProceduralDsp.TwoPi * toothRateB * u + phaseB);

                    float nibHz = Mathf.Clamp(Mathf.Lerp(hzFrom[s], hzTo[s], sp) + arc * 190f, 1800f, 4200f);
                    float tipHz = Mathf.Clamp(nibHz * 1.12f, 2050f, 4200f);
                    float woodHz = Mathf.Clamp(woodHzArr[s] * (0.96f + 0.08f * arc), 520f, 780f);

                    float nib = nibSvf.ProcessBandPass(rngNib.NextSigned(), nibHz, 2.15f, sr) * 0.74f;
                    float tip = tipSvf.ProcessBandPass(rngTip.NextSigned(), tipHz, 3.30f, sr) * 0.24f;
                    float wood = woodSvf.ProcessBandPass(rngWood.NextSigned(), woodHz, 3.80f, sr) * 0.30f;

                    data[i] += (nib + tip + wood) * env * tooth * amps[s];
                }
            }

            // Tres discret glissement de main/parchemin + lissage spectral chaleureux
            var rngBed = new ProceduralDsp.DeterministicRng(9643 + v * 89);
            var bedSvf = new ProceduralDsp.StateVariableFilter();
            var cleanHp = new ProceduralDsp.OnePoleHighPass();
            var smoothLp = new ProceduralDsp.OnePoleLowPass();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float bedEnv = ProceduralDsp.AttackDecayEnv(t, 0.08f, dryDuration, 1.3f);
                float bedHz = Mathf.Lerp(1050f, 1380f, Mathf.Sin(Mathf.PI * p));
                float bed = bedSvf.ProcessBandPass(rngBed.NextSigned(), bedHz, 1.25f, sr) * bedEnv * 0.045f;

                float sample = data[i] + bed;
                sample = cleanHp.Process(sample, 165f, sr);
                sample = smoothLp.Process(sample, 5200f, sr);
                data[i] = sample;
            }

            // Courte reverb intime de table d'enlumineur (~1.25s total)
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.08f, 0.32f, 0.68f, 0.11f, 5f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.02f, 0.56f, 0.015f, 0.055f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Lavis d'aquarelle humide sur papier coton (cinematique d'histoire):
        // glissement liquide de pinceau (360 -> 1350 -> 480 Hz) avec ondulation d'eau
        // + 3 a 4 micro-gouttelettes douces + queue d'absorption aerienne (~0.68s).
        public static AudioClip CreateStoryWatercolorSplashClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 0.56f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            int v = variant & 1;
            var rngWash = new ProceduralDsp.DeterministicRng(9719 + v * 137);
            var rngBody = new ProceduralDsp.DeterministicRng(9767 + v * 149);
            var rngSoak = new ProceduralDsp.DeterministicRng(9811 + v * 163);
            var rngMist = new ProceduralDsp.DeterministicRng(9857 + v * 179);

            var washSvf = new ProceduralDsp.StateVariableFilter();
            var bodySvf = new ProceduralDsp.StateVariableFilter();
            var soakSvf = new ProceduralDsp.StateVariableFilter();
            var mistSvf = new ProceduralDsp.StateVariableFilter();

            float brushDur = v == 0 ? 0.43f : 0.46f;
            float peakFrac = v == 0 ? 0.36f : 0.40f;
            float rippleRateA = v == 0 ? 9.5f : 10.8f;
            float rippleRateB = v == 0 ? 17.3f : 15.6f;

            // Couche 1: glissement liquide de pinceau + Couche 3: absorption aerienne du papier coton
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                float washSample = 0f;
                if (t < brushDur)
                {
                    float bp = t / brushDur;
                    float washHz;
                    if (bp < peakFrac)
                    {
                        float rp = bp / peakFrac;
                        float ease = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * rp);
                        washHz = Mathf.Lerp(360f, 1350f, ease);
                    }
                    else
                    {
                        float dp = (bp - peakFrac) / Mathf.Max(0.01f, 1f - peakFrac);
                        float ease = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * dp);
                        washHz = Mathf.Lerp(1350f, 480f, ease);
                    }

                    float ripple = 0.78f
                        + 0.14f * Mathf.Sin(ProceduralDsp.TwoPi * rippleRateA * t + v * 1.1f)
                        + 0.08f * Mathf.Sin(ProceduralDsp.TwoPi * rippleRateB * t + 0.6f);

                    float washEnv = ProceduralDsp.AttackDecayEnv(t, 0.048f, brushDur, 1.55f);
                    float wash = washSvf.ProcessBandPass(rngWash.NextSigned(), washHz, 1.55f, sr) * 0.74f;
                    float body = bodySvf.ProcessBandPass(rngBody.NextSigned(), Mathf.Max(220f, washHz * 0.58f), 1.15f, sr) * 0.34f;
                    washSample = (wash + body) * washEnv * ripple;
                }

                float soakT = Mathf.Max(0f, t - 0.09f);
                float soakDur = dryDuration - 0.09f;
                float soakP = Mathf.Clamp01(soakT / soakDur);
                float soakEnv = ProceduralDsp.AttackDecayEnv(soakT, 0.12f, soakDur, 1.45f);
                float soakHz = Mathf.Lerp(2850f, 1520f, soakP) * (v == 0 ? 1.0f : 1.04f);
                float mistHz = Mathf.Lerp(4100f, 2550f, soakP);
                float soak = soakSvf.ProcessBandPass(rngSoak.NextSigned(), soakHz, 1.40f, sr) * soakEnv * 0.25f;
                float mist = mistSvf.ProcessBandPass(rngMist.NextSigned(), mistHz, 2.15f, sr) * soakEnv * 0.08f;

                data[i] = washSample + soak + mist;
            }

            // Couche 2: 3 a 4 micro-gouttelettes d'eau douces (petites bulles ascendantes arrondies)
            int dropCount = v == 0 ? 4 : 3;
            float[] dropStarts = v == 0
                ? new float[] { 0.095f, 0.175f, 0.265f, 0.360f }
                : new float[] { 0.080f, 0.195f, 0.315f };
            float[] dropDurs = v == 0
                ? new float[] { 0.032f, 0.028f, 0.036f, 0.030f }
                : new float[] { 0.034f, 0.030f, 0.038f };
            float[] dropF0 = v == 0
                ? new float[] { 620f, 790f, 540f, 860f }
                : new float[] { 680f, 580f, 820f };
            float[] dropF1 = v == 0
                ? new float[] { 1180f, 1460f, 1020f, 1540f }
                : new float[] { 1290f, 1100f, 1480f };
            float[] dropAmps = v == 0
                ? new float[] { 0.15f, 0.13f, 0.16f, 0.11f }
                : new float[] { 0.16f, 0.14f, 0.13f };

            for (int d = 0; d < dropCount; d++)
            {
                int startIdx = Mathf.Clamp(Mathf.RoundToInt(dropStarts[d] * sr), 0, total - 1);
                int dropLen = Mathf.Max(1, Mathf.RoundToInt(dropDurs[d] * sr));
                int endIdx = Mathf.Min(total, startIdx + dropLen);
                float dur = dropDurs[d];
                float phase = 0f;

                for (int i = startIdx; i < endIdx; i++)
                {
                    float u = (i - startIdx) / (float)sr;
                    float dp = Mathf.Clamp01(u / dur);
                    float freq = Mathf.Lerp(dropF0[d], dropF1[d], dp * dp);
                    phase += ProceduralDsp.TwoPi * freq / sr;
                    float env = ProceduralDsp.AttackDecayEnv(u, 0.005f, dur, 2.2f);
                    data[i] += ProceduralDsp.Sine(phase) * env * dropAmps[d];
                }
            }

            // Nettoyage grave et veloute aigu
            var cleanHp = new ProceduralDsp.OnePoleHighPass();
            var smoothLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < total; i++)
            {
                float sample = cleanHp.Process(data[i], 105f, sr);
                sample = smoothLp.Process(sample, 5600f, sr);
                data[i] = sample;
            }

            // Queue humide douce sur papier coton (~0.68s total)
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.12f, 0.44f, 0.58f, 0.22f, 7f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.06f, 0.64f, 0.012f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
