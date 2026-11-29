#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03C: "Barcarolle des Ombres"
 * 6/8 Gothic Siciliana / Barcarolle: Piano + Baroque Clavecin + 8-Bit PWM Violin + Triangle Celesta
 * Key: F# Harmonic/Melodic Minor (F#, G#, A, B, C#, D/D#, E#) | Authentic Baroque Pitch A4 = 415.0 Hz
 * Meter: 6/8 Compound Duple | 64 dotted-quarter BPM (1 eighth = 0.3125s, 1 bar = 1.875s, 8 bars = 15.000000s)
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exact 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: renders 2 consecutive passes (30.000s = 1,323,000 frames) continuously through
 * all synths, ballroom reverb, and master bus, then extracts Pass 2 [661500 .. 1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_WAV = path.join(__dirname, '03c_waltz_fsharp_siciliana_68.wav');

// 1. GLOBAL TIMING, BAROQUE TUNING & LOOP CONSTANTS
const SR = 44100;
const A4_HZ = 415.0;                       // Authentic Baroque chamber pitch (A4 = 415.0 Hz)
const DOTTED_Q_BPM = 64;                   // 64 dotted-quarter BPM
const EIGHTH_SEC = 60 / DOTTED_Q_BPM / 3;  // 0.3125 s exact
const BAR_EIGHTHS = 6;                     // 6/8 compound duple
const BAR_SEC = EIGHTH_SEC * BAR_EIGHTHS;  // 1.875 s exact
const NUM_BARS = 8;
const LOOP_EIGHTHS = NUM_BARS * BAR_EIGHTHS; // 48 eighth-notes
const LOOP_SEC = NUM_BARS * BAR_SEC;       // 15.000000 s exact
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES; // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES
const midiToFreq = (midi) => A4_HZ * Math.pow(2, (midi - 69) / 12);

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
  if (idx >= LOOP_FRAMES && stemName) stemBuf[stemName][idx - LOOP_FRAMES] += 0.5 * (l + r);
}

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO (BARCAROLLE ACCOMPANIMENT)
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.55, seed = 1, reverbSend = 0.25 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(sustainTail * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = midi < 48
    ? Math.max(-0.14, -0.04 - ((48 - midi) / 24) * 0.09)
    : Math.max(-0.24, Math.min(0.32, ((midi - 54) / 24) * 0.28));
  const [gL, gR] = panGains(pan);

  const B = Math.min(0.00072, 0.00009 * Math.pow(f0 / 110, 0.65));
  const maxHarmonics = midi < 48 ? 14 : midi < 66 ? 11 : 8;
  const partials = [];
  const brightExp = 1.64 - 0.50 * velocity;
  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? 1.26 : n === 2 ? 1.09 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(220 / Math.max(45, f0), 0.36);
    const tauFast = (0.44 * pitchScale) / Math.pow(n, 0.92);
    const tauSlow = (2.65 * pitchScale) / Math.pow(n, 1.22);
    const detuneHz = n * f0 * (0.00050 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (tauFast * SR)), decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.56, envSlow: 0.44,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.355 * Math.pow(velocity, 1.28)) / Math.max(1.0, normSum * 0.50);
  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (115 + Math.min(160, f0 * 0.42))) / SR;
  const lpAlpha = 0.14 + 0.17 * velocity;
  const attackFrames = Math.max(1, Math.round((0.0045 + 0.004 * (1 - velocity)) * SR));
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
      sample += (hammerLp * 0.18 + Math.sin(i * thumpW) * Math.exp(-u * 5.8) * 0.15) * feltEnv * (0.45 + 0.55 * velocity);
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

