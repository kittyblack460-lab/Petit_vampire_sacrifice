#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03-V3: "Élan Pointé & Balancement de Bal"
 * Rhythmic Elegance Variation of #03 ("Midnight Crimson Waltz"):
 *   - Authentic Viennese-gothic waltz sway (beat 2 anticipated -12ms, beat 3 crisp & airy)
 *   - Rolled bass-to-chord Romantic piano voicings on Bars 1 & 5
 *   - Seductive dotted-waltz & baroque Lombardic-grace 8-bit PWM Violin with breathing rests
 *   - Triplet-turn / broken-waltz Baroque Clavecin (~60% active) with intentional pauses
 *   - Strict classical harmony & solfège: 0 parallel 5ths/8ths, F#->G & C->Bb resolutions
 * Key: G Harmonic Minor (A4 = 440 Hz) | 96 BPM | 3/4 | 8 bars = 15.000000 s (661,500 frames)
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03_v3_dotted_waltz_sway.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100;
const BPM = 96;
const BEAT_SEC = 60 / BPM;             // 0.625 s
const BAR_BEATS = 3;                   // 3/4 waltz time
const BAR_SEC = BEAT_SEC * BAR_BEATS;  // 1.875 s
const NUM_BARS = 8;
const LOOP_BEATS = NUM_BARS * BAR_BEATS; // 24 beats
const LOOP_SEC = NUM_BARS * BAR_SEC;     // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;     // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
const BEAT2_SWAY_SEC = -0.012;                 // -12ms Viennese second-beat anticipation
const BEAT2_SWAY_BEATS = BEAT2_SWAY_SEC / BEAT_SEC;

if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES
const midiToFreq = (midi) => 440 * Math.pow(2, (midi - 69) / 12);

function createRng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function panGains(pan) {
  const angle = (Math.max(-1, Math.min(1, pan)) + 1) * 0.25 * Math.PI;
  return [Math.cos(angle), Math.sin(angle)];
}

function polyBlep(t, dt) {
  if (t < dt) { const x = t / dt; return x + x - x * x - 1.0; }
  if (t > 1.0 - dt) { const x = (t - 1.0) / dt; return x * x + x + x + 1.0; }
  return 0.0;
}

// 3. MIX BUSES (DRY + BALLROOM REVERB SEND)
const dryL = new Float64Array(TOTAL_FRAMES);
const dryR = new Float64Array(TOTAL_FRAMES);
const revInL = new Float64Array(TOTAL_FRAMES);
const revInR = new Float64Array(TOTAL_FRAMES);
const stemNames = ['piano', 'clavecin', 'violinLead', 'violinHarmony', 'chime'];
const stemBuf = Object.fromEntries(stemNames.map((k) => [k, new Float64Array(LOOP_FRAMES)]));

