#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03-V4:
 * "Référence 03 — Clavecin Noble & Contre-Chant (Accordage 432 Hz)"
 * Gothic Vampire 3/4 Waltz: Piano + Elevated Baroque Clavecin + 8-Bit PWM Violin + Harmony + Celesta
 * Key: G Harmonic Minor (G, A, Bb, C, D, Eb, F#) | Tuning: A4 = 432.0 Hz | 96 BPM | 3/4 | 8 bars = 15.000000 s
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: renders 2 consecutive passes (30.000s = 1,323,000 frames) and extracts Pass 2 [661500..1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03_v4_baroque_clavecin_432.wav');

// 1. GLOBAL TIMING, TUNING & LOOP CONSTANTS
const SR = 44100;
const TUNING_A4 = 432.0;               // Warm 432 Hz reference tuning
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
if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES
const midiToFreq = (midi) => TUNING_A4 * Math.pow(2, (midi - 69) / 12);

function createRng(seed) {
  let a = seed >>> 0;
  return function next() {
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
  if (idx >= LOOP_FRAMES && stemName) stemBuf[stemName][idx - LOOP_FRAMES] += 0.5 * (l + r);
}

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.55, seed = 1, reverbSend = 0.24 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(sustainTail * SR);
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
  const gain = (0.335 * Math.pow(velocity, 1.32)) / Math.max(1.0, normSum * 0.50);

  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (120 + Math.min(165, f0 * 0.42))) / SR;
  const lpAlpha = 0.14 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.004 + 0.004 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.06, sustainTail * 0.28) * SR));
  let hammerLp = 0, releaseEnv = 1.0;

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

// 5. INSTRUMENT 2: ELEVATED NOBLE BAROQUE CLAVECIN (+1.5 dB PRESENCE & PRISTINE CRISPNESS)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.76, seed = 100, reverbSend = 0.21 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.105 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.14, Math.min(0.52, 0.30 + ((midi - 72) / 36) * 0.18));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pluckPos = 0.134;
  const B = 0.00017;

  // 8' primary manual
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.43) break;
    const comb = Math.abs(Math.sin(Math.PI * n * pluckPos));
    const amp = (0.36 + 0.64 * comb) / Math.pow(n, 0.81);
    const tau = (1.02 * Math.pow(432 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.74);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  // 4' octave coupler stop (silver baroque brilliance)
  const f4 = f0 * 2.0006;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.43) break;
    const comb = Math.abs(Math.sin(Math.PI * n * 0.165));
    const amp = 0.275 * (0.42 + 0.58 * comb) / Math.pow(n, 0.87);
    const tau = 0.54 / Math.pow(n, 0.84);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.268 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.35);

  const quillFrames = Math.round(0.0052 * SR);
  const jackFrames = Math.round(0.0042 * SR);
  const attackFrames = Math.max(1, Math.round(0.0014 * SR));
  const relDecay = Math.exp(-1 / (0.021 * SR));
  const hpCoeff = Math.exp((-TWO_PI * 225) / SR);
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
      qBp1 += 0.46 * ((rng() * 2 - 1) - qBp1);
      qBp2 += 0.13 * (qBp1 - qBp2);
      sample += (qBp1 - qBp2) * 0.78 * Math.sin(Math.PI * u) * Math.exp(-u * 3.1);
    }

    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay;
      env *= releaseEnv;
      const ji = i - holdFrames;
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.036;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.72 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE VIOLIN / PWM STRINGS
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.128, reverbSend = 0.34, pwmRateCyclesPerLoop = 3,
  vibRateCyclesPerLoop = 84, vibCents = 12, cutoffBase = 2750, triBlend = 0.33, stemName = 'violinLead',
}) {
  const [gL, gR] = panGains(pan);
  const timeline = [];
  for (let pass = 0; pass < PASSES; pass++) {
    const beatOffset = pass * LOOP_BEATS;
    for (const n of notes) {
      timeline.push({
        startFrame: Math.round((n.beat + beatOffset) * BEAT_SEC * SR),
        endFrame: Math.round((n.beat + n.dur + beatOffset) * BEAT_SEC * SR),
        freq: midiToFreq(n.midi), vel: n.vel ?? 0.85,
        legato: Boolean(n.legato), breath: Boolean(n.breath),
      });
    }
  }

  let phase = 0, currentFreq = timeline.length ? timeline[0].freq : TUNING_A4;
  let noteIdx = 0, active = null, noteAge = 0, env = 0, svfLow = 0, svfBand = 0;
  const pwmOmega = (TWO_PI * pwmRateCyclesPerLoop) / LOOP_FRAMES;
  const vibOmega = (TWO_PI * vibRateCyclesPerLoop) / LOOP_FRAMES;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    while (noteIdx < timeline.length && i >= timeline[noteIdx].startFrame) {
      const nextNote = timeline[noteIdx++];
      const wasSilent = !active || env < 0.008;
      if (wasSilent || !nextNote.legato) {
        currentFreq = nextNote.freq;
        if (wasSilent) phase = 0;
      }
      active = nextNote; noteAge = 0;
    }

    const inNote = active !== null && i < active.endFrame;
    const noteLen = active ? Math.max(1, active.endFrame - active.startFrame) : 1;

    if (inNote) {
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0017 : 0.015);
      const atkSamples = (active.legato ? 0.036 : 0.076) * SR;
      const tailFadeSamples = (active.breath ? 0.056 : 0.024) * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.72 * SR) targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0044 : 0.0038);
      noteAge++;
    } else {
      env *= 0.9974;
      if (env < 1e-6) { env = 0; svfLow *= 0.99; svfBand *= 0.99; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.13 * SR) / (0.18 * SR)));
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
    svfBand += f * (rawOsc - svfLow - 0.85 * svfBand);
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.55, pan = 0.0, durSec = 1.65, reverbSend = 0.42 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  const d1 = Math.exp(-1 / (0.50 * SR)), d2 = Math.exp(-1 / (0.25 * SR)), d3 = Math.exp(-1 / (0.14 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR)), gain = 0.150 * velocity;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const bell = Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3;
    const out = (triNes * 0.72 * e1 + bell) * (i < atkFrames ? i / atkFrames : 1.0) * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — V4 "CLAVECIN NOBLE & CONTRE-CHANT" (G HARMONIC MINOR, A4 = 432 Hz, 8 BARS)
