#!/usr/bin/env node
/**
 * Vampire Ascension — Prototypes audio : Cascade de sacrifice au Clavecin Baroque + Carillons Cristallins
 * Genere 5 fichiers WAV (+ 1 comparaison enchainee) pour 5, 10, 30, 100 et 500 filles sacrifiees :
 *   - Timbre signature : Clavecin Baroque 8' + 4' (identique a la bande-son du jeu) + eclats cristallins
 *   - Articulation nette : chaque fille / dizaine / centaine s'entend distinctement (jamais un son fondu unique)
 *   - Progression de hauteur, de vitesse (accelerando) et de richesse harmonique jusqu'au climax en Re mineur
 */

import fs from 'node:fs';
import path from 'node:path';

const SR = 44100;
const TWO_PI = Math.PI * 2;
const OUT_DIR = path.resolve('SoundtrackPrototypes/SacrificeAudioTests');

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
  // pan in [-1, 1] -> equal-power stereo
  const u = clamp((pan + 1) * 0.5, 0, 1);
  const angle = u * Math.PI * 0.5;
  return [Math.cos(angle), Math.sin(angle)];
}

class StereoCanvas {
  constructor(durationSec) {
    this.frames = Math.ceil(durationSec * SR);
    this.dryL = new Float64Array(this.frames);
    this.dryR = new Float64Array(this.frames);
    this.revL = new Float64Array(this.frames);
    this.revR = new Float64Array(this.frames);
  }

  addSample(idx, l, r, revSend = 0.16) {
    if (idx < 0 || idx >= this.frames) return;
    this.dryL[idx] += l;
    this.dryR[idx] += r;
    if (revSend > 0) {
      this.revL[idx] += l * revSend;
      this.revR[idx] += r * revSend;
    }
  }

  /**
   * Clavecin Baroque 8' + 4' inspire directement de RetroMusicSynth.Tracks.cs (RenderClavecinNote)
   * avec attaque de plume (quill) tres nette pour rendre chaque note parfaitement countable.
   */
  addClavecinPluck({
    startSec,
    durSec = 0.14,
    midi = 62,
    velocity = 0.85,
    coupler4 = 0.32,
    pan = 0.0,
    revSend = 0.15,
    seed = 1001,
  }) {
    const f0 = midiToFreq(midi);
    const startFrame = Math.round(startSec * SR);
    const holdFrames = Math.max(1, Math.round(durSec * SR));
    const releaseFrames = Math.round(0.068 * SR);
    const totalLen = holdFrames + releaseFrames;
    if (startFrame >= this.frames || startFrame + totalLen <= 0) return;

    const rng = mulberry32(seed);
    const [gL, gR] = panGains(pan);

    const partials = [];
    let normSum = 0;
    const f0Scale = Math.pow(440.0 / Math.max(110.0, f0), 0.35);

    // Choeur 8' principal (16 harmoniques pincees par plectre)
    for (let n = 1; n <= 16; n++) {
      const fn = n * f0 * Math.sqrt(1.0 + 0.00018 * n * n);
      if (fn >= SR * 0.42) break;
      const comb = Math.abs(Math.sin(Math.PI * n * 0.138));
      const amp = (0.38 + 0.62 * comb) / Math.pow(n, 0.82);
      const tau = (0.85 * f0Scale) / Math.pow(n, 0.78);
      const w = (TWO_PI * fn) / SR;
      const ph = rng() * 0.18;
      partials.push({
        s: Math.sin(ph),
        c: Math.cos(ph),
        sinW: Math.sin(w),
        cosW: Math.cos(w),
        amp,
        decay: Math.exp(-1.0 / (tau * SR)),
        env: 1.0,
      });
      normSum += amp;
    }

    // Choeur 4' (octave superieure brillante, se renforce sur les grandes meutes)
    if (coupler4 > 0.01) {
      const f4 = f0 * 2.0008;
      for (let n = 1; n <= 7; n++) {
        const fn = n * f4;
        if (fn >= SR * 0.42) break;
        const comb = Math.abs(Math.sin(Math.PI * n * 0.17));
        const amp = coupler4 * (0.42 + 0.58 * comb) / Math.pow(n, 0.88);
        const w = (TWO_PI * fn) / SR;
        const ph = rng() * 0.25 + 0.08;
        partials.push({
          s: Math.sin(ph),
          c: Math.cos(ph),
          sinW: Math.sin(w),
          cosW: Math.cos(w),
          amp,
          decay: Math.exp(-1.0 / ((0.46 / Math.pow(n, 0.86)) * SR)),
          env: 1.0,
        });
        normSum += amp;
      }
    }

    const gain = (0.42 * (0.62 + 0.38 * velocity)) / Math.max(1.0, normSum * 0.36);
    const quillFrames = Math.round(0.0052 * SR);
    const jackFrames = Math.round(0.0038 * SR);
    const attackFrames = Math.max(1, Math.round(0.0014 * SR));
    const relDecay = Math.exp(-1.0 / (0.018 * SR));
    const hpCoeff = Math.exp((-TWO_PI * 195.0) / SR);

    let qBp1 = 0;
    let qBp2 = 0;
    let hpPrevX = 0;
    let hpPrevY = 0;
    let lpStore = 0;
    let releaseEnv = 1.0;

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0) continue;
      if (idx >= this.frames) break;

