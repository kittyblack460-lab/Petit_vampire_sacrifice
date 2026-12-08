#!/usr/bin/env node
/**
 * Vampire Ascension — Prototypes audio V3 : Clavecin Baroque ACOUSTIQUE (GRAVE -> AIGU)
 * Améliorations V3 :
 *   - Démarre dans les vraies cordes GRAVES du clavecin de concert (Ré2 = 73.4 Hz / La2 = 110 Hz)
 *   - Montée progressive GRAVE -> MÉDIUM -> AIGU (plafonnée à D6 = 1175 Hz max, jamais "très aigu" ni strident)
 *   - Le registre brillant 4' s'ouvre progressivement pendant la montée (sombre et boisé au début, lumineux à la fin)
 *   - Table d'harmonie en épicéa étendue aux basses (résonance 92 Hz + HP 48 Hz) pour la profondeur des cordes graves
 *   - Modélisation physique pure (guide d'onde Karplus-Strong + Thiran allpass), zéro FM / zéro bip digital
 */

import fs from 'node:fs';
import path from 'node:path';

const SR = 44100;
const TWO_PI = Math.PI * 2;
const OUT_DIR = path.resolve('SoundtrackPrototypes/SacrificeAudioTests/v3_grave_vers_aigu');

function mulberry32(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function midiToFreq(midi) {
  return 440.0 * Math.pow(2.0, (midi - 69.0) / 12.0);
}

function clamp(v, lo, hi) {
  return v < lo ? lo : (v > hi ? hi : v);
}

function lerp(a, b, t) {
  return a + (b - a) * t;
}

function panGains(pan) {
  const u = clamp((pan + 1) * 0.5, 0, 1);
  const angle = u * Math.PI * 0.5;
  return [Math.cos(angle), Math.sin(angle)];
}

class Biquad {
  constructor() {
    this.b0 = 1; this.b1 = 0; this.b2 = 0;
    this.a1 = 0; this.a2 = 0;
    this.x1 = 0; this.x2 = 0;
    this.y1 = 0; this.y2 = 0;
  }

  setBandPass(fc, q) {
    const w0 = (TWO_PI * clamp(fc, 20, SR * 0.45)) / SR;
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = alpha / a0;
    this.b1 = 0;
    this.b2 = -alpha / a0;
    this.a1 = (-2 * Math.cos(w0)) / a0;
    this.a2 = (1 - alpha) / a0;
    return this;
  }

  setLowPass(fc, q = 0.707) {
    const w0 = (TWO_PI * clamp(fc, 20, SR * 0.45)) / SR;
    const cosW = Math.cos(w0);
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = ((1 - cosW) * 0.5) / a0;
    this.b1 = (1 - cosW) / a0;
    this.b2 = ((1 - cosW) * 0.5) / a0;
    this.a1 = (-2 * cosW) / a0;
    this.a2 = (1 - alpha) / a0;
    return this;
  }

  setHighPass(fc, q = 0.707) {
    const w0 = (TWO_PI * clamp(fc, 20, SR * 0.45)) / SR;
    const cosW = Math.cos(w0);
    const alpha = Math.sin(w0) / (2 * Math.max(0.1, q));
    const a0 = 1 + alpha;
    this.b0 = ((1 + cosW) * 0.5) / a0;
    this.b1 = -(1 + cosW) / a0;
    this.b2 = ((1 + cosW) * 0.5) / a0;
    this.a1 = (-2 * cosW) / a0;
    this.a2 = (1 - alpha) / a0;
    return this;
  }

  process(x) {
    const y = this.b0 * x + this.b1 * this.x1 + this.b2 * this.x2 - this.a1 * this.y1 - this.a2 * this.y2;
    this.x2 = this.x1; this.x1 = x;
    this.y2 = this.y1; this.y1 = y;
    return y;
  }
}

/**
 * Guide d'onde physique Karplus-Strong pour corde de clavecin en laiton (D2 = 73.4 Hz jusqu'à D6 = 1175 Hz)
 */
function synthesizePluckedString({
  freq,
  holdFrames,
  releaseFrames,
  velocity,
  pluckPos = 0.145,
  brightness = 0.28,
  decayRate = 0.9985,
  seed = 1,
}) {
  const totalLen = holdFrames + releaseFrames;
  const out = new Float64Array(totalLen);
  const rng = mulberry32(seed);

  const g = clamp(brightness, 0.10, 0.46);
  const exactDelay = SR / Math.max(40, freq) - g;
  if (exactDelay < 2.2) return out;

  const M = Math.max(2, Math.floor(exactDelay - 0.5));
  const frac = exactDelay - M;
  const apCoeff = (1.0 - frac) / (1.0 + frac);

  const ring = new Float64Array(M);

  const pluckOffset = Math.max(1, Math.min(M - 1, Math.round(M * pluckPos)));
  const pad = pluckOffset + 32;
  const rawNoise = new Float64Array(M + pad);

  // Filtrage d'excitation plus chaud dans les graves pour éviter tout bourdonnement synthétique
  const lowFactor = clamp((freq - 70) / 500, 0, 1);
  const excCutoff = lerp(1650, 5200, clamp(velocity * 0.6 + lowFactor * 0.4, 0, 1));
  const lpInit = new Biquad().setLowPass(excCutoff, 0.78);
  for (let i = 0; i < rawNoise.length; i++) {
    const n = (rng() + rng() - 1.0);
    rawNoise[i] = lpInit.process(n);
  }

  let mean = 0;
  for (let i = 0; i < M; i++) {
    const a = rawNoise[i + pad];
    const b = rawNoise[i + pad - pluckOffset];
    // Dans les graves, un peigne un peu plus doux préserve un beau corps fondamental chaud
    const combMix = lerp(0.72, 0.86, lowFactor);
    ring[i] = a - combMix * b;
    mean += ring[i];
  }
  mean /= M;
  let peak = 0;
  for (let i = 0; i < M; i++) {
    ring[i] -= mean;
    const ab = Math.abs(ring[i]);
    if (ab > peak) peak = ab;
  }
  const initNorm = peak > 1e-6 ? 1.0 / peak : 1.0;
  for (let i = 0; i < M; i++) ring[i] *= initNorm;

  let rIdx = 0;
  let prevSample = 0;
  let apPrevX = 0;
  let apPrevY = 0;
  const dispA = -0.12;
  let dispPrevX = 0;
  let dispPrevY = 0;

  const attackFrames = Math.max(1, Math.round(0.0022 * SR));
  const releaseDamp = Math.pow(0.003, 1.0 / Math.max(32, releaseFrames));
  let dampMult = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const s = ring[rIdx];
    const lp = (1.0 - g) * s + g * prevSample;
    prevSample = s;

    const disp = dispA * lp + dispPrevX - dispA * dispPrevY;
    dispPrevX = lp;
    dispPrevY = disp;

    const delayed = apCoeff * disp + apPrevX - apCoeff * apPrevY;
    apPrevX = disp;
    apPrevY = delayed;

    const isReleased = i >= holdFrames;
    const rho = isReleased ? decayRate * 0.962 : decayRate;
    ring[rIdx] = delayed * rho;
    rIdx++;
    if (rIdx >= M) rIdx = 0;

    if (isReleased) dampMult *= releaseDamp;
    const att = i < attackFrames ? (0.5 - 0.5 * Math.cos((Math.PI * i) / attackFrames)) : 1.0;
    out[i] = delayed * att * dampMult;
  }

  return out;
}

