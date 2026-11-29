#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03-V1: "Référence 03 — Solfège Pur & Phrasé Respirant"
 * Faithful Classical Solfège & Breath-Phrased Upgrade of Track 03 ("Midnight Crimson Waltz").
 * Key: G Harmonic Minor (G, A, Bb, C, D, Eb, F#) | A4 = 440 Hz | 96 BPM | 3/4 | 8 bars = 15.000000 s
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, 661,500 frames (pure Node.js, zero deps, Pass 2 seamless loop).
 */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_WAV = path.join(__dirname, '03_v1_faithful_solfege.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100, BPM = 96, BEAT_SEC = 60 / BPM, BAR_BEATS = 3;
const BAR_SEC = BEAT_SEC * BAR_BEATS, NUM_BARS = 8, LOOP_BEATS = NUM_BARS * BAR_BEATS;
const LOOP_SEC = NUM_BARS * BAR_SEC, LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 exact
const PASSES = 2, TOTAL_FRAMES = LOOP_FRAMES * PASSES, TWO_PI = Math.PI * 2;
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
const dryL = new Float64Array(TOTAL_FRAMES), dryR = new Float64Array(TOTAL_FRAMES);
const revInL = new Float64Array(TOTAL_FRAMES), revInR = new Float64Array(TOTAL_FRAMES);
const stemNames = ['piano', 'clavecin', 'violinLead', 'violinHarmony', 'chime'];
const stemBuf = Object.fromEntries(stemNames.map((k) => [k, new Float64Array(LOOP_FRAMES)]));

function addStereoSample(idx, l, r, revSend, stemName) {
  dryL[idx] += l; dryR[idx] += r;
  revInL[idx] += l * revSend; revInR[idx] += r * revSend;
  if (idx >= LOOP_FRAMES && stemName) stemBuf[stemName][idx - LOOP_FRAMES] += 0.5 * (l + r);
}

// 4. INSTRUMENT 1: GOTHIC ROMANTIC PIANO
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.55, seed = 1, reverbSend = 0.24 }) {
  const f0 = midiToFreq(midi), startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR)), releaseFrames = Math.round(sustainTail * SR);
  const totalLen = holdFrames + releaseFrames;
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = midi < 48
    ? Math.max(-0.14, -0.04 - ((48 - midi) / 24) * 0.09)
    : Math.max(-0.24, Math.min(0.34, ((midi - 54) / 24) * 0.30));
  const [gL, gR] = panGains(pan);

  const B = Math.min(0.00072, 0.00009 * Math.pow(f0 / 110, 0.65));
  const maxHarmonics = midi < 48 ? 14 : midi < 66 ? 11 : 8;
  const partials = [], brightExp = 1.62 - 0.52 * velocity;

  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const amp = ((n === 1 ? 1.24 : n === 2 ? 1.08 : 1.0) * strikeColor) / Math.pow(n, brightExp);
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
  const gain = (0.34 * Math.pow(velocity, 1.32)) / Math.max(1.0, normSum * 0.50);
  const hammerFrames = Math.round(0.022 * SR), thumpW = (TWO_PI * (120 + Math.min(165, f0 * 0.42))) / SR;
  const lpAlpha = 0.14 + 0.18 * velocity, attackFrames = Math.max(1, Math.round((0.004 + 0.004 * (1 - velocity)) * SR));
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
      const u = i / hammerFrames, feltEnv = Math.sin(Math.PI * u) * Math.exp(-u * 4.5);
      hammerLp += lpAlpha * ((rng() * 2 - 1) - hammerLp);
      sample += (hammerLp * 0.19 + Math.sin(i * thumpW) * Math.exp(-u * 5.8) * 0.16) * feltEnv * (0.45 + 0.55 * velocity);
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

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (HARPSICHORD)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.72, seed = 100, reverbSend = 0.22 }) {
  const f0 = midiToFreq(midi), startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR)), totalLen = holdFrames + Math.round(0.11 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const [gL, gR] = panGains(Math.max(0.12, Math.min(0.54, 0.32 + ((midi - 72) / 36) * 0.18)));
  const partials = [], pluckPos = 0.138, B = 0.00018;

  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const amp = (0.38 + 0.62 * Math.abs(Math.sin(Math.PI * n * pluckPos))) / Math.pow(n, 0.84);
    const tau = (0.98 * Math.pow(440 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.76);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const amp = 0.24 * (0.42 + 0.58 * Math.abs(Math.sin(Math.PI * n * 0.17))) / Math.pow(n, 0.90);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.52 / Math.pow(n, 0.85)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.212 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);
  const quillFrames = Math.round(0.0055 * SR), jackFrames = Math.round(0.0045 * SR);
  const attackFrames = Math.max(1, Math.round(0.0016 * SR)), relDecay = Math.exp(-1 / (0.024 * SR));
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
      qBp1 += 0.42 * ((rng() * 2 - 1) - qBp1); qBp2 += 0.12 * (qBp1 - qBp2);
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
    lpStore += 0.64 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE VIOLIN / PWM STRINGS
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.112, reverbSend = 0.30,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 84, vibCents = 12,
  cutoffBase = 2650, triBlend = 0.34, stemName = 'violinLead',
}) {
  const [gL, gR] = panGains(pan), timeline = [];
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
      const nextNote = timeline[noteIdx], wasSilent = !active || env < 0.008;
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
      const atkSamples = (active.legato ? 0.036 : 0.078) * SR;
      const tailFadeSamples = (active.breath ? 0.062 : 0.025) * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.68 * SR) targetEnv *= 0.86 + 0.18 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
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
    const duty = 0.34 + 0.13 * Math.sin(pwmOmega * i + 0.4), dt = instFreq / SR;

    let pulse = (phase < duty ? 1.0 : -1.0) + polyBlep(phase, dt);
    let shifted = phase - duty; if (shifted < 0) shifted += 1.0;
    pulse -= polyBlep(shifted, dt) + (2 * duty - 1);

    const tri8 = Math.round((4 * Math.abs(phase - 0.5) - 1) * 15) / 15;
    const rawOsc = pulse * (1 - triBlend) + tri8 * triBlend;
    phase += dt; if (phase >= 1.0) phase -= 1.0;

    const f = 2 * Math.sin((Math.PI * Math.min(SR * 0.34, cutoffBase + env * 1150)) / SR);
    svfBand += f * (rawOsc - svfLow - 0.85 * svfBand);
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.55, pan = 0.0, durSec = 1.65, reverbSend = 0.42 }) {
  const f0 = midiToFreq(midi), startFrame = Math.round(startSec * SR), totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;
  const [gL, gR] = panGains(pan), dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  const d1 = Math.exp(-1 / (0.50 * SR)), d2 = Math.exp(-1 / (0.25 * SR)), d3 = Math.exp(-1 / (0.14 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR)), gain = 0.152 * velocity;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const out = (triNes * 0.72 * e1 + Math.sin(ph2) * 0.24 * e2 + Math.sin(ph3) * 0.14 * e3) * (i < atkFrames ? i / atkFrames : 1.0) * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — V1 "SOLFÈGE PUR & PHRASÉ RESPIRANT" (G HARMONIC MINOR, 8 BARS)
// Exact Track 03 progression: Gm | Cm/G | D7/F# | Gm | EbMaj7 | Cm7 | Adim7 | D7(b9)

// 8A. Gothic Romantic Piano 3/4 Waltz Accompaniment (tightened beat-3 = 0.68 beat; strict inner voice-leading)
const PIANO_BARS = [
  { name: 'Gm',     bass: [31, 43], chord: [50, 55, 58],     dyn: 0.84 },
  { name: 'Cm/G',   bass: [31, 43], chord: [48, 51, 55],     dyn: 0.88 },
  { name: 'D7/F#',  bass: [30, 42], bass3: [38], chord: [50, 57, 60], chord3: [50, 54, 57, 60], dyn: 0.94 },
  { name: 'Gm',     bass: [31, 43], chord: [50, 55, 58],     dyn: 0.86 },
  { name: 'EbMaj7', bass: [39, 51], chord: [55, 58, 62],     dyn: 1.02 },
  { name: 'Cm7',    bass: [36, 48], chord: [51, 55, 58],     dyn: 0.98 },
  { name: 'Adim7',  bass: [33, 45], chord: [48, 51, 54, 57], dyn: 1.06 },
  { name: 'D7(b9)', bass: [38, 50], chord: [54, 57, 60, 63], chord3: [54, 57, 60, 63], dyn: 1.08 },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar], barStart = passStart + bar * BAR_SEC, dyn = b.dyn;
    const hasBass3 = Array.isArray(b.bass3) && b.bass3.length > 0;

    // Beat 1: "OOM" pedaled bass octave
    b.bass.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + idx * 0.008, durSec: BEAT_SEC * (hasBass3 ? 1.82 : 2.38), midi,
      velocity: Math.min(0.95, (idx === 0 ? 0.80 : 0.68) * dyn * (midi <= 31 ? 0.88 : 1.0)),
      sustainTail: hasBass3 ? 0.24 : 0.48, seed: 1000 + bar * 31 + idx, reverbSend: 0.20,
    }));
    // Beat 2: "pah" expressive mid-register chord
    b.chord.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC + 0.006 + idx * 0.013, durSec: BEAT_SEC * 0.90, midi,
      velocity: Math.min(0.92, 0.64 * dyn * (idx === b.chord.length - 1 ? 1.08 : 0.94)),
      sustainTail: 0.42, seed: 2000 + bar * 47 + idx, reverbSend: 0.25,
    }));
    // Beat 3: optional contrapuntal root pickup (Bar 3: F# -> D2 -> Bar 4 G1 contrary cadence)
    if (hasBass3) {
      b.bass3.forEach((midi, idx) => renderPianoNote({
        startSec: barStart + BEAT_SEC * 2.0 + idx * 0.006, durSec: BEAT_SEC * 0.68, midi,
        velocity: Math.min(0.90, 0.72 * dyn), sustainTail: 0.28, seed: 2500 + bar * 37 + idx, reverbSend: 0.20,
      }));
    }
    // Beat 3: "pah" tightened to 0.68 beat so every bar breathes cleanly into the next downbeat
    const chord3 = b.chord3 || b.chord;
    chord3.forEach((midi, idx) => renderPianoNote({
      startSec: barStart + BEAT_SEC * 2.0 + idx * 0.009, durSec: BEAT_SEC * 0.68, midi,
      velocity: Math.min(0.88, 0.50 * dyn * (idx === chord3.length - 1 ? 1.05 : 0.92)),
      sustainTail: 0.30, seed: 3000 + bar * 53 + idx, reverbSend: 0.25,
    }));
  }
}

