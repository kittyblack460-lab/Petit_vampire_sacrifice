#!/usr/bin/env node
/**
 * Vampire Ascension — Prototypes audio : Cor de Traque des Ombres (07) + Approche Varehim
 *
 * Garde 07_cor_traque_ombres.wav 100% identique à l'apparition (t = 0s),
 * puis simule des rappels de cor d'intensité plus faible, SANS TOUCHER À LA NOTE
 * (exactement Ré2 = 73.42 Hz + voix fantôme La2 -> Sol#2), avec des intervalles
 * de plus en plus courts au fur et à mesure que Varehim se rapproche.
 *
 * Sorties dans : SoundtrackPrototypes/VarehimHornApproach/
 */

import fs from 'node:fs';
import path from 'node:path';

const SR = 44100;
const TWO_PI = Math.PI * 2;
const OUT_DIR = path.resolve('SoundtrackPrototypes/VarehimHornApproach');

function mulberry32(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function clamp(v, lo, hi) {
  return v < lo ? lo : (v > hi ? hi : v);
}

function lerp(a, b, t) {
  return a + (b - a) * t;
}

function createStereo(durSec) {
  const n = Math.max(1, Math.round(durSec * SR));
  return { L: new Float64Array(n), R: new Float64Array(n), n };
}

class Biquad {
  constructor() {
    this.b0 = 1; this.b1 = 0; this.b2 = 0;
    this.a1 = 0; this.a2 = 0;
    this.x1 = 0; this.x2 = 0;
    this.y1 = 0; this.y2 = 0;
  }

  setLowPass(fc, q = 0.707) {
    const w0 = (TWO_PI * clamp(fc, 18, SR * 0.45)) / SR;
    const c = Math.cos(w0);
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = ((1 - c) * 0.5) / a0;
    this.b1 = (1 - c) / a0;
    this.b2 = this.b0;
    this.a1 = (-2 * c) / a0;
    this.a2 = (1 - alpha) / a0;
  }

  setHighPass(fc, q = 0.707) {
    const w0 = (TWO_PI * clamp(fc, 15, SR * 0.45)) / SR;
    const c = Math.cos(w0);
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = ((1 + c) * 0.5) / a0;
    this.b1 = -(1 + c) / a0;
    this.b2 = this.b0;
    this.a1 = (-2 * c) / a0;
    this.a2 = (1 - alpha) / a0;
  }

  setBandPass(fc, q = 2.0) {
    const w0 = (TWO_PI * clamp(fc, 20, SR * 0.45)) / SR;
    const c = Math.cos(w0);
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = alpha / a0;
    this.b1 = 0;
    this.b2 = -alpha / a0;
    this.a1 = (-2 * c) / a0;
    this.a2 = (1 - alpha) / a0;
  }

  process(x) {
    const y = this.b0 * x + this.b1 * this.x1 + this.b2 * this.x2
      - this.a1 * this.y1 - this.a2 * this.y2;
    this.x2 = this.x1; this.x1 = x;
    this.y2 = this.y1; this.y1 = y;
    return y;
  }
}

class CombFilter {
  constructor(delaySamples, feedback, damp) {
    this.buf = new Float64Array(Math.max(4, Math.round(delaySamples)));
    this.idx = 0;
    this.fb = feedback;
    this.damp = damp;
    this.store = 0;
  }

  process(x) {
    const out = this.buf[this.idx];
    this.store = out * (1 - this.damp) + this.store * this.damp;
    this.buf[this.idx] = x + this.store * this.fb;
    this.idx++;
    if (this.idx >= this.buf.length) this.idx = 0;
    return out;
  }
}

class AllpassFilter {
  constructor(delaySamples, feedback = 0.5) {
    this.buf = new Float64Array(Math.max(4, Math.round(delaySamples)));
    this.idx = 0;
    this.fb = feedback;
  }

  process(x) {
    const bufOut = this.buf[this.idx];
    const y = -x + bufOut;
    this.buf[this.idx] = x + bufOut * this.fb;
    this.idx++;
    if (this.idx >= this.buf.length) this.idx = 0;
    return y;
  }
}

function applyCathedralReverb(buf, {
  tailSec = 0.90,
  wetMix = 0.46,
  roomSize = 0.90,
  damp = 0.40,
  preDelayMs = 28,
} = {}) {
  const extra = Math.round(tailSec * SR);
  const outN = buf.n + extra;
  const outL = new Float64Array(outN);
  const outR = new Float64Array(outN);

  const combTunings = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
  const allpassTunings = [556, 441, 341, 225];
  const stereoSpread = 23;

  const combsL = combTunings.map((d) => new CombFilter(d, roomSize, damp));
  const combsR = combTunings.map((d) => new CombFilter(d + stereoSpread, roomSize, damp));
  const apsL = allpassTunings.map((d) => new AllpassFilter(d, 0.5));
  const apsR = allpassTunings.map((d) => new AllpassFilter(d + stereoSpread, 0.5));

  const preLen = Math.max(1, Math.round((preDelayMs * 0.001) * SR));
  const preL = new Float64Array(preLen);
  const preR = new Float64Array(preLen);
  let preIdx = 0;

  const wetHpL = new Biquad(); wetHpL.setHighPass(95, 0.707);
  const wetHpR = new Biquad(); wetHpR.setHighPass(95, 0.707);

  for (let i = 0; i < outN; i++) {
    const inL = i < buf.n ? buf.L[i] : 0;
    const inR = i < buf.n ? buf.R[i] : 0;
    const monoSendL = inL * 0.65 + inR * 0.35;
    const monoSendR = inR * 0.65 + inL * 0.35;

    const delL = preL[preIdx];
    const delR = preR[preIdx];
    preL[preIdx] = monoSendL;
    preR[preIdx] = monoSendR;
    preIdx++;
    if (preIdx >= preLen) preIdx = 0;

    let accL = 0;
    let accR = 0;
    for (let c = 0; c < combsL.length; c++) {
      accL += combsL[c].process(delL);
      accR += combsR[c].process(delR);
    }
    accL *= 0.145;
    accR *= 0.145;

    for (let a = 0; a < apsL.length; a++) {
      accL = apsL[a].process(accL);
      accR = apsR[a].process(accR);
    }

    outL[i] = inL + wetHpL.process(accL) * wetMix;
    outR[i] = inR + wetHpR.process(accR) * wetMix;
  }

  return { L: outL, R: outR, n: outN };
}

function measureAndNormalize(buf, targetRmsDb = -13.5, peakCeil = 0.90) {
  const { L, R, n } = buf;
  const hpL = new Biquad(); hpL.setHighPass(28, 0.707);
  const hpR = new Biquad(); hpR.setHighPass(28, 0.707);

  for (let i = 0; i < n; i++) {
    L[i] = hpL.process(L[i]);
    R[i] = hpR.process(R[i]);
  }

  const fadeIn = Math.min(Math.round(0.004 * SR), Math.floor(n * 0.1));
  const fadeOut = Math.min(Math.round(0.065 * SR), Math.floor(n * 0.25));
  for (let i = 0; i < fadeIn; i++) {
    const g = 0.5 - 0.5 * Math.cos((Math.PI * i) / fadeIn);
    L[i] *= g; R[i] *= g;
  }
  for (let i = 0; i < fadeOut; i++) {
    const idx = n - 1 - i;
    const g = 0.5 - 0.5 * Math.cos((Math.PI * i) / fadeOut);
    L[idx] *= g; R[idx] *= g;
  }

  let maxAbs = 1e-9;
  for (let i = 0; i < n; i++) {
    const a = Math.max(Math.abs(L[i]), Math.abs(R[i]));
    if (a > maxAbs) maxAbs = a;
  }
  const thresh = maxAbs * 0.015;
  let sumSq = 0;
  let count = 0;
  for (let i = 0; i < n; i++) {
    const m = Math.max(Math.abs(L[i]), Math.abs(R[i]));
    if (m >= thresh) {
      sumSq += 0.5 * (L[i] * L[i] + R[i] * R[i]);
      count++;
    }
  }
  const rms = Math.sqrt(sumSq / Math.max(1, count));
  const targetRms = Math.pow(10, targetRmsDb / 20);
  const gain = rms > 1e-7 ? clamp(targetRms / rms, 0.05, 18.0) : 1.0;

  let postPeak = 1e-9;
  for (let i = 0; i < n; i++) {
    L[i] = Math.tanh(L[i] * gain * 0.92) / 0.92;
    R[i] = Math.tanh(R[i] * gain * 0.92) / 0.92;
    const a = Math.max(Math.abs(L[i]), Math.abs(R[i]));
    if (a > postPeak) postPeak = a;
  }

  let ceilScale = 1.0;
  if (postPeak > peakCeil) {
    ceilScale = peakCeil / postPeak;
    for (let i = 0; i < n; i++) {
      L[i] *= ceilScale;
      R[i] *= ceilScale;
    }
  }

  return { buf, appliedGain: gain * ceilScale };
}

function applyFixedGainAndFinish(buf, fixedGain, peakCeil = 0.90) {
  const { L, R, n } = buf;
  const hpL = new Biquad(); hpL.setHighPass(28, 0.707);
  const hpR = new Biquad(); hpR.setHighPass(28, 0.707);

  for (let i = 0; i < n; i++) {
    L[i] = hpL.process(L[i]);
    R[i] = hpR.process(R[i]);
  }

  const fadeIn = Math.min(Math.round(0.004 * SR), Math.floor(n * 0.1));
  const fadeOut = Math.min(Math.round(0.055 * SR), Math.floor(n * 0.25));
  for (let i = 0; i < fadeIn; i++) {
    const g = 0.5 - 0.5 * Math.cos((Math.PI * i) / fadeIn);
    L[i] *= g; R[i] *= g;
  }
  for (let i = 0; i < fadeOut; i++) {
    const idx = n - 1 - i;
    const g = 0.5 - 0.5 * Math.cos((Math.PI * i) / fadeOut);
    L[idx] *= g; R[idx] *= g;
  }

  for (let i = 0; i < n; i++) {
    L[i] = Math.tanh(L[i] * fixedGain * 0.92) / 0.92;
    R[i] = Math.tanh(R[i] * fixedGain * 0.92) / 0.92;
    L[i] = clamp(L[i], -peakCeil, peakCeil);
    R[i] = clamp(R[i], -peakCeil, peakCeil);
  }
  return buf;
}

function statsOf(buf) {
  let peak = 0;
  let sumSq = 0;
  for (let i = 0; i < buf.n; i++) {
    peak = Math.max(peak, Math.abs(buf.L[i]), Math.abs(buf.R[i]));
    sumSq += 0.5 * (buf.L[i] * buf.L[i] + buf.R[i] * buf.R[i]);
  }
  return {
    durSec: buf.n / SR,
    rmsDb: 20 * Math.log10(Math.sqrt(sumSq / buf.n) + 1e-9),
    peakDb: 20 * Math.log10(peak + 1e-9),
  };
}

function writeWavStereo16(filePath, buf) {
  const { L, R, n } = buf;
  const numChannels = 2;
  const bytesPerSample = 2;
  const dataBytes = n * numChannels * bytesPerSample;
  const out = Buffer.alloc(44 + dataBytes);

  out.write('RIFF', 0);
  out.writeUInt32LE(36 + dataBytes, 4);
  out.write('WAVE', 8);
  out.write('fmt ', 12);
  out.writeUInt32LE(16, 16);
  out.writeUInt16LE(1, 20);
  out.writeUInt16LE(numChannels, 22);
  out.writeUInt32LE(SR, 24);
  out.writeUInt32LE(SR * numChannels * bytesPerSample, 28);
  out.writeUInt16LE(numChannels * bytesPerSample, 32);
  out.writeUInt16LE(16, 34);
  out.write('data', 36);
  out.writeUInt32LE(dataBytes, 40);

  let off = 44;
  for (let i = 0; i < n; i++) {
    const sl = Math.round(clamp(L[i], -1, 1) * 32767);
    const sr = Math.round(clamp(R[i], -1, 1) * 32767);
    out.writeInt16LE(sl, off);
    out.writeInt16LE(sr, off + 2);
    off += 4;
  }
  fs.writeFileSync(filePath, out);
}

// ============================================================================
// 1. COR ORIGINAL D'APPARITION (100% IDENTIQUE À 07_cor_traque_ombres.wav)
// ============================================================================
function synth07SpawnExact() {
  const rng = mulberry32(7007);
  const dry = createStereo(1.38);

  const brassLpL = new Biquad();
  const brassLpR = new Biquad();
  const airBp = new Biquad(); airBp.setBandPass(680, 2.2);

  let p1 = 0, p2 = 0, p3 = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;

    const att = Math.pow(clamp(t / 0.16, 0, 1), 1.3);
    const rel = t < 0.78 ? 1.0 : Math.exp(-(t - 0.78) * 3.4);
    const env = att * rel;

    // Exactement Ré2 (73.42 Hz) + ombre La2 (110.0) -> Sol#2 (103.83)
    const scoop = lerp(0.88, 1.0, Math.min(1, t / 0.14));
    const vib = 1 + 0.008 * Math.sin(TWO_PI * 4.8 * t) * Math.min(1, t / 0.35);
    const fBase = 73.42 * scoop * vib;
    const fGhost = lerp(110.0, 103.83, clamp((t - 0.28) / 0.55, 0, 1)) * scoop * vib;

    p1 += (TWO_PI * fBase) / SR;
    p2 += (TWO_PI * fBase * 1.004) / SR;
    p3 += (TWO_PI * fGhost) / SR;

    const saw1 = ((p1 / TWO_PI) % 1) * 2 - 1;
    const saw2 = ((p2 / TWO_PI) % 1) * 2 - 1;
    const saw3 = ((p3 / TWO_PI) % 1) * 2 - 1;

    const rawL = Math.tanh((saw1 * 0.75 + saw2 * 0.35 + saw3 * 0.38) * (1.4 + env * 1.1));
    const rawR = Math.tanh((saw2 * 0.75 + saw1 * 0.35 + saw3 * 0.42) * (1.4 + env * 1.1));

    const cutoff = lerp(240, 1250, Math.pow(env, 0.85));
    brassLpL.setLowPass(cutoff, 1.45);
    brassLpR.setLowPass(cutoff * 1.04, 1.45);

    const air = airBp.process(noise) * env * 0.18;
    dry.L[i] = (brassLpL.process(rawL) * env + air) * 0.58;
    dry.R[i] = (brassLpR.process(rawR) * env + air) * 0.58;
  }

  return applyCathedralReverb(dry, { tailSec: 0.90, wetMix: 0.46, roomSize: 0.90, damp: 0.40, preDelayMs: 28 });
}