class AcousticHallCanvas {
  constructor(durationSec) {
    this.frames = Math.ceil(durationSec * SR);
    this.harpL = new Float64Array(this.frames);
    this.harpR = new Float64Array(this.frames);
    this.orchL = new Float64Array(this.frames);
    this.orchR = new Float64Array(this.frames);
    this.revL = new Float64Array(this.frames);
    this.revR = new Float64Array(this.frames);
  }

  addHarpSample(idx, l, r, revSend = 0.20) {
    if (idx < 0 || idx >= this.frames) return;
    this.harpL[idx] += l;
    this.harpR[idx] += r;
    this.revL[idx] += l * revSend;
    this.revR[idx] += r * revSend;
  }

  addOrchSample(idx, l, r, revSend = 0.34) {
    if (idx < 0 || idx >= this.frames) return;
    this.orchL[idx] += l;
    this.orchR[idx] += r;
    this.revL[idx] += l * revSend;
    this.revR[idx] += r * revSend;
  }

  /**
   * Note de clavecin acoustique (de Ré2 grave jusqu'à Ré6 chantant)
   */
  addAcousticHarpsichordNote({
    startSec,
    durSec = 0.16,
    midi = 50,
    velocity = 0.85,
    coupler4 = 0.18,
    pan = 0.0,
    revSend = 0.20,
    seed = 100,
  }) {
    const f0 = midiToFreq(midi);
    const startFrame = Math.round(startSec * SR);
    const holdFrames = Math.max(16, Math.round(durSec * SR));
    const releaseFrames = Math.round(0.090 * SR);
    const totalLen = holdFrames + releaseFrames;
    if (startFrame >= this.frames) return;

    const [gL, gR] = panGains(pan);
    const rng = mulberry32(seed);

    // Tessiture normalisée de D2 (38) à D6 (86)
    const highness = clamp((midi - 38) / 48, 0, 1);
    // Cordes graves plus boisées/chaudes, cordes aiguës claires mais jamais stridentes
    const bright8 = lerp(0.32, 0.24, Math.sin(highness * Math.PI * 0.85));
    const decay8 = lerp(0.9991, 0.9968, highness);

    const s8a = synthesizePluckedString({
      freq: f0,
      holdFrames,
      releaseFrames,
      velocity,
      pluckPos: lerp(0.19, 0.135, highness),
      brightness: bright8,
      decayRate: decay8,
      seed: seed * 3 + 1,
    });

    const s8b = synthesizePluckedString({
      freq: f0 * 1.00065,
      holdFrames,
      releaseFrames,
      velocity: velocity * 0.90,
      pluckPos: lerp(0.22, 0.165, highness),
      brightness: bright8 + 0.04,
      decayRate: decay8 - 0.00025,
      seed: seed * 3 + 2,
    });

    let s4 = null;
    if (coupler4 > 0.02 && f0 * 2.0 < 2800) {
      s4 = synthesizePluckedString({
        freq: f0 * 2.0011,
        holdFrames: Math.round(holdFrames * 0.85),
        releaseFrames,
        velocity: velocity * 0.86,
        pluckPos: 0.155,
        brightness: clamp(bright8 + 0.06, 0.20, 0.42),
        decayRate: 0.9962,
        seed: seed * 3 + 3,
      });
    }

    // Touche bois chaude (plus profonde sur les touches graves!) + plectre doux
    const woodFrames = Math.round(0.018 * SR);
    const woodBp = new Biquad().setBandPass(lerp(135, 270, highness), 2.3);
    const quillBp = new Biquad().setBandPass(lerp(1700, 3100, highness), 1.8);

    // Compensation douce de niveau : les cordes graves (D2/A2) portent une belle assise chaleureuse
    const registerBoost = lerp(1.18, 0.92, highness);
    const amp = 0.86 * registerBoost * (0.62 + 0.38 * velocity);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0) continue;
      if (idx >= this.frames) break;

