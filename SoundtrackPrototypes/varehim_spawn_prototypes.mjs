#!/usr/bin/env node
/**
 * Vampire Ascension — 10 prototypes audio WAV pour l'apparition de Varehim
 *
 * Génère 10 propositions distinctes (stéréo 44.1 kHz, 16-bit PCM) dans :
 *   SoundtrackPrototypes/VarehimSpawnTests/
 * ainsi qu'une piste complète regroupant les 10 propositions à la suite :
 *   00_ALL_10_varehim_spawn.wav
 */

import fs from 'node:fs';
import path from 'node:path';

const SR = 44100;
const TWO_PI = Math.PI * 2;
const OUT_DIR = path.resolve('SoundtrackPrototypes/VarehimSpawnTests');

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

function panGains(pan) {
  const u = clamp((pan + 1) * 0.5, 0, 1);
  const a = u * Math.PI * 0.5;
  return [Math.cos(a), Math.sin(a)];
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
  tailSec = 0.75,
  wetMix = 0.38,
  roomSize = 0.84,
  damp = 0.36,
  preDelayMs = 18,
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

  const dryGain = 1.0;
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

    outL[i] = inL * dryGain + wetHpL.process(accL) * wetMix;
    outR[i] = inR * dryGain + wetHpR.process(accR) * wetMix;
  }

  return { L: outL, R: outR, n: outN };
}

function finalizeStereo(buf, targetRmsDb = -13.5, peakCeil = 0.90) {
  const { L, R, n } = buf;
  const hpL = new Biquad(); hpL.setHighPass(28, 0.707);
  const hpR = new Biquad(); hpR.setHighPass(28, 0.707);

  for (let i = 0; i < n; i++) {
    L[i] = hpL.process(L[i]);
    R[i] = hpR.process(R[i]);
  }

  // Soft-fade anti-clic aux extrémités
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

  // Calcul RMS sur les échantillons actifs (> -42 dB du pic)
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

  if (postPeak > peakCeil) {
    const s = peakCeil / postPeak;
    for (let i = 0; i < n; i++) {
      L[i] *= s;
      R[i] *= s;
    }
  }

  // Mesures finales pour log
  let finPeak = 0;
  let finSumSq = 0;
  for (let i = 0; i < n; i++) {
    finPeak = Math.max(finPeak, Math.abs(L[i]), Math.abs(R[i]));
    finSumSq += 0.5 * (L[i] * L[i] + R[i] * R[i]);
  }
  const finRmsDb = 20 * Math.log10(Math.sqrt(finSumSq / n) + 1e-9);
  const finPeakDb = 20 * Math.log10(finPeak + 1e-9);
  return { buf, rmsDb: finRmsDb, peakDb: finPeakDb, durSec: n / SR };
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
// 01. LE GLAS FÊLÉ — Cloche de cathédrale grave fissurée + frisson métallique
// ============================================================================
function synth01GlasFele() {
  const rng = mulberry32(1001);
  const dry = createStereo(1.35);
  const f0 = 110.0; // La2 sombre (nominal 220 Hz)

  // Partiels inharmoniques de grosse cloche de bronze + doublets fêlés qui battent
  const partials = [
    { r: 0.500, amp: 0.62, dec: 1.45, pan: -0.05 }, // Hum grave
    { r: 0.504, amp: 0.24, dec: 1.20, pan: 0.08 },  // Battement fêlé grave
    { r: 1.000, amp: 0.78, dec: 1.15, pan: 0.00 },  // Prime
    { r: 1.012, amp: 0.42, dec: 0.92, pan: -0.18 }, // Fissure principale (wobble)
    { r: 1.183, amp: 0.60, dec: 0.88, pan: 0.16 },  // Tierce mineure sombre
    { r: 1.196, amp: 0.30, dec: 0.75, pan: -0.22 }, // Fissure tierce
    { r: 1.506, amp: 0.38, dec: 0.68, pan: 0.12 },  // Quinte
    { r: 2.000, amp: 0.58, dec: 0.62, pan: -0.10 }, // Nominal
    { r: 2.021, amp: 0.32, dec: 0.52, pan: 0.24 },  // Fissure aiguë
    { r: 2.514, amp: 0.28, dec: 0.42, pan: -0.28 },
    { r: 2.988, amp: 0.22, dec: 0.36, pan: 0.28 },
    { r: 3.960, amp: 0.16, dec: 0.28, pan: -0.35 },
    { r: 4.710, amp: 0.12, dec: 0.22, pan: 0.35 },
    { r: 6.180, amp: 0.09, dec: 0.16, pan: 0.00 },
  ];

  const strikeBp = new Biquad(); strikeBp.setBandPass(1850, 2.4);
  const shimmerBp = new Biquad(); shimmerBp.setBandPass(3100, 4.5);
  let pSub = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    let sL = 0;
    let sR = 0;

    // Impact lourd du battant de fer (0 -> 0.09s)
    if (t < 0.14) {
      const fSub = 68 * Math.exp(-t * 18) + 42;
      pSub += (TWO_PI * fSub) / SR;
      const thump = Math.sin(pSub) * Math.exp(-t * 24) * 0.95;
      const clang = strikeBp.process((rng() * 2 - 1) * Math.exp(-t * 58)) * 1.4;
      sL += thump + clang * 0.9;
      sR += thump + clang * 1.1;
    }

    // Résonance modale de la cloche fêlée
    const onset = 1 - Math.exp(-t * 280);
    for (let k = 0; k < partials.length; k++) {
      const pt = partials[k];
      const f = f0 * pt.r * (1 - 0.003 * Math.exp(-t * 18));
      const env = onset * Math.exp(-t / pt.dec);
      // Légère modulation FM métallique au début du choc
      const fm = 0.22 * Math.exp(-t * 9) * Math.sin(TWO_PI * (f * 2.13) * t);
      const v = Math.sin(TWO_PI * f * t + fm) * pt.amp * env;
      const [gL, gR] = panGains(pt.pan);
      sL += v * gL;
      sR += v * gR;
    }

    // Frisson glacé qui s'étire après le coup (0.12s -> 1.25s)
    if (t > 0.08) {
      const ts = t - 0.08;
      const shimEnv = Math.min(1, ts / 0.22) * Math.exp(-ts * 2.1);
      const nRaw = rng() * 2 - 1;
      const shim = shimmerBp.process(nRaw) * shimEnv * 0.26;
      const icy = Math.sin(TWO_PI * 1760 * t + Math.sin(TWO_PI * 6.2 * t) * 0.6) * shimEnv * 0.07;
      sL += shim * 0.8 + icy;
      sR += shim * 1.2 - icy * 0.7;
    }

    dry.L[i] = sL * 0.42;
    dry.R[i] = sR * 0.42;
  }

  return applyCathedralReverb(dry, { tailSec: 0.90, wetMix: 0.44, roomSize: 0.88, damp: 0.30, preDelayMs: 22 });
}

