#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03D: "Nocturne de Chopin Vampire"
 * Intimate Romantic Gothic 3/4 Waltz: Piano + Clavecin + 8-Bit PWM Violin + Triangle Celesta
 * Key: A Harmonic/Melodic Minor (+ Neapolitan Sixth Bb/D) | A4 = 432.0 Hz | 96 BPM | 3/4
 * 8 bars = 24 beats = 15.000000 s | 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames.
 * Features periodic agogic rubato locked at Bar 1, Bar 5, and Bar 9, dramatic silences,
 * textbook Neapolitan mediation (Bb -> A -> G# -> A), and 2-pass seamless ballroom reverb.
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_WAV = path.join(__dirname, '03d_waltz_am_nocturne_rubato.wav');

// 1. GLOBAL TIMING, TUNING (432 Hz), AND PERIODIC AGOGIC RUBATO
const SR = 44100;
const BPM = 96;
const A4_HZ = 432.0;
const BEAT_SEC = 60 / BPM;                    // 0.625 s
const BAR_BEATS = 3;                          // 3/4 waltz
const NUM_BARS = 8;
const LOOP_BEATS = NUM_BARS * BAR_BEATS;      // 24 beats
const LOOP_SEC = LOOP_BEATS * BEAT_SEC;       // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;    // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;

if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

const midiToFreq = (midi) => A4_HZ * Math.pow(2, (midi - 69) / 12);

/**
 * Periodic agogic rubato: gently lingers (+23 ms at Bar 3 V65 peak, +28 ms on Bar 6 Neapolitan,
 * +33 ms on Bar 7 cadential 6/4 suspension) while returning to exact 0 ms at Bar 1 (0), Bar 5 (12),
 * and Bar 9 (24). Strictly monotonic and 24-beat periodic across multi-pass renders.
 */
function rubatoOffsetBeats(beat) {
  const s = Math.sin((Math.PI * beat) / 12);
  if (Math.abs(s) < 1e-12) return 0;
  const s2 = s * s;
  return 0.0448 * s2 - 0.0080 * s2 * s;
}
const warpBeat = (beat) => beat + rubatoOffsetBeats(beat);
const beatToSec = (beat, pass = 0) => pass * LOOP_SEC + warpBeat(beat) * BEAT_SEC;
const beatSpanToSec = (startBeat, durBeats) =>
  Math.max(0.015, (warpBeat(startBeat + durBeats) - warpBeat(startBeat)) * BEAT_SEC);

// 2. UTILITIES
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

// 3. MIX BUSES (DRY + BALLROOM REVERB SEND + PASS 2 STEMS)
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

// 4. INSTRUMENT 1: GOTHIC ROMANTIC NOCTURNE PIANO
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.52, seed = 1, reverbSend = 0.28, cantabile = false }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(sustainTail * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = midi < 48
    ? Math.max(-0.14, -0.04 - ((48 - midi) / 24) * 0.09)
    : Math.max(-0.22, Math.min(0.32, ((midi - 56) / 24) * 0.28));
  const [gL, gR] = panGains(pan);

  const B = Math.min(0.00072, 0.00009 * Math.pow(f0 / 110, 0.65));
  const maxHarmonics = midi < 48 ? 14 : midi < 66 ? 11 : 9;
  const brightExp = (cantabile ? 1.54 : 1.66) - 0.48 * velocity;
  const partials = [];
  let normSum = 0;

  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.75 + 0.25 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? (cantabile ? 1.32 : 1.24) : n === 2 ? 1.10 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(216 / Math.max(45, f0), 0.36) * (cantabile ? 1.18 : 1.0);
    const tauFast = (0.44 * pitchScale) / Math.pow(n, 0.90);
    const tauSlow = (2.68 * pitchScale) / Math.pow(n, 1.20);
    const detuneHz = n * f0 * (0.00048 * (1 + 0.14 * (n % 3)));
    normSum += amp;
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      dF: Math.exp(-1 / (tauFast * SR)), dS: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, eF: 0.56, eS: 0.44,
    });
  }

  const gain = ((cantabile ? 0.39 : 0.35) * Math.pow(velocity, 1.28)) / Math.max(1.0, normSum * 0.50);
  const hammerFrames = Math.round(0.022 * SR);
  const thumpW = (TWO_PI * (116 + Math.min(160, f0 * 0.40))) / SR;
  const lpAlpha = 0.12 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.0045 + 0.005 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.05, sustainTail * 0.26) * SR));
  const hammerScale = velocity < 0.55 ? 0.65 : 1.0;
  let hammerLp = 0, releaseEnv = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx < 0) continue;
    if (idx >= TOTAL_FRAMES) break;

    let sample = 0;
    for (let k = 0; k < partials.length; k++) {
      const p = partials[k];
      sample += (0.62 * Math.sin(p.p1) + 0.38 * Math.sin(p.p2)) * p.amp * (p.eF + p.eS);
      p.p1 += p.w1; p.p2 += p.w2; p.eF *= p.dF; p.eS *= p.dS;
    }
    if (i < hammerFrames) {
      const u = i / hammerFrames;
      const feltEnv = Math.sin(Math.PI * u) * Math.exp(-u * 4.6);
      hammerLp += lpAlpha * ((rng() * 2 - 1) - hammerLp);
      const thump = Math.sin(i * thumpW) * Math.exp(-u * 5.8);
      sample += (hammerLp * 0.17 + thump * 0.15) * feltEnv * (0.40 + 0.60 * velocity) * hammerScale;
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

// 5. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (HARPSICHORD)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.70, seed = 100, reverbSend = 0.28 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.095 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const [gL, gR] = panGains(Math.max(0.14, Math.min(0.52, 0.34 + ((midi - 72) / 36) * 0.16)));
  const partials = [];
  let normSum = 0;

  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + 0.00018 * n * n);
    if (fn >= SR * 0.42) break;
    const amp = (0.38 + 0.62 * Math.abs(Math.sin(Math.PI * n * 0.138))) / Math.pow(n, 0.85);
    const tau = (0.88 * Math.pow(432 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.78);
    normSum += amp;
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }
  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const amp = 0.22 * (0.42 + 0.58 * Math.abs(Math.sin(Math.PI * n * 0.17))) / Math.pow(n, 0.92);
    normSum += amp;
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.46 / Math.pow(n, 0.86)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  const gain = (0.215 * (0.64 + 0.36 * velocity)) / Math.max(1.0, normSum * 0.36);
  const quillFrames = Math.round(0.0055 * SR);
  const jackFrames = Math.round(0.0042 * SR);
  const attackFrames = Math.max(1, Math.round(0.0016 * SR));
  const relDecay = Math.exp(-1 / (0.020 * SR));
  const hpCoeff = Math.exp((-TWO_PI * 220) / SR);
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
      sample += (qBp1 - qBp2) * 0.68 * Math.sin(Math.PI * u) * Math.exp(-u * 3.2);
    }
    let env = i < attackFrames ? i / attackFrames : 1.0;
    if (i >= holdFrames) {
      releaseEnv *= relDecay;
      env *= releaseEnv;
      const ji = i - holdFrames;
      if (ji < jackFrames) sample += (rng() * 2 - 1) * Math.sin((Math.PI * ji) / jackFrames) * 0.028;
      if (releaseEnv < 1e-5 && ji >= jackFrames) break;
    }
    const raw = sample * gain * env;
    const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
    hpPrevX = raw; hpPrevY = hp;
    lpStore += 0.62 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 6. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.168, reverbSend = 0.38,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 81, vibCents = 13,
  cutoffBase = 2550, triBlend = 0.35, stemName = 'violinLead',
}) {
  const [gL, gR] = panGains(pan);
  const timeline = [];
  for (let pass = 0; pass < PASSES; pass++) {
    for (const n of notes) {
      timeline.push({
        startFrame: Math.round(beatToSec(n.beat, pass) * SR),
        endFrame: Math.round(beatToSec(n.beat + n.dur, pass) * SR),
        freq: midiToFreq(n.midi), vel: n.vel ?? 0.80,
        legato: Boolean(n.legato), breath: Boolean(n.breath),
      });
    }
  }

  let phase = 0, currentFreq = timeline.length ? timeline[0].freq : A4_HZ;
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
      active = nextNote;
      noteAge = 0;
    }

    const inNote = active !== null && i < active.endFrame;
    if (inNote) {
      const noteLen = Math.max(1, active.endFrame - active.startFrame);
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0016 : 0.014);
      const atkSamples = (active.legato ? 0.038 : 0.088) * SR;
      const tailFadeSamples = (active.breath ? 0.068 : 0.028) * SR;
      let targetEnv = active.vel;
      if (noteLen > 0.65 * SR) targetEnv *= 0.84 + 0.20 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      const remain = active.endFrame - i;
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);
      env += (targetEnv - env) * (targetEnv > env ? 0.0040 : 0.0038);
      noteAge++;
    } else {
      env *= 0.9962;
      if (env < 1e-6) { env = 0; svfLow *= 0.985; svfBand *= 0.985; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.14 * SR) / (0.19 * SR)));
    const instFreq = currentFreq * Math.pow(2, vibDelay * (vibCents / 1200) * Math.sin(vibOmega * i));
    const duty = 0.35 + 0.12 * Math.sin(pwmOmega * i + 0.4);
    const dt = instFreq / SR;

    let pulse = (phase < duty ? 1.0 : -1.0) + polyBlep(phase, dt);
    const shifted = phase - duty < 0 ? phase - duty + 1.0 : phase - duty;
    pulse -= polyBlep(shifted, dt) + (2 * duty - 1);
    const tri8 = Math.round((4 * Math.abs(phase - 0.5) - 1) * 15) / 15;
    const rawOsc = pulse * (1 - triBlend) + tri8 * triBlend;

    phase += dt;
    if (phase >= 1.0) phase -= 1.0;

    const f = 2 * Math.sin((Math.PI * Math.min(SR * 0.34, cutoffBase + env * 1100)) / SR);
    svfBand += f * (rawOsc - svfLow - 0.86 * svfBand);
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 7. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.48, pan = 0.0, durSec = 1.55, reverbSend = 0.46 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR, w2 = (TWO_PI * f0 * 2.0) / SR, w3 = (TWO_PI * f0 * 3.004) / SR;
  const d1 = Math.exp(-1 / (0.48 * SR)), d2 = Math.exp(-1 / (0.24 * SR)), d3 = Math.exp(-1 / (0.13 * SR));
  const atkFrames = Math.max(1, Math.round(0.004 * SR));
  const gain = 0.145 * velocity;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const idx = startFrame + i;
    if (idx >= TOTAL_FRAMES) break;
    const triNes = Math.round((4 * Math.abs(ph - 0.5) - 1) * 7.5) / 7.5;
    const out = (triNes * 0.74 * e1 + Math.sin(ph2) * 0.22 * e2 + Math.sin(ph3) * 0.13 * e3)
      * (i < atkFrames ? i / atkFrames : 1.0) * gain;
    addStereoSample(idx, out * gL, out * gR, reverbSend, 'chime');
    ph += dt; if (ph >= 1.0) ph -= 1.0;
    ph2 += w2; ph3 += w3; e1 *= d1; e2 *= d2; e3 *= d3;
    if (e1 < 1e-5) break;
  }
}

