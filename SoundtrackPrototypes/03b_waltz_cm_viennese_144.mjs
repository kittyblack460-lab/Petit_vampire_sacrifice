#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #03B: "Danse Macabre de Minuit"
 * Fast Viennese Gothic 3/4 Waltz: Piano + Clavecin + 8-Bit PWM Violin + Triangle Celesta
 * Key: C Harmonic Minor (C, D, Eb, F, G, Ab, B) | A4 = 440 Hz | 144 BPM | 3/4 | 12 bars = 15.000000 s
 * Architecture: 4+4+4 (Theme A + Rests | Baroque Trio Contrast w/ 2-bar Violin Rest | Hemiola Climax + Dramatic Pause)
 * Format: 44100 Hz, 16-bit PCM Stereo WAV, exactly 661,500 frames (pure Node.js, zero deps).
 * Seamless loop: renders 2 consecutive passes (30.000s = 1,323,000 frames) continuously through
 * all synths, tight ballroom reverb (~1.35s), and master bus, then extracts Pass 2 [661500 .. 1323000).
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '03b_waltz_cm_viennese_144.wav');

// 1. GLOBAL TIMING & LOOP CONSTANTS
const SR = 44100;
const BPM = 144;
const BEAT_SEC = 60 / BPM;             // 0.4166667 s
const BAR_BEATS = 3;                   // 3/4 Viennese waltz time
const BAR_SEC = BEAT_SEC * BAR_BEATS;  // 1.250000 s
const NUM_BARS = 12;
const LOOP_BEATS = NUM_BARS * BAR_BEATS; // 36 beats
const LOOP_SEC = NUM_BARS * BAR_SEC;     // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;     // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
if (LOOP_FRAMES !== 661500) throw new Error(`Expected 661500 frames, got ${LOOP_FRAMES}`);

// 2. UTILITIES & MIX BUSES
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

// 3. INSTRUMENT 1: GOTHIC ROMANTIC PIANO (CRISP STACCATO DAMPER PRECISION)
function renderPianoNote({ startSec, durSec, midi, velocity = 0.72, sustainTail = 0.22, seed = 1, reverbSend = 0.19 }) {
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
  const brightExp = 1.58 - 0.52 * velocity;

  for (let n = 1; n <= maxHarmonics; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const strikeColor = 0.74 + 0.26 * Math.abs(Math.sin((Math.PI * n) / 7.2));
    const warmBoost = n === 1 ? 1.24 : n === 2 ? 1.08 : 1.0;
    const amp = (warmBoost * strikeColor) / Math.pow(n, brightExp);
    const pitchScale = Math.pow(220 / Math.max(45, f0), 0.36);
    const tauFast = (0.38 * pitchScale) / Math.pow(n, 0.92);
    const tauSlow = (2.15 * pitchScale) / Math.pow(n, 1.22);
    const detuneHz = n * f0 * (0.00050 * (1 + 0.14 * (n % 3)));
    partials.push({
      w1: (TWO_PI * fn) / SR, w2: (TWO_PI * (fn + detuneHz)) / SR, amp,
      decayFast: Math.exp(-1 / (tauFast * SR)), decaySlow: Math.exp(-1 / (tauSlow * SR)),
      p1: rng() * 0.25, p2: rng() * 0.45 + 0.3, envFast: 0.58, envSlow: 0.42,
    });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.35 * Math.pow(velocity, 1.26)) / Math.max(1.0, normSum * 0.50);

  const hammerFrames = Math.round(0.019 * SR);
  const thumpW = (TWO_PI * (125 + Math.min(165, f0 * 0.42))) / SR;
  let hammerLp = 0;
  const lpAlpha = 0.16 + 0.18 * velocity;
  const attackFrames = Math.max(1, Math.round((0.003 + 0.003 * (1 - velocity)) * SR));
  const relDecay = Math.exp(-1 / (Math.max(0.022, sustainTail * 0.24) * SR));
  let releaseEnv = 1.0;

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
      const feltEnv = Math.sin(Math.PI * u) * Math.exp(-u * 4.8);
      hammerLp += lpAlpha * ((rng() * 2 - 1) - hammerLp);
      const thump = Math.sin(i * thumpW) * Math.exp(-u * 6.0);
      sample += (hammerLp * 0.21 + thump * 0.17) * feltEnv * (0.45 + 0.55 * velocity);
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

// 4. INSTRUMENT 2: ORNATE BAROQUE CLAVECIN (HARPSICHORD — 8' + 4' STOPS)
function renderClavecinNote({ startSec, durSec, midi, velocity = 0.72, seed = 100, reverbSend = 0.19 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const holdFrames = Math.max(1, Math.round(durSec * SR));
  const totalLen = holdFrames + Math.round(0.065 * SR);
  if (startFrame >= TOTAL_FRAMES || startFrame + totalLen <= 0) return;

  const rng = createRng(seed);
  const pan = Math.max(0.14, Math.min(0.54, 0.32 + ((midi - 72) / 36) * 0.18));
  const [gL, gR] = panGains(pan);

  const partials = [];
  const pluckPos = 0.138;
  const B = 0.00018;

  for (let n = 1; n <= 16; n++) {
    const fn = n * f0 * Math.sqrt(1 + B * n * n);
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * pluckPos));
    const amp = (0.38 + 0.62 * comb) / Math.pow(n, 0.84);
    const tau = (0.86 * Math.pow(440 / Math.max(110, f0), 0.35)) / Math.pow(n, 0.78);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / (tau * SR)), phase: rng() * 0.2, env: 1.0 });
  }

  const f4 = f0 * 2.0007;
  for (let n = 1; n <= 7; n++) {
    const fn = n * f4;
    if (fn >= SR * 0.42) break;
    const comb = Math.abs(Math.sin(Math.PI * n * 0.17));
    const amp = 0.24 * (0.42 + 0.58 * comb) / Math.pow(n, 0.90);
    partials.push({ w: (TWO_PI * fn) / SR, amp, decay: Math.exp(-1 / ((0.46 / Math.pow(n, 0.86)) * SR)), phase: rng() * 0.3 + 0.1, env: 1.0 });
  }

  let normSum = 0;
  for (const p of partials) normSum += p.amp;
  const gain = (0.275 * (0.68 + 0.32 * velocity)) / Math.max(1.0, normSum * 0.36);

  const quillFrames = Math.round(0.005 * SR);
  const jackFrames = Math.round(0.004 * SR);
  const attackFrames = Math.max(1, Math.round(0.0014 * SR));
  const relDecay = Math.exp(-1 / (0.015 * SR));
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
      sample += (qBp1 - qBp2) * 0.76 * Math.sin(Math.PI * u) * Math.exp(-u * 3.4);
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
    lpStore += 0.65 * (hp - lpStore);
    addStereoSample(idx, lpStore * gL, lpStore * gR, reverbSend, 'clavecin');
  }
}