// ============================================================================
// 02. LA DÉCHIRURE D'OMBRE — Tissu qui se déchire + aspiration + choc grave
// ============================================================================
function synth02DechirureOmbre() {
  const rng = mulberry32(2002);
  const dry = createStereo(1.18);

  const ripBp1 = new Biquad();
  const ripBp2 = new Biquad();
  const vacBp = new Biquad();
  const impactLp = new Biquad(); impactLp.setLowPass(260, 0.9);

  let pSub = 0;
  let pGrowl = 0;
  let pVac = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    let sL = 0;
    let sR = 0;
    const noise = rng() * 2 - 1;

    // Phase 1 : Déchirure sèche et nerveuse (0.00s -> 0.30s), balayage L -> R
    if (t < 0.32) {
      const u = t / 0.32;
      const ripEnv = Math.sin(Math.min(1, u / 0.12) * Math.PI * 0.5) * Math.pow(1 - u, 0.75);
      // Granularité fibreuse (craquements rapides du tissu/voile)
      const fiber = 0.55 + 0.45 * Math.sin(TWO_PI * (42 + 85 * u) * t) * Math.cos(TWO_PI * 19 * t);
      ripBp1.setBandPass(lerp(950, 4400, u * u), 2.4);
      ripBp2.setBandPass(lerp(320, 1450, u), 1.8);
      const r1 = ripBp1.process(noise) * ripEnv * fiber * 1.35;
      const r2 = ripBp2.process(noise) * ripEnv * 0.95;
      const [gL, gR] = panGains(lerp(-0.85, 0.85, u));
      sL += (r1 + r2) * gL;
      sR += (r1 + r2) * gR;
    }

    // Phase 2 : Aspiration glacée vers le vide (0.24s -> 0.61s) puis coupure nette (0.61s -> 0.65s)
    if (t >= 0.24 && t < 0.615) {
      const u = (t - 0.24) / 0.375;
      const swell = Math.pow(u, 2.2) * (u > 0.93 ? (1 - (u - 0.93) / 0.07) : 1.0);
      vacBp.setBandPass(lerp(380, 3800, u * u), 3.8);
      const air = vacBp.process(noise) * swell * 1.15;
      const fVac = lerp(240, 740, u * u);
      pVac += (TWO_PI * fVac) / SR;
      const whine = Math.sin(pVac) * swell * 0.22;
      sL += (air + whine) * 0.85;
      sR += (air - whine * 0.6) * 1.15;
    }

    // Phase 3 : Matérialisation — gros impact abyssal à 0.65s
    if (t >= 0.65) {
      const ti = t - 0.65;
      const fSub = 36 + 78 * Math.exp(-ti * 17);
      pSub += (TWO_PI * fSub) / SR;
      pGrowl += (TWO_PI * (fSub * 1.498)) / SR; // Quinte sombre
      const subEnv = (1 - Math.exp(-ti * 320)) * Math.exp(-ti * 4.2);
      const sub = Math.sin(pSub) * subEnv * 1.35;
      const growl = Math.tanh(Math.sin(pGrowl) * 2.4) * Math.exp(-ti * 7.5) * 0.38;
      const slam = impactLp.process(noise) * Math.exp(-ti * 19) * 1.45;
      sL += sub + growl * 0.9 + slam;
      sR += sub - growl * 0.9 + slam;
    }

    dry.L[i] = sL * 0.55;
    dry.R[i] = sR * 0.55;
  }

  return applyCathedralReverb(dry, { tailSec: 0.65, wetMix: 0.34, roomSize: 0.82, damp: 0.42, preDelayMs: 14 });
}