function addStereoSample(idx, l, r, revSend, stemName) {
  dryL[idx] += l;
  dryR[idx] += r;
  revInL[idx] += l * revSend;
  revInR[idx] += r * revSend;
  if (idx >= LOOP_FRAMES && stemName) {
    stemBuf[stemName][idx - LOOP_FRAMES] += 0.5 * (l + r);
  }
}

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.50, seed = 1, reverbSend = 0.24 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const releaseFrames = Math.round(sustainTail * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = midi < 48
    ? Math.max(-0.14, -0.04 - ((48 - midi) / 24) * 0.09)
    : Math.max(-0.24, Math.min(0.34, ((midi - 54) / 24) * 0.30));
  const [gL, gR] = panGains(pan);

  const B = Math.min(0.00072, 0.00009 * Math.pow(f0 / 110, 0.65));
  const maxHarmonics = midi < 48 ? 14 : midi < 66 ? 11 : 8;
  const partials = [];
  const brightExp = 1.62 - 0.52 * velocity;

  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? 1.24 : n === 2 ? 1.08 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(220 / Math.max(45, f0), 0.36);
    const tauFast = (0.42 * pitchScale) / Math.pow(n, 0.92);
    const tauSlow = (2.55 * pitchScale) / Math.pow(n, 1.22);
    const detuneHz = n * f0 * (0.00052 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (tauFast * SR)), decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.58, envSlow: 0.42,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.35 * Math.pow(velocity, 1.32)) / Math.max(1.0, normSum * 0.50);

  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (120 + Math.min(165, f0 * 0.42))) / SR;
  let hammerLp = 0, releaseEnv = 1.0;
  const lpAlpha = 0.14 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.004 + 0.004 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.05, sustainTail * 0.28) * SR));

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx < 0) continue;
    if (idx >= TOTAL_FRAMES) break;

    let sample = 0;
    for (let k = 0; k < partials.length; k++) {
      const p = partials[k];
      sample += (0.62 * Math.sin(p.p1) + 0.38 * Math.sin(p.p2)) * p.amp * (p.envFast + p.envSlow);
      p.p1 += p.w1; p.p2 += p.w2;
      p.envFast *= p.decayFast; p.envSlow *= p.decaySlow;
    }
    if (i < hammerFrames) {
      const u = i / hammerFrames;
      const feltEnv = Math.sin(Math.PI * u) * Math.exp(-u * 4.5);
      hammerLp += lpAlpha * ((rng() * 2 - 1) - hammerLp);
      const thump = Math.sin(i * thumpW) * Math.exp(-u * 5.8);
      sample += (hammerLp * 0.19 + thump * 0.16) * feltEnv * (0.45 + 0.55 * velocity);
    }

    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay;
      env *= releaseEnv;
      if (releaseEnv < 1e-5) break;
    }
    const out = sample * gain * env;
    addStereoSample(idx, out * (gL * 0.90 + gR * 0.10), out * (gR * 0.90 + gL * 0.10), reverbSend, 'piano');
  }
}

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (HARPSICHORD 8' + 4')
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.72, seed = 100, reverbSend = 0.22 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const releaseFrames = Math.round(0.105 * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.12, Math.min(0.54, 0.32 + ((midi - 72) / 36) * 0.18));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pluckPos = 0.138, B = 0.00018;
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * pluckPos));
    const amp = (0.38 + 0.62 * comb) / Math.pow(n, 0.84);
    const tau = (0.98 * Math.pow(440 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.76);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * 0.17));
    const amp = 0.24 * (0.42 + 0.58 * comb) / Math.pow(n, 0.90);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.52 / Math.pow(n, 0.85)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.215 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);

  const quillFrames = Math.round(0.0055 * SR);
  const jackFrames = Math.round(0.0045 * SR);
  const attackFrames = Math.max(1, Math.round(0.0016 * SR));
  const relDecay = Math.exp(-1 / (0.022 * SR));
  const hpCoeff = Math.exp((-TWO_PI * 210) / SR);
  let qBp1 = 0, qBp2 = 0, hpPrevX = 0, hpPrevY = 0, lpStore = 0, releaseEnv = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx < 0) continue;
    if (idx >= TOTAL_FRAMES) break;

    let sample = 0;
    for (let k = 0; k < partials.length; k++) {
      const p = partials[k];
      sample += Math.sin(p.phase) * p.amp * p.env;
      p.phase += p.w; p.env *= p.decay;
    }
    if (i < quillFrames) {
      const u = i / quillFrames;
      qBp1 += 0.42 * ((rng() * 2 - 1) - qBp1);
      qBp2 += 0.12 * (qBp1 - qBp2);
      sample += (qBp1 - qBp2) * 0.72 * Math.sin(Math.PI * u) * Math.exp(-u * 3.2);
    }

    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay;
      env *= releaseEnv;
      const ji = i - holdFrames;
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.032;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.64 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.132, reverbSend = 0.34,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 84, vibCents = 12,
  cutoffBase = 2750, triBlend = 0.33, stemName = 'violinLead',
}) {
  const [gL, gR] = panGains(pan);
  const timeline = [];
  for (let pass = 0; pass < PASSES; pass++) {
    const beatOffset = pass * LOOP_BEATS;
    for (const n of notes) {
      timeline.push({
        startFrame: Math.round((n.beat + beatOffset) * BEAT_SEC * SR),
        endFrame: Math.round((n.beat + n.dur + beatOffset) * BEAT_SEC * SR),
        freq: midiToFreq(n.midi),
        vel: n.vel ?? 0.85,
        legato: Boolean(n.legato),
        breath: Boolean(n.breath),
        grace: Boolean(n.grace),
      });
    }
  }

  let phase = 0, currentFreq = timeline.length > 0 ? timeline[0].freq : 440;
  let noteIdx = 0, active = null, noteAge = 0, env = 0, svfLow = 0, svfBand = 0;
  const pwmOmega = (TWO_PI * pwmRateCyclesPerLoop) / LOOP_FRAMES;
  const vibOmega = (TWO_PI * vibRateCyclesPerLoop) / LOOP_FRAMES;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    while (noteIdx < timeline.length && i >= timeline[noteIdx].startFrame) {
      const nextNote = timeline[noteIdx];
      const wasSilent = !active || env < 0.008;
      if (wasSilent || !nextNote.legato) {
        currentFreq = nextNote.freq;
        if (wasSilent) phase = 0;
      }
      active = nextNote;
      noteAge = 0;
      noteIdx++;
    }

    const inNote = active !== null && i < active.endFrame;
    const noteLen = active ? Math.max(1, active.endFrame - active.startFrame) : 1;

    if (inNote) {
      const glideAlpha = active.grace ? 0.008 : active.legato ? 0.0020 : 0.016;
      currentFreq += (active.freq - currentFreq) * glideAlpha;

      const atkSamples = active.grace ? 0.018 * SR : active.legato ? 0.032 * SR : 0.068 * SR;
      const tailFadeSamples = active.breath ? 0.045 * SR : 0.022 * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.65 * SR) {
        targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      }
      if (noteAge < atkSamples) {
        const u = noteAge / atkSamples;
        targetEnv *= u * u * (3 - 2 * u);
      }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);

      env += (targetEnv - env) * (targetEnv > env ? 0.0048 : 0.0040);
      noteAge++;
    } else {
      env *= 0.9972; // crisp clean rest decay so quarter/eighth rests truly breathe
      if (env < 1e-6) {
        env = 0; svfLow *= 0.99; svfBand *= 0.99;
        continue;
      }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.12 * SR) / (0.17 * SR)));
    const instFreq = currentFreq * Math.pow(2, vibDelay * (vibCents / 1200) * Math.sin(vibOmega * i));
    const duty = 0.34 + 0.13 * Math.sin(pwmOmega * i + 0.4);
    const dt = instFreq / SR;

    let pulse = phase < duty ? 1.0 : -1.0;
    pulse += polyBlep(phase, dt);
    let shifted = phase - duty;
    if (shifted < 0) shifted += 1.0;
    pulse -= polyBlep(shifted, dt);
    pulse -= 2 * duty - 1;

    const tri8 = Math.round((4 * Math.abs(phase - 0.5) - 1) * 15) / 15;
    const rawOsc = pulse * (1 - triBlend) + tri8 * triBlend;

    phase += dt;
    if (phase >= 1.0) phase -= 1.0;

    const cutoff = Math.min(SR * 0.34, cutoffBase + env * 1150);
    const f = 2 * Math.sin((Math.PI * cutoff) / SR);
    const high = rawOsc - svfLow - 0.85 * svfBand;
    svfBand += f * high;
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.55, pan = 0.0, durSec = 1.60, reverbSend = 0.42 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;
  const d1 = Math.exp(-1 / (0.50 * SR)), d2 = Math.exp(-1 / (0.25 * SR)), d3 = Math.exp(-1 / (0.14 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR));
  const gain = 0.155 * velocity;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const bell = Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3;
    const atk = i < atkFrames ? i / atkFrames : 1.0;
    const out = (triNes * 0.72 * e1 + bell) * atk * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — V3 "ÉLAN POINTÉ & BALANCEMENT DE BAL" (G HARMONIC MINOR, 8 BARS)
// Harmonic progression: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | D7(b9)
const BAR_CHORD_PCS = [
  new Set([7, 10, 2]),          // Bar 1: Gm
  new Set([0, 3, 7]),           // Bar 2: Cm/G
  new Set([2, 6, 9, 0]),        // Bar 3: D7/F#
  new Set([7, 10, 2]),          // Bar 4: Gm
  new Set([3, 7, 10, 2]),       // Bar 5: EbMaj7
  new Set([0, 3, 7, 10]),       // Bar 6: Cm7
  new Set([9, 0, 3, 6]),        // Bar 7: Adim7
  new Set([2, 6, 9, 0, 3]),     // Bar 8: D7(b9)
];