      let sample = 0;
      for (let k = 0; k < partials.length; k++) {
        const p = partials[k];
        sample += p.s * p.amp * p.env;
        const ns = p.s * p.cosW + p.c * p.sinW;
        const nc = p.c * p.cosW - p.s * p.sinW;
        p.s = ns;
        p.c = nc;
        p.env *= p.decay;
      }

      // Claquement net du plectre / plume de clavecin (rend chaque note comptable!)
      if (i < quillFrames) {
        const u = i / quillFrames;
        qBp1 += 0.44 * ((rng() * 2.0 - 1.0) - qBp1);
        qBp2 += 0.14 * (qBp1 - qBp2);
        sample += (qBp1 - qBp2) * 0.96 * Math.sin(Math.PI * u) * Math.exp(-u * 2.8);
      }

      let env = i < attackFrames ? i / attackFrames : 1.0;
      if (i >= holdFrames) {
        releaseEnv *= relDecay;
        env *= releaseEnv;
        const ji = i - holdFrames;
        if (ji < jackFrames) {
          sample += (rng() * 2.0 - 1.0) * Math.sin((Math.PI * ji) / jackFrames) * 0.024;
        }
        if (releaseEnv < 1e-5 && ji >= jackFrames) break;
      }

      const raw = sample * gain * env;
      const hp = hpCoeff * (hpPrevY + raw - hpPrevX);
      hpPrevX = raw;
      hpPrevY = hp;
      lpStore += 0.70 * (hp - lpStore);

