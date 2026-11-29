#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03E: "Menuet & Contrepoint de Nosferatu"
 * 3-Voice Baroque Fugato Waltz: Gothic Piano Bass + Baroque Clavecin + 8-Bit PWM Violin + Triangle Celesta
 * Key: E Harmonic Minor (E, F#, G, A, B, C, D#) | 96 BPM | 3/4 | 8 bars = 15.000000 s
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: 2 continuous passes (30.000s = 1,323,000 frames) extracting Pass 2 [661500..1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03e_waltz_em_baroque_fugato.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100;
const BPM = 96;
const BEAT_SEC = 60 / BPM;             // 0.625 s
const BAR_BEATS = 3;                   // 3/4 noble minuet / waltz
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
const midiToFreq = (midi) => 440 * Math.pow(2, (midi - 69) / 12);
const NOTE_NAMES = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'];
const midiName = (m) => `${NOTE_NAMES[((m % 12) + 12) % 12]}${Math.floor(m / 12) - 1}`;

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

// 3. MIX BUSES (DRY + BAROQUE BALLROOM REVERB SEND)
const dryL = new Float64Array(TOTAL_FRAMES);
const dryR = new Float64Array(TOTAL_FRAMES);
const revInL = new Float64Array(TOTAL_FRAMES);
const revInR = new Float64Array(TOTAL_FRAMES);
const stemBuf = {
  piano: new Float64Array(LOOP_FRAMES),
  clavecin: new Float64Array(LOOP_FRAMES),
  violin: new Float64Array(LOOP_FRAMES),
  chime: new Float64Array(LOOP_FRAMES),
};

function addStereoSample(idx, l, r, revSend, stemName) {
  dryL[idx] += l;
  dryR[idx] += r;
  revInL[idx] += l * revSend;
  revInR[idx] += r * revSend;
  if (idx >= LOOP_FRAMES && stemName) stemBuf[stemName][idx - LOOP_FRAMES] += 0.5 * (l + r);
}

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO BASS (VOICE 3)
// Stiff-string inharmonicity, dual-string unison chorus, felt hammer, crisp baroque non-legato damper
function renderPianoNote({ startSec, durSec, midi, velocity = 0.78, sustainTail = 0.18, seed = 1, reverbSend = 0.22 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const releaseFrames = Math.round(sustainTail * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = midi < 48
    ? Math.max(-0.14, -0.04 - ((48 - midi) / 24) * 0.08)
    : Math.max(-0.16, Math.min(0.14, ((midi - 52) / 24) * 0.18));
  const [gL, gR] = panGains(pan);

  const B = Math.min(0.00072, 0.00009 * Math.pow(f0 / 110, 0.65));
  const maxHarmonics = midi < 45 ? 16 : midi < 56 ? 13 : 10;
  const partials = [];
  const brightExp = 1.54 - 0.50 * velocity;
  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? 1.32 : n === 2 ? 1.18 : n === 3 ? 1.06 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(220 / Math.max(40, f0), 0.34);
    const tauFast = (0.44 * pitchScale) / Math.pow(n, 0.90);
    const tauSlow = (2.40 * pitchScale) / Math.pow(n, 1.20);
    const detuneHz = n * f0 * (0.00050 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (tauFast * SR)), decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.56, envSlow: 0.44,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.40 * Math.pow(velocity, 1.25)) / Math.max(1.0, normSum * 0.48);

  const hammerFrames = Math.round(0.020 * SR);
  const thumpW = (TWO_PI * (112 + Math.min(160, f0 * 0.44))) / SR;
  let hammerLp = 0, releaseEnv = 1.0;
  const lpAlpha = 0.15 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.0035 + 0.0035 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.022, sustainTail * 0.18) * SR));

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
      const feltEnv = Math.sin(Math.PI * u) * Math.exp(-u * 4.6);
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

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN / HARPSICHORD (VOICE 2)
// Double-manual 8' + 4' stops, bridge-near pluck comb notches, crow-quill transient, right-of-center
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.80, seed = 100, reverbSend = 0.25 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const releaseFrames = Math.round(0.085 * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.16, Math.min(0.46, 0.28 + ((midi - 68) / 30) * 0.14));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pluckPos = 0.138, B = 0.00018;
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * pluckPos));
    const amp = (0.40 + 0.60 * comb) / Math.pow(n, 0.82);
    const tau = (1.02 * Math.pow(440 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.74);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0006; // 4' silver octave coupler
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * 0.17));
    const amp = 0.27 * (0.42 + 0.58 * comb) / Math.pow(n, 0.88);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.54 / Math.pow(n, 0.84)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.43 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);

  const quillFrames = Math.round(0.0052 * SR);
  const jackFrames = Math.round(0.0040 * SR);
  const attackFrames = Math.max(1, Math.round(0.0015 * SR));
  const relDecay = Math.exp(-1 / (0.019 * SR));
  const hpCoeff = Math.exp((-TWO_PI * 200) / SR);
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
      sample += (qBp1 - qBp2) * 0.74 * Math.sin(Math.PI * u) * Math.exp(-u * 3.2);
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
    lpStore += 0.66 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN (VOICE 1 — SOPRANO)