// 8A. Viennese-Gothic Piano Accompaniment (Strict Voice-Leading + Beat-2 Anticipation + Airy Beat-3)
const PIANO_BARS = [
  { bass: [31, 43], rollTop: 50, chord: [50, 55, 58], dyn: 0.86 },                               // Bar 1: Gm (rolled)
  { bass: [31, 43], chord: [51, 55, 60], dyn: 0.90 },                                            // Bar 2: Cm/G
  { bass: [30, 42], chord: [50, 54, 57, 60], dyn: 0.96 },                                        // Bar 3: D7/F# (F#->G, C->Bb)
  { bass: [31, 43], chord: [50, 55, 58], dyn: 0.88 },                                            // Bar 4: Gm
  { bass: [39, 51], rollTop: 55, chord: [55, 58, 62], dyn: 1.04 },                               // Bar 5: EbMaj7 (rolled)
  { bass: [36, 48], chord: [51, 55, 58, 60], dyn: 1.00 },                                        // Bar 6: Cm7 (Bb->A)
  { bass: [33, 45], chord: [51, 54, 57, 60], dyn: 1.08 },                                        // Bar 7: Adim7
  { bass: [38, 50], chord: [54, 57, 60, 63], chord3: [50, 54, 57, 60], dyn: 1.12 },              // Bar 8: D7(b9) (F#->G, C->Bb)
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;

    // Beat 1: "OOM" deep pedaled bass octave (graceful rolled bass-to-chord bloom on Bars 1 & 5)
    b.bass.forEach((midi, idx) => {
      const subTrim = midi <= 31 ? 0.88 : 1.0;
      const rollDelay = b.rollTop ? idx * 0.013 : idx * 0.008;
      renderPianoNote({
        startSec: barStart + rollDelay,
        durSec: BEAT_SEC * (bar === 7 ? 2.18 : 2.30),
        midi,
        velocity: Math.min(0.95, (idx === 0 ? 0.82 : 0.69) * dyn * subTrim),
        sustainTail: 0.36,
        seed: 1000 + bar * 31 + idx,
        reverbSend: 0.20,
      });
    });
    if (b.rollTop) {
      renderPianoNote({
        startSec: barStart + 0.028,
        durSec: BEAT_SEC * 1.45,
        midi: b.rollTop,
        velocity: Math.min(0.80, 0.44 * dyn),
        sustainTail: 0.34,
        seed: 1500 + bar * 19,
        reverbSend: 0.24,
      });
    }

    // Beat 2: Viennese-gothic "PAH!" anticipated early by -12ms with gentle expressive emphasis
    b.chord.forEach((midi, idx) => {
      const topAccent = idx === b.chord.length - 1 ? 1.10 : 0.95;
      renderPianoNote({
        startSec: barStart + BEAT_SEC + BEAT2_SWAY_SEC + idx * 0.011,
        durSec: BEAT_SEC * 0.84,
        midi,
        velocity: Math.min(0.94, 0.69 * dyn * topAccent),
        sustainTail: 0.34,
        seed: 2000 + bar * 47 + idx,
        reverbSend: 0.25,
      });
    });

    // Beat 3: "pah." crisp & detached with airy ballroom silence before next bar's OOM
    const chord3 = b.chord3 || b.chord;
    chord3.forEach((midi, idx) => {
      const topAccent = idx === chord3.length - 1 ? 1.06 : 0.92;
      renderPianoNote({
        startSec: barStart + BEAT_SEC * 2.0 + 0.008 + idx * 0.007,
        durSec: BEAT_SEC * 0.44,
        midi,
        velocity: Math.min(0.86, 0.50 * dyn * topAccent),
        sustainTail: 0.16,
        seed: 3000 + bar * 53 + idx,
        reverbSend: 0.23,
      });
    });
  }
}

