#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03A: "Valse de la Cour Pourpre"
 * Aristocratic Gothic 3/4 Waltz — Call & Response + Breathing Rests + Strict Solfège
 * Key: D Harmonic Minor (D, E, F, G, A, Bb, C#) | A4 = 440 Hz | 96 BPM | 3/4 | 8 bars = 15.000000 s
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: renders 2 passes continuously through synths, ballroom reverb, and master bus,
 * then extracts Pass 2 [661500 .. 1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_WAV = path.join(__dirname, '03a_waltz_dm_call_response.wav');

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
if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES & MIX BUSES
const midiToFreq = (m) => 440 * Math.pow(2, (m - 69) / 12);
const NOTE_NAMES = ['C', 'C#', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'Ab', 'A', 'Bb', 'B'];
const midiToName = (m) => `${NOTE_NAMES[((m % 12) + 12) % 12]}${Math.floor(m / 12) - 1}`;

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

// 3. INSTRUMENT 1: GOTHIC ROMANTIC PIANO (CRISP DETACHED ARTICULATION)
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.22, seed = 1, reverbSend = 0.22 }) {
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
  const brightExp = 1.60 - 0.50 * velocity;
  const pitchScale = Math.pow(220 / Math.max(45, f0), 0.36);

  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? 1.24 : n === 2 ? 1.08 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const tauFast = (0.42 * pitchScale) / Math.pow(n, 0.92);
    const tauSlow = (2.45 * pitchScale) / Math.pow(n, 1.22);
    const detuneHz = n * f0 * (0.00050 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (tauFast * SR)), decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.58, envSlow: 0.42,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.315 * Math.pow(velocity, 1.28)) / Math.max(1.0, normSum * 0.50);

  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (120 + Math.min(165, f0 * 0.42))) / SR;
  const lpAlpha = 0.14 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.004 + 0.004 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.035, sustainTail * 0.25) * SR));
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
      sample += (hammerLp * 0.19 + Math.sin(i * thumpW) * Math.exp(-u * 5.8) * 0.16) * feltEnv * (0.45 + 0.55 * velocity);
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

// 4. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (8' + 4' DOUBLE MANUAL)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.76, seed = 100, reverbSend = 0.25 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.095 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.16, Math.min(0.56, 0.34 + ((midi - 72) / 36) * 0.18));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pitchScale = Math.pow(440 / Math.max(110, f0), 0.35);
  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + 0.00018 * n * n);
    if (fn >= SR * 0.42) break;
    const amp = (0.38 + 0.62 * Math.abs(Math.sin(Math.PI * n * 0.138))) / Math.pow(n, 0.84);
    const tau = (0.94 * pitchScale) / Math.pow(n, 0.76);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const amp = 0.24 * (0.42 + 0.58 * Math.abs(Math.sin(Math.PI * n * 0.17))) / Math.pow(n, 0.90);
    const tau = 0.50 / Math.pow(n, 0.85);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.295 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);

  const quillFrames = Math.round(0.0055 * SR);
  const jackFrames = Math.round(0.0045 * SR);
  const attackFrames = Math.max(1, Math.round(0.0016 * SR));
  const relDecay = Math.exp(-1 / (0.020 * SR));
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

// 5. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN / STRINGS
function renderChiptuneViolinTrack({
  notes, pan = -0.24, level = 0.195, reverbSend = 0.34,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 84, vibCents = 12,
  cutoffBase = 2780, triBlend = 0.33, stemName = 'violinLead',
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
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0018 : 0.016);
      const atkSamples = (active.legato ? 0.032 : 0.068) * SR;
      const tailFadeSamples = (active.breath ? 0.052 : 0.024) * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.65 * SR) targetEnv *= 0.88 + 0.16 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0046 : 0.0040);
      noteAge++;
    } else {
      env *= 0.9960;
      if (env < 1e-6) { env = 0; svfLow *= 0.985; svfBand *= 0.985; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.12 * SR) / (0.16 * SR)));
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

// 6. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.50, pan = 0.0, durSec = 1.35, reverbSend = 0.40 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  const d1 = Math.exp(-1 / (0.42 * SR)), d2 = Math.exp(-1 / (0.22 * SR)), d3 = Math.exp(-1 / (0.12 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR));
  const gain = 0.195 * velocity;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const out = (triNes * 0.72 * e1 + Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3)
      * (i < atkFrames ? i / atkFrames : 1.0) * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 7. MUSICAL SCORE — "VALSE DE LA COUR POURPRE" (D HARMONIC MINOR, 8 BARS)