// ============================================================================
// 2. VARIANTES DE TRAQUE — MÊME NOTE EXACTE, INTENSITÉ PLUS FAIBLE
//    intensity in [0.22 .. 0.75] par rapport au cor d'apparition (1.00)
//    holdSec & dryDur adaptés pour rester propres même à intervalle très court
// ============================================================================
function synth07ChasePulse({
  intensity = 0.50,    // Intensité globale relative à l'apparition (toujours < 1.0)
  dryDur = 0.62,       // Durée sèche du souffle
  attackSec = 0.085,   // Attaque douce mais nette
  holdSec = 0.24,      // Tenue avant relâchement
  relRate = 6.2,       // Vitesse de relâchement
  maxCutoff = 820,     // Ouverture cuivrée plus feutrée que 1250 Hz (l'apparition)
  wetMix = 0.44,       // Brume/réverbe (plus brumeux loin, plus sec proche)
  tailSec = 0.62,      // Queue de réverbe
  seed = 7101,
}) {
  const rng = mulberry32(seed);
  const dry = createStereo(dryDur);

  const brassLpL = new Biquad();
  const brassLpR = new Biquad();
  const airBp = new Biquad(); airBp.setBandPass(640, 2.2);

  let p1 = 0, p2 = 0, p3 = 0;

  // Drive plus doux quand le cor est joué moins fort (comme un vrai cuivre pianissimo -> mezzo-piano)
  const driveBase = lerp(0.95, 1.32, clamp(intensity, 0, 1));
  const driveDyn = lerp(0.45, 0.95, clamp(intensity, 0, 1));
  const slideStart = holdSec * 0.35;
  const slideSpan = Math.max(0.14, holdSec * 0.85);

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;

    const att = Math.pow(clamp(t / attackSec, 0, 1), 1.25);
    const rel = t < holdSec ? 1.0 : Math.exp(-(t - holdSec) * relRate);
    const env = att * rel;

    // EXACTEMENT LA MÊME NOTE : Ré2 (73.42 Hz) + ombre La2 (110.0) -> Sol#2 (103.83)
    const scoop = lerp(0.92, 1.0, Math.min(1, t / Math.min(0.10, attackSec * 1.1)));
    const vib = 1 + 0.006 * Math.sin(TWO_PI * 4.8 * t) * Math.min(1, t / 0.22);
    const fBase = 73.42 * scoop * vib;
    const fGhost = lerp(110.0, 103.83, clamp((t - slideStart) / slideSpan, 0, 1)) * scoop * vib;

    p1 += (TWO_PI * fBase) / SR;
    p2 += (TWO_PI * fBase * 1.004) / SR;
    p3 += (TWO_PI * fGhost) / SR;

    const saw1 = ((p1 / TWO_PI) % 1) * 2 - 1;
    const saw2 = ((p2 / TWO_PI) % 1) * 2 - 1;
    const saw3 = ((p3 / TWO_PI) % 1) * 2 - 1;

    const drive = driveBase + env * driveDyn;
    const rawL = Math.tanh((saw1 * 0.75 + saw2 * 0.35 + saw3 * 0.38) * drive);
    const rawR = Math.tanh((saw2 * 0.75 + saw1 * 0.35 + saw3 * 0.42) * drive);

    const cutoff = lerp(210, maxCutoff, Math.pow(env, 0.85));
    brassLpL.setLowPass(cutoff, 1.35);
    brassLpR.setLowPass(cutoff * 1.04, 1.35);

    const air = airBp.process(noise) * env * lerp(0.11, 0.16, intensity);
    dry.L[i] = (brassLpL.process(rawL) * env + air) * 0.58 * intensity;
    dry.R[i] = (brassLpR.process(rawR) * env + air) * 0.58 * intensity;
  }

  return applyCathedralReverb(dry, {
    tailSec,
    wetMix,
    roomSize: 0.86,
    damp: 0.42,
    preDelayMs: 22,
  });
}

