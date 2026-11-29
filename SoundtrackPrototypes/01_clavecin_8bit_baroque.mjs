#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #01
 * Title: "Clavecin 8-Bit Baroque" (Nocturne du Clavecin)
 *
 * Key: D Harmonic Minor (D, E, F, G, A, Bb, C#)
 * Tempo: 128 BPM | 4/4 | 8 Bars = 15.000000s (661,500 frames @ 44.1 kHz Stereo 16-bit PCM)
 *
 * Pure Node.js procedural synthesizer & composer (zero external dependencies).
 * Renders 2 consecutive passes (30.000s) continuously through all synths, delays,
 * Crypt Hall stereo reverb, and mastering filters, then extracts Pass 2
 * [661500..1323000) for a mathematically seamless 15.000s loop.
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const OUTPUT_WAV = path.join(__dirname, '01_clavecin_8bit_baroque.wav');

// ============================================================================
// 1. TIMING & LOOP CONSTANTS (Exact sample math)
// ============================================================================
const SR = 44100;
const BPM = 128;
const BARS = 8;
const TOTAL_STEPS = BARS * 16;                 // 128 sixteenth notes
const BEAT_SEC = 60 / BPM;                     // 0.46875 s
const STEP_SEC = BEAT_SEC / 4;                 // 0.1171875 s
const LOOP_SEC = TOTAL_STEPS * STEP_SEC;       // 15.000000 s
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;     // 1,323,000 frames

// ============================================================================
// 2. NOTE & MATH UTILITIES
// ============================================================================
const NOTE_OFFSETS = {
  C: 0, 'C#': 1, Db: 1, D: 2, 'D#': 3, Eb: 3, E: 4, F: 5,
  'F#': 6, Gb: 6, G: 7, 'G#': 8, Ab: 8, A: 9, 'A#': 10, Bb: 10, B: 11,
};

function noteToMidi(name) {
  const m = /^([A-G][#b]?)(-?\d+)$/.exec(name);
  if (!m) throw new Error(`Invalid note name: ${name}`);
  return (parseInt(m[2], 10) + 1) * 12 + NOTE_OFFSETS[m[1]];
}

const midiToFreq = (midi) => 440 * Math.pow(2, (midi - 69) / 12);
const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);

// Deterministic xorshift32 PRNG (reset per event so Pass 1 === Pass 2)
function makeRng(seed) {
  let s = (seed >>> 0) || 0x9e3779b9;
  return () => {
    s ^= s << 13;
    s ^= s >>> 17;
    s ^= s << 5;
    return ((s >>> 0) / 4294967296) * 2 - 1;
  };
}

function panGains(pan) {
  const p = (clamp(pan, -1, 1) + 1) * 0.25 * Math.PI;
  return [Math.cos(p), Math.sin(p)];
}

// ============================================================================
// 3. CORE DSP BUILDING BLOCKS
// ============================================================================
function polyBlep(t, dt) {
  if (t < dt) { const x = t / dt; return x + x - x * x - 1; }
  if (t > 1 - dt) { const x = (t - 1) / dt; return x * x + x + x + 1; }
  return 0;
}

function polyBlepPulse(phase, dt, duty) {
  let v = phase < duty ? 1 : -1;
  v += polyBlep(phase, dt);
  v -= polyBlep((phase - duty + 1) % 1, dt);
  return v;
}

const polyBlepSaw = (phase, dt) => 2 * phase - 1 - polyBlep(phase, dt);

// Authentic 4-bit NES 32-step quantized triangle wave
function nesTriangle(phase) {
  const step = Math.floor(phase * 32) & 31;
  const level = step < 16 ? step : 31 - step;
  return (level / 7.5) - 1;
}

class SVF {
  constructor() { this.ic1eq = 0; this.ic2eq = 0; }
  process(x, cutoffHz, q = 0.707) {
    const fc = clamp(cutoffHz, 20, SR * 0.44);
    const g = Math.tan(Math.PI * fc / SR);
    const k = 1 / Math.max(0.5, q);
    const a1 = 1 / (1 + g * (g + k));
    const a2 = g * a1;
    const a3 = g * a2;
    const v3 = x - this.ic2eq;
    const v1 = a1 * this.ic1eq + a2 * v3;
    const v2 = this.ic2eq + a2 * this.ic1eq + a3 * v3;
    this.ic1eq = 2 * v1 - this.ic1eq;
    this.ic2eq = 2 * v2 - this.ic2eq;
    return { lp: v2, bp: v1, hp: x - k * v1 - v2 };
  }
}

class Biquad {
  constructor() {
    this.x1 = this.x2 = this.y1 = this.y2 = 0;
    this.b0 = 1; this.b1 = this.b2 = this.a1 = this.a2 = 0;
  }
  setPeaking(freq, q, gainDb) {
    const A = Math.pow(10, gainDb / 40);
    const w0 = 2 * Math.PI * freq / SR;
    const cosw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha / A;
    this.b0 = (1 + alpha * A) / a0; this.b1 = (-2 * cosw) / a0; this.b2 = (1 - alpha * A) / a0;
    this.a1 = (-2 * cosw) / a0; this.a2 = (1 - alpha / A) / a0;
  }
  setHighpass(freq, q = 0.7071) {
    const w0 = 2 * Math.PI * freq / SR;
    const cosw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha;
    this.b0 = ((1 + cosw) * 0.5) / a0; this.b1 = -(1 + cosw) / a0; this.b2 = ((1 + cosw) * 0.5) / a0;
    this.a1 = (-2 * cosw) / a0; this.a2 = (1 - alpha) / a0;
  }
  setLowpass(freq, q = 0.7071) {
    const w0 = 2 * Math.PI * freq / SR;
    const cosw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha;
    this.b0 = ((1 - cosw) * 0.5) / a0; this.b1 = (1 - cosw) / a0; this.b2 = ((1 - cosw) * 0.5) / a0;
    this.a1 = (-2 * cosw) / a0; this.a2 = (1 - alpha) / a0;
  }
  process(x) {
    const y = this.b0 * x + this.b1 * this.x1 + this.b2 * this.x2
            - this.a1 * this.y1 - this.a2 * this.y2;
    this.x2 = this.x1; this.x1 = x;
    this.y2 = this.y1; this.y1 = y;
    return y;
  }
}

// ============================================================================
// 4. PROCEDURAL INSTRUMENTS
// ============================================================================

/**
 * 1) Baroque Clavecin (Harpsichord)
 * Coupled 8' + 4' fractional-delay Karplus-Strong strings with 1/7 bridge-pluck
 * comb excitation, metallic quill attack burst, additive upper partials (2x, 3x, 4x, 6x),
 * dynamic bright-to-dark filter, and subtle mechanical jack-release click + felt damping.
 */
function renderHarpsichordNote(busL, busR, startSample, midi, durSteps, vel, seed) {
  const freq = midiToFreq(midi);
  const rng = makeRng(seed);
  const holdSamples = Math.max(1, Math.round(durSteps * STEP_SEC * SR));
  const tailSamples = Math.round(0.26 * SR);
  const totalSamples = holdSamples + tailSamples;

  // Pitch-mapped stereo image: bass strings left (-0.42), treble right (+0.42)
  const [gL, gR] = panGains(clamp((midi - 62) * 0.028, -0.42, 0.42));

  function createString(f, a, decayTime) {
    const exactDelay = Math.max(4, SR / f - a);
    const bufLen = Math.ceil(exactDelay) + 4;
    const buf = new Float32Array(bufLen);
    const raw = new Float32Array(bufLen);
    const pluckDelay = Math.max(2, Math.round(exactDelay / 7));

    let hpPrev = 0;
    for (let i = 0; i < bufLen; i++) {
      const n = rng();
      raw[i] = n - 0.72 * hpPrev;
      hpPrev = n;
    }
    let dc = 0;
    for (let i = 0; i < bufLen; i++) {
      const comb = raw[i] - 0.86 * raw[(i - pluckDelay + bufLen) % bufLen];
      buf[i] = comb;
      dc += comb;
    }
    dc /= bufLen;
    let peak = 1e-5;
    for (let i = 0; i < bufLen; i++) {
      buf[i] -= dc;
      const ab = Math.abs(buf[i]);
      if (ab > peak) peak = ab;
    }
    for (let i = 0; i < bufLen; i++) buf[i] /= peak;

    const baseFb = clamp(Math.pow(0.001, 1 / Math.max(8, decayTime * f)), 0.965, 0.9985);
    return { buf, bufLen, exactDelay, a, baseFb, idx: 0, prev: 0 };
  }

  const decay8 = clamp(1.45 - (midi - 48) * 0.022, 0.55, 1.65);
  const s8 = createString(freq, 0.22, decay8);
  const s4 = createString(freq * 2.0009, 0.28, decay8 * 0.72);

  function stepString(st, damping) {
    const readPos = (st.idx - st.exactDelay + st.bufLen * 4) % st.bufLen;
    const i0 = Math.floor(readPos);
    const frac = readPos - i0;
    const sample = st.buf[i0] * (1 - frac) + st.buf[(i0 + 1) % st.bufLen] * frac;
    const filtered = (1 - st.a) * sample + st.a * st.prev;
    st.prev = sample;
    st.buf[st.idx] = filtered * st.baseFb * damping;
    st.idx = (st.idx + 1) % st.bufLen;
    return sample;
  }

  const plectrumSvf = new SVF();
  const toneSvf = new SVF();
  const jackSvf = new SVF();
  const w0 = (2 * Math.PI * freq) / SR;
  const twoPi = 2 * Math.PI;
  let ph2 = 0, ph3 = 0, ph4 = 0, ph6 = 0;

  for (let i = 0; i < totalSamples; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;

    const t = i / SR;
    const released = i >= holdSamples;
    const relTime = released ? (i - holdSamples) / SR : 0;
    const damping = released ? 0.92 : 1.0;

    const v8 = stepString(s8, damping);
    const v4 = stepString(s4, damping);

    let partials = 0;
    if (t < 0.24) {
      partials =
        0.22 * Math.sin(ph2) * Math.exp(-t * 16) +
        0.18 * Math.sin(ph3) * Math.exp(-t * 22) +
        0.14 * Math.sin(ph4) * Math.exp(-t * 30) +
        0.10 * Math.sin(ph6) * Math.exp(-t * 44);
      ph2 = (ph2 + w0 * 2) % twoPi;
      ph3 = (ph3 + w0 * 3) % twoPi;
      ph4 = (ph4 + w0 * 4) % twoPi;
      ph6 = (ph6 + w0 * 6) % twoPi;
    }

    let pluck = 0;
    if (t < 0.014) {
      pluck = plectrumSvf.process(rng(), 4200, 1.4).bp * Math.exp(-t * 360) * Math.min(1, t / 0.0005) * 0.44;
    }

    let jack = 0;
    if (released && relTime < 0.012) {
      jack = jackSvf.process(rng(), 1950, 2.2).bp * Math.exp(-relTime * 420) * Math.min(1, relTime / 0.0008) * 0.09;
    }

    const atk = Math.min(1, i / 18);
    const relFade = released ? Math.exp(-relTime * 19) : 1.0;
    const brightCut = clamp(1600 + freq * 2.5 + 8000 * Math.exp(-t * 11), 1800, 11800);
    const body = toneSvf.process((v8 * 0.72 + v4 * 0.30 + partials * 0.56) * atk, brightCut, 0.82).lp;

    const sig = (body + pluck + jack) * relFade * vel;
    busL[outIdx] += sig * gL;
    busR[outIdx] += sig * gR;
  }
}

/**
 * 2) 8-Bit Chiptune Lead & Harmony (PolyBLEP Pulse 25% & 12.5%)
 * Integer-cycle delayed vibrato (88 cycles / 15s) + baroque pitch-grace ornaments.
 */
function renderChiptunePulseNote(busL, busR, startSample, ev, opts) {
  const { duty = 0.25, pan = 0, cutoff = 7600, vibDelay = 0.13, vibDepthCents = 18 } = opts;
  const baseFreq = midiToFreq(ev.midi);
  const holdSamples = Math.max(1, Math.round(ev.dur * STEP_SEC * SR));
  const releaseSamples = Math.round(0.026 * SR);
  const totalSamples = holdSamples + releaseSamples;
  const [gL, gR] = panGains(pan);

  const vibFreq = 88 / LOOP_SEC; // exact integer cycles per 15.000s loop
  const graceSemi = ev.grace || 0;
  const graceTime = 0.022;
  const atkSamples = Math.round(0.0025 * SR);
  const svf = new SVF();
  let phase = 0;

  for (let i = 0; i < totalSamples; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;

    const t = i / SR;
    let pitchMult = 1.0;
    if (graceSemi !== 0 && t < graceTime) {
      const k = 1 - t / graceTime;
      pitchMult *= Math.pow(2, (graceSemi * k * k) / 12);
    }
    if (t > vibDelay) {
      const ramp = Math.min(1, (t - vibDelay) / 0.11);
      const cents = Math.sin(2 * Math.PI * vibFreq * (outIdx / SR)) * vibDepthCents * ramp;
      pitchMult *= Math.pow(2, cents / 1200);
    }

    const dt = (baseFreq * pitchMult) / SR;
    const raw = polyBlepPulse(phase, dt, duty);
    phase = (phase + dt) % 1;

    let env;
    if (i < atkSamples) env = i / atkSamples;
    else if (i < holdSamples) env = 0.72 + 0.28 * Math.exp(-t * 6.5);
    else { const k = 1 - (i - holdSamples) / releaseSamples; env = 0.72 * Math.max(0, k * k); }

    const sig = svf.process(raw, cutoff + 1800 * Math.exp(-t * 18), 0.78).lp * env * ev.vel;
    busL[outIdx] += sig * gL;
    busR[outIdx] += sig * gR;
  }
}

/**
 * 3) 8-Bit Triangle / Saw-Hybrid Gothic Bass
 */
function renderBassNote(busL, busR, startSample, midi, durSteps, vel) {
  const baseFreq = midiToFreq(midi);
  const holdSamples = Math.max(1, Math.round(durSteps * STEP_SEC * SR));
  const releaseSamples = Math.round(0.020 * SR);
  const totalSamples = holdSamples + releaseSamples;
  const atkSamples = Math.round(0.002 * SR);
  const svf = new SVF();
  let phase = 0;

  for (let i = 0; i < totalSamples; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;

    const t = i / SR;
    const dt = (baseFreq * (1 + 0.08 * Math.exp(-t * 210))) / SR;
    const tri = nesTriangle(phase);
    const saw = svf.process(polyBlepSaw(phase, dt), 340 + 1350 * Math.exp(-t * 16), 1.05).lp;
    phase = (phase + dt) % 1;

    let env;
    if (i < atkSamples) env = i / atkSamples;
    else if (i < holdSamples) env = 0.78 + 0.22 * Math.exp(-t * 9);
    else { const k = 1 - (i - holdSamples) / releaseSamples; env = 0.78 * Math.max(0, k * k); }

    const sig = (tri * 0.72 + saw * 0.42) * env * vel * 0.7071;
    busL[outIdx] += sig;
    busR[outIdx] += sig;
  }
}

/**
 * 4) 8-Bit LFSR Noise Percussion (Kick, Snare, Hi-Hats)
 */
class NesLfsr {
  constructor(seed = 0x5A3D) { this.reg = (seed & 0x7FFF) || 1; this.counter = 0; this.out = 1; }
  next(periodSamples, metallic = false) {
    this.counter -= 1;
    if (this.counter <= 0) {
      this.counter += periodSamples;
      const tap = metallic ? ((this.reg >> 6) & 1) : ((this.reg >> 1) & 1);
      const fb = (this.reg & 1) ^ tap;
      this.reg = (this.reg >> 1) | (fb << 14);
      this.out = (this.reg & 1) ? 1 : -1;
    }
    return this.out;
  }
}

function renderKick(busL, busR, startSample, vel) {
  const len = Math.round(0.155 * SR);
  let phase = 0;
  for (let i = 0; i < len; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;
    const t = i / SR;
    phase = (phase + (45 + 135 * Math.exp(-t * 48)) / SR) % 1;
    const body = nesTriangle(phase) * 0.55 + Math.sin(2 * Math.PI * phase) * 0.55;
    const click = t < 0.005 ? Math.sin(2 * Math.PI * 1250 * t) * Math.exp(-t * 500) * 0.45 : 0;
    const sig = Math.tanh((body + click) * 1.45) * Math.min(1, i / 12) * Math.exp(-t * 21) * vel * 0.7071;
    busL[outIdx] += sig;
    busR[outIdx] += sig;
  }
}

function renderSnare(busL, busR, startSample, vel, seed) {
  const len = Math.round(0.135 * SR);
  const lfsr = new NesLfsr(seed);
  const bpSvf = new SVF();
  const hpSvf = new SVF();
  let phase = 0;

  for (let i = 0; i < len; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;
    const t = i / SR;
    const nRaw = lfsr.next(2.2, false);
    const nSig = (bpSvf.process(nRaw, 2600, 0.85).bp + hpSvf.process(nRaw, 4800, 0.7).hp * 0.45)
               * Math.min(1, i / 10) * Math.exp(-t * 25) * 0.85;
    phase = (phase + (140 + 95 * Math.exp(-t * 60)) / SR) % 1;
    const tone = nesTriangle(phase) * Math.exp(-t * 36) * 0.52;
    const sig = (nSig + tone) * vel * 0.7071;
    busL[outIdx] += sig;
    busR[outIdx] += sig;
  }
}

function renderHiHat(busL, busR, startSample, vel, open, seed) {
  const len = Math.round((open ? 0.082 : 0.026) * SR);
  const lfsr = new NesLfsr(seed);
  const hpSvf = new SVF();
  const [gL, gR] = panGains(0.20);

  for (let i = 0; i < len; i++) {
    const outIdx = startSample + i;
    if (outIdx >= TOTAL_FRAMES) break;
    const t = i / SR;
    const sig = hpSvf.process(lfsr.next(1.35, open), 7400, 0.9).hp
              * Math.min(1, i / 8) * Math.exp(-t * (open ? 38 : 118)) * vel;
    busL[outIdx] += sig * gL;
    busR[outIdx] += sig * gR;
  }
}

// ============================================================================
// 5. COMPOSITION — "NOCTURNE DU CLAVECIN" (D Harmonic Minor, 8 Bars)
//    Bar 1: Dm | Bar 2: Bb | Bar 3: Gm | Bar 4: A7
//    Bar 5: Dm | Bar 6: C  | Bar 7: Gm6 -> Edim7 | Bar 8: A7 (turnaround)
// ============================================================================
const HARPSICHORD_ARPS = [
  // Bar 1: Dm
  'D4','A3','F3','A3', 'D4','A3','F4','E4', 'D4','A3','F3','A3', 'D4','E4','F4','A4',
  // Bar 2: Bb
  'Bb3','F3','D3','F3', 'Bb3','F3','D4','C4', 'Bb3','F3','D3','F3', 'Bb3','C4','D4','F4',
  // Bar 3: Gm
  'G4','D4','Bb3','D4', 'G4','D4','Bb4','A4', 'G4','D4','Bb3','D4', 'G4','F4','E4','D4',
  // Bar 4: A7 (C# leading tone + diminished tension)
  'C#4','A3','E3','A3', 'G4','E4','C#4','E4', 'A4','G4','E4','C#4', 'E4','G4','Bb4','C#5',
  // Bar 5: Dm (elevated baroque inversion)
  'F4','D4','A3','D4', 'A4','F4','D4','F4', 'D5','A4','F4','D4', 'A4','F4','E4','D4',
  // Bar 6: C (heroic gothic VII lift)
  'E4','C4','G3','C4', 'G4','E4','C4','E4', 'C5','G4','E4','C4', 'G4','E4','D4','C4',
  // Bar 7: Gm6 -> Edim7
  'D4','Bb3','G3','Bb3', 'E4','D4','Bb3','G3', 'C#4','Bb3','G3','E3', 'G4','E4','C#4','Bb3',
  // Bar 8: A7 -> sparkling baroque cascade back into Dm
  'A4','E4','C#4','A3', 'G4','E4','C#4','A3', 'A3','C#4','E4','G4', 'A4','Bb4','C#5','E5',
];

const HARPSICHORD_CHORDS = [
  { step: 0,   notes: ['D3', 'F3', 'A3'],  dur: 4, vel: 0.72 },
  { step: 16,  notes: ['Bb2', 'D3', 'F3'], dur: 4, vel: 0.70 },
  { step: 32,  notes: ['G3', 'Bb3', 'D4'], dur: 4, vel: 0.70 },
  { step: 48,  notes: ['A2', 'C#3', 'E3'], dur: 4, vel: 0.74 },
  { step: 56,  notes: ['A3', 'C#4', 'G4'], dur: 4, vel: 0.62 },
  { step: 64,  notes: ['D3', 'A3', 'D4'],  dur: 4, vel: 0.78 },
  { step: 80,  notes: ['C3', 'G3', 'C4'],  dur: 4, vel: 0.74 },
  { step: 96,  notes: ['G3', 'Bb3', 'E4'], dur: 4, vel: 0.74 },
  { step: 104, notes: ['E3', 'G3', 'Bb3'], dur: 4, vel: 0.78 },
  { step: 112, notes: ['A2', 'E3', 'C#4'], dur: 4, vel: 0.80 },
];

// Compact helper: [step, note, durSteps, vel, graceSemitones]
const unpack = (rows) => rows.map(([s, n, d, v, g = 0]) => ({ s, n, d, v, g }));

// 8-Bit Lead Melody (25% Pulse) — A Phrase (Bars 1-4) & Soaring B Answer (Bars 5-8)
const LEAD_MELODY = unpack([
  // Bar 1 (Dm)
  [0,'A5',3,1.00,-1], [3,'F5',1,0.86], [4,'D5',2,0.94], [6,'E5',1,0.84], [7,'F5',1,0.88],
  [8,'G5',2,0.96],    [10,'F5',1,0.86],[11,'E5',1,0.84],[12,'F5',2,0.92],[14,'A5',2,0.96],
  // Bar 2 (Bb)
  [16,'Bb5',3,1.00,-1],[19,'A5',1,0.88],[20,'F5',2,0.94],[22,'D5',1,0.84],[23,'F5',1,0.88],
  [24,'Bb5',2,0.98],  [26,'A5',1,0.88],[27,'G5',1,0.86],[28,'F5',2,0.92],[30,'D5',1,0.82],[31,'F5',1,0.88],
  // Bar 3 (Gm)
  [32,'G5',3,0.98],   [35,'Bb5',1,0.90],[36,'D6',2,1.00,-2],[38,'Bb5',1,0.88],[39,'G5',1,0.86],
  [40,'A5',2,0.94],   [42,'G5',1,0.86],[43,'F5',1,0.86],[44,'G5',2,0.92],[46,'F5',2,0.88],
  // Bar 4 (A7 — C# leading tone + rising arpeggio)
  [48,'E5',3,0.96],   [51,'G5',1,0.90],[52,'F5',2,0.92],[54,'E5',1,0.88],[55,'D5',1,0.86],
  [56,'C#5',3,0.98,1],[59,'E5',1,0.88],[60,'G5',1,0.90],[61,'A5',1,0.94],[62,'Bb5',1,0.96],[63,'C#6',1,1.00],
  // Bar 5 (Dm — Elevated B Answer)
  [64,'D6',3,1.00,-1],[67,'A5',1,0.90],[68,'F5',2,0.94],[70,'G5',1,0.86],[71,'A5',1,0.90],
  [72,'Bb5',2,0.98],  [74,'A5',1,0.88],[75,'G5',1,0.86],[76,'A5',2,0.94],[78,'G5',2,0.90],
  // Bar 6 (C — Heroic lift)
  [80,'C6',3,1.00,-2],[83,'G5',1,0.88],[84,'E5',2,0.92],[86,'G5',1,0.88],[87,'C6',1,0.94],
  [88,'D6',2,1.00],   [90,'C6',1,0.90],[91,'A5',1,0.88],[92,'G5',2,0.92],[94,'E5',1,0.86],[95,'G5',1,0.90],
  // Bar 7 (Gm6 -> Edim7 — Diminished climax)
  [96,'Bb5',3,1.00,-1],[99,'G5',1,0.88],[100,'E5',2,0.94],[102,'G5',1,0.88],[103,'Bb5',1,0.94],
  [104,'C#6',2,1.00,-1],[106,'Bb5',1,0.92],[107,'G5',1,0.88],[108,'E5',2,0.94],[110,'G5',1,0.92],[111,'Bb5',1,0.96],
  // Bar 8 (A7 — Baroque turnaround snapping cleanly back to A5)
  [112,'A5',3,1.00],  [115,'G5',1,0.88],[116,'E5',2,0.94],[118,'C#5',1,0.88],[119,'A4',1,0.86],
  [120,'C#5',1,0.90], [121,'D5',1,0.90],[122,'E5',1,0.92],[123,'F5',1,0.94],
  [124,'E5',1,0.92],  [125,'F5',1,0.94],[126,'G5',1,0.98],[127,'Bb5',0.72,1.00],
]);

// 8-Bit Counter-Harmony (12.5% Pulse) — Enters on Bar 4 pickup & blossoms on Bars 5-8
const HARMONY_LINE = unpack([
  // Bar 4 lead-in
  [56,'A4',3,0.72],[59,'C#5',1,0.74],[60,'E5',1,0.78],[61,'F5',1,0.82],[62,'G5',1,0.86],[63,'A5',1,0.90],
  // Bar 5 (Dm — echoes Bar 1 motif in lower counterpoint)
  [64,'A5',3,0.90],[67,'F5',1,0.82],[68,'D5',2,0.86],[70,'E5',1,0.80],[71,'F5',1,0.84],
  [72,'G5',2,0.88],[74,'F5',1,0.82],[75,'E5',1,0.80],[76,'F5',2,0.86],[78,'E5',2,0.84],
  // Bar 6 (C)
  [80,'G5',3,0.90],[83,'E5',1,0.82],[84,'C5',2,0.86],[86,'E5',1,0.82],[87,'G5',1,0.86],
  [88,'G5',2,0.90],[90,'G5',1,0.82],[91,'F5',1,0.80],[92,'E5',2,0.86],[94,'C5',1,0.80],[95,'E5',1,0.84],
  // Bar 7 (Gm6 -> Edim7)
  [96,'G5',3,0.90],[99,'D5',1,0.82],[100,'Bb4',2,0.86],[102,'D5',1,0.82],[103,'G5',1,0.88],
  [104,'Bb5',2,0.94],[106,'G5',1,0.86],[107,'E5',1,0.82],[108,'C#5',2,0.88],[110,'E5',1,0.86],[111,'G5',1,0.90],
  // Bar 8 (A7 — stepwise voice-leading + parallel 3rds turnaround)
  [112,'E5',3,0.92],[115,'D5',1,0.82],[116,'C#5',2,0.86],[118,'A4',1,0.82],[119,'E4',1,0.80],
  [120,'A4',1,0.84],[121,'Bb4',1,0.84],[122,'C#5',1,0.86],[123,'D5',1,0.88],
  [124,'C#5',1,0.86],[125,'D5',1,0.88],[126,'E5',1,0.92],[127,'G5',0.72,0.94],
]);

// Driving 8th-Note Galloping Gothic Bass (octaves & fifths + 16th turn pickups)
const BASS_LINE = unpack([
  // Bar 1 (Dm)
  [0,'D2',1.8,1.00],[2,'D3',1.6,0.82],[4,'D2',1.8,0.92],[6,'A2',1.6,0.86],
  [8,'D2',1.8,0.98],[10,'D3',1.6,0.84],[12,'F2',1.8,0.92],[14,'A2',1.8,0.88],
  // Bar 2 (Bb)
  [16,'Bb1',1.8,1.00],[18,'Bb2',1.6,0.84],[20,'Bb1',1.8,0.92],[22,'F2',1.6,0.86],
  [24,'Bb1',1.8,0.98],[26,'Bb2',1.6,0.84],[28,'D2',1.8,0.90],[30,'F2',1.8,0.88],
  // Bar 3 (Gm)
  [32,'G1',1.8,1.00],[34,'G2',1.6,0.84],[36,'G1',1.8,0.92],[38,'D2',1.6,0.86],
  [40,'G1',1.8,0.98],[42,'G2',1.6,0.84],[44,'Bb1',1.8,0.92],[46,'D2',1.0,0.86],[47,'G2',0.9,0.84],
  // Bar 4 (A7)
  [48,'A1',1.8,1.00],[50,'A2',1.6,0.84],[52,'A1',1.8,0.94],[54,'E2',1.6,0.88],
  [56,'A1',1.8,0.98],[58,'G2',1.6,0.88],[60,'E2',1.8,0.92],[62,'C#2',1.0,0.92],[63,'A1',0.9,0.90],
  // Bar 5 (Dm)
  [64,'D2',1.8,1.00],[66,'D3',1.6,0.86],[68,'D2',1.8,0.94],[70,'A2',1.6,0.88],
  [72,'D2',1.8,1.00],[74,'D3',1.6,0.86],[76,'F2',1.0,0.92],[77,'G2',0.9,0.86],[78,'A2',1.8,0.94],
  // Bar 6 (C)
  [80,'C2',1.8,1.00],[82,'C3',1.6,0.86],[84,'C2',1.8,0.94],[86,'G2',1.6,0.88],
  [88,'C2',1.8,0.98],[90,'C3',1.6,0.86],[92,'E2',1.8,0.92],[94,'G2',1.8,0.90],
  // Bar 7 (Gm6 -> Edim7)
  [96,'G1',1.8,1.00],[98,'G2',1.6,0.86],[100,'Bb1',1.8,0.94],[102,'D2',1.6,0.88],
  [104,'E2',1.8,1.00],[106,'G2',1.6,0.88],[108,'Bb2',1.8,0.94],[110,'G2',1.8,0.92],
  // Bar 8 (A7 -> turnaround into D2)
  [112,'A1',1.8,1.00],[114,'A2',1.6,0.88],[116,'E2',1.8,0.94],[118,'A2',1.6,0.88],
  [120,'A1',1.8,1.00],[122,'C#2',1.6,0.92],[124,'E2',1.8,0.96],[126,'G2',0.9,0.90],[127,'C#2',0.72,0.96],
]);

// ============================================================================
// 6. EFFECTS: STEREO DELAY & CRYPT HALL SCHROEDER REVERB
// ============================================================================
function applyStereoDelay(bufL, bufR, delaySecL, delaySecR, feedback, mix) {
  const dL = Math.round(delaySecL * SR), dR = Math.round(delaySecR * SR);
  const lineL = new Float32Array(dL), lineR = new Float32Array(dR);
  let iL = 0, iR = 0, lpL = 0, lpR = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    lpL = 0.62 * lineL[iL] + 0.38 * lpL;
    lpR = 0.62 * lineR[iR] + 0.38 * lpR;
    lineL[iL] = bufL[i] + lpR * feedback;
    lineR[iR] = bufR[i] + lpL * feedback;
    bufL[i] += lpL * mix;
    bufR[i] += lpR * mix;
    iL = (iL + 1) % dL;
    iR = (iR + 1) % dR;
  }
}

function processCryptReverb(sendL, sendR) {
  const preDelay = Math.round(0.017 * SR);
  const preL = new Float32Array(preDelay), preR = new Float32Array(preDelay);
  let pIdx = 0;

  const makeComb = (len, fb, damp) => ({ buf: new Float32Array(len), len, idx: 0, fb, damp, lp: 0 });
  const stepComb = (c, x) => {
    const y = c.buf[c.idx];
    c.lp = y * (1 - c.damp) + c.lp * c.damp;
    c.buf[c.idx] = x + c.lp * c.fb;
    c.idx = (c.idx + 1) % c.len;
    return y;
  };
  const makeAp = (len, g) => ({ buf: new Float32Array(len), len, idx: 0, g });
  const stepAp = (a, x) => {
    const b = a.buf[a.idx];
    const y = -x + b;
    a.buf[a.idx] = x + b * a.g;
    a.idx = (a.idx + 1) % a.len;
    return y;
  };

  // Mutually-prime stone-hall comb lengths (~25..42ms), RT60 ~1.05s
  const combsL = [makeComb(1117,0.77,0.32), makeComb(1307,0.76,0.34), makeComb(1553,0.75,0.36), makeComb(1789,0.74,0.38)];
  const combsR = [makeComb(1151,0.77,0.32), makeComb(1361,0.76,0.34), makeComb(1601,0.75,0.36), makeComb(1831,0.74,0.38)];
  const apsL = [makeAp(229, 0.5), makeAp(347, 0.5)];
  const apsR = [makeAp(241, 0.5), makeAp(359, 0.5)];
  const hpL = new Biquad(); hpL.setHighpass(160, 0.707);
  const hpR = new Biquad(); hpR.setHighpass(160, 0.707);

  const wetL = new Float32Array(TOTAL_FRAMES), wetR = new Float32Array(TOTAL_FRAMES);
  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const inL = preL[pIdx], inR = preR[pIdx];
    preL[pIdx] = sendL[i]; preR[pIdx] = sendR[i];
    pIdx = (pIdx + 1) % preDelay;

    const tankL = inL * 0.78 + inR * 0.22;
    const tankR = inR * 0.78 + inL * 0.22;
    let sumL = 0, sumR = 0;
    for (let c = 0; c < 4; c++) { sumL += stepComb(combsL[c], tankL); sumR += stepComb(combsR[c], tankR); }
    sumL *= 0.25; sumR *= 0.25;
    for (let a = 0; a < 2; a++) { sumL = stepAp(apsL[a], sumL); sumR = stepAp(apsR[a], sumR); }
    wetL[i] = hpL.process(sumL);
    wetR[i] = hpR.process(sumR);
  }
  return [wetL, wetR];
}