      this.addSample(idx, lpStore * gL, lpStore * gR, revSend);
    }
  }

  /**
   * Eclat de cloche/celesta cristalline (souligne les jalons 10, 20, 30, 50, 100, 500)
   */
  addCrystalBell({
    startSec,
    durSec = 0.28,
    midi = 74,
    amp = 0.24,
    pan = 0.0,
    revSend = 0.28,
    withPop = true,
    seed = 3001,
  }) {
    const f0 = midiToFreq(midi);
    const startFrame = Math.round(startSec * SR);
    const totalLen = Math.max(32, Math.round(durSec * SR));
    if (startFrame >= this.frames) return;

    const [gL, gR] = panGains(pan);
    const rng = mulberry32(seed);
    let p1 = 0;
    let p2 = 0;
    let pMod = 0;
    let popPhase = 0;
    let bpState = 0;

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0 || idx >= this.frames) continue;
      const t = i / SR;
      const env = (t < 0.002 ? t / 0.002 : 1.0) * Math.pow(Math.max(0, 1.0 - t / durSec), 2.3);
      const modEnv = Math.exp(-t * 16.0);

      p1 += (TWO_PI * f0) / SR;
      p2 += (TWO_PI * f0 * 1.003) / SR;
      pMod += (TWO_PI * f0 * 2.0) / SR;

      const fm = Math.sin(p1 + Math.sin(pMod) * 1.15 * modEnv);
      const subWarm = Math.sin(p1 * 0.5) * 0.18;
      const shimmer = Math.sin(p2 * 2.0) * (f0 * 2.0 < SR * 0.24 ? 0.14 : 0.0) * Math.exp(-t * 12.0);

      let pop = 0;
      if (withPop && t < 0.020) {
        const pt = t / 0.020;
        const pf = lerp(f0 * 0.78, f0 * 1.85, Math.pow(pt, 0.55));
        popPhase += (TWO_PI * pf) / SR;
        pop = Math.sin(popPhase) * Math.sin(Math.PI * pt) * 0.26;
      }

      let spark = 0;
      if (t < 0.025) {
        bpState += 0.35 * ((rng() * 2 - 1) - bpState);
        spark = bpState * Math.exp(-t * 110) * 0.09;
      }

      const out = ((fm * 0.68 + subWarm + shimmer) * env + pop + spark) * amp;
      this.addSample(idx, out * gL, out * gR, revSend);
    }
  }

  /**
   * Climax final du sacrifice (reproduit le boom gothique en Re mineur du jeu :
   * sub-basse viscero-rituelle + cloche cathedrale + orgue Re mineur + morsure)
   */
  addSacrificeBoom({ startSec, tier = 0 }) {
    // tier: 0 = standard (5), 1 = grand10 (10), 2 = cataclysm30 (30), 3 = hundred (100), 4 = apotheosis (500)
    const dur = tier >= 4 ? 1.45 : (tier >= 3 ? 1.28 : (tier >= 2 ? 1.15 : (tier === 1 ? 0.78 : 0.62)));
    const startFrame = Math.round(startSec * SR);
    const totalLen = Math.round(dur * SR);
    const rng = mulberry32(8800 + tier * 97);

    let subPhase = 0;
    let abyssPhase = 0;
    let biteLp = 0;
    let biteHp = 0;
    let prevNoise = 0;

    const organFreqs = tier >= 2
      ? [73.42, 146.83, 220.0, 293.66, 349.23, 587.33] // D2 D3 A3 D4 F4 D5
      : [146.83, 220.0, 349.23, 587.33];               // D3 A3 F4 D5
    const organPhA = organFreqs.map(() => 0);
    const organPhB = organFreqs.map(() => 0);
    let organLp = 0;

    // Cloche cathedrale grave (D3 = 146.83 Hz, + A2 pour 30+)
    const bellRatios = [0.5, 1.0, 1.189, 1.498, 2.0, 2.756];
    const bellAmps = [0.38, 0.62, 0.42, 0.28, 0.34, 0.16];
    const bellDecays = [1.4, 1.9, 2.4, 2.9, 3.5, 4.8];

    const subAmp = lerp(0.50, 0.72, tier / 4);
    const organAmp = lerp(0.28, 0.48, tier / 4);
    const bellAmp = lerp(0.24, 0.42, tier / 4);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0 || idx >= this.frames) continue;
      const t = i / SR;
      const p = i / totalLen;

      // Sub-basse plongeante (135 Hz -> 34 Hz)
      const floorHz = tier >= 2 ? 32.0 : 38.0;
      const subF = floorHz + (102.0) * Math.exp(-t * (tier >= 2 ? 8.0 : 13.0));
      subPhase += (TWO_PI * subF) / SR;
      abyssPhase += (TWO_PI * floorHz) / SR;
      const subEnv = (t < 0.0025 ? t / 0.0025 : 1.0) * Math.pow(Math.max(0, 1.0 - t / (dur * 0.92)), 1.55);
      const sub = (Math.sin(subPhase) * 0.84 + (tier >= 2 ? Math.sin(abyssPhase) * 0.28 : 0)) * subEnv * subAmp;

      // Morsure / claquement rituel initial
      const noise = rng() * 2 - 1;
      biteHp = 0.85 * (biteHp + noise - prevNoise);
      prevNoise = noise;
      biteLp += 0.22 * (biteHp - biteLp);
      const biteEnv = (t < 0.0015 ? t / 0.0015 : 1.0) * Math.pow(Math.max(0, 1.0 - t / 0.14), 2.5);
      const bite = biteLp * biteEnv * (tier >= 2 ? 0.46 : 0.36);

      // Accord d'orgue gothique en Re mineur
      let orgSum = 0;
      for (let k = 0; k < organFreqs.length; k++) {
        organPhA[k] += (TWO_PI * organFreqs[k] * 0.997) / SR;
        organPhB[k] += (TWO_PI * organFreqs[k] * 1.003) / SR;
        const sawA = Math.sin(organPhA[k]) + 0.5 * Math.sin(2 * organPhA[k]) + 0.33 * Math.sin(3 * organPhA[k]);
        const sawB = Math.sin(organPhB[k]) + 0.5 * Math.sin(2 * organPhB[k]) + 0.25 * Math.sin(4 * organPhB[k]);
        orgSum += (sawA + sawB) * 0.25;
      }
      orgSum /= organFreqs.length;
      const orgAlpha = lerp(0.32, 0.08, p);
      organLp += orgAlpha * (orgSum - organLp);
      const orgEnv = (t < 0.014 ? t / 0.014 : 1.0) * Math.pow(Math.max(0, 1.0 - p), 1.45);
      const organ = organLp * orgEnv * organAmp;

      // Cloche cathedrale grave (D3)
      let bellSum = 0;
      for (let k = 0; k < bellRatios.length; k++) {
        const dec = Math.exp((-t * bellDecays[k]) / Math.max(0.35, dur));
        bellSum += Math.sin(TWO_PI * 146.83 * bellRatios[k] * t) * bellAmps[k] * dec;
      }
      const bellEnv = (t < 0.004 ? t / 0.004 : 1.0) * (1.0 - Math.pow(p, 4.0));
      const bell = bellSum * 0.32 * bellEnv * bellAmp;

      const mono = sub + bite + organ + bell;
      const spread = (organ + bell) * 0.14 * Math.sin(t * 7.0);
      this.addSample(idx, mono + spread, mono - spread, 0.34);
    }

    // Accord final brillant de clavecin + cloche d'argent au sommet pour 100 / 500
    if (tier >= 3) {
      const chordMidi = tier >= 4 ? [62, 69, 74, 77, 81, 86, 93] : [62, 69, 74, 77, 81, 86];
      chordMidi.forEach((m, k) => {
        this.addClavecinPluck({
          startSec: startSec + k * 0.012,
          durSec: 0.42,
          midi: m,
          velocity: 0.95,
          coupler4: 0.48,
          pan: lerp(-0.55, 0.55, k / (chordMidi.length - 1)),
          revSend: 0.28,
          seed: 9500 + tier * 100 + k,
        });
      });
      this.addCrystalBell({
        startSec: startSec + 0.025,
        durSec: 0.72,
        midi: tier >= 4 ? 98 : 86, // D7 / D6
        amp: 0.26,
        pan: 0,
        revSend: 0.40,
        withPop: false,
        seed: 9900 + tier,
      });
    }
  }

  /**
   * Reverb cathedrale stereo legere (Schroeder 4 combs + 2 allpasses) + limiteur doux
   */
  renderStereo() {
    const outL = new Float64Array(this.frames);
    const outR = new Float64Array(this.frames);

    const combLensL = [1557, 1617, 1491, 1422];
    const combLensR = [1580, 1640, 1514, 1445];
    const apLensL = [225, 556];
    const apLensR = [248, 579];

    const processRev = (input, combLens, apLens) => {
      const combs = combLens.map((len) => ({ buf: new Float64Array(len), idx: 0, filt: 0 }));
      const aps = apLens.map((len) => ({ buf: new Float64Array(len), idx: 0 }));
      const wet = new Float64Array(this.frames);
      const fb = 0.72;
      const damp = 0.36;

      for (let i = 0; i < this.frames; i++) {
        const x = input[i];
        let sum = 0;
        for (let c = 0; c < combs.length; c++) {
          const cb = combs[c];
          const y = cb.buf[cb.idx];
          cb.filt = y * (1 - damp) + cb.filt * damp;
          cb.buf[cb.idx] = x + cb.filt * fb;
          cb.idx = (cb.idx + 1) % cb.buf.length;
          sum += y;
        }
        let s = sum * 0.25;
        for (let a = 0; a < aps.length; a++) {
          const ap = aps[a];
          const bufOut = ap.buf[ap.idx];
          const v = s + bufOut * 0.5;
          ap.buf[ap.idx] = v;
          s = bufOut - v * 0.5;
          ap.idx = (ap.idx + 1) % ap.buf.length;
        }
        wet[i] = s;
      }
      return wet;
    };

    const wetL = processRev(this.revL, combLensL, apLensL);
    const wetR = processRev(this.revR, combLensR, apLensR);

    let peak = 0;
    for (let i = 0; i < this.frames; i++) {
      // Soft saturator transparent (garde la dynamique des transitoires)
      const l = Math.tanh((this.dryL[i] + wetL[i] * 0.65) * 1.08);
      const r = Math.tanh((this.dryR[i] + wetR[i] * 0.65) * 1.08);
      outL[i] = l;
      outR[i] = r;
      const a = Math.max(Math.abs(l), Math.abs(r));
      if (a > peak) peak = a;
    }

    const norm = peak > 0.001 ? 0.90 / peak : 1.0;
    const fadeIn = Math.round(0.003 * SR);
    const fadeOut = Math.round(0.06 * SR);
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
  const numChannels = 2;
  const bytesPerSample = 2;
  const blockAlign = numChannels * bytesPerSample;
  const byteRate = SR * blockAlign;
  const dataSize = numFrames * blockAlign;
  const buf = Buffer.alloc(44 + dataSize);

  buf.write('RIFF', 0);
  buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVE', 8);
  buf.write('fmt ', 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(numChannels, 22);
  buf.writeUInt32LE(SR, 24);
  buf.writeUInt32LE(byteRate, 28);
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

// Gamme Re mineur Baroque (D, E, F, G, A, Bb, C, D) sur 3.5 octaves (D4=62 .. A7=105)
const D_MINOR_SCALE = [
  62, 64, 65, 67, 69, 70, 72,
  74, 76, 77, 79, 81, 82, 84,
  86, 88, 89, 91, 93, 94, 96,
  98, 100, 101,
];

// =========================================================================
// 1. 5 FILLES : 5 notes de clavecin parfaitement comptables (1-2-3-4-5 !)
// =========================================================================
function build5Girls() {
  const c = new StereoCanvas(1.45);
  const notes = [62, 65, 67, 69, 74]; // D4 -> F4 -> G4 -> A4 -> D5
  const spacings = [0.115, 0.108, 0.100, 0.092];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const isLast = idx === notes.length - 1;
    const pan = lerp(-0.32, 0.32, idx / (notes.length - 1));
    c.addClavecinPluck({
      startSec: t,
      durSec: isLast ? 0.18 : 0.11,
      midi,
      velocity: lerp(0.76, 1.0, idx / 4),
      coupler4: isLast ? 0.34 : 0.20,
      pan,
      revSend: 0.14,
      seed: 100 + idx * 19,
    });
    if (isLast) {
      c.addCrystalBell({
        startSec: t,
        durSec: 0.24,
        midi: midi + 12,
        amp: 0.16,
        pan,
        revSend: 0.22,
        seed: 190,
      });
    }
    if (idx < spacings.length) t += spacings[idx];
  });

  // Petite respiration nette (105 ms) puis climax standard
  c.addSacrificeBoom({ startSec: t + 0.105, tier: 0 });
  return c.renderStereo();
}

