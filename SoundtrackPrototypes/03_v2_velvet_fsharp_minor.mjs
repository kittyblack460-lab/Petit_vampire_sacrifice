#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03-V2: "Velours Sombre (F# Minor)"
 * Variation of Track 03 ("Midnight Crimson Waltz"): transposed -1 semitone to F# Harmonic Minor
 * with warmer velvet 8-bit violin timbre, sculpted aristocratic breaths, prepared 4-3 suspension,
 * and built-in classical counterpoint & audio verification.
 * Key: F# Harmonic Minor (F#, G#, A, B, C#, D, E#), A4 = 440 Hz | 96 BPM | 3/4 | 8 bars = 15.000000 s
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03_v2_velvet_fsharp_minor.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100;
const BPM = 96;
const BEAT_SEC = 60 / BPM;                      // 0.625 s
const BAR_BEATS = 3;                            // 3/4 ballroom waltz
const BAR_SEC = BEAT_SEC * BAR_BEATS;           // 1.875 s
const NUM_BARS = 8;
const LOOP_BEATS = NUM_BARS * BAR_BEATS;        // 24 beats
const LOOP_SEC = NUM_BARS * BAR_SEC;            // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR);  // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;      // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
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
  dryL[idx] += l; dryR[idx] += r;
  revInL[idx] += l * revSend; revInR[idx] += r * revSend;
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
  const brightExp = 1.66 - 0.50 * velocity;
  const partials = [];
  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const amp = ((n === 1 ? 1.26 : n === 2 ? 1.09 : 1.0) * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(220 / Math.max(45, f0), 0.36);
    const detuneHz = n * f0 * (0.00052 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (((0.42 * pitchScale) / Math.pow(n, 0.92)) * SR)),
      decaySlow: Math.exp(-1 / (((2.55 * pitchScale) / Math.pow(n, 1.22)) * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.58, envSlow: 0.42,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.342 * Math.pow(velocity, 1.32)) / Math.max(1.0, normSum * 0.50);
  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (118 + Math.min(160, f0 * 0.42))) / SR;
  const lpAlpha = 0.13 + 0.17 * velocity;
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
      p.p1 += p.w1; p.p2 += p.w2; p.envFast *= p.decayFast; p.envSlow *= p.decaySlow;
    }
    if (i < hammerFrames) {
      const u = i / hammerFrames;
      hammerLp += lpAlpha * ((rng() * 2 - 1) - hammerLp);
      sample += (hammerLp * 0.18 + Math.sin(i * thumpW) * Math.exp(-u * 5.8) * 0.16)
        * Math.sin(Math.PI * u) * Math.exp(-u * 4.5) * (0.45 + 0.55 * velocity);
    }
    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay; env *= releaseEnv;
      if (releaseEnv < 1e-5) break;
    }
    const out = sample * gain * env;
    addStereoSample(idx, out * (gL * 0.90 + gR * 0.10), out * (gR * 0.90 + gL * 0.10), reverbSend, 'piano');
  }
}

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (CRISP & SPARKLING ABOVE VELVET VIOLIN)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.72, seed = 100, reverbSend = 0.22 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.11 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const [gL, gR] = panGains(Math.max(0.12, Math.min(0.54, 0.32 + ((midi - 72) / 36) * 0.18)));
  const partials = [];
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + 0.00018 * n * n);
    if (fn >= SR * 0.42) break;
    const amp = (0.38 + 0.62 * Math.abs(Math.sin(Math.PI * n * 0.138))) / Math.pow(n, 0.84);
    const tau = (0.98 * Math.pow(440 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.76);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  for (let n = 1; n <= 7; n++) {
    const fn = n * f0 * 2.0007;
    if (fn >= SR * 0.42) break;
    const amp = 0.25 * (0.42 + 0.58 * Math.abs(Math.sin(Math.PI * n * 0.17))) / Math.pow(n, 0.90);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.52 / Math.pow(n, 0.85)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.212 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);
  const quillFrames = Math.round(0.0055 * SR);
  const jackFrames = Math.round(0.0045 * SR);
  const attackFrames = Math.max(1, Math.round(0.0016 * SR));
  const relDecay = Math.exp(-1 / (0.024 * SR));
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
      releaseEnv *= relDecay; env *= releaseEnv;
      const ji = i - holdFrames;
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.032;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.65 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: VELVET 8-BIT PWM VIOLIN / NOCTURNAL STRINGS
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.154, reverbSend = 0.35,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 84, vibCents = 12,
  cutoffBase = 2250, triBlend = 0.40, stemName = 'violinLead',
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

  let phase = 0, currentFreq = timeline.length ? timeline[0].freq : 440;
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
      active = nextNote; noteAge = 0; noteIdx++;
    }

    const inNote = active !== null && i < active.endFrame;
    const noteLen = active ? Math.max(1, active.endFrame - active.startFrame) : 1;
    if (inNote) {
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0017 : 0.015);
      const atkSamples = active.legato ? 0.038 * SR : 0.084 * SR;
      const tailFadeSamples = active.breath ? 0.056 * SR : 0.025 * SR;
      const remain = active.endFrame - i;
      let targetEnv = active.vel;
      if (noteLen > 0.72 * SR) targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0042 : 0.0036);
      noteAge++;
    } else {
      env *= 0.9975;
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

    // Darker velvet 2-pole SVF lowpass (opens subtly with bow swell)
    const cutoff = Math.min(SR * 0.34, cutoffBase + env * 980);
    const f = 2 * Math.sin((Math.PI * cutoff) / SR);
    const high = rawOsc - svfLow - 0.88 * svfBand;
    svfBand += f * high;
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
  const atkFrames = Math.max(1, Math.round(0.004 * SR)), gain = 0.155 * velocity;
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

// 8. MUSICAL SCORE — "VELOURS SOMBRE" (F# HARMONIC MINOR, -1 SEMITONE FROM TRACK 03)
// Bar 1: F#m | Bar 2: Bm/F# | Bar 3: C#7/E# | Bar 4: F#m | Bar 5: DMaj7 | Bar 6: Bm7 | Bar 7: G#dim7 | Bar 8: C#7(b9)

// 8A. Gothic Romantic Piano 3/4 Waltz Accompaniment
const PIANO_BARS = [
  { name: 'F#m',    bass: [30, 42], chord: [49, 54, 57], dyn: 0.85, b3Dur: 0.74, b3Tail: 0.34 },
  { name: 'Bm/F#',  bass: [30, 42], chord: [47, 50, 54], dyn: 0.89, b3Dur: 0.72, b3Tail: 0.34 },
  { name: 'C#7/E#', bass: [29, 41], chord: [49, 56, 59], dyn: 0.94, b3Dur: 0.74, b3Tail: 0.34 },
  { name: 'F#m',    bass: [30, 42], chord: [49, 54, 57], dyn: 0.86, b3Dur: 0.56, b3Tail: 0.24, b3Vel: 0.44 },
  { name: 'DMaj7',  bass: [38, 45], chord: [54, 57, 61], dyn: 1.03, b3Dur: 0.76, b3Tail: 0.36 },
  { name: 'Bm7',    bass: [35, 47], chord: [50, 54, 57], dyn: 0.98, b3Dur: 0.72, b3Tail: 0.34 },
  { name: 'G#dim7', bass: [32, 44], chord: [47, 50, 53, 56], dyn: 1.06, b3Dur: 0.76, b3Tail: 0.34 },
  { name: 'C#7b9',  bass: [37, 49], chord: [53, 56, 59, 62], chord3: [53, 56, 59], dyn: 1.09, b3Dur: 0.60, b3Tail: 0.26, b3Vel: 0.46 },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;
    b.bass.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + idx * 0.008,
      durSec: (bar === 3 || bar === 7 ? 2.35 : 2.52) * BEAT_SEC,
      midi,
      velocity: Math.min(0.95, (idx === 0 ? 0.80 : 0.68) * dyn * (midi <= 30 ? 0.87 : 1.0)),
      sustainTail: bar === 3 || bar === 7 ? 0.42 : 0.56,
      seed: 1000 + bar * 31 + idx, reverbSend: 0.21,
    }));
    b.chord.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC + 0.006 + idx * 0.013,
      durSec: BEAT_SEC * 0.92, midi,
      velocity: Math.min(0.92, 0.64 * dyn * (idx === b.chord.length - 1 ? 1.08 : 0.94)),
      sustainTail: 0.42, seed: 2000 + bar * 47 + idx, reverbSend: 0.25,
    }));
    const chord3 = b.chord3 || b.chord;
    chord3.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC * 2.0 + idx * 0.009,
      durSec: BEAT_SEC * b.b3Dur, midi,
      velocity: Math.min(0.88, (b.b3Vel ?? 0.49) * dyn * (idx === chord3.length - 1 ? 1.05 : 0.92)),
      sustainTail: b.b3Tail, seed: 3000 + bar * 53 + idx, reverbSend: 0.25,
    }));
  }
}