// ============================================================================
// 03. LE SOUFFLE DERRIÈRE LE MASQUE — Chuchotement caverneux / rire brisé
// ============================================================================
function synth03SouffleMasque() {
  const rng = mulberry32(3003);
  const dry = createStereo(1.30);

  // Formants vocaux sombres + cavité osseuse du masque fêlé
  const form1 = new Biquad();
  const form2 = new Biquad();
  const form3 = new Biquad();
  const maskComb = new CombFilter(Math.round(SR / 385), 0.52, 0.32); // Résonance creuse du masque

  let pGlot = 0;
  let pDrone = 0;
  let pDrone2 = 0;

  // 4 souffles rythmés en rire spectral étouffé qui descend ("hhh... heh... haa... hhhh")
  const pulses = [
    { start: 0.04, dur: 0.22, f1: 520, f2: 1220, f3: 2450, pitch: 126, amp: 0.85, pan: -0.22 },
    { start: 0.29, dur: 0.19, f1: 470, f2: 1120, f3: 2250, pitch: 112, amp: 0.95, pan: 0.22 },
    { start: 0.51, dur: 0.20, f1: 430, f2: 980, f3: 2050, pitch: 98, amp: 1.00, pan: -0.15 },
    { start: 0.74, dur: 0.46, f1: 370, f2: 860, f3: 1850, pitch: 82, amp: 0.82, pan: 0.05 },
  ];

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;

    let envSum = 0;
    let f1 = 420, f2 = 1050, f3 = 2100, pitch = 100, pan = 0;
    for (let k = 0; k < pulses.length; k++) {
      const p = pulses[k];
      if (t >= p.start && t < p.start + p.dur) {
        const u = (t - p.start) / p.dur;
        const e = Math.sin(Math.pow(u, 0.65) * Math.PI) * p.amp;
        if (e > envSum) {
          envSum = e;
          f1 = p.f1 * lerp(1.06, 0.88, u);
          f2 = p.f2 * lerp(1.04, 0.90, u);
          f3 = p.f3 * lerp(1.02, 0.92, u);
          pitch = p.pitch * lerp(1.05, 0.86, u);
          pan = p.pan;
        }
      }
    }

    // Excitation mixte : souffle chuchoté + léger voisement cassé (vocal fry spectral)
    pGlot += (TWO_PI * (pitch + Math.sin(TWO_PI * 7.5 * t) * 2.5)) / SR;
    const fry = Math.tanh(Math.sin(pGlot) * 2.5 + Math.sin(pGlot * 2.02) * 0.9) * 0.26;
    const exc = (noise * 0.88 + fry) * envSum;

    form1.setBandPass(f1, 4.2);
    form2.setBandPass(f2, 5.0);
    form3.setBandPass(f3, 5.5);

    const vocal = form1.process(exc) * 1.15
      + form2.process(exc) * 0.92
      + form3.process(exc) * 0.55;

    // Passage dans la cavité creuse du masque fêlé
    const masked = vocal * 0.65 + maskComb.process(vocal) * 0.52;

    // Nappe sourde glacée dessous
    const drEnv = Math.min(1, t / 0.16) * Math.exp(-Math.max(0, t - 0.55) * 2.4);
    pDrone += (TWO_PI * 55.0) / SR;
    pDrone2 += (TWO_PI * 77.78) / SR; // Triton sombre (Ré#2 sur La1)
    const drone = (Math.sin(pDrone) * 0.55 + Math.sin(pDrone2) * 0.22) * drEnv;

    const [gL, gR] = panGains(pan);
    dry.L[i] = (masked * gL * 1.15 + drone) * 0.52;
    dry.R[i] = (masked * gR * 1.15 + drone) * 0.52;
  }

  return applyCathedralReverb(dry, { tailSec: 0.85, wetMix: 0.48, roomSize: 0.89, damp: 0.34, preDelayMs: 24 });
}