// 5. INSTRUMENT 2: ARISTOCRATIC BAROQUE CLAVECIN (DOUBLE-MANUAL 8' + 4' STOPS)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.70, seed = 100, reverbSend = 0.25 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.105 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const [gL, gR] = panGains(Math.max(0.14, Math.min(0.54, 0.34 + ((midi - 72) / 36) * 0.16)));
  const partials = [];
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + 0.00018 * n * n);
    if (fn >= SR * 0.42) break;
    const amp = (0.38 + 0.62 * Math.abs(Math.sin(Math.PI * n * 0.138))) / Math.pow(n, 0.85);
    const tau = (0.94 * Math.pow(415 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.78);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0006;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const amp = 0.22 * (0.42 + 0.58 * Math.abs(Math.sin(Math.PI * n * 0.17))) / Math.pow(n, 0.90);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.48 / Math.pow(n, 0.86)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.245 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);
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
      sample += (qBp1 - qBp2) * 0.70 * Math.sin(Math.PI * u) * Math.exp(-u * 3.2);
    }
    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay; env *= releaseEnv;
      const ji = i - holdFrames;
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.030;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.62 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN (POLYBLEP + 8-BIT TRIANGLE BODY)
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.172, reverbSend = 0.36,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 81, vibCents = 13,
  cutoffBase = 2550, triBlend = 0.34, stemName = 'violinLead',
}) {
  const [gL, gR] = panGains(pan);
  const timeline = [];
  for (let pass = 0; pass < PASSES; pass++) {
    const eighthOffset = pass * LOOP_EIGHTHS;
    for (const n of notes) {
      timeline.push({
        startFrame: Math.round((n.e + eighthOffset) * EIGHTH_SEC * SR),
        endFrame: Math.round((n.e + n.dur + eighthOffset) * EIGHTH_SEC * SR),
        freq: midiToFreq(n.midi), vel: n.vel ?? 0.85,
        legato: Boolean(n.legato), breath: Boolean(n.breath),
      });
    }
  }

  let phase = 0, currentFreq = timeline.length ? timeline[0].freq : 415;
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
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0018 : 0.016);
      const atkSamples = (active.legato ? 0.036 : 0.075) * SR;
      const tailFadeSamples = (active.breath ? 0.055 : 0.028) * SR;
      const remain = active.endFrame - i;
      let targetEnv = active.vel;
      if (noteLen > 0.65 * SR) targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0044 : 0.0038);
      noteAge++;
    } else {
      env *= 0.9972;
      if (env < 1e-6) { env = 0; svfLow *= 0.99; svfBand *= 0.99; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.12 * SR) / (0.18 * SR)));
    const instFreq = currentFreq * Math.pow(2, vibDelay * (vibCents / 1200) * Math.sin(vibOmega * i));
    const duty = 0.34 + 0.12 * Math.sin(pwmOmega * i + 0.4);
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

    const cutoff = Math.min(SR * 0.34, cutoffBase + env * 1100);
    const f = 2 * Math.sin((Math.PI * cutoff) / SR);
    svfBand += f * (rawOsc - svfLow - 0.85 * svfBand);
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: CRYSTALLINE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.50, pan = 0.0, durSec = 1.65, reverbSend = 0.44 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  const d1 = Math.exp(-1 / (0.52 * SR)), d2 = Math.exp(-1 / (0.26 * SR)), d3 = Math.exp(-1 / (0.14 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR));
  const gain = 0.200 * velocity;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const bell = Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3;
    const out = (triNes * 0.72 * e1 + bell) * (i < atkFrames ? i / atkFrames : 1.0) * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3;
    e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — "BARCAROLLE DES OMBRES" (F# MINOR, 6/8 SICILIANA, 8 BARS)
// Bar 1: F#m (i) | Bar 2: Bm6/D (iv6) | Bar 3: C#7/E# (V65) | Bar 4: F#m -> F#m/E (i -> i42)
// Bar 5: DMaj7 (VI7) | Bar 6: G#m7b5 (iiø7) | Bar 7: C#7sus4 -> C#7 (4-3 susp) | Bar 8: C#7 (V7) -> F#m

// 8A. Warm Lilting 6/8 Piano Barcarolle (intentional eighth-rest breath on subdivision e4)
const PIANO_BARS = [
  { name: 'F#m (i)',          bass1: 42, bass2: 42, v1: [49, 57, 66],     v2: [49, 57, 66],     dyn: 0.85 },
  { name: 'Bm6/D (iv6)',      bass1: 38, bass2: 38, v1: [54, 59, 68],     v2: [54, 59, 68],     dyn: 0.89 },
  { name: 'C#7/E# (V65)',     bass1: 41, bass2: 41, v1: [49, 59, 68],     v2: [49, 59, 68],     dyn: 0.95 }, // E#2 -> F#2; B3 -> A3
  { name: 'F#m->F#m/E (i42)', bass1: 42, bass2: 40, v1: [49, 57, 66],     v2: [49, 57, 66],     dyn: 0.87 }, // E2 passes down to D2
  { name: 'DMaj7 (VI7)',      bass1: 38, bass2: 38, v1: [57, 61, 66],     v2: [57, 61, 66],     dyn: 0.98 }, // C#4 (7th) -> B3
  { name: 'G#m7b5 (iiø7)',    bass1: 44, bass2: 44, v1: [50, 59, 66],     v2: [50, 59, 66],     dyn: 0.96 }, // F#4 (7th) prepares 4-3
  { name: 'C#7sus4->C#7',     bass1: 37, bass2: 37, v1: [49, 56, 59, 66], v2: [49, 56, 59, 65], dyn: 1.02 }, // F#4 -> E#4 (4-3 susp!)
  { name: 'C#7 (V7)',         bass1: 37, bass2: 37, v1: [49, 56, 59, 65], v2: [56, 59, 65],     dyn: 0.92 }, // E#4->F#4; B3->A3
];

const BASS_TIMELINE = [];
for (let bar = 0; bar < NUM_BARS; bar++) {
  const b = PIANO_BARS[bar];
  BASS_TIMELINE.push({ e: bar * 6, dur: 3, midi: b.bass1, bar: bar + 1 });
  BASS_TIMELINE.push({ e: bar * 6 + 3, dur: 3, midi: b.bass2, bar: bar + 1 });
}

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;

    // Beat 1 (e0): Deep barcarolle bass
    renderPianoNote({ startSec: barStart, durSec: EIGHTH_SEC * 2.65, midi: b.bass1, velocity: Math.min(0.92, 0.80 * dyn), sustainTail: 0.62, seed: 1000 + bar * 31, reverbSend: 0.22 });
    // e1: Warm lower-mid voices
    b.v1.slice(0, -1).forEach((midi, idx) => renderPianoNote({
      startSec: barStart + EIGHTH_SEC * 1.0 + idx * 0.011, durSec: EIGHTH_SEC * 1.65, midi,
      velocity: Math.min(0.85, 0.55 * dyn), sustainTail: 0.48, seed: 2000 + bar * 41 + idx, reverbSend: 0.26,
    }));
    // e2: Singing upper inner voice
    renderPianoNote({
      startSec: barStart + EIGHTH_SEC * 2.0, durSec: EIGHTH_SEC * 1.15, midi: b.v1[b.v1.length - 1],
      velocity: Math.min(0.86, 0.60 * dyn), sustainTail: 0.44, seed: 2500 + bar * 43, reverbSend: 0.28,
    });
    // Beat 2 (e3): Gentle bass pulse (+ clear 4-3 resolution articulation in Bar 7)
    renderPianoNote({ startSec: barStart + EIGHTH_SEC * 3.0, durSec: EIGHTH_SEC * 2.35, midi: b.bass2, velocity: Math.min(0.85, 0.66 * dyn), sustainTail: 0.54, seed: 3000 + bar * 53, reverbSend: 0.22 });
    if (bar === 6) {
      b.v2.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + EIGHTH_SEC * 3.0 + idx * 0.010, durSec: EIGHTH_SEC * 1.60, midi,
        velocity: Math.min(0.82, (idx === b.v2.length - 1 ? 0.58 : 0.45) * dyn), sustainTail: 0.46, seed: 3200 + idx, reverbSend: 0.28,
      }));
    }
    // e4: INTENTIONAL EIGHTH-REST BREATH (shimmering open texture)
    // e5: Delicate barcarolle pickup into next bar
    const pickup = bar === 7 ? [59, 65] : b.v2.slice(-2);
    pickup.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + EIGHTH_SEC * 5.0 + idx * 0.011, durSec: EIGHTH_SEC * 0.86, midi,
      velocity: bar === 7 ? 0.39 : Math.min(0.78, (idx === pickup.length - 1 ? 0.49 : 0.41) * dyn),
      sustainTail: 0.35, seed: 3500 + bar * 61 + idx, reverbSend: 0.27,
    }));
  }
}