// Progression: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | D7(b9)

// 8A. Gothic Romantic Piano 3/4 Waltz Accompaniment (Strict Classical Inner Voice-Leading)
const PIANO_BARS = [
  { name: 'Gm',     bass: [31, 43], chord: [50, 55, 58],         dyn: 0.84 }, // D3, G3, Bb3
  { name: 'Cm/G',   bass: [31, 43], chord: [51, 55, 60],         dyn: 0.88 }, // Eb3, G3, C4
  { name: 'D7/F#',  bass: [30, 42], chord: [50, 57, 60],         dyn: 0.94 }, // D3, A3, C4 (no F# doubling; C4 prepared)
  { name: 'Gm',     bass: [31, 43], chord: [50, 55, 58],         dyn: 0.86 }, // D3, G3, Bb3 (F#->G bass, C4->Bb3 down)
  { name: 'EbMaj7', bass: [39, 46], chord: [55, 58, 62],         dyn: 1.00 }, // G3, Bb3, D4
  { name: 'Cm7',    bass: [36, 48], chord: [55, 58, 63],         dyn: 0.96 }, // G3, Bb3, Eb4 (common tones G/Bb, D4->Eb4)
  { name: 'Adim7',  bass: [33, 45], chord: [54, 60, 63],         dyn: 1.04 }, // F#3, C4, Eb4
  { name: 'D7(b9)', bass: [38, 50], chord: [50, 54, 60, 63], chord3: [50, 54, 60], dyn: 1.08 }, // F#3->G3, C4->Bb3
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;

    b.bass.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + idx * 0.008, durSec: BEAT_SEC * 2.55, midi,
      velocity: Math.min(0.95, (idx === 0 ? 0.80 : 0.68) * dyn * (midi <= 31 ? 0.88 : 1.0)),
      sustainTail: 0.56, seed: 1000 + bar * 31 + idx, reverbSend: 0.20,
    }));
    b.chord.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC + 0.006 + idx * 0.013, durSec: BEAT_SEC * 0.92, midi,
      velocity: Math.min(0.92, 0.63 * dyn * (idx === b.chord.length - 1 ? 1.07 : 0.94)),
      sustainTail: 0.42, seed: 2000 + bar * 47 + idx, reverbSend: 0.24,
    }));
    const chord3 = b.chord3 || b.chord;
    chord3.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC * 2.0 + idx * 0.009, durSec: BEAT_SEC * 0.78, midi,
      velocity: Math.min(0.88, 0.49 * dyn * (idx === chord3.length - 1 ? 1.04 : 0.92)),
      sustainTail: 0.36, seed: 3000 + bar * 53 + idx, reverbSend: 0.24,
    }));
  }
}