// ============================================================================
// 04. LES GRIFFES QUI FENDENT LA NUIT — Triple crissement tranchant + basse
// ============================================================================
function synth04GriffesNuit() {
  const rng = mulberry32(4004);
  const dry = createStereo(1.05);

  const slashes = [
    { start: 0.03, dur: 0.24, fStart: 3600, fEnd: 1650, pan: -0.75, amp: 0.90 },
    { start: 0.16, dur: 0.26, fStart: 4200, fEnd: 1850, pan: 0.72, amp: 1.00 },
    { start: 0.30, dur: 0.32, fStart: 3100, fEnd: 1180, pan: 0.00, amp: 1.15 },
  ];

  const bpA = slashes.map(() => new Biquad());
  const bpB = slashes.map(() => new Biquad());
  const phases = slashes.map(() => [0, 0, 0]);
  let pSub = 0, pTri = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;
    let sL = 0;
    let sR = 0;

    for (let k = 0; k < slashes.length; k++) {
      const sl = slashes[k];
      if (t >= sl.start && t < sl.start + sl.dur) {
        const u = (t - sl.start) / sl.dur;
        const env = Math.sin(Math.min(1, u / 0.14) * Math.PI * 0.5) * Math.pow(1 - u, 1.35);
        const f = lerp(sl.fStart, sl.fEnd, Math.pow(u, 0.72));

        // Micro-broutage de griffe qui racle l'ardoise / le verre
        const scrape = 0.65 + 0.35 * Math.sin(TWO_PI * (55 + 40 * k) * t);
        phases[k][0] += (TWO_PI * f) / SR;
        phases[k][1] += (TWO_PI * f * 1.414) / SR;
        phases[k][2] += (TWO_PI * f * 2.31) / SR;

        const metal = (
          Math.sin(phases[k][0] + Math.sin(phases[k][1]) * 0.85) * 0.55
          + Math.sin(phases[k][2]) * 0.28
        ) * scrape;

        bpA[k].setBandPass(f * 0.95, 5.5);
        bpB[k].setBandPass(lerp(1800, 4800, 1 - u), 1.6);
        const hiss = bpA[k].process(noise) * 1.1 + bpB[k].process(noise) * 0.45;

        const v = (metal * 0.62 + hiss * 0.78) * env * sl.amp;
        const [gL, gR] = panGains(lerp(sl.pan, -sl.pan * 0.35, u));
        sL += v * gL;
        sR += v * gR;
      }
    }

    // Grondement sombre de prédateur en dessous
    const bEnv = Math.min(1, t / 0.08) * Math.exp(-Math.max(0, t - 0.32) * 3.8);
    pSub += (TWO_PI * (58 - 10 * t)) / SR;
    pTri += (TWO_PI * (82 - 14 * t)) / SR;
    const bass = (Math.sin(pSub) * 0.85 + Math.tanh(Math.sin(pTri) * 2.2) * 0.32) * bEnv;

    dry.L[i] = (sL * 0.55 + bass * 0.62) * 0.55;
    dry.R[i] = (sR * 0.55 + bass * 0.62) * 0.55;
  }

  return applyCathedralReverb(dry, { tailSec: 0.60, wetMix: 0.32, roomSize: 0.80, damp: 0.38, preDelayMs: 12 });
}

// ============================================================================
// 05. LA BOÎTE À MUSIQUE MAUDITE — 3 notes cristallines dont la 3e déraille
// ============================================================================
function synth05BoiteMusiqueMaudite() {
  const rng = mulberry32(5005);
  const dry = createStereo(1.55);

  // Notes : C#6 (1108.73), A5 (880.0), F#5 (739.99 -> qui déraille vers C5 puis chute)
  const notes = [
    { start: 0.04, freq: 1108.73, dur: 0.52, pan: -0.22, warp: false },
    { start: 0.31, freq: 880.00, dur: 0.54, pan: 0.20, warp: false },
    { start: 0.58, freq: 739.99, dur: 0.92, pan: 0.00, warp: true },
  ];

  const p1 = [0, 0, 0], p2 = [0, 0, 0], p3 = [0, 0, 0];
  const clickBp = new Biquad(); clickBp.setBandPass(4200, 2.2);
  const springBp = new Biquad(); springBp.setBandPass(920, 4.5);
  let pSub = 0, pDark = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;
    let sL = 0;
    let sR = 0;

    for (let k = 0; k < notes.length; k++) {
      const nt = notes[k];
      if (t >= nt.start && t < nt.start + nt.dur) {
        const tn = t - nt.start;
        let f = nt.freq;
        let dec = 0.28;

        if (nt.warp) {
          dec = 0.55;
          // Après 0.09s, le mécanisme déraille et tord la note vers le bas
          if (tn > 0.09) {
            const tw = tn - 0.09;
            const bend = Math.pow(Math.min(1, tw / 0.55), 1.35);
            const wobble = 1 + 0.025 * Math.sin(TWO_PI * 13.5 * tw) * Math.exp(-tw * 2.2);
            f = nt.freq * Math.pow(2, -7.2 * bend / 12) * wobble; // Chute de plus d'une quinte/triton
          }
        }

        p1[k] += (TWO_PI * f) / SR;
        p2[k] += (TWO_PI * f * 2.756) / SR; // Partiel métallique de lame d'acier
        p3[k] += (TWO_PI * f * 5.404) / SR;

        const env = (1 - Math.exp(-tn * 650)) * Math.exp(-tn / dec);
        const tine = Math.sin(p1[k]) * 0.78
          + Math.sin(p2[k]) * 0.24 * Math.exp(-tn * 14)
          + Math.sin(p3[k]) * 0.11 * Math.exp(-tn * 28);
        const pluck = clickBp.process(noise) * Math.exp(-tn * 180) * 0.45;

        const [gL, gR] = panGains(nt.pan);
        sL += (tine * env + pluck) * gL * 0.72;
        sR += (tine * env + pluck) * gR * 0.72;
      }
    }

    // Ressort qui lâche + montée abyssale dès que la 3e note déraille (t >= 0.67s)
    if (t >= 0.66) {
      const td = t - 0.66;
      const snap = springBp.process(noise) * Math.exp(-td * 22) * Math.sin(TWO_PI * 38 * td) * 0.65;
      const fSub = lerp(56, 37, Math.min(1, td / 0.65));
      pSub += (TWO_PI * fSub) / SR;
      pDark += (TWO_PI * fSub * 1.414) / SR; // Triton sombre
      const subEnv = Math.min(1, td / 0.08) * Math.exp(-Math.max(0, td - 0.22) * 3.1);
      const abyss = (Math.sin(pSub) * 0.92 + Math.tanh(Math.sin(pDark) * 2.6) * 0.36) * subEnv;
      sL += abyss * 0.78 + snap * 0.8;
      sR += abyss * 0.78 - snap * 0.8;
    }

    dry.L[i] = sL * 0.56;
    dry.R[i] = sR * 0.56;
  }

  return applyCathedralReverb(dry, { tailSec: 0.75, wetMix: 0.42, roomSize: 0.86, damp: 0.34, preDelayMs: 18 });
}