function mixAt(dest, src, startSec, gain = 1.0) {
  const startIdx = Math.round(startSec * SR);
  for (let i = 0; i < src.n; i++) {
    const idx = startIdx + i;
    if (idx < 0 || idx >= dest.n) continue;
    dest.L[idx] += src.L[i] * gain;
    dest.R[idx] += src.R[i] * gain;
  }
}

function buildApproachSimulation(spawnBuf, refGain, mode) {
  let intervals;
  if (mode === 'medium_accel') {
    // Intermédiaire entre l'original (0.34s) et le rapide (0.18s), avec fin légèrement accélérée jusqu'à 0.22s
    intervals = [2.10, 1.65, 1.28, 0.98, 0.75, 0.58, 0.45, 0.36, 0.29, 0.25, 0.23, 0.22];
  } else if (mode === 'fast') {
    // Cadence beaucoup plus rapide au contact : 1.95s -> 0.18s (~5.5 coups/sec)
    intervals = [1.95, 1.45, 1.05, 0.76, 0.56, 0.42, 0.32, 0.25, 0.21, 0.18, 0.18, 0.18, 0.18];
  } else if (mode === 'frantic') {
    // Cadence haletante / panique maximale au contact : 1.90s -> 0.13s (~7.5 coups/sec)
    intervals = [1.90, 1.35, 0.95, 0.66, 0.46, 0.33, 0.24, 0.19, 0.16, 0.14, 0.13, 0.13, 0.13, 0.13, 0.13];
  } else {
    intervals = [2.25, 1.80, 1.42, 1.12, 0.88, 0.70, 0.56, 0.46, 0.39, 0.34];
  }

  const events = [];
  let tCur = 2.00; // Premier rappel juste apres la queue de l'apparition

  for (let k = 0; k < intervals.length; k++) {
    const closeness = k / (intervals.length - 1); // 0.0 (loin) -> 1.0 (tout proche)
    events.push({ time: tCur, closeness, idx: k, interval: intervals[k] });
    tCur += intervals[k];
  }

  const totalDur = tCur + 1.25;
  const mix = createStereo(totalDur);

  // 1) Apparition exacte à t = 0.00s
  mixAt(mix, spawnBuf, 0.0, 1.0);

  // 2) Rappels de traque (intensité plus faible que l'apparition, MÊME NOTE exacte)
  for (const ev of events) {
    const c = ev.closeness;
    let params;

    if (mode === 'medium_accel' || mode === 'fast' || mode === 'frantic') {
      // Souffle de plus en plus court & sec quand l'intervalle descend sous 0.35s
      // pour que chaque coup de cor reste bien détaché et percutant (jamais brouillon), MÊME NOTE exacte
      const tightness = clamp((0.35 - ev.interval) / 0.22, 0, 1);
      params = {
        intensity: lerp(0.34, 0.74, Math.pow(c, 0.82)),
        dryDur: lerp(lerp(0.84, 0.32, c), 0.17, tightness),
        attackSec: lerp(lerp(0.13, 0.042, c), 0.020, tightness),
        holdSec: lerp(lerp(0.38, 0.11, c), 0.048, tightness),
        relRate: lerp(lerp(4.6, 9.5, c), 17.5, tightness),
        maxCutoff: lerp(520, 980, c),
        wetMix: lerp(lerp(0.56, 0.30, c), 0.18, tightness),
        tailSec: lerp(lerp(0.75, 0.38, c), 0.22, tightness),
        seed: (mode === 'medium_accel' ? 7750 : (mode === 'fast' ? 7800 : 7900)) + ev.idx * 31,
      };
    } else if (mode === 'progressive') {
      params = {
        intensity: lerp(0.34, 0.72, Math.pow(c, 0.85)),
        dryDur: lerp(0.84, 0.36, c),
        attackSec: lerp(0.13, 0.048, c),
        holdSec: lerp(0.38, 0.13, c),
        relRate: lerp(4.6, 8.8, c),
        maxCutoff: lerp(520, 940, c),
        wetMix: lerp(0.56, 0.32, c),
        tailSec: lerp(0.75, 0.42, c),
        seed: 7200 + ev.idx * 31,
      };
    } else {
      params = {
        intensity: 0.48,
        dryDur: lerp(0.76, 0.34, c),
        attackSec: lerp(0.11, 0.048, c),
        holdSec: lerp(0.32, 0.12, c),
        relRate: lerp(5.0, 9.2, c),
        maxCutoff: lerp(620, 740, c),
        wetMix: lerp(0.50, 0.34, c),
        tailSec: lerp(0.68, 0.40, c),
        seed: 7600 + ev.idx * 31,
      };
    }

    const pulseRaw = synth07ChasePulse(params);
    const pulseBuf = applyFixedGainAndFinish(pulseRaw, refGain, 0.88);
    mixAt(mix, pulseBuf, ev.time, 1.0);
  }

  // Protection transparente uniquement au-delà de 0.92 (laisse l'apparition à t=0 totalement intacte)
  for (let i = 0; i < mix.n; i++) {
    const al = Math.abs(mix.L[i]);
    if (al > 0.92) mix.L[i] = Math.sign(mix.L[i]) * (0.92 + 0.06 * Math.tanh((al - 0.92) / 0.06));
    const ar = Math.abs(mix.R[i]);
    if (ar > 0.92) mix.R[i] = Math.sign(mix.R[i]) * (0.92 + 0.06 * Math.tanh((ar - 0.92) / 0.06));
  }
  const fadeOut = Math.round(0.12 * SR);
  for (let i = 0; i < fadeOut; i++) {
    const idx = mix.n - 1 - i;
    const g = 0.5 - 0.5 * Math.cos((Math.PI * i) / fadeOut);
    mix.L[idx] *= g;
    mix.R[idx] *= g;
  }

  return { mix, events };
}

