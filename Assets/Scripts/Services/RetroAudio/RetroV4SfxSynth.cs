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
    }
}
