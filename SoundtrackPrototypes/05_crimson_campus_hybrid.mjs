#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #5
 * "Crimson Campus Dark Synth-Baroque" (Full Hybrid: Felt Gothic Piano + Baroque Clavecin
 * + Nosferatu Organ/Formant Choir + 8-Bit Pulse Arp & Sub-Bass + Gothic-Retro Percussion)
 *
 * Key: D Minor / D Harmonic Minor (D, E, F, G, A, Bb, C#) — matches RetroAmbienceSynth D2/A2/D3/F3
 * Tempo: 128 BPM | 4/4 | 8 bars = 15.000000 s exact (661,500 frames @ 44100 Hz, 16-bit stereo)
 * Seamless Loop Engineering: Continuous 2-pass render (30.000s = 1,323,000 frames) -> extract Pass 2
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

// 1. GLOBAL TIMING & CONSTANTS
const SAMPLE_RATE = 44100;
const BPM = 128;
const BEAT_SEC = 60 / BPM;                              // 0.46875 s
const BAR_SEC = BEAT_SEC * 4;                           // 1.875 s
const BARS_PER_LOOP = 8;
const LOOP_SEC = BAR_SEC * BARS_PER_LOOP;               // 15.000000 s
const LOOP_FRAMES = Math.round(SAMPLE_RATE * LOOP_SEC); // 661,500 frames exact
const PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * PASSES;              // 1,323,000 frames (30.000 s)
const TWO_PI = Math.PI * 2;
const OUT_WAV = path.join(__dirname, '05_crimson_campus_hybrid.wav');

// 2. MATH, TUNING, PRNG & ANTI-ALIASED OSCILLATORS
const midiToFreq = (m) => 440 * Math.pow(2, (m - 69) / 12);
const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);

function makeRng(seed) {
  let s = (seed >>> 0) || 0x9e3779b9;
  return () => {
    s ^= s << 13; s ^= s >>> 17; s ^= s << 5;
    return ((s >>> 0) / 4294967296) * 2 - 1;
  };
}

function panGains(pan) {
  const a = (clamp(pan, -1, 1) + 1) * 0.25 * Math.PI;
  return [Math.cos(a), Math.sin(a)];
}

function polyBlep(t, dt) {
  if (t < dt) { const x = t / dt; return x + x - x * x - 1.0; }
  if (t > 1.0 - dt) { const x = (t - 1.0) / dt; return x * x + x + x + 1.0; }
  return 0.0;
}

const blepSaw = (ph, dt) => (2.0 * ph - 1.0) - polyBlep(ph, dt);
function blepPulse(ph, dt, duty) {
  let v = (ph < duty ? 1.0 : -1.0) + polyBlep(ph, dt);
  let sh = ph - duty; if (sh < 0) sh += 1.0;
  return v - polyBlep(sh, dt);
}

// 3. BIQUAD FILTER (RBJ AUDIO EQ COOKBOOK)
class Biquad {
  constructor() { this.b0 = 1; this.b1 = this.b2 = this.a1 = this.a2 = this.x1 = this.x2 = this.y1 = this.y2 = 0; }
  setLowpass(freq, q = 0.7071) {
    const w0 = TWO_PI * clamp(freq, 15, SAMPLE_RATE * 0.45) / SAMPLE_RATE;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha;
    this.b0 = ((1 - cw) * 0.5) / a0; this.b1 = (1 - cw) / a0; this.b2 = this.b0;
    this.a1 = (-2 * cw) / a0; this.a2 = (1 - alpha) / a0; return this;
  }
  setHighpass(freq, q = 0.7071) {
    const w0 = TWO_PI * clamp(freq, 10, SAMPLE_RATE * 0.45) / SAMPLE_RATE;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha;
    this.b0 = ((1 + cw) * 0.5) / a0; this.b1 = -(1 + cw) / a0; this.b2 = this.b0;
    this.a1 = (-2 * cw) / a0; this.a2 = (1 - alpha) / a0; return this;
  }
  setBandpass(freq, q = 2.0) {
    const w0 = TWO_PI * clamp(freq, 30, SAMPLE_RATE * 0.45) / SAMPLE_RATE;
    const cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha;
    this.b0 = alpha / a0; this.b1 = 0; this.b2 = -alpha / a0;
    this.a1 = (-2 * cw) / a0; this.a2 = (1 - alpha) / a0; return this;
  }
  setPeaking(freq, q, gainDb) {
    const w0 = TWO_PI * clamp(freq, 20, SAMPLE_RATE * 0.45) / SAMPLE_RATE;
    const A = Math.pow(10, gainDb / 40), cw = Math.cos(w0), alpha = Math.sin(w0) / (2 * q), a0 = 1 + alpha / A;
    this.b0 = (1 + alpha * A) / a0; this.b1 = (-2 * cw) / a0; this.b2 = (1 - alpha * A) / a0;
    this.a1 = (-2 * cw) / a0; this.a2 = (1 - alpha / A) / a0; return this;
  }
  setHighShelf(freq, gainDb, slope = 0.7071) {
    const w0 = TWO_PI * clamp(freq, 40, SAMPLE_RATE * 0.45) / SAMPLE_RATE;
    const A = Math.pow(10, gainDb / 40), cw = Math.cos(w0), sw = Math.sin(w0);
    const alpha = (sw / 2) * Math.sqrt((A + 1 / A) * (1 / slope - 1) + 2);
    const tsa = 2 * Math.sqrt(A) * alpha, a0 = (A + 1) - (A - 1) * cw + tsa;
    this.b0 = (A * ((A + 1) + (A - 1) * cw + tsa)) / a0;
    this.b1 = (-2 * A * ((A - 1) + (A + 1) * cw)) / a0;
    this.b2 = (A * ((A + 1) + (A - 1) * cw - tsa)) / a0;
    this.a1 = (2 * ((A - 1) - (A + 1) * cw)) / a0;
    this.a2 = ((A + 1) - (A - 1) * cw - tsa) / a0; return this;
  }
  process(x) {
    const y = this.b0 * x + this.b1 * this.x1 + this.b2 * this.x2 - this.a1 * this.y1 - this.a2 * this.y2;
    this.x2 = this.x1; this.x1 = x; this.y2 = this.y1; this.y1 = y; return y;
  }
}

class StereoBiquad {
  constructor() { this.L = new Biquad(); this.R = new Biquad(); }
  setLowpass(f, q) { this.L.setLowpass(f, q); this.R.setLowpass(f, q); return this; }
  setHighpass(f, q) { this.L.setHighpass(f, q); this.R.setHighpass(f, q); return this; }
  setPeaking(f, q, db) { this.L.setPeaking(f, q, db); this.R.setPeaking(f, q, db); return this; }
  setHighShelf(f, db, s) { this.L.setHighShelf(f, db, s); this.R.setHighShelf(f, db, s); return this; }
}

// 4. STEREO BUSES (2 FULL PASSES = 30.000s)
const makeBus = () => ({ L: new Float64Array(TOTAL_FRAMES), R: new Float64Array(TOTAL_FRAMES) });
const busPiano = makeBus();
const busClavecin = makeBus();
const busArp = makeBus();
const busBass = makeBus();
const busOrganChoir = makeBus();
const busDrums = makeBus();
const busDrumVerbSend = makeBus();
const sidechainTrig = new Float64Array(TOTAL_FRAMES);

const beatToSample = (pass, bar, beatOffset) =>
  Math.round((pass * LOOP_SEC + bar * BAR_SEC + beatOffset * BEAT_SEC) * SAMPLE_RATE);

// 5. PROCEDURAL INSTRUMENTS