// Antecedent: Dm (i) | Gm/Bb (iv6) | Edim/G (ii°6) | A (V, Half Cadence + Collective Breath)
// Consequent: Bb (VI) | Gm7 (iv7) | C#dim7/E (vii°6/5) | A7 (V7 4-3 + Dramatic Caesura & C#5 Pickup)

const PIANO_BARS = [
  { name: 'Dm',       bass: [38, 50], chord: [53, 57, 62],     dyn: 0.90, mode: 'waltz' },       // Bar 1: i
  { name: 'Gm/Bb',    bass: [34, 46], chord: [55, 58, 62],     dyn: 0.92, mode: 'waltz' },       // Bar 2: iv6
  { name: 'Edim/G',   bass: [31, 43], chord: [55, 58, 64],     dyn: 0.95, mode: 'waltz' },       // Bar 3: ii°6
  { name: 'A',        bass: [33, 45], chord: [52, 57, 61],     dyn: 0.92, mode: 'halfCadence' }, // Bar 4: V (beat 3 rest)
  { name: 'Bb',       bass: [34, 46], chord: [50, 53, 62],     dyn: 1.00, mode: 'waltz' },       // Bar 5: VI (deceptive)
  { name: 'Gm7',      bass: [31, 43], chord: [53, 58, 62],     dyn: 0.98, mode: 'waltz' },       // Bar 6: iv7 (F3=7th)
  { name: 'C#dim7/E', bass: [40, 52], chord: [52, 55, 58, 61], dyn: 1.00, mode: 'waltz' },       // Bar 7: vii°6/5 (Bb3=7th)
  { name: 'A7(4-3)',  bass: [33, 45], chordSus: [55, 57, 62], chord: [55, 57, 61], dyn: 0.96, mode: 'caesura' },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar];
    const barStart = passStart + bar * BAR_SEC;
    const dyn = b.dyn;

    if (b.mode === 'caesura') {
      // Bar 8 Beat 1: Firm A7(4-3) downbeat -> Beat 1.5 resolution -> Beat 2 LUFTPAUSE silence!
      b.bass.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + idx * 0.007, durSec: BEAT_SEC * 0.84, midi,
        velocity: Math.min(0.90, (idx === 0 ? 0.78 : 0.66) * dyn), sustainTail: 0.16,
        seed: 1000 + bar * 31 + idx, reverbSend: 0.28,
      }));
      b.chordSus.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + 0.008 + idx * 0.010, durSec: BEAT_SEC * 0.44, midi,
        velocity: Math.min(0.84, (idx === 2 ? 0.66 : 0.56) * dyn), sustainTail: 0.11,
        seed: 2000 + bar * 47 + idx, reverbSend: 0.28,
      }));
      b.chord.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + BEAT_SEC * 0.50 + idx * 0.007, durSec: BEAT_SEC * 0.34, midi,
        velocity: Math.min(0.82, (idx === 2 ? 0.62 : 0.48) * dyn), sustainTail: 0.13,
        seed: 3000 + bar * 53 + idx, reverbSend: 0.28,
      }));
      continue;
    }

    const bassBeats = b.mode === 'halfCadence' ? 1.42 : 1.92;
    const bassTail = b.mode === 'halfCadence' ? 0.18 : 0.30;
    b.bass.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + idx * 0.008, durSec: BEAT_SEC * bassBeats, midi,
      velocity: Math.min(0.94, (idx === 0 ? 0.82 : 0.70) * dyn * (midi <= 33 ? 0.90 : 1.0)),
      sustainTail: bassTail, seed: 1000 + bar * 31 + idx, reverbSend: 0.20,
    }));

    // Beat 2: crisp detached chord
    b.chord.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC + 0.006 + idx * 0.011,
      durSec: BEAT_SEC * (b.mode === 'halfCadence' ? 0.50 : 0.56), midi,
      velocity: Math.min(0.90, 0.64 * dyn * (idx === b.chord.length - 1 ? 1.08 : 0.94)),
      sustainTail: b.mode === 'halfCadence' ? 0.16 : 0.21, seed: 2000 + bar * 47 + idx, reverbSend: 0.23,
    }));

    // Beat 3: crisp detached lift (OMITTED on Bar 4 for the Half-Cadence collective breath!)
    if (b.mode === 'waltz') {
      b.chord.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + BEAT_SEC * 2.0 + idx * 0.008, durSec: BEAT_SEC * 0.45, midi,
        velocity: Math.min(0.86, 0.52 * dyn * (idx === b.chord.length - 1 ? 1.05 : 0.92)),
        sustainTail: 0.18, seed: 3000 + bar * 53 + idx, reverbSend: 0.23,
      }));
    }
  }
}