// 8B. Aristocratic Sparse Baroque Clavecin: [eighth, durEighths, midi, vel] (active <= 48%)
// Shimmers in Violin's half-bar rests (Bars 2, 4, 6) + brief baroque mordents/continuo rolls
const CLAVECIN_SCORE = [
  // Bar 1 (F#m): Delicate downbeat lower mordent
  [0.00, 0.24, 66, 0.72], [0.24, 0.24, 65, 0.60], [0.48, 0.58, 66, 0.76],
  // Bar 2 Beat 2 (Bm6/D — VIOLIN HALF-BAR REST!): Sparkling baroque flourish
  [9.00, 0.46, 71, 0.70], [9.50, 0.46, 74, 0.74], [10.00, 0.46, 78, 0.80],
  [10.50, 0.46, 80, 0.76], [11.00, 0.62, 78, 0.70],
  // Bar 3 (C#7/E#): Rolled continuo triad (no doubled E#)
  [12.00, 0.92, 61, 0.64], [12.08, 0.86, 68, 0.70], [12.16, 0.80, 71, 0.74],
  // Bar 4 Beat 2 (F#m/E — VIOLIN HALF-BAR REST!): Crystalline answering flourish
  [21.00, 0.46, 69, 0.68], [21.50, 0.46, 73, 0.74], [22.00, 0.46, 78, 0.80],
  [22.50, 0.46, 76, 0.72], [23.00, 0.64, 73, 0.66],
  // Bar 5 (DMaj7): Luminous rolled Maj7 flourish
  [24.00, 0.96, 62, 0.66], [24.08, 0.90, 66, 0.70], [24.16, 0.84, 69, 0.76], [24.24, 0.78, 73, 0.80],
  // Bar 6 Beat 2 (G#m7b5 — VIOLIN HALF-BAR REST!): Haunted descending baroque ornament preparing F#5
  [33.00, 0.46, 80, 0.74], [33.50, 0.46, 78, 0.78], [34.00, 0.46, 74, 0.72],
  [34.50, 0.46, 71, 0.68], [35.00, 0.64, 78, 0.76],
  // Bar 7 Beat 2 (C#7 — 4->3 resolution): Tender baroque punctuation under E#5
  [39.00, 0.96, 61, 0.66], [39.08, 0.90, 65, 0.74], [39.16, 0.84, 68, 0.72],
  // Bar 8 Beat 1 (C#7 — VIOLIN BREATH!): Ascending melodic-minor (C#5->D#5->E#5->G#5) baroque flourish
  [42.00, 0.36, 73, 0.68], [42.38, 0.36, 75, 0.72], [42.76, 0.36, 77, 0.76], [43.14, 0.48, 80, 0.68],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([e, dur, midi, vel], idx) => renderClavecinNote({
    startSec: passStart + e * EIGHTH_SEC, durSec: dur * EIGHTH_SEC, midi, velocity: vel,
    seed: 5000 + idx * 17, reverbSend: 0.25,
  }));
}