// ============================================================================
// 06. L'ORGUE QUI S'EFFONDRE — Accord de cathédrale puissant qui agonise
// ============================================================================
function synth06OrgueEffondre() {
  const rng = mulberry32(6006);
  const dry = createStereo(1.45);

  // Accord gothique sombre (Ré mineur + triton Sol# + 7e majeure Do#)
  const pipes = [
    { f: 73.42, amp: 0.75, sag: -2.2, pan: 0.00 },  // D2 (16')
    { f: 146.83, amp: 0.68, sag: -2.6, pan: -0.25 }, // D3 (8')
    { f: 220.00, amp: 0.50, sag: -3.1, pan: 0.25 },  // A3
    { f: 349.23, amp: 0.48, sag: -3.6, pan: -0.42 }, // F4
    { f: 415.30, amp: 0.44, sag: -2.9, pan: 0.42 },  // G#4 (triton)
    { f: 554.37, amp: 0.34, sag: -4.1, pan: -0.15 }, // C#5 (tension vampirique)
  ];

  const ph = pipes.map(() => 0);
  const chiffBp = new Biquad(); chiffBp.setBandPass(2200, 1.8);

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;
    let sL = 0;
    let sR = 0;

    // Enveloppe d'orgue : attaque franche, tenue courte, puis effondrement du souffle
    const att = 1 - Math.exp(-t * 95);
    const rel = t < 0.34 ? 1.0 : Math.exp(-(t - 0.34) * 2.15);
    const env = att * rel;

    // Effondrement progressif de la hauteur après 0.30s (soufflet qui meurt)
    const sagT = t < 0.30 ? 0 : Math.pow(clamp((t - 0.30) / 1.15, 0, 1), 1.45);

    for (let k = 0; k < pipes.length; k++) {
      const pp = pipes[k];
      const f = pp.f * Math.pow(2, (pp.sag * sagT) / 12);
      ph[k] += (TWO_PI * f) / SR;
      const p = ph[k];

      // Timbre riche de tuyau d'orgue (fondamentale + 2e, 3e, 4e, 6e harmoniques)
      const pipeTone = Math.sin(p) * 0.55
        + Math.sin(p * 2) * 0.32
        + Math.sin(p * 3) * 0.18
        + Math.sin(p * 4) * 0.11
        + Math.sin(p * 6) * 0.05;

      const [gL, gR] = panGains(pp.pan);
      sL += pipeTone * pp.amp * env * gL;
      sR += pipeTone * pp.amp * env * gR;
    }

    // Souffle d'air à l'attaque des tuyaux ("chiff")
    const chiff = chiffBp.process(noise) * Math.exp(-t * 24) * 0.28;
    dry.L[i] = Math.tanh((sL + chiff) * 0.42);
    dry.R[i] = Math.tanh((sR + chiff) * 0.42);
  }

  return applyCathedralReverb(dry, { tailSec: 0.90, wetMix: 0.48, roomSize: 0.90, damp: 0.32, preDelayMs: 26 });
}