// 5. INSTRUMENT 3: 8-BIT CHIPTUNE EXPRESSIVE PWM VIOLIN (AGILE 144 BPM ARTICULATION)
function renderChiptuneViolinTrack({
  notes, pan = -0.22, level = 0.215, reverbSend = 0.27,
  pwmRateCyclesPerLoop = 3, vibRateCyclesPerLoop = 87, vibCents = 11,
  cutoffBase = 2850, triBlend = 0.32, stemName = 'violinLead',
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

  let phase = 0, noteIdx = 0, active = null, noteAge = 0, env = 0, svfLow = 0, svfBand = 0;
  let currentFreq = timeline.length > 0 ? timeline[0].freq : 440;
  const pwmOmega = (TWO_PI * pwmRateCyclesPerLoop) / LOOP_FRAMES;
  const vibOmega = (TWO_PI * vibRateCyclesPerLoop) / LOOP_FRAMES;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    while (noteIdx < timeline.length && i >= timeline[noteIdx].startFrame) {
      const nextNote = timeline[noteIdx];
      const wasSilent = !active || env < 0.008;
      if (wasSilent || !nextNote.legato) {
        currentFreq = nextNote.freq;
        if (wasSilent) phase = 0; // exact phase reset on bow re-articulation for seamless loop wrap
      }
      active = nextNote; noteAge = 0; noteIdx++;
    }

    const inNote = active !== null && i < active.endFrame;
    const noteLen = active ? Math.max(1, active.endFrame - active.startFrame) : 1;

    if (inNote) {
      currentFreq += (active.freq - currentFreq) * (active.legato ? 0.0032 : 0.024);
      const atkSamples = (active.legato ? 0.018 : 0.032) * SR;
      const tailFadeSamples = (active.breath ? 0.036 : 0.018) * SR;
      const remain = active.endFrame - i;

      let targetEnv = active.vel;
      if (noteLen > 0.36 * SR) targetEnv *= 0.88 + 0.16 * Math.sin(Math.PI * Math.min(1, noteAge / noteLen));
      if (noteAge < atkSamples) { const u = noteAge / atkSamples; targetEnv *= u * u * (3 - 2 * u); }
      if (remain < tailFadeSamples) targetEnv *= Math.max(0, remain / tailFadeSamples);

      env += (targetEnv - env) * (targetEnv > env ? 0.0095 : 0.0072);
      noteAge++;
    } else {
      env *= 0.9958; // crisp Viennese bow lift so rests & pauses breathe cleanly
      if (env < 1e-6) { env = 0; svfLow *= 0.985; svfBand *= 0.985; continue; }
    }

    const vibDelay = Math.max(0, Math.min(1, (noteAge - 0.10 * SR) / (0.14 * SR)));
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

    const cutoff = Math.min(SR * 0.34, cutoffBase + env * 1200);
    const f = 2 * Math.sin((Math.PI * cutoff) / SR);
    svfBand += f * (rawOsc - svfLow - 0.85 * svfBand);
    svfLow += f * svfBand;

    const out = svfLow * env * level;
    addStereoSample(i, out * gL, out * gR, reverbSend, stemName);
  }
}