// 8B. Noble Baroque Clavecin Counter-Melodies & Mordents with Deliberate Breathing Rests
// [beat, dur, midi, vel] — Beat 1 mordent/pralltriller -> short breath -> counter-cell -> filigree in Violin rests
const CLAVECIN_SCORE = [
  // Bar 1 (Gm): Iconic lower mordent (G4-F#4-G4) -> breath -> cell -> ascending filigree into Bar 2
  [0.00, 0.12, 67, 0.84], [0.125, 0.12, 66, 0.70], [0.25, 0.42, 67, 0.88],
  [1.00, 0.24, 70, 0.76], [1.25, 0.24, 74, 0.74],
  [2.00, 0.22, 70, 0.74], [2.25, 0.22, 72, 0.72], [2.50, 0.24, 74, 0.82],
  // Bar 2 (Cm/G): Lower mordent (Eb5-D5-Eb5) -> breath -> cell -> spotlight filigree during Violin rest [5.50..6.00]
  [3.00, 0.12, 75, 0.82], [3.125, 0.12, 74, 0.68], [3.25, 0.42, 75, 0.86],
  [4.00, 0.24, 72, 0.76], [4.25, 0.24, 75, 0.74],
  [5.00, 0.22, 79, 0.78], [5.25, 0.22, 75, 0.74], [5.50, 0.22, 72, 0.82], [5.75, 0.22, 75, 0.84],
  // Bar 3 (D7/F#): Gothic pralltriller (D5-Eb5-D5) -> breath -> cell -> dominant 7th C5 -> Bb4 (Bar 4)
  [6.00, 0.12, 74, 0.86], [6.125, 0.12, 75, 0.72], [6.25, 0.42, 74, 0.88],
  [7.00, 0.24, 69, 0.78], [7.25, 0.26, 74, 0.82],
  [8.00, 0.24, 81, 0.84], [8.25, 0.24, 74, 0.78], [8.50, 0.26, 72, 0.84],
  // Bar 4 (Gm): Lower mordent on Bb4 (resolving C5->Bb4) -> breath -> cell -> ascending filigree in Violin rest [10.75..11.50]
  [9.00, 0.12, 70, 0.84], [9.125, 0.12, 69, 0.70], [9.25, 0.42, 70, 0.86],
  [10.00, 0.24, 74, 0.78], [10.25, 0.24, 70, 0.74],
  [10.75, 0.22, 69, 0.74], [11.00, 0.22, 70, 0.80], [11.25, 0.22, 72, 0.80], [11.50, 0.24, 74, 0.86],
  // Bar 5 (EbMaj7): Luminous pralltriller (D5-Eb5-D5) -> breath -> soaring upper echo -> step to Eb5
  [12.00, 0.12, 74, 0.86], [12.125, 0.12, 75, 0.72], [12.25, 0.42, 74, 0.90],
  [13.00, 0.24, 79, 0.82], [13.25, 0.26, 82, 0.86],
  [14.00, 0.22, 79, 0.80], [14.25, 0.22, 75, 0.76], [14.50, 0.24, 74, 0.82],
  // Bar 6 (Cm7): Lower mordent (Eb5-D5-Eb5) -> breath -> upper answer -> solo filigree in Violin rest [17.25..18.00]
  [15.00, 0.12, 75, 0.86], [15.125, 0.12, 74, 0.70], [15.25, 0.42, 75, 0.88],
  [16.00, 0.24, 79, 0.80], [16.25, 0.26, 82, 0.84],
  [17.00, 0.22, 75, 0.80], [17.25, 0.22, 79, 0.86], [17.50, 0.22, 75, 0.84], [17.75, 0.22, 74, 0.80],
  // Bar 7 (Adim7): Dramatic mordent (Eb5-D5-Eb5) -> breath -> rising cell -> diminished flourish into Bar 8
  [18.00, 0.12, 75, 0.88], [18.125, 0.12, 74, 0.72], [18.25, 0.42, 75, 0.90],
  [19.00, 0.24, 72, 0.82], [19.25, 0.26, 75, 0.86],
  [20.00, 0.22, 84, 0.88], [20.25, 0.22, 81, 0.84], [20.50, 0.24, 75, 0.86],
  // Bar 8 (D7b9): Regal pralltriller (D5-Eb5-D5) -> breath -> dominant cell -> turnaround A4-G4-F#4 -> G4 (Bar 1)
  [21.00, 0.12, 74, 0.88], [21.125, 0.12, 75, 0.74], [21.25, 0.42, 74, 0.90],
  [22.00, 0.24, 69, 0.84], [22.25, 0.24, 74, 0.86],
  [23.00, 0.24, 69, 0.86], [23.25, 0.24, 67, 0.82], [23.50, 0.24, 66, 0.90],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => renderClavecinNote({
    startSec: passStart + beat * BEAT_SEC, durSec: dur * BEAT_SEC, midi,
    velocity: vel, seed: 5000 + idx * 17, reverbSend: 0.21,
  }));
}

