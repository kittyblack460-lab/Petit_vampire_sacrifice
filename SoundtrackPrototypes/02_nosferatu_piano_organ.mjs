#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #02
 * "Nosferatu Silent-Film Nocturne"
 *
 * Haunted Antique Upright Piano + Nosferatu Cathedral Pipe Organ
 * + Ghostly 8-Bit Music-Box Echoes + Nocturnal Crypt Breath
 *
 * Key:    D Hungarian Minor (D, E, F, G#, A, Bb, C#)
 * Tempo:  64 BPM, 4/4 time, 4 bars = 15.000s exact (661,500 frames @ 44.1 kHz)
 * Render: 3 consecutive passes (45.000s) through continuous reverb/delay/wow,
 *         extracting Pass 3 for 100% steady-state seamless looping.
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// ============================================================================
// 1. CONSTANTS & TIMING
// ============================================================================
const SR = 44100;
const BPM = 64;
const BEAT_SEC = 60 / BPM;             // 0.9375 s
const BAR_SEC = BEAT_SEC * 4;          // 3.75 s
const LOOP_BARS = 4;
const LOOP_SEC = BAR_SEC * LOOP_BARS;  // 15.000 s exact
const LOOP_FRAMES = Math.round(LOOP_SEC * SR); // 661,500 frames
const PASSES = 3;
const EXTRA_FRAMES = 64;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES + EXTRA_FRAMES;
const TWO_PI = Math.PI * 2;

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_WAV = path.join(__dirname, '02_nosferatu_piano_organ.wav');

// ============================================================================
// 2. DSP UTILITIES & BIQUAD FILTER
// ============================================================================
function createRng(seed) {
  let s = (seed >>> 0) || 1;
  return () => {
    s = (s + 0x6D2B79F5) >>> 0;
    let t = Math.imul(s ^ (s >>> 15), 1 | s);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const midiToFreq = (midi, cents = 0) => 440 * Math.pow(2, (midi - 69 + cents / 100) / 12);
const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);

function panGains(pan) {
  const angle = (clamp(pan, -1, 1) + 1) * 0.25 * Math.PI;
  return [Math.cos(angle), Math.sin(angle)];
}

function addNoteToPasses(bufL, bufR, mono, startBeat, pan, gain = 1.0) {
  const [gL, gR] = panGains(pan);
  const startInLoop = Math.round(startBeat * BEAT_SEC * SR);
  const len = mono.length;
  for (let pass = 0; pass < PASSES; pass++) {
    const base = pass * LOOP_FRAMES + startInLoop;
    const end = Math.min(base + len, TOTAL_FRAMES);
    for (let idx = Math.max(0, base); idx < end; idx++) {
      const s = mono[idx - base] * gain;
      bufL[idx] += s * gL;
      bufR[idx] += s * gR;
    }
  }
}

class Biquad {
  constructor() {
    this.b0 = 1; this.b1 = 0; this.b2 = 0; this.a1 = 0; this.a2 = 0;
    this.z1 = 0; this.z2 = 0;
  }
  setCoeffs(b0, b1, b2, a0, a1, a2) {
    this.b0 = b0 / a0; this.b1 = b1 / a0; this.b2 = b2 / a0;
    this.a1 = a1 / a0; this.a2 = a2 / a0;
  }
  setLowpass(freq, q = 0.7071) {
    const w0 = TWO_PI * clamp(freq, 20, SR * 0.45) / SR;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q);
    this.setCoeffs((1 - cw) * 0.5, 1 - cw, (1 - cw) * 0.5, 1 + alpha, -2 * cw, 1 - alpha);
  }
  setHighpass(freq, q = 0.7071) {
    const w0 = TWO_PI * clamp(freq, 10, SR * 0.45) / SR;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q);
    this.setCoeffs((1 + cw) * 0.5, -(1 + cw), (1 + cw) * 0.5, 1 + alpha, -2 * cw, 1 - alpha);
  }
  setBandpass(freq, q = 1.5) {
    const w0 = TWO_PI * clamp(freq, 30, SR * 0.45) / SR;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q);
    this.setCoeffs(alpha, 0, -alpha, 1 + alpha, -2 * cw, 1 - alpha);
  }
  setPeaking(freq, q, gainDb) {
    const A = Math.pow(10, gainDb / 40);
    const w0 = TWO_PI * clamp(freq, 20, SR * 0.45) / SR;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q);
    this.setCoeffs(1 + alpha * A, -2 * cw, 1 - alpha * A, 1 + alpha / A, -2 * cw, 1 - alpha / A);
  }
  setHighShelf(freq, gainDb, slope = 0.7) {
    const A = Math.pow(10, gainDb / 40);
    const w0 = TWO_PI * clamp(freq, 50, SR * 0.45) / SR;
    const cw = Math.cos(w0), sw = Math.sin(w0);
    const alpha = sw * 0.5 * Math.sqrt((A + 1 / A) * (1 / slope - 1) + 2);
    const k = 2 * Math.sqrt(A) * alpha;
    this.setCoeffs(
      A * ((A + 1) + (A - 1) * cw + k), -2 * A * ((A - 1) + (A + 1) * cw), A * ((A + 1) + (A - 1) * cw - k),
      (A + 1) - (A - 1) * cw + k, 2 * ((A - 1) - (A + 1) * cw), (A + 1) - (A - 1) * cw - k
    );
  }
  process(x) {
    const y = this.b0 * x + this.z1;
    this.z1 = this.b1 * x - this.a1 * y + this.z2;
    this.z2 = this.b2 * x - this.a2 * y;
    return y;
  }
}

