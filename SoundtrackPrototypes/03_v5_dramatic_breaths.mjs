#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03-V5:
 * "Référence 03 — Silences Dramatiques & Climax Gothique" (Expressive Pauses & Climax)
 * Key: G Harmonic Minor (G, A, Bb, C, D, Eb, F#) | A4 = 440 Hz | 96 BPM | 3/4 Waltz | 8 bars = 15.000000 s
 * Progression: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | Gm/D -> D7(b9) [Caesura + Solo Clavecin]
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: renders 2 consecutive passes (30.000s = 1,323,000 frames), extracts Pass 2 [661500..1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03_v5_dramatic_breaths.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100;
const BPM = 96;
const BEAT_SEC = 60 / BPM;               // 0.625 s
const BAR_BEATS = 3;                     // 3/4 waltz time
const BAR_SEC = BEAT_SEC * BAR_BEATS;    // 1.875 s
const NUM_BARS = 8;
const LOOP_BEATS = NUM_BARS * BAR_BEATS; // 24 beats
const LOOP_SEC = NUM_BARS * BAR_SEC;     // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;     // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES
const midiToFreq = (midi) => 440 * Math.pow(2, (midi - 69) / 12);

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

// 3. MIX BUSES (DRY + BALLROOM REVERB SEND + PER-STEM METERING)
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

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO (with crisp felt-damper lift support for breaths)
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.55, seed = 1, reverbSend = 0.24 }) {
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
      w1: (TWO_PI * fn) / SR,
      w2: (TWO_PI * (fn + detuneHz)) / SR,
      amp,
      decayFast: Math.exp(-1 / (tauFast * SR)),
      decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25,
      p2: rng() * 0.45 + 0.3,
      envFast: 0.58,
      envSlow: 0.42,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.34 * Math.pow(velocity, 1.32)) / Math.max(1.0, normSum * 0.50);

  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (120 + Math.min(165, f0 * 0.42))) / SR;
  let hammerLp = 0;
  const lpAlpha = 0.14 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.004 + 0.004 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.030, sustainTail * 0.28) * SR));
  let releaseEnv = 1.0;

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

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (HARPSICHORD, 8' + 4' stops)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.72, seed = 100, reverbSend = 0.23 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const releaseFrames = Math.round(0.10 * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.12, Math.min(0.54, 0.32 + ((midi - 72) / 36) * 0.18));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pluckPos = 0.138;
  const B = 0.00018;
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * pluckPos));
    const amp = (0.38 + 0.62 * comb) / Math.pow(n, 0.84);
    const pitchScale = Math.pow(440 / Math.max(110, f0), 0.35);
    const tau = (0.98 * pitchScale) / Math.pow(n, 0.76);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * 0.17));
    const amp = 0.24 * (0.42 + 0.58 * comb) / Math.pow(n, 0.90);
    const tau = 0.52 / Math.pow(n, 0.85);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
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
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.030;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.64 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE VIOLIN / PWM STRINGS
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
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0017 : 0.015);
      const atkSamples = active.legato ? 0.036 * SR : 0.072 * SR;
      const tailFadeSamples = active.breath ? 0.042 * SR : 0.025 * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.72 * SR) targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);

      env += (targetEnv - env) * (targetEnv > env ? 0.0044 : 0.0040);
      noteAge++;
    } else {
      // Crisp bow lift on explicit breath notes so pauses & caesuras are crystal-clear
      env *= active && active.breath ? 0.9945 : 0.9978;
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
    const high = rawOsc - svfLow - 0.85 * svfBand;
    svfBand += f * high;
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.55, pan = 0.0, durSec = 1.60, reverbSend = 0.44 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR;
  const w2 = (TWO_PI * f0 * 2.0) / SR;
  const w3 = (TWO_PI * f0 * 3.004) / SR;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;
  const d1 = Math.exp(-1 / (0.48 * SR)), d2 = Math.exp(-1 / (0.24 * SR)), d3 = Math.exp(-1 / (0.14 * SR));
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
    ph2 += w2; ph3 += w3;
    e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — V5 "SILENCES DRAMATIQUES & CLIMAX GOTHIQUE" (G HARMONIC MINOR, 8 BARS)
// Gm | Cm/G | D7/F# | Gm [Breath 2.5] | EbMaj7 | Cm7 | Adim7 | Gm/D -> D7(b9) [Caesura + Solo Clavecin]

// 8A. Gothic Romantic Piano 3/4 Waltz Accompaniment
const PIANO_BARS = [
  { label: 'Gm',     bass: [31, 43], chord: [50, 55, 58],     dyn: 0.85 },                          // Bar 1
  { label: 'Cm/G',   bass: [31, 43], chord: [48, 51, 55],     dyn: 0.89 },                          // Bar 2
  { label: 'D7/F#',  bass: [30, 42], chord: [48, 50, 54, 57], dyn: 0.95 },                          // Bar 3
  { label: 'Gm',     bass: [31, 43], chord: [50, 55, 58],     dyn: 0.87, breathBar4: true },        // Bar 4: Collective lift at beat 2.5!
  { label: 'EbMaj7', bass: [39, 51], chord: [55, 58, 62],     dyn: 1.04 },                          // Bar 5: Lush bloom!
  { label: 'Cm7',    bass: [36, 48], chord: [51, 55, 58],     dyn: 0.99 },                          // Bar 6
  { label: 'Adim7',  bass: [33, 45], chord: [48, 51, 54, 57], dyn: 1.07 },                          // Bar 7
  { label: 'Gm/D->D7(b9)', bass: [38, 50], chord1: [55, 58, 62], chord2: [54, 57, 60, 63], dyn: 1.12, cadentialBar8: true }, // Bar 8
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;

    if (b.breathBar4) {
      // Bar 4: "OOM" (beat 1) - "pah" (beat 2) -> crisp felt-damper lift at beat 2.5 (10.50) for collective inhale!
      b.bass.forEach((midi, idx) => {
        const subTrim = midi <= 31 ? 0.88 : 1.0;
        renderPianoNote({
          startSec: barStart + idx * 0.008, durSec: BEAT_SEC * 1.40, midi,
          velocity: Math.min(0.95, (idx === 0 ? 0.80 : 0.68) * dyn * subTrim),
          sustainTail: 0.13, seed: 1000 + bar * 31 + idx, reverbSend: 0.22,
        });
      });
      b.chord.forEach((midi, idx) => {
        const topAccent = idx === b.chord.length - 1 ? 1.08 : 0.94;
        renderPianoNote({
          startSec: barStart + BEAT_SEC + 0.006 + idx * 0.012, durSec: BEAT_SEC * 0.40, midi,
          velocity: Math.min(0.90, 0.64 * dyn * topAccent),
          sustainTail: 0.13, seed: 2000 + bar * 47 + idx, reverbSend: 0.26,
        });
      });
      // Beat 2.5-3.0: collective breath; Beat 3: Violin D5 enters solo before Bar 5 EbMaj7 bloom!
      continue;
    }

    if (b.cadentialBar8) {
      // Bar 8: Textbook Cadential 6/4 Gm/D (beat 1) -> D7(b9) (beat 2) -> Aristocratic Caesura (beat 2.5+)!
      b.bass.forEach((midi, idx) => {
        renderPianoNote({
          startSec: barStart + idx * 0.008, durSec: BEAT_SEC * 1.40, midi,
          velocity: Math.min(0.95, (idx === 0 ? 0.84 : 0.72) * dyn),
          sustainTail: 0.13, seed: 1000 + bar * 31 + idx, reverbSend: 0.24,
        });
      });
      // Beat 1: Rolled cadential 6/4 Gm/D [G3, Bb3, D4] over D bass (warm aristocratic arpeggiation)
      b.chord1.forEach((midi, idx) => {
        const topAccent = idx === b.chord1.length - 1 ? 1.08 : 0.95;
        renderPianoNote({
          startSec: barStart + 0.022 + idx * 0.014, durSec: BEAT_SEC * 0.90, midi,
          velocity: Math.min(0.90, 0.65 * dyn * topAccent),
          sustainTail: 0.22, seed: 2500 + bar * 41 + idx, reverbSend: 0.28,
        });
      });
      // Beat 2: Expressive D7(b9) [F#3, A3, C4, Eb4] (4->3, 6->5, 8->7) -> crisp damper lift at 22.42!
      b.chord2.forEach((midi, idx) => {
        const topAccent = idx === b.chord2.length - 1 ? 1.06 : 0.96;
        renderPianoNote({
          startSec: barStart + BEAT_SEC + 0.006 + idx * 0.011, durSec: BEAT_SEC * 0.40, midi,
          velocity: Math.min(0.93, 0.70 * dyn * topAccent),
          sustainTail: 0.13, seed: 2000 + bar * 47 + idx, reverbSend: 0.30,
        });
      });
      // Beat 2.5-3.0+: Piano silent through the Aristocratic Caesura & Solo Baroque Clavecin turnaround!
      continue;
    }

    // Standard 3/4 Gothic Waltz bar: OOM - pah - pah
    b.bass.forEach((midi, idx) => {
      const subTrim = midi <= 31 ? 0.88 : 1.0;
      renderPianoNote({
        startSec: barStart + idx * 0.008, durSec: BEAT_SEC * 2.55, midi,
        velocity: Math.min(0.95, (idx === 0 ? 0.80 : 0.68) * dyn * subTrim),
        sustainTail: 0.56, seed: 1000 + bar * 31 + idx, reverbSend: 0.20,
      });
    });
    b.chord.forEach((midi, idx) => {
      const topAccent = idx === b.chord.length - 1 ? 1.08 : 0.94;
      renderPianoNote({
        startSec: barStart + BEAT_SEC + 0.006 + idx * 0.013, durSec: BEAT_SEC * 0.94, midi,
        velocity: Math.min(0.92, 0.64 * dyn * topAccent),
        sustainTail: 0.44, seed: 2000 + bar * 47 + idx, reverbSend: 0.25,
      });
    });
    const chord3 = b.chord3 || b.chord;
    chord3.forEach((midi, idx) => {
      const topAccent = idx === chord3.length - 1 ? 1.05 : 0.92;
      renderPianoNote({
        startSec: barStart + BEAT_SEC * 2.0 + idx * 0.009, durSec: BEAT_SEC * 0.80, midi,
        velocity: Math.min(0.88, 0.50 * dyn * topAccent),
        sustainTail: 0.38, seed: 3000 + bar * 53 + idx, reverbSend: 0.25,
      });
    });
  }
}