// ============================================================================
// 07. LE COR DE TRAQUE DES OMBRES — Trompe grave, rauque et brumeuse
// ============================================================================
function synth07CorTraqueOmbres() {
  const rng = mulberry32(7007);
  const dry = createStereo(1.38);

  const brassLpL = new Biquad();
  const brassLpR = new Biquad();
  const airBp = new Biquad(); airBp.setBandPass(680, 2.2);

  let p1 = 0, p2 = 0, p3 = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;

    // Enveloppe majestueuse de cor de chasse sombre
    const att = Math.pow(clamp(t / 0.16, 0, 1), 1.3);
    const rel = t < 0.78 ? 1.0 : Math.exp(-(t - 0.78) * 3.4);
    const env = att * rel;

    // Glissando d'entrée vers Ré2 (73.4 Hz) + léger vibrato sauvage
    const scoop = lerp(0.88, 1.0, Math.min(1, t / 0.14));
    const vib = 1 + 0.008 * Math.sin(TWO_PI * 4.8 * t) * Math.min(1, t / 0.35);
    const fBase = 73.42 * scoop * vib;

    // Deuxième voix fantôme en quinte qui glisse de La2 vers Sol#2 (triton inquiétant)
    const fGhost = lerp(110.0, 103.83, clamp((t - 0.28) / 0.55, 0, 1)) * scoop * vib;

    p1 += (TWO_PI * fBase) / SR;
    p2 += (TWO_PI * fBase * 1.004) / SR; // Légère épaisseur de pavillon
    p3 += (TWO_PI * fGhost) / SR;

    // Cuivre rauque par saturation harmonique (saw douce + drive)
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
// 08. LA ROSE DE CRISTAL QUI ÉCLATE — Éclat de verre noir + vague d'ombre
// ============================================================================
function synth08RoseCristalEclate() {
  const rng = mulberry32(8008);
  const dry = createStereo(1.25);

  // 32 éclats de cristal dispersés dans le temps et l'espace stéréo
  const shards = [];
  for (let k = 0; k < 32; k++) {
    const start = k < 10
      ? 0.03 + rng() * 0.045 // Explosion initiale dense
      : 0.075 + Math.pow(rng(), 1.45) * 0.46; // Pétales de verre qui retombent
    shards.push({
      start,
      f1: 2100 + rng() * 5400,
      f2: 3400 + rng() * 6200,
      dec: 0.025 + rng() * 0.085,
      amp: (k < 10 ? 0.55 : 0.22) * (0.65 + rng() * 0.55),
      pan: rng() * 1.8 - 0.9,
    });
  }

  const snapHp = new Biquad(); snapHp.setHighPass(3200, 1.2);
  const shadowBp = new Biquad();
  let pPing = 0, pSub = 0, pWave = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;
    let sL = 0;
    let sR = 0;

    // Tension cristalline brève juste avant la cassure (0 -> 0.045s)
    if (t < 0.06) {
      pPing += (TWO_PI * 2960) / SR;
      const e = Math.sin((t / 0.06) * Math.PI) * 0.35;
      sL += Math.sin(pPing) * e;
      sR += Math.sin(pPing) * e;
    }

    // Impact sec du verre qui cède à 0.03s
    if (t >= 0.028 && t < 0.14) {
      const ts = t - 0.028;
      const crack = snapHp.process(noise) * Math.exp(-ts * 48) * 1.3;
      sL += crack;
      sR += crack;
    }

    // Pluie d'éclats cristallins
    for (let k = 0; k < shards.length; k++) {
      const sh = shards[k];
      if (t >= sh.start && t < sh.start + sh.dec * 5) {
        const ts = t - sh.start;
        const env = (1 - Math.exp(-ts * 900)) * Math.exp(-ts / sh.dec);
        const v = (Math.sin(TWO_PI * sh.f1 * ts) * 0.65 + Math.sin(TWO_PI * sh.f2 * ts) * 0.35) * env * sh.amp;
        const [gL, gR] = panGains(sh.pan);
        sL += v * gL;
        sR += v * gR;
      }
    }

    // Vague d'ombre grave qui engloutit les éclats (0.10s -> 1.20s)
    if (t >= 0.10) {
      const tw = t - 0.10;
      const wEnv = Math.min(1, tw / 0.14) * Math.exp(-Math.max(0, tw - 0.25) * 2.9);
      const fSub = lerp(74, 38, Math.min(1, tw / 0.55));
      pSub += (TWO_PI * fSub) / SR;
      pWave += (TWO_PI * fSub * 1.498) / SR;
      shadowBp.setBandPass(lerp(280, 1150, Math.sin(Math.min(1, tw / 0.7) * Math.PI)), 2.2);
      const mist = shadowBp.process(noise) * wEnv * 0.45;
      const sub = (Math.sin(pSub) * 0.92 + Math.tanh(Math.sin(pWave) * 2.0) * 0.28) * wEnv;
      sL += (sub + mist * 0.9) * 0.72;
      sR += (sub + mist * 1.1) * 0.72;
    }

    dry.L[i] = sL * 0.52;
    dry.R[i] = sR * 0.52;
  }

  return applyCathedralReverb(dry, { tailSec: 0.72, wetMix: 0.40, roomSize: 0.85, damp: 0.28, preDelayMs: 16 });
}