// ============================================================================
// 3. HAUNTED ANTIQUE UPRIGHT PIANO
// ============================================================================
function synthPianoNote(midi, velocity, holdSec, seed) {
  const rng = createRng(seed);
  const f0 = midiToFreq(midi);
  const vel = clamp(velocity, 0.1, 1.0);
  const pitchNorm = clamp((midi - 24) / 64, 0, 1);

  const dampTau = 0.14 - 0.07 * pitchNorm;
  const totalSec = Math.min(7.5, holdSec + Math.max(0.55, dampTau * 6.5));
  const numSamples = Math.ceil(totalSec * SR);
  const holdSamples = Math.min(numSamples, Math.round(holdSec * SR));
  const out = new Float64Array(numSamples);

  // Stiff-string inharmonicity & haunted antique unison string detuning (cents)
  const B = 0.00010 + 0.00062 * Math.pow(pitchNorm, 2.2);
  const stringCents = midi < 38
    ? [0, 1.6 + rng() * 1.0]
    : midi < 54
      ? [-2.2 - rng() * 1.1, 0, 2.0 + rng() * 1.2]
      : [-2.6 - rng() * 1.4, 0.3 * (rng() - 0.5), 2.5 + rng() * 1.5];

  const maxPartials = midi < 45 ? 14 : midi < 66 ? 11 : 8;
  const brightness = 0.45 + 0.85 * Math.pow(vel, 1.25);
  const basePromptTau = (0.65 - 0.32 * pitchNorm) * (0.9 + 0.2 * vel);
  const baseTailTau = 4.6 - 2.7 * pitchNorm;
  const atkSamples = Math.max(40, Math.round((0.0055 - 0.0028 * vel) * SR));

  for (let n = 1; n <= maxPartials; n++) {
    const fnBase = n * f0 * Math.sqrt(1 + B * n * n);
    if (fnBase >= SR * 0.42) break;

    const strikePos = Math.abs(Math.sin(Math.PI * n * 0.135)) + 0.18;
    const rolloffExp = 1.46 - 0.36 * vel;
    let amp = (Math.pow(n, -rolloffExp) * strikePos * brightness) / stringCents.length;
    if (n === 1 && midi < 56) amp *= 1.20;
    if (n === 2) amp *= 1.12;

    const decPrompt = Math.exp(-1 / ((basePromptTau / (1 + 0.24 * Math.pow(n - 1, 1.45))) * SR));
    const decTail = Math.exp(-1 / ((baseTailTau / (1 + 0.19 * Math.pow(n - 1, 1.35))) * SR));
    const promptShare = 0.46 + 0.18 * Math.min(1, (n - 1) / 5);
    const tailShare = 1 - promptShare;

    for (let sIdx = 0; sIdx < stringCents.length; sIdx++) {
      const fn = fnBase * Math.pow(2, stringCents[sIdx] / 1200);
      if (fn >= SR * 0.44) continue;
      const w = TWO_PI * fn / SR;
      const cosW = Math.cos(w), sinW = Math.sin(w);
      const phase0 = sIdx === 0 ? 0 : rng() * 0.35;
      let re = Math.cos(phase0), im = Math.sin(phase0);
      let eP = amp * promptShare, eT = amp * tailShare;

      for (let i = 0; i < numSamples; i++) {
        const atk = i < atkSamples ? (i / atkSamples) : 1.0;
        out[i] += im * (eP + eT) * atk;
        const nRe = re * cosW - im * sinW;
        im = re * sinW + im * cosW;
        re = nRe;
        eP *= decPrompt;
        eT *= decTail;
      }
    }
  }

  // Warm felt hammer transient + wooden soundboard knock
  const hammerLen = Math.min(numSamples, Math.round(0.038 * SR));
  const hammerFilter = new Biquad();
  hammerFilter.setBandpass(240 + 420 * pitchNorm + 350 * vel, 1.15);
  const knockFreq = 135 + 95 * pitchNorm;
  const hammerAmp = 0.125 * Math.pow(vel, 1.35);
  for (let i = 0; i < hammerLen; i++) {
    const t = i / SR;
    const felt = hammerFilter.process(rng() * 2 - 1) * Math.exp(-t / 0.0075) * (1 - Math.exp(-t / 0.0008));
    const knock = Math.sin(TWO_PI * knockFreq * t) * Math.exp(-t / 0.009) * 0.35;
    out[i] += (felt + knock) * hammerAmp;
  }

  // Sustain pedal damper release after holdSamples
  const dampDecay = Math.exp(-1 / (dampTau * SR));
  let dampEnv = 1.0;
  for (let i = holdSamples; i < numSamples; i++) {
    dampEnv *= dampDecay;
    out[i] *= dampEnv;
  }

  // Upright cabinet resonance & felt lowpass
  const bodyEq = new Biquad();
  bodyEq.setPeaking(260, 0.9, 1.5);
  const feltLp = new Biquad();
  feltLp.setLowpass(3200 + 4400 * vel, 0.65);

  const registerBoost = midi >= 64 ? 1.22 : midi < 38 ? 0.84 : 1.0;
  const scale = 0.24 * Math.pow(vel, 1.15) * registerBoost;
  for (let i = 0; i < numSamples; i++) {
    out[i] = feltLp.process(bodyEq.process(out[i])) * scale;
  }
  return out;
}

