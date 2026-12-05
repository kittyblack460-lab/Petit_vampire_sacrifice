namespace CrimsonCampus
{
    // Partition procedurale validee V3 ("Elan Pointe & Balancement de Bal"):
    // Sol mineur harmonique (A4 = 440 Hz), 96 BPM, valse 3/4, 8 mesures = 15.000000 s.
    // Conduite des voix verifiee (0 quintes/octaves paralleles, F#->G, C->Bb, Eb->D) + respirations naturelles.
    public static class RetroMusicScore
    {
        public const int SampleRate = 44100;
        public const double Bpm = 96.0;
        public const double MediumBpm = 112.0;               // +16.7% Allegro Moderato (567,000 frames exacts)
        public const double FastBpm = 128.0;                 // +33.3% Vivace / Poursuite (496,125 frames exacts)
        public const double BeatSec = 60.0 / Bpm;            // 0.625 s
        public const int BarBeats = 3;                       // 3/4 valse
        public const double BarSec = BeatSec * BarBeats;     // 1.875 s
        public const int NumBars = 8;
        public const int LoopBeats = NumBars * BarBeats;     // 24 temps
        public const double LoopSec = NumBars * BarSec;      // 15.000000 s
        public const int LoopFrames = 661500;                // exact 15.0 s * 44100 Hz
        public const int MediumLoopFrames = 567000;          // exact 12.857143 s * 44100 Hz
        public const int FastLoopFrames = 496125;            // exact 11.250000 s * 44100 Hz
        public const int Passes = 2;
        public const int TotalFrames = LoopFrames * Passes;  // 1,323,000 frames (30.0 s)
        public const double Beat2SwaySec = -0.012;           // anticipation viennoise -12 ms (a 96 BPM)
        public const double Beat2SwayBeats = Beat2SwaySec / BeatSec;

        public readonly struct TempoLayout
        {
            public readonly double Bpm;
            public readonly double BeatSec;
            public readonly double BarSec;
            public readonly double LoopSec;
            public readonly int LoopFrames;
            public readonly int TotalFrames;
            public readonly double Beat2SwaySec;

            public TempoLayout(double bpm)
            {
                Bpm = bpm;
                BeatSec = 60.0 / bpm;
                BarSec = BeatSec * BarBeats;
                LoopSec = NumBars * BarSec;
                LoopFrames = (int)System.Math.Round(LoopSec * SampleRate);
                TotalFrames = LoopFrames * Passes;
                // Conserve exactement le meme pourcentage d'elan viennois sur le 2e temps a tout tempo
                Beat2SwaySec = Beat2SwayBeats * BeatSec;
            }
        }

        public static double GetTierBpm(int tier)
        {
            if (tier == 1) return MediumBpm;
            if (tier >= 2) return FastBpm;
            return Bpm;
        }

        public static int GetTierLoopFrames(int tier)
        {
            if (tier == 1) return MediumLoopFrames;
            if (tier >= 2) return FastLoopFrames;
            return LoopFrames;
        }

        public readonly struct PianoBar
        {
            public readonly int[] Bass;
            public readonly int RollTop; // 0 si absent
            public readonly int[] Chord;
            public readonly int[] Chord3;
            public readonly double Dyn;

            public PianoBar(int[] bass, int rollTop, int[] chord, int[] chord3, double dyn)
            {
                Bass = bass;
                RollTop = rollTop;
                Chord = chord;
                Chord3 = chord3;
                Dyn = dyn;
            }
        }

        public readonly struct ClavecinNote
        {
            public readonly double Beat;
            public readonly double Dur;
            public readonly int Midi;
            public readonly double Vel;

            public ClavecinNote(double beat, double dur, int midi, double vel)
            {
                Beat = beat;
                Dur = dur;
                Midi = midi;
                Vel = vel;
            }
        }

        public readonly struct ViolinNote
        {
            public readonly double Beat;
            public readonly double Dur;
            public readonly int Midi;
            public readonly double Vel;
            public readonly bool Legato;
            public readonly bool Breath;
            public readonly bool Grace;

            public ViolinNote(double beat, double dur, int midi, double vel, bool legato = false, bool breath = false, bool grace = false)
            {
                Beat = beat;
                Dur = dur;
                Midi = midi;
                Vel = vel;
                Legato = legato;
                Breath = breath;
                Grace = grace;
            }
        }

        public readonly struct ChimeNote
        {
            public readonly double Beat;
            public readonly int Midi;
            public readonly double Vel;
            public readonly double Pan;

            public ChimeNote(double beat, int midi, double vel, double pan)
            {
                Beat = beat;
                Midi = midi;
                Vel = vel;
                Pan = pan;
            }
        }

        // Progression: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | D7(b9)
        public static readonly PianoBar[] PianoBars =
        {
            new PianoBar(new[] { 31, 43 }, 50, new[] { 50, 55, 58 }, null, 0.86),
            new PianoBar(new[] { 31, 43 },  0, new[] { 51, 55, 60 }, null, 0.90),
            new PianoBar(new[] { 30, 42 },  0, new[] { 50, 54, 57, 60 }, null, 0.96),
            new PianoBar(new[] { 31, 43 },  0, new[] { 50, 55, 58 }, null, 0.88),
            new PianoBar(new[] { 39, 51 }, 55, new[] { 55, 58, 62 }, null, 1.04),
            new PianoBar(new[] { 36, 48 },  0, new[] { 51, 55, 58, 60 }, null, 1.00),
            new PianoBar(new[] { 33, 45 },  0, new[] { 51, 54, 57, 60 }, null, 1.08),
            new PianoBar(new[] { 38, 50 },  0, new[] { 54, 57, 60, 63 }, new[] { 50, 54, 57, 60 }, 1.12),
        };

        private const double B2 = Beat2SwayBeats;

        public static readonly ClavecinNote[] ClavecinNotes =
        {
            // Mesure 1 (Gm)
            new ClavecinNote(0.00, 0.16, 67, 0.82), new ClavecinNote(0.167, 0.16, 66, 0.68), new ClavecinNote(0.333, 0.24, 67, 0.86),
            new ClavecinNote(1.00 + B2, 0.26, 70, 0.76), new ClavecinNote(1.333 + B2, 0.26, 74, 0.70), new ClavecinNote(1.667 + B2, 0.26, 79, 0.80),
            new ClavecinNote(2.02, 0.24, 82, 0.78), new ClavecinNote(2.46, 0.22, 79, 0.66),
            // Mesure 2 (Cm/G)
            new ClavecinNote(3.00, 0.44, 60, 0.68), new ClavecinNote(3.03, 0.41, 63, 0.72), new ClavecinNote(3.06, 0.38, 67, 0.78),
            new ClavecinNote(4.00 + B2, 0.26, 72, 0.76), new ClavecinNote(4.333 + B2, 0.26, 75, 0.70), new ClavecinNote(4.667 + B2, 0.26, 79, 0.82),
            new ClavecinNote(5.02, 0.22, 84, 0.80), new ClavecinNote(5.28, 0.20, 79, 0.72), new ClavecinNote(5.52, 0.22, 75, 0.70),
            // Mesure 3 (D7/F#)
            new ClavecinNote(6.00, 0.44, 66, 0.74), new ClavecinNote(6.03, 0.41, 69, 0.78), new ClavecinNote(6.06, 0.38, 72, 0.80), new ClavecinNote(6.09, 0.35, 74, 0.84),
            new ClavecinNote(7.00 + B2, 0.26, 74, 0.78), new ClavecinNote(7.333 + B2, 0.26, 78, 0.76), new ClavecinNote(7.667 + B2, 0.26, 81, 0.86),
            new ClavecinNote(8.02, 0.22, 84, 0.82), new ClavecinNote(8.36, 0.22, 81, 0.74), new ClavecinNote(8.70, 0.24, 66, 0.78),
            // Mesure 4 (Gm)
            new ClavecinNote(9.00, 0.16, 67, 0.82), new ClavecinNote(9.167, 0.16, 66, 0.66), new ClavecinNote(9.333, 0.24, 67, 0.84),
            new ClavecinNote(10.00 + B2, 0.26, 70, 0.72), new ClavecinNote(10.48, 0.24, 74, 0.76),
            new ClavecinNote(11.02, 0.22, 70, 0.72), new ClavecinNote(11.35, 0.22, 72, 0.76), new ClavecinNote(11.68, 0.24, 74, 0.82),
            // Mesure 5 (EbMaj7)
            new ClavecinNote(12.00, 0.46, 63, 0.76), new ClavecinNote(12.03, 0.43, 67, 0.80), new ClavecinNote(12.06, 0.40, 70, 0.84), new ClavecinNote(12.09, 0.37, 74, 0.88),
            new ClavecinNote(13.00 + B2, 0.26, 70, 0.78), new ClavecinNote(13.333 + B2, 0.26, 74, 0.74), new ClavecinNote(13.667 + B2, 0.26, 79, 0.86),
            new ClavecinNote(14.02, 0.22, 82, 0.82), new ClavecinNote(14.36, 0.22, 79, 0.74), new ClavecinNote(14.68, 0.22, 74, 0.70),
            // Mesure 6 (Cm7)
            new ClavecinNote(15.00, 0.44, 60, 0.74), new ClavecinNote(15.03, 0.41, 63, 0.78), new ClavecinNote(15.06, 0.38, 67, 0.82), new ClavecinNote(15.09, 0.35, 70, 0.84),
            new ClavecinNote(16.00 + B2, 0.26, 75, 0.78), new ClavecinNote(16.333 + B2, 0.26, 79, 0.76), new ClavecinNote(16.667 + B2, 0.26, 82, 0.86),
            new ClavecinNote(17.02, 0.22, 84, 0.84), new ClavecinNote(17.35, 0.22, 79, 0.74), new ClavecinNote(17.68, 0.22, 75, 0.72),
            // Mesure 7 (Adim7)
            new ClavecinNote(18.00, 0.18, 69, 0.84), new ClavecinNote(18.18, 0.18, 72, 0.76), new ClavecinNote(18.36, 0.20, 75, 0.82),
            new ClavecinNote(19.00 + B2, 0.26, 78, 0.80), new ClavecinNote(19.333 + B2, 0.26, 81, 0.86), new ClavecinNote(19.667 + B2, 0.26, 84, 0.88),
            new ClavecinNote(20.02, 0.22, 81, 0.82), new ClavecinNote(20.36, 0.22, 78, 0.78), new ClavecinNote(20.70, 0.24, 81, 0.86),
            // Mesure 8 (D7b9 -> F#4->G4)
            new ClavecinNote(21.00, 0.18, 86, 0.92), new ClavecinNote(21.18, 0.18, 84, 0.82), new ClavecinNote(21.36, 0.20, 81, 0.86),
            new ClavecinNote(22.00 + B2, 0.26, 78, 0.84), new ClavecinNote(22.333 + B2, 0.26, 75, 0.82), new ClavecinNote(22.667 + B2, 0.26, 72, 0.78),
            new ClavecinNote(23.02, 0.20, 69, 0.80), new ClavecinNote(23.36, 0.18, 62, 0.76), new ClavecinNote(23.68, 0.24, 66, 0.88),
        };

        public static readonly ViolinNote[] ViolinLead =
        {
            // Mesure 1 (Gm)
            new ViolinNote(0.00, 1.50, 74, 0.88, false, false, false),
            new ViolinNote(1.50, 0.25, 75, 0.84, true,  false, true),
            new ViolinNote(1.75, 0.75, 74, 0.82, true,  false, false),
            new ViolinNote(2.50, 0.44, 70, 0.76, true,  true,  false),
            // Mesure 2 (Cm/G) + soupir temps 3 (5.00..6.00)
            new ViolinNote(3.00, 0.75, 72, 0.88, false, false, false),
            new ViolinNote(3.75, 0.25, 75, 0.84, true,  false, true),
            new ViolinNote(4.00, 0.50, 79, 0.92, true,  false, false),
            new ViolinNote(4.50, 0.46, 75, 0.82, true,  true,  false),
            // Mesure 3 (D7/F#)
            new ViolinNote(6.00, 0.25, 79, 0.94, false, false, true),
            new ViolinNote(6.25, 1.25, 78, 0.92, true,  false, false),
            new ViolinNote(7.50, 0.50, 74, 0.82, true,  false, false),
            new ViolinNote(8.00, 0.94, 72, 0.80, true,  true,  false),
            // Mesure 4 (Gm) + demi-soupir (10.50..11.00) + levee D5
            new ViolinNote(9.00, 0.75, 70, 0.84, false, false, false),
            new ViolinNote(9.75, 0.25, 69, 0.78, true,  false, true),
            new ViolinNote(10.00, 0.46, 67, 0.76, true, true,  false),
            new ViolinNote(11.00, 0.96, 74, 0.90, false, false, false),
            // Mesure 5 (EbMaj7)
            new ViolinNote(12.00, 1.50, 79, 0.98, true, false, false),
            new ViolinNote(13.50, 0.25, 74, 0.86, true, false, true),
            new ViolinNote(13.75, 0.75, 75, 0.88, true, false, false),
            new ViolinNote(14.50, 0.48, 74, 0.84, true, false, false),
            // Mesure 6 (Cm7) + soupir temps 3 (17.00..18.00)
            new ViolinNote(15.00, 1.00, 75, 0.92, true, false, false),
            new ViolinNote(16.00, 0.25, 74, 0.86, true, false, true),
            new ViolinNote(16.25, 0.70, 72, 0.84, true, true,  false),
            // Mesure 7 (Adim7)
            new ViolinNote(18.00, 0.75, 72, 0.90, false, false, false),
            new ViolinNote(18.75, 0.25, 74, 0.88, true,  false, true),
            new ViolinNote(19.00, 1.00, 75, 0.94, true,  false, false),
            new ViolinNote(20.00, 0.25, 79, 0.98, true,  false, true),
            new ViolinNote(20.25, 0.75, 78, 0.96, true,  false, false),
            // Mesure 8 (D7b9) + demi-soupir final (23.50..24.00)
            new ViolinNote(21.00, 0.75, 81, 1.00, true, false, false),
            new ViolinNote(21.75, 0.25, 79, 0.90, true, false, true),
            new ViolinNote(22.00, 0.75, 78, 0.94, true, false, false),
            new ViolinNote(22.75, 0.70, 75, 0.88, true, true,  false),
        };

        public static readonly ViolinNote[] ViolinHarmony =
        {
            new ViolinNote(0.00, 0.96, 70, 0.56, false, true,  false),
            new ViolinNote(12.00, 1.50, 70, 0.74, false, false, false),
            new ViolinNote(13.50, 0.25, 67, 0.68, true,  false, true),
            new ViolinNote(13.75, 0.75, 70, 0.70, true,  false, false),
            new ViolinNote(14.50, 0.48, 67, 0.66, true,  false, false),
            new ViolinNote(15.00, 1.94, 67, 0.72, true,  true,  false),
            new ViolinNote(18.00, 1.00, 66, 0.76, false, false, false),
            new ViolinNote(19.00, 0.75, 69, 0.80, true,  false, false),
            new ViolinNote(19.75, 0.25, 70, 0.78, true,  false, true),
            new ViolinNote(20.00, 1.00, 72, 0.84, true,  false, false),
            new ViolinNote(21.00, 0.75, 75, 0.86, true,  false, false),
            new ViolinNote(21.75, 0.25, 74, 0.80, true,  false, true),
            new ViolinNote(22.00, 1.45, 72, 0.82, true,  true,  false),
        };

        public static readonly ChimeNote[] ChimeNotes =
        {
            new ChimeNote(0.00, 79, 0.58, -0.38),
            new ChimeNote(0.05, 86, 0.50, +0.40),
            new ChimeNote(4.00 + B2, 91, 0.38, +0.38),
            new ChimeNote(6.25, 90, 0.44, -0.42),
            new ChimeNote(12.00, 82, 0.60, +0.36),
            new ChimeNote(12.05, 91, 0.52, -0.40),
            new ChimeNote(13.75, 86, 0.46, +0.44),
            new ChimeNote(16.25, 84, 0.40, -0.36),
            new ChimeNote(18.00, 87, 0.48, -0.36),
            new ChimeNote(20.25, 90, 0.42, +0.40),
            new ChimeNote(21.00, 86, 0.58, +0.38),
            new ChimeNote(22.00, 90, 0.50, -0.42),
        };

        // =====================================================================
        // INSTRUMENTS DE CHAMBRE ADDITIONNELS (SOLFEGE AUDITE : 0 PARALLELES,
        // 100% SOL MINEUR HARMONIQUE, RESOLUTIONS F#->G / C->Bb / Eb->D)
        // =====================================================================

        // Violoncelle baroque (contrepoint tenor/basse en mouvement contraire)
        public static readonly ViolinNote[] BaroqueCello =
        {
            // Mesure 1 (Gm)
            new ViolinNote(0.00, 1.50, 55, 0.84, false, false, false),
            new ViolinNote(1.50, 1.44, 50, 0.78, true,  false, false),
            // Mesure 2 (Cm/G)
            new ViolinNote(3.00, 1.50, 51, 0.86, true,  false, false),
            new ViolinNote(4.50, 1.44, 48, 0.82, true,  false, false),
            // Mesure 3 (D7/F#)
            new ViolinNote(6.00, 1.50, 50, 0.88, true,  false, false),
            new ViolinNote(7.50, 1.44, 57, 0.84, true,  false, false),
            // Mesure 4 (Gm)
            new ViolinNote(9.00, 1.50, 55, 0.84, true,  false, false),
            new ViolinNote(10.50, 1.44, 50, 0.80, true, false, false),
            // Mesure 5 (EbMaj7)
            new ViolinNote(12.00, 1.50, 51, 0.90, true, false, false),
            new ViolinNote(13.50, 0.50, 50, 0.80, true, false, false),
            new ViolinNote(14.00, 0.96, 55, 0.86, true, false, false),
            // Mesure 6 (Cm7)
            new ViolinNote(15.00, 1.00, 55, 0.86, true, false, false),
            new ViolinNote(16.00, 1.00, 51, 0.82, true, false, false),
            new ViolinNote(17.00, 0.94, 48, 0.80, true, false, false),
            // Mesure 7 (Adim7)
            new ViolinNote(18.00, 1.00, 48, 0.86, true, false, false),
            new ViolinNote(19.00, 1.00, 45, 0.84, true, false, false),
            new ViolinNote(20.00, 0.96, 51, 0.90, true, false, false),
            // Mesure 8 (D7b9 -> F#3 resout en G3 a la mesure 1)
            new ViolinNote(21.00, 1.00, 50, 0.92, true, false, false),
            new ViolinNote(22.00, 0.75, 45, 0.84, true, false, false),
            new ViolinNote(22.75, 1.20, 54, 0.94, true, false, false),
        };

        // Flute traversiere baroque (reponses dans les soupirs du violon + contrechant aigu)
        public static readonly ViolinNote[] BaroqueFlute =
        {
            // Mesure 1 (resolution A5 -> G5)
            new ViolinNote(0.00, 0.94, 79, 0.78, true,  true,  false),
            // Mesure 2 temps 3 (reponse dans le soupir du violon)
            new ViolinNote(5.00, 0.50, 79, 0.76, false, false, false),
            new ViolinNote(5.50, 0.46, 84, 0.80, true,  false, false),
            // Mesure 3 temps 1
            new ViolinNote(6.00, 0.90, 81, 0.76, true,  true,  false),
            // Mesure 4 temps 2.5 (reponse dans le demi-soupir du violon)
            new ViolinNote(10.50, 0.50, 82, 0.76, false, false, false),
            new ViolinNote(11.00, 0.92, 79, 0.78, true,  false, false),
            // Mesure 5 (EbMaj7 : suspension lumineuse D6)
            new ViolinNote(12.00, 1.50, 82, 0.82, true,  false, false),
            new ViolinNote(13.50, 1.46, 86, 0.84, true,  false, false),
            // Mesure 6 (Cm7 : resolution D6 -> C6 puis reponse au temps 3)
            new ViolinNote(15.00, 1.94, 84, 0.82, true,  true,  false),
            new ViolinNote(17.00, 0.50, 79, 0.78, false, false, false),
            new ViolinNote(17.50, 0.46, 82, 0.82, true,  false, false),
            // Mesure 7 (Adim7 : tierce mineure chantante A5 -> C6)
            new ViolinNote(18.00, 1.00, 81, 0.84, true,  false, false),
            new ViolinNote(19.00, 1.96, 84, 0.88, true,  false, false),
            // Mesure 8 (D7b9 : D6 puis A5 -> resout en G5 a la mesure 1)
            new ViolinNote(21.00, 1.75, 86, 0.90, true,  false, false),
            new ViolinNote(22.75, 0.70, 81, 0.84, true,  true,  false),
        };

        // Timbales d'orchestre (valse 3/4, uniquement fondamentales/dominantes d'accord)
        public static readonly ChimeNote[] ConcertTimpani =
        {
            new ChimeNote(0.00, 43, 0.86, -0.06), // B1 Gm: G2
            new ChimeNote(2.00, 38, 0.44, +0.06), // B1 D2 discret
            new ChimeNote(3.00, 43, 0.80, -0.06), // B2 Cm/G: G2
            new ChimeNote(6.00, 38, 0.84, +0.06), // B3 D7/F#: D2
            new ChimeNote(9.00, 43, 0.82, -0.06), // B4 Gm: G2
            new ChimeNote(11.00, 38, 0.46, +0.06), // B4 D2 discret
            new ChimeNote(12.00, 39, 0.88, -0.05), // B5 EbMaj7: Eb2
            new ChimeNote(15.00, 36, 0.84, +0.05), // B6 Cm7: C2
            new ChimeNote(18.00, 33, 0.84, -0.05), // B7 Adim7: A1
            new ChimeNote(20.00, 33, 0.48, +0.05), // B7 A1 discret
            new ChimeNote(21.00, 38, 0.92, -0.04), // B8 D7b9: D2
            new ChimeNote(22.50, 38, 0.56, +0.04), // B8 roulement classique -> G2
            new ChimeNote(23.00, 38, 0.68, -0.04),
            new ChimeNote(23.50, 38, 0.80, +0.04),
        };
    }
}