// 6. INSTRUMENT 4: DELICATE 8-BIT TRIANGLE CELESTA / NOCTURNAL CHIME
function renderTriangleChime({ startSec, midi, velocity = 0.50, pan = 0.0, durSec = 0.88, reverbSend = 0.34 }) {
  const f0 = midiToFreq(midi);
  const startFrame = Math.round(startSec * SR);
  const totalLen = Math.round(durSec * SR);
  if (startFrame >= TOTAL_FRAMES) return;

  const [gL, gR] = panGains(pan);
  const dt = f0 / SR;
  const w2 = (TWO_PI * f0 * 2.0) / SR;
  const w3 = (TWO_PI * f0 * 3.004) / SR;
  let ph = 0, ph2 = 0, ph3 = 0, e1 = 1.0, e2 = 1.0, e3 = 1.0;
  const d1 = Math.exp(-1 / (0.32 * SR)), d2 = Math.exp(-1 / (0.16 * SR)), d3 = Math.exp(-1 / (0.09 * SR));
  const atkFrames = Math.max(1, Math.round(0.003 * SR));
  const gain = 0.195 * velocity;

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

// 7. MUSICAL SCORE — "DANSE MACABRE DE MINUIT" (C HARMONIC MINOR, 144 BPM, 12 BARS = 36 BEATS)
// Section A (Bars 1-4):  Cm | Fm/C | G7/B | Cm
// Section B (Bars 5-8):  AbMaj7 | Fm6 | Ddim7 | G7 (Half Cadence + breath) [Violin rests Bars 5-6!]
// Section C (Bars 9-12): Cm/G | Ab -> Ddim7/F (Hemiola!) | G7 (Hemiola!) | G7 [beat 2 SILENCE!] -> B4 pickup

// 7A. Piano Accompaniment (Crisp Staccato Viennese 3/4 + Classical 3/2 Hemiola + Dramatic Pause)
const PIANO_EVENTS = [
  { beat: 0,  len: 3, chordName: 'Cm',      bass: [36, 48], chord: [51, 55, 60], style: 'waltz',    dyn: 0.90 },
  { beat: 3,  len: 3, chordName: 'Fm/C',    bass: [36, 48], chord: [53, 56, 60], style: 'waltz',    dyn: 0.94 },
  { beat: 6,  len: 3, chordName: 'G7/B',    bass: [35, 47], chord: [53, 55, 62], style: 'waltz',    dyn: 0.96 },
  { beat: 9,  len: 3, chordName: 'Cm',      bass: [36, 48], chord: [51, 55, 60], style: 'waltzEnd', dyn: 0.88 },
  { beat: 12, len: 3, chordName: 'AbMaj7',  bass: [32, 44], chord: [51, 55, 60], style: 'waltz',    dyn: 0.94 },
  { beat: 15, len: 3, chordName: 'Fm6',     bass: [29, 41], chord: [50, 56, 60], style: 'waltz',    dyn: 0.94 },
  { beat: 18, len: 3, chordName: 'Ddim7',   bass: [38, 50], chord: [53, 56, 59], style: 'waltz',    dyn: 0.98 },
  { beat: 21, len: 3, chordName: 'G7',      bass: [31, 43], chord: [53, 55, 59], style: 'halfCad',  dyn: 1.00 },
  { beat: 24, len: 3, chordName: 'Cm/G',    bass: [31, 43], chord: [51, 55, 60], style: 'waltz',    dyn: 1.02 },
  { beat: 27, len: 2, chordName: 'Ab',      bass: [32, 44], chord: [51, 56, 60], style: 'hemiola',  dyn: 1.04 },
  { beat: 29, len: 2, chordName: 'Ddim7/F', bass: [29, 41], chord: [50, 56, 59], style: 'hemiola',  dyn: 1.06 },
  { beat: 31, len: 2, chordName: 'G7',      bass: [31, 43], chord: [50, 53, 59], style: 'hemiola',  dyn: 1.08 },
  { beat: 33, len: 3, chordName: 'G7',      bass: [31, 43], chord: [50, 53, 55, 59], style: 'cadPause', dyn: 1.04 },
];

const pianoAuditNotes = [];
for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  PIANO_EVENTS.forEach((ev, evIdx) => {
    const evStart = passStart + ev.beat * BEAT_SEC;
    const dyn = ev.dyn;
    const bassDurBeats = ev.style === 'cadPause' ? 0.42 : ev.style === 'hemiola' ? 0.68 : 0.74;
    const bassTailSec = ev.style === 'cadPause' ? 0.085 : 0.24;

    ev.bass.forEach((midi, idx) => {
      const subTrim = midi <= 32 ? 0.80 : 1.0;
      renderPianoNote({
        startSec: evStart + idx * 0.006, durSec: BEAT_SEC * bassDurBeats, midi,
        velocity: Math.min(0.94, (idx === 0 ? 0.80 : 0.70) * dyn * subTrim),
        sustainTail: bassTailSec, seed: 1000 + evIdx * 31 + idx,
        reverbSend: ev.style === 'cadPause' ? 0.15 : 0.18,
      });
      if (pass === 0) pianoAuditNotes.push({ beat: ev.beat, dur: bassDurBeats, midi, role: 'bass' });
    });

    if (ev.style === 'cadPause') {
      ev.chord.forEach((midi, idx) => {
        renderPianoNote({
          startSec: evStart + 0.008 + idx * 0.010, durSec: BEAT_SEC * 0.40, midi,
          velocity: Math.min(0.90, 0.74 * dyn), sustainTail: 0.08,
          seed: 2000 + evIdx * 47 + idx, reverbSend: 0.16,
        });
        if (pass === 0) pianoAuditNotes.push({ beat: ev.beat, dur: 0.40, midi, role: 'chord' });
      });
      return;
    }

    // Beat +1: Crisp staccato "pah!" with audible silent air
    ev.chord.forEach((midi, idx) => {
      const topAccent = idx === ev.chord.length - 1 ? 1.08 : 0.94;
      const stacDur = ev.style === 'hemiola' ? 0.30 : 0.28;
      renderPianoNote({
        startSec: evStart + BEAT_SEC + 0.003 + idx * 0.008, durSec: BEAT_SEC * stacDur, midi,
        velocity: Math.min(0.90, (ev.style === 'hemiola' ? 0.72 : 0.66) * dyn * topAccent),
        sustainTail: 0.11, seed: 2100 + evIdx * 47 + idx, reverbSend: 0.20,
      });
      if (pass === 0) pianoAuditNotes.push({ beat: ev.beat + 1, dur: stacDur, midi, role: 'chord' });
    });

    // Beat +2: Second crisp staccato "pah!" (omitted on 2-beat hemiola & Bar 8 Half Cadence rest)
    if (ev.style === 'waltz' || ev.style === 'waltzEnd') {
      const velScale = ev.style === 'waltzEnd' ? 0.44 : 0.54;
      ev.chord.forEach((midi, idx) => {
        const topAccent = idx === ev.chord.length - 1 ? 1.06 : 0.92;
        renderPianoNote({
          startSec: evStart + BEAT_SEC * 2.0 + idx * 0.006, durSec: BEAT_SEC * 0.24, midi,
          velocity: Math.min(0.86, velScale * dyn * topAccent),
          sustainTail: 0.10, seed: 3100 + evIdx * 53 + idx, reverbSend: 0.20,
        });
        if (pass === 0) pianoAuditNotes.push({ beat: ev.beat + 2, dur: 0.24, midi, role: 'chord' });
      });
    }
  });
}