      let v = s8a[i] * 0.64 + s8b[i] * 0.42;
      if (s4 && i < s4.length) v += s4[i] * coupler4 * 0.38;

      if (i < woodFrames) {
        const u = i / woodFrames;
        const n = rng() * 2 - 1;
        const woodThock = woodBp.process(n) * Math.exp(-u * 6.0) * 0.26;
        const quillSnap = i < woodFrames * 0.36
          ? quillBp.process(n) * Math.sin(Math.PI * (i / (woodFrames * 0.36))) * 0.14
          : 0;
        v += woodThock + quillSnap;
      }

      const sample = v * amp;
      this.addHarpSample(idx, sample * gL, sample * gR, revSend);
    }
  }

  /**
   * Cloche de bronze acoustique (modèle modal pur, maillet feutré)
   */
  addBronzeBell({
    startSec,
    durSec = 0.55,
    midi = 69,
    amp = 0.22,
    pan = 0.0,
    revSend = 0.38,
    seed = 700,
  }) {
    const f0 = midiToFreq(midi);
    const startFrame = Math.round(startSec * SR);
    const totalLen = Math.round(durSec * SR);
    if (startFrame >= this.frames) return;

    const [gL, gR] = panGains(pan);
    const rng = mulberry32(seed);

    const ratios = [0.5, 1.0, 1.189, 1.498, 2.0, 2.756];
    const amps   = [0.22, 0.72, 0.26, 0.22, 0.30, 0.10];
    const decays = [1.8, 2.2, 3.4, 4.0, 4.8, 7.2];

    const malletBp = new Biquad().setBandPass(clamp(f0 * 2.0, 500, 2800), 2.2);
    const malletLen = Math.round(0.012 * SR);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0 || idx >= this.frames) continue;
      const t = i / SR;
      const p = i / totalLen;
      const att = t < 0.005 ? (0.5 - 0.5 * Math.cos((Math.PI * t) / 0.005)) : 1.0;

      let sum = 0;
      for (let k = 0; k < ratios.length; k++) {
        const fk = f0 * ratios[k];
        if (fk > SR * 0.34) continue;
        const dec = Math.exp((-t * decays[k]) / Math.max(0.28, durSec));
        const beat = 1.0 + 0.0018 * Math.sin(TWO_PI * (2.6 + k * 0.9) * t);
        sum += Math.sin(TWO_PI * fk * beat * t) * amps[k] * dec;
      }

      let mallet = 0;
      if (i < malletLen) {
        const u = i / malletLen;
        mallet = malletBp.process(rng() * 2 - 1) * Math.sin(Math.PI * u) * Math.exp(-u * 3.5) * 0.24;
      }

      const endFade = 1.0 - Math.pow(p, 4.0);
      const out = (sum * 0.42 + mallet) * att * endFade * amp;
      this.addOrchSample(idx, out * gL, out * gR, revSend);
    }
  }

  /**
   * Climax final 100% acoustique : timbale orchestrale + orgue à tuyaux bois + cloche grave cathédrale
   */
  addAcousticSacrificeClimax({ startSec, tier = 0 }) {
    const dur = tier >= 4 ? 1.65 : (tier >= 3 ? 1.42 : (tier >= 2 ? 1.25 : (tier === 1 ? 0.92 : 0.72)));
    const startFrame = Math.round(startSec * SR);
    const totalLen = Math.round(dur * SR);
    const rng = mulberry32(9100 + tier * 73);

    const timpF0 = tier >= 2 ? 55.0 : 73.42;
    const timpModes = [1.0, 1.504, 1.985, 2.442];
    const timpAmps = [0.85, 0.38, 0.22, 0.11];
    const timpDecays = [2.6, 4.2, 6.5, 9.5];
    const timpPh = timpModes.map(() => 0);

    const malletLp = new Biquad().setLowPass(360, 1.2);
    const chiffBp = new Biquad().setBandPass(1050, 1.6);

    const pipeFreqs = tier >= 2
      ? [73.42, 146.83, 220.0, 293.66, 349.23, 440.0, 587.33]
      : [146.83, 220.0, 293.66, 349.23];
    const pipePh = pipeFreqs.map(() => rng() * TWO_PI);
    const pipeLp = new Biquad().setLowPass(tier >= 2 ? 1550 : 1200, 0.75);

    const timpAmp = lerp(0.46, 0.64, tier / 4);
    const organAmp = lerp(0.24, 0.42, tier / 4);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0 || idx >= this.frames) continue;
      const t = i / SR;
      const p = i / totalLen;

      const pitchBend = 1.0 + 0.22 * Math.exp(-t * 18.0);
      let timpSum = 0;
      for (let m = 0; m < timpModes.length; m++) {
        timpPh[m] += (TWO_PI * timpF0 * timpModes[m] * pitchBend) / SR;
        timpSum += Math.sin(timpPh[m]) * timpAmps[m] * Math.exp(-t * timpDecays[m]);
      }
      const timpAtt = t < 0.006 ? (0.5 - 0.5 * Math.cos((Math.PI * t) / 0.006)) : 1.0;
      const skinThud = t < 0.055 ? malletLp.process(rng() * 2 - 1) * Math.exp(-t * 58.0) * 1.65 : 0;
      const timp = (timpSum * 0.55 + skinThud) * timpAtt * timpAmp;

      let orgSum = 0;
      const windFlutter = 1.0 + 0.0022 * Math.sin(TWO_PI * 4.8 * t);
      for (let k = 0; k < pipeFreqs.length; k++) {
        pipePh[k] += (TWO_PI * pipeFreqs[k] * windFlutter) / SR;
        const ph = pipePh[k];
        orgSum += Math.sin(ph) * 0.58 + Math.sin(2 * ph) * 0.26 + Math.sin(3 * ph) * 0.11 + Math.sin(4 * ph) * 0.05;
      }
      orgSum /= pipeFreqs.length;
      const chiff = t < 0.045 ? chiffBp.process(rng() * 2 - 1) * Math.exp(-t * 62.0) * 0.34 : 0;
      const orgAtt = t < 0.028 ? (t / 0.028) : 1.0;
      const orgRel = Math.pow(Math.max(0, 1.0 - p), 1.5);
      const organ = pipeLp.process(orgSum + chiff) * orgAtt * orgRel * organAmp;

      const mono = timp + organ;
      const width = organ * 0.22 * Math.sin(t * 3.5);
      this.addOrchSample(idx, mono + width, mono - width, 0.38);
    }

    this.addBronzeBell({
      startSec: startSec + 0.004,
      durSec: dur * 0.92,
      midi: 50, // D3
      amp: lerp(0.24, 0.40, tier / 4),
      pan: -0.10,
      revSend: 0.44,
      seed: 9300 + tier,
    });
    if (tier >= 2) {
      this.addBronzeBell({
        startSec: startSec + 0.012,
        durSec: dur * 0.95,
        midi: 45, // A2
        amp: 0.28,
        pan: 0.12,
        revSend: 0.46,
        seed: 9350 + tier,
      });
    }

    if (tier >= 2) {
      const chord = tier >= 4
        ? [38, 45, 50, 57, 62, 65, 69, 74, 81, 86] // Grand accord Ré2 -> Ré6 !
        : (tier >= 3 ? [38, 45, 50, 57, 62, 69, 74] : [38, 45, 50, 57, 62, 65, 69]);
      chord.forEach((m, k) => {
        this.addAcousticHarpsichordNote({
          startSec: startSec + k * 0.013,
          durSec: 0.50,
          midi: m,
          velocity: 0.94,
          coupler4: 0.32,
          pan: lerp(-0.50, 0.50, k / (chord.length - 1)),
          revSend: 0.26,
          seed: 9600 + tier * 50 + k,
        });
      });
    }
  }

  renderStereo() {
    // Table d'harmonie en épicéa étendue aux basses profondes (92 Hz -> 2200 Hz, HP à 48 Hz)
    const applyWoodSoundboard = (input) => {
      const m0 = new Biquad().setBandPass(96, 2.4);   // Résonance basse profonde des cordes D2-A2
      const m1 = new Biquad().setBandPass(185, 2.8);  // Cavité d'air principale
      const m2 = new Biquad().setBandPass(330, 3.0);  // Table d'harmonie épicéa
      const m3 = new Biquad().setBandPass(640, 2.5);  // Chaleur boisée du chevalet
      const m4 = new Biquad().setBandPass(1280, 2.3); // Présence baroque
      const m5 = new Biquad().setBandPass(2350, 2.0); // Clarté de la plume
      const hp = new Biquad().setHighPass(48, 0.707);
      const airLp = new Biquad().setLowPass(6200, 0.707);

      const out = new Float64Array(input.length);
      for (let i = 0; i < input.length; i++) {
        const x = input[i];
        const body =
          m0.process(x) * 0.48 +
          m1.process(x) * 0.44 +
          m2.process(x) * 0.52 +
          m3.process(x) * 0.48 +
          m4.process(x) * 0.40 +
          m5.process(x) * 0.28;
        out[i] = airLp.process(hp.process(x * 0.54 + body * 0.76));
      }
      return out;
    };

    const woodL = applyWoodSoundboard(this.harpL);
    const woodR = applyWoodSoundboard(this.harpR);

    const renderRoomChannel = (input, erDelaysMs, erGains, combLens, apLens) => {
      const len = input.length;
      const wet = new Float64Array(len);
      const erDelays = erDelaysMs.map((ms) => Math.round((ms / 1000) * SR));
      const combs = combLens.map((n) => ({ buf: new Float64Array(n), idx: 0, filt: 0 }));
      const aps = apLens.map((n) => ({ buf: new Float64Array(n), idx: 0 }));
      const tailLp = new Biquad().setLowPass(3200, 0.707);
      const fb = 0.74;
      const damp = 0.48;

      for (let i = 0; i < len; i++) {
        const x = input[i];
        let er = 0;
        for (let e = 0; e < erDelays.length; e++) {
          const di = i - erDelays[e];
          if (di >= 0) er += input[di] * erGains[e];
        }
        let cSum = 0;
        for (let c = 0; c < combs.length; c++) {
          const cb = combs[c];
          const y = cb.buf[cb.idx];
          cb.filt = y * (1 - damp) + cb.filt * damp;
          cb.buf[cb.idx] = x + cb.filt * fb;
          cb.idx = (cb.idx + 1) % cb.buf.length;
          cSum += y;
        }
        let s = cSum * 0.25;
        for (let a = 0; a < aps.length; a++) {
          const ap = aps[a];
          const bufOut = ap.buf[ap.idx];
          const v = s + bufOut * 0.5;
          ap.buf[ap.idx] = v;
          s = bufOut - v * 0.5;
          ap.idx = (ap.idx + 1) % ap.buf.length;
        }
        wet[i] = tailLp.process(er * 0.42 + s * 0.62);
      }
      return wet;
    };

    const roomL = renderRoomChannel(
      this.revL,
      [11.5, 22.8, 36.2, 51.0],
      [0.42, 0.30, 0.22, 0.14],
      [1557, 1617, 1491, 1422],
      [225, 556]
    );
    const roomR = renderRoomChannel(
      this.revR,
      [13.2, 25.4, 39.8, 54.5],
      [0.40, 0.28, 0.21, 0.14],
      [1583, 1643, 1517, 1447],
      [248, 579]
    );

    const outL = new Float64Array(this.frames);
    const outR = new Float64Array(this.frames);
    let peak = 0;
    for (let i = 0; i < this.frames; i++) {
      const l = Math.tanh((woodL[i] + this.orchL[i] + roomL[i] * 0.72) * 1.05);
      const r = Math.tanh((woodR[i] + this.orchR[i] + roomR[i] * 0.72) * 1.05);
      outL[i] = l;
      outR[i] = r;
      const a = Math.max(Math.abs(l), Math.abs(r));
      if (a > peak) peak = a;
    }

    const norm = peak > 0.001 ? 0.90 / peak : 1.0;
    const fadeIn = Math.round(0.003 * SR);
    const fadeOut = Math.round(0.075 * SR);
    for (let i = 0; i < this.frames; i++) {
      let env = 1.0;
      if (i < fadeIn) env *= i / fadeIn;
      if (i >= this.frames - fadeOut) env *= (this.frames - 1 - i) / fadeOut;
      outL[i] *= norm * env;
      outR[i] *= norm * env;
    }
    return { outL, outR };
  }
}