// 8C. 8-Bit PWM Violin Lead (Iconic 6/8 Siciliana Rhythm + 2-Bar Breathing Phrases)
// Full half-bar rests at end of Bars 2, 4, 6; classic 4-3 suspension (F#5->E#5) in Bar 7;
// expressive eighth-rest breath (e45..e46) in Bar 8 before E#5 -> F#5 resolves into Bar 1.
const VIOLIN_LEAD = [
  // Phrase 1 — Bar 1 (F#m): Siciliana motif resolving Bar 8 E#5 -> F#5
  { e: 0.00, dur: 1.50, midi: 78, vel: 0.88, legato: false },              // F#5
  { e: 1.50, dur: 0.50, midi: 80, vel: 0.84, legato: true },               // G#5
  { e: 2.00, dur: 0.90, midi: 81, vel: 0.86, legato: true, breath: true }, // A5
  { e: 4.00, dur: 0.90, midi: 78, vel: 0.80, legato: false },              // F#5 (after 1e breath)
  { e: 5.00, dur: 0.85, midi: 81, vel: 0.86, legato: true },               // A5
  // Phrase 1 — Bar 2 (Bm6/D) -> FULL HALF-BAR REST (e8.70..e12.00)
  { e: 6.00, dur: 1.50, midi: 80, vel: 0.90, legato: true },               // G#5 (6th of Bm6/D)
  { e: 7.50, dur: 0.50, midi: 78, vel: 0.84, legato: true },               // F#5
  { e: 8.00, dur: 0.70, midi: 74, vel: 0.78, legato: true, breath: true }, // D5

  // Phrase 2 — Bar 3 (C#7/E#): Dominant sigh; chordal 7th B4 resolves down to A4
  { e: 12.00, dur: 1.50, midi: 80, vel: 0.90, legato: false },              // G#5
  { e: 13.50, dur: 0.50, midi: 81, vel: 0.86, legato: true },               // A5
  { e: 14.00, dur: 0.90, midi: 80, vel: 0.84, legato: true, breath: true }, // G#5
  { e: 16.00, dur: 0.90, midi: 73, vel: 0.82, legato: false },              // C#5 (after 1e breath)
  { e: 17.00, dur: 0.85, midi: 71, vel: 0.84, legato: true },               // B4 (7th of C#7/E#)
  // Phrase 2 — Bar 4 (F#m): Contrary-motion resolution B4->A4 -> FULL HALF-BAR REST (e20.70..e24.00)
  { e: 18.00, dur: 1.50, midi: 69, vel: 0.86, legato: true },               // A4
  { e: 19.50, dur: 0.50, midi: 71, vel: 0.82, legato: true },               // B4
  { e: 20.00, dur: 0.70, midi: 73, vel: 0.80, legato: true, breath: true }, // C#5

  // Phrase 3 — Bar 5 (DMaj7): Romantic peak; chordal 7th C#5 resolves down to B4
  { e: 24.00, dur: 1.50, midi: 78, vel: 0.95, legato: false },              // F#5
  { e: 25.50, dur: 0.50, midi: 81, vel: 0.98, legato: true },               // A5
  { e: 26.00, dur: 0.90, midi: 78, vel: 0.90, legato: true, breath: true }, // F#5
  { e: 28.00, dur: 0.90, midi: 74, vel: 0.86, legato: false },              // D5 (after 1e breath)
  { e: 29.00, dur: 0.85, midi: 73, vel: 0.90, legato: true },               // C#5 (7th of DMaj7)
  // Phrase 3 — Bar 6 (G#m7b5): C#5->B4, rising to F#5 to prepare 4-3 -> FULL HALF-BAR REST (e32.70..e36.00)
  { e: 30.00, dur: 1.50, midi: 71, vel: 0.90, legato: true },               // B4
  { e: 31.50, dur: 0.50, midi: 74, vel: 0.88, legato: true },               // D5
  { e: 32.00, dur: 0.70, midi: 78, vel: 0.92, legato: true, breath: true }, // F#5 (7th of iiø7 -> 4-3 prep!)

  // Phrase 4 — Bar 7 (C#7sus4 -> C#7): CLASSIC 4-3 SUSPENSION (F#5 held -> resolves half-step to E#5!)
  { e: 36.00, dur: 2.95, midi: 78, vel: 0.98, legato: false },              // F#5 (4 suspension)
  { e: 39.00, dur: 2.15, midi: 77, vel: 0.92, legato: true, breath: true }, // E#5 (4->3 resolution!)

  // Phrase 4 — Bar 8 (C#7): Whispered echo + EXPRESSIVE EIGHTH-REST BREATH (e45..e46) -> E#5 -> F#5!
  { e: 44.00, dur: 0.90, midi: 80, vel: 0.84, legato: false, breath: true }, // G#5
  { e: 46.00, dur: 1.80, midi: 77, vel: 0.88, legato: false, breath: true }, // E#5 -> F#5 at e0!
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.172, reverbSend: 0.36,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 81, vibCents: 13,
  cutoffBase: 2600, triBlend: 0.34, stemName: 'violinLead',
});