// 7B. Baroque Clavecin Score: [beat, dur, midi, vel]
const CLAVECIN_SCORE = [
  // Bars 1-3: light weak-beat punctuations only (beats 2 & 3)
  [1.00, 0.28, 63, 0.64], [1.03, 0.26, 67, 0.68], [1.06, 0.24, 72, 0.72], [2.00, 0.26, 67, 0.58], [2.50, 0.24, 72, 0.62],
  [4.00, 0.28, 65, 0.66], [4.03, 0.26, 68, 0.70], [4.06, 0.24, 72, 0.74], [5.00, 0.26, 68, 0.62], [5.50, 0.24, 65, 0.58],
  [7.00, 0.28, 65, 0.68], [7.03, 0.26, 67, 0.70], [7.06, 0.24, 74, 0.74], [8.00, 0.28, 71, 0.68], [8.50, 0.24, 74, 0.64],
  // Bar 4: delicate baroque mordent echo on beat 2 during Violin rest (beat 3 clear)
  [10.00, 0.14, 72, 0.72], [10.15, 0.14, 71, 0.62], [10.30, 0.34, 72, 0.76], [10.75, 0.24, 67, 0.64],
  // Bars 5-6 (BAROQUE TRIO CONTRAST — Violin SILENT! Clavecin + Piano crystal-clear duet)
  [12.00, 0.15, 72, 0.86], [12.15, 0.15, 71, 0.72], [12.30, 0.42, 72, 0.88],
  [13.00, 0.26, 75, 0.84], [13.25, 0.26, 79, 0.88], [13.50, 0.26, 84, 0.92], [13.75, 0.26, 79, 0.82],
  [14.00, 0.28, 75, 0.84], [14.35, 0.26, 72, 0.76],
  [15.00, 0.34, 74, 0.86], [15.04, 0.32, 77, 0.84], [15.50, 0.26, 80, 0.90],
  [16.00, 0.26, 84, 0.92], [16.25, 0.26, 80, 0.84], [16.50, 0.26, 77, 0.82], [16.75, 0.26, 74, 0.78],
  [17.00, 0.28, 72, 0.82], [17.35, 0.26, 68, 0.76],
  // Bar 7 (Ddim7 beats 1-2; beat 3 clears for Violin pickup) & Bar 8 (G7 Half Cadence; beat 3 SILENT)
  [18.00, 0.30, 68, 0.78], [18.03, 0.28, 71, 0.82], [18.06, 0.26, 74, 0.86], [19.00, 0.26, 77, 0.82], [19.50, 0.24, 74, 0.74],
  [21.00, 0.34, 67, 0.82], [21.03, 0.32, 71, 0.84], [21.06, 0.30, 74, 0.86], [21.09, 0.28, 77, 0.84], [22.00, 0.26, 74, 0.72],
  // Bar 9 (Cm/G weak-beat sparkle)
  [25.00, 0.26, 67, 0.74], [25.03, 0.24, 72, 0.78], [25.06, 0.22, 75, 0.80], [26.00, 0.26, 72, 0.72], [26.50, 0.24, 75, 0.76],
  // Bars 10-11 (CLASSICAL HEMIOLA: three 2-beat accents 27-28 | 29-30 | 31-32!)
  [27.00, 0.34, 68, 0.86], [27.03, 0.32, 72, 0.88], [27.06, 0.30, 75, 0.90], [28.00, 0.24, 80, 0.76],
  [29.00, 0.34, 68, 0.88], [29.03, 0.32, 71, 0.90], [29.06, 0.30, 74, 0.92], [30.00, 0.24, 77, 0.78],
  [31.00, 0.34, 67, 0.90], [31.03, 0.32, 71, 0.92], [31.06, 0.30, 74, 0.94], [32.00, 0.24, 79, 0.80],
  // Bar 12 (G7 beat 1 crisp hit; beat 2 DRAMATIC SILENCE, beat 3 solo Violin B4 pickup)
  [33.00, 0.34, 67, 0.86], [33.04, 0.32, 71, 0.88], [33.08, 0.30, 74, 0.90], [33.12, 0.28, 79, 0.88],
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  CLAVECIN_SCORE.forEach(([beat, dur, midi, vel], idx) => {
    renderClavecinNote({
      startSec: passStart + beat * BEAT_SEC, durSec: dur * BEAT_SEC, midi,
      velocity: vel, seed: 5000 + idx * 17, reverbSend: beat >= 33 ? 0.15 : 0.19,
    });
  });
}