// 8. MUSICAL SCORE — "NOCTURNE DE CHOPIN VAMPIRE" (A MINOR · 432 Hz · 8 BARS)
// Bar 1: Am (i) | Bar 2: Dm/A (iv64) | Bar 3: E7/G# (V65) | Bar 4: Am (i) [0.75-beat silence!]
// Bar 5: F (VI) | Bar 6: Bb/D (bII6 Neapolitan!) | Bar 7: Am/E (i64) -> E7 (V7) | Bar 8: E7 (V7) -> Am

const PIANO_BARS = [
  { name: 'Am (i)',      bass: [33, 45], chord2: [52, 57, 60],     chord3: [52, 57, 60],     dyn: 0.78, bassDur: 2.50, tail: 0.50 },
  { name: 'Dm/A (iv64)', bass: [33, 45], chord2: [53, 57, 62],     chord3: [53, 57, 62],     dyn: 0.80, bassDur: 2.50, tail: 0.50 },
  { name: 'E7/G# (V65)', bass: [32, 44], chord2: [52, 56, 59, 62], chord3: [52, 56, 59, 62], dyn: 0.88, bassDur: 2.50, tail: 0.50 },
  // Bar 4: Am beats 1-2, then Beat 3 SILENT (soupir general) so ballroom reverb breathes before Bar 5
  { name: 'Am (i)',      bass: [33, 45], chord2: [52, 57, 60],     chord3: null,             dyn: 0.76, bassDur: 1.48, chord2Dur: 0.72, tail: 0.22 },
  { name: 'F (VI)',      bass: [41, 53], chord2: [53, 57, 60, 65], chord3: [53, 57, 60],     dyn: 1.00, bassDur: 2.52, tail: 0.54 },
  // Bar 6: Textbook Neapolitan Sixth Bb/D (doubled bass D2+D3, Bb3 voiced cleanly to mediate -> A3 -> G#3 -> A3)
  { name: 'Bb/D (bII6)', bass: [38, 50], chord2: [53, 58, 62],     chord3: [53, 58, 62],     dyn: 1.06, bassDur: 2.52, tail: 0.54 },
  // Bar 7: Cadential 6/4 Am/E (beats 1-2: Bb3->A3) -> E7 (beat 3: A3->G#3 + 7th D4)
  { name: 'Am/E -> E7',  bass: [40, 52], chord2: [52, 57, 60],     chord3: [52, 56, 59, 62], dyn: 0.94, bassDur: 1.92, bass3: [40], tail: 0.48 },
  // Bar 8: E7 pianissimo fade + breath rest before whispered G#4 -> A4 resolution home to Bar 1
  { name: 'E7 (V7 pp)',  bass: [40],     chord2: [52, 56, 62],     chord3: null,             dyn: 0.58, bassDur: 1.48, chord2Dur: 0.66, tail: 0.24 },
];