// Baroque Clavecin Call & Response Counter-Voice: [beat, durBeats, midi, vel]
const CLAVECIN_SCORE = [
  // Bar 1 (Dm): Sparse downbeat punctuation (resolves C#5->D5 & G4->F4!) — Violin sings solo
  [0.00, 0.36, 62, 0.68], [0.025, 0.34, 65, 0.74], [0.05, 0.32, 69, 0.78], [0.075, 0.30, 74, 0.74],
  // Bar 2 (Gm/Bb): Silent while Violin sings; RESPONSE #1 fills Violin's Beat-3 rest!
  [5.00, 0.24, 70, 0.80], [5.25, 0.24, 74, 0.76], [5.50, 0.24, 79, 0.88], [5.75, 0.22, 74, 0.78],
  // Bar 3 (Edim/G): Downbeat punctuation + brief Beat-3 sigh into V
  [6.00, 0.32, 64, 0.68], [6.03, 0.30, 67, 0.72], [6.06, 0.28, 70, 0.76],
  [8.25, 0.22, 70, 0.76], [8.50, 0.22, 67, 0.72], [8.75, 0.20, 64, 0.70],
  // Bar 4 (A): RESPONSE #2 courtly flourish on Beat 2, then TOTAL SILENCE for Collective Breath!
  [10.00, 0.20, 69, 0.82], [10.20, 0.20, 76, 0.80], [10.40, 0.20, 81, 0.88], [10.60, 0.20, 76, 0.76],
  // Bar 5 (Bb): Luminous rolled downbeat only — Violin & Strings soar
  [12.00, 0.38, 62, 0.72], [12.03, 0.36, 65, 0.76], [12.06, 0.34, 70, 0.82],
  // Bar 6 (Gm7): Silent while Violin sings; RESPONSE #3 answers on Beat 3 (F5->E5 in Bar 7)
  [17.00, 0.24, 70, 0.82], [17.25, 0.24, 74, 0.78], [17.50, 0.24, 79, 0.88], [17.75, 0.22, 77, 0.82],
  // Bar 7 (C#dim7/E): Resolves F5->E5 + brief baroque climb into Bar 8 (Bb->A, C#->D)
  [18.00, 0.32, 76, 0.84], [18.03, 0.30, 70, 0.74], [18.06, 0.28, 67, 0.70],
  [20.25, 0.22, 67, 0.76], [20.50, 0.22, 70, 0.80], [20.75, 0.22, 73, 0.84],
  // Bar 8 (A7 4-3 + Caesura): Firm 4-3 suspension roll (D5->C#5), then SILENT for Luftpause & Pickup!
  [21.00, 0.36, 67, 0.70], [21.03, 0.34, 69, 0.74], [21.06, 0.36, 74, 0.78],
  [21.50, 0.30, 73, 0.78], [21.52, 0.28, 67, 0.66],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => renderClavecinNote({
    startSec: passStart + beat * BEAT_SEC, durSec: dur * BEAT_SEC, midi, velocity: vel,
    seed: 5000 + idx * 17, reverbSend: 0.25,
  }));
}