// 8C. 8-Bit Chiptune Expressive PWM Violin (Track 03 Opening + Noble Classical Bars 5–8 Answer & Breaths)
const VIOLIN_LEAD = [
  // Bar 1 (Gm): Iconic Track 03 theme (D5 - Eb5 - D5 - Bb4)
  { beat: 0.00,  dur: 1.50, midi: 74, vel: 0.86, legato: false }, // D5
  { beat: 1.50,  dur: 0.50, midi: 75, vel: 0.82, legato: true },  // Eb5
  { beat: 2.00,  dur: 0.50, midi: 74, vel: 0.78, legato: true },  // D5
  { beat: 2.50,  dur: 0.50, midi: 70, vel: 0.76, legato: true },  // Bb4
  // Bar 2 (Cm/G): Iconic Track 03 Bar 2 (C5 - Eb5 - G5 - Eb5) + 0.50-beat breath [5.50..6.00]
  { beat: 3.00,  dur: 1.00, midi: 72, vel: 0.86, legato: true },  // C5
  { beat: 4.00,  dur: 0.50, midi: 75, vel: 0.84, legato: true },  // Eb5
  { beat: 4.50,  dur: 0.50, midi: 79, vel: 0.90, legato: true },  // G5
  { beat: 5.00,  dur: 0.50, midi: 75, vel: 0.82, legato: true, breath: true }, // Eb5 -> breath
  // Bar 3 (D7/F#): Classical contrary dominant phrase (C5->Bb4 against bass F#->G)
  { beat: 6.00,  dur: 1.00, midi: 74, vel: 0.88, legato: false }, // D5
  { beat: 7.00,  dur: 0.50, midi: 75, vel: 0.86, legato: true },  // Eb5
  { beat: 7.50,  dur: 0.50, midi: 74, vel: 0.82, legato: true },  // D5
  { beat: 8.00,  dur: 1.00, midi: 72, vel: 0.86, legato: true },  // C5 (7th -> Bb4)
  // Bar 4 (Gm): Resolution Bb4 - G4 + 0.75-beat breath [10.75..11.50] + noble D5 pickup
  { beat: 9.00,  dur: 1.00, midi: 70, vel: 0.82, legato: true },  // Bb4
  { beat: 10.00, dur: 0.75, midi: 67, vel: 0.76, legato: true, breath: true }, // G4 -> breath
  { beat: 11.50, dur: 0.50, midi: 74, vel: 0.86, legato: false }, // D5 pickup
  // Bar 5 (EbMaj7): Soaring Track 03 G5 answer climbing gracefully to Bb5
  { beat: 12.00, dur: 1.50, midi: 79, vel: 0.96, legato: true },  // G5
  { beat: 13.50, dur: 0.50, midi: 74, vel: 0.86, legato: true },  // D5
  { beat: 14.00, dur: 0.50, midi: 79, vel: 0.90, legato: true },  // G5
  { beat: 14.50, dur: 0.50, midi: 82, vel: 0.96, legato: true },  // Bb5
  // Bar 6 (Cm7): Radiant Bb5 held -> G5 -> Eb5 + 0.75-beat breath [17.25..18.00]
  { beat: 15.00, dur: 1.00, midi: 82, vel: 0.96, legato: true },  // Bb5
  { beat: 16.00, dur: 0.50, midi: 79, vel: 0.88, legato: true },  // G5
  { beat: 16.50, dur: 0.75, midi: 75, vel: 0.84, legato: true, breath: true }, // Eb5 -> breath
  // Bar 7 (Adim7): Track 03 diminished rise (C5 - Eb5) soaring to A5
  { beat: 18.00, dur: 1.00, midi: 72, vel: 0.86, legato: false }, // C5
  { beat: 19.00, dur: 1.00, midi: 75, vel: 0.92, legato: true },  // Eb5
  { beat: 20.00, dur: 1.00, midi: 81, vel: 0.98, legato: true },  // A5
  // Bar 8 (D7b9): Noble baroque cadence A5 -> G5 -> F#5 -> G5 + 0.75-beat breath [23.25..24.00]
  { beat: 21.00, dur: 0.75, midi: 81, vel: 0.98, legato: true },  // A5
  { beat: 21.75, dur: 0.25, midi: 79, vel: 0.90, legato: true },  // G5 (passing tone)
  { beat: 22.00, dur: 0.75, midi: 78, vel: 0.94, legato: true },  // F#5 (leading tone)
  { beat: 22.75, dur: 0.50, midi: 79, vel: 0.88, legato: true, breath: true }, // G5 (F#5->G5) -> breath
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.128, reverbSend: 0.34,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12, cutoffBase: 2750, triBlend: 0.33, stemName: 'violinLead',
});