// 8D. Velvet 8-Bit Harmony Counter-Voice (Bars 5–7 Emotional Bloom Only)
const VIOLIN_HARMONY = [
  { e: 24.00, dur: 2.85, midi: 69, vel: 0.72, legato: false, breath: true }, // Bar 5: A4
  { e: 28.00, dur: 1.75, midi: 69, vel: 0.68, legato: false },               // Bar 5: A4
  { e: 30.00, dur: 2.70, midi: 68, vel: 0.74, legato: true, breath: true },  // Bar 6: G#4 (rests Beat 2)
  { e: 36.00, dur: 2.95, midi: 73, vel: 0.78, legato: false },               // Bar 7: C#5
  { e: 39.00, dur: 2.15, midi: 68, vel: 0.72, legato: true, breath: true },  // Bar 7: G#4
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.085, reverbSend: 0.38,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 75, vibCents: 10,
  cutoffBase: 2050, triBlend: 0.46, stemName: 'violinHarmony',
});

// 8E. Crystalline 8-Bit Triangle Celesta (Floating in the Half-Bar Silences & Breaths!)
const CHIME_NOTES = [
  { e: 0.00, midi: 90, vel: 0.48, pan: -0.38 },  // Bar 1: F#6
  { e: 9.00, midi: 90, vel: 0.56, pan: +0.40 },  // Bar 2 Beat 2 (Violin rest): F#6
  { e: 10.50, midi: 86, vel: 0.44, pan: -0.36 }, // Bar 2 Beat 2 (Violin rest): D6
  { e: 21.00, midi: 81, vel: 0.54, pan: -0.40 }, // Bar 4 Beat 2 (Violin rest): A5
  { e: 22.50, midi: 90, vel: 0.46, pan: +0.38 }, // Bar 4 Beat 2 (Violin rest): F#6
  { e: 24.00, midi: 85, vel: 0.50, pan: +0.36 }, // Bar 5 (DMaj7): C#6
  { e: 33.00, midi: 90, vel: 0.56, pan: -0.38 }, // Bar 6 Beat 2 (Violin rest): F#6
  { e: 34.50, midi: 83, vel: 0.46, pan: +0.40 }, // Bar 6 Beat 2 (Violin rest): B5
  { e: 42.50, midi: 92, vel: 0.50, pan: -0.36 }, // Bar 8 Beat 1 (Violin breath): G#6
  { e: 45.00, midi: 85, vel: 0.46, pan: +0.38 }, // Bar 8 (Eighth-rest breath): C#6
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({ startSec: passStart + c.e * EIGHTH_SEC, midi: c.midi, velocity: c.vel, pan: c.pan, durSec: 1.65, reverbSend: 0.44 });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, fb, damp) {
    this.buf = new Float64Array(len); this.idx = 0;
    this.fb = fb; this.d1 = damp; this.d2 = 1.0 - damp; this.fs = 0;
  }
  process(x) {
    const out = this.buf[this.idx];
    this.fs = out * this.d2 + this.fs * this.d1;
    this.buf[this.idx] = x + this.fs * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(len, fb = 0.5) { this.buf = new Float64Array(len); this.idx = 0; this.fb = fb; }
  process(x) {
    const b = this.buf[this.idx];
    this.buf[this.idx] = x + b * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return b - x;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelay = Math.round(0.018 * SR);
  const preL = new Float64Array(preDelay), preR = new Float64Array(preDelay);
  let preIdx = 0;
  const combLens = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], spread = 23;
  const combsL = combLens.map((n) => new DampedComb(n, 0.808, 0.39));
  const combsR = combLens.map((n) => new DampedComb(n + spread, 0.808, 0.39));
  const apLens = [556, 441, 341, 225];
  const apsL = apLens.map((n) => new AllpassDiffuser(n, 0.5));
  const apsR = apLens.map((n) => new AllpassDiffuser(n + spread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR);
  const mixL = new Float64Array(TOTAL_FRAMES), mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.038;
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0, dryEnergyPass2 = 0, wetEnergyPass2 = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const pdL = preL[preIdx], pdR = preR[preIdx];
    preL[preIdx] = inL[i] * 0.78 + inR[i] * 0.22;
    preR[preIdx] = inR[i] * 0.78 + inL[i] * 0.22;
    if (++preIdx >= preDelay) preIdx = 0;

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

// 10. MASTER BUS: ANTIQUE CHAMBER WARMTH EQ, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40), w0 = (TWO_PI * freq) / SR;
  const cosW = Math.cos(w0), t = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  let b0, b1, b2, a0, a1, a2;
  if (type === 'low') {
    b0 = A * ((A + 1) - (A - 1) * cosW + t); b1 = 2 * A * ((A - 1) - (A + 1) * cosW); b2 = A * ((A + 1) - (A - 1) * cosW - t);
    a0 = (A + 1) + (A - 1) * cosW + t; a1 = -2 * ((A - 1) + (A + 1) * cosW); a2 = (A + 1) + (A - 1) * cosW - t;
  } else {
    b0 = A * ((A + 1) + (A - 1) * cosW + t); b1 = -2 * A * ((A - 1) + (A + 1) * cosW); b2 = A * ((A + 1) + (A - 1) * cosW - t);
    a0 = (A + 1) - (A - 1) * cosW + t; a1 = 2 * ((A - 1) - (A + 1) * cosW); a2 = (A + 1) - (A - 1) * cosW - t;
  }
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 110, 1.1), lowR = createShelf('low', 110, 1.1);
const airL = createShelf('high', 7000, 0.7), airR = createShelf('high', 7000, 0.7);
const dcCoeff = 0.9993, drive = 1.24, invTanhDrive = 1.0 / Math.tanh(drive);
let dcXL = 0, dcYL = 0, dcXR = 0, dcYR = 0;

for (let i = 0; i < TOTAL_FRAMES; i++) {
  let l = processBiquad(airL, processBiquad(lowL, mixedL[i]));
  let r = processBiquad(airR, processBiquad(lowR, mixedR[i]));
  const mid = 0.5 * (l + r), side = 0.5 * (l - r) * 1.08;
  l = mid + side; r = mid - side;
  const yL = l - dcXL + dcCoeff * dcYL; dcXL = l; dcYL = yL;
  const yR = r - dcXR + dcCoeff * dcYR; dcXR = r; dcYR = yR;
  mixedL[i] = Math.tanh(yL * drive) * invTanhDrive;
  mixedR[i] = Math.tanh(yR * drive) * invTanhDrive;
}

// 11. EXTRACT PASS 2 [661500 .. 1323000) & NORMALIZE TO -1.0 dBFS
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

const normGain = Math.pow(10, -1.0 / 20) / peakBefore;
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
const rmsStereo = Math.sqrt(0.5 * (sumSqL + sumSqR) / LOOP_FRAMES);
const rmsDb = 20 * Math.log10(rmsStereo);
const peakDb = 20 * Math.log10(peakAfter);
const dcOffsetL = sumDcL / LOOP_FRAMES, dcOffsetR = sumDcR / LOOP_FRAMES;

// 12. WRITE 16-BIT STEREO PCM WAV (WITH TPDF DITHER)
function writeWav16Stereo(filePath, left, right, sampleRate) {
  const numFrames = left.length, dataSize = numFrames * 4;
  const buf = Buffer.alloc(44 + dataSize);
  buf.write('RIFF', 0, 'ascii'); buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8, 'ascii'); buf.write('fmt ', 12, 'ascii');
  buf.writeUInt32LE(16, 16); buf.writeUInt16LE(1, 20); buf.writeUInt16LE(2, 22);
  buf.writeUInt32LE(sampleRate, 24); buf.writeUInt32LE(sampleRate * 4, 28);
  buf.writeUInt16LE(4, 32); buf.writeUInt16LE(16, 34);
  buf.write('data', 36, 'ascii'); buf.writeUInt32LE(dataSize, 40);

  const ditherRng = createRng(0xC81A53C);
  for (let i = 0, off = 44; i < numFrames; i++, off += 4) {
    const dL = (ditherRng() - ditherRng()) / 32768, dR = (ditherRng() - ditherRng()) / 32768;
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), off);
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), off + 2);
  }
  fs.writeFileSync(filePath, buf);
  return buf.length;
}