const PIANO_SOLO_MELODY = [
  // Bar 1 (Am): A4 resolves G#4 from Bar 8 -> delicate 0.25-beat rest -> sighing C5-E5-C5 motif
  { beat: 0.00,  dur: 1.25, midi: 69, vel: 0.82 }, // A4
  { beat: 1.50,  dur: 0.48, midi: 72, vel: 0.78 }, // C5
  { beat: 2.00,  dur: 0.48, midi: 76, vel: 0.84 }, // E5
  { beat: 2.50,  dur: 0.46, midi: 72, vel: 0.74 }, // C5
  // Bar 2 (Dm/A): D5 -> F5 cantabile, resting cleanly before Violin anacrusis at beat 5.25
  { beat: 3.00,  dur: 1.20, midi: 74, vel: 0.82 }, // D5
  { beat: 4.25,  dur: 0.50, midi: 77, vel: 0.80 }, // F5
  // Bar 8 (E7 pp): delicate bell-touch G#4 after breath rest, handing resolution G#4 -> A4 to Bar 1
  { beat: 23.25, dur: 0.62, midi: 68, vel: 0.44, tail: 0.14 }, // G#4 (pp)
];

for (let pass = 0; pass < PASSES; pass++) {
  for (let bar = 0; bar < NUM_BARS; bar++) {
    const b = PIANO_BARS[bar], barBeat = bar * BAR_BEATS, dyn = b.dyn;
    b.bass.forEach((midi, idx) => renderPianoNote({
      startSec: beatToSec(barBeat, pass) + idx * 0.009,
      durSec: beatSpanToSec(barBeat, b.bassDur),
      midi, velocity: Math.min(0.95, (idx === 0 ? 0.78 : 0.64) * dyn * (midi <= 33 ? 0.90 : 1.0)),
      sustainTail: b.tail, seed: 1000 + bar * 31 + idx, reverbSend: 0.23,
    }));
    b.chord2.forEach((midi, idx) => renderPianoNote({
      startSec: beatToSec(barBeat + 1.0, pass) + 0.005 + idx * 0.013,
      durSec: beatSpanToSec(barBeat + 1.0, b.chord2Dur ?? 0.92),
      midi, velocity: Math.min(0.92, 0.62 * dyn * (idx === b.chord2.length - 1 ? 1.08 : 0.94)),
      sustainTail: b.tail * 0.82, seed: 2000 + bar * 47 + idx, reverbSend: 0.28,
    }));
    if (b.bass3) {
      b.bass3.forEach((midi, idx) => renderPianoNote({
        startSec: beatToSec(barBeat + 2.0, pass), durSec: beatSpanToSec(barBeat + 2.0, 0.88),
        midi, velocity: 0.54 * dyn, sustainTail: 0.36, seed: 2600 + bar * 19 + idx, reverbSend: 0.23,
      }));
    }
    if (b.chord3) {
      b.chord3.forEach((midi, idx) => renderPianoNote({
        startSec: beatToSec(barBeat + 2.0, pass) + idx * 0.010, durSec: beatSpanToSec(barBeat + 2.0, 0.80),
        midi, velocity: Math.min(0.88, 0.50 * dyn * (idx === b.chord3.length - 1 ? 1.06 : 0.92)),
        sustainTail: b.tail * 0.76, seed: 3000 + bar * 53 + idx, reverbSend: 0.28,
      }));
    }
  }
  PIANO_SOLO_MELODY.forEach((m, idx) => renderPianoNote({
    startSec: beatToSec(m.beat, pass), durSec: beatSpanToSec(m.beat, m.dur),
    midi: m.midi, velocity: m.vel, sustainTail: m.tail ?? 0.42,
    seed: 4200 + idx * 29, reverbSend: 0.32, cantabile: true,
  }));
}