// ============================================================================
// 4. NOSFERATU CATHEDRAL PIPE ORGAN + SWELL BOX
// ============================================================================
function synthOrganVoice(midi, startBeat, durBeats, level, isPedal, seed) {
  const rng = createRng(seed);
  const f0 = midiToFreq(midi);
  const startSec = startBeat * BEAT_SEC;
  const holdSec = durBeats * BEAT_SEC;
  const atkSamples = Math.round((isPedal ? 0.22 : 0.16) * SR);
  const relSec = isPedal ? 0.58 : 0.42;
  const numSamples = Math.ceil((holdSec + relSec) * SR);
  const holdSamples = Math.round(holdSec * SR);
  const relSamples = Math.max(1, numSamples - holdSamples);
  const out = new Float64Array(numSamples);

  // Additive cathedral stops: 16' Sub-Bourdon, 8' Principal, 4' Flute, 2-2/3' Nazard, 2' Principal
  const stops = isPedal
    ? [[0.5, 0.54, 0], [1, 0.88, 0.8], [1.5, 0.12, -1.2], [2, 0.40, -0.9], [3, 0.14, 1.4], [4, 0.10, -1.5]]
    : [[0.5, 0.16, -0.7], [1, 0.88, 0], [2, 0.52, 1.1], [3, 0.21, -1.4], [4, 0.18, 1.6], [5, 0.06, -1.1], [6, 0.07, 0.9]];

  const active = stops
    .map(([r, amp, cents]) => ({ freq: f0 * r * Math.pow(2, cents / 1200), amp, phase: rng() * TWO_PI }))
    .filter((s) => s.freq >= 26 && s.freq <= SR * 0.42);

  const chiffFilter = new Biquad();
  chiffFilter.setBandpass(clamp(f0 * 2.4, 380, 2200), 2.4);
  const chiffLen = Math.min(numSamples, Math.round(0.14 * SR));
  const chiffAmp = isPedal ? 0.045 : 0.068;

  // Periodic tremulant strictly locked to 72 / 15 = 4.8 Hz
  const tremFreq = 72 / LOOP_SEC;
  const tremPitch = isPedal ? 0.0008 : 0.0018;
  const tremAmp = isPedal ? 0.025 : 0.048;

  for (let i = 0; i < numSamples; i++) {
    const tLocal = i / SR;
    let env = 1.0;
    if (i < atkSamples) {
      env = 0.5 - 0.5 * Math.cos(Math.PI * (i / atkSamples));
    } else if (i >= holdSamples) {
      const c = 0.5 + 0.5 * Math.cos(Math.PI * clamp((i - holdSamples) / relSamples, 0, 1));
      env = c * c;
    }

    const trem = Math.sin(TWO_PI * tremFreq * (startSec + tLocal));
    const pMod = 1 + trem * tremPitch;
    let sample = 0;
    for (let k = 0; k < active.length; k++) {
      const st = active[k];
      st.phase += (TWO_PI * st.freq * pMod) / SR;
      if (st.phase >= TWO_PI) st.phase -= TWO_PI;
      sample += Math.sin(st.phase) * st.amp;
    }
    if (i < chiffLen) {
      const cEnv = Math.sin(Math.PI * (i / chiffLen)) * Math.exp(-tLocal / 0.045);
      sample += chiffFilter.process(rng() * 2 - 1) * cEnv * chiffAmp;
    }
    out[i] = sample * env * (1 + trem * tremAmp) * level * 0.145;
  }
  return out;
}

function applyOrganSwellBox(bufL, bufR) {
  const lpL = new Biquad(), lpR = new Biquad();
  const hpL = new Biquad(), hpR = new Biquad();
  hpL.setHighpass(30, 0.7); hpR.setHighpass(30, 0.7);

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    if ((i & 31) === 0) {
      const phase = (i % LOOP_FRAMES) / LOOP_FRAMES;
      // Smooth 15s-periodic swell peaking dramatically in Bar 3 (G#dim7 shadow climb)
      const swell = clamp(0.5 + 0.46 * Math.sin(TWO_PI * (phase - 0.37)) + 0.18 * Math.sin(TWO_PI * (2 * phase - 0.22)), 0, 1);
      const cutoff = 560 + 1120 * Math.pow(swell, 1.5);
      const q = 0.72 + 0.36 * swell;
      lpL.setLowpass(cutoff, q);
      lpR.setLowpass(cutoff, q);
    }
    bufL[i] = hpL.process(lpL.process(bufL[i]));
    bufR[i] = hpR.process(lpR.process(bufR[i]));
  }
}

// ============================================================================
// 5. GHOSTLY 8-BIT MUSIC-BOX / PULSE ECHOES + PING-PONG DELAY
// ============================================================================
function polyBlep(t, dt) {
  if (t < dt) { const x = t / dt; return x + x - x * x - 1; }
  if (t > 1 - dt) { const x = (t - 1) / dt; return x * x + x + x + 1; }
  return 0;
}

function synthGhost8BitNote(midi, startBeat, velocity, durSec = 0.68) {
  const f0 = midiToFreq(midi);
  const startSec = startBeat * BEAT_SEC;
  const numSamples = Math.ceil(durSec * SR);
  const out = new Float64Array(numSamples);

  const vibFreq = 90 / LOOP_SEC; // 6.0 Hz exact
  const lp = new Biquad(); lp.setLowpass(5400, 0.85);
  const hp = new Biquad(); hp.setHighpass(380, 0.7);
  const atkSamples = Math.round(0.004 * SR);
  let phase = 0;

  for (let i = 0; i < numSamples; i++) {
    const t = i / SR;
    const vibDepth = clamp((t - 0.08) / 0.22, 0, 1) * 0.0042;
    const dt = (f0 * (1 + Math.sin(TWO_PI * vibFreq * (startSec + t)) * vibDepth)) / SR;
    phase += dt;
    if (phase >= 1) phase -= 1;

    // Band-limited 25% pulse + 4-bit quantized NES triangle
    let pulse = phase < 0.25 ? 1 : -1;
    pulse += polyBlep(phase, dt) - polyBlep((phase + 0.75) % 1, dt);
    const triRaw = phase < 0.5 ? (4 * phase - 1) : (3 - 4 * phase);
    const tri4Bit = Math.round(triRaw * 7.5) / 7.5;

    const atk = i < atkSamples ? (i / atkSamples) : 1.0;
    const env = atk * (0.65 * Math.exp(-t / 0.15) + 0.35 * Math.exp(-t / 0.40));
    out[i] = hp.process(lp.process((pulse * 0.44 + tri4Bit * 0.56) * env)) * velocity * 0.135;
  }
  return out;
}

function applyGhostPingPongDelay(bufL, bufR) {
  const dL = Math.round(BEAT_SEC * 0.75 * SR); // Dotted 8th
  const dR = Math.round(BEAT_SEC * 0.50 * SR); // 8th
  const lineL = new Float64Array(dL), lineR = new Float64Array(dR);
  let pL = 0, pR = 0, dampL = 0, dampR = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const inL = bufL[i], inR = bufR[i];
    dampL += 0.28 * (lineL[pL] - dampL);
    dampR += 0.28 * (lineR[pR] - dampR);
    lineL[pL] = inL + dampR * 0.44;
    lineR[pR] = inR + dampL * 0.44;
    bufL[i] = inL + dampL * 0.60;
    bufR[i] = inR + dampR * 0.60;
    if (++pL >= dL) pL = 0;
    if (++pR >= dR) pR = 0;
  }
}