// 8D. Tender 8-Bit Strings Harmony Counter-Voice (Bars 5–8 Symphonic Swell, Strict Counterpoint & Breaths)
const VIOLIN_HARMONY = [
  { beat: 12.00, dur: 1.50, midi: 70, vel: 0.72, legato: false }, // Bar 5: Bb4
  { beat: 13.50, dur: 1.00, midi: 70, vel: 0.68, legato: true },  // Bb4
  { beat: 14.50, dur: 0.50, midi: 67, vel: 0.66, legato: true },  // G4 (contrary to G5->Bb5)
  { beat: 15.00, dur: 1.00, midi: 67, vel: 0.72, legato: true },  // Bar 6: G4 (oblique over Eb->C)
  { beat: 16.00, dur: 0.50, midi: 63, vel: 0.66, legato: true },  // Eb4
  { beat: 16.50, dur: 0.75, midi: 67, vel: 0.68, legato: true, breath: true }, // G4 -> breath [17.25..18.00]
  { beat: 18.00, dur: 1.00, midi: 69, vel: 0.74, legato: false }, // Bar 7: A4
  { beat: 19.00, dur: 1.00, midi: 72, vel: 0.78, legato: true },  // C5
  { beat: 20.00, dur: 1.00, midi: 75, vel: 0.82, legato: true },  // Eb5
  { beat: 21.00, dur: 1.00, midi: 75, vel: 0.82, legato: true },  // Bar 8: Eb5 (oblique over A->D)
  { beat: 22.00, dur: 0.75, midi: 72, vel: 0.78, legato: true },  // C5 (7th, tritone below F#5)
  { beat: 22.75, dur: 0.50, midi: 70, vel: 0.74, legato: true, breath: true }, // Bb4 (C5->Bb4!) -> breath
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.064, reverbSend: 0.36,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10, cutoffBase: 2100, triBlend: 0.46, stemName: 'violinHarmony',
});