// 8B. Ornate Baroque Clavecin Counter-Phrases: [beat, dur, midi, vel]
// Clean downbeat air on Violin attack bars (2-7); blooms expressively into Violin phrase breaths (Bars 2, 4, 6, 8).
const CLAVECIN_SCORE = [
  // Bar 1 (Gm): Iconic downbeat mordent (resolving Bar 8 F#4 -> G4!) + sparkling 16th arpeggio
  [0.00, 0.12, 67, 0.80], [0.125, 0.12, 66, 0.66], [0.25, 0.42, 67, 0.84],
  [1.00, 0.21, 70, 0.72], [1.25, 0.21, 74, 0.66], [1.50, 0.21, 79, 0.78], [1.75, 0.22, 82, 0.76],
  [2.00, 0.21, 79, 0.74], [2.25, 0.21, 74, 0.64], [2.50, 0.21, 70, 0.64],
  // Bar 2 (Cm/G): Downbeat air (3.00-4.00) -> blooms into Violin breath (5.50-6.00)
  [4.00, 0.21, 72, 0.72], [4.25, 0.21, 75, 0.68], [4.50, 0.21, 79, 0.78], [4.75, 0.22, 84, 0.78],
  [5.00, 0.21, 79, 0.76], [5.25, 0.21, 75, 0.72], [5.50, 0.23, 72, 0.84], [5.75, 0.22, 67, 0.80],
  // Bar 3 (D7/F# -> D7): Downbeat air (6.00-7.00) -> dominant baroque sparkle
  [7.00, 0.21, 74, 0.76], [7.25, 0.21, 78, 0.74], [7.50, 0.21, 81, 0.84], [7.75, 0.22, 84, 0.80],
  [8.00, 0.21, 81, 0.78], [8.25, 0.21, 78, 0.72], [8.50, 0.21, 74, 0.70],
  // Bar 4 (Gm): Downbeat air (9.00-10.25) -> iconic ascending baroque scale blooming through Violin breath!
  [10.25, 0.22, 67, 0.78], [10.50, 0.22, 69, 0.82], [10.75, 0.22, 70, 0.84],
  [11.00, 0.21, 72, 0.76], [11.25, 0.21, 74, 0.74], [11.50, 0.21, 75, 0.80], [11.75, 0.21, 74, 0.76],
  // Bar 5 (EbMaj7): Downbeat air (12.00-13.00) -> luminous upper arpeggio
  [13.00, 0.21, 70, 0.76], [13.25, 0.21, 74, 0.72], [13.50, 0.21, 79, 0.84], [13.75, 0.22, 82, 0.80],
  [14.00, 0.21, 79, 0.78], [14.25, 0.21, 74, 0.70], [14.50, 0.21, 70, 0.68],
  // Bar 6 (Cm7): Downbeat air (15.00-16.00) -> ornate wave blooming into Violin breath (17.50-18.00)
  [16.00, 0.21, 75, 0.76], [16.25, 0.21, 79, 0.74], [16.50, 0.21, 82, 0.84], [16.75, 0.22, 84, 0.82],
  [17.00, 0.21, 82, 0.78], [17.25, 0.21, 79, 0.74], [17.50, 0.23, 75, 0.86], [17.75, 0.22, 72, 0.82],
  // Bar 7 (Adim7): Downbeat air (18.00-19.00) -> rising diminished baroque arpeggio
  [19.00, 0.21, 81, 0.84], [19.25, 0.21, 84, 0.82], [19.50, 0.21, 81, 0.82], [19.75, 0.21, 78, 0.74],
  [20.00, 0.21, 75, 0.78], [20.25, 0.21, 78, 0.76], [20.50, 0.21, 81, 0.84], [20.75, 0.21, 84, 0.88],
  // Bar 8 (D7b9): Sweeping baroque turnaround blooming through Violin breath (23.60-24.00) -> F#4->G4!
  [21.00, 0.21, 86, 0.88], [21.25, 0.21, 84, 0.78], [21.50, 0.21, 81, 0.82], [21.75, 0.21, 78, 0.76],
  [22.00, 0.21, 75, 0.82], [22.25, 0.21, 72, 0.74], [22.50, 0.21, 69, 0.78], [22.75, 0.21, 66, 0.74],
  [23.00, 0.21, 62, 0.76], [23.25, 0.21, 66, 0.80], [23.50, 0.22, 69, 0.86], [23.75, 0.22, 66, 0.90],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => renderClavecinNote({
    startSec: passStart + beat * BEAT_SEC, durSec: dur * BEAT_SEC, midi, velocity: vel,
    seed: 5000 + idx * 17, reverbSend: 0.22,
  }));
}