// ============================================================================
// 6. SUBTLE NOCTURNAL CRYPT BREATH & BOWED METALLIC SHIMMER
// ============================================================================
function addCryptAmbience(bufL, bufR) {
  const rng = createRng(19220304);
  const xfadeLen = Math.round(1.5 * SR);
  const rawL = new Float64Array(LOOP_FRAMES + xfadeLen);
  const rawR = new Float64Array(LOOP_FRAMES + xfadeLen);
  let b0L = 0, b1L = 0, b2L = 0, brL = 0, b0R = 0, b1R = 0, b2R = 0, brR = 0;

  for (let i = 0; i < rawL.length; i++) {
    const wL = rng() * 2 - 1, wR = rng() * 2 - 1;
    b0L = 0.997 * b0L + wL * 0.029; b1L = 0.985 * b1L + wL * 0.032;
    b2L = 0.950 * b2L + wL * 0.048; brL = 0.994 * brL + wL * 0.035;
    rawL[i] = (b0L + b1L + b2L) * 0.45 + brL * 0.55;

    b0R = 0.997 * b0R + wR * 0.029; b1R = 0.985 * b1R + wR * 0.032;
    b2R = 0.950 * b2R + wR * 0.048; brR = 0.994 * brR + wR * 0.035;
    rawR[i] = (b0R + b1R + b2R) * 0.45 + brR * 0.55;
  }

  // Exact 15s equal-power circular noise table
  const loopL = new Float64Array(LOOP_FRAMES), loopR = new Float64Array(LOOP_FRAMES);
  for (let i = 0; i < LOOP_FRAMES; i++) {
    if (i < xfadeLen) {
      const a = (i / xfadeLen) * 0.5 * Math.PI;
      loopL[i] = rawL[i] * Math.sin(a) + rawL[LOOP_FRAMES + i] * Math.cos(a);
      loopR[i] = rawR[i] * Math.sin(a) + rawR[LOOP_FRAMES + i] * Math.cos(a);
    } else {
      loopL[i] = rawL[i]; loopR[i] = rawR[i];
    }
  }

  // Bowed metallic shimmer frequencies quantized to k / 15 Hz (0 phase discontinuity!)
  const qHz = (hz) => Math.round(hz * LOOP_SEC) / LOOP_SEC;
  const f1 = qHz(midiToFreq(74)), f2 = qHz(midiToFreq(81));
  const f3 = qHz(midiToFreq(80)), f4 = qHz(midiToFreq(86) * 1.003);
  const bpL = new Biquad(), bpR = new Biquad();

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const li = i % LOOP_FRAMES;
    const phase = li / LOOP_FRAMES, t = li / SR;
    if ((i & 63) === 0) {
      bpL.setBandpass(175 + 155 * (0.5 + 0.5 * Math.sin(TWO_PI * phase - 0.5)), 2.2);
      bpR.setBandpass(210 + 170 * (0.5 + 0.5 * Math.sin(TWO_PI * 2 * phase + 0.9)), 2.2);
    }

    const windL = bpL.process(loopL[li]) * 0.040;
    const windR = bpR.process(loopR[li]) * 0.040;

    const swell = 0.35 + 0.65 * Math.pow(0.5 + 0.5 * Math.sin(TWO_PI * (phase - 0.35)), 2);
    const triSw = Math.pow(0.5 + 0.5 * Math.sin(TWO_PI * (phase - 0.38)), 4);
    const s1 = Math.sin(TWO_PI * f1 * t), s2 = Math.sin(TWO_PI * f2 * t + 1.1);
    const s3 = Math.sin(TWO_PI * f3 * t + 2.3) * triSw * 0.85;
    const s4 = Math.sin(TWO_PI * f4 * t + 0.6) * 0.35;

    bufL[i] += windL + (s1 * 0.55 + s3 * 0.55 + s4 * 0.30) * swell * (0.7 + 0.3 * Math.sin(TWO_PI * 3 * phase)) * 0.015;
    bufR[i] += windR + (s2 * 0.50 + s3 * 0.50 + s4 * 0.35) * swell * (0.7 + 0.3 * Math.cos(TWO_PI * 3 * phase)) * 0.015;
  }
}