// 8B. Ornate Baroque Clavecin (~60% active — breathes around Violin + Solo Turnaround in Bar 8)
// Format: [beat, dur, midi, vel]
const CLAVECIN_SCORE = [
  // Bar 1 (Gm): Downbeat lower mordent + beat 2 sparkle, lifts cleanly on beat 3
  [0.00, 0.14, 67, 0.80], [0.125, 0.14, 66, 0.66], [0.25, 0.50, 67, 0.84],
  [1.00, 0.28, 70, 0.74], [1.25, 0.28, 74, 0.66], [1.50, 0.28, 79, 0.78], [1.75, 0.28, 82, 0.74],
  // Bar 2 (Cm/G): Rolled triad + beat 2 shimmer, lifts before Violin's beat 3 micro-breath
  [3.00, 0.62, 60, 0.68], [3.03, 0.59, 63, 0.72], [3.06, 0.56, 67, 0.78],
  [4.00, 0.28, 72, 0.74], [4.25, 0.28, 75, 0.68], [4.50, 0.28, 79, 0.80], [4.75, 0.28, 84, 0.78],
  [5.00, 0.28, 79, 0.72], [5.25, 0.24, 75, 0.62],
  // Bar 3 (D7/F#): Rolled dominant, breathes under Violin F#5->G5, answers beat 3 resolving F#4->G4
  [6.00, 0.62, 66, 0.74], [6.03, 0.59, 69, 0.78], [6.06, 0.56, 72, 0.80], [6.09, 0.53, 74, 0.84],
  [8.00, 0.26, 74, 0.76], [8.25, 0.26, 72, 0.72], [8.50, 0.26, 69, 0.70], [8.75, 0.22, 66, 0.74],
  // Bar 4 (Gm): Mordent + soft echo -> LIFTS AT BEAT 2.5 (10.50-11.00 breath!) -> gentle lift into Bar 5
  [9.00, 0.14, 67, 0.78], [9.125, 0.14, 66, 0.64], [9.25, 0.48, 67, 0.80],
  [10.00, 0.22, 70, 0.64], [10.20, 0.20, 74, 0.62],
  [11.50, 0.24, 70, 0.60], [11.75, 0.23, 74, 0.68],
  // Bar 5 (EbMaj7): Luminous rolled Maj7 + upper arpeggio, breathes on beat 3
  [12.00, 0.68, 63, 0.76], [12.03, 0.65, 67, 0.80], [12.06, 0.62, 70, 0.84], [12.09, 0.59, 74, 0.88],
  [13.00, 0.28, 70, 0.78], [13.25, 0.28, 74, 0.74], [13.50, 0.28, 79, 0.86], [13.75, 0.28, 82, 0.82],
  [14.00, 0.26, 79, 0.74],
  // Bar 6 (Cm7): Rolled Cm7 + baroque wave, lifts early for Bar 6 beat 3 micro-breath
  [15.00, 0.62, 60, 0.74], [15.03, 0.59, 63, 0.78], [15.06, 0.56, 67, 0.82], [15.09, 0.53, 70, 0.84],
  [16.00, 0.28, 75, 0.78], [16.25, 0.28, 79, 0.76], [16.50, 0.28, 82, 0.86], [16.75, 0.28, 84, 0.82],
  [17.00, 0.25, 79, 0.72],
  // Bar 7 (Adim7): Spacious dramatic build ascending into Bar 8 cadential 6/4
  [18.00, 0.26, 69, 0.82], [18.50, 0.26, 75, 0.80],
  [19.25, 0.26, 78, 0.80], [19.50, 0.26, 81, 0.86],
  [20.00, 0.26, 75, 0.80], [20.25, 0.26, 78, 0.78], [20.50, 0.26, 81, 0.86], [20.75, 0.24, 84, 0.90],
  // Bar 8 (Gm/D -> D7b9): Cadential swell (beats 1-2) -> CAESURA (22.45-23.25) -> Solo Turnaround (C5->Bb4, A4->F#4->G4)!
  [21.00, 0.58, 62, 0.78], [21.03, 0.55, 67, 0.82], [21.06, 0.52, 70, 0.86], [21.09, 0.49, 74, 0.90],
  [22.00, 0.32, 66, 0.80], [22.02, 0.30, 69, 0.82], [22.04, 0.28, 72, 0.86], [22.06, 0.26, 75, 0.84],
  // Solo Baroque Clavecin Turnaround Pickup (unaccompanied, sweeping effortlessly into Bar 1 G4!)
  [23.1875, 0.18, 72, 0.66], // C5  (dominant 7th)
  [23.3750, 0.18, 70, 0.70], // Bb4 (7th resolves downward C5 -> Bb4!)
  [23.5625, 0.18, 69, 0.72], // A4  (5th of D7)
  [23.7500, 0.18, 66, 0.78], // F#4 (leading tone resolves upward F#4 -> G4 on Bar 1!)
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => {
    renderClavecinNote({
      startSec: passStart + beat * BEAT_SEC,
      durSec: dur * BEAT_SEC,
      midi, velocity: vel,
      seed: 5000 + idx * 17,
      reverbSend: beat >= 23.0 ? 0.32 : 0.23,
    });
  });
}