// 8B. Baroque Clavecin: Triplet-Turn / Broken-Waltz Pulse with Intentional Rests (~55-65% Active)
// Format: [beat, dur, midi, vel] — beat 2 entries align subtly with the -12ms Viennese sway
const B2 = BEAT2_SWAY_BEATS; // -0.0192 beats (-12ms)
const CLAVECIN_SCORE = [
  // Bar 1 (Gm): Baroque triplet mordent on G4 -> short rest -> triplet arpeggio -> detached beat-3 sparkle
  [0.00, 0.16, 67, 0.82], [0.167, 0.16, 66, 0.68], [0.333, 0.24, 67, 0.86],
  [1.00 + B2, 0.26, 70, 0.76], [1.333 + B2, 0.26, 74, 0.70], [1.667 + B2, 0.26, 79, 0.80],
  [2.02, 0.24, 82, 0.78], [2.46, 0.22, 79, 0.66],
  // Bar 2 (Cm/G): Rolled triad -> short rest -> triplet climb -> baroque risposta during Violin beat-3 rest
  [3.00, 0.44, 60, 0.68], [3.03, 0.41, 63, 0.72], [3.06, 0.38, 67, 0.78],
  [4.00 + B2, 0.26, 72, 0.76], [4.333 + B2, 0.26, 75, 0.70], [4.667 + B2, 0.26, 79, 0.82],
  [5.02, 0.22, 84, 0.80], [5.28, 0.20, 79, 0.72], [5.52, 0.22, 75, 0.70],
  // Bar 3 (D7/F#): Rolled D7/F# -> short rest -> triplet flourish -> leading-tone F#4->G4 into Bar 4
  [6.00, 0.44, 66, 0.74], [6.03, 0.41, 69, 0.78], [6.06, 0.38, 72, 0.80], [6.09, 0.35, 74, 0.84],
  [7.00 + B2, 0.26, 74, 0.78], [7.333 + B2, 0.26, 78, 0.76], [7.667 + B2, 0.26, 81, 0.86],
  [8.02, 0.22, 84, 0.82], [8.36, 0.22, 81, 0.74], [8.70, 0.24, 66, 0.78],
  // Bar 4 (Gm): Resolution G4 mordent -> short rest -> light beat-2 bounce -> triplet ascent to EbMaj7
  [9.00, 0.16, 67, 0.82], [9.167, 0.16, 66, 0.66], [9.333, 0.24, 67, 0.84],
  [10.00 + B2, 0.26, 70, 0.72], [10.48, 0.24, 74, 0.76],
  [11.02, 0.22, 70, 0.72], [11.35, 0.22, 72, 0.76], [11.68, 0.24, 74, 0.82],
  // Bar 5 (EbMaj7): Luminous rolled Maj7 -> short rest -> triplet bloom -> crisp beat-3 turn
  [12.00, 0.46, 63, 0.76], [12.03, 0.43, 67, 0.80], [12.06, 0.40, 70, 0.84], [12.09, 0.37, 74, 0.88],
  [13.00 + B2, 0.26, 70, 0.78], [13.333 + B2, 0.26, 74, 0.74], [13.667 + B2, 0.26, 79, 0.86],
  [14.02, 0.22, 82, 0.82], [14.36, 0.22, 79, 0.74], [14.68, 0.22, 74, 0.70],
  // Bar 6 (Cm7): Rolled Cm7 -> short rest -> triplet arch -> baroque risposta during Violin beat-3 rest
  [15.00, 0.44, 60, 0.74], [15.03, 0.41, 63, 0.78], [15.06, 0.38, 67, 0.82], [15.09, 0.35, 70, 0.84],
  [16.00 + B2, 0.26, 75, 0.78], [16.333 + B2, 0.26, 79, 0.76], [16.667 + B2, 0.26, 82, 0.86],
  [17.02, 0.22, 84, 0.84], [17.35, 0.22, 79, 0.74], [17.68, 0.22, 75, 0.72],
  // Bar 7 (Adim7): Crisp dim7 triplet launch -> short rest -> sinuous climb -> sparkling beat-3 turn
  [18.00, 0.18, 69, 0.84], [18.18, 0.18, 72, 0.76], [18.36, 0.20, 75, 0.82],
  [19.00 + B2, 0.26, 78, 0.80], [19.333 + B2, 0.26, 81, 0.86], [19.667 + B2, 0.26, 84, 0.88],
  [20.02, 0.22, 81, 0.82], [20.36, 0.22, 78, 0.78], [20.70, 0.24, 81, 0.86],
  // Bar 8 (D7b9): Dramatic triplet cascade -> short rest -> dim7 descent -> crisp F#4->G4 turnaround
  [21.00, 0.18, 86, 0.92], [21.18, 0.18, 84, 0.82], [21.36, 0.20, 81, 0.86],
  [22.00 + B2, 0.26, 78, 0.84], [22.333 + B2, 0.26, 75, 0.82], [22.667 + B2, 0.26, 72, 0.78],
  [23.02, 0.20, 69, 0.80], [23.36, 0.18, 62, 0.76], [23.68, 0.24, 66, 0.88],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => {
    renderClavecinNote({
      startSec: passStart + beat * BEAT_SEC,
      durSec: dur * BEAT_SEC,
      midi,
      velocity: vel,
      seed: 5000 + idx * 17,
      reverbSend: 0.22,
    });
  });
}

// 8C. 8-Bit Chiptune PWM Violin (Dotted-Waltz + Baroque Lombardic Grace + Crisp Breathing Rests)
// Iconic Track 03 skeleton preserved; rests at Bar 2 b3 (5.0-6.0), Bar 4 b2.5 (10.5-11.0),
// Bar 6 b3 (17.0-18.0), Bar 8 b3.5 (23.5-24.0).
const VIOLIN_LEAD = [
  // Bar 1 (Gm): Dotted quarter D5 + Lombardic Eb5-D5 sigh + detached Bb4
  { beat: 0.00, dur: 1.50, midi: 74, vel: 0.88, legato: false },              // D5
  { beat: 1.50, dur: 0.25, midi: 75, vel: 0.84, legato: true, grace: true },  // Eb5 (upper neighbor)
  { beat: 1.75, dur: 0.75, midi: 74, vel: 0.82, legato: true },               // D5 (Lombardic long)
  { beat: 2.50, dur: 0.44, midi: 70, vel: 0.76, legato: true, breath: true }, // Bb4
  // Bar 2 (Cm/G): Dotted C5 -> Eb5 -> G5 sway peak -> Eb5 | QUARTER REST on Beat 3 (5.00..6.00)
  { beat: 3.00, dur: 0.75, midi: 72, vel: 0.88, legato: false },              // C5
  { beat: 3.75, dur: 0.25, midi: 75, vel: 0.84, legato: true, grace: true },  // Eb5
  { beat: 4.00, dur: 0.50, midi: 79, vel: 0.92, legato: true },               // G5
  { beat: 4.50, dur: 0.46, midi: 75, vel: 0.82, legato: true, breath: true }, // Eb5 -> rest 5.00..6.00
  // Bar 3 (D7/F#): Strong-beat appoggiatura G5 -> F#5 -> D5 -> dominant 7th C5 (resolves C5->Bb4!)
  { beat: 6.00, dur: 0.25, midi: 79, vel: 0.94, legato: false, grace: true }, // G5 (appogg -> F#5)
  { beat: 6.25, dur: 1.25, midi: 78, vel: 0.92, legato: true },               // F#5
  { beat: 7.50, dur: 0.50, midi: 74, vel: 0.82, legato: true },               // D5
  { beat: 8.00, dur: 0.94, midi: 72, vel: 0.80, legato: true, breath: true }, // C5 (dom 7th -> Bb4)
  // Bar 4 (Gm): Dotted Bb4 -> passing A4 -> G4 | EIGHTH REST at Beat 2.5 (10.50..11.00) | D5 pickup
  { beat: 9.00, dur: 0.75, midi: 70, vel: 0.84, legato: false },              // Bb4 (resolves C5)
  { beat: 9.75, dur: 0.25, midi: 69, vel: 0.78, legato: true, grace: true },  // A4 (passing -> G4)
  { beat: 10.00, dur: 0.46, midi: 67, vel: 0.76, legato: true, breath: true }, // G4 -> rest 10.50..11.00
  { beat: 11.00, dur: 0.96, midi: 74, vel: 0.90, legato: false },             // D5 soaring pickup
  // Bar 5 (EbMaj7): Lush dotted G5 + Lombardic D5-Eb5 lift + D5 leading into Bar 6
  { beat: 12.00, dur: 1.50, midi: 79, vel: 0.98, legato: true },              // G5
  { beat: 13.50, dur: 0.25, midi: 74, vel: 0.86, legato: true, grace: true }, // D5
  { beat: 13.75, dur: 0.75, midi: 75, vel: 0.88, legato: true },              // Eb5
  { beat: 14.50, dur: 0.48, midi: 74, vel: 0.84, legato: true },              // D5
  // Bar 6 (Cm7): Eb5 -> strong beat-2 appoggiatura D5 -> C5 | QUARTER REST on Beat 3 (17.00..18.00)
  { beat: 15.00, dur: 1.00, midi: 75, vel: 0.92, legato: true },              // Eb5
  { beat: 16.00, dur: 0.25, midi: 74, vel: 0.86, legato: true, grace: true }, // D5 (appogg -> C5)
  { beat: 16.25, dur: 0.70, midi: 72, vel: 0.84, legato: true, breath: true }, // C5 -> rest 17.00..18.00
  // Bar 7 (Adim7): Dotted climb C5-D5-Eb5 + beat-3 appoggiatura G5 -> F#5
  { beat: 18.00, dur: 0.75, midi: 72, vel: 0.90, legato: false },             // C5
  { beat: 18.75, dur: 0.25, midi: 74, vel: 0.88, legato: true, grace: true }, // D5 (passing -> Eb5)
  { beat: 19.00, dur: 1.00, midi: 75, vel: 0.94, legato: true },              // Eb5
  { beat: 20.00, dur: 0.25, midi: 79, vel: 0.98, legato: true, grace: true }, // G5 (appogg -> F#5)
  { beat: 20.25, dur: 0.75, midi: 78, vel: 0.96, legato: true },              // F#5
  // Bar 8 (D7b9): Dotted climax A5-G5-F#5 -> Eb5 (b9->D5) | EIGHTH REST at Beat 3.5 (23.50..24.00)
  { beat: 21.00, dur: 0.75, midi: 81, vel: 1.00, legato: true },              // A5
  { beat: 21.75, dur: 0.25, midi: 79, vel: 0.90, legato: true, grace: true }, // G5 (passing -> F#5)
  { beat: 22.00, dur: 0.75, midi: 78, vel: 0.94, legato: true },              // F#5
  { beat: 22.75, dur: 0.70, midi: 75, vel: 0.88, legato: true, breath: true }, // Eb5 (b9 -> D5) -> rest 23.50..24.00
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.148, reverbSend: 0.34,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12,
  cutoffBase: 2750, triBlend: 0.33, stemName: 'violinLead',
});