const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 13. BUILT-IN SOLFÈGE, COUNTERPOINT & AUDIO SELF-AUDIT
function unionSpanPct(intervals, total) {
  const sorted = intervals.map(([a, b]) => [Math.max(0, a), Math.min(total, b)]).filter(([a, b]) => b > a).sort((x, y) => x[0] - y[0]);
  let covered = 0, curA = -1, curB = -1;
  for (const [a, b] of sorted) {
    if (a > curB) { if (curB > curA) covered += curB - curA; curA = a; curB = b; }
    else if (b > curB) curB = b;
  }
  if (curB > curA) covered += curB - curA;
  return (covered / total) * 100;
}

function audioActivePct(buf, relDb = -36) {
  let maxAbs = 0;
  for (let i = 0; i < buf.length; i++) { const a = Math.abs(buf[i]); if (a > maxAbs) maxAbs = a; }
  if (maxAbs === 0) return 0;
  const win = Math.round(0.025 * SR), thresh = maxAbs * Math.pow(10, relDb / 20);
  let active = 0, total = 0;
  for (let i = 0; i < buf.length; i += win) {
    const end = Math.min(buf.length, i + win);
    let sq = 0;
    for (let j = i; j < end; j++) sq += buf[j] * buf[j];
    if (Math.sqrt(sq / (end - i)) >= thresh) active++;
    total++;
  }
  return (active / total) * 100;
}