// 8C. 8-Bit Chiptune Expressive PWM Violin (Main Theme — Pure Solfège & Natural Bow Breaths)
const VIOLIN_LEAD = [
  // Bar 1 (Gm): Iconic Track 03 opening (Bar 8 Eb5 resolves down -> D5)
  { beat: 0.00,  dur: 1.50, midi: 74, vel: 0.88, legato: false }, // D5
  { beat: 1.50,  dur: 0.50, midi: 75, vel: 0.82, legato: true },  // Eb5
  { beat: 2.00,  dur: 0.50, midi: 74, vel: 0.78, legato: true },  // D5
  { beat: 2.50,  dur: 0.50, midi: 70, vel: 0.76, legato: true },  // Bb4
  // Bar 2 (Cm/G): Iconic ascending arch + 0.50-beat bow breath [5.50..6.00]
  { beat: 3.00,  dur: 1.00, midi: 72, vel: 0.86, legato: true },  // C5
  { beat: 4.00,  dur: 0.50, midi: 75, vel: 0.84, legato: true },  // Eb5
  { beat: 4.50,  dur: 0.50, midi: 79, vel: 0.90, legato: true },  // G5
  { beat: 5.00,  dur: 0.50, midi: 75, vel: 0.82, legato: true, breath: true }, // Eb5 -> breath
  // Bar 3 (D7/F# -> D7): Every F#5 leading tone resolves strictly UPWARD to G5
  { beat: 6.00,  dur: 1.50, midi: 78, vel: 0.92, legato: false }, // F#5
  { beat: 7.50,  dur: 0.50, midi: 79, vel: 0.86, legato: true },  // G5 (F#5 -> G5)
  { beat: 8.00,  dur: 0.50, midi: 81, vel: 0.90, legato: true },  // A5 (over D2 bass)
  { beat: 8.50,  dur: 0.50, midi: 78, vel: 0.88, legato: true },  // F#5 (-> Bar 4 G5)
  // Bar 4 (Gm): Tonic resolution G5 + 0.75-beat breath [10.25..11.00] + iconic D5 pickup
  { beat: 9.00,  dur: 1.25, midi: 79, vel: 0.92, legato: true, breath: true }, // G5 -> breath
  { beat: 11.00, dur: 1.00, midi: 74, vel: 0.88, legato: false },              // D5 pickup
  // Bar 5 (EbMaj7): Luminous Track 03 contour
  { beat: 12.00, dur: 1.50, midi: 79, vel: 0.98, legato: true }, // G5
  { beat: 13.50, dur: 0.50, midi: 74, vel: 0.86, legato: true }, // D5
  { beat: 14.00, dur: 0.50, midi: 75, vel: 0.84, legato: true }, // Eb5
  { beat: 14.50, dur: 0.50, midi: 74, vel: 0.82, legato: true }, // D5
  // Bar 6 (Cm7): Expressive contour + 0.50-beat bow breath [17.50..18.00]
  { beat: 15.00, dur: 1.00, midi: 75, vel: 0.90, legato: true }, // Eb5
  { beat: 16.00, dur: 0.50, midi: 72, vel: 0.82, legato: true }, // C5
  { beat: 16.50, dur: 0.50, midi: 74, vel: 0.84, legato: true }, // D5
  { beat: 17.00, dur: 0.50, midi: 70, vel: 0.80, legato: true, breath: true }, // Bb4 -> breath
  // Bar 7 (Adim7): Dramatic climb C5 -> Eb5 -> F#5 -> G5 (F#5 resolves UP)
  { beat: 18.00, dur: 1.00, midi: 72, vel: 0.88, legato: false }, // C5
  { beat: 19.00, dur: 1.00, midi: 75, vel: 0.94, legato: true },  // Eb5
  { beat: 20.00, dur: 0.50, midi: 78, vel: 0.96, legato: true },  // F#5
  { beat: 20.50, dur: 0.50, midi: 79, vel: 0.98, legato: true },  // G5 (F#5 -> G5)
  // Bar 8 (D7b9): Climax A5 -> G5 -> F#5 -> G5 -> Eb5 + 0.40-beat crisp breath [23.60..24.00] -> Bar 1 D5
  { beat: 21.00, dur: 0.75, midi: 81, vel: 1.00, legato: true }, // A5
  { beat: 21.75, dur: 0.25, midi: 79, vel: 0.90, legato: true }, // G5
  { beat: 22.00, dur: 0.50, midi: 78, vel: 0.92, legato: true }, // F#5
  { beat: 22.50, dur: 0.50, midi: 79, vel: 0.90, legato: true }, // G5 (F#5 -> G5)
  { beat: 23.00, dur: 0.60, midi: 75, vel: 0.86, legato: true, breath: true }, // Eb5 (b9 -> Bar 1 D5)
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.136, reverbSend: 0.34,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 84, vibCents: 12,
  cutoffBase: 2780, triBlend: 0.33, stemName: 'violinLead',
});