function writeStereoWav(filePath, outL, outR) {
  const numFrames = outL.length;
  const blockAlign = 4;
  const dataSize = numFrames * blockAlign;
  const buf = Buffer.alloc(44 + dataSize);

  buf.write('RIFF', 0);
  buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8);
  buf.write('fmt ', 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(2, 22);
  buf.writeUInt32LE(SR, 24);
  buf.writeUInt32LE(SR * blockAlign, 28);
  buf.writeUInt16LE(blockAlign, 32);
  buf.writeUInt16LE(16, 34);
  buf.write('data', 36);
  buf.writeUInt32LE(dataSize, 40);

  let offset = 44;
  let peak = 0;
  let sqSum = 0;
  for (let i = 0; i < numFrames; i++) {
    const l = clamp(outL[i], -1, 1);
    const r = clamp(outR[i], -1, 1);
    peak = Math.max(peak, Math.abs(l), Math.abs(r));
    sqSum += 0.5 * (l * l + r * r);
    buf.writeInt16LE(Math.round(l * 32767), offset);
    buf.writeInt16LE(Math.round(r * 32767), offset + 2);
    offset += 4;
  }

  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, buf);

  const peakDb = 20 * Math.log10(Math.max(1e-6, peak));
  const rmsDb = 20 * Math.log10(Math.max(1e-6, Math.sqrt(sqSum / numFrames)));
  return { durSec: numFrames / SR, peakDb, rmsDb };
}