function auditParallelFifthsAndOctaves(bassList, melList) {
  const bassAt = (t) => (bassList.find((b) => t >= b.e - 1e-6 && t < b.e + b.dur - 1e-6) || bassList[0]).midi;
  const melAt = (t) => { const m = melList.find((n) => t >= n.e - 1e-6 && t < n.e + n.dur - 1e-6); return m ? m.midi : null; };
  const times = Array.from(new Set([...bassList.map((b) => b.e), ...melList.map((m) => m.e)])).sort((a, b) => a - b);
  const states = times.map((t) => ({ t, bass: bassAt(t), mel: melAt(t) })).filter((s) => s.mel !== null);
  let p5 = 0, p8 = 0;
  for (let i = 0; i < states.length; i++) {
    const a = states[i], b = states[(i + 1) % states.length];
    const dB = b.bass - a.bass, dM = b.mel - a.mel;
    if (dB === 0 || dM === 0 || Math.sign(dB) !== Math.sign(dM)) continue;
    const iA = ((a.mel - a.bass) % 12 + 12) % 12, iB = ((b.mel - b.bass) % 12 + 12) % 12;
    if (iA === 7 && iB === 7) p5++;
    if (iA === 0 && iB === 0) p8++;
  }
  return { p5, p8 };
}

const cpAudit = auditParallelFifthsAndOctaves(BASS_TIMELINE, VIOLIN_LEAD);
const bassLtOk = PIANO_BARS[2].bass2 === 41 && PIANO_BARS[3].bass1 === 42;
const pianoLtOk = PIANO_BARS[7].v2.at(-1) === 65 && PIANO_BARS[0].v1.at(-1) === 66;
const violinLtOk = VIOLIN_LEAD.at(-1).midi === 77 && VIOLIN_LEAD[0].midi === 78;
const suspOk = VIOLIN_LEAD.some((n) => n.e === 36 && n.midi === 78) && VIOLIN_LEAD.some((n) => n.e === 39 && n.midi === 77)
  && PIANO_BARS[6].v1.at(-1) === 66 && PIANO_BARS[6].v2.at(-1) === 65;
const seventhsOk = VIOLIN_LEAD.some((n) => n.e === 17 && n.midi === 71) && VIOLIN_LEAD.some((n) => n.e === 18 && n.midi === 69)
  && VIOLIN_LEAD.some((n) => n.e === 29 && n.midi === 73) && VIOLIN_LEAD.some((n) => n.e === 30 && n.midi === 71)
  && PIANO_BARS[2].v2.includes(59) && PIANO_BARS[3].v1.includes(57)
  && PIANO_BARS[4].v2.includes(61) && PIANO_BARS[5].v1.includes(59)
  && PIANO_BARS[5].v2.includes(66) && PIANO_BARS[6].v1.includes(66) && PIANO_BARS[6].v2.includes(65)
  && PIANO_BARS[7].v2.includes(59) && PIANO_BARS[0].v1.includes(57);

const violinScorePct = unionSpanPct(VIOLIN_LEAD.map((n) => [n.e, n.e + n.dur]), LOOP_EIGHTHS);
const clavecinScorePct = unionSpanPct(CLAVECIN_SCORE.map(([e, dur]) => [e, e + dur]), LOOP_EIGHTHS);
const harmScorePct = unionSpanPct(VIOLIN_HARMONY.map((n) => [n.e, n.e + n.dur]), LOOP_EIGHTHS);
const violinAudioPct = audioActivePct(stemBuf.violinLead, -36);
const clavecinAudioPct = audioActivePct(stemBuf.clavecin, -36);
const pianoAudioPct = audioActivePct(stemBuf.piano, -36);
const chimeAudioPct = audioActivePct(stemBuf.chime, -36);