// 8D. Tender 8-Bit Strings Harmony Counter-Voice (Consonant 3rds/6ths, Bars 5-8 + Bar 1 C5->Bb4 Resolution)
const VIOLIN_HARMONY = [
  { beat: 0.00,  dur: 0.90, midi: 70, vel: 0.62, legato: false, breath: true }, // Bb4 (resolves Bar 8 C5)
  { beat: 12.00, dur: 1.50, midi: 70, vel: 0.72, legato: false }, // Bb4 (M6 below G5)
  { beat: 13.50, dur: 0.50, midi: 70, vel: 0.68, legato: true },  // Bb4 (M3 below D5)
  { beat: 14.00, dur: 1.00, midi: 67, vel: 0.66, legato: true },  // G4  (m6 below Eb5)
  { beat: 15.00, dur: 1.00, midi: 67, vel: 0.70, legato: true },  // G4  (m6 below Eb5)
  { beat: 16.00, dur: 0.50, midi: 63, vel: 0.66, legato: true },  // Eb4 (M6 below C5)
  { beat: 16.50, dur: 1.00, midi: 67, vel: 0.68, legato: true, breath: true }, // G4 -> breath
  { beat: 18.00, dur: 1.00, midi: 69, vel: 0.74, legato: false }, // A4  (m3 below C5)
  { beat: 19.00, dur: 1.00, midi: 72, vel: 0.78, legato: true },  // C5  (m3 below Eb5)
  { beat: 20.00, dur: 1.00, midi: 75, vel: 0.82, legato: true },  // Eb5 (3rd below F#5/G5)
  { beat: 21.00, dur: 1.00, midi: 72, vel: 0.84, legato: true },  // C5  (M6 below A5)
  { beat: 22.00, dur: 0.50, midi: 69, vel: 0.78, legato: true },  // A4  (M6 below F#5)
  { beat: 22.50, dur: 0.50, midi: 70, vel: 0.76, legato: true },  // Bb4 (M6 below G5)
  { beat: 23.00, dur: 0.60, midi: 72, vel: 0.74, legato: true, breath: true }, // C5 (7th -> Bar 1 Bb4)
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.068, reverbSend: 0.36,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 10,
  cutoffBase: 2120, triBlend: 0.46, stemName: 'violinHarmony',
});