// =========================================================================
// 2. 10 FILLES : 10 notes comptables en phrasé baroque 5 + 5 -> DING #10 !
// =========================================================================
function build10Girls() {
  const c = new StereoCanvas(1.90);
  // 10 notes ascendantes Re mineur : D4 -> A5 (octave + quinte au-dessus de 5 filles!)
  const notes = [62, 64, 65, 67, 69, 72, 74, 76, 77, 81];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const frac = idx / (notes.length - 1);
    const isHalf = idx === 4;
    const isLast = idx === 9;
    const pan = Math.sin(idx * 1.15) * 0.36;

    c.addClavecinPluck({
      startSec: t,
      durSec: isLast ? 0.22 : (isHalf ? 0.12 : 0.088),
      midi,
      velocity: lerp(0.76, 1.02, frac),
      coupler4: lerp(0.22, 0.42, frac),
      pan,
      revSend: 0.15,
      seed: 200 + idx * 23,
    });

    if (isHalf) {
      c.addCrystalBell({
        startSec: t,
        durSec: 0.20,
        midi: midi + 12,
        amp: 0.13,
        pan,
        revSend: 0.20,
        seed: 255,
      });
    }
    if (isLast) {
      // Double-octave clavecin + cloche d'argent sur la 10e !
      c.addClavecinPluck({
        startSec: t + 0.004,
        durSec: 0.24,
        midi: midi - 12,
        velocity: 0.90,
        coupler4: 0.40,
        pan: -pan * 0.6,
        revSend: 0.18,
        seed: 291,
      });
      c.addCrystalBell({
        startSec: t,
        durSec: 0.30,
        midi: midi + 12,
        amp: 0.22,
        pan: 0,
        revSend: 0.26,
        seed: 295,
      });
    }

    // Accelerando doux + micro-respiration apres la 5e (pour "sentir" 5 + 5 = 10!)
    const step = lerp(0.086, 0.060, frac) + (isHalf ? 0.028 : 0);
    if (!isLast) t += step;
  });

  c.addSacrificeBoom({ startSec: t + 0.095, tier: 1 });
  return c.renderStereo();
}