// 8-Bit Chiptune Expressive PWM Violin (Main Singing Theme with True Rests & Counterpoint)
const VIOLIN_LEAD = [
  // Bar 1 (Dm): Aristocratic opening call (D5 -> E5 -> F5)
  { beat: 0.00,  dur: 1.35, midi: 74, vel: 0.90, legato: false },              // D5 (resolved from C#5!)
  { beat: 1.50,  dur: 0.45, midi: 76, vel: 0.84, legato: true },               // E5 (passing)
  { beat: 2.00,  dur: 0.80, midi: 77, vel: 0.88, legato: true, breath: true }, // F5 (m3)
  // Bar 2 (Gm/Bb): Contrary F5->G5 vs D->Bb; sigh to D5, then REAL REST on Beat 3!
  { beat: 3.00,  dur: 0.85, midi: 79, vel: 0.92, legato: false },              // G5
  { beat: 4.00,  dur: 0.65, midi: 74, vel: 0.82, legato: true, breath: true }, // D5 -> REST 4.65..6.00
  // Bar 3 (Edim/G): Contrary D5->E5 vs Bb->G; yearning rise & step toward V
  { beat: 6.00,  dur: 0.95, midi: 76, vel: 0.88, legato: false },              // E5
  { beat: 7.00,  dur: 0.50, midi: 79, vel: 0.92, legato: true },               // G5
  { beat: 7.50,  dur: 0.65, midi: 77, vel: 0.84, legato: true, breath: true }, // F5 -> REST 8.15..9.00
  // Bar 4 (A, Half Cadence): Contrary F5->E5 vs G->A; LONG REST + Collective Breath + C#5 pickup!
  { beat: 9.00,  dur: 0.75, midi: 76, vel: 0.86, legato: false, breath: true }, // E5 -> REST 9.75..11.50
  { beat: 11.50, dur: 0.45, midi: 73, vel: 0.80, legato: false },               // C#5 (leading-tone pickup!)
  // Bar 5 (Bb, Deceptive Lift): C#5->D5 resolves UP; soaring Bb5 apex -> F5
  { beat: 12.00, dur: 0.90, midi: 74, vel: 0.94, legato: true },               // D5
  { beat: 13.00, dur: 0.90, midi: 82, vel: 1.00, legato: true },               // Bb5 (romantic apex)
  { beat: 14.00, dur: 0.65, midi: 77, vel: 0.86, legato: true, breath: true }, // F5 (prepares Gm7)
  // Bar 6 (Gm7): Contrary F5->G5 vs Bb->G; chordal 7th F5, then REAL REST on Beat 3!
  { beat: 15.00, dur: 0.85, midi: 79, vel: 0.92, legato: false },              // G5
  { beat: 16.00, dur: 0.65, midi: 77, vel: 0.86, legato: true, breath: true }, // F5 (7th->E5) + REST 16.65..18.00
  // Bar 7 (C#dim7/E): Resolves F5->E5 in contrary motion; stepwise descent into Bar 8 4-3
  { beat: 18.00, dur: 0.85, midi: 76, vel: 0.92, legato: false },              // E5
  { beat: 19.00, dur: 0.48, midi: 79, vel: 0.96, legato: true },               // G5
  { beat: 19.50, dur: 0.42, midi: 77, vel: 0.88, legato: true },               // F5 (passing)
  { beat: 20.00, dur: 0.65, midi: 76, vel: 0.90, legato: true, breath: true }, // E5
  // Bar 8 (A7 4-3 + Caesura): D5->C#5 (4-3!), BEAT 2 LUFTPAUSE, delicate C#5 pickup -> Bar 1 D5!
  { beat: 21.00, dur: 0.48, midi: 74, vel: 0.90, legato: false },              // D5 (4-3 suspension!)
  { beat: 21.50, dur: 0.36, midi: 73, vel: 0.84, legato: true, breath: true }, // C#5 -> LUFTPAUSE!
  { beat: 23.25, dur: 0.65, midi: 73, vel: 0.80, legato: false, breath: true }, // C#5 delicate pickup -> D5!
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.24, level: 0.195, reverbSend: 0.34,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12,
  cutoffBase: 2780, triBlend: 0.33, stemName: 'violinLead',
});

// Tender 8-Bit Strings Harmony Counter-Voice (Bars 5–8 Consequent Swell, Respects All Rests)
const VIOLIN_HARMONY = [
  { beat: 12.00, dur: 0.90, midi: 70, vel: 0.74, legato: false },              // Bb4
  { beat: 13.00, dur: 0.90, midi: 74, vel: 0.80, legato: true },               // D5
  { beat: 14.00, dur: 0.65, midi: 74, vel: 0.72, legato: true, breath: true }, // D5
  { beat: 15.00, dur: 0.85, midi: 74, vel: 0.76, legato: false },              // D5
  { beat: 16.00, dur: 0.65, midi: 70, vel: 0.72, legato: true, breath: true }, // Bb4 -> REST 16.65..18.00
  { beat: 18.00, dur: 0.85, midi: 67, vel: 0.76, legato: false },              // G4
  { beat: 19.00, dur: 1.65, midi: 70, vel: 0.84, legato: true, breath: true }, // Bb4 (7th of C#dim7 -> A4!)
  { beat: 21.00, dur: 0.84, midi: 69, vel: 0.78, legato: false, breath: true }, // A4 -> SILENT 21.84..24.00
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.095, reverbSend: 0.36,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10,
  cutoffBase: 2150, triBlend: 0.46, stemName: 'violinHarmony',
});