// ============================================================================
// 7. FULL 2-PASS SYNTHESIS, MIXING & MASTERING
// ============================================================================
function busRmsDb(bufL, bufR, start, len, gain = 1) {
  let sq = 0;
  for (let i = start; i < start + len; i++) {
    const l = bufL[i] * gain, r = bufR[i] * gain;
    sq += l * l + r * r;
  }
  return Number((20 * Math.log10(Math.max(Math.sqrt(sq / (len * 2)), 1e-12))).toFixed(2));
}

function synthesizeTrack() {
  const harpL = new Float32Array(TOTAL_FRAMES), harpR = new Float32Array(TOTAL_FRAMES);
  const leadL = new Float32Array(TOTAL_FRAMES), leadR = new Float32Array(TOTAL_FRAMES);
  const harmL = new Float32Array(TOTAL_FRAMES), harmR = new Float32Array(TOTAL_FRAMES);
  const bassL = new Float32Array(TOTAL_FRAMES), bassR = new Float32Array(TOTAL_FRAMES);
  const kickL = new Float32Array(TOTAL_FRAMES), kickR = new Float32Array(TOTAL_FRAMES);
  const percL = new Float32Array(TOTAL_FRAMES), percR = new Float32Array(TOTAL_FRAMES);

  const metricVel = [0.96,0.64,0.74,0.68, 0.84,0.64,0.74,0.68, 0.88,0.65,0.76,0.70, 0.82,0.66,0.76,0.74];

  for (let pass = 0; pass < PASSES; pass++) {
    const passOffset = pass * LOOP_FRAMES;
    const stepToSample = (step) => passOffset + Math.round(step * STEP_SEC * SR);

    // 1. Harpsichord 16th-note baroque arpeggios & rolled chord ornaments
    for (let s = 0; s < TOTAL_STEPS; s++) {
      const vel = metricVel[s % 16] * (s >= 64 ? 1.05 : 1.0);
      const dur = s === TOTAL_STEPS - 1 ? 0.92 : 1.35;
      renderHarpsichordNote(harpL, harpR, stepToSample(s), noteToMidi(HARPSICHORD_ARPS[s]), dur, vel, 1001 + s * 37);
    }
    for (let c = 0; c < HARPSICHORD_CHORDS.length; c++) {
      const ch = HARPSICHORD_CHORDS[c];
      const base = stepToSample(ch.step);
      for (let k = 0; k < ch.notes.length; k++) {
        renderHarpsichordNote(
          harpL, harpR, base + Math.round(k * 0.014 * SR),
          noteToMidi(ch.notes[k]), ch.dur, ch.vel, 5003 + c * 97 + k * 13
        );
      }
    }

    // 2. 8-Bit Lead (25% pulse) & Counter-Harmony (12.5% pulse)
    for (const ev of LEAD_MELODY) {
      renderChiptunePulseNote(
        leadL, leadR, stepToSample(ev.s),
        { midi: noteToMidi(ev.n), dur: ev.d, vel: ev.v, grace: ev.g },
        { duty: 0.25, pan: -0.14, cutoff: 7600, vibDelay: 0.13, vibDepthCents: 18 }
      );
    }
    for (const ev of HARMONY_LINE) {
      renderChiptunePulseNote(
        harmL, harmR, stepToSample(ev.s),
        { midi: noteToMidi(ev.n), dur: ev.d, vel: ev.v, grace: 0 },
        { duty: 0.125, pan: 0.28, cutoff: 5400, vibDelay: 0.15, vibDepthCents: 14 }
      );
    }

    // 3. Driving Gothic Bass
    for (const ev of BASS_LINE) {
      renderBassNote(bassL, bassR, stepToSample(ev.s), noteToMidi(ev.n), ev.d, ev.v);
    }

    // 4. 8-Bit LFSR Percussion
    for (let bar = 0; bar < BARS; bar++) {
      const b0 = bar * 16;
      const isSecondHalf = bar >= 4;
      const isTurnaround = bar === 3 || bar === 7;

      const kicks = bar === 7 ? [0,6,8,11,14]
                  : bar === 3 ? [0,6,8,12,14]
                  : (bar % 2 === 1 ? [0,6,8,10] : [0,8,10]);
      for (const ks of kicks) renderKick(kickL, kickR, stepToSample(b0 + ks), ks === 0 || ks === 8 ? 1.0 : 0.84);

      const snares = bar === 7 ? [[4,0.96],[12,1.0],[14,0.72],[15,0.88]]
                   : bar === 3 ? [[4,0.94],[12,0.98],[15,0.78]]
                   : [[4,0.94],[12,0.98]];
      for (const [ss, sv] of snares) renderSnare(percL, percR, stepToSample(b0 + ss), sv, 0x3A11 + (b0 + ss) * 29);

      for (let step = 0; step < 16; step++) {
        if (bar === 7 && step >= 14) continue;
        const open = isSecondHalf && (step === 2 || step === 10 || (isTurnaround && step === 6));
        const vel = step % 4 === 0 ? 0.34 : step % 2 === 0 ? 0.46 : 0.22;
        renderHiHat(percL, percR, stepToSample(b0 + step), vel, open, 0x1F4B + (b0 + step) * 41);
      }
    }
  }

  // Harpsichord acoustic spruce soundboard EQ + gentle transient glue
  const harpWarmL = new Biquad(); harpWarmL.setPeaking(340, 1.1, 2.2);
  const harpWarmR = new Biquad(); harpWarmR.setPeaking(340, 1.1, 2.2);
  const harpAirL  = new Biquad(); harpAirL.setPeaking(3400, 0.9, 2.8);
  const harpAirR  = new Biquad(); harpAirR.setPeaking(3400, 0.9, 2.8);
  const harpHpL   = new Biquad(); harpHpL.setHighpass(115, 0.707);
  const harpHpR   = new Biquad(); harpHpR.setHighpass(115, 0.707);
  for (let i = 0; i < TOTAL_FRAMES; i++) {
    harpL[i] = Math.tanh(harpAirL.process(harpWarmL.process(harpHpL.process(harpL[i]))) * 1.45) / 1.45;
    harpR[i] = Math.tanh(harpAirR.process(harpWarmR.process(harpHpR.process(harpR[i]))) * 1.45) / 1.45;
  }

  // Tempo-synced arcade stereo echo on 8-bit Lead
  applyStereoDelay(leadL, leadR, STEP_SEC * 3, STEP_SEC * 2, 0.22, 0.16);

  // Mix buses & Crypt Hall reverb send (kick & bass stay dry for punch)
  const mixL = new Float32Array(TOTAL_FRAMES), mixR = new Float32Array(TOTAL_FRAMES);
  const revSendL = new Float32Array(TOTAL_FRAMES), revSendR = new Float32Array(TOTAL_FRAMES);
  const G_HARP = 2.50, G_LEAD = 0.26, G_HARM = 0.18, G_BASS = 0.44, G_KICK = 0.62, G_PERC = 0.54;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const hL = harpL[i] * G_HARP, hR = harpR[i] * G_HARP;
    const lL = leadL[i] * G_LEAD, lR = leadR[i] * G_LEAD;
    const cL = harmL[i] * G_HARM, cR = harmR[i] * G_HARM;
    const bL = bassL[i] * G_BASS, bR = bassR[i] * G_BASS;
    const kL = kickL[i] * G_KICK, kR = kickR[i] * G_KICK;
    const pL = percL[i] * G_PERC, pR = percR[i] * G_PERC;

    mixL[i] = hL + lL + cL + bL + kL + pL;
    mixR[i] = hR + lR + cR + bR + kR + pR;
    revSendL[i] = hL * 0.22 + lL * 0.19 + cL * 0.22 + pL * 0.14;
    revSendR[i] = hR * 0.22 + lR * 0.19 + cR * 0.22 + pR * 0.14;
  }

  const [wetL, wetR] = processCryptReverb(revSendL, revSendR);

  // Mastering chain across both passes: blend wet + 25 Hz DC-block HPF + soft tanh glue
  const dcHpL = new Biquad(); dcHpL.setHighpass(25, 0.707);
  const dcHpR = new Biquad(); dcHpR.setHighpass(25, 0.707);
  const smoothLpL = new Biquad(); smoothLpL.setLowpass(16500, 0.707);
  const smoothLpR = new Biquad(); smoothLpR.setLowpass(16500, 0.707);

  const DRIVE = 1.25;
  const INV_TANH_DRIVE = 1 / Math.tanh(DRIVE);
  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const sL = dcHpL.process(mixL[i] + wetL[i] * 0.62);
    const sR = dcHpR.process(mixR[i] + wetR[i] * 0.62);
    mixL[i] = smoothLpL.process(Math.tanh(sL * DRIVE) * INV_TANH_DRIVE);
    mixR[i] = smoothLpR.process(Math.tanh(sR * DRIVE) * INV_TANH_DRIVE);
  }

  // Measure true Pass-1 vs Pass-2 convergence at the exact barline
  const passWrapDiff = Math.max(
    Math.abs(mixL[LOOP_FRAMES - 1] - mixL[TOTAL_FRAMES - 1]),
    Math.abs(mixR[LOOP_FRAMES - 1] - mixR[TOTAL_FRAMES - 1])
  );

  // Extract Pass 2 [LOOP_FRAMES .. 2*LOOP_FRAMES)
  const outL = mixL.subarray(LOOP_FRAMES, TOTAL_FRAMES).slice();
  const outR = mixR.subarray(LOOP_FRAMES, TOTAL_FRAMES).slice();

  let meanL = 0, meanR = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) { meanL += outL[i]; meanR += outR[i]; }
  meanL /= LOOP_FRAMES; meanR /= LOOP_FRAMES;

  let peak = 1e-9;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    outL[i] -= meanL; outR[i] -= meanR;
    const aL = Math.abs(outL[i]), aR = Math.abs(outR[i]);
    if (aL > peak) peak = aL;
    if (aR > peak) peak = aR;
  }

  // Normalize to -1.0 dBFS peak (0.89125)
  const norm = 0.89125 / peak;
  for (let i = 0; i < LOOP_FRAMES; i++) { outL[i] *= norm; outR[i] *= norm; }

  const seamBefore = Math.max(
    Math.abs(outL[0] - outL[LOOP_FRAMES - 1]),
    Math.abs(outR[0] - outR[LOOP_FRAMES - 1])
  );
  let blended = false;
  if (seamBefore > 0.018) {
    const N = 32;
    const sL = outL[0], sR = outR[0], eL = outL[LOOP_FRAMES - 1], eR = outR[LOOP_FRAMES - 1];
    const mL = (sL + eL) * 0.5, mR = (sR + eR) * 0.5;
    for (let i = 0; i < N; i++) {
      const w = 1 - i / N;
      const sm = w * w * (3 - 2 * w);
      outL[i] += (mL - sL) * sm; outR[i] += (mR - sR) * sm;
      outL[LOOP_FRAMES - 1 - i] += (mL - eL) * sm; outR[LOOP_FRAMES - 1 - i] += (mR - eR) * sm;
    }
    blended = true;
  }

  const stemRmsDbfs = {
    harpsichord: busRmsDb(harpL, harpR, LOOP_FRAMES, LOOP_FRAMES, G_HARP * norm),
    lead8bit:    busRmsDb(leadL, leadR, LOOP_FRAMES, LOOP_FRAMES, G_LEAD * norm),
    harmony8bit: busRmsDb(harmL, harmR, LOOP_FRAMES, LOOP_FRAMES, G_HARM * norm),
    bass:        busRmsDb(bassL, bassR, LOOP_FRAMES, LOOP_FRAMES, G_BASS * norm),
    kick:        busRmsDb(kickL, kickR, LOOP_FRAMES, LOOP_FRAMES, G_KICK * norm),
    snareHats:   busRmsDb(percL, percR, LOOP_FRAMES, LOOP_FRAMES, G_PERC * norm),
    cryptReverb: busRmsDb(wetL,  wetR,  LOOP_FRAMES, LOOP_FRAMES, 0.62 * norm),
  };

  return { outL, outR, passWrapDiff, seamBefore, blended, stemRmsDbfs };
}