// Gamme Ré mineur baroque étendue : 4 octaves complètes du GRAVE profond (D2=38) jusqu'à l'AIGU chantant (D6=86)
// Jamais au-dessus de D6 (1175 Hz) -> zéro registre "très aigu / strident" !
const BAROQUE_DM_FULL = [
  38, 40, 41, 43, 45, 46, 48, // 0..6   : D2 .. C3 (GRAVE profond)
  50, 52, 53, 55, 57, 58, 60, // 7..13  : D3 .. C4 (Baryton / Ténor chaleureux)
  62, 64, 65, 67, 69, 70, 72, // 14..20 : D4 .. C5 (Médium chantant)
  74, 76, 77, 79, 81, 82, 84, // 21..27 : D5 .. C6 (Aigu lumineux)
  86,                         // 28     : D6 (Sommet noble pour 500 filles)
];

// =========================================================================
// 1. 5 FILLES : Grave profond -> Médium chaud (D2 -> A3, 5 notes bien comptables)
// =========================================================================
function build5Girls() {
  const c = new AcousticHallCanvas(1.65);
  const rng = mulberry32(2005);
  // D2(38) -> A2(45) -> D3(50) -> F3(53) -> A3(57) : départ bien grave -> montée chaleureuse !
  const notes = [38, 45, 50, 53, 57];
  const spacings = [0.125, 0.116, 0.108, 0.100];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const frac = idx / 4;
    const isLast = idx === 4;
    const humanJitter = (rng() - 0.5) * 0.005;
    const pan = lerp(-0.26, 0.26, frac);
    c.addAcousticHarpsichordNote({
      startSec: Math.max(0.01, t + humanJitter),
      durSec: isLast ? 0.26 : 0.145,
      midi,
      velocity: lerp(0.76, 1.0, frac) + (rng() - 0.5) * 0.04,
      coupler4: lerp(0.06, 0.24, frac), // sombre au début -> plus clair à la 5e
      pan,
      revSend: 0.20,
      seed: 100 + idx * 17,
    });
    if (idx < spacings.length) t += spacings[idx];
  });

  c.addAcousticSacrificeClimax({ startSec: t + 0.130, tier: 0 });
  return c.renderStereo();
}