// 8B. Ornate Baroque Clavecin (~64% active, aristocratic breaths & clean Violin alternation)
const CLAVECIN_SCORE = [
  // Bar 1 (F#m): Lower mordent resolving Bar 8 E#4 -> F#4 + upper sparkle
  [0.00, 0.14, 66, 0.80], [0.125, 0.14, 65, 0.66], [0.25, 0.47, 66, 0.84],
  [1.50, 0.26, 69, 0.72], [1.75, 0.26, 73, 0.66], [2.00, 0.26, 78, 0.76], [2.25, 0.26, 81, 0.74], [2.50, 0.25, 78, 0.68],
  // Bar 2 (Bm/F#): Rolled triad + counter-arpeggio glowing into Violin's beat-3 breath
  [3.00, 0.60, 59, 0.66], [3.03, 0.57, 62, 0.70], [3.06, 0.54, 66, 0.76],
  [4.75, 0.26, 74, 0.72], [5.00, 0.26, 78, 0.78], [5.25, 0.26, 83, 0.76], [5.50, 0.26, 78, 0.74], [5.75, 0.24, 74, 0.66],
  // Bar 3 (C#7/E#): Rolled dominant (no doubled E#), breath under Violin F#5, cascade ending E#4 -> F#4
  [6.00, 0.60, 61, 0.72], [6.03, 0.57, 68, 0.76], [6.06, 0.54, 71, 0.78], [6.09, 0.51, 73, 0.82],
  [7.50, 0.26, 80, 0.82], [7.75, 0.26, 83, 0.80], [8.00, 0.26, 80, 0.78], [8.25, 0.26, 73, 0.72], [8.50, 0.26, 68, 0.70], [8.75, 0.23, 65, 0.76],
  // Bar 4 (F#m): Mordent + aristocratic breath (incl. beat 2.5) + scale pickup into DMaj7
  [9.00, 0.14, 66, 0.78], [9.125, 0.14, 65, 0.64], [9.25, 0.44, 66, 0.80],
  [11.00, 0.25, 71, 0.74], [11.25, 0.25, 73, 0.72], [11.50, 0.25, 74, 0.80], [11.75, 0.24, 73, 0.74],
  // Bar 5 (DMaj7): Luminous rolled Maj7 + sparkling upper arpeggio
  [12.00, 0.65, 62, 0.74], [12.03, 0.62, 66, 0.78], [12.06, 0.59, 69, 0.82], [12.09, 0.56, 73, 0.86],
  [13.50, 0.26, 69, 0.76], [13.75, 0.26, 73, 0.74], [14.00, 0.26, 78, 0.84], [14.25, 0.26, 81, 0.80], [14.50, 0.25, 78, 0.72],
  // Bar 6 (Bm7): Rolled Bm7 + Baroque wave filling Violin's beat-3 full-beat breath
  [15.00, 0.62, 59, 0.72], [15.03, 0.59, 62, 0.76], [15.06, 0.56, 66, 0.80], [15.09, 0.53, 69, 0.82],
  [17.00, 0.26, 81, 0.84], [17.25, 0.26, 83, 0.82], [17.50, 0.26, 81, 0.78], [17.75, 0.24, 78, 0.72],
  // Bar 7 (G#dim7): Sinuous diminished filigree + mid-bar breath + suspension prep echo
  [18.00, 0.26, 68, 0.80], [18.25, 0.26, 71, 0.72], [18.50, 0.26, 74, 0.78], [18.75, 0.26, 77, 0.76], [19.00, 0.25, 80, 0.84],
  [20.00, 0.26, 74, 0.78], [20.25, 0.26, 77, 0.76], [20.50, 0.26, 78, 0.82], [20.75, 0.24, 81, 0.84],
  // Bar 8 (C#7b9): Breath for Violin 4-3 suspension, cascade ending E#4 -> F#4, poised breath 23.5..24.0
  [21.50, 0.26, 85, 0.86], [21.75, 0.26, 83, 0.80], [22.00, 0.26, 80, 0.80], [22.25, 0.26, 77, 0.78],
  [22.50, 0.26, 74, 0.76], [22.75, 0.26, 71, 0.74], [23.00, 0.26, 68, 0.74], [23.25, 0.23, 65, 0.82],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => renderClavecinNote({
    startSec: passStart + beat * BEAT_SEC, durSec: dur * BEAT_SEC, midi, velocity: vel,
    seed: 5000 + idx * 17, reverbSend: 0.22,
  }));
}