// ============================================================================
// 09. L'HORLOGE FIGÉE ET LE COUP DE FAUX — Balancier + sifflement tranchant
// ============================================================================
function synth09HorlogeFaux() {
  const rng = mulberry32(9009);
  const dry = createStereo(1.32);

  const woodBp = new Biquad(); woodBp.setBandPass(420, 3.2);
  const gearBp = new Biquad(); gearBp.setBandPass(2600, 4.0);
  const whooshBp = new Biquad();
  const edgeBp = new Biquad();

  let pEdge = 0, pSub = 0;

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    const noise = rng() * 2 - 1;
    let sL = 0;
    let sR = 0;

    // 1) Coup solennel de balancier d'horloge ancienne à 0.03s (bois + mécanisme + cloche grave)
    if (t >= 0.025 && t < 0.65) {
      const tc = t - 0.025;
      const wood = woodBp.process(noise) * Math.exp(-tc * 44) * 1.45;
      const gear = gearBp.process(noise) * Math.exp(-tc * 110) * 0.95;
      const chime = (
        Math.sin(TWO_PI * 164.81 * tc) * 0.55 * Math.exp(-tc * 4.5)
        + Math.sin(TWO_PI * 246.94 * tc) * 0.30 * Math.exp(-tc * 6.5)
        + Math.sin(TWO_PI * 493.88 * tc) * 0.16 * Math.exp(-tc * 11.0)
      ) * (1 - Math.exp(-tc * 300));
      sL += (wood + gear + chime) * 0.82;
      sR += (wood + gear * 0.85 + chime) * 0.82;
    }

    // 2) Second clic plus sec et figé à 0.34s (temps qui s'arrête)
    if (t >= 0.34 && t < 0.44) {
      const tc = t - 0.34;
      const tick = gearBp.process(noise) * Math.exp(-tc * 130) * 0.95
        + Math.sin(TWO_PI * 620 * tc) * Math.exp(-tc * 65) * 0.25;
      sL += tick * 0.7;
      sR += tick * 0.7;
    }

    // 3) Grand coup de faux qui fend l'air de gauche à droite (0.46s -> 1.15s)
    if (t >= 0.46) {
      const ts = t - 0.46;
      const u = clamp(ts / 0.56, 0, 1);
      const bellEnv = Math.sin(u * Math.PI);
      const sharpPeak = Math.pow(bellEnv, 1.55);

      // Effet Doppler : monte vers le centre (u=0.48), puis plonge en passant
      const doppler = u < 0.48
        ? lerp(0.75, 1.22, u / 0.48)
        : lerp(1.22, 0.52, (u - 0.48) / 0.52);

      whooshBp.setBandPass(920 * doppler, 2.6);
      edgeBp.setBandPass(2650 * doppler, 6.2);
      const whoosh = whooshBp.process(noise) * sharpPeak * 1.45;
      const steelAir = edgeBp.process(noise) * sharpPeak * 1.05;

      pEdge += (TWO_PI * (1480 * doppler)) / SR;
      const bladeSing = Math.sin(pEdge) * Math.pow(bellEnv, 2.2) * 0.26;

      const [gL, gR] = panGains(lerp(-0.92, 0.92, u));
      sL += (whoosh + steelAir + bladeSing) * gL;
      sR += (whoosh + steelAir + bladeSing) * gR;

      // Impact grave au passage de la lame (ts = 0.25s)
      if (ts >= 0.23) {
        const ti = ts - 0.23;
        pSub += (TWO_PI * (52 * Math.exp(-ti * 10) + 36)) / SR;
        const sub = Math.sin(pSub) * (1 - Math.exp(-ti * 220)) * Math.exp(-ti * 4.8) * 0.85;
        sL += sub;
        sR += sub;
      }
    }

    dry.L[i] = sL * 0.52;
    dry.R[i] = sR * 0.52;
  }

  return applyCathedralReverb(dry, { tailSec: 0.72, wetMix: 0.38, roomSize: 0.85, damp: 0.36, preDelayMs: 16 });
}

// ============================================================================
// 10. LE CHŒUR INVERSÉ & CŒUR QUI S'EMBALLE — Montée spectrale inversée + lub-dub
// ============================================================================
function synth10ChoeurInverseCoeur() {
  const rng = mulberry32(1010);
  const peakSec = 0.82;
  const peakN = Math.round(peakSec * SR);

  // Étape A : générer le chœur + verre cristallin en avant puis l'inverser après réverbe
  // pour obtenir un vrai "reverse reverb swell" cinématographique !
  const choirFwd = createStereo(0.45);
  const freqs = [369.99, 523.25, 622.25, 739.99]; // F#4, C5, D#5, F#5 (triton occulte)
  const f1 = new Biquad(); f1.setBandPass(780, 3.8);
  const f2 = new Biquad(); f2.setBandPass(1720, 4.4);
  const pCar = freqs.map(() => 0);
  const pMod = freqs.map(() => 0);

  for (let i = 0; i < choirFwd.n; i++) {
    const t = i / SR;
    const env = (1 - Math.exp(-t * 160)) * Math.exp(-t * 5.2);
    const vib = 1 + 0.007 * Math.sin(TWO_PI * 5.6 * t);
    let glassL = 0, glassR = 0, rawChoir = 0;

    for (let k = 0; k < freqs.length; k++) {
      const fk = freqs[k] * vib;
      pCar[k] += (TWO_PI * fk) / SR;
      pMod[k] += (TWO_PI * fk * 2.756) / SR;
      const g = Math.sin(pCar[k] + 0.45 * Math.sin(pMod[k])) * 0.38;
      const [gL, gR] = panGains(k % 2 === 0 ? -0.45 : 0.45);
      glassL += g * gL;
      glassR += g * gR;
      rawChoir += (((pCar[k] / TWO_PI) % 1) * 2 - 1) * 0.28;
    }

    const voc = f1.process(rawChoir) * 0.95 + f2.process(rawChoir) * 0.65;
    choirFwd.L[i] = (glassL * 0.55 + voc * 0.72) * env;
    choirFwd.R[i] = (glassR * 0.55 + voc * 0.72) * env;
  }

  const choirWet = applyCathedralReverb(choirFwd, { tailSec: 0.42, wetMix: 0.65, roomSize: 0.88, damp: 0.30, preDelayMs: 8 });

  // Étape B : assembler le chœur inversé jusqu'au pic (0.82s) + double battement de cœur + écho final
  const dry = createStereo(1.05);
  let pBeat1 = 0, pBeat2 = 0;
  const mistBp = new Biquad();

  for (let i = 0; i < dry.n; i++) {
    const t = i / SR;
    let sL = 0;
    let sR = 0;

    // Chœur inversé qui enfle vers peakN puis coupe net
    if (i < peakN) {
      const revIdx = peakN - 1 - i;
      if (revIdx < choirWet.n) {
        const cutFade = i > peakN - Math.round(0.018 * SR)
          ? (peakN - i) / Math.round(0.018 * SR)
          : 1.0;
        const boost = Math.pow(i / peakN, 0.75) * 1.15;
        sL += choirWet.L[revIdx] * boost * cutFade;
        sR += choirWet.R[revIdx] * boost * cutFade;
      }
      // Souffle de brume qui monte vers le pic
      const u = i / peakN;
      mistBp.setBandPass(lerp(550, 3200, u * u), 2.6);
      const mist = mistBp.process(rng() * 2 - 1) * Math.pow(u, 2.2) * 0.32;
      sL += mist * 0.9;
      sR += mist * 1.1;
    }

    // Double battement de cœur massif ("lub-dub" à 0.05s et 0.29s) + coup final au pic (0.79s)
    if (t >= 0.05 && t < 0.27) {
      const tb = t - 0.05;
      pBeat1 += (TWO_PI * (38 + 30 * Math.exp(-tb * 24))) / SR;
      const hb = Math.sin(pBeat1) * (1 - Math.exp(-tb * 280)) * Math.exp(-tb * 14) * 0.88;
      sL += hb; sR += hb;
    }
    if (t >= 0.29 && t < 0.56) {
      const tb = t - 0.29;
      pBeat2 += (TWO_PI * (42 + 36 * Math.exp(-tb * 22))) / SR;
      const hb = Math.sin(pBeat2) * (1 - Math.exp(-tb * 300)) * Math.exp(-tb * 12) * 1.05;
      sL += hb; sR += hb;
    }

    dry.L[i] = sL * 0.56;
    dry.R[i] = sR * 0.56;
  }

  return applyCathedralReverb(dry, { tailSec: 0.72, wetMix: 0.36, roomSize: 0.86, damp: 0.35, preDelayMs: 18 });
}