// 8E. Delicate 8-Bit Triangle Celesta / Nocturnal Chime Accents
const CHIME_NOTES = [
  { beat: 0.00,  midi: 79, vel: 0.56, pan: -0.38 }, { beat: 0.06,  midi: 86, vel: 0.48, pan: +0.40 },
  { beat: 6.00,  midi: 86, vel: 0.44, pan: -0.42 }, { beat: 9.00,  midi: 91, vel: 0.46, pan: +0.36 },
  { beat: 12.00, midi: 82, vel: 0.58, pan: +0.36 }, { beat: 12.06, midi: 91, vel: 0.50, pan: -0.40 },
  { beat: 13.50, midi: 86, vel: 0.44, pan: +0.44 }, { beat: 18.00, midi: 87, vel: 0.46, pan: -0.36 },
  { beat: 21.00, midi: 86, vel: 0.56, pan: +0.38 }, { beat: 22.00, midi: 81, vel: 0.46, pan: -0.42 },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({ startSec: passStart + c.beat * BEAT_SEC, midi: c.midi, velocity: c.vel, pan: c.pan, durSec: 1.65, reverbSend: 0.42 });
  }
}

// 9. BALLROOM HALL STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, fb, damp) {
    this.buf = new Float64Array(len); this.idx = 0; this.fb = fb;
    this.damp1 = damp; this.damp2 = 1.0 - damp; this.store = 0;
  }
  process(input) {
    const out = this.buf[this.idx];
    this.store = out * this.damp2 + this.store * this.damp1;
    this.buf[this.idx] = input + this.store * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(len, fb = 0.5) { this.buf = new Float64Array(len); this.idx = 0; this.fb = fb; }
  process(input) {
    const bufOut = this.buf[this.idx], out = -input + bufOut;
    this.buf[this.idx] = input + bufOut * this.fb;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelaySamples = Math.round(0.018 * SR);
  const preBufL = new Float64Array(preDelaySamples), preBufR = new Float64Array(preDelaySamples);
  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], spread = 23;
  const combsL = combLensL.map((l) => new DampedComb(l, 0.805, 0.40));
  const combsR = combLensL.map((l) => new DampedComb(l + spread, 0.805, 0.40));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((l) => new AllpassDiffuser(l, 0.5));
  const apsR = apLensL.map((l) => new AllpassDiffuser(l + spread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 150) / SR), wetGain = 0.036;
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

// 10. MASTER BUS: SUBTLE WARMTH EQ, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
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
const lowL = createShelf('low', 115, 1.0), lowR = createShelf('low', 115, 1.0);
const airL = createShelf('high', 7200, 0.7), airR = createShelf('high', 7200, 0.7);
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
const outL = mixedL.subarray(LOOP_FRAMES, TOTAL_FRAMES), outR = mixedR.subarray(LOOP_FRAMES, TOTAL_FRAMES);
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
const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
const rmsStereo = Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR));
const rmsStereoDb = 20 * Math.log10(rmsStereo), peakAfterDb = 20 * Math.log10(peakAfter);
const maxDc = Math.max(Math.abs(sumDcL / LOOP_FRAMES), Math.abs(sumDcR / LOOP_FRAMES));