// 7C. 8-Bit Chiptune Expressive PWM Violin (Main Theme — 0 parallel 5ths/8ths, B->C & F->Eb resolved!)
const VIOLIN_LEAD = [
  // Bar 1 (Cm) & Bar 2 (Fm/C + crisp rest on beat 3)
  { beat: 0.00,  dur: 0.95, midi: 72, vel: 0.88, legato: false }, // C5 (resolves B4 pickup!)
  { beat: 1.00,  dur: 0.50, midi: 75, vel: 0.84, legato: true },  // Eb5
  { beat: 1.50,  dur: 0.50, midi: 79, vel: 0.90, legato: true },  // G5
  { beat: 2.00,  dur: 0.50, midi: 80, vel: 0.94, legato: true },  // Ab5
  { beat: 2.50,  dur: 0.48, midi: 79, vel: 0.86, legato: true },  // G5
  { beat: 3.00,  dur: 0.95, midi: 80, vel: 0.94, legato: true },  // Ab5
  { beat: 4.00,  dur: 0.82, midi: 77, vel: 0.84, legato: true, breath: true }, // F5 -> REST beat 5!
  // Bar 3 (G7/B: F5 7th -> Eb5) & Bar 4 (Cm + crisp rest on beats 2-3)
  { beat: 6.00,  dur: 0.95, midi: 79, vel: 0.92, legato: false }, // G5
  { beat: 7.00,  dur: 0.50, midi: 74, vel: 0.84, legato: true },  // D5
  { beat: 7.50,  dur: 0.50, midi: 79, vel: 0.92, legato: true },  // G5
  { beat: 8.00,  dur: 0.94, midi: 77, vel: 0.94, legato: true },  // F5 (7th -> resolves down to Eb5!)
  { beat: 9.00,  dur: 0.50, midi: 75, vel: 0.88, legato: true },  // Eb5 (resolves F5!)
  { beat: 9.50,  dur: 0.42, midi: 72, vel: 0.82, legato: true, breath: true }, // C5 -> REST beats 10-11!
  // === BARS 5-6 (beats 12.0-18.0): VIOLIN COMPLETELY SILENT (Baroque Trio Contrast!) ===
  // Bar 7 (Ddim7: dramatic pickup on beat 3!) & Bar 8 (G7 Half Cadence + clean rest on beat 3)
  { beat: 20.00, dur: 0.50, midi: 77, vel: 0.90, legato: false }, // F5 pickup
  { beat: 20.50, dur: 0.48, midi: 80, vel: 0.96, legato: true },  // Ab5
  { beat: 21.00, dur: 0.95, midi: 79, vel: 0.96, legato: true },  // G5
  { beat: 22.00, dur: 0.76, midi: 77, vel: 0.88, legato: true, breath: true }, // F5 (7th -> Eb5!) + REST beat 23!
  // Bar 9 (Cm/G Climax launch)
  { beat: 24.00, dur: 0.95, midi: 75, vel: 0.92, legato: false }, // Eb5 (resolves Bar 8 F5!)
  { beat: 25.00, dur: 0.50, midi: 79, vel: 0.94, legato: true },  // G5
  { beat: 25.50, dur: 0.50, midi: 75, vel: 0.88, legato: true },  // Eb5
  { beat: 26.00, dur: 0.90, midi: 79, vel: 0.96, legato: true, breath: true }, // G5 -> C6 climax!
  // Bars 10-11 (CLASSICAL HEMIOLA: 27-28 | 29-30 | 31-32!)
  { beat: 27.00, dur: 0.95, midi: 84, vel: 1.00, legato: false }, // C6 apex!
  { beat: 28.00, dur: 0.76, midi: 80, vel: 0.90, legato: true, breath: true }, // Ab5
  { beat: 29.00, dur: 0.95, midi: 80, vel: 0.98, legato: false }, // Ab5 (Hemiola 2 accent!)
  { beat: 30.00, dur: 0.76, midi: 74, vel: 0.88, legato: true, breath: true }, // D5 gothic tritone drop
  { beat: 31.00, dur: 0.95, midi: 79, vel: 0.98, legato: false }, // G5 (Hemiola 3 accent!)
  { beat: 32.00, dur: 0.76, midi: 74, vel: 0.90, legato: true, breath: true }, // D5
  // Bar 12 (G7): beat 1 crisp tutti hit -> BEAT 2 DRAMATIC SILENCE -> beat 3 crisp B4 leading-tone pickup!
  { beat: 33.00, dur: 0.48, midi: 79, vel: 0.96, legato: false, breath: true }, // G5 sharp cut!
  { beat: 35.00, dur: 0.76, midi: 71, vel: 0.94, legato: false, breath: true }, // B4 pickup -> C5!
];

renderChiptuneViolinTrack({
  notes: VIOLIN_LEAD, pan: -0.22, level: 0.215, reverbSend: 0.27,
  pwmRateCyclesPerLoop: 3, vibRateCyclesPerLoop: 87, vibCents: 11,
  cutoffBase: 2850, triBlend: 0.32, stemName: 'violinLead',
});

// 7D. Subtle 8-Bit Strings Harmony (Climax Bars 9-12.1 only) & Nocturnal Celesta Chimes
const VIOLIN_HARMONY = [
  { beat: 24.00, dur: 0.95, midi: 72, vel: 0.74, legato: false },
  { beat: 25.00, dur: 0.95, midi: 75, vel: 0.76, legato: true },
  { beat: 26.00, dur: 0.86, midi: 75, vel: 0.74, legato: true, breath: true },
  { beat: 27.00, dur: 0.92, midi: 75, vel: 0.80, legato: false },
  { beat: 28.00, dur: 0.72, midi: 72, vel: 0.74, legato: true, breath: true },
  { beat: 29.00, dur: 0.92, midi: 74, vel: 0.82, legato: false },
  { beat: 30.00, dur: 0.72, midi: 68, vel: 0.76, legato: true, breath: true },
  { beat: 31.00, dur: 0.92, midi: 74, vel: 0.84, legato: false },
  { beat: 32.00, dur: 0.72, midi: 67, vel: 0.76, legato: true, breath: true },
  { beat: 33.00, dur: 0.46, midi: 74, vel: 0.82, legato: false, breath: true },
];

renderChiptuneViolinTrack({
  notes: VIOLIN_HARMONY, pan: +0.26, level: 0.095, reverbSend: 0.28,
  pwmRateCyclesPerLoop: 2, vibRateCyclesPerLoop: 78, vibCents: 9,
  cutoffBase: 2150, triBlend: 0.46, stemName: 'violinHarmony',
});

const CHIME_NOTES = [
  { beat: 0.00,  midi: 84, vel: 0.56, pan: -0.38 }, { beat: 0.05,  midi: 91, vel: 0.46, pan: +0.40 },
  { beat: 12.00, midi: 80, vel: 0.54, pan: +0.36 }, { beat: 12.05, midi: 87, vel: 0.46, pan: -0.40 },
  { beat: 24.00, midi: 79, vel: 0.52, pan: -0.36 }, { beat: 24.05, midi: 84, vel: 0.54, pan: +0.38 },
  { beat: 27.00, midi: 92, vel: 0.48, pan: -0.42 }, { beat: 29.00, midi: 89, vel: 0.48, pan: +0.42 },
  { beat: 31.00, midi: 91, vel: 0.52, pan: -0.38 },
];