// 8E. Delicate 8-Bit Triangle Celesta / Nocturnal Chime Accents
const CHIME_NOTES = [
  { beat: 0.00,  midi: 79, vel: 0.56, pan: -0.38 }, { beat: 0.06,  midi: 86, vel: 0.48, pan: +0.40 },
  { beat: 6.00,  midi: 86, vel: 0.44, pan: -0.42 }, { beat: 12.00, midi: 82, vel: 0.58, pan: +0.36 },
  { beat: 12.06, midi: 91, vel: 0.50, pan: -0.40 }, { beat: 13.50, midi: 86, vel: 0.44, pan: +0.44 },
  { beat: 18.00, midi: 87, vel: 0.46, pan: -0.36 }, { beat: 21.00, midi: 86, vel: 0.56, pan: +0.38 },
  { beat: 22.00, midi: 81, vel: 0.46, pan: -0.42 },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({ startSec: passStart + c.beat * BEAT_SEC, midi: c.midi, velocity: c.vel, pan: c.pan, durSec: 1.65, reverbSend: 0.42 });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, feedback, damp) {
    this.buf = new Float64Array(len); this.idx = 0;
    this.feedback = feedback; this.damp1 = damp; this.damp2 = 1.0 - damp; this.filterStore = 0;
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
  constructor(len, feedback = 0.5) { this.buf = new Float64Array(len); this.idx = 0; this.feedback = feedback; }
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
  const preBufL = new Float64Array(preDelaySamples), preBufR = new Float64Array(preDelaySamples);
  let preIdx = 0;

  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const stereoSpread = 23, combFeedback = 0.805, combDamp = 0.40;
  const combsL = combLensL.map((l) => new DampedComb(l, combFeedback, combDamp));
  const combsR = combLensL.map((l) => new DampedComb(l + stereoSpread, combFeedback, combDamp));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((l) => new AllpassDiffuser(l, 0.5));
  const apsR = apLensL.map((l) => new AllpassDiffuser(l + stereoSpread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR);
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0;
  const mixL = new Float64Array(TOTAL_FRAMES), mixR = new Float64Array(TOTAL_FRAMES);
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
  const cosW = Math.cos(w0), twoSqrtAAlpha = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  let b0, b1, b2, a0, a1, a2;
  if (type === 'low') {
    b0 = A * ((A + 1) - (A - 1) * cosW + twoSqrtAAlpha); b1 = 2 * A * ((A - 1) - (A + 1) * cosW);
    b2 = A * ((A + 1) - (A - 1) * cosW - twoSqrtAAlpha); a0 = (A + 1) + (A - 1) * cosW + twoSqrtAAlpha;
    a1 = -2 * ((A - 1) + (A + 1) * cosW);                a2 = (A + 1) + (A - 1) * cosW - twoSqrtAAlpha;
  } else {
    b0 = A * ((A + 1) + (A - 1) * cosW + twoSqrtAAlpha); b1 = -2 * A * ((A - 1) + (A + 1) * cosW);
    b2 = A * ((A + 1) + (A - 1) * cosW - twoSqrtAAlpha); a0 = (A + 1) - (A - 1) * cosW + twoSqrtAAlpha;
    a1 = 2 * ((A - 1) - (A + 1) * cosW);                 a2 = (A + 1) - (A - 1) * cosW - twoSqrtAAlpha;
  }
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 115, 1.0), lowR = createShelf('low', 115, 1.0);
const airL = createShelf('high', 7200, 0.75), airR = createShelf('high', 7200, 0.75);
const dcR = 0.9993, drive = 1.22, invTanhDrive = 1.0 / Math.tanh(drive);
let dcXL = 0, dcYL = 0, dcXR = 0, dcYR = 0;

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
if (hasBadValues || peakBefore === 0) throw new Error(`Invalid audio buffer: badValues=${hasBadValues}, peak=${peakBefore}`);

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
const rmsStereoDb = 20 * Math.log10(rmsStereo), peakDb = 20 * Math.log10(peakAfter);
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
  const G_HARM_MINOR = new Set([7, 9, 10, 0, 2, 3, 6]); // G, A, Bb, C, D, Eb, F#
  const bassAtBeat = (beat) => PIANO_BARS[Math.floor((((beat % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS) / BAR_BEATS)].bass[0];

  const outOfScale = [];
  const checkScale = (label, midis) => {
    for (const m of midis) if (!G_HARM_MINOR.has(((m % 12) + 12) % 12)) outOfScale.push(`${label}:${m}`);
  };
  PIANO_BARS.forEach((b, i) => checkScale(`PianoB${i + 1}`, [...b.bass, ...b.chord, ...(b.chord3 || [])]));
  checkScale('Clavecin', CLAVECIN_SCORE.map((n) => n[2]));
  checkScale('ViolinLead', VIOLIN_LEAD.map((n) => n.midi));
  checkScale('ViolinHarm', VIOLIN_HARMONY.map((n) => n.midi));
  checkScale('Chime', CHIME_NOTES.map((n) => n.midi));

  const checkParallels = (pairs, wrap) => {
    const violations = [];
    const count = wrap ? pairs.length : pairs.length - 1;
    for (let i = 0; i < count; i++) {
      const a = pairs[i], b = pairs[(i + 1) % pairs.length];
      if (b.low === a.low || b.high === a.high) continue; // oblique/static
      const ivA = (((a.high - a.low) % 12) + 12) % 12, ivB = (((b.high - b.low) % 12) + 12) % 12;
      if ((ivA === 7 && ivB === 7) || (ivA === 0 && ivB === 0)) {
        violations.push({ beatA: a.beat, beatB: b.beat, type: ivA === 7 ? 'P5' : 'P8' });
      }
    }
    return violations;
  };

  const pBassLead = checkParallels(VIOLIN_LEAD.map((n) => ({ beat: n.beat, low: bassAtBeat(n.beat), high: n.midi })), true);
  const pBassHarm = checkParallels(VIOLIN_HARMONY.map((n) => ({ beat: n.beat, low: bassAtBeat(n.beat), high: n.midi })), false);
  const clavecinStrong = [];
  for (let beat = 0; beat < LOOP_BEATS; beat++) {
    const exact = CLAVECIN_SCORE.find((n) => Math.abs(n[0] - beat) < 1e-6);
    if (exact) clavecinStrong.push({ beat, low: bassAtBeat(beat), high: exact[2] });
  }
  const pBassClav = checkParallels(clavecinStrong, true);

  const activeAt = (arr, t) => arr.find((n) => t >= n.beat - 1e-6 && t < n.beat + n.dur - 1e-6);
  const lhBeats = [...new Set([...VIOLIN_LEAD, ...VIOLIN_HARMONY].filter((n) => n.beat >= 12).map((n) => n.beat))].sort((a, b) => a - b);
  const leadHarmPairs = lhBeats.map((t) => [t, activeAt(VIOLIN_LEAD, t), activeAt(VIOLIN_HARMONY, t)])
    .filter(([, l, h]) => l && h).map(([t, l, h]) => ({ beat: t, low: h.midi, high: l.midi }));
  const pLeadHarm = checkParallels(leadHarmPairs, false);

  const pPianoInner = [];
  for (let v = 0; v < 3; v++) {
    pPianoInner.push(...checkParallels(PIANO_BARS.map((b, i) => ({ beat: i * BAR_BEATS, low: b.bass[0], high: (b.chord3 || b.chord)[v] })), true));
  }

  const ltErrors = [], sevErrors = [];
  const checkRes = (label, events, wrap) => {
    for (let i = 0; i < events.length; i++) {
      if (!wrap && i === events.length - 1) continue;
      const cur = events[i], nxt = events[(i + 1) % events.length];
      const pc = cur.midi % 12, nxtPc = nxt.midi % 12, barNum = Math.floor(cur.beat / BAR_BEATS) + 1;
      if (pc === 6 && nxtPc !== 7 && nxtPc !== 6) ltErrors.push(`${label}@b${cur.beat}: F#->pc${nxtPc}`);
      if ((barNum === 3 || barNum === 8) && pc === 0 && nxtPc !== 10 && nxtPc !== 0) sevErrors.push(`${label}@b${cur.beat}: C->pc${nxtPc}`);
    }
  };
  checkRes('Bass', PIANO_BARS.map((b, i) => ({ beat: i * 3, midi: b.bass[0] })), true);
  checkRes('ViolinLead', VIOLIN_LEAD, true);
  checkRes('ViolinHarm', VIOLIN_HARMONY, false);
  checkRes('Clavecin', CLAVECIN_SCORE.map(([beat, , midi]) => ({ beat, midi })), true);
  if (!PIANO_BARS[3].chord.some((m) => m % 12 === 10)) sevErrors.push('PianoB3->B4: missing Bb');
  if (!PIANO_BARS[0].chord.some((m) => m % 12 === 10)) sevErrors.push('PianoB8->B1: missing Bb');
  if (!PIANO_BARS[0].chord.some((m) => m % 12 === 7)) ltErrors.push('PianoB8->B1: missing G');

  const breaths = [];
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const cur = VIOLIN_LEAD[i], nxt = VIOLIN_LEAD[(i + 1) % VIOLIN_LEAD.length];
    const gap = i === VIOLIN_LEAD.length - 1 ? LOOP_BEATS - (cur.beat + cur.dur) : nxt.beat - (cur.beat + cur.dur);
    if (gap > 0.05) breaths.push(`Bar ${Math.floor(cur.beat / BAR_BEATS) + 1}: ${gap.toFixed(2)} beat`);
  }

  return {
    outOfScale, ltErrors, sevErrors, breaths,
    parallels: {
      bassVsLead: pBassLead.length, bassVsHarm: pBassHarm.length, bassVsClavecinStrong: pBassClav.length,
      leadVsHarm: pLeadHarm.length, pianoInner: pPianoInner.length,
      total: pBassLead.length + pBassHarm.length + pBassClav.length + pLeadHarm.length + pPianoInner.length,
    },
  };
}

const audit = runSolfegeAudit();

// 14. VERIFICATION REPORT
const stemDb = (name) => {
  const buf = stemBuf[name];
  let sumSq = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) sumSq += buf[i] * buf[i];
  const rms = Math.sqrt(sumSq / LOOP_FRAMES) * normGain;
  return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
};
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