// =========================================================================
// 2. 10 FILLES : Grave (D2) -> Médium clair (D4), 10 notes comptables en 5 + 5
// =========================================================================
function build10Girls() {
  const c = new AcousticHallCanvas(2.15);
  const rng = mulberry32(2010);
  // D2(38) -> F2(41) -> G2(43) -> A2(45) -> C3(48) | D3(50) -> F3(53) -> G3(55) -> A3(57) -> D4(62) !
  const notes = [38, 41, 43, 45, 48, 50, 53, 55, 57, 62];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const frac = idx / 9;
    const isHalf = idx === 4;
    const isLast = idx === 9;
    const humanJitter = (rng() - 0.5) * 0.004;
    const pan = Math.sin(idx * 1.1) * 0.30;

    c.addAcousticHarpsichordNote({
      startSec: Math.max(0.01, t + humanJitter),
      durSec: isLast ? 0.28 : (isHalf ? 0.15 : 0.112),
      midi,
      velocity: lerp(0.74, 1.02, frac) + (rng() - 0.5) * 0.04,
      coupler4: lerp(0.06, 0.32, frac),
      pan,
      revSend: 0.21,
      seed: 200 + idx * 19,
    });

    if (isLast) {
      c.addAcousticHarpsichordNote({
        startSec: t + 0.008,
        durSec: 0.30,
        midi: midi - 12, // D3 en soutien d'octave
        velocity: 0.88,
        coupler4: 0.26,
        pan: -pan * 0.6,
        revSend: 0.22,
        seed: 291,
      });
      c.addBronzeBell({
        startSec: t + 0.004,
        durSec: 0.44,
        midi: 74, // D5 clair
        amp: 0.17,
        pan: 0,
        revSend: 0.36,
        seed: 295,
      });
    }

    const step = lerp(0.094, 0.070, frac) + (isHalf ? 0.034 : 0);
    if (!isLast) t += step;
  });

  c.addAcousticSacrificeClimax({ startSec: t + 0.120, tier: 1 });
  return c.renderStereo();
}

// =========================================================================
// 3. 30 FILLES : 3 vagues de 10 montant du GRAVE (D2) jusqu'à l'AIGU chantant (A4/D5)
// =========================================================================
function build30Girls() {
  const c = new AcousticHallCanvas(3.00);
  const rng = mulberry32(2030);
  let t = 0.03;

  // Vague 1 : D2..F3 (grave) | Vague 2 : A2..C4 (ténor) | Vague 3 : F3..A4/D5 (médium-aigu chantant!)
  const waveBase = [0, 5, 11];
  const waveBell = [62, 69, 74]; // D4 (#10) -> A4 (#20) -> D5 (#30)

  for (let wave = 0; wave < 3; wave++) {
    for (let i = 0; i < 10; i++) {
      const globalIdx = wave * 10 + i;
      const frac = globalIdx / 29;
      const isWaveEnd = i === 9;
      const scaleIdx = clamp(waveBase[wave] + i, 0, BAROQUE_DM_FULL.length - 1);
      const midi = isWaveEnd && wave === 2 ? 74 : BAROQUE_DM_FULL[scaleIdx];
      const humanJitter = (rng() - 0.5) * 0.003;
      const pan = Math.sin(globalIdx * 0.9) * lerp(0.24, 0.44, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isWaveEnd ? 0.24 : lerp(0.088, 0.064, frac),
        midi,
        velocity: lerp(0.74, 1.04, frac) * (isWaveEnd ? 1.10 : 1.0) + (rng() - 0.5) * 0.03,
        coupler4: lerp(0.06, 0.38, frac),
        pan,
        revSend: 0.21,
        seed: 300 + globalIdx * 17,
      });

      if (isWaveEnd) {
        c.addAcousticHarpsichordNote({
          startSec: t + 0.007,
          durSec: 0.25,
          midi: Math.max(38, midi - 12),
          velocity: 0.88,
          coupler4: 0.30,
          pan: -pan,
          revSend: 0.24,
          seed: 390 + wave,
        });
        c.addBronzeBell({
          startSec: t + 0.003,
          durSec: wave === 2 ? 0.54 : 0.36,
          midi: waveBell[wave],
          amp: 0.16 + wave * 0.04,
          pan: 0,
          revSend: 0.38,
          seed: 395 + wave,
        });
      }

      const step = lerp(0.054, 0.036, frac);
      if (globalIdx < 29) t += step + (isWaveEnd ? 0.050 : 0);
    }
  }

  c.addAcousticSacrificeClimax({ startSec: t + 0.110, tier: 2 });
  return c.renderStereo();
}