// 8C. 8-Bit Chiptune Expressive PWM Violin (Main Theme — Faithful to 03, Strict Solfège + Dramatic Breaths)
const VIOLIN_LEAD = [
  // Bar 1 (Gm): Iconic Track 03 theme
  { beat: 0.00, dur: 1.50, midi: 74, vel: 0.86, legato: false }, // D5
  { beat: 1.50, dur: 0.50, midi: 75, vel: 0.82, legato: true },  // Eb5
  { beat: 2.00, dur: 0.50, midi: 74, vel: 0.78, legato: true },  // D5
  { beat: 2.50, dur: 0.50, midi: 70, vel: 0.76, legato: true },  // Bb4
  // Bar 2 (Cm/G): Crisp micro-breath on Beat 3 (5.84 -> 6.00)
  { beat: 3.00, dur: 1.50, midi: 72, vel: 0.86, legato: true },  // C5
  { beat: 4.50, dur: 0.50, midi: 75, vel: 0.84, legato: true },  // Eb5
  { beat: 5.00, dur: 0.48, midi: 79, vel: 0.90, legato: true },  // G5
  { beat: 5.50, dur: 0.34, midi: 75, vel: 0.82, legato: true, breath: true }, // Eb5 -> micro-breath!
  // Bar 3 (D7/F#): Leading tone F#5 resolves UP to G5, dominant 7th C5 resolves DOWN to Bar 4 Bb4!
  { beat: 6.00, dur: 1.25, midi: 78, vel: 0.92, legato: false }, // F#5
  { beat: 7.25, dur: 0.25, midi: 79, vel: 0.88, legato: true },  // G5  (F#5 -> G5 upward resolution!)
  { beat: 7.50, dur: 0.50, midi: 74, vel: 0.82, legato: true },  // D5
  { beat: 8.00, dur: 1.00, midi: 72, vel: 0.80, legato: true },  // C5  (7th -> resolves down to Bb4!)
  // Bar 4 (Gm): Half-Phrase Collective Breath at Beat 2.5 (10.48 -> 11.00), then famous D5 pickup!
  { beat: 9.00, dur: 1.00, midi: 70, vel: 0.82, legato: true },  // Bb4 (resolution of C5!)
  { beat: 10.00, dur: 0.48, midi: 67, vel: 0.76, legato: true, breath: true }, // G4 -> collective breath!
  { beat: 11.00, dur: 1.00, midi: 74, vel: 0.90, legato: false }, // D5 pickup into EbMaj7 bloom!
  // Bar 5 (EbMaj7): Lush soaring bloom
  { beat: 12.00, dur: 1.50, midi: 79, vel: 0.98, legato: true }, // G5
  { beat: 13.50, dur: 0.50, midi: 74, vel: 0.86, legato: true }, // D5
  { beat: 14.00, dur: 0.50, midi: 75, vel: 0.84, legato: true }, // Eb5
  { beat: 14.50, dur: 0.50, midi: 74, vel: 0.82, legato: true }, // D5
  // Bar 6 (Cm7): Crisp micro-breath on Beat 3 (17.84 -> 18.00)
  { beat: 15.00, dur: 1.50, midi: 75, vel: 0.90, legato: true }, // Eb5
  { beat: 16.50, dur: 0.50, midi: 72, vel: 0.82, legato: true }, // C5
  { beat: 17.00, dur: 0.48, midi: 74, vel: 0.84, legato: true }, // D5
  { beat: 17.50, dur: 0.34, midi: 70, vel: 0.80, legato: true, breath: true }, // Bb4 -> micro-breath!
  // Bar 7 (Adim7): Emotionally gripping ascending climax C5 -> Eb5 -> F#5
  { beat: 18.00, dur: 1.00, midi: 72, vel: 0.88, legato: false }, // C5
  { beat: 19.00, dur: 1.00, midi: 75, vel: 0.94, legato: true },  // Eb5
  { beat: 20.00, dur: 1.00, midi: 78, vel: 0.98, legato: true },  // F#5 (leading tone!)
  // Bar 8 (Gm/D -> D7b9): Gothic Apex G5 (4th) -> F#5 (3rd), then ARISTOCRATIC CAESURA (22.48 -> 24.00)!
  { beat: 21.00, dur: 1.00, midi: 79, vel: 1.00, legato: true },  // G5  (F#5->G5 apex over cadential 6/4!)
  { beat: 22.00, dur: 0.48, midi: 78, vel: 0.94, legato: true, breath: true }, // F#5 on D7 -> crisp caesura lift!
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.144, reverbSend: 0.35,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12,
  cutoffBase: 2750, triBlend: 0.33, stemName: 'violinLead',
});