// ============================================================================
// Génération des 10 WAV + compilation complète
// ============================================================================
const PROPOSALS = [
  { file: '01_glas_fele.wav', label: '01 - Le Glas Fele', fn: synth01GlasFele },
  { file: '02_dechirure_ombre.wav', label: '02 - La Dechirure d Ombre', fn: synth02DechirureOmbre },
  { file: '03_souffle_masque.wav', label: '03 - Le Souffle derriere le Masque', fn: synth03SouffleMasque },
  { file: '04_griffes_nuit.wav', label: '04 - Les Griffes qui Fendent la Nuit', fn: synth04GriffesNuit },
  { file: '05_boite_musique_maudite.wav', label: '05 - La Boite a Musique Maudite', fn: synth05BoiteMusiqueMaudite },
  { file: '06_orgue_effondre.wav', label: '06 - L Orgue qui S effondre', fn: synth06OrgueEffondre },
  { file: '07_cor_traque_ombres.wav', label: '07 - Le Cor de Traque des Ombres', fn: synth07CorTraqueOmbres },
  { file: '08_rose_cristal_eclate.wav', label: '08 - La Rose de Cristal qui Eclate', fn: synth08RoseCristalEclate },
  { file: '09_horloge_faux.wav', label: '09 - L Horloge Figee et le Coup de Faux', fn: synth09HorlogeFaux },
  { file: '10_choeur_inverse_coeur.wav', label: '10 - Le Choeur Inverse & Coeur qui S emballe', fn: synth10ChoeurInverseCoeur },
];

fs.mkdirSync(OUT_DIR, { recursive: true });

const rendered = [];
console.log(`Génération des 10 prototypes Varehim dans ${OUT_DIR}...\n`);

for (const prop of PROPOSALS) {
  const raw = prop.fn();
  const { buf, rmsDb, peakDb, durSec } = finalizeStereo(raw, -13.5, 0.90);
  const outPath = path.join(OUT_DIR, prop.file);
  writeWavStereo16(outPath, buf);
  rendered.push({ prop, buf });
  console.log(`  OK  ${prop.file.padEnd(32)} | ${durSec.toFixed(2)}s | RMS ${rmsDb.toFixed(1)} dB | Peak ${peakDb.toFixed(1)} dB`);
}

// Compilation : les 10 sons à la suite avec 1.05s de pause entre chaque
const gapN = Math.round(1.05 * SR);
const leadN = Math.round(0.35 * SR);
let totalN = leadN;
for (const r of rendered) totalN += r.buf.n + gapN;

const allBuf = { L: new Float64Array(totalN), R: new Float64Array(totalN), n: totalN };
let cursor = leadN;
for (const r of rendered) {
  allBuf.L.set(r.buf.L, cursor);
  allBuf.R.set(r.buf.R, cursor);
  cursor += r.buf.n + gapN;
}

const allPath = path.join(OUT_DIR, '00_ALL_10_varehim_spawn.wav');
writeWavStereo16(allPath, allBuf);
console.log(`\n  OK  00_ALL_10_varehim_spawn.wav      | ${(totalN / SR).toFixed(2)}s (les 10 propositions a la suite)`);