// ============================================================================
// Génération des fichiers WAV
// ============================================================================
fs.mkdirSync(OUT_DIR, { recursive: true });

console.log(`Génération des prototypes Cor de Traque + Approche dans ${OUT_DIR}...\n`);

// 1) Apparition exacte (référence)
const spawnRaw = synth07SpawnExact();
const { buf: spawnBuf, appliedGain: refGain } = measureAndNormalize(spawnRaw, -13.5, 0.90);
writeWavStereo16(path.join(OUT_DIR, '03_apparition_cor_original.wav'), spawnBuf);
const spSt = statsOf(spawnBuf);
console.log(`  OK  03_apparition_cor_original.wav        | ${spSt.durSec.toFixed(2)}s | RMS ${spSt.rmsDb.toFixed(1)} dB | Peak ${spSt.peakDb.toFixed(1)} dB`);

// 2) Simulations complètes d'approche (~13.5s)
const simProg = buildApproachSimulation(spawnBuf, refGain, 'progressive');
writeWavStereo16(path.join(OUT_DIR, '01_simulation_approche_progressive.wav'), simProg.mix);
const spProg = statsOf(simProg.mix);
console.log(`  OK  01_simulation_approche_progressive.wav | ${spProg.durSec.toFixed(2)}s | RMS ${spProg.rmsDb.toFixed(1)} dB | Peak ${spProg.peakDb.toFixed(1)} dB`);