// 8D. Tender 8-Bit Strings Harmony Counter-Voice (Bars 5–8 + Bar 1 Downbeat Cadence Resolution)
const VIOLIN_HARMONY = [
  { beat: 0.00, dur: 0.96, midi: 70, vel: 0.56, legato: false, breath: true }, // Bar 1 b1: Bb4 (resolves C5!)
  { beat: 12.00, dur: 1.50, midi: 70, vel: 0.74, legato: false },              // Bar 5: Bb4
  { beat: 13.50, dur: 0.25, midi: 67, vel: 0.68, legato: true, grace: true },  // G4
  { beat: 13.75, dur: 0.75, midi: 70, vel: 0.70, legato: true },               // Bb4
  { beat: 14.50, dur: 0.48, midi: 67, vel: 0.66, legato: true },               // G4
  { beat: 15.00, dur: 1.94, midi: 67, vel: 0.72, legato: true, breath: true }, // Bar 6: G4 -> rest 17.00..18.00
  { beat: 18.00, dur: 1.00, midi: 66, vel: 0.76, legato: false },              // Bar 7: F#4
  { beat: 19.00, dur: 0.75, midi: 69, vel: 0.80, legato: true },               // A4
  { beat: 19.75, dur: 0.25, midi: 70, vel: 0.78, legato: true, grace: true },  // Bb4 (passing -> C5)
  { beat: 20.00, dur: 1.00, midi: 72, vel: 0.84, legato: true },               // C5
  { beat: 21.00, dur: 0.75, midi: 75, vel: 0.86, legato: true },               // Bar 8: Eb5
  { beat: 21.75, dur: 0.25, midi: 74, vel: 0.80, legato: true, grace: true },  // D5
  { beat: 22.00, dur: 1.45, midi: 72, vel: 0.82, legato: true, breath: true }, // C5 (dom 7th -> Bar 1 Bb4)
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.076, reverbSend: 0.36,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10,
  cutoffBase: 2150, triBlend: 0.45, stemName: 'violinHarmony',
});