// Delicate 8-Bit Triangle Celesta Accents (Respects All Rests & Caesura)
const CHIME_NOTES = [
  { beat: 0.00,  midi: 86, vel: 0.54, pan: -0.38, durSec: 1.40 }, // Bar 1: D6
  { beat: 0.06,  midi: 81, vel: 0.44, pan: +0.38, durSec: 1.35 }, // Bar 1: A5
  { beat: 6.00,  midi: 88, vel: 0.42, pan: -0.40, durSec: 1.30 }, // Bar 3: E6
  { beat: 12.00, midi: 86, vel: 0.56, pan: +0.36, durSec: 1.40 }, // Bar 5: D6
  { beat: 12.06, midi: 89, vel: 0.46, pan: -0.40, durSec: 1.35 }, // Bar 5: F6
  { beat: 18.00, midi: 88, vel: 0.44, pan: -0.36, durSec: 1.25 }, // Bar 7: E6
  { beat: 21.00, midi: 81, vel: 0.44, pan: +0.38, durSec: 0.85 }, // Bar 8: A5 (fades cleanly into Luftpause)
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({
      startSec: passStart + c.beat * BEAT_SEC, midi: c.midi,
      velocity: c.vel, pan: c.pan, durSec: c.durSec, reverbSend: 0.40,
    });
  }
}

// 8. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, fb, damp) {
    this.buf = new Float64Array(len); this.idx = 0;
    this.fb = fb; this.d1 = damp; this.d2 = 1.0 - damp; this.store = 0;
  }
  process(x) {
    const out = this.buf[this.idx];
    this.store = out * this.d2 + this.store * this.d1;
    this.buf[this.idx] = x + this.store * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(len, fb = 0.5) { this.buf = new Float64Array(len); this.idx = 0; this.fb = fb; }
  process(x) {
    const b = this.buf[this.idx];
    const out = -x + b;
    this.buf[this.idx] = x + b * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelay = Math.round(0.018 * SR);
  const preL = new Float64Array(preDelay), preR = new Float64Array(preDelay);
  let preIdx = 0;

  const combLens = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const spread = 23, fb = 0.812, damp = 0.39;
  const combsL = combLens.map((l) => new DampedComb(l, fb, damp));
  const combsR = combLens.map((l) => new DampedComb(l + spread, fb, damp));
  const apLens = [556, 441, 341, 225];
  const apsL = apLens.map((l) => new AllpassDiffuser(l, 0.5));
  const apsR = apLens.map((l) => new AllpassDiffuser(l + spread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR);
  const mixL = new Float64Array(TOTAL_FRAMES), mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.039;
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

// 9. MASTER BUS: SUBTLE WARMTH EQ, STEREO POLISH, DC BLOCK, GENTLE TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40);
  const w0 = (TWO_PI * freq) / SR, c = Math.cos(w0), s = Math.sin(w0);
  const k = 2 * Math.sqrt(A) * (s / 2) * Math.sqrt(2);
  const isLow = type === 'low';
  const b0 = A * ((A + 1) + (isLow ? -1 : 1) * (A - 1) * c + k);
  const b1 = (isLow ? 2 : -2) * A * ((A - 1) + (isLow ? -1 : 1) * (A + 1) * c);
  const b2 = A * ((A + 1) + (isLow ? -1 : 1) * (A - 1) * c - k);
  const a0 = (A + 1) + (isLow ? 1 : -1) * (A - 1) * c + k;
  const a1 = (isLow ? -2 : 2) * ((A - 1) + (isLow ? 1 : -1) * (A + 1) * c);
  const a2 = (A + 1) + (isLow ? 1 : -1) * (A - 1) * c - k;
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
const dcR = 0.9993, drive = 1.48, invTanhDrive = 1.0 / Math.tanh(drive);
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

// 10. EXTRACT PASS 2 [661500 .. 1323000), NORMALIZE TO -1.0 dBFS & WRITE WAV
const outL = mixedL.subarray(LOOP_FRAMES, TOTAL_FRAMES);
const outR = mixedR.subarray(LOOP_FRAMES, TOTAL_FRAMES);
let peakBefore = 0, hasBadValues = false;
for (let i = 0; i < LOOP_FRAMES; i++) {
  const al = Math.abs(outL[i]), ar = Math.abs(outR[i]);
  if (!Number.isFinite(al) || !Number.isFinite(ar)) { hasBadValues = true; break; }
  if (al > peakBefore) peakBefore = al;
  if (ar > peakBefore) peakBefore = ar;
}
if (hasBadValues || peakBefore === 0) throw new Error(`Invalid buffer: bad=${hasBadValues}, peak=${peakBefore}`);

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
const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
const rmsStereo = Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR));
const rmsDb = 20 * Math.log10(rmsStereo), peakDb = 20 * Math.log10(peakAfter);
const dcMax = Math.max(Math.abs(sumDcL / LOOP_FRAMES), Math.abs(sumDcR / LOOP_FRAMES));

function writeWav16Stereo(filePath, left, right, sampleRate) {
  const dataSize = left.length * 4;
  const buffer = Buffer.alloc(44 + dataSize);
  buffer.write('RIFF', 0, 'ascii'); buffer.writeUInt32LE(36 + dataSize, 4);
  buffer.write('WAVE', 8, 'ascii'); buffer.write('fmt ', 12, 'ascii');
  buffer.writeUInt32LE(16, 16); buffer.writeUInt16LE(1, 20); buffer.writeUInt16LE(2, 22);
  buffer.writeUInt32LE(sampleRate, 24); buffer.writeUInt32LE(sampleRate * 4, 28);
  buffer.writeUInt16LE(4, 32); buffer.writeUInt16LE(16, 34);
  buffer.write('data', 36, 'ascii'); buffer.writeUInt32LE(dataSize, 40);

  const ditherRng = createRng(0xC81A53A);
  for (let i = 0, off = 44; i < left.length; i++, off += 4) {
    const dL = (ditherRng() - ditherRng()) / 32768;
    const dR = (ditherRng() - ditherRng()) / 32768;
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), off);
    buffer.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), off + 2);
  }
  fs.writeFileSync(filePath, buffer);
  return buffer.length;
}