// 8C. Velvet 8-Bit PWM Violin Lead (Track 03 Silhouette in F# Minor + 4-3 Suspension + Breaths)
const VIOLIN_LEAD = [
  // Bar 1 (F#m)
  { beat: 0.00, dur: 1.50, midi: 73, vel: 0.87, legato: false }, // C#5
  { beat: 1.50, dur: 0.50, midi: 74, vel: 0.83, legato: true },  // D5
  { beat: 2.00, dur: 0.50, midi: 73, vel: 0.79, legato: true },  // C#5
  { beat: 2.50, dur: 0.50, midi: 69, vel: 0.76, legato: true },  // A4
  // Bar 2 (Bm/F#) -> graceful half-beat breath on beat 3 (5.46..6.00)
  { beat: 3.00, dur: 1.00, midi: 71, vel: 0.86, legato: true },  // B4
  { beat: 4.00, dur: 0.50, midi: 74, vel: 0.84, legato: true },  // D5
  { beat: 4.50, dur: 0.50, midi: 78, vel: 0.90, legato: true },  // F#5
  { beat: 5.00, dur: 0.46, midi: 74, vel: 0.80, legato: true, breath: true }, // D5 -> breath
  // Bar 3 (C#7/E#) -> E#5->F#5 leading tone; B4 (7th) -> A4 in Bar 4
  { beat: 6.00, dur: 1.00, midi: 77, vel: 0.92, legato: false }, // E#5
  { beat: 7.00, dur: 0.50, midi: 78, vel: 0.88, legato: true },  // F#5
  { beat: 7.50, dur: 0.50, midi: 73, vel: 0.82, legato: true },  // C#5
  { beat: 8.00, dur: 1.00, midi: 71, vel: 0.78, legato: true },  // B4
  // Bar 4 (F#m) -> breath on beat 2.5-3.0 (10.48..11.00) before pickup C#5
  { beat: 9.00, dur: 1.00, midi: 69, vel: 0.82, legato: true },  // A4
  { beat: 10.00, dur: 0.48, midi: 66, vel: 0.76, legato: true, breath: true }, // F#4 -> breath
  { beat: 11.00, dur: 1.00, midi: 73, vel: 0.89, legato: false }, // C#5 pickup
  // Bar 5 (DMaj7)
  { beat: 12.00, dur: 1.50, midi: 78, vel: 0.98, legato: true }, // F#5
  { beat: 13.50, dur: 0.50, midi: 73, vel: 0.86, legato: true }, // C#5
  { beat: 14.00, dur: 0.50, midi: 74, vel: 0.84, legato: true }, // D5
  { beat: 14.50, dur: 0.50, midi: 73, vel: 0.82, legato: true }, // C#5
  // Bar 6 (Bm7) -> full-beat velvet breath on beat 3 (16.96..18.00)
  { beat: 15.00, dur: 1.50, midi: 74, vel: 0.90, legato: true }, // D5
  { beat: 16.50, dur: 0.46, midi: 71, vel: 0.82, legato: true, breath: true }, // B4 -> breath
  // Bar 7 (G#dim7 -> G#m7b5 prep): B4-D5-E#5->F#5 prepares Bar 8's 4-3 suspension
  { beat: 18.00, dur: 1.00, midi: 71, vel: 0.88, legato: false }, // B4
  { beat: 19.00, dur: 1.00, midi: 74, vel: 0.94, legato: true },  // D5
  { beat: 20.00, dur: 0.50, midi: 77, vel: 0.97, legato: true },  // E#5
  { beat: 20.50, dur: 0.50, midi: 78, vel: 0.99, legato: true },  // F#5 (4-3 prep)
  // Bar 8 (C#7b9): prepared 4-3 suspension (F#5 -> E#5) + poised half-beat breath (23.48..24.00)
  { beat: 21.00, dur: 0.75, midi: 78, vel: 1.00, legato: true },  // F#5 (4th)
  { beat: 21.75, dur: 0.75, midi: 77, vel: 0.94, legato: true },  // E#5 (3rd)
  { beat: 22.50, dur: 0.50, midi: 80, vel: 0.92, legato: true },  // G#5
  { beat: 23.00, dur: 0.48, midi: 77, vel: 0.86, legato: true, breath: true }, // E#5 -> breath
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.154, reverbSend: 0.35,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12,
  cutoffBase: 2250, triBlend: 0.40, stemName: 'violinLead',
});