// =========================================================================
// 3. 30 FILLES : 30 vrais plucks de clavecin en 3 vagues de 10 (10 -> 20 -> 30 !)
// =========================================================================
function build30Girls() {
  const c = new StereoCanvas(2.75);
  let t = 0.03;

  // 3 vagues de 10 notes virtuoses qui montent chacune d'un cran
  const waveBaseIdx = [0, 4, 8]; // Vague 1: D4..F5 | Vague 2: A4..C6 | Vague 3: E5..G6
  const milestoneMidi = [77, 84, 86]; // F5 (#10), C6 (#20), D6 (#30)

  for (let wave = 0; wave < 3; wave++) {
    for (let i = 0; i < 10; i++) {
      const globalIdx = wave * 10 + i;
      const globalFrac = globalIdx / 29;
      const isWaveEnd = i === 9;
      const scaleIdx = clamp(waveBaseIdx[wave] + i, 0, D_MINOR_SCALE.length - 1);
      const midi = isWaveEnd ? milestoneMidi[wave] : D_MINOR_SCALE[scaleIdx];
      const pan = Math.sin(globalIdx * 0.95) * lerp(0.30, 0.50, globalFrac);

      c.addClavecinPluck({
        startSec: t,
        durSec: isWaveEnd ? 0.16 : lerp(0.068, 0.048, globalFrac),
        midi,
        velocity: lerp(0.74, 1.05, globalFrac) * (isWaveEnd ? 1.12 : 1.0),
        coupler4: lerp(0.24, 0.50, globalFrac),
        pan,
        revSend: 0.15,
        seed: 300 + globalIdx * 17,
      });

      if (isWaveEnd) {
        // Jalon audible toutes les 10 filles : accord de clavecin + cloche cristalline
        c.addClavecinPluck({
          startSec: t + 0.003,
          durSec: 0.18,
          midi: midi - 12,
          velocity: 0.88,
          coupler4: 0.42,
          pan: -pan,
          revSend: 0.18,
          seed: 390 + wave,
        });
        c.addCrystalBell({
          startSec: t,
          durSec: wave === 2 ? 0.36 : 0.24,
          midi: midi + (wave === 2 ? 12 : 0),
          amp: 0.18 + wave * 0.045,
          pan: 0,
          revSend: 0.26,
          seed: 395 + wave,
        });
      } else if (wave === 2 && i % 2 === 1) {
        // Legere etincelle cristalline sur la 3e vague
        c.addCrystalBell({
          startSec: t,
          durSec: 0.14,
          midi,
          amp: 0.08,
          pan,
          revSend: 0.18,
          withPop: false,
          seed: 380 + i,
        });
      }

      const step = lerp(0.046, 0.028, globalFrac);
      if (globalIdx < 29) {
        t += step + (isWaveEnd ? 0.040 : 0);
      }
    }
  }

  // Courte pause dramatique (85 ms) puis Cataclysme 30 !
  c.addSacrificeBoom({ startSec: t + 0.085, tier: 2 });
  return c.renderStereo();
}