// Ornate Baroque Clavecin Accents (SILENT Bars 1-2, SILENT Bar 4 breath, SILENT Bar 8): [beat, dur, midi, vel]
const CLAVECIN_SCORE = [
  // Bar 3 (E7/G#): Light baroque arpeggio answering Violin's sigh rest
  [7.75, 0.24, 68, 0.68], [8.00, 0.24, 71, 0.72], [8.25, 0.24, 74, 0.74], [8.50, 0.22, 76, 0.70],
  // Bar 4 (Am): Delicate downbeat lower mordent ONLY, then complete silence for soupir general
  [9.00, 0.12, 69, 0.64], [9.125, 0.12, 68, 0.54], [9.25, 0.36, 69, 0.66],
  // Bar 5 (F): Rolled baroque arrival + upper echo during Violin breath
  [12.00, 0.46, 65, 0.70], [12.03, 0.43, 69, 0.74], [12.06, 0.40, 72, 0.78],
  [14.00, 0.22, 77, 0.72], [14.25, 0.22, 72, 0.66], [14.50, 0.22, 69, 0.64],
  // Bar 6 (Bb/D Neapolitan Sixth!): Sparkling grace ornaments & rolled Neapolitan shimmer
  [15.00, 0.46, 70, 0.76], [15.03, 0.43, 74, 0.80], [15.06, 0.40, 77, 0.84],
  [16.50, 0.12, 82, 0.76], [16.625, 0.12, 81, 0.64], [16.75, 0.28, 82, 0.80],
  [17.05, 0.22, 77, 0.72], [17.30, 0.22, 74, 0.68], [17.55, 0.22, 70, 0.64],
  // Bar 7 (Am/E -> E7): Shimmering cadential flourish during Violin breath, then drops out for Bar 8
  [19.25, 0.22, 72, 0.72], [19.50, 0.22, 76, 0.76], [19.75, 0.22, 81, 0.78],
  [20.00, 0.24, 76, 0.72], [20.25, 0.24, 71, 0.66], [20.50, 0.26, 68, 0.62],
];

for (let pass = 0; pass < PASSES; pass++) {
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => renderClavecinNote({
    startSec: beatToSec(beat, pass), durSec: beatSpanToSec(beat, dur),
    midi, velocity: vel, seed: 5000 + idx * 17, reverbSend: 0.28,
  }));
}