const simConst = buildApproachSimulation(spawnBuf, refGain, 'constant');
writeWavStereo16(path.join(OUT_DIR, '02_simulation_approche_douce_constante.wav'), simConst.mix);
const spConst = statsOf(simConst.mix);
console.log(`  OK  02_simulation_approche_douce_constante.wav | ${spConst.durSec.toFixed(2)}s | RMS ${spConst.rmsDb.toFixed(1)} dB | Peak ${spConst.peakDb.toFixed(1)} dB`);

// 3) Les 4 paliers individuels de poursuite (même note, intensités plus faibles que l'apparition)
const tiers = [
  {
    file: '04_traque_loin_faible.wav',
    params: { intensity: 0.34, dryDur: 0.84, attackSec: 0.13, holdSec: 0.38, relRate: 4.6, maxCutoff: 520, wetMix: 0.56, tailSec: 0.75, seed: 7301 },
  },
  {
    file: '05_traque_moyen.wav',
    params: { intensity: 0.48, dryDur: 0.68, attackSec: 0.10, holdSec: 0.28, relRate: 5.8, maxCutoff: 680, wetMix: 0.48, tailSec: 0.62, seed: 7302 },
  },
  {
    file: '06_traque_proche.wav',
    params: { intensity: 0.60, dryDur: 0.52, attackSec: 0.072, holdSec: 0.20, relRate: 7.2, maxCutoff: 820, wetMix: 0.40, tailSec: 0.50, seed: 7303 },
  },
  {
    file: '07_traque_imminent.wav',
    params: { intensity: 0.72, dryDur: 0.36, attackSec: 0.048, holdSec: 0.13, relRate: 8.8, maxCutoff: 940, wetMix: 0.32, tailSec: 0.42, seed: 7304 },
  },
];