for (let pass = 0; pass < PASSES; pass++) {
  const passStart = pass * LOOP_SEC;
  for (const c of CHIME_NOTES) {
    renderTriangleChime({ startSec: passStart + c.beat * BEAT_SEC, midi: c.midi, velocity: c.vel, pan: c.pan });
  }
}

// 8. TIGHT BALLROOM HALL STEREO REVERB (~1.35s RT60 FOR 144 BPM CLARITY)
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
  const preDelaySamples = Math.round(0.015 * SR);
  const preBufL = new Float64Array(preDelaySamples);
  const preBufR = new Float64Array(preDelaySamples);
  let preIdx = 0;

  const combLensL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const stereoSpread = 23;
  const combFeedback = 0.755; // tighter ~1.35s ballroom hall tail for 144 BPM clarity
  const combDamp = 0.44;
  const combsL = combLensL.map((len) => new DampedComb(len, combFeedback, combDamp));
  const combsR = combLensL.map((len) => new DampedComb(len + stereoSpread, combFeedback, combDamp));
  const apLensL = [556, 441, 341, 225];
  const apsL = apLensL.map((len) => new AllpassDiffuser(len, 0.5));
  const apsR = apLensL.map((len) => new AllpassDiffuser(len + stereoSpread, 0.5));

  const hpCoeff = Math.exp((-TWO_PI * 175) / SR);
  let hpXL = 0, hpYL = 0, hpXR = 0, hpYR = 0;
  const mixL = new Float64Array(TOTAL_FRAMES);
  const mixR = new Float64Array(TOTAL_FRAMES);
  const wetGain = 0.044;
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

// 9. MASTER BUS: SUBTLE WARMTH EQ, STEREO POLISH, DC BLOCK, TRANSPARENT GLUE
function createShelf(type, freq, gainDb) {
  const A = Math.pow(10, gainDb / 40);
  const w0 = (TWO_PI * freq) / SR, cosW = Math.cos(w0), sinW = Math.sin(w0);
  const twoSqrtAAlpha = 2 * Math.sqrt(A) * (sinW / 2) * Math.sqrt(2);
  let b0, b1, b2, a0, a1, a2;
  if (type === 'low') {
    b0 = A * ((A + 1) - (A - 1) * cosW + twoSqrtAAlpha);
    b1 = 2 * A * ((A - 1) - (A + 1) * cosW);
    b2 = A * ((A + 1) - (A - 1) * cosW - twoSqrtAAlpha);
    a0 = (A + 1) + (A - 1) * cosW + twoSqrtAAlpha;
    a1 = -2 * ((A - 1) + (A + 1) * cosW);
    a2 = (A + 1) + (A - 1) * cosW - twoSqrtAAlpha;
  } else {
    b0 = A * ((A + 1) + (A - 1) * cosW + twoSqrtAAlpha);
    b1 = -2 * A * ((A - 1) + (A + 1) * cosW);
    b2 = A * ((A + 1) + (A - 1) * cosW - twoSqrtAAlpha);
    a0 = (A + 1) - (A - 1) * cosW + twoSqrtAAlpha;
    a1 = 2 * ((A - 1) - (A + 1) * cosW);
    a2 = (A + 1) - (A - 1) * cosW - twoSqrtAAlpha;
  }
  return { b0: b0 / a0, b1: b1 / a0, b2: b2 / a0, a1: a1 / a0, a2: a2 / a0, x1: 0, x2: 0, y1: 0, y2: 0 };
}

function processBiquad(bq, x) {
  const y = bq.b0 * x + bq.b1 * bq.x1 + bq.b2 * bq.x2 - bq.a1 * bq.y1 - bq.a2 * bq.y2;
  bq.x2 = bq.x1; bq.x1 = x; bq.y2 = bq.y1; bq.y1 = y;
  return y;
}

const { mixL: mixedL, mixR: mixedR, dryEnergyPass2, wetEnergyPass2 } = applyBallroomReverb(revInL, revInR, dryL, dryR);
const lowL = createShelf('low', 115, 0.9), lowR = createShelf('low', 115, 0.9);
const airL = createShelf('high', 7400, 0.8), airR = createShelf('high', 7400, 0.8);
const dcR = 0.9993;
let dcXL = 0, dcYL = 0, dcXR = 0, dcYR = 0;
const drive = 1.95;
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

// 10. EXTRACT PASS 2 [661500 .. 1323000), NORMALIZE TO -1.0 dBFS & WRITE 16-BIT WAV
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

const normGain = Math.pow(10, -1.0 / 20) / peakBefore; // -1.00 dBFS exact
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
const dcL = sumDcL / LOOP_FRAMES, dcRVal = sumDcR / LOOP_FRAMES;