// 8-Bit Chiptune Expressive PWM Violin (SILENT Bars 1-2 beats 1-2; enters as anacrusis at Bar 2 beat 3)
const VIOLIN_LEAD = [
  { beat: 5.25,  dur: 0.375, midi: 74, vel: 0.74, legato: false },               // Bar 2.3 anacrusis D5
  { beat: 5.625, dur: 0.375, midi: 77, vel: 0.80, legato: true },                // F5
  { beat: 6.00,  dur: 0.95,  midi: 76, vel: 0.88, legato: true },                // Bar 3 (E7/G#) E5
  { beat: 7.00,  dur: 0.85,  midi: 74, vel: 0.84, legato: true, breath: true },  // D5 (7th of E7)
  { beat: 8.50,  dur: 0.50,  midi: 74, vel: 0.78, legato: false },               // D5 -> resolves down to C5
  { beat: 9.00,  dur: 0.85,  midi: 72, vel: 0.82, legato: true },                // Bar 4 (Am) C5
  { beat: 9.85,  dur: 0.80,  midi: 69, vel: 0.72, legato: true, breath: true },  // A4 -> general silence!
  { beat: 12.00, dur: 0.95,  midi: 72, vel: 0.92, legato: false },               // Bar 5 (F) C5 swell
  { beat: 13.00, dur: 1.05,  midi: 77, vel: 0.98, legato: true, breath: true },  // F5 romantic peak
  { beat: 14.50, dur: 0.50,  midi: 72, vel: 0.86, legato: false },               // C5
  { beat: 15.00, dur: 0.95,  midi: 77, vel: 0.96, legato: true },                // Bar 6 (Bb/D) F5
  { beat: 16.00, dur: 0.45,  midi: 74, vel: 0.90, legato: true },                // D5
  { beat: 16.50, dur: 1.35,  midi: 70, vel: 0.94, legato: true, breath: true },  // Bb4 (Neapolitan!)
  { beat: 18.00, dur: 1.25,  midi: 69, vel: 0.88, legato: false, breath: true }, // Bar 7 (Am/E) A4 (Bb->A)
  { beat: 20.00, dur: 0.85,  midi: 68, vel: 0.80, legato: false, breath: true }, // Bar 7.3 (E7) G#4 (A->G#)
  { beat: 21.50, dur: 0.85,  midi: 71, vel: 0.56, legato: false, breath: true }, // Bar 8 (E7 pp) B4
  { beat: 23.25, dur: 0.62,  midi: 68, vel: 0.46, legato: false, breath: true }, // G#4 (pp -> Bar 1 A4!)
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.168, reverbSend: 0.38,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 81, vibCents: 13,
  cutoffBase: 2550, triBlend: 0.35, stemName: 'violinLead',
});

// Tender 8-Bit Violin Harmony (Bars 5-7 Swell ONLY — subset of Violin Lead active windows)
const VIOLIN_HARMONY = [
  { beat: 12.00, dur: 0.95, midi: 69, vel: 0.72, legato: false },               // Bar 5: A4
  { beat: 13.00, dur: 1.05, midi: 72, vel: 0.78, legato: true, breath: true },  // C5
  { beat: 14.50, dur: 0.50, midi: 69, vel: 0.68, legato: false },               // A4
  { beat: 15.00, dur: 0.95, midi: 74, vel: 0.76, legato: true },                // Bar 6: D5
  { beat: 16.00, dur: 0.45, midi: 70, vel: 0.72, legato: true },                // Bb4
  { beat: 16.50, dur: 1.35, midi: 65, vel: 0.74, legato: true, breath: true },  // F4
  { beat: 18.00, dur: 1.25, midi: 64, vel: 0.68, legato: false, breath: true }, // Bar 7: E4
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.25, level: 0.084, reverbSend: 0.40,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 75, vibCents: 10,
  cutoffBase: 2050, triBlend: 0.46, stemName: 'violinHarmony',
});

// Delicate 8-Bit Triangle Celesta Starlight Accents (zero intrusion on silences)
const CHIME_NOTES = [
  { beat: 0.00,  midi: 81, vel: 0.44, pan: -0.36 }, // Bar 1: A5
  { beat: 12.00, midi: 77, vel: 0.56, pan: +0.34 }, // Bar 5: F5
  { beat: 12.06, midi: 84, vel: 0.46, pan: -0.38 }, // Bar 5: C6
  { beat: 15.00, midi: 82, vel: 0.58, pan: +0.36 }, // Bar 6: Bb5 Neapolitan glint
  { beat: 15.06, midi: 89, vel: 0.46, pan: -0.40 }, // Bar 6: F6
  { beat: 18.00, midi: 81, vel: 0.44, pan: +0.32 }, // Bar 7: A5
];

for (let pass = 0; pass < PASSES; pass++) {
  for (const c of CHIME_NOTES) {
    renderTriangleChime({
      startSec: beatToSec(c.beat, pass), midi: c.midi,
      velocity: c.vel, pan: c.pan, durSec: 1.55, reverbSend: 0.46,
    });
  }
}