function renderChiptuneViolinTrack({
  notes, pan = -0.26, level = 0.245, reverbSend = 0.34,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 84, vibCents = 11, cutoffBase = 2850, triBlend = 0.34,
}) {
  const [gL, gR] = panGains(pan);
  const timeline = [];
  for (let pass = 0; pass < PASSES; pass++) {
    const beatOffset = pass * LOOP_BEATS;
    for (const n of notes) {
      timeline.push({
        startFrame: Math.round((n.beat + beatOffset) * BEAT_SEC * SR),
        endFrame: Math.round((n.beat + n.dur + beatOffset) * BEAT_SEC * SR),
        freq: midiToFreq(n.midi), vel: n.vel, legato: n.legato, breath: n.breath,
      });
    }
  }

  let phase = 0, currentFreq = timeline[0]?.freq ?? 440, noteIdx = 0, active = null;
  let noteAge = 0, env = 0, svfLow = 0, svfBand = 0;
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
      active = nextNote;
      noteAge = 0;
    }
    const inNote = active !== null && i < active.endFrame;
    const noteLen = active ? Math.max(1, active.endFrame - active.startFrame) : 1;

    if (inNote) {
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0022 : 0.018);
      const atkSamples = active.legato ? 0.024 * SR : 0.048 * SR;
      const tailFadeSamples = active.breath ? 0.042 * SR : 0.020 * SR;
      const remain = active.endFrame - i;
      let targetEnv = active.vel;
      if (noteLen > 0.65 * SR) targetEnv *= 0.88 + 0.16 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0055 : 0.0046);
      noteAge++;
    } else {
      env *= 0.9962;
      if (env < 1e-6) { env = 0; svfLow *= 0.985; svfBand *= 0.985; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.12 * SR) / (0.16 * SR)));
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
    addStereoSample(i, out * gL, out * gR, reverbSend, 'violin');
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA (STRUCTURAL CADENTIAL SPARKLES)
function renderTriangleChime({ startSec, midi, velocity = 0.50, pan = 0.0, durSec = 1.15, reverbSend = 0.42 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;
  const d1 = Math.exp(-1 / (0.36 * SR)), d2 = Math.exp(-1 / (0.18 * SR)), d3 = Math.exp(-1 / (0.10 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR)), fadeFrames = Math.round(0.06 * SR);
  const gain = 0.24 * velocity;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const bell = Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3;
    let atk = i < atkFrames ? i / atkFrames : 1.0;
    if (totalLen - i < fadeFrames) atk *= (totalLen - i) / fadeFrames;
    const out = (triNes * 0.72 * e1 + bell) * atk * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — "MENUET & CONTREPOINT DE NOSFERATU" (E HARMONIC MINOR, 8 BARS)
// Progression:
//   Bar 1: Em (i) | Bar 2: B7/D# (V65) | Bar 3: Em (i) | Bar 4: Am/C (iv6) -> B (V)
//   Bar 5: C (VI) | Bar 6: Am (iv)     | Bar 7: F#m7b5 (iiø7) / Am6 -> B7sus4
//   Bar 8: B7 (V7) [4-3 resolution + grand silence soupir on beat 2.5 + solo D#->E pickup]

// 8A. Voice 3 — Gothic Piano Bass: [beat, dur, midi, vel, tail, subOctave?]
const PIANO_BASS = [
  // Bar 1 (Em): Silent beats 1-2 (Clavecin solo exposition!), gentle entry on beat 3
  [2.00, 0.70, 40, 0.74, 0.18],             // E2
  // Bar 2 (B7/D#): Contrary-motion walking bass; D#2 resolves UP to E2
  [3.00, 0.70, 39, 0.80, 0.18], [4.00, 0.68, 42, 0.76, 0.16], [5.00, 0.68, 39, 0.80, 0.16],
  // Bar 3 (Em): Deep E2 (+E1 bell resonance) on Violin entry, walking triad
  [6.00, 0.74, 40, 0.88, 0.20, 28], [7.00, 0.68, 43, 0.78, 0.16], [8.00, 0.68, 40, 0.76, 0.16],
  // Bar 4 (Am/C -> B): Dotted-quarter C2 + breath + dominant B1
  [9.00, 1.16, 36, 0.86, 0.18], [11.00, 0.70, 35, 0.88, 0.16],
  // Bar 5 (C): Deceptive cadence VI
  [12.00, 0.70, 36, 0.88, 0.18], [13.00, 0.66, 43, 0.78, 0.16], [14.00, 0.66, 36, 0.76, 0.16],
  // Bar 6 (Am): Piano LH Stretto Entry (C3 - B2 - A2) + stepwise approach C2 -> G2 -> F#2
  [15.00, 0.38, 48, 0.88, 0.12], [15.50, 0.38, 47, 0.84, 0.12], [16.00, 0.68, 45, 0.88, 0.16],
  [17.00, 0.38, 36, 0.84, 0.12], [17.50, 0.38, 43, 0.82, 0.12],
  // Bar 7 (F#m7b5 -> Am6 -> B7sus4): Noble cadential ascent into B1 pedal
  [18.00, 0.74, 42, 0.90, 0.18], [19.00, 0.74, 45, 0.90, 0.18], [20.00, 0.78, 35, 0.94, 0.18],
  // Bar 8 (B7): Dominant resolution pedal, stopping cleanly for Grand Silence [22.50..23.50)
  [21.00, 1.12, 35, 0.94, 0.12],
].map(([beat, dur, midi, vel, tail, subOctave]) => ({ beat, dur, midi, vel, tail, subOctave }));

// 8B. Voice 2 — Baroque Clavecin: [beat, dur, midi, vel]
const CLAVECIN_VOICE = [
  // Bar 1 (Em): Exposition — Subject Solo! (E4 - G4 - B4 - C5, dotted-quarter + eighth)
  [0.00, 1.05, 64, 0.92], [1.50, 0.36, 67, 0.84], [2.00, 0.36, 71, 0.88], [2.50, 0.38, 72, 0.90],
  // Bar 2 (B7/D#): Subject tail (B4 - A4 - G4 - F#4) + crisp rest (5.40..7.00)
  [3.00, 0.72, 71, 0.90], [4.00, 0.38, 69, 0.86], [4.50, 0.38, 67, 0.82], [5.00, 0.40, 66, 0.84],
  // Bar 3 (Em): Quarter rest (6.00..7.00) for Violin answer, then airy countersubject
  [7.00, 0.38, 64, 0.78], [7.50, 0.38, 71, 0.80], [8.50, 0.38, 67, 0.78],
  // Bar 4 (Am/C -> B): Sparse baroque punctuations with explicit rests
  [9.00, 0.40, 64, 0.80], [9.50, 0.38, 69, 0.82], [10.50, 0.38, 69, 0.78], [11.00, 0.60, 66, 0.86],
  // Bar 5 (C): Stretto Answer #2 (G4 - F#4 - E4) echoing Violin one beat later
  [13.50, 0.22, 67, 0.88], [13.75, 0.22, 66, 0.84], [14.00, 0.58, 64, 0.90],
  // Bar 6 (Am): Airy framing pillars around Piano LH & Violin stretto
  [15.00, 0.42, 69, 0.82], [17.00, 0.42, 64, 0.80],
  // Bar 7 (F#m7b5 -> Am6 -> B7sus4): Prepare E4 (@19) -> SUSPEND E4 (@20 over B1!)
  [18.00, 0.78, 69, 0.86], [19.00, 0.84, 64, 0.90], [20.00, 0.86, 64, 0.96],
  // Bar 8 (B7): 4-3 RESOLUTION E4->D#4 (@21), Grand Silence [22.50..23.50), Solo Pickup D#4->E4!
  [21.00, 1.15, 63, 0.94], [23.50, 0.40, 63, 0.90],
].map(([beat, dur, midi, vel]) => ({ beat, dur, midi, vel }));

// 8C. Voice 1 — 8-Bit PWM Violin (Soprano): [beat, dur, midi, vel, legato, breath?]
const VIOLIN_VOICE = [
  // Bars 1-2: COMPLETELY SILENT (6.00 beats)
  // Bar 3 (Em): Tonal Answer in upper register (B4 - E5 - G5 - B5)
  [6.00, 1.32, 71, 0.88, false], [7.50, 0.46, 76, 0.86, true],
  [8.00, 0.46, 79, 0.90, true],  [8.50, 0.46, 83, 0.84, true],
  // Bar 4 (Am/C -> B): Descent to leading tone D#5 -> resolves UP to E5
  [9.00, 0.88, 81, 0.92, true], [10.00, 0.84, 76, 0.86, true], [11.00, 0.64, 75, 0.92, true, true],
  // Bar 5 (C): Resolves D#5->E5, then Stretto Entry #1 (G5 - F#5 - E5) + Rest (13.60..16.00)
  [12.00, 0.44, 76, 0.94, false], [12.50, 0.24, 79, 0.92, true],
  [12.75, 0.24, 78, 0.86, true],  [13.00, 0.60, 76, 0.88, true, true],
  // Bar 6 (Am): Stretto Entry #4 (C5 - B4 - A4) -> B4 into Bar 7
  [16.00, 0.42, 72, 0.88, false], [16.50, 0.42, 71, 0.84, true],
  [17.00, 0.44, 69, 0.86, true],  [17.50, 0.44, 71, 0.88, true],
  // Bar 7 (F#m7b5 -> Am6 -> B7sus4): Rich 3-voice convergence
  [18.00, 0.88, 76, 0.94, true], [19.00, 0.88, 72, 0.92, true], [20.00, 0.90, 69, 0.94, true],
  // Bar 8 (B7): Dominant 7th A4 -> resolves DOWN to G4 -> F#4, then Grand Silence (22.36..24.00)
  [21.00, 0.46, 69, 0.96, true], [21.50, 0.42, 67, 0.90, true], [22.00, 0.36, 66, 0.86, true, true],
].map(([beat, dur, midi, vel, legato, breath]) => ({ beat, dur, midi, vel, legato, breath: Boolean(breath) }));

// 8D. Sparse 8-Bit Triangle Celesta Structural Chimes (silent during Bar 8 soupir!)
const CHIME_NOTES = [
  { beat: 0.00, midi: 76, vel: 0.44, pan: +0.42, durSec: 1.10 }, // Bar 1: E5
  { beat: 6.00, midi: 88, vel: 0.50, pan: -0.42, durSec: 1.15 }, // Bar 3: E6 (Violin entry)
  { beat: 12.00, midi: 79, vel: 0.48, pan: +0.40, durSec: 1.10 }, // Bar 5: G5 (Deceptive VI)
  { beat: 18.00, midi: 84, vel: 0.48, pan: -0.38, durSec: 1.05 }, // Bar 7: C6 (iiø7)
  { beat: 21.00, midi: 87, vel: 0.52, pan: +0.38, durSec: 0.72 }, // Bar 8: D#6 (4-3 res, ends <22.50)
];

// 9. BUILT-IN SOLFEGE & BAROQUE COUNTERPOINT AUDIT (PRE-RENDER)
function runSolfegeAudit() {
  const voiceAt = (list, t) => list.find((n) => t >= n.beat - 1e-6 && t < n.beat + n.dur - 1e-6) || null;
  const grid = Array.from({ length: LOOP_BEATS * 4 }, (_, s) => s * 0.25);

  const countParallels = (voiceA, voiceB, label) => {
    let p5 = 0, p8 = 0, prev = null;
    const issues = [];
    for (let idx = 0; idx <= grid.length; idx++) {
      const t = idx < grid.length ? grid[idx] : 0.0;
      const a = voiceAt(voiceA, t), b = voiceAt(voiceB, t);
      if (a && b) {
        const cur = { t, ma: a.midi, mb: b.midi, ic: Math.abs(b.midi - a.midi) % 12 };
        if (prev && cur.ma !== prev.ma && cur.mb !== prev.mb) {
          const dirA = Math.sign(cur.ma - prev.ma), dirB = Math.sign(cur.mb - prev.mb);
          if (dirA === dirB && dirA !== 0) {
            if (prev.ic === 7 && cur.ic === 7) {
              p5++; issues.push(`P5 ${label} @${prev.t}->${cur.t}: ${midiName(prev.ma)}-${midiName(prev.mb)} -> ${midiName(cur.ma)}-${midiName(cur.mb)}`);
            }
            if (prev.ic === 0 && cur.ic === 0) {
              p8++; issues.push(`P8 ${label} @${prev.t}->${cur.t}: ${midiName(prev.ma)}-${midiName(prev.mb)} -> ${midiName(cur.ma)}-${midiName(cur.mb)}`);
            }
          }
        }
        prev = cur;
      } else {
        prev = null;
      }
    }
    return { p5, p8, issues };
  };

  const bv = countParallels(PIANO_BASS, VIOLIN_VOICE, 'Bass-Violin');
  const bc = countParallels(PIANO_BASS, CLAVECIN_VOICE, 'Bass-Clavecin');
  const cv = countParallels(CLAVECIN_VOICE, VIOLIN_VOICE, 'Clavecin-Violin');

  const ltChecks = [
    [PIANO_BASS.find((n) => n.beat === 5.00), PIANO_BASS.find((n) => n.beat === 6.00)],
    [VIOLIN_VOICE.find((n) => n.beat === 11.00), VIOLIN_VOICE.find((n) => n.beat === 12.00)],
    [CLAVECIN_VOICE.find((n) => n.beat === 23.50), CLAVECIN_VOICE.find((n) => n.beat === 0.00)],
  ];
  const ltPassed = ltChecks.every(([f, t]) => f && t && f.midi % 12 === 3 && t.midi - f.midi === 1);

  const dom7Checks = [
    [CLAVECIN_VOICE.find((n) => n.beat === 4.00), CLAVECIN_VOICE.find((n) => n.beat === 4.50)],
    [VIOLIN_VOICE.find((n) => n.beat === 21.00), VIOLIN_VOICE.find((n) => n.beat === 21.50)],
  ];
  const dom7Passed = dom7Checks.every(([f, t]) => f && t && f.midi % 12 === 9 && f.midi - t.midi === 2);

  const c19 = CLAVECIN_VOICE.find((n) => n.beat === 19.00), b19 = PIANO_BASS.find((n) => n.beat === 19.00);
  const c20 = CLAVECIN_VOICE.find((n) => n.beat === 20.00), b20 = PIANO_BASS.find((n) => n.beat === 20.00);
  const c21 = CLAVECIN_VOICE.find((n) => n.beat === 21.00), b21 = PIANO_BASS.find((n) => n.beat === 21.00);
  const susp43Passed = Boolean(
    c19 && b19 && c20 && b20 && c21 && b21 &&
    c19.midi === 64 && (c19.midi - b19.midi) % 12 === 7 && // P5 preparation
    c20.midi === 64 && (c20.midi - b20.midi) % 12 === 5 && // P4 suspension
    c21.midi === 63 && (c21.midi - b21.midi) % 12 === 4    // M3 resolution
  );

  let soupirClashes = 0;
  for (let t = 22.50; t < 23.49; t += 0.05) {
    if (voiceAt(PIANO_BASS, t) || voiceAt(CLAVECIN_VOICE, t) || voiceAt(VIOLIN_VOICE, t)) soupirClashes++;
  }
  const pct = (list) => (list.reduce((s, n) => s + n.dur, 0) / LOOP_BEATS) * 100;

  return {
    bv, bc, cv, ltPassed, dom7Passed, susp43Passed, soupirClean: soupirClashes === 0,
    scoreActive: { violin: pct(VIOLIN_VOICE), clavecin: pct(CLAVECIN_VOICE), piano: pct(PIANO_BASS) },
  };
}

const audit = runSolfegeAudit();

// 10. RENDER ALL VOICES ACROSS 2 CONTINUOUS PASSES
for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  PIANO_BASS.forEach((n, idx) => {
    renderPianoNote({
      startSec: passStart + n.beat * BEAT_SEC, durSec: n.dur * BEAT_SEC, midi: n.midi,
      velocity: n.vel, sustainTail: n.tail ?? 0.16, seed: 1000 + idx * 37, reverbSend: 0.22,
    });
    if (n.subOctave) {
      renderPianoNote({
        startSec: passStart + n.beat * BEAT_SEC + 0.005, durSec: n.dur * BEAT_SEC * 0.90,
        midi: n.subOctave, velocity: n.vel * 0.62, sustainTail: 0.22, seed: 1500 + idx * 41, reverbSend: 0.18,
      });
    }
  });
  CLAVECIN_VOICE.forEach((n, idx) => {
    renderClavecinNote({
      startSec: passStart + n.beat * BEAT_SEC, durSec: n.dur * BEAT_SEC, midi: n.midi,
      velocity: n.vel, seed: 5000 + idx * 19, reverbSend: 0.25,
    });
  });
  CHIME_NOTES.forEach((c) => {
    renderTriangleChime({
      startSec: passStart + c.beat * BEAT_SEC, midi: c.midi, velocity: c.vel,
      pan: c.pan, durSec: c.durSec, reverbSend: 0.42,
    });
  });
}

renderChiptuneViolinTrack({
  notes: VIOLIN_VOICE, pan: -0.26, level: 0.245, reverbSend: 0.34,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 11, cutoffBase: 2850, triBlend: 0.34,
});

// 11. BAROQUE BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(delaySamples, feedback, damp) {
    this.buf = new Float64Array(delaySamples); this.idx = 0;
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
  constructor(delaySamples, feedback = 0.5) {
    this.buf = new Float64Array(delaySamples); this.idx = 0; this.feedback = feedback;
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
  const preBufL = new Float64Array(preDelaySamples), preBufR = new Float64Array(preDelaySamples);
  let preIdx = 0;
  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], stereoSpread = 23;
  const combsL = combLensL.map((l) => new DampedComb(l, 0.785, 0.42));
  const combsR = combLensL.map((l) => new DampedComb(l + stereoSpread, 0.785, 0.42));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((l) => new AllpassDiffuser(l, 0.5));
  const apsR = apLensL.map((l) => new AllpassDiffuser(l + stereoSpread, 0.5));
  const hpCoeff = Math.exp((-TWO_PI * 160) / SR);
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0;
  const mixL = new Float64Array(TOTAL_FRAMES), mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.044;
  let dryEnergyPass2 = 0, wetEnergyPass2 = 0;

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
    mixL[i] = outDryL[i] + fL;
    mixR[i] = outDryR[i] + fR;
    if (i >= LOOP_FRAMES) {
      dryEnergyPass2 += 0.5 * (outDryL[i] * outDryL[i] + outDryR[i] * outDryR[i]);
      wetEnergyPass2 += 0.5 * (fL * fL + fR * fR);
    }
  }
  return { mixL, mixR, dryEnergyPass2, wetEnergyPass2 };
}