for (const tier of tiers) {
  const raw = synth07ChasePulse(tier.params);
  const buf = applyFixedGainAndFinish(raw, refGain, 0.88);
  writeWavStereo16(path.join(OUT_DIR, tier.file), buf);
  const st = statsOf(buf);
  console.log(`  OK  ${tier.file.padEnd(42)} | ${st.durSec.toFixed(2)}s | RMS ${st.rmsDb.toFixed(1)} dB | Peak ${st.peakDb.toFixed(1)} dB`);
}

// 4) Nouvelles simulations à cadence beaucoup plus rapide au contact
const simFast = buildApproachSimulation(spawnBuf, refGain, 'fast');
writeWavStereo16(path.join(OUT_DIR, '08_simulation_approche_rapide_018s.wav'), simFast.mix);
const spFast = statsOf(simFast.mix);
console.log(`  OK  08_simulation_approche_rapide_018s.wav      | ${spFast.durSec.toFixed(2)}s | RMS ${spFast.rmsDb.toFixed(1)} dB | Peak ${spFast.peakDb.toFixed(1)} dB`);

const simFrantic = buildApproachSimulation(spawnBuf, refGain, 'frantic');
writeWavStereo16(path.join(OUT_DIR, '09_simulation_approche_haletante_013s.wav'), simFrantic.mix);
const spFrantic = statsOf(simFrantic.mix);
console.log(`  OK  09_simulation_approche_haletante_013s.wav   | ${spFrantic.durSec.toFixed(2)}s | RMS ${spFrantic.rmsDb.toFixed(1)} dB | Peak ${spFrantic.peakDb.toFixed(1)} dB`);