// =========================================================================
// 4. 100 FILLES : 50 pincements en 10 dizaines montant du GRAVE profond (D2) à A5 !
//    3.5 octaves complètes (73 Hz -> 880 Hz) : vrai voyage grave -> aigu !
// =========================================================================
function build100Girls() {
  const c = new AcousticHallCanvas(3.90);
  const rng = mulberry32(2100);
  let t = 0.03;

  for (let ten = 0; ten < 10; ten++) {
    const tenFrac = ten / 9;
    // Démarre à l'index 0 (D2 = 73 Hz!) et grimpe jusqu'à l'index 25 (A5 = 880 Hz)
    const baseIdx = Math.round(lerp(0, 21, tenFrac));

    for (let j = 0; j < 5; j++) {
      const globalIdx = ten * 5 + j;
      const frac = globalIdx / 49;
      const isTenEnd = j === 4;
      const isFifty = ten === 4 && isTenEnd;
      const isHundred = ten === 9 && isTenEnd;

      const scaleIdx = clamp(baseIdx + j, 0, 25); // Plafond A5 (880 Hz) !
      const midi = BAROQUE_DM_FULL[scaleIdx];
      const humanJitter = (rng() - 0.5) * 0.0025;
      const pan = Math.sin(globalIdx * 0.95) * lerp(0.28, 0.52, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isHundred ? 0.32 : (isTenEnd ? 0.15 : lerp(0.076, 0.054, frac)),
        midi,
        velocity: lerp(0.74, 1.06, frac) * (isTenEnd ? 1.12 : 0.96),
        coupler4: lerp(0.05, 0.44, frac), // grave pur au début -> brillant à 100
        pan,
        revSend: 0.21,
        seed: 400 + globalIdx * 13,
      });

      if (isTenEnd) {
        const bellMidi = clamp(midi + (ten < 3 ? 12 : 0), 57, 81); // A3 -> A5
        c.addBronzeBell({
          startSec: t + 0.003,
          durSec: isHundred ? 0.58 : (isFifty ? 0.38 : 0.26),
          midi: bellMidi,
          amp: lerp(0.13, 0.24, tenFrac) * (isFifty || isHundred ? 1.2 : 1.0),
          pan: isFifty || isHundred ? 0 : pan * 0.4,
          revSend: 0.36,
          seed: 480 + ten,
        });
      }

      if (isFifty) {
        [midi - 12, midi - 5].forEach((m, k) => {
          c.addAcousticHarpsichordNote({
            startSec: t + 0.008 * (k + 1),
            durSec: 0.24,
            midi: Math.max(38, m),
            velocity: 0.94,
            coupler4: 0.34,
            pan: k === 0 ? -0.40 : 0.40,
            revSend: 0.24,
            seed: 495 + k,
          });
        });
      }

      if (isHundred) {
        [midi - 12, midi - 5, 86].forEach((m, k) => {
          c.addAcousticHarpsichordNote({
            startSec: t + 0.009 * (k + 1),
            durSec: 0.34,
            midi: clamp(m, 38, 86),
            velocity: 1.02,
            coupler4: 0.46,
            pan: lerp(-0.48, 0.48, k / 2),
            revSend: 0.28,
            seed: 498 + k,
          });
        });
      }

      const step = lerp(0.050, 0.030, frac);
      if (globalIdx < 49) {
        t += step + (isFifty ? 0.058 : (isTenEnd ? 0.032 : 0));
      }
    }
  }

  c.addAcousticSacrificeClimax({ startSec: t + 0.120, tier: 3 });
  return c.renderStereo();
}