// 8D. Tender 8-Bit Velvet Harmony Counter-Voice (Bars 5–8 Swell + Bar 1 Resolution)
const VIOLIN_HARMONY = [
  { beat: 0.00, dur: 0.88, midi: 69, vel: 0.52, legato: false, breath: true }, // A4 (resolves Bar 8 B4)
  { beat: 12.00, dur: 1.50, midi: 69, vel: 0.72, legato: false }, // A4
  { beat: 13.50, dur: 1.00, midi: 69, vel: 0.68, legato: true },  // A4
  { beat: 14.50, dur: 0.50, midi: 66, vel: 0.64, legato: true },  // F#4
  { beat: 15.00, dur: 1.50, midi: 66, vel: 0.70, legato: true },  // F#4
  { beat: 16.50, dur: 0.50, midi: 62, vel: 0.66, legato: true },  // D4
  { beat: 17.00, dur: 1.00, midi: 69, vel: 0.72, legato: true },  // A4 (7th of Bm7 -> G#4)
  { beat: 18.00, dur: 1.00, midi: 68, vel: 0.74, legato: true },  // G#4
  { beat: 19.00, dur: 1.00, midi: 71, vel: 0.78, legato: true },  // B4
  { beat: 20.00, dur: 1.00, midi: 74, vel: 0.82, legato: true },  // D5
  { beat: 21.00, dur: 1.00, midi: 74, vel: 0.84, legato: true },  // D5 (b9 -> C#5)
  { beat: 22.00, dur: 1.00, midi: 73, vel: 0.78, legato: true },  // C#5
  { beat: 23.00, dur: 0.48, midi: 71, vel: 0.72, legato: true, breath: true }, // B4 (7th -> A4)
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.080, reverbSend: 0.37,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10,
  cutoffBase: 1850, triBlend: 0.50, stemName: 'violinHarmony',
});