const checks = {
  tuning432: Math.abs(midiToFreq(69) - 432.0) < 1e-9,
  scaleClean: audit.outOfScale.length === 0,
  zeroParallels: audit.parallels.total === 0,
  resolutionsOk: audit.ltErrors.length === 0 && audit.sevErrors.length === 0,
  exactFrames: LOOP_FRAMES === 661500,
  peakTarget: Math.abs(peakDb - (-1.0)) < 0.02,
  rmsRange: rmsStereoDb >= -15.0 && rmsStereoDb <= -13.0,
  dcClean: maxDc < 0.001,
  noNanInf: !hasBadValues,
  seamClean: maxSeamDelta < 0.015,
};
const allPass = Object.values(checks).every(Boolean);

console.log('=== Crimson Campus 03-V4: Clavecin Noble & Contre-Chant (432 Hz) — Audit ===');
console.log(`Output WAV     : ${OUTPUT_WAV}`);
console.log(`File size      : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Tuning / Key   : A4 = ${midiToFreq(69).toFixed(1)} Hz (G4=${midiToFreq(67).toFixed(2)} Hz, D5=${midiToFreq(74).toFixed(2)} Hz, Bb5=${midiToFreq(82).toFixed(2)} Hz) | G Harmonic Minor | 96 BPM 3/4`);
console.log(`Scale Check    : ${audit.outOfScale.length} out-of-scale notes (${checks.scaleClean ? 'PASS' : 'FAIL'})`);
console.log(`Parallels 5/8  : total=${audit.parallels.total} [Bass-Lead=${audit.parallels.bassVsLead}, Bass-Harm=${audit.parallels.bassVsHarm}, Bass-ClavStrong=${audit.parallels.bassVsClavecinStrong}, Lead-Harm=${audit.parallels.leadVsHarm}, PianoInner=${audit.parallels.pianoInner}] (${checks.zeroParallels ? 'PASS' : 'FAIL'})`);
console.log(`Resolutions    : F#->G errs=${audit.ltErrors.length}, C->Bb errs=${audit.sevErrors.length} (${checks.resolutionsOk ? 'PASS' : 'FAIL'})`);
console.log(`Violin Breaths : ${audit.breaths.join(' | ')}`);
console.log(`Frames / Dur   : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s (${checks.exactFrames ? 'PASS' : 'FAIL'})`);
console.log(`Peak level     : ${peakAfter.toFixed(5)} (${peakDb.toFixed(2)} dBFS) (${checks.peakTarget ? 'PASS' : 'FAIL'})`);
console.log(`Stereo RMS     : ${rmsStereo.toFixed(5)} (${rmsStereoDb.toFixed(2)} dBFS) [L: ${(20 * Math.log10(rmsL)).toFixed(2)}, R: ${(20 * Math.log10(rmsR)).toFixed(2)}] (${checks.rmsRange ? 'PASS' : 'FAIL'})`);
console.log(`Dry / Wet RMS  : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
console.log(`Stems (mono)   : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
console.log(`DC offset      : L=${(sumDcL / LOOP_FRAMES).toExponential(3)}, R=${(sumDcR / LOOP_FRAMES).toExponential(3)} (<0.001: ${checks.dcClean ? 'PASS' : 'FAIL'})`);
console.log(`NaN / Inf      : ${hasBadValues ? 'FAIL' : '0 (PASS)'}`);
console.log(`Loop seam Δ    : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} (<0.015: ${checks.seamClean ? 'PASS' : 'FAIL'})`);
console.log(`OVERALL AUDIT  : ${allPass ? 'ALL CHECKS PASS' : 'FAILED'}`);

if (!allPass) {
  console.error('Failed checks:', Object.entries(checks).filter(([, ok]) => !ok).map(([k]) => k).join(', '));
  if (audit.ltErrors.length) console.error('LT errors:', audit.ltErrors);
  if (audit.sevErrors.length) console.error('7th errors:', audit.sevErrors);
  process.exit(1);
}