// 9. BALLROOM SALON STEREO REVERB (SCHROEDER / FREEVERB WITH 18ms PRE-DELAY)
class DampedComb {
  constructor(len, feedback, damp) {
    this.buf = new Float64Array(len); this.idx = 0;
    this.feedback = feedback; this.damp1 = damp; this.damp2 = 1.0 - damp; this.store = 0;
  }
  process(input) {
    const out = this.buf[this.idx];
    this.store = out * this.damp2 + this.store * this.damp1;
    this.buf[this.idx] = input + this.store * this.feedback;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassDiffuser {
  constructor(len, feedback = 0.5) {
    this.buf = new Float64Array(len); this.idx = 0; this.feedback = feedback;
  }
  process(input) {
    const b = this.buf[this.idx];
    this.buf[this.idx] = input + b * this.feedback;
    if (++this.idx >= this.buf.length) this.idx = 0;
    return -input + b;
  }
}

function applyBallroomReverb(inL, inR, outDryL, outDryR) {
  const preDelaySamples = Math.round(0.018 * SR);
  const preBufL = new Float64Array(preDelaySamples);
  const preBufR = new Float64Array(preDelaySamples);
  let preIdx = 0;

  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const spread = 23, fb = 0.826, damp = 0.41; // lush ~2.0s gothic salon hall tail
  const combsL = combLensL.map((l) => new DampedComb(l, fb, damp));
  const combsR = combLensL.map((l) => new DampedComb(l + spread, fb, damp));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((l) => new AllpassDiffuser(l, 0.5));
  const apsR = apLensL.map((l) => new AllpassDiffuser(l + spread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 145) / SR);
  const mixL = new Float64Array(TOTAL_FRAMES);
  const mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.047;
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0, dryEnergyPass2 = 0, wetEnergyPass2 = 0;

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

// 10. MASTER BUS: WARMTH EQ, STEREO POLISH, DC BLOCK, SOFT TANH GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40), w0 = (TWO_PI * freq) / SR;
  const cosW = Math.cos(w0), t = 2 * Math.sqrt(A) * (Math.sin(w0) / 2) * Math.sqrt(2);
  const s = type === 'low' ? -1 : 1;
  const b0 = A * ((A + 1) + s * (A - 1) * cosW + t);
  const b1 = -2 * s * A * ((A - 1) + s * (A + 1) * cosW);
  const b2 = A * ((A + 1) + s * (A - 1) * cosW - t);
  const a0 = (A + 1) - s * (A - 1) * cosW + t;
  const a1 = 2 * s * ((A - 1) - s * (A + 1) * cosW);
  const a2 = (A + 1) - s * (A - 1) * cosW - t;
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 110, 1.1), lowR = createShelf('low', 110, 1.1);
const airL = createShelf('high', 7400, 0.6), airR = createShelf('high', 7400, 0.6);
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

const normGain = Math.pow(10, -1.0 / 20) / peakBefore; // -1.0 dBFS
let peakAfter = 0, sumSqL = 0, sumSqR = 0, sumDcL = 0, sumDcR = 0;
for (let i = 0; i < LOOP_FRAMES; i++) {
  const l = outL[i] * normGain, r = outR[i] * normGain;
  outL[i] = l; outR[i] = r;
  const al = Math.abs(l), ar = Math.abs(r);
  if (al > peakAfter) peakAfter = al;
  if (ar > peakAfter) peakAfter = ar;
  sumSqL += l * l; sumSqR += r * r; sumDcL += l; sumDcR += r;
}

const maxSeamDelta = Math.max(Math.abs(outL[0] - outL[LOOP_FRAMES - 1]), Math.abs(outR[0] - outR[LOOP_FRAMES - 1]));
const rmsStereo = Math.sqrt(0.5 * (sumSqL + sumSqR) / LOOP_FRAMES);
const rmsDb = 20 * Math.log10(rmsStereo);
const peakDb = 20 * Math.log10(peakAfter);
const dcL = sumDcL / LOOP_FRAMES, dcRVal = sumDcR / LOOP_FRAMES;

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

  const ditherRng = createRng(0xC81A50D);
  let off = 44;
  for (let i = 0; i < numFrames; i++) {
    const dL = (ditherRng() - ditherRng()) / 32768;
    const dR = (ditherRng() - ditherRng()) / 32768;
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, left[i] + dL)) * 32767))), off);
    buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(Math.max(-1, Math.min(1, right[i] + dR)) * 32767))), off + 2);
    off += 4;
  }
  fs.writeFileSync(filePath, buf);
  return buf.length;
}

const fileBytes = writeWav16Stereo(OUTPUT_WAV, outL, outR, SR);