// 8E. Delicate 8-Bit Triangle Celesta / Nocturnal Chime Accents (F# Minor)
const CHIME_NOTES = [
  { beat: 0.00, midi: 78, vel: 0.60, pan: -0.38 },  // Bar 1: F#5 (resolves Bar 8 E#5)
  { beat: 0.06, midi: 85, vel: 0.50, pan: +0.40 },  // Bar 1: C#6
  { beat: 6.00, midi: 89, vel: 0.44, pan: -0.42 },  // Bar 3: E#6
  { beat: 12.00, midi: 81, vel: 0.60, pan: +0.36 }, // Bar 5: A5
  { beat: 12.06, midi: 90, vel: 0.52, pan: -0.40 }, // Bar 5: F#6
  { beat: 13.50, midi: 85, vel: 0.46, pan: +0.44 }, // Bar 5: C#6
  { beat: 18.00, midi: 86, vel: 0.48, pan: -0.36 }, // Bar 7: D6
  { beat: 21.00, midi: 85, vel: 0.56, pan: +0.38 }, // Bar 8: C#6
  { beat: 21.75, midi: 89, vel: 0.48, pan: -0.42 }, // Bar 8: E#6 (4-3 resolution glow)
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({ startSec: passStart + c.beat * BEAT_SEC, midi: c.midi, velocity: c.vel, pan: c.pan });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, fb, damp) {
    this.buf = new Float64Array(len); this.idx = 0;
    this.fb = fb; this.d1 = damp; this.d2 = 1.0 - damp; this.fs = 0;
  }
  process(input) {
    const out = this.buf[this.idx];
    this.fs = out * this.d2 + this.fs * this.d1;
    this.buf[this.idx] = input + this.fs * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(len, fb = 0.5) { this.buf = new Float64Array(len); this.idx = 0; this.fb = fb; }
  process(input) {
    const b = this.buf[this.idx], out = -input + b;
    this.buf[this.idx] = input + b * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelaySamples = Math.round(0.018 * SR);
  const preBufL = new Float64Array(preDelaySamples), preBufR = new Float64Array(preDelaySamples);
  const combLens = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const apLens = [556, 441, 341, 225];
  const combsL = combLens.map((n) => new DampedComb(n, 0.808, 0.42));
  const combsR = combLens.map((n) => new DampedComb(n + 23, 0.808, 0.42));
  const apsL = apLens.map((n) => new AllpassDiffuser(n, 0.5));
  const apsR = apLens.map((n) => new AllpassDiffuser(n + 23, 0.5));
  const hpCoeff = Math.exp((-TWO_PI * 145) / SR), wetGain = 0.037;
  const mixL = new Float64Array(TOTAL_FRAMES), mixR = new Float64Array(TOTAL_FRAMES);
  let preIdx = 0, hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0, dryEnergyPass2 = 0, wetEnergyPass2 = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const pdL = preBufL[preIdx], pdR = preBufR[preIdx];
    preBufL[preIdx] = inL[i] * 0.78 + inR[i] * 0.22;
    preBufR[preIdx] = inR[i] * 0.78 + inL[i] * 0.22;
    if (++preIdx >= preDelaySamples) preIdx = 0;

    let accL = 0, accR = 0;
    for (let c = 0; c < 8; c++) { accL += combsL[c].process(pdL); accR += combsR[c].process(pdR); }
    for (let a = 0; a < 4; a++) { accL = apsL[a].process(accL); accR = apsR[a].process(accR); }

    const rL = accL * wetGain, rR = accR * wetGain;
    const fL = hpCoeff * (hpYL + rL - hpXL); hpXL = rL; hpYL = fL;
    const fR = hpCoeff * (hpYR + rR - hpXR); hpXR = rR; hpYR = fR;
    mixL[i] = outDryL[i] + fL; mixR[i] = outDryR[i] + fR;
    if (i >= LOOP_FRAMES) {
      dryEnergyPass2 += 0.5 * (outDryL[i] * outDryL[i] + outDryR[i] * outDryR[i]);
      wetEnergyPass2 += 0.5 * (fL * fL + fR * fR);
    }
  }
  return { mixL, mixR, dryEnergyPass2, wetEnergyPass2 };
}