const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 11. BUILT-IN SOLFÈGE, VOICE-LEADING & AUDIO SELF-AUDIT
function runSolfègeAndAudioAudit() {
  const D_HARM_MINOR_PCS = new Set([2, 4, 5, 7, 9, 10, 1]); // D, E, F, G, A, Bb, C#
  const allMidis = [
    ...PIANO_BARS.flatMap((b) => [...b.bass, ...b.chord, ...(b.chordSus || [])]),
    ...CLAVECIN_SCORE.map((n) => n[2]), ...VIOLIN_LEAD.map((n) => n.midi),
    ...VIOLIN_HARMONY.map((n) => n.midi), ...CHIME_NOTES.map((n) => n.midi),
  ];
  const outOfScale = allMidis.filter((m) => !D_HARM_MINOR_PCS.has(((m % 12) + 12) % 12));

  // A. Parallel 5th / 8th audit between Piano Bass and Violin Lead (including loop wrap)
  let parallel5 = 0, parallel8 = 0;
  const parallelDetails = [];
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const curr = VIOLIN_LEAD[i], next = VIOLIN_LEAD[(i + 1) % VIOLIN_LEAD.length];
    const bCurr = PIANO_BARS[Math.floor(curr.beat / BAR_BEATS)].bass[0];
    const bNext = PIANO_BARS[Math.floor(next.beat / BAR_BEATS)].bass[0];
    if (bNext - bCurr !== 0 && next.midi - curr.midi !== 0) {
      const iv1 = ((curr.midi - bCurr) % 12 + 12) % 12;
      const iv2 = ((next.midi - bNext) % 12 + 12) % 12;
      if (iv1 === 7 && iv2 === 7) { parallel5++; parallelDetails.push(`P5 @ ${curr.beat}->${next.beat}: ${midiToName(bCurr)}/${midiToName(curr.midi)} -> ${midiToName(bNext)}/${midiToName(next.midi)}`); }
      if (iv1 === 0 && iv2 === 0) { parallel8++; parallelDetails.push(`P8 @ ${curr.beat}->${next.beat}: ${midiToName(bCurr)}/${midiToName(curr.midi)} -> ${midiToName(bNext)}/${midiToName(next.midi)}`); }
    }
  }

  // B. Leading-tone (C# -> D), 4-3 suspension & Chordal 7th downward-step resolutions
  let ltTotal = 0, ltResolved = 0;
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const curr = VIOLIN_LEAD[i];
    if (((curr.midi % 12) + 12) % 12 === 1) {
      ltTotal++;
      let j = (i + 1) % VIOLIN_LEAD.length;
      while (j !== i && VIOLIN_LEAD[j].midi === curr.midi) j = (j + 1) % VIOLIN_LEAD.length;
      if (VIOLIN_LEAD[j].midi - curr.midi === 1) ltResolved++;
    }
  }
  const pianoLtOk = PIANO_BARS[3].chord.includes(61) && PIANO_BARS[4].chord.includes(62)
    && PIANO_BARS[7].chord.includes(61) && PIANO_BARS[0].chord.includes(62);
  const susp43 = PIANO_BARS[7].chordSus.includes(62) && PIANO_BARS[7].chord.includes(61)
    && VIOLIN_LEAD.some((n, idx) => n.beat >= 21 && n.midi === 74 && VIOLIN_LEAD[idx + 1]?.midi === 73);
  const seventhsOk = VIOLIN_LEAD.some((n, idx) => n.beat >= 15 && n.beat < 18 && n.midi === 77 && VIOLIN_LEAD[idx + 1]?.midi === 76)
    && PIANO_BARS[5].chord.includes(53) && PIANO_BARS[6].chord.includes(52)
    && VIOLIN_HARMONY.some((n, idx) => n.beat >= 18 && n.beat < 21 && n.midi === 70 && VIOLIN_HARMONY[idx + 1]?.midi === 69)
    && PIANO_BARS[6].chord.includes(58) && PIANO_BARS[7].chord.includes(57)
    && PIANO_BARS[7].chord.includes(55) && PIANO_BARS[0].chord.includes(53);
  const allResolutionsOk = ltTotal > 0 && ltTotal === ltResolved && pianoLtOk && susp43 && seventhsOk;

  // C. Duty / Active-Time % per instrument (Score union & Pass-2 audio RMS gate)
  const scoreDutyPct = (intervals) => {
    const sorted = intervals.map(([a, b]) => [Math.max(0, a), Math.min(LOOP_BEATS, b)])
      .filter(([a, b]) => b > a).sort((x, y) => x[0] - y[0]);
    let merged = 0, curA = -1, curB = -1;
    for (const [a, b] of sorted) {
      if (a > curB) { if (curB > curA) merged += curB - curA; curA = a; curB = b; }
      else if (b > curB) curB = b;
    }
    if (curB > curA) merged += curB - curA;
    return (merged / LOOP_BEATS) * 100;
  };
  const audioDutyPct = (buf, relDb = -36) => {
    const win = Math.round(0.020 * SR);
    let maxRms = 0, active = 0;
    const winRms = [];
    for (let s = 0; s + win <= buf.length; s += win) {
      let sq = 0;
      for (let k = 0; k < win; k++) sq += buf[s + k] * buf[s + k];
      const r = Math.sqrt(sq / win);
      winRms.push(r);
      if (r > maxRms) maxRms = r;
    }
    const thresh = maxRms * Math.pow(10, relDb / 20);
    for (const r of winRms) if (r >= thresh) active++;
    return (active / Math.max(1, winRms.length)) * 100;
  };

  const violinScoreDuty = scoreDutyPct(VIOLIN_LEAD.map((n) => [n.beat, n.beat + n.dur]));
  const clavecinScoreDuty = scoreDutyPct(CLAVECIN_SCORE.map((n) => [n[0], n[0] + n[1]]));
  const harmonyScoreDuty = scoreDutyPct(VIOLIN_HARMONY.map((n) => [n.beat, n.beat + n.dur]));
  const violinAudioDuty = audioDutyPct(stemBuf.violinLead);
  const clavecinAudioDuty = audioDutyPct(stemBuf.clavecin);
  const pianoAudioDuty = audioDutyPct(stemBuf.piano);
  const harmonyAudioDuty = audioDutyPct(stemBuf.violinHarmony);
  const chimeAudioDuty = audioDutyPct(stemBuf.chime);

  const windowRmsDb = (bL, bR, sBeat, eBeat, gain) => {
    const a = Math.round(sBeat * BEAT_SEC * SR), b = Math.round(eBeat * BEAT_SEC * SR);
    let sq = 0;
    for (let i = a; i < b; i++) sq += 0.5 * (bL[i] * bL[i] + bR[i] * bR[i]);
    const r = Math.sqrt(sq / Math.max(1, b - a)) * gain;
    return r > 0 ? 20 * Math.log10(r) : -120;
  };
  const breathBar4MixDb = windowRmsDb(outL, outR, 10.90, 11.45, 1.0);
  const luftpauseBar8MixDb = windowRmsDb(outL, outR, 22.15, 23.15, 1.0);
  const luftpauseDryDb = windowRmsDb(dryL.subarray(LOOP_FRAMES), dryR.subarray(LOOP_FRAMES), 22.15, 23.15, normGain);

  const stemDb = (name) => {
    const buf = stemBuf[name];
    let sq = 0;
    for (let i = 0; i < LOOP_FRAMES; i++) sq += buf[i] * buf[i];
    const r = Math.sqrt(sq / LOOP_FRAMES) * normGain;
    return r > 0 ? `${(20 * Math.log10(r)).toFixed(1)} dB` : '-inf';
  };
  const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
  const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

  const checks = [
    ['D Harmonic Minor purity', outOfScale.length === 0, `${outOfScale.length} out-of-scale notes`],
    ['Parallel 5ths / 8ths (Bass vs Lead)', parallel5 === 0 && parallel8 === 0, `P5=${parallel5}, P8=${parallel8}`],
    ['Leading tone (C#->D) & 7th/4-3 resolutions', allResolutionsOk, `Lead C#->D ${ltResolved}/${ltTotal}, 4-3=${susp43}, 7ths=${seventhsOk}`],
    ['Violin Lead duty <= 72%', violinScoreDuty <= 72 && violinAudioDuty <= 72, `score=${violinScoreDuty.toFixed(1)}%, audio=${violinAudioDuty.toFixed(1)}%`],
    ['Clavecin duty <= 55%', clavecinScoreDuty <= 55 && clavecinAudioDuty <= 55, `score=${clavecinScoreDuty.toFixed(1)}%, audio=${clavecinAudioDuty.toFixed(1)}%`],
    ['Exact 661,500 frames (15.000000s)', LOOP_FRAMES === 661500, `${LOOP_FRAMES} frames`],
    ['Peak at -1.0 dBFS', Math.abs(peakDb + 1.0) < 0.05, `${peakDb.toFixed(2)} dBFS`],
    ['Stereo RMS in [-16, -12] dBFS', rmsDb >= -16.0 && rmsDb <= -12.0, `${rmsDb.toFixed(2)} dBFS`],
    ['DC offset < 0.001', dcMax < 0.001, `max=${dcMax.toExponential(3)}`],
    ['0 NaN / Inf', !hasBadValues, hasBadValues ? 'FAIL' : '0 (CLEAN)'],
    ['Loop seam delta < 0.015', maxSeamDelta < 0.015, `max=${maxSeamDelta.toFixed(6)}`],
  ];

  console.log('=== Valse de la Cour Pourpre (3A — D Harmonic Minor) — Self-Audit ===');
  console.log(`Output WAV     : ${OUTPUT_WAV}`);
  console.log(`File size      : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
  console.log(`Format         : ${SR} Hz, 16-bit PCM Stereo | ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s`);
  console.log(`Peak / RMS     : Peak=${peakDb.toFixed(2)} dBFS | Stereo RMS=${rmsDb.toFixed(2)} dBFS [L:${(20 * Math.log10(rmsL)).toFixed(2)}, R:${(20 * Math.log10(rmsR)).toFixed(2)}]`);
  console.log(`Dry / Wet RMS  : Dry=${dryDb.toFixed(1)} dB | Ballroom Hall Reverb=${wetDb.toFixed(1)} dB`);
  console.log(`Stems (mono)   : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
  console.log(`Duty (audio)   : Piano=${pianoAudioDuty.toFixed(1)}%, Clavecin=${clavecinAudioDuty.toFixed(1)}% (score ${clavecinScoreDuty.toFixed(1)}%), Violin=${violinAudioDuty.toFixed(1)}% (score ${violinScoreDuty.toFixed(1)}%), Harm=${harmonyAudioDuty.toFixed(1)}% (score ${harmonyScoreDuty.toFixed(1)}%), Chime=${chimeAudioDuty.toFixed(1)}%`);
  console.log(`Breathing      : Bar4 Breath=${breathBar4MixDb.toFixed(1)} dBFS | Bar8 Luftpause=${luftpauseBar8MixDb.toFixed(1)} dBFS (Dry=${luftpauseDryDb.toFixed(1)} dBFS — pure hall tail!)`);
  console.log(`Loop seam Δ    : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)}`);
  console.log('--- Verification Checklist ---');
  let allPass = true;
  for (const [label, ok, detail] of checks) {
    console.log(`  [${ok ? 'PASS' : 'FAIL'}] ${label}: ${detail}`);
    if (!ok) allPass = false;
  }
  for (const d of parallelDetails) console.log(`  ! ${d}`);
  if (!allPass) process.exitCode = 1;
}

runSolfègeAndAudioAudit();