// 8D. Tender 8-Bit Strings Harmony Counter-Voice (Bars 5–8 Symphonic Swell, textbook 6->5 cadence!)
const VIOLIN_HARMONY = [
  // Bar 5 (EbMaj7)
  { beat: 12.00, dur: 1.50, midi: 70, vel: 0.72, legato: false }, // Bb4
  { beat: 13.50, dur: 1.00, midi: 70, vel: 0.68, legato: true },  // Bb4
  { beat: 14.50, dur: 0.50, midi: 67, vel: 0.64, legato: true },  // G4
  // Bar 6 (Cm7): breathes cleanly with Lead at 17.84
  { beat: 15.00, dur: 1.50, midi: 67, vel: 0.70, legato: true },  // G4
  { beat: 16.50, dur: 0.50, midi: 63, vel: 0.66, legato: true },  // Eb4
  { beat: 17.00, dur: 0.48, midi: 67, vel: 0.66, legato: true },  // G4
  { beat: 17.50, dur: 0.34, midi: 67, vel: 0.64, legato: true, breath: true }, // G4 -> micro-breath!
  // Bar 7 (Adim7): lush parallel-3rd ascent under Lead (0 parallel 5ths/8ths vs Bass A!)
  { beat: 18.00, dur: 1.00, midi: 69, vel: 0.74, legato: false }, // A4
  { beat: 19.00, dur: 1.00, midi: 72, vel: 0.80, legato: true },  // C5
  { beat: 20.00, dur: 1.00, midi: 72, vel: 0.84, legato: true },  // C5 (steps down to Bb4!)
  // Bar 8 (Gm/D -> D7b9): Textbook cadential 6/4 -> 5/3 (Bb4 -> A4), lifts with Lead at 22.48!
  { beat: 21.00, dur: 1.00, midi: 70, vel: 0.88, legato: true },  // Bb4 (6th above D bass!)
  { beat: 22.00, dur: 0.48, midi: 69, vel: 0.82, legato: true, breath: true }, // A4 (5th above D) -> caesura!
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.074, reverbSend: 0.37,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10,
  cutoffBase: 2100, triBlend: 0.46, stemName: 'violinHarmony',
});