// 10. MASTER BUS: WARM VELVET EQ, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40), w0 = (TWO_PI * freq) / SR;
  const c = Math.cos(w0), s = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  const isLow = type === 'low';
  const b0 = A * ((A + 1) + (isLow ? -1 : 1) * (A - 1) * c + s);
  const b1 = (isLow ? 2 : -2) * A * ((A - 1) + (isLow ? -1 : 1) * (A + 1) * c);
  const b2 = A * ((A + 1) + (isLow ? -1 : 1) * (A - 1) * c - s);
  const a0 = (A + 1) + (isLow ? 1 : -1) * (A - 1) * c + s;
  const a1 = (isLow ? -2 : 2) * ((A - 1) + (isLow ? 1 : -1) * (A + 1) * c);
  const a2 = (A + 1) + (isLow ? 1 : -1) * (A - 1) * c - s;
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 120, 1.15), lowR = createShelf('low', 120, 1.15);
const airL = createShelf('high', 7200, 0.55), airR = createShelf('high', 7200, 0.55);
const dcR = 0.9993, drive = 1.24, invTanhDrive = 1.0 / Math.tanh(drive);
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
if (hasBadValues || peakBefore === 0) throw new Error(`Invalid audio buffer: bad=${hasBadValues}, peak=${peakBefore}`);

const normGain = Math.pow(10, -1.0 / 20) / peakBefore; // -1.00 dBFS target
let peakAfter = 0, sumSqL = 0, sumSqR = 0, sumDcL = 0, sumDcR = 0;
for (let i = 0; i < LOOP_FRAMES; i++) {
  const l = outL[i] * normGain, r = outR[i] * normGain;
  outL[i] = l; outR[i] = r;
  peakAfter = Math.max(peakAfter, Math.abs(l), Math.abs(r));
  sumSqL += l * l; sumSqR += r * r; sumDcL += l; sumDcR += r;
}

const seamDeltaL = Math.abs(outL[0] - outL[LOOP_FRAMES - 1]);
const seamDeltaR = Math.abs(outR[0] - outR[LOOP_FRAMES - 1]);
const maxSeamDelta = Math.max(seamDeltaL, seamDeltaR);
const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
const rmsStereo = Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR));
const rmsStereoDb = 20 * Math.log10(rmsStereo), peakDb = 20 * Math.log10(peakAfter);
const dcOffsetL = sumDcL / LOOP_FRAMES, dcOffsetR = sumDcR / LOOP_FRAMES;