// ============================================================================
// 8. 16-BIT STEREO WAV WRITER & VERIFICATION
// ============================================================================
function writeWav16Stereo(filePath, left, right) {
  const numFrames = left.length;
  const dataSize = numFrames * 4;
  const buf = Buffer.allocUnsafe(44 + dataSize);

  buf.write('RIFF', 0);
  buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8);
  buf.write('fmt ', 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(2, 22);
  buf.writeUInt32LE(SR, 24);
  buf.writeUInt32LE(SR * 4, 28);
  buf.writeUInt16LE(4, 32);
  buf.writeUInt16LE(16, 34);
  buf.write('data', 36);
  buf.writeUInt32LE(dataSize, 40);

  const ditherRng = makeRng(0xC0FFEE17);
  let off = 44;
  for (let i = 0; i < numFrames; i++) {
    const useDither = i > 1 && i < numFrames - 2;
    const dL = useDither ? (ditherRng() + ditherRng()) * 0.5 / 32768 : 0;
    const dR = useDither ? (ditherRng() + ditherRng()) * 0.5 / 32768 : 0;
    buf.writeInt16LE(Math.round(clamp(left[i] + dL, -1, 1) * 32767), off);
    buf.writeInt16LE(Math.round(clamp(right[i] + dR, -1, 1) * 32767), off + 2);
    off += 4;
  }

  fs.writeFileSync(filePath, buf);
  return buf.length;
}