// =========================================================================
// 5. 500 FILLES : 5 vagues centenaires de D2 (73 Hz) -> D6 (1175 Hz) !
//    4 octaves entières du grave abyssal jusqu'à l'aigu lumineux de cathédrale !
// =========================================================================
function build500Girls() {
  const c = new AcousticHallCanvas(4.90);
  const rng = mulberry32(2500);
  let t = 0.03;

  // Vague 1 (100): D2..F3 | Vague 2 (200): A2..C4 | Vague 3 (300): D3..F4 | Vague 4 (400): A3..C5 | Vague 5 (500): F4..D6 !
  const centuryBase = [0, 4, 7, 11, 16];
  const centuryBell = [57, 62, 69, 74, 86]; // A3(100) -> D4(200) -> A4(300) -> D5(400) -> D6(500) !

  for (let cent = 0; cent < 5; cent++) {
    const centFrac = cent / 4;

    for (let i = 0; i < 15; i++) {
      const globalIdx = cent * 15 + i;
      const frac = globalIdx / 74;
      const isCentEnd = i === 14;
      const humanJitter = (rng() - 0.5) * 0.0022;

      const pat = i < 5 ? i : (i < 10 ? i - 1 : i - 2);
      const scaleIdx = clamp(centuryBase[cent] + pat, 0, BAROQUE_DM_FULL.length - 1);
      const midi = BAROQUE_DM_FULL[scaleIdx];
      const pan = Math.sin(globalIdx * 0.85) * lerp(0.30, 0.58, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isCentEnd ? 0.30 : lerp(0.070, 0.046, frac),
        midi,
        velocity: lerp(0.76, 1.08, frac) * (isCentEnd ? 1.14 : 0.98),
        coupler4: lerp(0.04, 0.50, centFrac), // grave très sombre à 0 -> grand clavier brillant à 500
        pan,
        revSend: 0.22,
        seed: 500 + globalIdx * 11,
      });

      if (isCentEnd) {
        const bellMidi = centuryBell[cent];
        const chord = cent === 4
          ? [50, 57, 62, 65, 69, 74, 77, 81, 86] // Grand arpège final D3 -> D6 à 500 !
          : [Math.max(38, bellMidi - 12), Math.max(38, bellMidi - 5), bellMidi];

        chord.forEach((cm, k) => {
          c.addAcousticHarpsichordNote({
            startSec: t + k * (cent === 4 ? 0.012 : 0.007),
            durSec: cent === 4 ? 0.40 : 0.24,
            midi: clamp(cm, 38, 86),
            velocity: 0.94 + cent * 0.03,
            coupler4: lerp(0.18, 0.48, centFrac),
            pan: lerp(-0.54, 0.54, chord.length > 1 ? k / (chord.length - 1) : 0.5),
            revSend: 0.26,
            seed: 590 + cent * 20 + k,
          });
        });

        c.addBronzeBell({
          startSec: t + 0.004,
          durSec: cent === 4 ? 0.72 : 0.38,
          midi: bellMidi,
          amp: 0.17 + cent * 0.032,
          pan: 0,
          revSend: 0.40,
          seed: 599 + cent,
        });
      }

      const step = lerp(0.046, 0.025, frac);
      if (globalIdx < 74) {
        t += step + (isCentEnd ? (cent === 3 ? 0.066 : 0.054) : 0);
      }
    }
  }

  c.addAcousticSacrificeClimax({ startSec: t + 0.130, tier: 4 });
  return c.renderStereo();
}

function concatWithGaps(tracks, gapSec = 0.95) {
  const gapFrames = Math.round(gapSec * SR);
  const total = tracks.reduce((acc, tr) => acc + tr.outL.length, 0) + gapFrames * (tracks.length - 1);
  const outL = new Float64Array(total);
  const outR = new Float64Array(total);
  let pos = 0;
  tracks.forEach((tr, idx) => {
    outL.set(tr.outL, pos);
    outR.set(tr.outR, pos);
    pos += tr.outL.length + (idx < tracks.length - 1 ? gapFrames : 0);
  });
  return { outL, outR };
}

function main() {
  const jobs = [
    { file: 'sacrifice_005_filles_grave_aigu.wav', label: '5 filles', build: build5Girls },
    { file: 'sacrifice_010_filles_grave_aigu.wav', label: '10 filles', build: build10Girls },
    { file: 'sacrifice_030_filles_grave_aigu.wav', label: '30 filles', build: build30Girls },
    { file: 'sacrifice_100_filles_grave_aigu.wav', label: '100 filles', build: build100Girls },
    { file: 'sacrifice_500_filles_grave_aigu.wav', label: '500 filles', build: build500Girls },
  ];

  const rendered = [];
  console.log('=== Generation V3 : Clavecin Baroque ACOUSTIQUE (GRAVE D2 -> AIGU D6) ===');
  for (const job of jobs) {
    const res = job.build();
    rendered.push(res);
    const outPath = path.join(OUT_DIR, job.file);
    const stats = writeStereoWav(outPath, res.outL, res.outR);
    console.log(
      `${job.label.padEnd(11)} -> ${job.file.padEnd(36)} | dur=${stats.durSec.toFixed(2)}s | peak=${stats.peakDb.toFixed(2)} dB | rms=${stats.rmsDb.toFixed(2)} dB`
    );
  }

  const all = concatWithGaps(rendered, 0.95);
  const allPath = path.join(OUT_DIR, 'sacrifice_ALL_grave_aigu_5_10_30_100_500.wav');
  const allStats = writeStereoWav(allPath, all.outL, all.outR);
  console.log(
    `Enchaine    -> sacrifice_ALL_grave_aigu_5_10_30_100_500.wav | dur=${allStats.durSec.toFixed(2)}s | peak=${allStats.peakDb.toFixed(2)} dB | rms=${allStats.rmsDb.toFixed(2)} dB`
  );
}

main();