// 12. MASTER BUS: WARMTH SHELF, CRYSTAL AIR SHELF, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40), w0 = (TWO_PI * freq) / SR;
  const cosW = Math.cos(w0), twoSqrtAAlpha = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  let b0, b1, b2, a0, a1, a2;
  if (type === 'low') {
    b0 = A * ((A + 1) - (A - 1) * cosW + twoSqrtAAlpha); b1 = 2 * A * ((A - 1) - (A + 1) * cosW);
    b2 = A * ((A + 1) - (A - 1) * cosW - twoSqrtAAlpha); a0 = (A + 1) + (A - 1) * cosW + twoSqrtAAlpha;
    a1 = -2 * ((A - 1) + (A + 1) * cosW); a2 = (A + 1) + (A - 1) * cosW - twoSqrtAAlpha;
  } else {
    b0 = A * ((A + 1) + (A - 1) * cosW + twoSqrtAAlpha); b1 = -2 * A * ((A - 1) + (A + 1) * cosW);
    b2 = A * ((A + 1) + (A - 1) * cosW - twoSqrtAAlpha); a0 = (A + 1) - (A - 1) * cosW + twoSqrtAAlpha;
    a1 = 2 * ((A - 1) - (A + 1) * cosW); a2 = (A + 1) - (A - 1) * cosW - twoSqrtAAlpha;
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
const airL = createShelf('high', 6800, 0.8), airR = createShelf('high', 6800, 0.8);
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

// 13. EXTRACT PASS 2 [661500 .. 1323000) & NORMALIZE TO -1.0 dBFS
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
  if (Math.abs(l) > peakAfter) peakAfter = Math.abs(l);
  if (Math.abs(r) > peakAfter) peakAfter = Math.abs(r);
  sumSqL += l * l; sumSqR += r * r; sumDcL += l; sumDcR += r;
}