function verifyWav(filePath) {
  const buf = fs.readFileSync(filePath);
  const riff = buf.toString('ascii', 0, 4);
  const wave = buf.toString('ascii', 8, 12);
  const channels = buf.readUInt16LE(22);
  const sampleRate = buf.readUInt32LE(24);
  const bits = buf.readUInt16LE(34);
  const dataSize = buf.readUInt32LE(40);
  const frames = dataSize / (channels * (bits / 8));
  const duration = frames / sampleRate;

  let peak = 0, sumSq = 0, sumL = 0, sumR = 0, nonFinite = 0;
  let firstL = 0, firstR = 0, lastL = 0, lastR = 0;
  let off = 44;
  for (let i = 0; i < frames; i++) {
    const l = buf.readInt16LE(off) / 32768;
    const r = buf.readInt16LE(off + 2) / 32768;
    off += 4;
    if (!Number.isFinite(l) || !Number.isFinite(r)) nonFinite++;
    if (i === 0) { firstL = l; firstR = r; }
    if (i === frames - 1) { lastL = l; lastR = r; }
    const aL = Math.abs(l), aR = Math.abs(r);
    if (aL > peak) peak = aL;
    if (aR > peak) peak = aR;
    sumSq += l * l + r * r;
    sumL += l; sumR += r;
  }

  const rms = Math.sqrt(sumSq / (frames * 2));
  const seamL = Math.abs(firstL - lastL);
  const seamR = Math.abs(firstR - lastR);
  return {
    riff, wave, fileBytes: buf.length, channels, sampleRate, bits, frames, duration,
    peak, peakDb: 20 * Math.log10(Math.max(peak, 1e-12)),
    rmsDb: 20 * Math.log10(Math.max(rms, 1e-12)),
    dcL: sumL / frames, dcR: sumR / frames, nonFinite,
    seamL, seamR, seamMax: Math.max(seamL, seamR),
  };
}