// 8E. Delicate 8-Bit Triangle Celesta Sparkles (Synchronized to Dotted-Waltz & Lombardic Swells)
const CHIME_NOTES = [
  { beat: 0.00, midi: 79, vel: 0.58, pan: -0.38 },       // Bar 1: G5
  { beat: 0.05, midi: 86, vel: 0.50, pan: +0.40 },       // Bar 1: D6
  { beat: 4.00 + B2, midi: 91, vel: 0.38, pan: +0.38 },  // Bar 2: G6 (beat-2 sway peak)
  { beat: 6.25, midi: 90, vel: 0.44, pan: -0.42 },       // Bar 3: F#6 (Lombardic landing)
  { beat: 12.00, midi: 82, vel: 0.60, pan: +0.36 },      // Bar 5: Bb5
  { beat: 12.05, midi: 91, vel: 0.52, pan: -0.40 },      // Bar 5: G6
  { beat: 13.75, midi: 86, vel: 0.46, pan: +0.44 },      // Bar 5: D6 (Lombardic lift)
  { beat: 16.25, midi: 84, vel: 0.40, pan: -0.36 },      // Bar 6: C6 (appoggiatura landing)
  { beat: 18.00, midi: 87, vel: 0.48, pan: -0.36 },      // Bar 7: Eb6
  { beat: 20.25, midi: 90, vel: 0.42, pan: +0.40 },      // Bar 7: F#6 (appoggiatura landing)
  { beat: 21.00, midi: 86, vel: 0.58, pan: +0.38 },      // Bar 8: D6
  { beat: 22.00, midi: 90, vel: 0.50, pan: -0.42 },      // Bar 8: F#6
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({
      startSec: passStart + c.beat * BEAT_SEC,
      midi: c.midi, velocity: c.vel, pan: c.pan, durSec: 1.60, reverbSend: 0.42,
    });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(delaySamples, feedback, damp) {
    this.buf = new Float64Array(delaySamples);
    this.idx = 0; this.feedback = feedback; this.damp1 = damp; this.damp2 = 1.0 - damp; this.filterStore = 0;
  }
  process(input) {
    const out = this.buf[this.idx];
    this.filterStore = out * this.damp2 + this.filterStore * this.damp1;
    this.buf[this.idx] = input + this.filterStore * this.feedback;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(delaySamples, feedback = 0.5) {
    this.buf = new Float64Array(delaySamples);
    this.idx = 0; this.feedback = feedback;
  }
  process(input) {
    const bufOut = this.buf[this.idx];
    const out = -input + bufOut;
    this.buf[this.idx] = input + bufOut * this.feedback;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelaySamples = Math.round(0.018 * SR);
  const preBufL = new Float64Array(preDelaySamples);
  const preBufR = new Float64Array(preDelaySamples);
  let preIdx = 0;

  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const stereoSpread = 23, combFeedback = 0.805, combDamp = 0.40;
  const combsL = combLensL.map((len) => new DampedComb(len, combFeedback, combDamp));
  const combsR = combLensL.map((len) => new DampedComb(len + stereoSpread, combFeedback, combDamp));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((len) => new AllpassDiffuser(len, 0.5));
  const apsR = apLensL.map((len) => new AllpassDiffuser(len + stereoSpread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR);
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0;
  const mixL = new Float64Array(TOTAL_FRAMES);
  const mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.036;
  let dryEnergyPass2 = 0, wetEnergyPass2 = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const feedL = inL[i] * 0.78 + inR[i] * 0.22;
    const feedR = inR[i] * 0.78 + inL[i] * 0.22;
    const pdL = preBufL[preIdx], pdR = preBufR[preIdx];
    preBufL[preIdx] = feedL; preBufR[preIdx] = feedR;
    if (++preIdx >= preDelaySamples) preIdx = 0;

    let accL = 0, accR = 0;
    for (let c = 0; c < 8; c++) { accL += combsL[c].process(pdL); accR += combsR[c].process(pdR); }
    for (let a = 0; a < 4; a++) { accL = apsL[a].process(accL); accR = apsR[a].process(accR); }

    const rL = accL * wetGain, rR = accR * wetGain;
    const fL = hpCoeff * (hpYL + rL - hpXL); hpXL = rL; hpYL = fL;
    const fR = hpCoeff * (hpYR + rR - hpXR); hpXR = rR; hpYR = fR;

    mixL[i] = outDryL[i] + fL;
    mixR[i] = outDryR[i] + fR;
    if (i >= LOOP_FRAMES) {
      dryEnergyPass2 += 0.5 * (outDryL[i] * outDryL[i] + outDryR[i] * outDryR[i]);
      wetEnergyPass2 += 0.5 * (fL * fL + fR * fR);
    }
  }
  return { mixL, mixR, dryEnergyPass2, wetEnergyPass2 };
}

// 10. MASTER BUS: SUBTLE WARMTH EQ, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40), w0 = (TWO_PI * freq) / SR;
  const cosW = Math.cos(w0), tsa = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  const s = type === 'low' ? -1 : 1;
  const b0 = A * ((A + 1) + s * (A - 1) * cosW + tsa);
  const b1 = -2 * s * A * ((A - 1) + s * (A + 1) * cosW);
  const b2 = A * ((A + 1) + s * (A - 1) * cosW - tsa);
  const a0 = (A + 1) - s * (A - 1) * cosW + tsa;
  const a1 = 2 * s * ((A - 1) - s * (A + 1) * cosW);
  const a2 = (A + 1) - s * (A - 1) * cosW - tsa;
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 115, 1.0), lowR = createShelf('low', 115, 1.0);
const airL = createShelf('high', 7200, 0.7), airR = createShelf('high', 7200, 0.7);
const dcR = 0.9993;
let dcXL = 0, dcYL = 0, dcXR = 0, dcYR = 0;
const drive = 1.24;
const invTanhDrive = 1.0 / Math.tanh(drive);

for (let i = 0; i < TOTAL_FRAMES; i++) {
  let l = processBiquad(airL, processBiquad(lowL, mixedL[i]));
  let r = processBiquad(airR, processBiquad(lowR, mixedR[i]));
  const mid = 0.5 * (l + r), side = 0.5 * (l - r) * 1.08;
  l = mid + side; r = mid - side;
  const yL = l - dcXL + dcR * dcYL; dcXL = l; dcYL = yL;
  const yR = r - dcXR + dcR * dcYR; dcXR = r; dcYR = yR;
  mixedL[i] = Math.tanh(yL * drive) * invTanhDrive;
  mixedR[i] = Math.tanh(yR * drive) * invTanhDrive;
}

// 11. EXTRACT PASS 2 [661500 .. 1323000) & NORMALIZE TO -1.00 dBFS
const outL = mixedL.subarray(LOOP_FRAMES, TOTAL_FRAMES);
const outR = mixedR.subarray(LOOP_FRAMES, TOTAL_FRAMES);

let peakBefore = 0, hasBadValues = false;
for (let i = 0; i < LOOP_FRAMES; i++) {
  const al = Math.abs(outL[i]), ar = Math.abs(outR[i]);
  if (!Number.isFinite(al) || !Number.isFinite(ar)) { hasBadValues = true; break; }
  if (al > peakBefore) peakBefore = al;
  if (ar > peakBefore) peakBefore = ar;
}
if (hasBadValues || peakBefore === 0) throw new Error(`Invalid audio buffer: bad=${hasBadValues}, peak=${peakBefore}`);

const TARGET_PEAK = Math.pow(10, -1.0 / 20);
const normGain = TARGET_PEAK / peakBefore;
let peakAfter = 0, sumSqL = 0, sumSqR = 0, sumDcL = 0, sumDcR = 0;
for (let i = 0; i < LOOP_FRAMES; i++) {
  const l = outL[i] * normGain, r = outR[i] * normGain;
  outL[i] = l; outR[i] = r;
  const al = Math.abs(l), ar = Math.abs(r);
  if (al > peakAfter) peakAfter = al;
  if (ar > peakAfter) peakAfter = ar;
  sumSqL += l * l; sumSqR += r * r; sumDcL += l; sumDcR += r;
}

const seamDeltaL = Math.abs(outL[0] - outL[LOOP_FRAMES - 1]);
const seamDeltaR = Math.abs(outR[0] - outR[LOOP_FRAMES - 1]);
const maxSeamDelta = Math.max(seamDeltaL, seamDeltaR);
const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
const rmsStereo = Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR));
const rmsStereoDb = 20 * Math.log10(rmsStereo);
const peakDb = 20 * Math.log10(peakAfter);
const maxDc = Math.max(Math.abs(sumDcL / LOOP_FRAMES), Math.abs(sumDcR / LOOP_FRAMES));