// ============================================================================
// 7. DEEP CATHEDRAL REVERB (8-CHANNEL HADAMARD FDN, RT60 = 3.7s)
// ============================================================================
function applyCathedralReverb(dryL, dryR, sendL, sendR, wetGain) {
  const preLen = Math.round(0.028 * SR);
  const preL = new Float64Array(preLen), preR = new Float64Array(preLen);
  let preIdx = 0;

  const inHpL = new Biquad(), inHpR = new Biquad();
  const inLpL = new Biquad(), inLpR = new Biquad();
  inHpL.setHighpass(95, 0.7); inHpR.setHighpass(95, 0.7);
  inLpL.setLowpass(5800, 0.7); inLpR.setLowpass(5800, 0.7);

  const delays = [1733, 2081, 2447, 2833, 3221, 3583, 3917, 4219];
  const lines = delays.map((len) => new Float64Array(len));
  const ptrs = new Int32Array(8);
  const damp = new Float64Array(8);
  const gains = delays.map((len) => Math.pow(10, (-3 * (len / SR)) / 3.7));
  const dampAlpha = [0.30, 0.28, 0.26, 0.25, 0.24, 0.23, 0.22, 0.21];
  const invSqrt8 = 1 / Math.sqrt(8);

  const outL = new Float64Array(TOTAL_FRAMES), outR = new Float64Array(TOTAL_FRAMES);
  const y = new Float64Array(8), m = new Float64Array(8);

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const pInL = preL[preIdx], pInR = preR[preIdx];
    preL[preIdx] = inLpL.process(inHpL.process(sendL[i]));
    preR[preIdx] = inLpR.process(inHpR.process(sendR[i]));
    if (++preIdx >= preLen) preIdx = 0;

    for (let c = 0; c < 8; c++) {
      damp[c] += dampAlpha[c] * (lines[c][ptrs[c]] - damp[c]);
      y[c] = damp[c] * gains[c];
    }

    // 8-point orthonormal Walsh-Hadamard diffusion
    const a0 = y[0] + y[1], a1 = y[0] - y[1], a2 = y[2] + y[3], a3 = y[2] - y[3];
    const a4 = y[4] + y[5], a5 = y[4] - y[5], a6 = y[6] + y[7], a7 = y[6] - y[7];
    const b0 = a0 + a2, b1 = a1 + a3, b2 = a0 - a2, b3 = a1 - a3;
    const b4 = a4 + a6, b5 = a5 + a7, b6 = a4 - a6, b7 = a5 - a7;
    m[0] = (b0 + b4) * invSqrt8; m[1] = (b1 + b5) * invSqrt8;
    m[2] = (b2 + b6) * invSqrt8; m[3] = (b3 + b7) * invSqrt8;
    m[4] = (b0 - b4) * invSqrt8; m[5] = (b1 - b5) * invSqrt8;
    m[6] = (b2 - b6) * invSqrt8; m[7] = (b3 - b7) * invSqrt8;

    lines[0][ptrs[0]] = m[0] + pInL * 0.46;
    lines[1][ptrs[1]] = m[1] + pInR * 0.46;
    lines[2][ptrs[2]] = m[2] + pInL * 0.42;
    lines[3][ptrs[3]] = m[3] + pInR * 0.42;
    lines[4][ptrs[4]] = m[4] + (pInL + pInR) * 0.28;
    lines[5][ptrs[5]] = m[5] + (pInL - pInR) * 0.28;
    lines[6][ptrs[6]] = m[6] + pInR * 0.40;
    lines[7][ptrs[7]] = m[7] + pInL * 0.40;
    for (let c = 0; c < 8; c++) if (++ptrs[c] >= delays[c]) ptrs[c] = 0;

    // Orthogonal stereo cathedral output taps for wide cavernous depth
    const revL = (y[0] - y[2] + y[4] - y[6]) * 0.46;
    const revR = (y[1] - y[3] + y[5] - y[7]) * 0.46;
    outL[i] = dryL[i] + revL * wetGain;
    outR[i] = dryR[i] + revR * wetGain;
  }
  return [outL, outR];
}

// ============================================================================
// 8. 1922 FILM WARMTH: PERIODIC 1/15 Hz TAPE WOW, DC BLOCK & SOFT TANH
// ============================================================================
function applyFilmWarmthAndMaster(inL, inR) {
  const maxDelay = 512;
  const bufL = new Float64Array(maxDelay), bufR = new Float64Array(maxDelay);
  let wIdx = 0;

  const dcL = new Biquad(), dcR = new Biquad();
  const shelfL = new Biquad(), shelfR = new Biquad();
  const presL = new Biquad(), presR = new Biquad();
  dcL.setHighpass(16, 0.7071); dcR.setHighpass(16, 0.7071);
  shelfL.setHighShelf(8200, -1.8, 0.7); shelfR.setHighShelf(8200, -1.8, 0.7);
  presL.setPeaking(1650, 0.85, 1.8); presR.setPeaking(1650, 0.85, 1.8);

  const outL = new Float64Array(TOTAL_FRAMES), outR = new Float64Array(TOTAL_FRAMES);
  const drive = 1.16, invTanh = 1 / Math.tanh(drive);

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    bufL[wIdx] = inL[i];
    bufR[wIdx] = inR[i];

    // Whisper-subtle tape wow strictly locked to 1/15 Hz (+ faint 3/15 Hz patina)
    const phase = (i % LOOP_FRAMES) / LOOP_FRAMES;
    const delay = 128 + 26 * Math.sin(TWO_PI * phase) + 4.5 * Math.sin(TWO_PI * 3 * phase + 0.7);
    const rPos = wIdx - delay;
    const i0 = Math.floor(rPos), f = rPos - i0;
    const mask = maxDelay - 1;
    const m1 = (i0 - 1) & mask;
    const p0 = i0 & mask;
    const p1 = (i0 + 1) & mask;
    const p2 = (i0 + 2) & mask;

    const hermite = (b) => {
      const y0 = b[m1], y1 = b[p0], y2 = b[p1], y3 = b[p2];
      const c1 = 0.5 * (y2 - y0);
      const c2 = y0 - 2.5 * y1 + 2 * y2 - 0.5 * y3;
      const c3 = 0.5 * (y3 - y0) + 1.5 * (y1 - y2);
      return ((c3 * f + c2) * f + c1) * f + y1;
    };

    const sL = dcL.process(shelfL.process(presL.process(hermite(bufL))));
    const sR = dcR.process(shelfR.process(presR.process(hermite(bufR))));
    outL[i] = Math.tanh(sL * drive) * invTanh;
    outR[i] = Math.tanh(sR * drive) * invTanh;
    if (++wIdx >= maxDelay) wIdx = 0;
  }
  return [outL, outR];
}