// ============================================================================
// 9. MAIN EXECUTION
// ============================================================================
const t0 = Date.now();
console.log('Synthesizing Crimson Campus — 01_clavecin_8bit_baroque.wav ...');
const { outL, outR, passWrapDiff, seamBefore, blended, stemRmsDbfs } = synthesizeTrack();
writeWav16Stereo(OUTPUT_WAV, outL, outR);
const stats = verifyWav(OUTPUT_WAV);

console.log(`Done in ${Date.now() - t0} ms -> ${OUTPUT_WAV}`);
console.log(JSON.stringify({
  format: `${stats.riff}/${stats.wave} ${stats.sampleRate}Hz ${stats.bits}-bit ${stats.channels}ch`,
  fileBytes: stats.fileBytes,
  frames: stats.frames,
  durationSec: Number(stats.duration.toFixed(6)),
  peakAmp: Number(stats.peak.toFixed(5)),
  peakDbfs: Number(stats.peakDb.toFixed(2)),
  rmsDbfs: Number(stats.rmsDb.toFixed(2)),
  dcOffsetL: Number(stats.dcL.toFixed(7)),
  dcOffsetR: Number(stats.dcR.toFixed(7)),
  nonFiniteSamples: stats.nonFinite,
  passWrapConvergenceErr: Number(passWrapDiff.toExponential(3)),
  seamRawBeforeBlend: Number(seamBefore.toFixed(6)),
  edgeBlendApplied: blended,
  seamMaxWav: Number(stats.seamMax.toFixed(6)),
  seamL: Number(stats.seamL.toFixed(6)),
  seamR: Number(stats.seamR.toFixed(6)),
  stemRmsDbfs,
}, null, 2));