// =========================================================================
// 4. 100 FILLES : 50 plucks rapides regroupes en 10 dizaines ascendantes
//    (10, 20, 30, 40, 50 [BOOM MILIEU], 60, 70, 80, 90, 100 [APOGEE]!)
// =========================================================================
function build100Girls() {
  const c = new StereoCanvas(3.55);
  let t = 0.03;

  // 10 dizaines x 5 plucks ultra-nets (= 50 plucks articulés, 2 filles par pluck)
  for (let ten = 0; ten < 10; ten++) {
    const tenFrac = ten / 9;
    const baseIdx = Math.round(lerp(0, 13, tenFrac)); // monte de D4 jusqu'a A6 !

    for (let j = 0; j < 5; j++) {
      const globalIdx = ten * 5 + j;
      const frac = globalIdx / 49;
      const isTenMark = j === 4;
      const isFifty = ten === 4 && isTenMark;
      const isHundred = ten === 9 && isTenMark;

      const scaleIdx = clamp(baseIdx + j + (isTenMark ? 1 : 0), 0, D_MINOR_SCALE.length - 1);
      const midi = D_MINOR_SCALE[scaleIdx];
      const pan = Math.sin(globalIdx * 1.05) * lerp(0.32, 0.60, frac);

      c.addClavecinPluck({
        startSec: t,
        durSec: isHundred ? 0.24 : (isTenMark ? 0.11 : lerp(0.056, 0.038, frac)),
        midi,
        velocity: lerp(0.72, 1.08, frac) * (isTenMark ? 1.12 : 0.96),
        coupler4: lerp(0.26, 0.58, frac),
        pan,
        revSend: 0.15,
        seed: 400 + globalIdx * 13,
      });

      // Chaque dizaine (10, 20, ..., 100) a son carillon ascendant distinct !
      if (isTenMark) {
        c.addCrystalBell({
          startSec: t,
          durSec: isHundred ? 0.42 : (isFifty ? 0.30 : 0.20),
          midi: clamp(midi + (ten >= 5 ? 0 : 12), 74, 98),
          amp: lerp(0.14, 0.26, tenFrac) * (isFifty || isHundred ? 1.25 : 1.0),
          pan: isFifty || isHundred ? 0 : pan * 0.5,
          revSend: 0.26,
          seed: 480 + ten,
        });
      }

      // A 50 filles : accord de clavecin en quinte/octave qui relance l'elan !
      if (isFifty) {
        [midi - 12, midi - 5].forEach((m, k) => {
          c.addClavecinPluck({
            startSec: t + 0.004 * (k + 1),
            durSec: 0.18,
            midi: m,
            velocity: 0.95,
            coupler4: 0.45,
            pan: k === 0 ? -0.45 : 0.45,
            revSend: 0.20,
            seed: 495 + k,
          });
        });
      }

      // A 100 filles : accord baroque royal eclatant !
      if (isHundred) {
        [midi - 12, midi - 5, clamp(midi + 5, 62, 101)].forEach((m, k) => {
          c.addClavecinPluck({
            startSec: t + 0.006 * (k + 1),
            durSec: 0.26,
            midi: m,
            velocity: 1.02,
            coupler4: 0.56,
            pan: lerp(-0.55, 0.55, k / 2),
            revSend: 0.24,
            seed: 498 + k,
          });
        });
      }

      const step = lerp(0.042, 0.023, frac);
      if (globalIdx < 49) {
        t += step + (isFifty ? 0.046 : (isTenMark ? 0.024 : 0));
      }
    }
  }

  c.addSacrificeBoom({ startSec: t + 0.095, tier: 3 });
  return c.renderStereo();
}