// 12. BUILT-IN SOLFEGE & COUNTERPOINT SELF-AUDIT
function runSolfegeAudit() {
  const SCALE_PCS = new Set([6, 8, 9, 11, 1, 2, 5]); // F# Harmonic Minor: F#, G#, A, B, C#, D, E#
  const allMidis = [
    ...PIANO_BARS.flatMap((b) => [...b.bass, ...b.chord, ...(b.chord3 || [])]),
    ...CLAVECIN_SCORE.map((n) => n[2]), ...VIOLIN_LEAD.map((n) => n.midi),
    ...VIOLIN_HARMONY.map((n) => n.midi), ...CHIME_NOTES.map((n) => n.midi),
  ];
  const scaleClean = allMidis.every((m) => SCALE_PCS.has(((m % 12) + 12) % 12));

  const bassAt = (t) => PIANO_BARS[Math.floor((((t % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS) / BAR_BEATS)].bass[0];
  const voiceAt = (notes, t) => {
    const bt = ((t % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS;
    for (const n of notes) if (bt >= n.beat - 1e-6 && bt < n.beat + n.dur - 1e-6) return n.midi;
    return null;
  };

  const gridSet = new Set([0, 3, 6, 9, 12, 15, 18, 21]);
  for (const n of VIOLIN_LEAD) gridSet.add(Number(n.beat.toFixed(4)));
  for (const n of VIOLIN_HARMONY) gridSet.add(Number(n.beat.toFixed(4)));
  const grid = Array.from(gridSet).sort((a, b) => a - b);

  function countParallels(fnA, fnB) {
    let p5 = 0, p8 = 0;
    const states = [];
    for (const t of grid) {
      const a = fnA(t + 1e-4), b = fnB(t + 1e-4);
      if (a !== null && b !== null) states.push({ a, b });
    }
    for (let i = 0; i < states.length; i++) {
      const cur = states[i], nxt = states[(i + 1) % states.length]; // includes Bar 8 -> Bar 1 wrap
      if (cur.a === nxt.a || cur.b === nxt.b) continue;
      if (Math.sign(nxt.a - cur.a) !== Math.sign(nxt.b - cur.b)) continue;
      const ivCur = Math.abs(cur.b - cur.a) % 12, ivNxt = Math.abs(nxt.b - nxt.a) % 12;
      if (ivCur === 7 && ivNxt === 7) p5++;
      if (ivCur === 0 && ivNxt === 0) p8++;
    }
    return { p5, p8 };
  }

  const parBassLead = countParallels(bassAt, (t) => voiceAt(VIOLIN_LEAD, t));
  const parBassHarm = countParallels(bassAt, (t) => voiceAt(VIOLIN_HARMONY, t));
  const parLeadHarm = countParallels((t) => voiceAt(VIOLIN_LEAD, t), (t) => voiceAt(VIOLIN_HARMONY, t));

  const resolutionsPass =
    (PIANO_BARS[2].bass[0] % 12 === 5 && PIANO_BARS[3].bass[0] % 12 === 6) &&           // Bass E# -> F#
    (voiceAt(VIOLIN_LEAD, 6.05) === 77 && voiceAt(VIOLIN_LEAD, 7.05) === 78) &&         // Lead E#5 -> F#5
    (voiceAt(VIOLIN_LEAD, 8.10) === 71 && voiceAt(VIOLIN_LEAD, 9.05) === 69) &&         // Lead 7th B4 -> A4
    (voiceAt(VIOLIN_HARMONY, 17.10) === 69 && voiceAt(VIOLIN_HARMONY, 18.05) === 68) && // Harm 7th A4 -> G#4
    (voiceAt(VIOLIN_LEAD, 20.55) === 78 && voiceAt(VIOLIN_LEAD, 21.05) === 78 && voiceAt(VIOLIN_LEAD, 21.80) === 77) && // 4-3 susp F#5->E#5
    (voiceAt(VIOLIN_HARMONY, 23.05) === 71 && voiceAt(VIOLIN_HARMONY, 0.05) === 69) &&  // Harm 7th B4 -> A4 (wrap)
    (CLAVECIN_SCORE[CLAVECIN_SCORE.length - 1][2] === 65 && CLAVECIN_SCORE[0][2] === 66 && CHIME_NOTES[0].midi === 78);

  const ivs = CLAVECIN_SCORE.map(([b, d]) => [b, Math.min(LOOP_BEATS, b + d)]).sort((a, b) => a[0] - b[0]);
  let activeBeats = 0, [curS, curE] = ivs[0];
  for (let i = 1; i < ivs.length; i++) {
    if (ivs[i][0] <= curE) curE = Math.max(curE, ivs[i][1]);
    else { activeBeats += curE - curS; [curS, curE] = ivs[i]; }
  }
  activeBeats += curE - curS;

  const breathsOk =
    voiceAt(VIOLIN_LEAD, 5.65) === null && voiceAt(VIOLIN_LEAD, 10.75) === null &&
    voiceAt(VIOLIN_LEAD, 17.50) === null && voiceAt(VIOLIN_LEAD, 23.75) === null;

  return {
    scaleClean, parBassLead, parBassHarm, parLeadHarm, resolutionsPass, breathsOk,
    totalP5: parBassLead.p5 + parBassHarm.p5 + parLeadHarm.p5,
    totalP8: parBassLead.p8 + parBassHarm.p8 + parLeadHarm.p8,
    clavecinPct: (activeBeats / LOOP_BEATS) * 100,
  };
}

// 13. WRITE 16-BIT STEREO PCM WAV (WITH TPDF DITHER)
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
  let offset = 44;
  for (let i = 0; i < numFrames; i++) {
    const dL = (ditherRng() - ditherRng()) / 32768, dR = (ditherRng() - ditherRng()) / 32768;
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), offset);
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), offset + 2);
    offset += 4;
  }
  fs.writeFileSync(filePath, buffer);
  return buffer.length;
}