// 8E. Delicate 8-Bit Triangle Celesta / Nocturnal Chime Accents (clear of Bar 4 & Bar 8 pauses)
const CHIME_NOTES = [
  { beat: 0.00, midi: 79, vel: 0.58, pan: -0.38, dur: 1.60 },  // Bar 1: G5
  { beat: 0.06, midi: 86, vel: 0.50, pan: +0.40, dur: 1.60 },  // Bar 1: D6
  { beat: 6.00, midi: 90, vel: 0.44, pan: -0.42, dur: 1.35 },  // Bar 3: F#6
  { beat: 7.25, midi: 91, vel: 0.36, pan: +0.38, dur: 1.25 },  // Bar 3: G6 (leading tone shimmer!)
  { beat: 12.00, midi: 82, vel: 0.62, pan: +0.36, dur: 1.65 }, // Bar 5: Bb5
  { beat: 12.06, midi: 91, vel: 0.54, pan: -0.40, dur: 1.65 }, // Bar 5: G6
  { beat: 13.50, midi: 86, vel: 0.46, pan: +0.44, dur: 1.50 }, // Bar 5: D6
  { beat: 18.00, midi: 87, vel: 0.48, pan: -0.36, dur: 1.50 }, // Bar 7: Eb6
  { beat: 21.00, midi: 91, vel: 0.58, pan: +0.38, dur: 0.95 }, // Bar 8: G6 (cadential 6/4 apex!)
  { beat: 21.06, midi: 86, vel: 0.48, pan: -0.40, dur: 0.95 }, // Bar 8: D6
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({
      startSec: passStart + c.beat * BEAT_SEC,
      midi: c.midi, velocity: c.vel, pan: c.pan, durSec: c.dur, reverbSend: 0.44,
    });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(delaySamples, feedback, damp) {
    this.buf = new Float64Array(delaySamples);
    this.idx = 0; this.feedback = feedback;
    this.damp1 = damp; this.damp2 = 1.0 - damp; this.filterStore = 0;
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
  const stereoSpread = 23;
  const combFeedback = 0.812; // lush ~1.8s gothic ballroom shimmer across dramatic pauses
  const combDamp = 0.39;
  const combsL = combLensL.map((len) => new DampedComb(len, combFeedback, combDamp));
  const combsR = combLensL.map((len) => new DampedComb(len + stereoSpread, combFeedback, combDamp));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((len) => new AllpassDiffuser(len, 0.5));
  const apsR = apLensL.map((len) => new AllpassDiffuser(len + stereoSpread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR);
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0;
  const mixL = new Float64Array(TOTAL_FRAMES);
  const mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.038;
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
  const cosW = Math.cos(w0), sinW = Math.sin(w0);
  const k = 2 * Math.sqrt(A) * (sinW / 2) * Math.sqrt(2);
  const s = type === 'low' ? -1 : 1;
  const b0 = A * ((A + 1) + s * (A - 1) * cosW + k);
  const b1 = -2 * s * A * ((A - 1) + s * (A + 1) * cosW);
  const b2 = A * ((A + 1) + s * (A - 1) * cosW - k);
  const a0 = (A + 1) - s * (A - 1) * cosW + k;
  const a1 = 2 * s * ((A - 1) - s * (A + 1) * cosW);
  const a2 = (A + 1) - s * (A - 1) * cosW - k;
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
const drive = 1.44;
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

const TARGET_PEAK = Math.pow(10, -1.0 / 20); // 0.89125 (-1.00 dBFS)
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

  const ditherRng = createRng(0xC81A505);
  let offset = 44;
  for (let i = 0; i < numFrames; i++) {
    const dL = (ditherRng() - ditherRng()) / 32768, dR = (ditherRng() - ditherRng()) / 32768;
    const intL = Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767)));
    const intR = Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767)));
    buffer.writeInt16LE(intL, offset); buffer.writeInt16LE(intR, offset + 2);
    offset += 4;
  }
  fs.writeFileSync(filePath, buffer);
  return buffer.length;
}
const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 13. BUILT-IN SOLFÈGE, COUNTERPOINT, BREATH-DIP & AUDIO SELF-AUDIT
function runSolfegeAndAudioAudit() {
  const G_HARM_MINOR = new Set([7, 9, 10, 0, 2, 3, 6]); // G, A, Bb, C, D, Eb, F#
  const allMidis = [
    ...PIANO_BARS.flatMap((b) => [...b.bass, ...(b.chord || []), ...(b.chord1 || []), ...(b.chord2 || [])]),
    ...CLAVECIN_SCORE.map((n) => n[2]),
    ...VIOLIN_LEAD.map((n) => n.midi),
    ...VIOLIN_HARMONY.map((n) => n.midi),
    ...CHIME_NOTES.map((n) => n.midi),
  ];
  const outOfScale = allMidis.filter((m) => !G_HARM_MINOR.has(((m % 12) + 12) % 12));

  // Helper: active pitch at beat t
  const bassAt = (t) => PIANO_BARS[Math.floor(((t % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS / BAR_BEATS)].bass[0];
  const voiceAt = (notes, t) => {
    for (const n of notes) if (t >= n.beat - 1e-6 && t < n.beat + n.dur - 1e-6) return n.midi;
    return null;
  };

  // Sample all onset/transition boundaries + Bar 8->1 wrap for parallel P5 / P8
  const grid = Array.from(new Set([
    ...Array.from({ length: NUM_BARS }, (_, i) => i * BAR_BEATS),
    ...VIOLIN_LEAD.map((n) => n.beat),
    ...VIOLIN_HARMONY.map((n) => n.beat),
  ])).sort((a, b) => a - b);

  const parallels = [];
  const checkPair = (name, fnA, fnB) => {
    for (let i = 0; i < grid.length; i++) {
      const t1 = grid[i];
      const t2 = grid[(i + 1) % grid.length];
      const a1 = fnA(t1), b1 = fnB(t1), a2 = fnA(t2), b2 = fnB(t2);
      if (a1 === null || b1 === null || a2 === null || b2 === null) continue;
      if (a1 === a2 && b1 === b2) continue;
      const dA = a2 - a1, dB = b2 - b1;
      if (dA === 0 || dB === 0 || Math.sign(dA) !== Math.sign(dB)) continue; // oblique or contrary
      const int1 = Math.abs(b1 - a1) % 12;
      const int2 = Math.abs(b2 - a2) % 12;
      if ((int1 === 7 && int2 === 7) || (int1 === 0 && int2 === 0)) {
        parallels.push(`${name}@${t1}->${t2} (${int1 === 7 ? 'P5' : 'P8'})`);
      }
    }
  };
  checkPair('Bass-Lead', bassAt, (t) => voiceAt(VIOLIN_LEAD, t));
  checkPair('Bass-Harm', bassAt, (t) => voiceAt(VIOLIN_HARMONY, t));
  checkPair('Harm-Lead', (t) => voiceAt(VIOLIN_HARMONY, t), (t) => voiceAt(VIOLIN_LEAD, t));

  // Explicit check of Bar 8 beat 2 -> Bar 1 beat 1 wrap (across caesura)
  const b8Bass = PIANO_BARS[7].bass[0], b1Bass = PIANO_BARS[0].bass[0];
  const b8Lead = VIOLIN_LEAD[VIOLIN_LEAD.length - 1].midi, b1Lead = VIOLIN_LEAD[0].midi;
  const wrapInt1 = Math.abs(b8Lead - b8Bass) % 12, wrapInt2 = Math.abs(b1Lead - b1Bass) % 12;
  if ((wrapInt1 === 7 && wrapInt2 === 7) || (wrapInt1 === 0 && wrapInt2 === 0)) {
    parallels.push(`Wrap-Bass-Lead (${wrapInt1})`);
  }

  // Cadential 6/4 + Leading Tone (F#->G) + Dominant 7th (C->Bb) checks
  const b8 = PIANO_BARS[7];
  const cad64Ok =
    (b8.bass[0] % 12 === 2) &&
    b8.chord1.includes(55) && b8.chord1.includes(58) && b8.chord1.includes(62) &&
    b8.chord2.includes(54) && b8.chord2.includes(57) && b8.chord2.includes(60) &&
    voiceAt(VIOLIN_LEAD, 21.0) === 79 && voiceAt(VIOLIN_LEAD, 22.0) === 78 &&
    voiceAt(VIOLIN_HARMONY, 21.0) === 70 && voiceAt(VIOLIN_HARMONY, 22.0) === 69;

  const ltBar3 = voiceAt(VIOLIN_LEAD, 6.0) === 78 && voiceAt(VIOLIN_LEAD, 7.25) === 79 &&
    PIANO_BARS[2].bass[0] % 12 === 6 && PIANO_BARS[3].bass[0] % 12 === 7;
  const ltBar7 = voiceAt(VIOLIN_LEAD, 20.0) === 78 && voiceAt(VIOLIN_LEAD, 21.0) === 79;
  const ltWrap = CLAVECIN_SCORE[CLAVECIN_SCORE.length - 1][2] === 66 && CLAVECIN_SCORE[0][2] === 67 &&
    b8.chord2.includes(54) && PIANO_BARS[0].chord.includes(55);
  const leadingToneOk = ltBar3 && ltBar7 && ltWrap;

  const sevBar3 = voiceAt(VIOLIN_LEAD, 8.0) === 72 && voiceAt(VIOLIN_LEAD, 9.0) === 70;
  const sevBar8Piano = b8.chord2.includes(60) && PIANO_BARS[0].chord.includes(58);
  const sevBar8Clav = CLAVECIN_SCORE[CLAVECIN_SCORE.length - 4][2] === 72 &&
    CLAVECIN_SCORE[CLAVECIN_SCORE.length - 3][2] === 70;
  const dom7Ok = sevBar3 && sevBar8Piano && sevBar8Clav;

  // Clavecin activity percentage (union of sounding intervals across 24 beats)
  const intervals = CLAVECIN_SCORE.map(([b, d]) => [b, Math.min(LOOP_BEATS, b + d)]).sort((a, b) => a[0] - b[0]);
  let clavUnion = 0, curS = -1, curE = -1;
  for (const [s, e] of intervals) {
    if (s > curE) { if (curE > curS) clavUnion += curE - curS; curS = s; curE = e; }
    else curE = Math.max(curE, e);
  }
  if (curE > curS) clavUnion += curE - curS;
  const clavActivePct = (clavUnion / LOOP_BEATS) * 100;

  // Breath-dip RMS measurements (Pass 2 dry & final stereo buffers)
  const windowDb = (bufL, bufR, startBeat, endBeat, offset = 0, gain = 1) => {
    const f0 = Math.round(startBeat * BEAT_SEC * SR) + offset;
    const f1 = Math.round(endBeat * BEAT_SEC * SR) + offset;
    let sumSq = 0;
    for (let i = f0; i < f1; i++) sumSq += 0.5 * (bufL[i] * bufL[i] + bufR[i] * bufR[i]);
    return 20 * Math.log10(Math.max(1e-9, Math.sqrt(sumSq / Math.max(1, f1 - f0)) * gain));
  };
  const b4ActDry = windowDb(dryL, dryR, 9.00, 10.40, LOOP_FRAMES, normGain);
  const b4DipDry = windowDb(dryL, dryR, 10.56, 10.98, LOOP_FRAMES, normGain);
  const b4DipWet = windowDb(outL, outR, 10.56, 10.98);
  const b8ActDry = windowDb(dryL, dryR, 21.00, 22.40, LOOP_FRAMES, normGain);
  const b8DipDry = windowDb(dryL, dryR, 22.58, 23.16, LOOP_FRAMES, normGain);
  const b8DipWet = windowDb(outL, outR, 22.58, 23.16);
  const vLeadWindowDb = (sB, eB) => windowDb(stemBuf.violinLead, stemBuf.violinLead, sB, eB, 0, normGain);
  const b2MicroDrop = vLeadWindowDb(5.00, 5.75) - vLeadWindowDb(5.88, 5.99);
  const b6MicroDrop = vLeadWindowDb(17.00, 17.75) - vLeadWindowDb(17.88, 17.99);

  const b4BreathDrop = b4ActDry - b4DipDry;
  const b8BreathDrop = b8ActDry - b8DipDry;
  const breathsOk = b4BreathDrop > 12 && b8BreathDrop > 12 && b2MicroDrop > 10 && b6MicroDrop > 10;

  const rmsInRange = rmsStereoDb >= -15.0 && rmsStereoDb <= -13.0;
  const peakOk = Math.abs(peakDb - -1.0) < 0.02;
  const dcOk = maxDc < 0.001;
  const seamOk = maxSeamDelta < 0.015;
  const clavOk = clavActivePct >= 54 && clavActivePct <= 66;
  const allPass = outOfScale.length === 0 && parallels.length === 0 && cad64Ok && leadingToneOk &&
    dom7Ok && breathsOk && rmsInRange && peakOk && dcOk && !hasBadValues && seamOk && clavOk;

  const stemDb = (name) => {
    const buf = stemBuf[name];
    let sumSq = 0;
    for (let i = 0; i < LOOP_FRAMES; i++) sumSq += buf[i] * buf[i];
    const rms = Math.sqrt(sumSq / LOOP_FRAMES) * normGain;
    return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
  };
  const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
  const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

  console.log('=== 03-V5: Silences Dramatiques & Climax Gothique — Solfège & Audio Audit ===');
  console.log(`Output WAV       : ${OUTPUT_WAV}`);
  console.log(`File size        : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
  console.log(`Frames / Dur     : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s [PASS]`);
  console.log(`Scale (G HarmMin): ${outOfScale.length} out-of-scale notes [${outOfScale.length === 0 ? 'PASS' : 'FAIL'}]`);
  console.log(`Parallel 5th/8th : ${parallels.length} (${parallels.length ? parallels.join(', ') : 'NONE incl. Bar 8->1 wrap'}) [${parallels.length === 0 ? 'PASS' : 'FAIL'}]`);
  console.log(`Cadential 6/4    : Gm/D (G5/Bb4) -> D7(b9) (F#5/A4) -> Gm [${cad64Ok ? 'PASS' : 'FAIL'}]`);
  console.log(`Leading Tone F#  : Bar3 F#5->G5 & Bass F#->G, Bar7 F#5->G5, Bar8->1 F#->G [${leadingToneOk ? 'PASS' : 'FAIL'}]`);
  console.log(`Dominant 7th C   : Bar3 C5->Bb4, Bar8->1 Piano C4->Bb3 & Clavecin C5->Bb4 [${dom7Ok ? 'PASS' : 'FAIL'}]`);
  console.log(`Clavecin Active  : ${clavActivePct.toFixed(1)}% (${clavUnion.toFixed(2)}/24 beats) [${clavOk ? 'PASS' : 'CHECK'}]`);
  console.log(`Bar 4 Breath Dip : Dry ${b4ActDry.toFixed(1)} -> ${b4DipDry.toFixed(1)} dB (-${b4BreathDrop.toFixed(1)} dB), Hall=${b4DipWet.toFixed(1)} dB [${b4BreathDrop > 12 ? 'PASS' : 'FAIL'}]`);
  console.log(`Bar 8 Caesura Dip: Dry ${b8ActDry.toFixed(1)} -> ${b8DipDry.toFixed(1)} dB (-${b8BreathDrop.toFixed(1)} dB), Hall=${b8DipWet.toFixed(1)} dB [${b8BreathDrop > 12 ? 'PASS' : 'FAIL'}]`);
  console.log(`Violin MicroBreat: Bar2=-${b2MicroDrop.toFixed(1)} dB, Bar6=-${b6MicroDrop.toFixed(1)} dB [${b2MicroDrop > 10 && b6MicroDrop > 10 ? 'PASS' : 'FAIL'}]`);
  console.log(`Peak level       : ${peakAfter.toFixed(5)} (${peakDb.toFixed(2)} dBFS) [${peakOk ? 'PASS' : 'FAIL'}]`);
  console.log(`Stereo RMS       : ${rmsStereo.toFixed(5)} (${rmsStereoDb.toFixed(2)} dBFS) [L:${(20 * Math.log10(rmsL)).toFixed(2)}, R:${(20 * Math.log10(rmsR)).toFixed(2)}] [${rmsInRange ? 'PASS' : 'CHECK'}]`);
  console.log(`Dry / Wet RMS    : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
  console.log(`Stems (mono)     : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
  console.log(`DC offset        : L=${(sumDcL / LOOP_FRAMES).toExponential(3)}, R=${(sumDcR / LOOP_FRAMES).toExponential(3)} [< 0.001: ${dcOk ? 'PASS' : 'FAIL'}]`);
  console.log(`NaN / Inf        : ${hasBadValues ? 'FAIL' : '0 (CLEAN) [PASS]'}`);
  console.log(`Loop seam Δ      : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} [< 0.015: ${seamOk ? 'PASS' : 'FAIL'}]`);
  console.log(`OVERALL AUDIT    : ${allPass ? 'ALL CHECKS PASS' : 'NEEDS ADJUSTMENT'}`);
  if (!allPass) process.exitCode = 1;
}

runSolfegeAndAudioAudit();