// ============================================================================
// 9. MUSICAL SCORE — D HUNGARIAN MINOR (64 BPM, 4 BARS = 15.000s)
// ============================================================================
function buildScore() {
  const piano = [];
  const addP = (beat, midi, vel, holdBeats) => {
    // Keep deep sub-bass centered for tight L/R balance; widen mid/treble naturally
    const pan = midi < 40
      ? -0.06
      : clamp(((midi - 56) / 28) * 0.38, -0.26, 0.40);
    piano.push({ beat, midi, vel, holdBeats, pan });
  };
  const roll = (startBeat, notes, vel, holdBeats, spread = 0.052) => {
    notes.forEach((m, i) => {
      const v = vel * (0.90 + 0.14 * (i / Math.max(1, notes.length - 1)));
      addP(startBeat + i * spread, m, v, Math.max(0.4, holdBeats - i * spread));
    });
  };

  // BAR 1 (0–4): Dm(add9) — Ominous tolling D octave + lonely gothic theme
  addP(0.00, 26, 0.72, 3.85); addP(0.01, 38, 0.80, 3.85);
  roll(0.06, [45, 50, 53, 64], 0.48, 3.70, 0.055);
  [[1.5, 45, 0.30, 1.8], [2.0, 53, 0.34, 1.75], [2.5, 52, 0.30, 1.3], [3.0, 50, 0.33, 0.95], [3.5, 45, 0.28, 0.5]].forEach(a => addP(...a));
  [[1.0, 69, 0.72, 1.35], [2.0, 70, 0.68, 0.75], [2.5, 69, 0.58, 0.65], [3.0, 68, 0.70, 0.80], [3.5, 65, 0.56, 0.50], [3.75, 64, 0.50, 0.40]].forEach(a => addP(...a));

  // BAR 2 (4–8): Bbmaj7(#11) -> Gm(maj7) — Uncanny Transylvanian shift
  addP(4.00, 34, 0.68, 1.95); addP(4.01, 46, 0.74, 1.95);
  roll(4.05, [53, 57, 62, 64], 0.46, 1.85, 0.050);
  addP(5.00, 53, 0.32, 0.95); addP(5.50, 52, 0.29, 0.55);
  [[4.5, 65, 0.64, 0.75], [5.0, 69, 0.76, 0.85], [5.5, 74, 0.83, 1.05]].forEach(a => addP(...a));

  addP(6.00, 31, 0.68, 1.95); addP(6.01, 43, 0.74, 1.95);
  roll(6.05, [50, 54, 58], 0.47, 1.85, 0.050);
  addP(7.00, 50, 0.33, 0.95); addP(7.50, 46, 0.30, 0.55);
  [[6.0, 70, 0.72, 0.85], [6.667, 69, 0.60, 0.45], [7.0, 70, 0.56, 0.45], [7.333, 69, 0.54, 0.45], [7.5, 66, 0.60, 0.55], [7.75, 67, 0.54, 0.35]].forEach(a => addP(...a));

  // BAR 3 (8–12): G#dim7 — Creeping Nosferatu shadow climb & climax
  addP(8.00, 32, 0.74, 3.85); addP(8.01, 44, 0.82, 3.85);
  roll(8.05, [50, 53, 59], 0.54, 2.00, 0.048);
  [[8.75, 53, 0.36, 0.7], [9.25, 50, 0.38, 0.7], [9.75, 47, 0.40, 0.6]].forEach(a => addP(...a));
  roll(10.00, [44, 50, 53], 0.56, 1.85, 0.036);
  [[10.75, 47, 0.36, 0.65], [11.25, 50, 0.36, 0.65], [11.75, 53, 0.34, 0.40]].forEach(a => addP(...a));
  [[8.5, 68, 0.66, 0.80], [9.0, 71, 0.72, 0.80], [9.5, 74, 0.78, 0.85], [10.0, 77, 0.86, 1.10],
   [10.5, 76, 0.74, 0.75], [11.0, 74, 0.70, 0.50], [11.333, 76, 0.62, 0.42], [11.667, 74, 0.58, 0.45]].forEach(a => addP(...a));

  // BAR 4 (12–16): A7(b9) — Suspended breath & Hungarian-minor turnaround
  addP(12.00, 33, 0.70, 3.85); addP(12.01, 45, 0.78, 3.85);
  roll(12.05, [52, 55, 58, 61], 0.50, 3.70, 0.055);
  [[13.0, 52, 0.34, 1.5], [13.5, 58, 0.32, 1.4], [14.0, 55, 0.30, 1.4], [14.5, 52, 0.28, 1.3], [15.0, 45, 0.32, 1.15]].forEach(a => addP(...a));
  [[12.0, 73, 0.80, 1.35], [13.0, 70, 0.70, 0.90], [13.5, 69, 0.62, 0.85], [14.0, 67, 0.56, 0.80],
   [14.5, 65, 0.50, 0.75], [15.0, 64, 0.54, 1.05], [15.5, 61, 0.50, 0.80],
   [14.75, 76, 0.38, 1.25], [15.25, 73, 0.34, 1.15]].forEach(a => addP(...a));

  // CATHEDRAL PIPE ORGAN (alternating C/C# windchests, centered sub pedals)
  const organ = [
    // Bar 1: Dm(add9)
    [0.0, 4.05, 38, 0.84, true, -0.04], [0.0, 4.05, 45, 0.48, false, -0.48],
    [0.0, 4.05, 50, 0.50, false, 0.44], [0.0, 4.05, 53, 0.46, false, -0.56], [0.2, 3.85, 64, 0.28, false, 0.58],
    // Bar 2a: Bbmaj7(#11)
    [4.0, 2.05, 34, 0.80, true, 0.04],  [4.0, 2.05, 46, 0.44, false, -0.45],
    [4.0, 2.05, 53, 0.46, false, 0.48], [4.0, 2.05, 57, 0.42, false, -0.54], [4.0, 2.05, 64, 0.30, false, 0.58],
    // Bar 2b: Gm(maj7)
    [6.0, 2.05, 43, 0.82, true, -0.04], [6.0, 2.05, 50, 0.46, false, 0.46],
    [6.0, 2.05, 54, 0.44, false, -0.52], [6.0, 2.05, 58, 0.45, false, 0.54],
    // Bar 3: G#dim7 (swelling shadow climax)
    [8.0, 4.05, 44, 0.90, true, 0.04],  [8.0, 4.05, 50, 0.54, false, -0.52],
    [8.0, 4.05, 53, 0.56, false, 0.50], [8.0, 4.05, 59, 0.52, false, -0.58], [9.5, 2.55, 68, 0.30, false, 0.62],
    // Bar 4: A7(b9)
    [12.0, 4.02, 45, 0.84, true, -0.03], [12.0, 4.02, 52, 0.46, false, 0.46],
    [12.0, 4.02, 55, 0.40, false, -0.52], [12.0, 4.02, 58, 0.42, false, 0.56], [12.0, 4.02, 61, 0.44, false, -0.44],
  ].map(([beat, dur, midi, level, isPedal, pan]) => ({ beat, dur, midi, level, isPedal, pan }));

  // GHOSTLY 8-BIT MUSIC-BOX / PULSE ECHOES (wide high stereo whispers)
  const ghost8Bit = [
    [1.50, 81, 0.58, 0.72, 0.65], [1.75, 77, 0.48, -0.68, 0.60], [2.25, 76, 0.44, 0.76, 0.68], [3.25, 80, 0.52, -0.74, 0.62],
    [5.75, 86, 0.64, 0.76, 0.72], [6.25, 82, 0.54, -0.72, 0.65], [6.75, 81, 0.50, 0.68, 0.62], [7.25, 78, 0.46, -0.76, 0.65],
    [10.25, 89, 0.66, -0.80, 0.68], [10.50, 86, 0.58, 0.74, 0.64], [10.75, 83, 0.52, -0.70, 0.62], [11.25, 80, 0.50, 0.78, 0.65],
    [12.50, 85, 0.58, 0.72, 0.70], [13.00, 82, 0.50, -0.74, 0.66], [13.75, 81, 0.46, 0.68, 0.64],
    [14.50, 79, 0.42, -0.70, 0.62], [15.25, 76, 0.40, 0.74, 0.68], [15.75, 73, 0.38, -0.66, 0.72],
  ].map(([beat, midi, vel, pan, dur]) => ({ beat, midi, vel, pan, dur }));

  return { piano, organ, ghost8Bit };
}