const stemDb = (name) => {
  const b = stemBuf[name];
  let sq = 0; for (let i = 0; i < LOOP_FRAMES; i++) sq += b[i] * b[i];
  const rms = Math.sqrt(sq / LOOP_FRAMES) * normGain;
  return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
};
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

const checks = {
  tuning: Math.abs(midiToFreq(69) - 415.0) < 1e-9,
  counterpoint: cpAudit.p5 === 0 && cpAudit.p8 === 0,
  solfege: bassLtOk && pianoLtOk && violinLtOk && suspOk && seventhsOk,
  violinActive: violinScorePct <= 70 && violinAudioPct <= 70,
  clavecinActive: clavecinScorePct <= 48 && clavecinAudioPct <= 50,
  frames: LOOP_FRAMES === 661500,
  peak: Math.abs(peakDb - (-1.0)) < 0.05,
  rms: rmsDb >= -17.0 && rmsDb <= -13.0,
  dc: Math.abs(dcOffsetL) < 0.001 && Math.abs(dcOffsetR) < 0.001,
  finite: !hasBadValues,
  seam: maxSeamDelta < 0.015,
};

console.log('=== 03C: Barcarolle des Ombres (F# Minor 6/8 Siciliana · A4=415 Hz) — Audit ===');
console.log(`Output WAV     : ${OUTPUT_WAV}`);
console.log(`File size      : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Tuning         : A4 = ${midiToFreq(69).toFixed(1)} Hz (F#4 = ${midiToFreq(66).toFixed(2)} Hz) [${checks.tuning ? 'PASS' : 'FAIL'}]`);
console.log(`Meter / Tempo  : 6/8 Siciliana @ ${DOTTED_Q_BPM} dotted-quarter BPM (1 eighth = ${EIGHTH_SEC}s, 8 bars = ${LOOP_SEC.toFixed(6)}s)`);
console.log(`Format         : ${SR} Hz, 16-bit PCM Stereo | ${LOOP_FRAMES} frames [${checks.frames ? 'PASS' : 'FAIL'}]`);
console.log(`Counterpoint   : Bass vs Violin Lead parallel 5ths=${cpAudit.p5}, parallel 8ths=${cpAudit.p8} [${checks.counterpoint ? 'PASS' : 'FAIL'}]`);
console.log(`Solfège rules  : LT(E#->F#)=${bassLtOk && pianoLtOk && violinLtOk ? 'OK' : 'FAIL'}, 4-3 Susp(F#->E#)=${suspOk ? 'OK' : 'FAIL'}, 7ths(V65/VI7/iiø7/V7)=${seventhsOk ? 'OK' : 'FAIL'} [${checks.solfege ? 'PASS' : 'FAIL'}]`);
console.log(`Active time %  : Violin=${violinScorePct.toFixed(1)}% score / ${violinAudioPct.toFixed(1)}% audio (<=70%: ${checks.violinActive ? 'PASS' : 'FAIL'})`);
console.log(`                 Clavecin=${clavecinScorePct.toFixed(1)}% score / ${clavecinAudioPct.toFixed(1)}% audio (<=50%: ${checks.clavecinActive ? 'PASS' : 'FAIL'})`);
console.log(`                 Piano=${pianoAudioPct.toFixed(1)}% audio, Harm=${harmScorePct.toFixed(1)}% score, Chime=${chimeAudioPct.toFixed(1)}% audio`);
console.log(`Peak level     : ${peakAfter.toFixed(5)} (${peakDb.toFixed(2)} dBFS) [${checks.peak ? 'PASS' : 'FAIL'}]`);
console.log(`Stereo RMS     : ${rmsStereo.toFixed(5)} (${rmsDb.toFixed(2)} dBFS) [-17..-13 dBFS: ${checks.rms ? 'PASS' : 'FAIL'}]`);
console.log(`Dry / Wet RMS  : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
console.log(`Stems (mono)   : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
console.log(`DC offset      : L=${dcOffsetL.toExponential(3)}, R=${dcOffsetR.toExponential(3)} (<0.001: ${checks.dc ? 'PASS' : 'FAIL'})`);
console.log(`NaN / Inf      : ${hasBadValues ? 'FAIL' : '0 (CLEAN)'} [${checks.finite ? 'PASS' : 'FAIL'}]`);
console.log(`Loop seam Δ    : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} (<0.015: ${checks.seam ? 'PASS' : 'FAIL'})`);

const failed = Object.entries(checks).filter(([, ok]) => !ok).map(([k]) => k);
if (failed.length > 0) {
  console.error(`AUDIT FAILED: ${failed.join(', ')}`);
  process.exit(1);
}
console.log('ALL SOLFÈGE, COUNTERPOINT & AUDIO CHECKS PASSED!');