/** 5.1 Moody Felt Gothic Piano: upright felt hammer, inharmonic dual strings, partial-dependent decay */
function renderFeltPianoNote(bus, startSample, midi, durBeats, velocity, pan, isMelody = false, seed = 1) {
  const freq = midiToFreq(midi);
  const durSec = durBeats * BEAT_SEC;
  const relSec = isMelody ? 0.55 : 0.42;
  const totalSamples = Math.min(Math.ceil((durSec + relSec) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (totalSamples <= 0 || startSample < 0) return;

  const holdSamples = Math.floor(durSec * SAMPLE_RATE);
  const [gL, gR] = panGains(pan);
  const rng = makeRng(seed);
  const B = 0.00018;
  const numPartials = isMelody ? 7 : 6;
  const pFreqs = new Float64Array(numPartials);
  const pAmps = new Float64Array(numPartials);
  const pDecays = new Float64Array(numPartials);
  const phA = new Float64Array(numPartials);
  const phB = new Float64Array(numPartials);
  const brightScale = isMelody ? 0.85 + 0.35 * velocity : 0.65 + 0.25 * velocity;
  const pitchDecay = Math.pow(freq / 261.63, 0.35);

  for (let p = 0; p < numPartials; p++) {
    const n = p + 1;
    const f = n * freq * Math.sqrt(1 + B * n * n);
    if (f >= SAMPLE_RATE * 0.44) continue;
    pFreqs[p] = f;
    let amp = Math.pow(n, isMelody ? -1.42 : -1.58) * (n === 1 ? 1.0 : brightScale);
    if (n === 2) amp *= 1.12;
    if (n === 3) amp *= 0.92;
    pAmps[p] = amp;
    pDecays[p] = (0.72 + 0.58 * n * n * 0.22) * pitchDecay;
  }

  const hammerLp = new Biquad().setLowpass(isMelody ? 1100 : 750, 0.8);
  const atkSamples = Math.max(1, Math.round((isMelody ? 0.0065 : 0.009) * SAMPLE_RATE));
  const ampScale = velocity * (isMelody ? 0.27 : 0.122);
  const invSr = 1 / SAMPLE_RATE;

  for (let i = 0; i < totalSamples; i++) {
    const t = i * invSr;
    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const rel = i > holdSamples ? Math.exp(-((i - holdSamples) * invSr) / (relSec * 0.24)) : 1.0;
    let sig = 0.0;
    for (let p = 0; p < numPartials; p++) {
      const a = pAmps[p]; if (a === 0) continue;
      const dp = TWO_PI * pFreqs[p] * invSr;
      phA[p] += dp; phB[p] += dp * 1.00045;
      sig += a * Math.exp(-pDecays[p] * t) * (0.6 * Math.sin(phA[p]) + 0.4 * Math.sin(phB[p]));
    }
    if (i < 700) {
      const hEnv = Math.exp(-t / 0.0042) * (1 - Math.exp(-t / 0.0008));
      sig += hammerLp.process(rng()) * hEnv * 0.34 * velocity;
    }
    const out = sig * atk * rel * ampScale;
    const idx = startSample + i;
    bus.L[idx] += out * gL; bus.R[idx] += out * gR;
  }
}

/** 5.2 Sparkling Baroque Clavecin (Harpsichord): Karplus-Strong 8'+4' coupled strings, quill bridge comb */
function renderClavecinNote(bus, startSample, midi, durBeats, velocity, pan, seed = 1) {
  const freq = midiToFreq(midi);
  const durSec = durBeats * BEAT_SEC;
  const totalSamples = Math.min(Math.ceil((durSec + 0.14) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (totalSamples <= 0 || startSample < 0) return;

  const holdSamples = Math.floor(durSec * SAMPLE_RATE);
  const [gL, gR] = panGains(pan);
  const rng = makeRng(seed);

  const exactDelay = SAMPLE_RATE / freq;
  const dInt = Math.floor(exactDelay), dFrac = exactDelay - dInt, bufLen = dInt + 3;
  const line = new Float64Array(bufLen);

  const exactDelay4 = SAMPLE_RATE / (freq * 2);
  const dInt4 = Math.floor(exactDelay4), dFrac4 = exactDelay4 - dInt4, bufLen4 = dInt4 + 3;
  const line4 = new Float64Array(bufLen4);

  const exc = new Float64Array(dInt);
  const excHp = new Biquad().setHighpass(520, 0.7);
  for (let i = 0; i < dInt; i++) {
    const tri = 1 - Math.abs((2 * i) / dInt - 1);
    exc[i] = excHp.process(rng()) * 0.78 + tri * 0.22;
  }
  const pluckOffset = Math.max(1, Math.round(dInt * 0.135));
  for (let i = 0; i < dInt; i++) {
    line[i] = (exc[i] - 0.72 * (i >= pluckOffset ? exc[i - pluckOffset] : 0)) * (0.75 + 0.25 * velocity);
  }
  for (let i = 0; i < dInt4; i++) line4[i] = exc[i % dInt] * 0.36;

  let ptr = 0, ptr4 = 0, lpPrev = 0, lpPrev4 = 0;
  const decay8 = clamp(0.9968 - (midi - 60) * 0.00009, 0.992, 0.9975);
  const decay4 = clamp(0.9935 - (midi - 60) * 0.00012, 0.986, 0.9945);
  const bodyHp = new Biquad().setHighpass(260, 0.7);
  const bodyRes = new Biquad().setPeaking(2450, 1.4, 3.0);
  const atkSamples = Math.max(1, Math.round(0.0025 * SAMPLE_RATE));
  const ampScale = velocity * 0.90;
  const invSr = 1 / SAMPLE_RATE;

  for (let i = 0; i < totalSamples; i++) {
    let r0 = ptr - dInt; if (r0 < 0) r0 += bufLen;
    let r1 = r0 - 1; if (r1 < 0) r1 += bufLen;
    const s8 = line[r0] * (1 - dFrac) + line[r1] * dFrac;
    line[ptr] = (0.74 * s8 + 0.26 * lpPrev) * decay8;
    lpPrev = s8; ptr = (ptr + 1) % bufLen;

    let r40 = ptr4 - dInt4; if (r40 < 0) r40 += bufLen4;
    let r41 = r40 - 1; if (r41 < 0) r41 += bufLen4;
    const s4 = line4[r40] * (1 - dFrac4) + line4[r41] * dFrac4;
    line4[ptr4] = (0.68 * s4 + 0.32 * lpPrev4) * decay4;
    lpPrev4 = s4; ptr4 = (ptr4 + 1) % bufLen4;

    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const rel = i > holdSamples ? Math.exp(-((i - holdSamples) * invSr) / 0.026) : 1.0;
    const out = bodyRes.process(bodyHp.process(s8 * 0.80 + s4 * 0.26)) * atk * rel * ampScale;
    const idx = startSample + i;
    bus.L[idx] += out * gL; bus.R[idx] += out * gR;
  }
}

/** 5.3 8-Bit 25% Pulse-Wave Darkwave Arpeggio */
function renderPulseArpNote(bus, startSample, midi, durBeats, velocity, pan) {
  const freq = midiToFreq(midi);
  const durSec = durBeats * BEAT_SEC;
  const totalSamples = Math.min(Math.ceil((durSec + 0.06) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (totalSamples <= 0 || startSample < 0) return;

  const [gL, gR] = panGains(pan);
  const lp = new Biquad().setLowpass(3400 + velocity * 1400, 1.15);
  const hp = new Biquad().setHighpass(260, 0.7);
  const atkSamples = Math.round(0.0022 * SAMPLE_RATE);
  const invSr = 1 / SAMPLE_RATE;
  let phase = 0;
  const ampScale = velocity * 0.275;

  for (let i = 0; i < totalSamples; i++) {
    const t = i * invSr;
    const duty = 0.25 + 0.03 * Math.sin(TWO_PI * (4 / LOOP_SEC) * ((startSample + i) * invSr));
    const pitchMod = i < 220 ? (1 + 0.008 * (1 - i / 220)) : 1.0;
    const dt = (freq * pitchMod) * invSr;
    phase += dt; if (phase >= 1.0) phase -= 1.0;

    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const env = Math.exp(-t / (durSec * 0.62));
    const cutTail = i > totalSamples - 200 ? (totalSamples - i) / 200 : 1.0;
    const sig = hp.process(lp.process(blepPulse(phase, dt, duty))) * atk * env * cutTail * ampScale;
    const idx = startSample + i;
    bus.L[idx] += sig * gL; bus.R[idx] += sig * gR;
  }
}

/** 5.4 Fat Hybrid Triangle / Sine-Overdrive Sub-Bass */
function renderHybridBassNote(bus, startSample, midi, durBeats, velocity) {
  const freq = midiToFreq(midi);
  const durSec = durBeats * BEAT_SEC;
  const totalSamples = Math.min(Math.ceil((durSec + 0.055) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (totalSamples <= 0 || startSample < 0) return;

  const holdSamples = Math.floor(durSec * SAMPLE_RATE);
  const atkSamples = Math.round(0.004 * SAMPLE_RATE);
  const invSr = 1 / SAMPLE_RATE;
  let phase = 0;
  const lp = new Biquad();
  const ampScale = velocity * 0.34;

  for (let i = 0; i < totalSamples; i++) {
    const t = i * invSr;
    const dt = freq * invSr;
    phase += dt; if (phase >= 1.0) phase -= 1.0;

    const subSine = Math.sin(TWO_PI * phase);
    const tri = 4 * Math.abs(phase - 0.5) - 1;
    const retroTri = Math.round(tri * 7) / 7;
    const driven = Math.tanh((retroTri * 0.65 + blepSaw(phase, dt) * 0.42) * (1.7 + 0.8 * velocity));
    if ((i & 7) === 0) lp.setLowpass(165 + (290 + 280 * velocity) * Math.exp(-t / 0.085), 1.35);

    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const rel = i > holdSamples ? Math.exp(-((i - holdSamples) * invSr) / 0.016) : 1.0;
    const sig = (subSine * 0.62 + lp.process(driven) * 0.48) * atk * rel * ampScale;
    const idx = startSample + i;
    bus.L[idx] += sig; bus.R[idx] += sig;
  }
}

/** 5.5 Tight Gothic-Retro Percussion (Heartbeat Sub-Kick, Lo-Fi 8-Bit Snare/Rim, Clockwork Hi-Hat) */
function renderKick(bus, trigBuf, startSample, velocity = 1.0) {
  const durSamples = Math.min(Math.ceil(0.24 * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (durSamples <= 0 || startSample < 0) return;
  if (startSample < TOTAL_FRAMES) trigBuf[startSample] = Math.max(trigBuf[startSample], velocity);

  let phase = 0;
  const atkSamples = Math.round(0.0018 * SAMPLE_RATE);
  const invSr = 1 / SAMPLE_RATE;
  const ampScale = velocity * 0.48;

  for (let i = 0; i < durSamples; i++) {
    const t = i * invSr;
    phase += TWO_PI * (44 + 98 * Math.exp(-t / 0.026)) * invSr;
    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const body = Math.sin(phase) * Math.exp(-t / 0.068);
    const click = Math.sin(TWO_PI * 980 * t) * Math.exp(-t / 0.0032) * 0.22;
    const out = Math.tanh((body + click) * 1.32) * atk * ampScale;
    const idx = startSample + i;
    bus.L[idx] += out; bus.R[idx] += out;
  }
}

function renderSnare(bus, verbBus, startSample, velocity = 0.85, isRim = false, seed = 1) {
  const durSamples = Math.min(Math.ceil((isRim ? 0.095 : 0.155) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (durSamples <= 0 || startSample < 0) return;

  const rng = makeRng(seed);
  const bp = new Biquad().setBandpass(isRim ? 2500 : 2100, isRim ? 1.8 : 0.95);
  const hp = new Biquad().setHighpass(900, 0.7);
  const atkSamples = Math.round(0.0012 * SAMPLE_RATE);
  const invSr = 1 / SAMPLE_RATE;
  let phase = 0, heldNoise = 0;
  const ampScale = velocity * (isRim ? 0.21 : 0.29);

  for (let i = 0; i < durSamples; i++) {
    const t = i * invSr;
    phase += TWO_PI * ((isRim ? 310 : 195) + 95 * Math.exp(-t / 0.012)) * invSr;
    if ((i & 1) === 0) heldNoise = rng();
    const noise = hp.process(bp.process(heldNoise));
    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const tone = (4 * Math.abs((phase / TWO_PI) % 1 - 0.5) - 1) * Math.exp(-t / (isRim ? 0.018 : 0.036)) * 0.55;
    const nEnv = Math.exp(-t / (isRim ? 0.024 : 0.056));
    const sig = Math.tanh((tone + noise * nEnv * (isRim ? 0.85 : 1.15)) * 1.15) * atk * ampScale;
    const idx = startSample + i;
    bus.L[idx] += sig; bus.R[idx] += sig;
    verbBus.L[idx] += sig * 0.26; verbBus.R[idx] += sig * 0.26;
  }
}

function renderHiHat(bus, verbBus, startSample, velocity = 0.5, isOpen = false, pan = 0.14, seed = 1) {
  const durSamples = Math.min(Math.ceil((isOpen ? 0.165 : 0.042) * SAMPLE_RATE), TOTAL_FRAMES - startSample);
  if (durSamples <= 0 || startSample < 0) return;

  const rng = makeRng(seed);
  const hp = new Biquad().setHighpass(isOpen ? 6200 : 7400, 0.8);
  const bp = new Biquad().setBandpass(9200, 1.4);
  const [gL, gR] = panGains(pan);
  const atkSamples = Math.round(0.0008 * SAMPLE_RATE);
  const invSr = 1 / SAMPLE_RATE;
  const ampScale = velocity * (isOpen ? 0.115 : 0.095);

  for (let i = 0; i < durSamples; i++) {
    const t = i * invSr;
    const atk = i < atkSamples ? (0.5 - 0.5 * Math.cos(Math.PI * i / atkSamples)) : 1.0;
    const env = Math.exp(-t / (isOpen ? 0.052 : 0.0115));
    const metal = (Math.sin(TWO_PI * 3180 * t) + Math.sin(TWO_PI * 4690 * t) + Math.sin(TWO_PI * 6820 * t)) * 0.14;
    const n = rng();
    const sig = (hp.process(n) * 0.72 + bp.process(n + metal) * 0.45) * atk * env * ampScale;
    const idx = startSample + i;
    bus.L[idx] += sig * gL; bus.R[idx] += sig * gR;
    if (isOpen) { verbBus.L[idx] += sig * gL * 0.22; verbBus.R[idx] += sig * gR * 0.22; }
  }
}

// 6. NOSFERATU SHADOW ORGAN & FORMANT CHOIR PAD (100% LOOP-PERIODIC 2-PASS RENDER)
function renderNosferatuOrganChoir(bus) {
  const slots = [
    { notes: [50, 57, 60, 64], swell: 0.44, vowel: 0.18 }, { notes: [50, 57, 60, 64], swell: 0.25, vowel: 0.06 }, // Bar 0 Dm9
    { notes: [48, 53, 57, 64], swell: 0.24, vowel: 0.06 }, { notes: [48, 53, 57, 64], swell: 0.28, vowel: 0.14 }, // Bar 1 Fmaj7/C
    { notes: [46, 53, 57, 62], swell: 0.36, vowel: 0.28 }, { notes: [46, 53, 57, 62], swell: 0.50, vowel: 0.44 }, // Bar 2 Bbmaj7
    { notes: [45, 52, 55, 62], swell: 0.72, vowel: 0.70 }, { notes: [45, 52, 55, 61], swell: 0.92, vowel: 0.94 }, // Bar 3 A7sus4->A7 Swell #1
    { notes: [50, 57, 62, 65], swell: 0.46, vowel: 0.36 }, { notes: [50, 57, 62, 65], swell: 0.30, vowel: 0.14 }, // Bar 4 Dm
    { notes: [43, 50, 53, 58], swell: 0.38, vowel: 0.24 }, { notes: [43, 50, 53, 58], swell: 0.52, vowel: 0.42 }, // Bar 5 Gm7
    { notes: [46, 52, 55, 61], swell: 0.68, vowel: 0.64 }, { notes: [46, 52, 55, 61], swell: 0.82, vowel: 0.80 }, // Bar 6 Edim7/Bb
    { notes: [45, 52, 55, 61], swell: 0.92, vowel: 0.92 }, { notes: [45, 52, 58, 61], swell: 1.00, vowel: 1.00 }, // Bar 7 A7(b9) Swell #2
  ];

  const invSr = 1 / SAMPLE_RATE;
  const slotDur = BEAT_SEC * 2;
  const xfadeSamples = Math.round(0.24 * SAMPLE_RATE);
  const choirRawL = new Float64Array(TOTAL_FRAMES), choirRawR = new Float64Array(TOTAL_FRAMES);
  const organRawL = new Float64Array(TOTAL_FRAMES), organRawR = new Float64Array(TOTAL_FRAMES);

  // Integer cycles over 15.000s loop -> exact phase lock across seam!
  const vibRate1 = 76 / LOOP_SEC, vibRate2 = 81 / LOOP_SEC, driftRate = 3 / LOOP_SEC;

  for (let pass = 0; pass < PASSES; pass++) {
    for (let sIdx = 0; sIdx < slots.length; sIdx++) {
      const slot = slots[sIdx];
      const startSample = Math.round((pass * LOOP_SEC + sIdx * slotDur) * SAMPLE_RATE);
      const slotSamples = Math.round(slotDur * SAMPLE_RATE);
      const durSamples = Math.min(slotSamples + xfadeSamples, TOTAL_FRAMES - startSample);
      if (durSamples <= 0) continue;

      const nV = slot.notes.length;
      const phA = new Float64Array(nV), phB = new Float64Array(nV), phC = new Float64Array(nV), phSub = new Float64Array(nV);
      const freqs = slot.notes.map(midiToFreq);
      for (let v = 0; v < nV; v++) {
        phA[v] = (v * 0.23 + sIdx * 0.07) % 1.0;
        phB[v] = (phA[v] + 0.31) % 1.0;
        phC[v] = (phA[v] + 0.67) % 1.0;
        phSub[v] = (v * 0.19) % 1.0;
      }

      for (let i = 0; i < durSamples; i++) {
        const idx = startSample + i;
        const gT = idx * invSr;
        let env = 1.0;
        if (i < xfadeSamples) env = 0.5 - 0.5 * Math.cos(Math.PI * i / xfadeSamples);
        else if (i >= slotSamples) env = 0.5 + 0.5 * Math.cos(Math.PI * clamp((i - slotSamples) / xfadeSamples, 0, 1));

        const vib1 = 1 + 0.0042 * Math.sin(TWO_PI * vibRate1 * gT);
        const vib2 = 1 + 0.0038 * Math.sin(TWO_PI * vibRate2 * gT + 1.3);
        let cL = 0, cR = 0, oL = 0, oR = 0;

        for (let v = 0; v < nV; v++) {
          const f = freqs[v];
          const dtA = (f * vib1) * invSr, dtB = (f * 1.0036 * vib2) * invSr;
          const dtC = (f * 0.9964 * vib1) * invSr, dtSub = (f * 0.5) * invSr;
          phA[v] = (phA[v] + dtA) % 1.0; phB[v] = (phB[v] + dtB) % 1.0;
          phC[v] = (phC[v] + dtC) % 1.0; phSub[v] = (phSub[v] + dtSub) % 1.0;

          const sA = blepSaw(phA[v], dtA), sB = blepSaw(phB[v], dtB), sC = blepSaw(phC[v], dtC);
          cL += sA * 0.42 + sB * 0.45 + sC * 0.13;
          cR += sA * 0.42 + sC * 0.45 + sB * 0.13;

          const pipeFund = Math.sin(TWO_PI * phA[v]);
          const pipeSub = v < 2 ? Math.sin(TWO_PI * phSub[v]) * 0.48 : 0;
          const pipeQuint = v === 0 ? Math.sin(TWO_PI * ((phA[v] * 1.5) % 1)) * 0.24 : 0;
          const pipeMix = pipeFund * 0.55 + pipeSub + pipeQuint + sA * 0.16;
          const sp = (v % 2 === 0) ? 0.58 : 0.42;
          oL += pipeMix * sp; oR += pipeMix * (1 - sp);
        }
        choirRawL[idx] += cL * env; choirRawR[idx] += cR * env;
        organRawL[idx] += oL * env; organRawR[idx] += oR * env;
      }
    }
  }

  const f1L = new Biquad(), f2L = new Biquad(), f3L = new Biquad();
  const f1R = new Biquad(), f2R = new Biquad(), f3R = new Biquad();
  const organLpL = new Biquad().setLowpass(1450, 0.75);
  const organLpR = new Biquad().setLowpass(1450, 0.75);
  const envCoeff = 1 - Math.exp(-invSr / 0.18);
  let curSwell = slots[15].swell, curVowel = slots[15].vowel;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const t = i * invSr;
    const slot = slots[Math.min(15, Math.floor((t % LOOP_SEC) / slotDur))];
    curSwell += (slot.swell - curSwell) * envCoeff;
    curVowel += (slot.vowel - curVowel) * envCoeff;

    if ((i & 31) === 0) {
      const v = clamp(curVowel + 0.08 * Math.sin(TWO_PI * driftRate * t), 0, 1);
      const F1 = 310 + 330 * v, F2 = 720 + 400 * v, F3 = 2350 + 300 * v; // "Ooh" <-> "Aah"
      f1L.setBandpass(F1 * 0.985, 5.2); f2L.setBandpass(F2 * 1.015, 6.4); f3L.setBandpass(F3 * 0.990, 7.5);
      f1R.setBandpass(F1 * 1.015, 5.2); f2R.setBandpass(F2 * 0.985, 6.4); f3R.setBandpass(F3 * 1.010, 7.5);
    }

    const rL = choirRawL[i], rR = choirRawR[i];
    const cL = f1L.process(rL) * 1.05 + f2L.process(rL) * 0.72 + f3L.process(rL) * 0.34;
    const cR = f1R.process(rR) * 1.05 + f2R.process(rR) * 0.72 + f3R.process(rR) * 0.34;
    const choirGain = 0.068 + 0.255 * (curSwell * curSwell);
    const organGain = 0.052 + 0.088 * curSwell;
    bus.L[i] += cL * choirGain + organLpL.process(organRawL[i]) * organGain;
    bus.R[i] += cR * choirGain + organLpR.process(organRawR[i]) * organGain;
  }
}

// 7. COMPOSITION & SEQUENCING (8 BARS x 2 PASSES)
// Bar 0: Dm9 | Bar 1: Fmaj7/C | Bar 2: Bbmaj7 | Bar 3: A7sus4->A7 | Bar 4: Dm | Bar 5: Gm7 | Bar 6: Edim7/Bb | Bar 7: A7(b9)
const CHORD_VOICINGS = [
  { piano: [50, 53, 57, 60, 64], arp: [50, 53, 57, 60, 64, 60, 57, 53], bassRoot: 38, bassHigh: 50, bassPass: 45 },
  { piano: [48, 53, 57, 60, 64], arp: [48, 53, 57, 60, 64, 60, 57, 53], bassRoot: 36, bassHigh: 48, bassPass: 43 },
  { piano: [46, 50, 53, 57, 62], arp: [46, 50, 53, 57, 62, 57, 53, 50], bassRoot: 34, bassHigh: 46, bassPass: 41 },
  {
    pianoA: [45, 50, 52, 55, 57], pianoB: [45, 49, 52, 55, 57],
    arpA: [45, 50, 52, 55, 57, 55, 52, 50], arpB: [45, 49, 52, 55, 61, 55, 52, 49],
    bassRoot: 33, bassHigh: 45, bassPass: 37,
  },
  { piano: [50, 53, 57, 62],     arp: [50, 53, 57, 62, 65, 62, 57, 53], bassRoot: 38, bassHigh: 50, bassPass: 45 },
  { piano: [43, 46, 50, 53, 58], arp: [43, 46, 50, 53, 58, 53, 50, 46], bassRoot: 31, bassHigh: 43, bassPass: 38 },
  { piano: [46, 52, 55, 61],     arp: [46, 52, 55, 61, 64, 61, 55, 52], bassRoot: 34, bassHigh: 46, bassPass: 40 },
  { piano: [45, 49, 55, 58, 64], arp: [45, 49, 55, 58, 61, 58, 55, 49], bassRoot: 33, bassHigh: 45, bassPass: 37 },
];

// Haunting Midnight Felt Piano Melody: [bar, beatOffset, midi, durBeats, velocity]
const PIANO_MELODY = [
  // Bar 0 (Dm9)
  [0, 0.0, 69, 1.45, 0.88], [0, 1.5, 65, 0.48, 0.74], [0, 2.0, 64, 0.95, 0.80], [0, 3.0, 62, 0.48, 0.72], [0, 3.5, 64, 0.48, 0.76],
  // Bar 1 (Fmaj7/C)
  [1, 0.0, 65, 1.45, 0.85], [1, 1.5, 69, 0.48, 0.78], [1, 2.0, 67, 0.95, 0.82], [1, 3.0, 64, 0.95, 0.75],
  // Bar 2 (Bbmaj7)
  [2, 0.0, 62, 0.48, 0.74], [2, 0.5, 65, 0.48, 0.79], [2, 1.0, 69, 0.95, 0.86], [2, 2.0, 74, 1.45, 0.94], [2, 3.5, 72, 0.48, 0.80],
  // Bar 3 (A7sus4 -> A7)
  [3, 0.0, 69, 1.90, 0.86], [3, 2.0, 67, 0.48, 0.78], [3, 2.5, 65, 0.48, 0.76], [3, 3.0, 64, 0.48, 0.80], [3, 3.5, 61, 0.48, 0.84],
  // Bar 4 (Dm)
  [4, 0.0, 74, 1.45, 0.94], [4, 1.5, 69, 0.48, 0.80], [4, 2.0, 65, 0.95, 0.84], [4, 3.0, 69, 0.48, 0.78], [4, 3.5, 74, 0.48, 0.86],
  // Bar 5 (Gm7)
  [5, 0.0, 70, 1.45, 0.90], [5, 1.5, 74, 0.48, 0.84], [5, 2.0, 72, 0.48, 0.82], [5, 2.5, 70, 0.48, 0.80], [5, 3.0, 69, 0.48, 0.78], [5, 3.5, 67, 0.48, 0.76],
  // Bar 6 (Edim7/Bb)
  [6, 0.0, 67, 0.95, 0.84], [6, 1.0, 70, 0.95, 0.88], [6, 2.0, 73, 1.45, 0.96], [6, 3.5, 70, 0.48, 0.84],
  // Bar 7 (A7b9 -> resolves C#5 -> Bb4 -> Bar 0 A4!)
  [7, 0.0, 69, 0.95, 0.88], [7, 1.0, 67, 0.48, 0.78], [7, 1.5, 65, 0.48, 0.76], [7, 2.0, 64, 0.95, 0.82], [7, 3.0, 73, 0.48, 0.90], [7, 3.5, 70, 0.48, 0.86],
];

// Sparkling Baroque Clavecin (Harpsichord): [bar, beatOffset, midi, durBeats, velocity]
const CLAVECIN_NOTES = [
  // Bar 0 (Dm9) — delicate baroque grace notes
  [0, 0.0, 77, 0.45, 0.62], [0, 2.5, 72, 0.25, 0.50], [0, 2.75, 76, 0.25, 0.56],
  [0, 3.0, 77, 0.45, 0.62], [0, 3.5, 76, 0.25, 0.52], [0, 3.75, 72, 0.25, 0.55],
  // Bar 1 (Fmaj7/C) — syncopated baroque answer
  [1, 0.5, 72, 0.35, 0.52], [1, 1.5, 76, 0.35, 0.56], [1, 2.5, 72, 0.24, 0.54], [1, 2.75, 76, 0.24, 0.58],
  [1, 3.0, 77, 0.24, 0.64], [1, 3.25, 76, 0.24, 0.58], [1, 3.5, 72, 0.24, 0.55], [1, 3.75, 69, 0.24, 0.58],
  // Bar 2 (Bbmaj7) — lively 16th-note ornamentations
  [2, 0.25, 70, 0.24, 0.62], [2, 0.5, 74, 0.24, 0.68], [2, 0.75, 77, 0.24, 0.72], [2, 1.0, 81, 0.35, 0.78],
  [2, 1.5, 77, 0.24, 0.68], [2, 1.75, 74, 0.24, 0.64], [2, 2.5, 69, 0.24, 0.60], [2, 2.75, 70, 0.24, 0.64],
  [2, 3.0, 74, 0.24, 0.70], [2, 3.25, 77, 0.24, 0.74], [2, 3.5, 74, 0.24, 0.68], [2, 3.75, 69, 0.24, 0.66],
  // Bar 3 (A7sus4 -> A7) — baroque flourish launching into Bar 4
  [3, 0.0, 74, 0.24, 0.70], [3, 0.25, 76, 0.24, 0.66], [3, 0.5, 79, 0.24, 0.72], [3, 0.75, 81, 0.24, 0.76],
  [3, 1.0, 79, 0.24, 0.72], [3, 1.25, 76, 0.24, 0.68], [3, 1.5, 74, 0.24, 0.66], [3, 1.75, 76, 0.24, 0.68],
  [3, 2.0, 73, 0.24, 0.78], [3, 2.25, 76, 0.24, 0.74], [3, 2.5, 79, 0.24, 0.78], [3, 2.75, 76, 0.24, 0.72],
  [3, 3.0, 73, 0.24, 0.78], [3, 3.25, 76, 0.24, 0.82], [3, 3.5, 79, 0.24, 0.86], [3, 3.75, 81, 0.24, 0.90],
  // Bar 4 (Dm) — full Vivaldi-gothic 16th-note cascade
  [4, 0.0, 77, 0.24, 0.84], [4, 0.25, 74, 0.24, 0.72], [4, 0.5, 69, 0.24, 0.70], [4, 0.75, 65, 0.24, 0.66],
  [4, 1.0, 69, 0.24, 0.74], [4, 1.25, 74, 0.24, 0.78], [4, 1.5, 77, 0.24, 0.82], [4, 1.75, 81, 0.24, 0.86],
  [4, 2.0, 74, 0.24, 0.78], [4, 2.25, 69, 0.24, 0.70], [4, 2.5, 65, 0.24, 0.68], [4, 2.75, 69, 0.24, 0.72],
  [4, 3.0, 74, 0.24, 0.78], [4, 3.25, 77, 0.24, 0.82], [4, 3.5, 81, 0.24, 0.86], [4, 3.75, 77, 0.24, 0.78],
  // Bar 5 (Gm7) — dancing gothic counterpoint
  [5, 0.0, 79, 0.24, 0.84], [5, 0.25, 74, 0.24, 0.72], [5, 0.5, 70, 0.24, 0.70], [5, 0.75, 67, 0.24, 0.66],
  [5, 1.0, 70, 0.24, 0.74], [5, 1.25, 74, 0.24, 0.78], [5, 1.5, 77, 0.24, 0.82], [5, 1.75, 79, 0.24, 0.86],
  [5, 2.0, 77, 0.24, 0.80], [5, 2.25, 74, 0.24, 0.72], [5, 2.5, 70, 0.24, 0.70], [5, 2.75, 74, 0.24, 0.74],
  [5, 3.0, 77, 0.24, 0.78], [5, 3.25, 74, 0.24, 0.72], [5, 3.5, 70, 0.24, 0.70], [5, 3.75, 67, 0.24, 0.72],
  // Bar 6 (Edim7/Bb) — symmetrical diminished arpeggios
  [6, 0.0, 76, 0.24, 0.86], [6, 0.25, 73, 0.24, 0.76], [6, 0.5, 70, 0.24, 0.74], [6, 0.75, 67, 0.24, 0.70],
  [6, 1.0, 70, 0.24, 0.76], [6, 1.25, 73, 0.24, 0.80], [6, 1.5, 76, 0.24, 0.84], [6, 1.75, 79, 0.24, 0.88],
  [6, 2.0, 82, 0.24, 0.92], [6, 2.25, 79, 0.24, 0.82], [6, 2.5, 76, 0.24, 0.78], [6, 2.75, 73, 0.24, 0.76],
  [6, 3.0, 76, 0.24, 0.80], [6, 3.25, 79, 0.24, 0.84], [6, 3.5, 76, 0.24, 0.80], [6, 3.75, 73, 0.24, 0.78],
  // Bar 7 (A7b9) — dark baroque turnaround back to Bar 0 Dm9
  [7, 0.0, 81, 0.24, 0.88], [7, 0.25, 76, 0.24, 0.76], [7, 0.5, 73, 0.24, 0.74], [7, 0.75, 69, 0.24, 0.70],
  [7, 1.0, 70, 0.24, 0.76], [7, 1.25, 73, 0.24, 0.80], [7, 1.5, 76, 0.24, 0.84], [7, 1.75, 79, 0.24, 0.88],
  [7, 2.0, 81, 0.24, 0.90], [7, 2.25, 79, 0.24, 0.82], [7, 2.5, 76, 0.24, 0.78], [7, 2.75, 73, 0.24, 0.76],
  [7, 3.0, 79, 0.24, 0.84], [7, 3.25, 76, 0.24, 0.80], [7, 3.5, 79, 0.24, 0.84], [7, 3.75, 76, 0.19, 0.82],
];

function sequenceAllInstruments() {
  console.log('1/4 Synthesizing Felt Piano, Baroque Clavecin, 8-Bit Arp, Hybrid Bass & Percussion (2 passes)...');
  const pianoHits = [
    { b: 0.0, dur: 0.72, vel: 0.72, roll: 0.014 }, { b: 0.75, dur: 0.65, vel: 0.48, roll: 0.008 },
    { b: 1.5, dur: 0.48, vel: 0.56, roll: 0.010 }, { b: 2.0,  dur: 0.92, vel: 0.66, roll: 0.012 },
    { b: 3.0, dur: 0.48, vel: 0.52, roll: 0.008 }, { b: 3.5,  dur: 0.48, vel: 0.58, roll: 0.010 },
  ];
  const arpAccents = [0.62, 0.46, 0.82, 0.50, 0.58, 0.44, 0.78, 0.56];

  for (let pass = 0; pass < PASSES; pass++) {
    // Piano Ostinato Chords
    for (let bar = 0; bar < BARS_PER_LOOP; bar++) {
      const ch = CHORD_VOICINGS[bar];
      for (let h = 0; h < pianoHits.length; h++) {
        const hit = pianoHits[h];
        const notes = (bar === 3) ? (hit.b < 2.0 ? ch.pianoA : ch.pianoB) : ch.piano;
        for (let nIdx = 0; nIdx < notes.length; nIdx++) {
          const s = beatToSample(pass, bar, hit.b) + Math.round(nIdx * hit.roll * SAMPLE_RATE);
          const pan = -0.34 + (nIdx / Math.max(1, notes.length - 1)) * 0.28;
          renderFeltPianoNote(busPiano, s, notes[nIdx], hit.dur, hit.vel * (nIdx === 0 ? 1.05 : 0.88), pan, false, 1000 + bar * 97 + h * 13 + nIdx);
        }
      }
    }
    // Piano Haunting Melody
    for (let m = 0; m < PIANO_MELODY.length; m++) {
      const [bar, b, midi, dur, vel] = PIANO_MELODY[m];
      renderFeltPianoNote(busPiano, beatToSample(pass, bar, b), midi, dur, vel, -0.06, true, 5000 + m * 31);
    }
    // Sparkling Baroque Clavecin
    for (let c = 0; c < CLAVECIN_NOTES.length; c++) {
      const [bar, b, midi, dur, vel] = CLAVECIN_NOTES[c];
      const pan = clamp(0.24 + (midi - 72) * 0.012, 0.14, 0.42);
      renderClavecinNote(busClavecin, beatToSample(pass, bar, b), midi, dur, vel, pan, 9000 + c * 37);
    }
    // 8-Bit 25% Pulse Arp
    for (let bar = 0; bar < BARS_PER_LOOP; bar++) {
      const ch = CHORD_VOICINGS[bar];
      for (let step = 0; step < 16; step++) {
        const arpList = (bar === 3) ? (step < 8 ? ch.arpA : ch.arpB) : ch.arp;
        const midi = arpList[step % arpList.length] + (step >= 8 && (step % 4 === 2) ? 12 : 0);
        const vel = arpAccents[step % 8] * (bar >= 4 ? 1.12 : 0.94);
        renderPulseArpNote(busArp, beatToSample(pass, bar, step * 0.25), midi, 0.22, vel, step % 2 === 0 ? -0.32 : 0.32);
      }
    }
    // Fat Hybrid Sub-Bass
    for (let bar = 0; bar < BARS_PER_LOOP; bar++) {
      const ch = CHORD_VOICINGS[bar];
      const bassPat = [
        [0.0, ch.bassRoot, 0.45, 1.00], [0.5, ch.bassHigh, 0.38, 0.74], [1.0, ch.bassRoot, 0.42, 0.88],
        [1.5, ch.bassHigh, 0.22, 0.70], [1.75, ch.bassRoot, 0.22, 0.78], [2.0, ch.bassRoot, 0.45, 0.96],
        [2.5, ch.bassHigh, 0.38, 0.76], [3.0, ch.bassRoot, 0.42, 0.88], [3.5, ch.bassPass, 0.44, 0.84],
      ];
      for (const [b, midi, dur, vel] of bassPat) renderHybridBassNote(busBass, beatToSample(pass, bar, b), midi, dur, vel);
    }
    // Tight Gothic-Retro Percussion
    for (let bar = 0; bar < BARS_PER_LOOP; bar++) {
      const isTurn = (bar === 3 || bar === 7), isHalf2 = bar >= 4;
      renderKick(busDrums, sidechainTrig, beatToSample(pass, bar, 0.0), 1.00);
      renderKick(busDrums, sidechainTrig, beatToSample(pass, bar, 2.0), 0.94);
      if (bar % 2 === 1) {
        renderKick(busDrums, sidechainTrig, beatToSample(pass, bar, 1.75), 0.66);
        renderKick(busDrums, sidechainTrig, beatToSample(pass, bar, 3.5), 0.78);
      } else if (isHalf2) {
        renderKick(busDrums, sidechainTrig, beatToSample(pass, bar, 2.75), 0.68);
      }

      renderSnare(busDrums, busDrumVerbSend, beatToSample(pass, bar, 1.0), isHalf2 ? 0.90 : 0.80, false, 20000 + bar * 17 + 1);
      renderSnare(busDrums, busDrumVerbSend, beatToSample(pass, bar, 3.0), isHalf2 ? 0.94 : 0.84, false, 20000 + bar * 17 + 2);
      renderSnare(busDrums, busDrumVerbSend, beatToSample(pass, bar, 2.5), 0.42, true, 20000 + bar * 17 + 3);
      if (isTurn) {
        renderSnare(busDrums, busDrumVerbSend, beatToSample(pass, bar, 3.5), 0.56, true, 20000 + bar * 17 + 4);
        renderSnare(busDrums, busDrumVerbSend, beatToSample(pass, bar, 3.75), 0.74, false, 20000 + bar * 17 + 5);
      }

      const barGain = bar < 2 ? 0.72 : (isHalf2 ? 1.00 : 0.86);
      for (let step = 0; step < 16; step++) {
        const isOpen = isTurn && step === 14;
        const vel = isOpen ? 0.72 : (step % 4 === 2 ? 0.66 : (step % 4 === 0 ? 0.36 : 0.22));
        renderHiHat(busDrums, busDrumVerbSend, beatToSample(pass, bar, step * 0.25), vel * barGain, isOpen, step % 2 === 0 ? 0.16 : 0.08, 30000 + bar * 31 + step);
      }
    }
  }

  console.log('2/4 Synthesizing Nosferatu Shadow Organ & Formant Choir Pad (2 passes)...');
  renderNosferatuOrganChoir(busOrganChoir);
}

// 8. EFFECTS: TEMPO-SYNCED PING-PONG DELAY & GOTHIC HALL STEREO REVERB
class StereoPingPongDelay {
  constructor(lenL, lenR, fb = 0.34) {
    this.lenL = Math.max(1, Math.round(lenL)); this.lenR = Math.max(1, Math.round(lenR));
    this.bufL = new Float64Array(this.lenL); this.bufR = new Float64Array(this.lenR);
    this.idxL = 0; this.idxR = 0; this.fb = fb;
    this.lpL = new Biquad().setLowpass(3600, 0.7); this.lpR = new Biquad().setLowpass(3600, 0.7);
  }
  process(inL, inR) {
    const outL = this.bufL[this.idxL], outR = this.bufR[this.idxR];
    this.bufL[this.idxL] = inL + this.lpL.process(outR) * this.fb;
    this.bufR[this.idxR] = inR + this.lpR.process(outL) * this.fb;
    this.idxL = (this.idxL + 1) % this.lenL; this.idxR = (this.idxR + 1) % this.lenR;
    return [outL, outR];
  }
}

class GothicHallReverb {
  constructor() {
    const combL = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], apL = [556, 441, 341, 225], sp = 23;
    this.combsL = combL.map(n => ({ buf: new Float64Array(n), idx: 0, store: 0 }));
    this.combsR = combL.map(n => ({ buf: new Float64Array(n + sp), idx: 0, store: 0 }));
    this.apsL = apL.map(n => ({ buf: new Float64Array(n), idx: 0 }));
    this.apsR = apL.map(n => ({ buf: new Float64Array(n + sp), idx: 0 }));
    this.preLen = Math.round(0.022 * SAMPLE_RATE);
    this.preL = new Float64Array(this.preLen); this.preR = new Float64Array(this.preLen); this.preIdx = 0;
    this.fb = 0.835; this.damp1 = 0.32; this.damp2 = 0.68;
    this.wetHpL = new Biquad().setHighpass(190, 0.7); this.wetHpR = new Biquad().setHighpass(190, 0.7);
    this.wetLpL = new Biquad().setLowpass(5400, 0.7); this.wetLpR = new Biquad().setLowpass(5400, 0.7);
  }
  processChannel(input, combs, aps) {
    let acc = 0.0;
    for (let c = 0; c < combs.length; c++) {
      const cb = combs[c], out = cb.buf[cb.idx];
      cb.store = out * this.damp2 + cb.store * this.damp1;
      cb.buf[cb.idx] = input + cb.store * this.fb;
      cb.idx = (cb.idx + 1) % cb.buf.length; acc += out;
    }
    let y = acc * 0.15;
    for (let a = 0; a < aps.length; a++) {
      const ap = aps[a], bo = ap.buf[ap.idx];
      ap.buf[ap.idx] = y + bo * 0.5; y = bo - y;
      ap.idx = (ap.idx + 1) % ap.buf.length;
    }
    return y;
  }
  process(inL, inR) {
    const pdL = this.preL[this.preIdx], pdR = this.preR[this.preIdx];
    this.preL[this.preIdx] = inL; this.preR[this.preIdx] = inR;
    this.preIdx = (this.preIdx + 1) % this.preLen;
    const rawL = this.processChannel(pdL * 0.82 + pdR * 0.18, this.combsL, this.apsL);
    const rawR = this.processChannel(pdR * 0.82 + pdL * 0.18, this.combsR, this.apsR);
    return [this.wetLpL.process(this.wetHpL.process(rawL)), this.wetLpR.process(this.wetHpR.process(rawR))];
  }
}

// 9. MIXING, EQ SEPARATION, REVERB & MASTER GLUE
function mixAndMaster() {
  console.log('3/4 Mixing buses, EQ separation, tempo delay, gothic hall reverb & master glue...');
  const bassHp = new StereoBiquad().setHighpass(30, 0.7), bassLp = new StereoBiquad().setLowpass(540, 0.75);
  const pianoHp = new StereoBiquad().setHighpass(125, 0.7), pianoWarm = new StereoBiquad().setPeaking(420, 0.9, 1.4), pianoPres = new StereoBiquad().setPeaking(1850, 1.1, 1.6);
  const clavHp = new StereoBiquad().setHighpass(320, 0.7), clavSparkle = new StereoBiquad().setPeaking(3600, 1.3, 2.2);
  const arpHp = new StereoBiquad().setHighpass(240, 0.7), arpLp = new StereoBiquad().setLowpass(5600, 0.8);
  const padHp = new StereoBiquad().setHighpass(150, 0.7), padLp = new StereoBiquad().setLowpass(3800, 0.75);
  const arpDelay = new StereoPingPongDelay(BEAT_SEC * 0.75 * SAMPLE_RATE, BEAT_SEC * 0.50 * SAMPLE_RATE, 0.34);
  const hallVerb = new GothicHallReverb();

  const masterHp = new StereoBiquad().setHighpass(26, 0.707);
  const masterAir = new StereoBiquad().setHighShelf(9500, 1.5, 0.7);
  const masterMidDip = new StereoBiquad().setPeaking(310, 1.1, -1.1);

  let dcPrevXL = 0, dcPrevYL = 0, dcPrevXR = 0, dcPrevYR = 0, scEnv = 0;
  const dcR = 0.9975, scRel = Math.exp(-1 / (0.135 * SAMPLE_RATE));
  const masterL = new Float64Array(TOTAL_FRAMES), masterR = new Float64Array(TOTAL_FRAMES);
  const drive = 1.18, invTanhDrive = 1 / Math.tanh(drive);

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const trig = sidechainTrig[i];
    scEnv = trig > scEnv ? trig : scEnv * scRel;
    const duckBass = 1.0 - 0.34 * scEnv, duckPad = 1.0 - 0.24 * scEnv, duckArp = 1.0 - 0.16 * scEnv;

    const bL = bassLp.L.process(bassHp.L.process(busBass.L[i])) * duckBass * 1.06;
    const bR = bassLp.R.process(bassHp.R.process(busBass.R[i])) * duckBass * 1.06;
    const pL = pianoPres.L.process(pianoWarm.L.process(pianoHp.L.process(busPiano.L[i]))) * 1.12;
    const pR = pianoPres.R.process(pianoWarm.R.process(pianoHp.R.process(busPiano.R[i]))) * 1.12;
    const cL = clavSparkle.L.process(clavHp.L.process(busClavecin.L[i])) * 1.02;
    const cR = clavSparkle.R.process(clavHp.R.process(busClavecin.R[i])) * 1.02;

    const aDryL = arpLp.L.process(arpHp.L.process(busArp.L[i])) * duckArp * 0.86;
    const aDryR = arpLp.R.process(arpHp.R.process(busArp.R[i])) * duckArp * 0.86;
    const [aDelL, aDelR] = arpDelay.process(aDryL, aDryR);
    const aL = aDryL + aDelL * 0.42, aR = aDryR + aDelR * 0.42;

    const oL = padLp.L.process(padHp.L.process(busOrganChoir.L[i])) * duckPad * 1.15;
    const oR = padLp.R.process(padHp.R.process(busOrganChoir.R[i])) * duckPad * 1.15;
    const dL = busDrums.L[i] * 0.96, dR = busDrums.R[i] * 0.96;

    const [vL, vR] = hallVerb.process(
      pL * 0.34 + cL * 0.28 + aL * 0.16 + oL * 0.56 + busDrumVerbSend.L[i],
      pR * 0.34 + cR * 0.28 + aR * 0.16 + oR * 0.56 + busDrumVerbSend.R[i]
    );

    let mL = masterAir.L.process(masterMidDip.L.process(masterHp.L.process(bL + pL + cL + aL + oL + dL + vL * 0.58)));
    let mR = masterAir.R.process(masterMidDip.R.process(masterHp.R.process(bR + pR + cR + aR + oR + dR + vR * 0.58)));

    const dcL = mL - dcPrevXL + dcR * dcPrevYL; dcPrevXL = mL; dcPrevYL = dcL;
    const dcRV = mR - dcPrevXR + dcR * dcPrevYR; dcPrevXR = mR; dcPrevYR = dcRV;
    masterL[i] = Math.tanh(dcL * drive) * invTanhDrive;
    masterR[i] = Math.tanh(dcRV * drive) * invTanhDrive;
  }
  return { masterL, masterR };
}

// 10. EXTRACT PASS 2, NORMALIZE (-1.0 dBFS), WRITE 16-BIT STEREO WAV & VERIFY
function extractNormalizeAndWrite({ masterL, masterR }) {
  console.log('4/4 Extracting Pass 2 (15.000s), normalizing to -1.0 dBFS, writing WAV & verifying...');
  const outL = new Float64Array(LOOP_FRAMES), outR = new Float64Array(LOOP_FRAMES);
  let sumL = 0, sumR = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    outL[i] = masterL[LOOP_FRAMES + i]; outR[i] = masterR[LOOP_FRAMES + i];
    sumL += outL[i]; sumR += outR[i];
  }

  const dcL = sumL / LOOP_FRAMES, dcR = sumR / LOOP_FRAMES;
  let peak = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    outL[i] -= dcL; outR[i] -= dcR;
    const al = Math.abs(outL[i]), ar = Math.abs(outR[i]);
    if (al > peak) peak = al; if (ar > peak) peak = ar;
  }

  const normGain = peak > 1e-9 ? (Math.pow(10, -1.0 / 20) / peak) : 1.0;
  let finalPeak = 0, sqSumL = 0, sqSumR = 0, finalMeanL = 0, finalMeanR = 0, badSamples = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const l = outL[i] * normGain, r = outR[i] * normGain;
    if (!Number.isFinite(l) || !Number.isFinite(r)) badSamples++;
    outL[i] = l; outR[i] = r;
    if (Math.abs(l) > finalPeak) finalPeak = Math.abs(l);
    if (Math.abs(r) > finalPeak) finalPeak = Math.abs(r);
    sqSumL += l * l; sqSumR += r * r; finalMeanL += l; finalMeanR += r;
  }

  const seamDeltaL = Math.abs(outL[0] - outL[LOOP_FRAMES - 1]);
  const seamDeltaR = Math.abs(outR[0] - outR[LOOP_FRAMES - 1]);
  const maxSeamDelta = Math.max(seamDeltaL, seamDeltaR);
  let adjStepSum = 0;
  for (let i = 1; i < LOOP_FRAMES; i++) adjStepSum += Math.abs(outL[i] - outL[i - 1]);
  const avgAdjDelta = adjStepSum / (LOOP_FRAMES - 1);

  const dataSize = LOOP_FRAMES * 4;
  const wav = Buffer.alloc(44 + dataSize);
  wav.write('RIFF', 0, 'ascii'); wav.writeUInt32LE(36 + dataSize, 4); wav.write('WAVE', 8, 'ascii');
  wav.write('fmt ', 12, 'ascii'); wav.writeUInt32LE(16, 16); wav.writeUInt16LE(1, 20);
  wav.writeUInt16LE(2, 22); wav.writeUInt32LE(SAMPLE_RATE, 24); wav.writeUInt32LE(SAMPLE_RATE * 4, 28);
  wav.writeUInt16LE(4, 32); wav.writeUInt16LE(16, 34); wav.write('data', 36, 'ascii'); wav.writeUInt32LE(dataSize, 40);

  let off = 44;
  const ditherRng = makeRng(0xC0FFEE5);
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const dL = (ditherRng() + ditherRng()) * 0.5 / 32768;
    const dR = (ditherRng() + ditherRng()) * 0.5 / 32768;
    wav.writeInt16LE(Math.round(clamp(outL[i] + dL, -1, 1) * 32767), off);
    wav.writeInt16LE(Math.round(clamp(outR[i] + dR, -1, 1) * 32767), off + 2);
    off += 4;
  }
  fs.writeFileSync(OUT_WAV, wav);

  const busRmsDb = (b) => {
    let s = 0;
    for (let i = LOOP_FRAMES; i < TOTAL_FRAMES; i++) s += b.L[i] * b.L[i] + b.R[i] * b.R[i];
    return 20 * Math.log10(Math.max(Math.sqrt(s / (2 * LOOP_FRAMES)), 1e-12));
  };
  const bSub = new Biquad().setLowpass(140, 0.707);
  const bLMHp = new Biquad().setHighpass(140, 0.707), bLMLp = new Biquad().setLowpass(500, 0.707);
  const bMHp = new Biquad().setHighpass(500, 0.707), bMLp = new Biquad().setLowpass(2000, 0.707);
  const bPHp = new Biquad().setHighpass(2000, 0.707), bPLp = new Biquad().setLowpass(6000, 0.707);
  const bAir = new Biquad().setHighpass(6000, 0.707);
  let eSub = 0, eLM = 0, eMid = 0, ePres = 0, eAir = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const m = 0.5 * (outL[i] + outR[i]);
    const s1 = bSub.process(m), s2 = bLMLp.process(bLMHp.process(m)), s3 = bMLp.process(bMHp.process(m));
    const s4 = bPLp.process(bPHp.process(m)), s5 = bAir.process(m);
    eSub += s1 * s1; eLM += s2 * s2; eMid += s3 * s3; ePres += s4 * s4; eAir += s5 * s5;
  }
  const toDb = (e) => (20 * Math.log10(Math.max(Math.sqrt(e / LOOP_FRAMES), 1e-12))).toFixed(1);
  const rmsL = Math.sqrt(sqSumL / LOOP_FRAMES), rmsR = Math.sqrt(sqSumR / LOOP_FRAMES);
  const rmsStereo = Math.sqrt((sqSumL + sqSumR) / (2 * LOOP_FRAMES));

  console.log('\n============================================================');
  console.log(' CRIMSON CAMPUS — PROTOTYPE #5 VERIFICATION REPORT');
  console.log('============================================================');
  console.log(` Output File      : ${OUT_WAV}`);
  console.log(` File Size        : ${fs.statSync(OUT_WAV).size.toLocaleString()} bytes (expected ${44 + dataSize})`);
  console.log(` Format           : 16-bit PCM Stereo, ${SAMPLE_RATE} Hz`);
  console.log(` Duration         : ${(LOOP_FRAMES / SAMPLE_RATE).toFixed(6)} s (${LOOP_FRAMES} frames exact)`);
  console.log(` Peak Level       : ${(20 * Math.log10(finalPeak)).toFixed(2)} dBFS (${finalPeak.toFixed(5)})`);
  console.log(` RMS Level        : ${(20 * Math.log10(rmsStereo)).toFixed(2)} dBFS (L: ${(20 * Math.log10(rmsL)).toFixed(2)} dB, R: ${(20 * Math.log10(rmsR)).toFixed(2)} dB)`);
  console.log(` DC Offset        : L=${(finalMeanL / LOOP_FRAMES).toExponential(3)}, R=${(finalMeanR / LOOP_FRAMES).toExponential(3)}`);
  console.log(` NaN / Inf Count  : ${badSamples}`);
  console.log(` Loop Seam Delta  : max(|first - last|) = ${maxSeamDelta.toFixed(6)} (L=${seamDeltaL.toFixed(6)}, R=${seamDeltaR.toFixed(6)})`);
  console.log(` Avg Adj Delta    : ${avgAdjDelta.toFixed(6)} (seam ratio: ${(maxSeamDelta / Math.max(avgAdjDelta, 1e-9)).toFixed(2)}x avg step)`);
  console.log('------------------------------------------------------------');
  console.log(` Stem RMS (dry)   : Piano ${busRmsDb(busPiano).toFixed(1)} dB | Clavecin ${busRmsDb(busClavecin).toFixed(1)} dB | Arp ${busRmsDb(busArp).toFixed(1)} dB`);
  console.log(`                    Bass  ${busRmsDb(busBass).toFixed(1)} dB | OrganChoir ${busRmsDb(busOrganChoir).toFixed(1)} dB | Drums ${busRmsDb(busDrums).toFixed(1)} dB`);
  console.log(` 5-Band Spectrum  : Sub(<140Hz) ${toDb(eSub)} | LowMid ${toDb(eLM)} | Mid ${toDb(eMid)} | Pres(2-6k) ${toDb(ePres)} | Air(>6k) ${toDb(eAir)} dB`);
  console.log('============================================================\n');

  if (badSamples > 0) throw new Error(`Detected ${badSamples} NaN/Inf samples!`);
  if (maxSeamDelta >= 0.015) console.warn(`WARNING: Loop seam delta ${maxSeamDelta.toFixed(6)} >= 0.015!`);
}

// MAIN
const t0 = performance.now();
sequenceAllInstruments();
extractNormalizeAndWrite(mixAndMaster());
console.log(`Done in ${((performance.now() - t0) / 1000).toFixed(2)}s.`);