// 12. WRITE 16-BIT STEREO PCM WAV (WITH TPDF DITHER)
function writeWav16Stereo(filePath, left, right, sampleRate) {
  const numFrames = left.length, dataSize = numFrames * 4;
  const buffer = Buffer.alloc(44 + dataSize);
  buffer.write('RIFF', 0, 'ascii'); buffer.writeUInt32LE(36 + dataSize, 4);
  buffer.write('WAVE', 8, 'ascii'); buffer.write('fmt ', 12, 'ascii');
  buffer.writeUInt32LE(16, 16); buffer.writeUInt16LE(1, 20); buffer.writeUInt16LE(2, 22);
  buffer.writeUInt32LE(sampleRate, 24); buffer.writeUInt32LE(sampleRate * 4, 28);
  buffer.writeUInt16LE(4, 32); buffer.writeUInt16LE(16, 34);
  buffer.write('data', 36, 'ascii'); buffer.writeUInt32LE(dataSize, 40);

  const ditherRng = createRng(0xC81A504);
  for (let i = 0, offset = 44; i < numFrames; i++, offset += 4) {
    const dL = (ditherRng() - ditherRng()) / 32768, dR = (ditherRng() - ditherRng()) / 32768;
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), offset);
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), offset + 2);
  }
  fs.writeFileSync(filePath, buffer);
  return buffer.length;
}

const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 13. BUILT-IN SOLFÈGE, HARMONY & AUDIO SELF-AUDIT
function runSolfegeAudit() {
  const G_HARM_MINOR = new Set([7, 9, 10, 0, 2, 3, 6]); // G A Bb C D Eb F#
  const scaleErrors = [];
  const checkMidi = (label, m) => { if (!G_HARM_MINOR.has(m % 12)) scaleErrors.push(`${label}:${m}`); };
  PIANO_BARS.forEach((b, i) => {
    b.bass.forEach((m) => checkMidi(`PianoBass.B${i + 1}`, m));
    b.chord.forEach((m) => checkMidi(`PianoChord.B${i + 1}`, m));
    if (b.chord3) b.chord3.forEach((m) => checkMidi(`PianoChord3.B${i + 1}`, m));
    if (b.rollTop) checkMidi(`PianoRoll.B${i + 1}`, b.rollTop);
  });
  CLAVECIN_SCORE.forEach(([, , m], i) => checkMidi(`Clavecin#${i}`, m));
  VIOLIN_LEAD.forEach((n, i) => checkMidi(`Lead#${i}`, n.midi));
  VIOLIN_HARMONY.forEach((n, i) => checkMidi(`Harm#${i}`, n.midi));
  CHIME_NOTES.forEach((c, i) => checkMidi(`Chime#${i}`, c.midi));

  // Parallel 5ths & 8ths check (Bass vs Lead, Bass vs Harmony, Lead vs Harmony, incl. wrap)
  const sampleVoiceAt = (notes, t) => {
    for (const n of notes) if (t >= n.beat - 1e-6 && t < n.beat + n.dur - 1e-6) return n.midi;
    return null;
  };
  const bassAt = (t) => PIANO_BARS[Math.min(NUM_BARS - 1, Math.floor((t + 1e-6) / BAR_BEATS))].bass[0];
  const eventBeats = new Set([0, 3, 6, 9, 12, 15, 18, 21]);
  VIOLIN_LEAD.forEach((n) => eventBeats.add(Number(n.beat.toFixed(4))));
  VIOLIN_HARMONY.forEach((n) => eventBeats.add(Number(n.beat.toFixed(4))));
  const grid = [...eventBeats].sort((a, b) => a - b);

  const states = grid.map((t) => ({
    t, bass: bassAt(t), lead: sampleVoiceAt(VIOLIN_LEAD, t), harm: sampleVoiceAt(VIOLIN_HARMONY, t),
  }));
  const parallels = [];
  const pairs = [['Bass', 'Lead', 'bass', 'lead'], ['Bass', 'Harm', 'bass', 'harm'], ['Lead', 'Harm', 'lead', 'harm']];
  for (const [nA, nB, kA, kB] of pairs) {
    let prev = null;
    const seq = [...states, states[0]]; // include Bar 8 -> Bar 1 wrap
    for (const s of seq) {
      const a = s[kA], b = s[kB];
      if (a === null || b === null) continue;
      if (prev !== null && a !== prev.a && b !== prev.b) {
        const iv1 = Math.abs(prev.a - prev.b) % 12;
        const iv2 = Math.abs(a - b) % 12;
        if ((iv1 === 7 && iv2 === 7) || (iv1 === 0 && iv2 === 0)) {
          parallels.push(`${nA}/${nB} @ beat ${prev.t}->${s.t}: (${prev.a},${prev.b})->(${a},${b}) [${iv2 === 7 ? 'P5' : 'P8'}]`);
        }
      }
      prev = { t: s.t, a, b };
    }
  }

  // Non-chord tone stepwise resolution audit (Lead & Harmony)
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
          nctErrors.push(`${name}@${cur.beat}(${cur.midi})->${nxt.midi}`);
        }
      }
    }
  };
  checkNcts('Lead', VIOLIN_LEAD);
  checkNcts('Harm', VIOLIN_HARMONY);

  // Leading-tone (F# -> G) & Dominant-7th (C -> Bb) resolutions at cadences
  const hasPc = (arr, pc) => arr.some((m) => m % 12 === pc);
  const ltB3toB4 = (PIANO_BARS[2].bass[0] % 12 === 6 && PIANO_BARS[3].bass[0] % 12 === 7)
    && (hasPc(PIANO_BARS[2].chord, 6) && hasPc(PIANO_BARS[3].chord, 7));
  const ltB8toB1 = (hasPc(PIANO_BARS[7].chord3, 6) && hasPc(PIANO_BARS[0].chord, 7))
    && (CLAVECIN_SCORE[CLAVECIN_SCORE.length - 1][2] % 12 === 6 && CLAVECIN_SCORE[0][2] % 12 === 7);
  const dom7B3toB4 = (VIOLIN_LEAD[11].midi === 72 && VIOLIN_LEAD[12].midi === 70)
    && (hasPc(PIANO_BARS[2].chord, 0) && hasPc(PIANO_BARS[3].chord, 10));
  const dom7B8toB1 = (VIOLIN_HARMONY[VIOLIN_HARMONY.length - 1].midi === 72 && VIOLIN_HARMONY[0].midi === 70)
    && (hasPc(PIANO_BARS[7].chord3, 0) && hasPc(PIANO_BARS[0].chord, 10));
  const b9B8toB1 = (VIOLIN_LEAD[VIOLIN_LEAD.length - 1].midi === 75 && VIOLIN_LEAD[0].midi === 74);

  // Clavecin active coverage & Violin Lead rests verification
  const intervals = CLAVECIN_SCORE.map(([b, d]) => [Math.max(0, b), Math.min(LOOP_BEATS, b + d)]).sort((a, b) => a[0] - b[0]);
  let clavActive = 0, curS = -1, curE = -1;
  for (const [s, e] of intervals) {
    if (s > curE) { if (curE > curS) clavActive += curE - curS; curS = s; curE = e; }
    else if (e > curE) curE = e;
  }
  if (curE > curS) clavActive += curE - curS;
  const clavPct = (clavActive / LOOP_BEATS) * 100;

  const restWindows = [
    ['Bar 2 b3', 5.00, 6.00], ['Bar 4 b2.5', 10.50, 11.00],
    ['Bar 6 b3', 17.00, 18.00], ['Bar 8 b3.5', 23.50, 24.00],
  ];
  const restsOk = restWindows.every(([, rs, re]) =>
    VIOLIN_LEAD.every((n) => n.beat + n.dur <= rs + 1e-4 || n.beat >= re - 1e-4));

  return {
    scaleErrors, parallels, nctErrors, ltB3toB4, ltB8toB1, dom7B3toB4, dom7B8toB1, b9B8toB1, clavPct, restsOk,
  };
}