function writeWav16Stereo(filePath, left, right, sampleRate) {
  const dataSize = left.length * 4;
  const buffer = Buffer.alloc(44 + dataSize);
  buffer.write('RIFF', 0, 'ascii'); buffer.writeUInt32LE(36 + dataSize, 4);
  buffer.write('WAVE', 8, 'ascii'); buffer.write('fmt ', 12, 'ascii');
  buffer.writeUInt32LE(16, 16); buffer.writeUInt16LE(1, 20); buffer.writeUInt16LE(2, 22);
  buffer.writeUInt32LE(sampleRate, 24); buffer.writeUInt32LE(sampleRate * 4, 28);
  buffer.writeUInt16LE(4, 32); buffer.writeUInt16LE(16, 34);
  buffer.write('data', 36, 'ascii'); buffer.writeUInt32LE(dataSize, 40);
  const ditherRng = createRng(0xC81A53B);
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

// 11. BUILT-IN SOLFÈGE, COUNTERPOINT & AUDIO SELF-AUDIT
function runSelfAudit() {
  const C_HARM_MINOR = new Set([0, 2, 3, 5, 7, 8, 11]); // C, D, Eb, F, G, Ab, B
  let outOfScale = 0;
  const checkScale = (midi) => { if (!C_HARM_MINOR.has(((midi % 12) + 12) % 12)) outOfScale++; };
  pianoAuditNotes.forEach((n) => checkScale(n.midi));
  CLAVECIN_SCORE.forEach(([, , midi]) => checkScale(midi));
  VIOLIN_LEAD.forEach((n) => checkScale(n.midi));
  VIOLIN_HARMONY.forEach((n) => checkScale(n.midi));
  CHIME_NOTES.forEach((n) => checkScale(n.midi));

  const getHarmAt = (beat) => {
    const b = ((beat % LOOP_BEATS) + LOOP_BEATS) % LOOP_BEATS;
    for (let i = PIANO_EVENTS.length - 1; i >= 0; i--) if (b >= PIANO_EVENTS[i].beat) return PIANO_EVENTS[i];
    return PIANO_EVENTS[0];
  };

  const countParallels = (track) => {
    let p5 = 0, p8 = 0;
    for (let i = 0; i < track.length; i++) {
      const cur = track[i], nxt = track[(i + 1) % track.length];
      const b1 = getHarmAt(cur.beat).bass[0], b2 = getHarmAt(nxt.beat).bass[0];
      if (b1 !== b2 && cur.midi !== nxt.midi) {
        const i1 = (((cur.midi - b1) % 12) + 12) % 12;
        const i2 = (((nxt.midi - b2) % 12) + 12) % 12;
        if (i1 === 7 && i2 === 7) p5++;
        if (i1 === 0 && i2 === 0) p8++;
      }
    }
    return { p5, p8 };
  };

  const leadPar = countParallels(VIOLIN_LEAD);
  const harmPar = countParallels(VIOLIN_HARMONY);

  let ltTotal = 0, ltResolved = 0, d7Total = 0, d7Resolved = 0;
  for (let i = 0; i < VIOLIN_LEAD.length; i++) {
    const cur = VIOLIN_LEAD[i], nxt = VIOLIN_LEAD[(i + 1) % VIOLIN_LEAD.length];
    const pcCur = ((cur.midi % 12) + 12) % 12, pcNxt = ((nxt.midi % 12) + 12) % 12;
    const chord = getHarmAt(cur.beat).chordName;
    if (pcCur === 11) { ltTotal++; if (pcNxt === 0 && nxt.midi - cur.midi === 1) ltResolved++; }
    if (pcCur === 5 && chord.startsWith('G7')) { d7Total++; if (pcNxt === 3 && cur.midi - nxt.midi === 2) d7Resolved++; }
  }
  for (let i = 0; i < PIANO_EVENTS.length; i++) {
    const cur = PIANO_EVENTS[i], nxt = PIANO_EVENTS[(i + 1) % PIANO_EVENTS.length];
    if (((cur.bass[0] % 12) + 12) % 12 === 11) { ltTotal++; if (nxt.bass[0] - cur.bass[0] === 1) ltResolved++; }
  }

  const calcUnionActivePct = (intervals) => {
    const sorted = intervals.map(([s, e]) => [Math.max(0, s), Math.min(LOOP_BEATS, e)]).sort((a, b) => a[0] - b[0]);
    let merged = 0, cs = -1, ce = -1;
    for (const [s, e] of sorted) {
      if (s > ce) { if (ce > cs) merged += ce - cs; cs = s; ce = e; }
      else if (e > ce) ce = e;
    }
    if (ce > cs) merged += ce - cs;
    return (merged / LOOP_BEATS) * 100;
  };

  const calcAudioActivePct = (name) => {
    const buf = stemBuf[name], win = Math.round(0.020 * SR), thresh = Math.pow(10, -46 / 20);
    let active = 0, total = 0;
    for (let i = 0; i + win <= LOOP_FRAMES; i += win) {
      let sq = 0;
      for (let j = 0; j < win; j++) { const v = buf[i + j] * normGain; sq += v * v; }
      if (Math.sqrt(sq / win) > thresh) active++;
      total++;
    }
    return (active / total) * 100;
  };

  const violinScorePct = calcUnionActivePct(VIOLIN_LEAD.map((n) => [n.beat, n.beat + n.dur]));
  const clavecinScorePct = calcUnionActivePct(CLAVECIN_SCORE.map(([b, d]) => [b, b + d]));
  const pianoScorePct = calcUnionActivePct(pianoAuditNotes.map((n) => [n.beat, n.beat + n.dur]));
  const violinAudioPct = calcAudioActivePct('violinLead');
  const clavecinAudioPct = calcAudioActivePct('clavecin');
  const pianoAudioPct = calcAudioActivePct('piano');

  const trioViolinNotes = VIOLIN_LEAD.filter((n) => n.beat >= 12 && n.beat < 18).length;
  const pauseOnsets = [
    ...pianoAuditNotes.filter((n) => n.beat >= 34 && n.beat < 35),
    ...CLAVECIN_SCORE.filter(([b]) => b >= 34 && b < 35),
    ...VIOLIN_LEAD.filter((n) => n.beat >= 34 && n.beat < 35),
    ...VIOLIN_HARMONY.filter((n) => n.beat >= 34 && n.beat < 35),
    ...CHIME_NOTES.filter((n) => n.beat >= 34 && n.beat < 35),
  ].length;

  const pStart = LOOP_FRAMES + Math.round(34.10 * BEAT_SEC * SR);
  const pEnd = LOOP_FRAMES + Math.round(34.95 * BEAT_SEC * SR);
  let pauseSq = 0;
  for (let i = pStart; i < pEnd; i++) {
    const l = dryL[i] * normGain, r = dryR[i] * normGain;
    pauseSq += 0.5 * (l * l + r * r);
  }
  const pauseDryDb = 20 * Math.log10(Math.max(1e-9, Math.sqrt(pauseSq / (pEnd - pStart))));

  const stemDb = (name) => {
    const buf = stemBuf[name]; let sq = 0;
    for (let i = 0; i < LOOP_FRAMES; i++) sq += buf[i] * buf[i];
    const rms = Math.sqrt(sq / LOOP_FRAMES) * normGain;
    return rms > 0 ? `${(20 * Math.log10(rms)).toFixed(1)} dB` : '-inf';
  };
  const dryDb = 20 * Math.log10(Math.sqrt(dryEnergyPass2 / LOOP_FRAMES) * normGain);
  const wetDb = 20 * Math.log10(Math.sqrt(wetEnergyPass2 / LOOP_FRAMES) * normGain);

  const checks = [
    ['C Harmonic Minor scale (0 foreign notes)', outOfScale === 0],
    ['Zero Parallel 5ths (Bass vs Violin Lead & Harmony)', leadPar.p5 === 0 && harmPar.p5 === 0],
    ['Zero Parallel 8ths (Bass vs Violin Lead & Harmony)', leadPar.p8 === 0 && harmPar.p8 === 0],
    ['Leading Tone B -> C resolution (100%)', ltTotal > 0 && ltResolved === ltTotal],
    ['Dominant 7th F -> Eb resolution (100%)', d7Total > 0 && d7Resolved === d7Total],
    ['Bars 5-6 Violin Rest (0 notes)', trioViolinNotes === 0],
    ['Bar 12 Beat 2 Dramatic Pause (0 onsets, dry < -45 dB)', pauseOnsets === 0 && pauseDryDb < -45],
    ['Violin Active-Time <= 68% (score & audio)', violinScorePct <= 68 && violinAudioPct <= 68],
    ['Clavecin Active-Time <= 58% (score & audio)', clavecinScorePct <= 58 && clavecinAudioPct <= 58],
    ['Exact 661,500 frames (15.000000 s)', LOOP_FRAMES === 661500],
    ['Peak -1.00 dBFS', Math.abs(peakDb + 1.0) < 0.05],
    ['Stereo RMS in [-16, -12] dBFS', rmsDb >= -16.0 && rmsDb <= -12.0],
    ['DC Offset < 0.001', Math.abs(dcL) < 0.001 && Math.abs(dcRVal) < 0.001],
    ['0 NaN / Inf', !hasBadValues],
    ['Loop Seam Delta < 0.015', maxSeamDelta < 0.015],
  ];

  console.log('=== Danse Macabre de Minuit (03B) — Solfège & Audio Self-Audit ===');
  console.log(`Output WAV      : ${OUTPUT_WAV}`);
  console.log(`File size       : ${fileBytes.toLocaleString()} bytes (${(fileBytes / (1024 * 1024)).toFixed(2)} MB)`);
  console.log(`Format          : ${SR} Hz, 16-bit PCM Stereo | ${BPM} BPM, 3/4, ${NUM_BARS} bars`);
  console.log(`Frames / Dur    : ${LOOP_FRAMES} frames / ${(LOOP_FRAMES / SR).toFixed(6)} s`);
  console.log(`Peak / RMS      : Peak=${peakDb.toFixed(2)} dBFS (${peakAfter.toFixed(5)}), RMS=${rmsDb.toFixed(2)} dBFS [L:${(20 * Math.log10(rmsL)).toFixed(2)}, R:${(20 * Math.log10(rmsR)).toFixed(2)}]`);
  console.log(`Dry / Wet RMS   : Dry=${dryDb.toFixed(1)} dB, Tight Hall Reverb=${wetDb.toFixed(1)} dB`);
  console.log(`Stems (mono)    : Piano=${stemDb('piano')}, Clavecin=${stemDb('clavecin')}, 8bViolin=${stemDb('violinLead')}, 8bHarm=${stemDb('violinHarmony')}, Chime=${stemDb('chime')}`);
  console.log(`DC / NaN / Seam : DC=(${dcL.toExponential(2)}, ${dcRVal.toExponential(2)}), NaN=0, SeamMax=${maxSeamDelta.toFixed(6)}`);
  console.log(`Counterpoint    : ScaleErr=${outOfScale}, Lead(P5=${leadPar.p5}, P8=${leadPar.p8}), Harm(P5=${harmPar.p5}, P8=${harmPar.p8})`);
  console.log(`Resolutions     : LeadingTone(B->C)=${ltResolved}/${ltTotal}, Dom7(F->Eb)=${d7Resolved}/${d7Total}`);
  console.log(`Active-Time %   : Violin=${violinScorePct.toFixed(1)}% score / ${violinAudioPct.toFixed(1)}% audio (<=68%), Clavecin=${clavecinScorePct.toFixed(1)}% score / ${clavecinAudioPct.toFixed(1)}% audio (<=58%), Piano=${pianoScorePct.toFixed(1)}% score / ${pianoAudioPct.toFixed(1)}% audio`);
  console.log(`Structure Air   : Bars5-6 ViolinNotes=${trioViolinNotes}, Bar12.2 Onsets=${pauseOnsets}, Bar12.2 DryRMS=${pauseDryDb.toFixed(1)} dBFS`);

  const failed = checks.filter(([, ok]) => !ok);
  for (const [label, ok] of checks) console.log(`  [${ok ? 'PASS' : 'FAIL'}] ${label}`);
  if (failed.length > 0) throw new Error(`Audit failed (${failed.length}): ${failed.map(([l]) => l).join('; ')}`);
  console.log('ALL 15 SOLFÈGE & AUDIO SELF-AUDIT CHECKS PASSED!');
}

runSelfAudit();