// =========================================================================
// 5. 500 FILLES : 5 vagues centenaires epiques (100 -> 200 -> 300 -> 400 -> 500 !)
//    ~75 plucks virtuoses au clavecin double-clavier + carillons celestes -> APOTHEOSE !
// =========================================================================
function build500Girls() {
  const c = new StereoCanvas(4.45);
  let t = 0.03;

  // 5 vagues centenaires de 15 plucks chacune (= 75 plucks ultra-articules)
  const centuryStarts = [0, 3, 6, 9, 12]; // Chaque centaine demarre et culmine plus haut !
  const centuryPeakBell = [74, 79, 86, 93, 98]; // D5 (100) -> G5 (200) -> D6 (300) -> A6 (400) -> D7 (500) !

  for (let cent = 0; cent < 5; cent++) {
    const centFrac = cent / 4;

    for (let i = 0; i < 15; i++) {
      const globalIdx = cent * 15 + i;
      const frac = globalIdx / 74;
      const isCentEnd = i === 14;
      const isMidPulse = i === 4 || i === 9; // micro-pulsation baroque interne (3x5)

      // Motif baroque ascendant qui bondit puis redescend d'un degre pour recreer de l'elan
      const patternOffset = i < 5 ? i : (i < 10 ? i - 1 : i - 2);
      const scaleIdx = clamp(centuryStarts[cent] + patternOffset, 0, D_MINOR_SCALE.length - 1);
      const midi = D_MINOR_SCALE[scaleIdx];
      const pan = Math.sin(globalIdx * 0.88) * lerp(0.36, 0.68, frac);

      c.addClavecinPluck({
        startSec: t,
        durSec: isCentEnd ? 0.22 : lerp(0.050, 0.034, frac),
        midi,
        velocity: lerp(0.76, 1.12, frac) * (isCentEnd ? 1.16 : 1.0),
        coupler4: lerp(0.28, 0.66, centFrac),
        pan,
        revSend: 0.16,
        seed: 500 + globalIdx * 11,
      });

      // A partir de la vague 3 (200->300+), doublure cristalline subtile sur les temps forts
      if (cent >= 2 && (isMidPulse || (cent >= 3 && i % 2 === 0))) {
        c.addCrystalBell({
          startSec: t,
          durSec: 0.15,
          midi: clamp(midi + (cent >= 4 ? 0 : 12), 74, 98),
          amp: 0.075 + cent * 0.018,
          pan: -pan * 0.7,
          revSend: 0.22,
          withPop: false,
          seed: 560 + globalIdx,
        });
      }

      // FANFARE DE CENTAINE : 100 ! 200 ! 300 ! 400 ! 500 !
      if (isCentEnd) {
        const bellMidi = centuryPeakBell[cent];
        const chordNotes = cent === 4
          ? [74, 77, 81, 86, 89, 93, 98] // Grand accord final D5..D7 pour 500 !
          : [bellMidi - 12, bellMidi - 5, bellMidi];

        chordNotes.forEach((cm, k) => {
          c.addClavecinPluck({
            startSec: t + k * (cent === 4 ? 0.011 : 0.005),
            durSec: cent === 4 ? 0.34 : 0.18,
            midi: clamp(cm, 50, 101),
            velocity: 0.96 + cent * 0.03,
            coupler4: 0.54,
            pan: lerp(-0.60, 0.60, chordNotes.length > 1 ? k / (chordNotes.length - 1) : 0.5),
            revSend: 0.24,
            seed: 590 + cent * 20 + k,
          });
        });

        c.addCrystalBell({
          startSec: t,
          durSec: cent === 4 ? 0.52 : 0.28,
          midi: bellMidi,
          amp: 0.19 + cent * 0.032,
          pan: 0,
          revSend: 0.34,
          seed: 599 + cent,
        });
      }

      // Accelerando continu a travers les 5 centaines + respiration dramatique entre chaque centaine
      const step = lerp(0.038, 0.0195, frac);
      if (globalIdx < 74) {
        t += step + (isCentEnd ? (cent === 3 ? 0.052 : 0.044) : 0);
      }
    }
  }

  // Respiration d'apotheose (115 ms) puis CATACLYSME ABYSSAL 500 !
  c.addSacrificeBoom({ startSec: t + 0.115, tier: 4 });
  return c.renderStereo();
}