// 13. BUILT-IN SOLFEGE, VOICE-LEADING & AUDIO SELF-AUDIT
function runSelfAudit() {
  const failures = [];
  const check = (cond, label) => { if (!cond) failures.push(label); return cond ? 'PASS' : 'FAIL'; };

  // A. Tuning & Periodic Rubato Verification
  const a4Freq = midiToFreq(69);
  const w0 = warpBeat(0), w12 = warpBeat(12), w24 = warpBeat(24);
  let rubatoMonotonic = true, maxRubatoMs = -Infinity, minRubatoMs = Infinity, prevW = -1;
  for (let k = 0; k <= 2400; k++) {
    const b = (k / 2400) * 24, w = warpBeat(b);
    if (w <= prevW) rubatoMonotonic = false;
    prevW = w;
    const offMs = (w - b) * BEAT_SEC * 1000;
    if (offMs > maxRubatoMs) maxRubatoMs = offMs;
    if (offMs < minRubatoMs) minRubatoMs = offMs;
  }
  const tuningOk = Math.abs(a4Freq - 432.0) < 1e-9;
  const rubatoOk = w0 === 0 && w12 === 12 && w24 === 24 && rubatoMonotonic && maxRubatoMs >= 20 && maxRubatoMs <= 36;

  // B. Parallel 5ths / 8ths Audit (Piano Bass vs Main Melody across all 8 bars + loop wrap)
  const bassAtBeat = (beat) => {
    const bar = Math.floor(((beat % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS / BAR_BEATS);
    const localBeat = ((beat % BAR_BEATS) + BAR_BEATS) % BAR_BEATS;
    const b = PIANO_BARS[bar];
    return b.bass3 && localBeat >= 2.0 ? b.bass3[0] : b.bass[0];
  };
  const mainMelody = [...PIANO_SOLO_MELODY.filter((m) => m.beat < 5.0), ...VIOLIN_LEAD].sort((a, b) => a.beat - b.beat);
  let parallel5ths = 0, parallel8ths = 0;
  for (let i = 0; i < mainMelody.length; i++) {
    const cur = mainMelody[i], nxt = mainMelody[(i + 1) % mainMelody.length];
    const b1 = bassAtBeat(cur.beat), b2 = bassAtBeat(nxt.beat);
    if ((b1 % 12) !== (b2 % 12) && cur.midi !== nxt.midi) {
      const iv1 = ((cur.midi - b1) % 12 + 12) % 12;
      const iv2 = ((nxt.midi - b2) % 12 + 12) % 12;
      if (iv1 === 7 && iv2 === 7) parallel5ths++;
      if (iv1 === 0 && iv2 === 0) parallel8ths++;
    }
  }

  // C. Neapolitan Sixth, Leading Tone (G#->A), Dominant 7th (D->C), & Dramatic Silences Audit
  const neapDoubledBassD = PIANO_BARS[5].bass.filter((m) => m % 12 === 2).length >= 2;
  const neapMediationOk = neapDoubledBassD
    && VIOLIN_LEAD.some((n) => n.beat >= 15 && n.beat < 18 && n.midi === 70)
    && VIOLIN_LEAD.some((n) => n.beat >= 18 && n.beat < 20 && n.midi === 69)
    && VIOLIN_LEAD.some((n) => n.beat >= 20 && n.beat < 21 && n.midi === 68)
    && VIOLIN_LEAD[VIOLIN_LEAD.length - 1].midi === 68
    && PIANO_SOLO_MELODY[0].midi === 69;

  const leadToneBassOk = (PIANO_BARS[2].bass[0] % 12 === 8) && (PIANO_BARS[3].bass[0] % 12 === 9);
  const leadToneMelOk = VIOLIN_LEAD[VIOLIN_LEAD.length - 1].midi === 68 && PIANO_SOLO_MELODY[0].midi === 69;
  const dom7MelOk = VIOLIN_LEAD.some((n) => n.beat === 8.50 && n.midi === 74)
    && VIOLIN_LEAD.some((n) => n.beat === 9.00 && n.midi === 72);
  const dom7PianoOk = PIANO_BARS[7].chord2.includes(62) && PIANO_BARS[0].chord2.includes(60);

  const soloOpeningClean = VIOLIN_LEAD.every((n) => n.beat >= 5.0) && CLAVECIN_SCORE.every(([beat]) => beat >= 6.0);
  const bar8ClavecinSilent = CLAVECIN_SCORE.every(([beat]) => beat < 21.0);

  const silStart = Math.round(beatToSec(11.25, 0) * SR), silEnd = Math.round(beatToSec(12.00, 0) * SR);
  let silDrySq = 0, silOutSq = 0;
  for (let i = silStart; i < silEnd; i++) {
    const idx2 = LOOP_FRAMES + i;
    silDrySq += 0.5 * (dryL[idx2] * dryL[idx2] + dryR[idx2] * dryR[idx2]);
    silOutSq += 0.5 * (outL[i] * outL[i] + outR[i] * outR[i]);
  }
  const silDryDb = 20 * Math.log10(Math.sqrt(silDrySq / (silEnd - silStart)) * normGain + 1e-12);
  const silOutDb = 20 * Math.log10(Math.sqrt(silOutSq / (silEnd - silStart)) + 1e-12);

  // D. Active-Time % per Instrument (score span + Pass 2 audio envelope windows > -45 dBFS)
  const scoreCoveragePct = (intervals) => {
    const grid = new Uint8Array(2400);
    for (const [s, d] of intervals) {
      const a = Math.max(0, Math.floor((s / LOOP_BEATS) * 2400));
      const b = Math.min(2400, Math.ceil(((s + d) / LOOP_BEATS) * 2400));
      for (let k = a; k < b; k++) grid[k] = 1;
    }
    let active = 0;
    for (let k = 0; k < 2400; k++) active += grid[k];
    return (active / 2400) * 100;
  };
  const audioActivePct = (buf, threshDb = -45) => {
    const win = Math.round(0.020 * SR), thresh = Math.pow(10, threshDb / 20);
    let total = 0, active = 0;
    for (let i = 0; i + win <= LOOP_FRAMES; i += win) {
      let sq = 0;
      for (let j = 0; j < win; j++) sq += buf[i + j] * buf[i + j];
      if (Math.sqrt(sq / win) * normGain > thresh) active++;
      total++;
    }
    return (active / total) * 100;
  };

  const violinUnionBuf = new Float64Array(LOOP_FRAMES);
  for (let i = 0; i < LOOP_FRAMES; i++) violinUnionBuf[i] = stemBuf.violinLead[i] + stemBuf.violinHarmony[i];

  const violinScorePct = scoreCoveragePct([
    ...VIOLIN_LEAD.map((n) => [n.beat, n.dur]),
    ...VIOLIN_HARMONY.map((n) => [n.beat, n.dur]),
  ]);
  const clavecinScorePct = scoreCoveragePct(CLAVECIN_SCORE.map(([b, d]) => [b, d]));
  const violinAudioPct = audioActivePct(violinUnionBuf);
  const clavecinAudioPct = audioActivePct(stemBuf.clavecin);
  const pianoAudioPct = audioActivePct(stemBuf.piano);
  const chimeAudioPct = audioActivePct(stemBuf.chime);

  const stemDb = (name) => {
    const buf = stemBuf[name];
    let sumSq = 0;
    for (let i = 0; i < LOOP_FRAMES; i++) sumSq += buf[i] * buf[i];
    const rms = Math.sqrt(sumSq / LOOP_FRAMES) * normGain;
    return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
  };
  const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
  const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

  console.log('=== 03D: Nocturne de Chopin Vampire — Solfege & Audio Self-Audit ===');
  console.log(`Output WAV      : ${OUTPUT_WAV}`);
  console.log(`File / Format   : ${fileBytes.toLocaleString()} bytes | ${SR} Hz 16-bit PCM Stereo`);
  console.log(`Frames / Dur    : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s [${check(LOOP_FRAMES === 661500, 'exact 661500 frames')}]`);
  console.log(`Tuning A4       : ${a4Freq.toFixed(3)} Hz [${check(tuningOk, 'A4 = 432.0 Hz')}]`);
  console.log(`Rubato Lock     : w(0)=${w0}, w(12)=${w12}, w(24)=${w24}, range=[${minRubatoMs.toFixed(1)}..+${maxRubatoMs.toFixed(1)} ms], mono=${rubatoMonotonic} [${check(rubatoOk, 'periodic rubato')}]`);
  console.log(`Counterpoint    : Parallel 5ths=${parallel5ths}, Parallel 8ths=${parallel8ths} [${check(parallel5ths === 0 && parallel8ths === 0, 'zero parallel 5ths/8ths')}]`);
  console.log(`Neapolitan bII6 : Doubled D=${neapDoubledBassD}, Bb4->A4->G#4->A4=${neapMediationOk} [${check(neapMediationOk, 'Neapolitan voice-leading')}]`);
  console.log(`Resolutions     : G#->A (Bass=${leadToneBassOk}, Mel=${leadToneMelOk}), 7th D->C (Mel=${dom7MelOk}, Piano=${dom7PianoOk}) [${check(leadToneBassOk && leadToneMelOk && dom7MelOk && dom7PianoOk, 'resolutions')}]`);
  console.log(`Silences        : SoloBars1-2=${soloOpeningClean}, Bar8NoClav=${bar8ClavecinSilent}, Bar4Breath Dry=${silDryDb.toFixed(1)} dB / Hall=${silOutDb.toFixed(1)} dB [${check(soloOpeningClean && bar8ClavecinSilent && silDryDb < -36, 'dramatic silences')}]`);
  console.log(`Active Time (%) : Piano=${pianoAudioPct.toFixed(1)}%, Violin=${violinScorePct.toFixed(1)}% score / ${violinAudioPct.toFixed(1)}% audio [${check(violinScorePct <= 65 && violinAudioPct <= 65, 'Violin <= 65%')}], Clavecin=${clavecinScorePct.toFixed(1)}% score / ${clavecinAudioPct.toFixed(1)}% audio [${check(clavecinScorePct <= 40 && clavecinAudioPct <= 40, 'Clavecin <= 40%')}], Chime=${chimeAudioPct.toFixed(1)}%`);
  console.log(`Peak / RMS      : Peak=${peakDb.toFixed(2)} dBFS [${check(Math.abs(peakDb + 1.0) < 0.05, 'peak -1.0 dBFS')}], Stereo RMS=${rmsDb.toFixed(2)} dBFS [${check(rmsDb >= -17.0 && rmsDb <= -13.0, 'RMS -17..-13 dBFS')}]`);
  console.log(`Dry / Wet RMS   : Dry=${dryDb.toFixed(1)} dB, Hall Reverb=${wetDb.toFixed(1)} dB`);
  console.log(`Stems (mono)    : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
  console.log(`DC / NaN / Seam : DC=(${dcL.toExponential(2)}, ${dcRVal.toExponential(2)}) [${check(Math.abs(dcL) < 0.001 && Math.abs(dcRVal) < 0.001, 'DC < 0.001')}], NaN=${hasBadValues ? 'FAIL' : '0'} [${check(!hasBadValues, '0 NaN/Inf')}], SeamMax=${maxSeamDelta.toFixed(6)} [${check(maxSeamDelta < 0.015, 'seam < 0.015')}]`);

  if (failures.length > 0) throw new Error(`Self-audit FAILED: ${failures.join(', ')}`);
  console.log('ALL SOLFEGE & AUDIO AUDIT CHECKS PASSED!');
}

runSelfAudit();