const audit = runSolfegeAudit();
const stemDb = (name) => {
  const buf = stemBuf[name];
  let sumSq = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) sumSq += buf[i] * buf[i];
  const rms = Math.sqrt(sumSq / LOOP_FRAMES) * normGain;
  return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
};
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

const allPass =
  audit.scaleErrors.length === 0 &&
  audit.parallels.length === 0 &&
  audit.nctErrors.length === 0 &&
  audit.ltB3toB4 && audit.ltB8toB1 && audit.dom7B3toB4 && audit.dom7B8toB1 && audit.b9B8toB1 &&
  audit.clavPct >= 55 && audit.clavPct <= 65 &&
  audit.restsOk &&
  LOOP_FRAMES === 661500 &&
  Math.abs(peakDb + 1.0) < 0.02 &&
  rmsStereoDb >= -15.0 && rmsStereoDb <= -13.0 &&
  maxDc < 0.001 && !hasBadValues && maxSeamDelta < 0.015;

console.log('=== Crimson Campus #03-V3: Élan Pointé & Balancement de Bal — Audit ===');
console.log(`Output WAV     : ${OUTPUT_WAV}`);
console.log(`File size      : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Format         : ${SR} Hz, 16-bit PCM Stereo | ${LOOP_FRAMES} frames (${(LOOP_FRAMES / SR).toFixed(6)} s)`);
console.log(`Peak level     : ${peakAfter.toFixed(5)} (${peakDb.toFixed(2)} dBFS) [target -1.00: ${Math.abs(peakDb + 1.0) < 0.02 ? 'PASS' : 'FAIL'}]`);
console.log(`Stereo RMS     : ${rmsStereo.toFixed(5)} (${rmsStereoDb.toFixed(2)} dBFS) [target -15..-13: ${rmsStereoDb >= -15 && rmsStereoDb <= -13 ? 'PASS' : 'FAIL'}]`);
console.log(`Dry / Wet RMS  : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
console.log(`Stems (mono)   : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
console.log(`DC offset      : L=${(sumDcL / LOOP_FRAMES).toExponential(3)}, R=${(sumDcR / LOOP_FRAMES).toExponential(3)} (<0.001: ${maxDc < 0.001 ? 'PASS' : 'FAIL'})`);
console.log(`NaN / Inf      : ${hasBadValues ? 'FAIL' : '0 (PASS)'}`);
console.log(`Loop seam Δ    : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} (<0.015: ${maxSeamDelta < 0.015 ? 'PASS' : 'FAIL'})`);
console.log('--- Solfège & Classical Harmony Audit ---');
console.log(`G Harm Minor   : ${audit.scaleErrors.length} out-of-scale (${audit.scaleErrors.length === 0 ? 'PASS' : audit.scaleErrors.join(', ')})`);
console.log(`Parallel 5/8   : ${audit.parallels.length} violations incl. wrap (${audit.parallels.length === 0 ? 'PASS' : audit.parallels.join(' | ')})`);
console.log(`Appogg / NCTs  : ${audit.nctErrors.length} unresolved (${audit.nctErrors.length === 0 ? 'PASS' : audit.nctErrors.join(', ')})`);
console.log(`Leading F#->G  : B3->B4=${audit.ltB3toB4 ? 'OK' : 'FAIL'}, B8->B1=${audit.ltB8toB1 ? 'OK' : 'FAIL'}`);
console.log(`Dom 7th C->Bb  : B3->B4=${audit.dom7B3toB4 ? 'OK' : 'FAIL'}, B8->B1=${audit.dom7B8toB1 ? 'OK' : 'FAIL'}, b9 Eb->D=${audit.b9B8toB1 ? 'OK' : 'FAIL'}`);
console.log(`Clavecin Act.  : ${audit.clavPct.toFixed(1)}% (target 55-65%: ${audit.clavPct >= 55 && audit.clavPct <= 65 ? 'PASS' : 'FAIL'})`);
console.log(`Lead Rests     : B2 b3, B4 b2.5, B6 b3, B8 b3.5 (${audit.restsOk ? 'PASS' : 'FAIL'})`);
console.log(`OVERALL STATUS : ${allPass ? 'ALL CHECKS PASS' : 'NEEDS TUNING'}`);
if (!allPass) process.exitCode = 1;