// Assemble une piste de comparaison enchainee (5 -> 10 -> 30 -> 100 -> 500) avec pauses de 0.9s
function concatWithGaps(tracks, gapSec = 0.90) {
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
    { file: 'sacrifice_005_filles.wav', label: '5 filles', build: build5Girls },
    { file: 'sacrifice_010_filles.wav', label: '10 filles', build: build10Girls },
    { file: 'sacrifice_030_filles.wav', label: '30 filles', build: build30Girls },
    { file: 'sacrifice_100_filles.wav', label: '100 filles', build: build100Girls },
    { file: 'sacrifice_500_filles.wav', label: '500 filles', build: build500Girls },
  ];

  const rendered = [];
  console.log('=== Generation des prototypes audio Sacrifice au Clavecin ===');
  for (const job of jobs) {
    const res = job.build();
    rendered.push(res);
    const outPath = path.join(OUT_DIR, job.file);
    const stats = writeStereoWav(outPath, res.outL, res.outR);
    console.log(
      `${job.label.padEnd(11)} -> ${job.file.padEnd(26)} | dur=${stats.durSec.toFixed(2)}s | peak=${stats.peakDb.toFixed(2)} dB | rms=${stats.rmsDb.toFixed(2)} dB`
    );
  }

  const all = concatWithGaps(rendered, 0.90);
  const allPath = path.join(OUT_DIR, 'sacrifice_ALL_5_10_30_100_500.wav');
  const allStats = writeStereoWav(allPath, all.outL, all.outR);
  console.log(
    `Enchaine    -> sacrifice_ALL_5_10_30_100_500.wav | dur=${allStats.durSec.toFixed(2)}s | peak=${allStats.peakDb.toFixed(2)} dB | rms=${allStats.rmsDb.toFixed(2)} dB`
  );
}

main();