const ultraRaw = synth07ChasePulse({
  intensity: 0.74,
  dryDur: 0.17,
  attackSec: 0.020,
  holdSec: 0.048,
  relRate: 17.5,
  maxCutoff: 980,
  wetMix: 0.18,
  tailSec: 0.22,
  seed: 7305,
});
const ultraBuf = applyFixedGainAndFinish(ultraRaw, refGain, 0.88);
writeWavStereo16(path.join(OUT_DIR, '10_traque_contact_tres_rapide.wav'), ultraBuf);
const spUltra = statsOf(ultraBuf);
console.log(`  OK  10_traque_contact_tres_rapide.wav           | ${spUltra.durSec.toFixed(2)}s | RMS ${spUltra.rmsDb.toFixed(1)} dB | Peak ${spUltra.peakDb.toFixed(1)} dB`);

// 5) Variante intermédiaire entre l'original (0.34s) et le rapide (0.18s) avec fin légèrement accélérée (0.22s)
const simMed = buildApproachSimulation(spawnBuf, refGain, 'medium_accel');
writeWavStereo16(path.join(OUT_DIR, '11_simulation_approche_intermediaire_022s.wav'), simMed.mix);
const spMed = statsOf(simMed.mix);
console.log(`  OK  11_simulation_approche_intermediaire_022s.wav | ${spMed.durSec.toFixed(2)}s | RMS ${spMed.rmsDb.toFixed(1)} dB | Peak ${spMed.peakDb.toFixed(1)} dB`);

const medCloseRaw = synth07ChasePulse({
  intensity: 0.74,
  dryDur: 0.23,
  attackSec: 0.029,
  holdSec: 0.074,
  relRate: 14.2,
  maxCutoff: 965,
  wetMix: 0.23,
  tailSec: 0.29,
  seed: 7306,
});
const medCloseBuf = applyFixedGainAndFinish(medCloseRaw, refGain, 0.88);
writeWavStereo16(path.join(OUT_DIR, '12_traque_contact_intermediaire.wav'), medCloseBuf);
const spMedClose = statsOf(medCloseBuf);
console.log(`  OK  12_traque_contact_intermediaire.wav         | ${spMedClose.durSec.toFixed(2)}s | RMS ${spMedClose.rmsDb.toFixed(1)} dB | Peak ${spMedClose.peakDb.toFixed(1)} dB`);