// ============================================================================
// 10. WAV WRITER (16-BIT PCM STEREO, TPDF DITHERED)
// ============================================================================
function writeStereoWav16(filePath, left, right, sampleRate) {
  const numFrames = left.length;
  const dataSize = numFrames * 4;
  const buf = Buffer.alloc(44 + dataSize);

  buf.write('RIFF', 0); buf.writeUInt32LE(36 + dataSize, 4); buf.write('WAVE', 8);
  buf.write('fmt ', 12); buf.writeUInt32LE(16, 16); buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(2, 22); buf.writeUInt32LE(sampleRate, 24);
  buf.writeUInt32LE(sampleRate * 4, 28); buf.writeUInt16LE(4, 32); buf.writeUInt16LE(16, 34);
  buf.write('data', 36); buf.writeUInt32LE(dataSize, 40);

  const rng = createRng(991922);
  let off = 44;
  for (let i = 0; i < numFrames; i++) {
    const sL = clamp(left[i] + (rng() - rng()) / 32768, -1, 1);
    const sR = clamp(right[i] + (rng() - rng()) / 32768, -1, 1);
    buf.writeInt16LE(Math.round(sL * 32767), off);
    buf.writeInt16LE(Math.round(sR * 32767), off + 2);
    off += 4;
  }
  fs.writeFileSync(filePath, buf);
}