// 12. WRITE 16-BIT STEREO PCM WAV (WITH TPDF DITHER)
function writeWav16Stereo(filePath, left, right, sampleRate) {
  const dataSize = left.length * 4, buf = Buffer.alloc(44 + dataSize);
  buf.write('RIFF', 0, 'ascii'); buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8, 'ascii'); buf.write('fmt ', 12, 'ascii');
  buf.writeUInt32LE(16, 16); buf.writeUInt16LE(1, 20); buf.writeUInt16LE(2, 22);
  buf.writeUInt32LE(sampleRate, 24); buf.writeUInt32LE(sampleRate * 4, 28);
  buf.writeUInt16LE(4, 32); buf.writeUInt16LE(16, 34);
  buf.write('data', 36, 'ascii'); buf.writeUInt32LE(dataSize, 40);

  const ditherRng = createRng(0xC81A505);
  let offset = 44;
  for (let i = 0; i < left.length; i++) {
    const dL = (ditherRng() - ditherRng()) / 32768, dR = (ditherRng() - ditherRng()) / 32768;
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), offset);
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), offset + 2);
    offset += 4;
  }
  fs.writeFileSync(filePath, buf);
  return buf.length;
}
const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 13. BUILT-IN SOLFÈGE, COUNTERPOINT & AUDIO SELF-AUDIT
function runSolfegeAudit() {
  const gHarmMinorPcs = new Set([7, 9, 10, 0, 2, 3, 6]); // G, A, Bb, C, D, Eb, F#
  let outOfScaleCount = 0;
  const checkMidi = (m) => { if (!gHarmMinorPcs.has(((m % 12) + 12) % 12)) outOfScaleCount++; };
  for (const b of PIANO_BARS) {
    b.bass.forEach(checkMidi); (b.bass3 || []).forEach(checkMidi);
    b.chord.forEach(checkMidi); (b.chord3 || []).forEach(checkMidi);
  }
  VIOLIN_LEAD.forEach((n) => checkMidi(n.midi));
  VIOLIN_HARMONY.forEach((n) => checkMidi(n.midi));
  CLAVECIN_SCORE.forEach(([, , m]) => checkMidi(m));
  CHIME_NOTES.forEach((c) => checkMidi(c.midi));

  const bassSegs = [];
  PIANO_BARS.forEach((b, bar) => {
    const t0 = bar * BAR_BEATS;
    if (b.bass3 && b.bass3.length) {
      bassSegs.push({ beat: t0, dur: 2.0, midi: b.bass[0] }, { beat: t0 + 2.0, dur: 1.0, midi: b.bass3[0] });
    } else {
      bassSegs.push({ beat: t0, dur: 3.0, midi: b.bass[0] });
    }
  });
  const activeAt = (evts, t) => {
    for (const e of evts) if (t >= e.beat - 1e-9 && t < e.beat + e.dur - 1e-9) return e.midi;
    return null;
  };
  function checkParallels(voiceA, voiceB) {
    const pts = new Set([0]);
    for (const e of voiceA) pts.add(Number(e.beat.toFixed(6)));
    for (const e of voiceB) pts.add(Number(e.beat.toFixed(6)));
    const states = [];
    for (const t of [...pts].sort((a, b) => a - b)) {
      const a = activeAt(voiceA, t + 1e-6), b = activeAt(voiceB, t + 1e-6);
      if (a !== null && b !== null) states.push({ t, a, b });
    }
    let p5 = 0, p8 = 0;
    for (let i = 0; i < states.length; i++) {
      const cur = states[i], nxt = states[(i + 1) % states.length];
      const iv1 = ((cur.b - cur.a) % 12 + 12) % 12, iv2 = ((nxt.b - nxt.a) % 12 + 12) % 12;
      if (nxt.a !== cur.a && nxt.b !== cur.b) {
        if (iv1 === 7 && iv2 === 7) p5++;
        if (iv1 === 0 && iv2 === 0) p8++;
      }
    }
    return { p5, p8 };
  }

  const bvLead = checkParallels(bassSegs, VIOLIN_LEAD);
  const bvHarm = checkParallels(bassSegs, VIOLIN_HARMONY);
  const hvLead = checkParallels(VIOLIN_HARMONY, VIOLIN_LEAD);

  let leadFSharpCount = 0, leadFSharpResolved = 0;
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const cur = VIOLIN_LEAD[i], nxt = VIOLIN_LEAD[(i + 1) % VIOLIN_LEAD.length];
    if (cur.midi % 12 === 6) { leadFSharpCount++; if (nxt.midi === cur.midi + 1) leadFSharpResolved++; }
  }
  const clavecinWrapFSharpToG = CLAVECIN_SCORE[CLAVECIN_SCORE.length - 1][2] === 66 && CLAVECIN_SCORE[0][2] === 67;
  const seventhResolved = VIOLIN_HARMONY[VIOLIN_HARMONY.length - 1].midi === 72 && VIOLIN_HARMONY[0].midi === 70;
  const flat9Resolved = VIOLIN_LEAD[VIOLIN_LEAD.length - 1].midi === 75 && VIOLIN_LEAD[0].midi === 74;

  const intervals = CLAVECIN_SCORE.map(([b, d]) => [b, Math.min(LOOP_BEATS, b + d)]).sort((a, b) => a[0] - b[0]);
  let clavActiveBeats = 0, curS = -1, curE = -1;
  for (const [s, e] of intervals) {
    if (s > curE) { if (curE > curS) clavActiveBeats += curE - curS; curS = s; curE = e; }
    else if (e > curE) curE = e;
  }
  if (curE > curS) clavActiveBeats += curE - curS;

  const breaths = [];
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const cur = VIOLIN_LEAD[i], nxt = VIOLIN_LEAD[(i + 1) % VIOLIN_LEAD.length], end = cur.beat + cur.dur;
    const gap = i < VIOLIN_LEAD.length - 1 ? nxt.beat - end : LOOP_BEATS - end + nxt.beat;
    if (gap > 0.05) breaths.push(`[${end.toFixed(2)}..${(end + gap).toFixed(2)}] (${gap.toFixed(2)}b)`);
  }

  return {
    outOfScaleCount, bvLead, bvHarm, hvLead,
    totalP5: bvLead.p5 + bvHarm.p5 + hvLead.p5, totalP8: bvLead.p8 + bvHarm.p8 + hvLead.p8,
    leadFSharpCount, leadFSharpResolved, clavecinWrapFSharpToG, seventhResolved, flat9Resolved,
    clavActivePct: (clavActiveBeats / LOOP_BEATS) * 100, breaths,
  };
}

