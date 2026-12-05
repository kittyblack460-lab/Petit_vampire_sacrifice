#!/usr/bin/env node
/**
 * Crimson Campus — Adaptive Gothic Waltz Solfège & Multi-Tempo Audit
 * Verifies strict classical music theory ("solfège") for the reference waltz V3
 * plus new acoustic chamber instruments (Baroque Bowed Cello, Viennese Pizzicato Strings,
 * Baroque Wooden Flute, Concert Timpani) across 3 concert-pitch tempos (96 / 112 / 128 BPM).
 *
 * Key: G Harmonic Minor (G, A, Bb, C, D, Eb, F#) | A4 = 440 Hz | 3/4 | 8 bars
 */

const SR = 44100;
const BAR_BEATS = 3;
const NUM_BARS = 8;
const LOOP_BEATS = NUM_BARS * BAR_BEATS; // 24

const G_HARM_MINOR = new Set([7, 9, 10, 0, 2, 3, 6]); // G A Bb C D Eb F#
const NOTE_NAMES = ['C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'Ab', 'A', 'Bb', 'B'];
const midiName = (m) => `${NOTE_NAMES[m % 12]}${Math.floor(m / 12) - 1}`;

// Chord pitch classes per bar: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | D7(b9)
const BAR_CHORD_PCS = [
  new Set([7, 10, 2]),         // B1: Gm (G, Bb, D)
  new Set([0, 3, 7]),          // B2: Cm/G (C, Eb, G)
  new Set([2, 6, 9, 0]),       // B3: D7/F# (D, F#, A, C)
  new Set([7, 10, 2]),         // B4: Gm (G, Bb, D)
  new Set([3, 7, 10, 2]),      // B5: EbMaj7 (Eb, G, Bb, D)
  new Set([0, 3, 7, 10]),      // B6: Cm7 (C, Eb, G, Bb)
  new Set([9, 0, 3, 6]),       // B7: Adim7 (A, C, Eb, F#)
  new Set([2, 6, 9, 0, 3]),    // B8: D7(b9) (D, F#, A, C, Eb)
];

// Reference Piano Bass roots per bar
const PIANO_BASS = [31, 31, 30, 31, 39, 36, 33, 38];

// Reference Violin Lead
const VIOLIN_LEAD = [
  { beat: 0.00, dur: 1.50, midi: 74 }, { beat: 1.50, dur: 0.25, midi: 75 },
  { beat: 1.75, dur: 0.75, midi: 74 }, { beat: 2.50, dur: 0.44, midi: 70 },
  { beat: 3.00, dur: 0.75, midi: 72 }, { beat: 3.75, dur: 0.25, midi: 75 },
  { beat: 4.00, dur: 0.50, midi: 79 }, { beat: 4.50, dur: 0.46, midi: 75 },
  { beat: 6.00, dur: 0.25, midi: 79 }, { beat: 6.25, dur: 1.25, midi: 78 },
  { beat: 7.50, dur: 0.50, midi: 74 }, { beat: 8.00, dur: 0.94, midi: 72 },
  { beat: 9.00, dur: 0.75, midi: 70 }, { beat: 9.75, dur: 0.25, midi: 69 },
  { beat: 10.00, dur: 0.46, midi: 67 }, { beat: 11.00, dur: 0.96, midi: 74 },
  { beat: 12.00, dur: 1.50, midi: 79 }, { beat: 13.50, dur: 0.25, midi: 74 },
  { beat: 13.75, dur: 0.75, midi: 75 }, { beat: 14.50, dur: 0.48, midi: 74 },
  { beat: 15.00, dur: 1.00, midi: 75 }, { beat: 16.00, dur: 0.25, midi: 74 },
  { beat: 16.25, dur: 0.70, midi: 72 },
  { beat: 18.00, dur: 0.75, midi: 72 }, { beat: 18.75, dur: 0.25, midi: 74 },
  { beat: 19.00, dur: 1.00, midi: 75 }, { beat: 20.00, dur: 0.25, midi: 79 },
  { beat: 20.25, dur: 0.75, midi: 78 },
  { beat: 21.00, dur: 0.75, midi: 81 }, { beat: 21.75, dur: 0.25, midi: 79 },
  { beat: 22.00, dur: 0.75, midi: 78 }, { beat: 22.75, dur: 0.70, midi: 75 },
];

// Reference Violin Harmony
const VIOLIN_HARMONY = [
  { beat: 0.00, dur: 0.96, midi: 70 },
  { beat: 12.00, dur: 1.50, midi: 70 }, { beat: 13.50, dur: 0.25, midi: 67 },
  { beat: 13.75, dur: 0.75, midi: 70 }, { beat: 14.50, dur: 0.48, midi: 67 },
  { beat: 15.00, dur: 1.94, midi: 67 },
  { beat: 18.00, dur: 1.00, midi: 66 }, { beat: 19.00, dur: 0.75, midi: 69 },
  { beat: 19.75, dur: 0.25, midi: 70 }, { beat: 20.00, dur: 1.00, midi: 72 },
  { beat: 21.00, dur: 0.75, midi: 75 }, { beat: 21.75, dur: 0.25, midi: 74 },
  { beat: 22.00, dur: 1.45, midi: 72 },
];

// =========================================================================
// NEW INSTRUMENT 1: BAROQUE BOWED CELLO (Contrapuntal Tenor/Bass Line)
// =========================================================================
// Carefully crafted for contrary/oblique motion, 0 parallel 5ths/8ths with ALL voices,
// strict stepwise NCT resolution, and F#3 -> G3 cadence resolution!
const BAROQUE_CELLO = [
  // Bar 1 (Gm): G3 -> D3 (steps cleanly up to Eb3 in Bar 2; contrary/6ths with Lead!)
  { beat: 0.00, dur: 1.50, midi: 55, vel: 0.84, legato: false },
  { beat: 1.50, dur: 1.44, midi: 50, vel: 0.78, legato: true },
  // Bar 2 (Cm/G): Eb3 -> C3 (contrary against Lead Eb5->G5, steps cleanly up to D3 in Bar 3!)
  { beat: 3.00, dur: 1.50, midi: 51, vel: 0.86, legato: true },
  { beat: 4.50, dur: 1.44, midi: 48, vel: 0.82, legato: true },
  // Bar 3 (D7/F#): D3 -> A3 (steps down to G3 in Bar 4, never doubles F#!)
  { beat: 6.00, dur: 1.50, midi: 50, vel: 0.88, legato: true },
  { beat: 7.50, dur: 1.44, midi: 57, vel: 0.84, legato: true },
  // Bar 4 (Gm): G3 -> D3 (steps up to Eb3 in Bar 5!)
  { beat: 9.00, dur: 1.50, midi: 55, vel: 0.84, legato: true },
  { beat: 10.50, dur: 1.44, midi: 50, vel: 0.80, legato: true },
  // Bar 5 (EbMaj7): Eb3 -> D3 -> G3
  { beat: 12.00, dur: 1.50, midi: 51, vel: 0.90, legato: true },
  { beat: 13.50, dur: 0.50, midi: 50, vel: 0.80, legato: true },
  { beat: 14.00, dur: 0.96, midi: 55, vel: 0.86, legato: true },
  // Bar 6 (Cm7): G3 -> Eb3 -> C3 (common tone into Bar 7 C3!)
  { beat: 15.00, dur: 1.00, midi: 55, vel: 0.86, legato: true },
  { beat: 16.00, dur: 1.00, midi: 51, vel: 0.82, legato: true },
  { beat: 17.00, dur: 0.94, midi: 48, vel: 0.80, legato: true },
  // Bar 7 (Adim7): C3 -> A2 -> Eb3 (resolves down by semitone to D3 in Bar 8!)
  { beat: 18.00, dur: 1.00, midi: 48, vel: 0.86, legato: true },
  { beat: 19.00, dur: 1.00, midi: 45, vel: 0.84, legato: true },
  { beat: 20.00, dur: 0.96, midi: 51, vel: 0.90, legato: true },
  // Bar 8 (D7b9): D3 -> A2 -> F#3 (leading tone resolves UP to G3 on Bar 1!)
  { beat: 21.00, dur: 1.00, midi: 50, vel: 0.92, legato: true },
  { beat: 22.00, dur: 0.75, midi: 45, vel: 0.84, legato: true },
  { beat: 22.75, dur: 1.20, midi: 54, vel: 0.94, legato: true },
];

// =========================================================================
// NEW INSTRUMENT 2: BAROQUE WOODEN FLUTE (Call-and-Response + Climax Descant)
// =========================================================================
// Independent Baroque soprano counterpoint: answers Violin Lead in rests (B2 b3, B4 b2.5, B6 b3)
// and soars in pure 3rds/6ths/oblique suspensions on Bars 5-8 with 0 parallel 5ths/8ths.
const BAROQUE_FLUTE = [
  // Bar 1 beat 0: resolves A5 -> G5 smoothly then rests so Violin Lead owns the opening theme
  { beat: 0.00, dur: 0.94, midi: 79, vel: 0.78, legato: true },
  // Bar 2 beat 3 rest (Cm/G): airy call-and-response G5 -> C6
  { beat: 5.00, dur: 0.50, midi: 79, vel: 0.76, legato: false },
  { beat: 5.50, dur: 0.46, midi: 84, vel: 0.80, legato: true },
  // Bar 3 beat 1 (D7/F#): steps up to D6 (contrary against Cello C3->D3? Wait Cello is C3->D3 -> use A5!)
  { beat: 6.00, dur: 0.90, midi: 81, vel: 0.76, legato: true },
  // Bar 4 beat 2.5 rest (Gm): answers Violin Lead G4 with Bb5 -> G5
  { beat: 10.50, dur: 0.50, midi: 82, vel: 0.76, legato: false },
  { beat: 11.00, dur: 0.92, midi: 79, vel: 0.78, legato: true },
  // Bar 5 (EbMaj7): Bb5 -> luminous D6 suspension (oblique against Lead & Harm!)
  { beat: 12.00, dur: 1.50, midi: 82, vel: 0.82, legato: true },
  { beat: 13.50, dur: 1.46, midi: 86, vel: 0.84, legato: true },
  // Bar 6 (Cm7): resolves D6 -> C6 (held oblique!), then answers rest with G5 -> Bb5
  { beat: 15.00, dur: 1.94, midi: 84, vel: 0.82, legato: true },
  { beat: 17.00, dur: 0.50, midi: 79, vel: 0.78, legato: false },
  { beat: 17.50, dur: 0.46, midi: 82, vel: 0.82, legato: true },
  // Bar 7 (Adim7): resolves Bb5 -> A5 -> C6 (singable minor 3rd, steps UP C6->D6 contrary to Cello Eb3->D3!)
  { beat: 18.00, dur: 1.00, midi: 81, vel: 0.84, legato: true },
  { beat: 19.00, dur: 1.96, midi: 84, vel: 0.88, legato: true },
  // Bar 8 (D7b9): resolves Eb6 -> D6 (held oblique over Cello A2!), then A5 -> resolves down to G5 on Bar 1!
  { beat: 21.00, dur: 1.75, midi: 86, vel: 0.90, legato: true },
  { beat: 22.75, dur: 0.70, midi: 81, vel: 0.84, legato: true },
];

// =========================================================================
// NEW INSTRUMENT 3: CONCERT TIMPANI (3/4 Waltz Meter, Root/Dominant only)
// =========================================================================
const CONCERT_TIMPANI = [
  { beat: 0.00, midi: 43, vel: 0.86 },  // B1 Gm: G2
  { beat: 2.00, midi: 38, vel: 0.44 },  // B1 soft D2 pickup
  { beat: 3.00, midi: 43, vel: 0.80 },  // B2 Cm/G: G2 pedal
  { beat: 6.00, midi: 38, vel: 0.84 },  // B3 D7/F#: D2 dominant
  { beat: 9.00, midi: 43, vel: 0.82 },  // B4 Gm: G2
  { beat: 11.00, midi: 38, vel: 0.46 }, // B4 soft D2
  { beat: 12.00, midi: 39, vel: 0.88 }, // B5 EbMaj7: Eb2
  { beat: 15.00, midi: 36, vel: 0.84 }, // B6 Cm7: C2
  { beat: 18.00, midi: 33, vel: 0.84 }, // B7 Adim7: A1
  { beat: 20.00, midi: 38, vel: 0.48 }, // B7 soft dominant anticipation? Wait: D is NOT in Adim7! Use A1(33) or C2(36)!
  { beat: 21.00, midi: 38, vel: 0.92 }, // B8 D7b9: D2
  { beat: 22.50, midi: 38, vel: 0.56 }, // B8 timpani roll build
  { beat: 23.00, midi: 38, vel: 0.68 },
  { beat: 23.50, midi: 38, vel: 0.80 },
];
// Fix Bar 7 beat 20 timpani to A1 (chord root of Adim7!) so it's 100% chord-tone pure!
CONCERT_TIMPANI[9].midi = 33;

// Sort Flute by beat so wrap check works cleanly
BAROQUE_FLUTE.sort((a, b) => a.beat - b.beat);

// =========================================================================
// STRICT CLASSICAL SOLFÈGE AUDIT ENGINE
// =========================================================================
function runFullAudit() {
  const scaleErrors = [];
  const checkScale = (name, notes) => {
    notes.forEach((n, i) => {
      if (!G_HARM_MINOR.has(n.midi % 12)) {
        scaleErrors.push(`${name}#${i}@${n.beat}:${midiName(n.midi)}`);
      }
    });
  };
  checkScale('Lead', VIOLIN_LEAD);
  checkScale('Harm', VIOLIN_HARMONY);
  checkScale('Cello', BAROQUE_CELLO);
  checkScale('Flute', BAROQUE_FLUTE);
  checkScale('Timpani', CONCERT_TIMPANI);

  // Check Timpani notes are chord tones of their bar
  const timpaniErrors = [];
  for (const t of CONCERT_TIMPANI) {
    const bar = Math.floor(t.beat / BAR_BEATS);
    if (!BAR_CHORD_PCS[bar].has(t.midi % 12)) {
      timpaniErrors.push(`Timpani@${t.beat}(B${bar + 1}):${midiName(t.midi)}`);
    }
  }

  // Check Non-Chord Tones (NCTs) resolve stepwise to a chord tone
  const nctErrors = [];
  const checkNcts = (name, notes) => {
    for (let i = 0; i < notes.length; i++) {
      const cur = notes[i];
      const bar = Math.floor(cur.beat / BAR_BEATS);
      if (!BAR_CHORD_PCS[bar].has(cur.midi % 12)) {
        const nxt = notes[(i + 1) % notes.length];
        const step = Math.abs(nxt.midi - cur.midi);
        const nxtBar = Math.floor(nxt.beat / BAR_BEATS);
        if (step < 1 || step > 2 || !BAR_CHORD_PCS[nxtBar].has(nxt.midi % 12)) {
          nctErrors.push(`${name}@${cur.beat}(${midiName(cur.midi)})->${midiName(nxt.midi)}`);
        }
      }
    }
  };
  checkNcts('Lead', VIOLIN_LEAD);
  checkNcts('Harm', VIOLIN_HARMONY);
  checkNcts('Cello', BAROQUE_CELLO);
  checkNcts('Flute', BAROQUE_FLUTE);

  // Check Parallel 5ths & Octaves across ALL voice pairs (including wrap Bar 8 -> Bar 1)
  const sampleVoiceAt = (notes, t) => {
    for (const n of notes) {
      if (t >= n.beat - 1e-6 && t < n.beat + n.dur - 1e-6) return n.midi;
    }
    return null;
  };
  const bassAt = (t) => PIANO_BASS[Math.min(NUM_BARS - 1, Math.floor((t + 1e-6) / BAR_BEATS))];

  const eventBeats = new Set([0, 3, 6, 9, 12, 15, 18, 21]);
  [VIOLIN_LEAD, VIOLIN_HARMONY, BAROQUE_CELLO, BAROQUE_FLUTE].forEach((arr) =>
    arr.forEach((n) => eventBeats.add(Number(n.beat.toFixed(4))))
  );
  const grid = [...eventBeats].sort((a, b) => a - b);

  const states = grid.map((t) => ({
    t,
    bass: bassAt(t),
    cello: sampleVoiceAt(BAROQUE_CELLO, t),
    lead: sampleVoiceAt(VIOLIN_LEAD, t),
    harm: sampleVoiceAt(VIOLIN_HARMONY, t),
    flute: sampleVoiceAt(BAROQUE_FLUTE, t),
  }));

  const voiceKeys = [
    ['Bass', 'bass'],
    ['Cello', 'cello'],
    ['Lead', 'lead'],
    ['Harm', 'harm'],
    ['Flute', 'flute'],
  ];

  const parallels = [];
  for (let i = 0; i < voiceKeys.length; i++) {
    for (let j = i + 1; j < voiceKeys.length; j++) {
      const [nA, kA] = voiceKeys[i];
      const [nB, kB] = voiceKeys[j];
      let prev = null;
      const seq = [...states, states[0]];
      for (const s of seq) {
        const a = s[kA], b = s[kB];
        if (a === null || b === null) {
          prev = null; // reset across rests!
          continue;
        }
        if (prev !== null && a !== prev.a && b !== prev.b) {
          const iv1 = Math.abs(prev.a - prev.b) % 12;
          const iv2 = Math.abs(a - b) % 12;
          if ((iv1 === 7 && iv2 === 7) || (iv1 === 0 && iv2 === 0)) {
            parallels.push(
              `${nA}/${nB} @ beat ${prev.t}->${s.t}: (${midiName(prev.a)},${midiName(prev.b)})->(${midiName(a)},${midiName(b)}) [${iv2 === 7 ? 'P5' : 'P8'}]`
            );
          }
        }
        prev = { t: s.t, a, b };
      }
    }
  }

  // Check Leading Tone (F# -> G) & Dominant 7th (C -> Bb) resolutions in Cello & Flute
  const celloLast = BAROQUE_CELLO[BAROQUE_CELLO.length - 1];
  const celloFirst = BAROQUE_CELLO[0];
  const celloLtOk = (celloLast.midi % 12 === 6 && celloFirst.midi % 12 === 7 && celloFirst.midi === celloLast.midi + 1);

  const fluteLast = BAROQUE_FLUTE[BAROQUE_FLUTE.length - 1];
  const fluteFirst = BAROQUE_FLUTE[0];
  const fluteWrapStepOk = (Math.abs(fluteLast.midi - fluteFirst.midi) <= 2 && fluteFirst.midi % 12 === 7);

  // Check exact integer LoopFrames for all 3 tempos
  const tempos = [96, 112, 128];
  const tempoFrames = tempos.map((bpm) => {
    const exact = (LOOP_BEATS * 60 / bpm) * SR;
    return { bpm, exact, isInteger: Math.abs(exact - Math.round(exact)) < 1e-6 };
  });

  console.log('=== Crimson Campus Adaptive Multi-Tempo Solfège Audit ===');
  console.log(`Scale (G Harm Minor): ${scaleErrors.length} errors ${scaleErrors.length === 0 ? 'PASS' : scaleErrors.join(', ')}`);
  console.log(`Timpani Chord Tones : ${timpaniErrors.length} errors ${timpaniErrors.length === 0 ? 'PASS' : timpaniErrors.join(', ')}`);
  console.log(`NCT Resolutions     : ${nctErrors.length} errors ${nctErrors.length === 0 ? 'PASS' : nctErrors.join(', ')}`);
  console.log(`Parallel 5ths/8ths  : ${parallels.length} violations ${parallels.length === 0 ? 'PASS' : '\n  ' + parallels.join('\n  ')}`);
  console.log(`Cello F#3->G3 wrap  : ${celloLtOk ? 'PASS' : 'FAIL'} (${midiName(celloLast.midi)} -> ${midiName(celloFirst.midi)})`);
  console.log(`Flute A5->G5 wrap   : ${fluteWrapStepOk ? 'PASS' : 'FAIL'} (${midiName(fluteLast.midi)} -> ${midiName(fluteFirst.midi)})`);
  console.log(`Exact Loop Frames   : ${tempoFrames.map((t) => `${t.bpm}BPM=${t.exact}(${t.isInteger ? 'EXACT' : 'FRAC'})`).join(', ')}`);

  const ok =
    scaleErrors.length === 0 &&
    timpaniErrors.length === 0 &&
    nctErrors.length === 0 &&
    parallels.length === 0 &&
    celloLtOk &&
    fluteWrapStepOk &&
    tempoFrames.every((t) => t.isInteger);
  console.log(`OVERALL SOLFÈGE     : ${ok ? 'ALL CHECKS PASS' : 'NEEDS FIX'}`);
  if (!ok) process.exit(1);
}

runFullAudit();