const maxSeamDelta = Math.max(Math.abs(outL[0] - outL[LOOP_FRAMES - 1]), Math.abs(outR[0] - outR[LOOP_FRAMES - 1]));
const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
const rmsStereo = Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR));
const rmsDb = 20 * Math.log10(rmsStereo), peakDb = 20 * Math.log10(peakAfter);
const dcMax = Math.max(Math.abs(sumDcL / LOOP_FRAMES), Math.abs(sumDcR / LOOP_FRAMES));

// 14. WRITE 16-BIT STEREO PCM WAV (WITH TPDF DITHER)
function writeWav16Stereo(filePath, left, right, sampleRate) {
  const numFrames = left.length, dataSize = numFrames * 4;
  const buffer = Buffer.alloc(44 + dataSize);
  buffer.write('RIFF', 0, 'ascii'); buffer.writeUInt32LE(36 + dataSize, 4);
  buffer.write('WAVE', 8, 'ascii'); buffer.write('fmt ', 12, 'ascii');
  buffer.writeUInt32LE(16, 16); buffer.writeUInt16LE(1, 20); buffer.writeUInt16LE(2, 22);
  buffer.writeUInt32LE(sampleRate, 24); buffer.writeUInt32LE(sampleRate * 4, 28);
  buffer.writeUInt16LE(4, 32); buffer.writeUInt16LE(16, 34);
  buffer.write('data', 36, 'ascii'); buffer.writeUInt32LE(dataSize, 40);

  const ditherRng = createRng(0xE3B409E);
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

// 15. COMPREHENSIVE SOLFEGE & AUDIO SELF-AUDIT REPORT
function stemMetrics(name) {
  const buf = stemBuf[name];
  let sumSq = 0, peak = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const v = buf[i] * normGain; sumSq += v * v;
    if (Math.abs(v) > peak) peak = Math.abs(v);
  }
  const win = Math.round(0.025 * SR), thresh = Math.max(peak * 0.06, 0.004);
  let activeWins = 0, totalWins = 0;
  for (let i = 0; i + win <= LOOP_FRAMES; i += win) {
    let wSq = 0;
    for (let j = 0; j < win; j++) { const v = buf[i + j] * normGain; wSq += v * v; }
    if (Math.sqrt(wSq / win) >= thresh) activeWins++;
    totalWins++;
  }
  const rms = Math.sqrt(sumSq / LOOP_FRAMES);
  return { db: rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf', audioActivePct: (activeWins / totalWins) * 100 };
}

const soupirStart = Math.round(22.55 * BEAT_SEC * SR), soupirEnd = Math.round(23.45 * BEAT_SEC * SR);
let soupirDrySq = 0;
for (let i = soupirStart; i < soupirEnd; i++) {
  const idx = LOOP_FRAMES + i;
  soupirDrySq += 0.5 * (dryL[idx] * dryL[idx] + dryR[idx] * dryR[idx]);
}
const soupirDryRms = Math.sqrt(soupirDrySq / (soupirEnd - soupirStart)) * normGain;
const soupirDryDb = soupirDryRms > 1e-9 ? (20 * Math.log10(soupirDryRms)).toFixed(1) : '-inf';

const mPiano = stemMetrics('piano'), mClav = stemMetrics('clavecin');
const mVln = stemMetrics('violin'), mChime = stemMetrics('chime');
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

const allParallelZero = (audit.bv.p5 + audit.bv.p8 + audit.bc.p5 + audit.bc.p8 + audit.cv.p5 + audit.cv.p8) === 0;
const activeOk = (
  audit.scoreActive.violin <= 65 && mVln.audioActivePct <= 65 &&
  audit.scoreActive.clavecin <= 62 && mClav.audioActivePct <= 62 &&
  audit.scoreActive.piano <= 75 && mPiano.audioActivePct <= 75
);
const audioOk = (
  LOOP_FRAMES === 661500 && Math.abs(peakDb - (-1.0)) < 0.05 &&
  rmsDb >= -16.0 && rmsDb <= -12.0 && dcMax < 0.001 && !hasBadValues && maxSeamDelta < 0.015
);
const allPassed = allParallelZero && audit.ltPassed && audit.dom7Passed && audit.susp43Passed && audit.soupirClean && activeOk && audioOk;

console.log('=== 03E: Menuet & Contrepoint de Nosferatu (E Minor Fugato) — Audit ===');
console.log(`Output WAV         : ${OUTPUT_WAV}`);
console.log(`File size          : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Format             : ${SR} Hz, 16-bit PCM Stereo | ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s`);
console.log(`Peak / Stereo RMS  : Peak=${peakDb.toFixed(2)} dBFS (target -1.00) | RMS=${rmsDb.toFixed(2)} dBFS (target -16..-12) [L:${(20 * Math.log10(rmsL)).toFixed(2)}, R:${(20 * Math.log10(rmsR)).toFixed(2)}]`);
console.log(`Dry / Wet RMS      : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB | Bar 8 Soupir Dry=${soupirDryDb} dB`);
console.log(`DC / NaN / Seam    : DC=${dcMax.toExponential(3)} (<0.001) | NaN=${hasBadValues ? 'FAIL' : '0'} | SeamΔ=${maxSeamDelta.toFixed(6)} (<0.015)`);
console.log('--- Solfège & 3-Voice Baroque Counterpoint ---');
console.log(`Parallel 5ths/8ths : Bass-Violin=(${audit.bv.p5} P5, ${audit.bv.p8} P8) | Bass-Clav=(${audit.bc.p5} P5, ${audit.bc.p8} P8) | Clav-Violin=(${audit.cv.p5} P5, ${audit.cv.p8} P8) -> ${allParallelZero ? 'PASS (0)' : 'FAIL'}`);
console.log(`Resolutions        : Leading Tone (D#->E)=${audit.ltPassed ? 'PASS' : 'FAIL'} | Dom 7th (A->G)=${audit.dom7Passed ? 'PASS' : 'FAIL'} | 4-3 Suspension (E4->D#4)=${audit.susp43Passed ? 'PASS' : 'FAIL'} | Soupir=${audit.soupirClean ? 'PASS' : 'FAIL'}`);
console.log('--- Active-Time % (Staggered Entries & Breathing) ---');
console.log(`Violin  (<= 65%)   : Score=${audit.scoreActive.violin.toFixed(1)}%, Audio=${mVln.audioActivePct.toFixed(1)}%, StemRMS=${mVln.db}`);
console.log(`Clavecin(<= 62%)   : Score=${audit.scoreActive.clavecin.toFixed(1)}%, Audio=${mClav.audioActivePct.toFixed(1)}%, StemRMS=${mClav.db}`);
console.log(`Piano   (<= 75%)   : Score=${audit.scoreActive.piano.toFixed(1)}%, Audio=${mPiano.audioActivePct.toFixed(1)}%, StemRMS=${mPiano.db}`);
console.log(`Celesta (accents)  : Audio=${mChime.audioActivePct.toFixed(1)}%, StemRMS=${mChime.db}`);
console.log(`OVERALL SELF-AUDIT : ${allPassed ? 'ALL CHECKS PASSED' : 'NEEDS ADJUSTMENT'}`);
if (!allPassed) {
  for (const issue of [...audit.bv.issues, ...audit.bc.issues, ...audit.cv.issues]) console.error('  ISSUE:', issue);
  process.exitCode = 1;
}