// ============================================================================
// 11. MAIN RENDER, MASTERING & VERIFICATION
// ============================================================================
function main() {
  const tStart = Date.now();
  console.log('=== Crimson Campus — Track #02: Nosferatu Silent-Film Nocturne ===');
  console.log(`Config: ${SR} Hz | 16-bit Stereo | ${BPM} BPM | ${LOOP_BARS} bars = ${LOOP_SEC.toFixed(3)}s (${LOOP_FRAMES} frames)`);

  const score = buildScore();
  const pianoL = new Float64Array(TOTAL_FRAMES), pianoR = new Float64Array(TOTAL_FRAMES);
  const organL = new Float64Array(TOTAL_FRAMES), organR = new Float64Array(TOTAL_FRAMES);
  const ghostL = new Float64Array(TOTAL_FRAMES), ghostR = new Float64Array(TOTAL_FRAMES);
  const cryptL = new Float64Array(TOTAL_FRAMES), cryptR = new Float64Array(TOTAL_FRAMES);

  // 1. Synthesize all 4 instrument layers across 3 continuous passes
  score.piano.forEach((n, idx) => {
    addNoteToPasses(pianoL, pianoR, synthPianoNote(n.midi, n.vel, n.holdBeats * BEAT_SEC, 1000 + idx * 37), n.beat, n.pan);
  });
  score.organ.forEach((v, idx) => {
    addNoteToPasses(organL, organR, synthOrganVoice(v.midi, v.beat, v.dur, v.level, v.isPedal, 5000 + idx * 53), v.beat, v.pan);
  });
  applyOrganSwellBox(organL, organR);

  score.ghost8Bit.forEach((g) => {
    addNoteToPasses(ghostL, ghostR, synthGhost8BitNote(g.midi, g.beat, g.vel, g.dur), g.beat, g.pan);
  });
  applyGhostPingPongDelay(ghostL, ghostR);
  addCryptAmbience(cryptL, cryptR);

  // 2. Mix stems + Cathedral Reverb send
  const dryL = new Float64Array(TOTAL_FRAMES), dryR = new Float64Array(TOTAL_FRAMES);
  const sendL = new Float64Array(TOTAL_FRAMES), sendR = new Float64Array(TOTAL_FRAMES);
  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const pL = pianoL[i] * 1.12, pR = pianoR[i] * 1.12;
    const oL = organL[i] * 0.64, oR = organR[i] * 0.64;
    const eL = ghostL[i] * 0.68, eR = ghostR[i] * 0.68;
    const cL = cryptL[i] * 0.65, cR = cryptR[i] * 0.65;
    dryL[i] = pL + oL + eL + cL;
    dryR[i] = pR + oR + eR + cR;
    sendL[i] = pL * 0.62 + oL * 0.92 + eL * 0.96 + cL * 0.50;
    sendR[i] = pR * 0.62 + oR * 0.92 + eR * 0.96 + cR * 0.50;
  }

  // 3. Deep Cathedral Reverb + 1922 Film Warmth Master Bus
  const [catL, catR] = applyCathedralReverb(dryL, dryR, sendL, sendR, 0.56);
  const [mastL, mastR] = applyFilmWarmthAndMaster(catL, catR);

  // 4. Extract Pass 3: [2 * LOOP_FRAMES .. 3 * LOOP_FRAMES)
  const passStart = (PASSES - 1) * LOOP_FRAMES;
  const loopL = mastL.slice(passStart, passStart + LOOP_FRAMES);
  const loopR = mastR.slice(passStart, passStart + LOOP_FRAMES);

  // Remove any sub-1e-6 residual DC offset
  let meanL = 0, meanR = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) { meanL += loopL[i]; meanR += loopR[i]; }
  meanL /= LOOP_FRAMES; meanR /= LOOP_FRAMES;
  for (let i = 0; i < LOOP_FRAMES; i++) { loopL[i] -= meanL; loopR[i] -= meanR; }

  // Normalize to -1.2 dBFS peak (~0.87096)
  let maxPeak = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const aL = Math.abs(loopL[i]), aR = Math.abs(loopR[i]);
    if (aL > maxPeak) maxPeak = aL;
    if (aR > maxPeak) maxPeak = aR;
  }
  const normGain = maxPeak > 0 ? Math.pow(10, -1.2 / 20) / maxPeak : 1.0;
  for (let i = 0; i < LOOP_FRAMES; i++) { loopL[i] *= normGain; loopR[i] *= normGain; }

  // Measure true wrap discontinuity between Pass 3 start and Pass 4 start
  const wrapErrL = Math.abs(mastL[passStart] - mastL[passStart + LOOP_FRAMES]) * normGain;
  const wrapErrR = Math.abs(mastR[passStart] - mastR[passStart + LOOP_FRAMES]) * normGain;
  let microBlendApplied = false;
  if (Math.max(wrapErrL, wrapErrR) > 0.002) {
    for (let i = 0; i < 32; i++) {
      const w = 0.5 - 0.5 * Math.cos(Math.PI * (i / 32));
      loopL[i] = (mastL[passStart + LOOP_FRAMES + i] - meanL) * normGain * (1 - w) + loopL[i] * w;
      loopR[i] = (mastR[passStart + LOOP_FRAMES + i] - meanR) * normGain * (1 - w) + loopR[i] * w;
    }
    microBlendApplied = true;
  }

  fs.mkdirSync(path.dirname(OUTPUT_WAV), { recursive: true });
  writeStereoWav16(OUTPUT_WAV, loopL, loopR, SR);

  // 5. Verification Metrics
  let nanInfCount = 0, peakL = 0, peakR = 0, sumSqL = 0, sumSqR = 0, dcL = 0, dcR = 0;
  let corrNum = 0;
  const barRmsDb = [];
  const barFrames = LOOP_FRAMES / 4;

  for (let b = 0; b < 4; b++) {
    let bSq = 0;
    for (let i = b * barFrames; i < (b + 1) * barFrames; i++) {
      const l = loopL[i], r = loopR[i];
      if (!Number.isFinite(l) || !Number.isFinite(r)) nanInfCount++;
      if (Math.abs(l) > peakL) peakL = Math.abs(l);
      if (Math.abs(r) > peakR) peakR = Math.abs(r);
      sumSqL += l * l; sumSqR += r * r; corrNum += l * r;
      bSq += 0.5 * (l * l + r * r);
      dcL += l; dcR += r;
    }
    barRmsDb.push((20 * Math.log10(Math.sqrt(bSq / barFrames) + 1e-12)).toFixed(2));
  }

  const seamDelta = Math.max(Math.abs(loopL[0] - loopL[LOOP_FRAMES - 1]), Math.abs(loopR[0] - loopR[LOOP_FRAMES - 1]));
  const peakDbfs = 20 * Math.log10(Math.max(peakL, peakR) + 1e-12);
  const rmsL = Math.sqrt(sumSqL / LOOP_FRAMES), rmsR = Math.sqrt(sumSqR / LOOP_FRAMES);
  const rmsDbfs = 20 * Math.log10(Math.sqrt(0.5 * (rmsL * rmsL + rmsR * rmsR)) + 1e-12);
  const stereoCorr = corrNum / (Math.sqrt(sumSqL * sumSqR) + 1e-12);

  console.log('\n--- Verification Report ---');
  console.log(`Output WAV:        ${OUTPUT_WAV}`);
  console.log(`File Size:         ${fs.statSync(OUTPUT_WAV).size} bytes (expected ${44 + LOOP_FRAMES * 4})`);
  console.log(`Format:            ${SR} Hz, 16-bit PCM Stereo`);
  console.log(`Duration:          ${(LOOP_FRAMES / SR).toFixed(6)} s (${LOOP_FRAMES} frames)`);
  console.log(`Peak Level:        ${peakDbfs.toFixed(3)} dBFS (L=${peakL.toFixed(4)}, R=${peakR.toFixed(4)})`);
  console.log(`RMS Level:         ${rmsDbfs.toFixed(3)} dBFS (L=${(20 * Math.log10(rmsL + 1e-12)).toFixed(2)}, R=${(20 * Math.log10(rmsR + 1e-12)).toFixed(2)})`);
  console.log(`Per-Bar RMS dBFS:  Bar1=${barRmsDb[0]} | Bar2=${barRmsDb[1]} | Bar3=${barRmsDb[2]} | Bar4=${barRmsDb[3]}`);
  console.log(`Stereo Corr:       ${stereoCorr.toFixed(3)}`);
  console.log(`DC Offset:         L=${(dcL / LOOP_FRAMES).toExponential(3)}, R=${(dcR / LOOP_FRAMES).toExponential(3)}`);
  console.log(`NaN / Inf Count:   ${nanInfCount}`);
  console.log(`Wrap Match Error:  L=${wrapErrL.toExponential(3)}, R=${wrapErrR.toExponential(3)}`);
  console.log(`Loop Seam Delta:   ${seamDelta.toFixed(6)} (max |first - last|, target < 0.015)`);
  console.log(`Micro-Blend Used:  ${microBlendApplied}`);
  console.log(`Render Time:       ${((Date.now() - tStart) / 1000).toFixed(2)} s`);
}

main();