const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);
const audit = runSolfegeAudit();

// 14. VERIFICATION REPORT
const stemDb = (name) => {
  const buf = stemBuf[name]; let s = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) s += buf[i] * buf[i];
  const rms = Math.sqrt(s / LOOP_FRAMES) * normGain;
  return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
};
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);
const audioPass = LOOP_FRAMES === 661500 && Math.abs(peakDb + 1.0) < 0.02 &&
  rmsStereoDb >= -15.0 && rmsStereoDb <= -13.0 &&
  Math.abs(dcOffsetL) < 0.001 && Math.abs(dcOffsetR) < 0.001 && !hasBadValues && maxSeamDelta < 0.015;
const theoryPass = audit.scaleClean && audit.totalP5 === 0 && audit.totalP8 === 0 &&
  audit.resolutionsPass && audit.breathsOk && audit.clavecinPct >= 55 && audit.clavecinPct <= 65;

console.log('=== 03-V2: Velours Sombre (F# Harmonic Minor) — Render & Self-Audit ===');
console.log(`Output WAV       : ${OUTPUT_WAV}`);
console.log(`File size        : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Format           : ${SR} Hz, 16-bit PCM Stereo | F# Harmonic Minor (A4=440 Hz) | 96 BPM 3/4`);
console.log(`Frames / Dur     : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s (${LOOP_FRAMES === 661500 ? 'PASS' : 'FAIL'})`);
console.log(`Peak level       : ${peakAfter.toFixed(5)} (${peakDb.toFixed(2)} dBFS) (${Math.abs(peakDb + 1.0) < 0.02 ? 'PASS' : 'FAIL'})`);
console.log(`Stereo RMS       : ${rmsStereo.toFixed(5)} (${rmsStereoDb.toFixed(2)} dBFS) [L: ${(20 * Math.log10(rmsL)).toFixed(2)}, R: ${(20 * Math.log10(rmsR)).toFixed(2)}] (${rmsStereoDb >= -15 && rmsStereoDb <= -13 ? 'PASS' : 'CHECK'})`);
console.log(`Dry / Wet RMS    : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
console.log(`Stems (mono)     : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
console.log(`DC offset        : L=${dcOffsetL.toExponential(3)}, R=${dcOffsetR.toExponential(3)} (< 0.001: ${Math.abs(dcOffsetL) < 0.001 && Math.abs(dcOffsetR) < 0.001 ? 'PASS' : 'FAIL'})`);
console.log(`NaN / Inf        : ${hasBadValues ? 'FAIL' : '0 (PASS)'}`);
console.log(`Loop seam delta  : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} (< 0.015: ${maxSeamDelta < 0.015 ? 'PASS' : 'FAIL'})`);
console.log('--- Solfege & Counterpoint Audit ---');
console.log(`Scale (F# harm)  : ${audit.scaleClean ? 'PASS (100% diatonic/harmonic minor)' : 'FAIL'}`);
console.log(`Parallel 5ths    : ${audit.totalP5} [Bass-Lead=${audit.parBassLead.p5}, Bass-Harm=${audit.parBassHarm.p5}, Lead-Harm=${audit.parLeadHarm.p5}] (${audit.totalP5 === 0 ? 'PASS' : 'FAIL'})`);
console.log(`Parallel 8ths    : ${audit.totalP8} [Bass-Lead=${audit.parBassLead.p8}, Bass-Harm=${audit.parBassHarm.p8}, Lead-Harm=${audit.parLeadHarm.p8}] (${audit.totalP8 === 0 ? 'PASS' : 'FAIL'})`);
console.log(`Resolutions      : E#->F#, B->A, A->G#, 4-3 susp (F#5->E#5): ${audit.resolutionsPass ? 'PASS' : 'FAIL'}`);
console.log(`Velvet breaths   : Bar 2 b3, Bar 4 b2.5-3, Bar 6 b3, Bar 8 end: ${audit.breathsOk ? 'PASS' : 'FAIL'}`);
console.log(`Clavecin active  : ${audit.clavecinPct.toFixed(1)}% (target 55-65%: ${audit.clavecinPct >= 55 && audit.clavecinPct <= 65 ? 'PASS' : 'CHECK'})`);
console.log(`OVERALL VERDICT  : ${audioPass && theoryPass ? 'ALL CHECKS PASS' : 'CHECK REQUIRED'}`);
if (!audioPass || !theoryPass) process.exitCode = 1;