const audit = runSolfegeAudit();
const stemDb = (name) => {
  const buf = stemBuf[name]; let sumSq = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) sumSq += buf[i] * buf[i];
  const rms = Math.sqrt(sumSq / LOOP_FRAMES) * normGain;
  return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
};
const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

const checks = {
  scale: audit.outOfScaleCount === 0,
  parallels: audit.totalP5 === 0 && audit.totalP8 === 0,
  leadingTone: audit.leadFSharpCount > 0 && audit.leadFSharpResolved === audit.leadFSharpCount && audit.clavecinWrapFSharpToG,
  seventh: audit.seventhResolved && audit.flat9Resolved,
  clavecin: audit.clavActivePct >= 55 && audit.clavActivePct <= 68,
  frames: LOOP_FRAMES === 661500,
  peak: Math.abs(peakAfterDb - (-1.0)) < 0.02,
  rms: rmsStereoDb >= -15.0 && rmsStereoDb <= -13.0,
  dc: maxDc < 0.001,
  nanInf: !hasBadValues,
  seam: maxSeamDelta < 0.015,
};
const allPassed = Object.values(checks).every(Boolean);

console.log('=== 03-V1: Référence 03 — Solfège Pur & Phrasé Respirant ===');
console.log(`Output WAV     : ${OUTPUT_WAV}`);
console.log(`File size      : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
console.log(`Format         : ${SR} Hz, 16-bit PCM Stereo | A4 = ${midiToFreq(69).toFixed(2)} Hz`);
console.log(`Frames / Dur   : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s [${checks.frames ? 'PASS' : 'FAIL'}]`);
console.log(`Peak level     : ${peakAfter.toFixed(5)} (${peakAfterDb.toFixed(2)} dBFS) [${checks.peak ? 'PASS' : 'FAIL'}]`);
console.log(`Stereo RMS     : ${rmsStereo.toFixed(5)} (${rmsStereoDb.toFixed(2)} dBFS) [L: ${(20 * Math.log10(rmsL)).toFixed(2)}, R: ${(20 * Math.log10(rmsR)).toFixed(2)}] [${checks.rms ? 'PASS' : 'FAIL'}]`);
console.log(`Dry / Wet RMS  : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
console.log(`Stems (mono)   : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
console.log(`DC offset      : L=${(sumDcL / LOOP_FRAMES).toExponential(3)}, R=${(sumDcR / LOOP_FRAMES).toExponential(3)} (< 0.001: ${checks.dc ? 'PASS' : 'FAIL'})`);
console.log(`NaN / Inf      : ${hasBadValues ? 'FAIL' : '0 (CLEAN)'}`);
console.log(`Loop seam Δ    : L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)}, max=${maxSeamDelta.toFixed(6)} (< 0.015: ${checks.seam ? 'PASS' : 'FAIL'})`);
console.log('--- Solfège & Counterpoint Audit ---');
console.log(`G Harm Minor   : ${audit.outOfScaleCount} out-of-scale notes [${checks.scale ? 'PASS' : 'FAIL'}]`);
console.log(`Parallels 5/8  : P5=${audit.totalP5}, P8=${audit.totalP8} (Bass-Lead ${audit.bvLead.p5}/${audit.bvLead.p8}, Bass-Harm ${audit.bvHarm.p5}/${audit.bvHarm.p8}, Harm-Lead ${audit.hvLead.p5}/${audit.hvLead.p8}, wrap incl.) [${checks.parallels ? 'PASS' : 'FAIL'}]`);
console.log(`Leading Tone   : Violin F#5->G5 (${audit.leadFSharpResolved}/${audit.leadFSharpCount}), Clavecin F#4->G4 wrap=${audit.clavecinWrapFSharpToG} [${checks.leadingTone ? 'PASS' : 'FAIL'}]`);
console.log(`Cadence 8->1   : 7th C5->Bb4=${audit.seventhResolved}, b9 Eb5->D5=${audit.flat9Resolved} [${checks.seventh ? 'PASS' : 'FAIL'}]`);
console.log(`Clavecin Act.  : ${audit.clavActivePct.toFixed(1)}% (target 55-68%) [${checks.clavecin ? 'PASS' : 'FAIL'}]`);
console.log(`Violin Breaths : ${audit.breaths.join(', ')}`);
console.log(`OVERALL AUDIT  : ${allPassed ? 'ALL CHECKS PASS' : 'CHECK REQUIRED'}`);

if (!allPassed) process.exitCode = 1;
