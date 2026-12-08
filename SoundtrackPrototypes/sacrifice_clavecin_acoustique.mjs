#!/usr/bin/env node
/**
 * Vampire Ascension — Prototypes audio V2 : Clavecin Baroque ACOUSTIQUE (Modélisation Physique)
 * Zéro FM / zéro bip digital :
 *   - Cordes en laiton modélisées par guide d'onde Karplus-Strong avec délai fractionnaire Thiran
 *   - Double jeu 8' légèrement désaccordé (+1 cent) + jeu 4' octave + point de pincement réaliste (1/7 de corde)
 *   - Table d'harmonie en épicéa (banc de résonateurs bois 175/295/560/1120/2450 Hz) + léger bruit de touche en bois
 *   - Micro-variations humaines (temps & vélocité) pour éviter tout effet robotique/MIDI
 *   - Cloches de bronze modales + timbales acoustiques + orgue à tuyaux doux dans une salle de pierre chaleureuse
 */

import fs from 'node:fs';
import path from 'node:path';

const SR = 44100;
const TWO_PI = Math.PI * 2;
const OUT_DIR = path.resolve('SoundtrackPrototypes/SacrificeAudioTests/v2_acoustique');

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

// Filtre Biquad (bandpass / peaking / lowpass / highpass) pour modéliser la caisse en bois d'épicéa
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
 * Simule une seule corde de clavecin en laiton par guide d'onde Karplus-Strong
 * avec délai fractionnaire passe-tout Thiran (justesse parfaite même dans l'extrême aigu)
 * et étouffoir en feutre réaliste au relâchement.
 */
function synthesizePluckedString({
  freq,
  holdFrames,
  releaseFrames,
  velocity,
  pluckPos = 0.14,
  brightness = 0.28,
  decayRate = 0.9978,
  seed = 1,
}) {
  const totalLen = holdFrames + releaseFrames;
  const out = new Float64Array(totalLen);
  const rng = mulberry32(seed);

  // Délai de phase du filtre d'amortissement 2 points : g = brightness
  const g = clamp(brightness, 0.08, 0.46);
  const exactDelay = SR / Math.max(55, freq) - g;
  if (exactDelay < 2.2) return out;

  // Allpass Thiran d'ordre 1 : frac dans [0.5, 1.5) -> stabilité inconditionnelle
  const M = Math.max(2, Math.floor(exactDelay - 0.5));
  const frac = exactDelay - M;
  const apCoeff = (1.0 - frac) / (1.0 + frac);

  const ring = new Float64Array(M);

  // Excitation organique : bruit filtré doux + peigne de position de pincement (plectre en plume)
  const pluckOffset = Math.max(1, Math.min(M - 1, Math.round(M * pluckPos)));
  const pad = pluckOffset + 32;
  const rawNoise = new Float64Array(M + pad);
  const lpInit = new Biquad().setLowPass(lerp(2400, 6200, clamp(velocity, 0, 1)), 0.8);
  for (let i = 0; i < rawNoise.length; i++) {
    // Bruit légèrement rose (moyenne de 2 tirages) -> doux et boisé, jamais métallique/numérique
    const n = (rng() + rng() - 1.0);
    rawNoise[i] = lpInit.process(n);
  }

  let mean = 0;
  for (let i = 0; i < M; i++) {
    const a = rawNoise[i + pad];
    const b = rawNoise[i + pad - pluckOffset];
    // Comb filter simulant le pincement physique de la corde à 1/7 du chevalet
    ring[i] = a - 0.86 * b;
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

  // Boucle physique de la corde
  let rIdx = 0;
  let prevSample = 0;
  let apPrevX = 0;
  let apPrevY = 0;

  // Légère dispersion de corde métallique (1 passe-tout fixe doux)
  const dispA = -0.14;
  let dispPrevX = 0;
  let dispPrevY = 0;

  // Attaque mécanique douce de la plume sur la corde (~1.8 ms)
  const attackFrames = Math.max(1, Math.round(0.0018 * SR));
  const releaseDamp = Math.pow(0.003, 1.0 / Math.max(32, releaseFrames));
  let dampMult = 1.0;

  for (let i = 0; i < totalLen; i++) {
    const s = ring[rIdx];

    // Filtre d'amortissement de corde (les hautes fréquences s'éteignent naturellement plus vite)
    const lp = (1.0 - g) * s + g * prevSample;
    prevSample = s;

    // Dispersion d'inharmonicité subtile du fil de laiton
    const disp = dispA * lp + dispPrevX - dispA * dispPrevY;
    dispPrevX = lp;
    dispPrevY = disp;

    // Délai fractionnaire exact (Thiran allpass)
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
    // Bus dédié au clavecin (passe dans la caisse de résonance en épicéa)
    this.harpL = new Float64Array(this.frames);
    this.harpR = new Float64Array(this.frames);
    // Bus orchestral (cloches de bronze, timbales, orgue à tuyaux)
    this.orchL = new Float64Array(this.frames);
    this.orchR = new Float64Array(this.frames);
    // Envoi réverbération de salle en pierre & bois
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
   * Note de clavecin acoustique (2 cordes 8' légèrement désaccordées + 1 corde 4' optionnelle
   * + léger choc de touche/sautereau en bois)
   */
  addAcousticHarpsichordNote({
    startSec,
    durSec = 0.16,
    midi = 62,
    velocity = 0.85,
    coupler4 = 0.25,
    pan = 0.0,
    revSend = 0.20,
    seed = 100,
  }) {
    const f0 = midiToFreq(midi);
    const startFrame = Math.round(startSec * SR);
    const holdFrames = Math.max(16, Math.round(durSec * SR));
    const releaseFrames = Math.round(0.085 * SR);
    const totalLen = holdFrames + releaseFrames;
    if (startFrame >= this.frames) return;

    const [gL, gR] = panGains(pan);
    const rng = mulberry32(seed);

    // Ajustement acoustique naturel de l'amortissement selon la tessiture
    const highness = clamp((midi - 60) / 36, 0, 1);
    const bright8 = lerp(0.20, 0.34, highness); // plus doux dans l'extrême aigu -> jamais strident !
    const decay8 = lerp(0.9984, 0.9962, highness);

    // Jeu 8' principal
    const s8a = synthesizePluckedString({
      freq: f0,
      holdFrames,
      releaseFrames,
      velocity,
      pluckPos: 0.138,
      brightness: bright8,
      decayRate: decay8,
      seed: seed * 3 + 1,
    });

    // Second jeu 8' à l'unisson (+1.1 cent de désaccord naturel -> chaleur vivante!)
    const s8b = synthesizePluckedString({
      freq: f0 * 1.00065,
      holdFrames,
      releaseFrames,
      velocity: velocity * 0.92,
      pluckPos: 0.168,
      brightness: bright8 + 0.04,
      decayRate: decay8 - 0.0003,
      seed: seed * 3 + 2,
    });

    // Jeu 4' (octave supérieure en laiton fin, si f0*2 reste dans la plage musicale du clavecin)
    let s4 = null;
    if (coupler4 > 0.02 && f0 * 2.0 < 3600) {
      s4 = synthesizePluckedString({
        freq: f0 * 2.0011,
        holdFrames: Math.round(holdFrames * 0.85),
        releaseFrames,
        velocity: velocity * 0.88,
        pluckPos: 0.155,
        brightness: clamp(bright8 + 0.08, 0.18, 0.44),
        decayRate: 0.9956,
        seed: seed * 3 + 3,
      });
    }

    // Petit bruit mécanique naturel : touche en bois (thock grave) + plume douce (~5ms)
    const woodFrames = Math.round(0.016 * SR);
    const woodBp = new Biquad().setBandPass(lerp(175, 290, rng()), 2.4);
    const quillBp = new Biquad().setBandPass(lerp(2400, 3400, highness), 1.8);

    const amp = 0.86 * (0.62 + 0.38 * velocity);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0) continue;
      if (idx >= this.frames) break;

      let v = s8a[i] * 0.62 + s8b[i] * 0.44;
      if (s4 && i < s4.length) v += s4[i] * coupler4 * 0.42;

      if (i < woodFrames) {
        const u = i / woodFrames;
        const n = rng() * 2 - 1;
        // Choc boisé chaud du mécanisme + frôlement doux du plectre
        const woodThock = woodBp.process(n) * Math.exp(-u * 6.5) * 0.24;
        const quillSnap = i < woodFrames * 0.38 ? quillBp.process(n) * Math.sin(Math.PI * (i / (woodFrames * 0.38))) * 0.16 : 0;
        v += woodThock + quillSnap;
      }

      const sample = v * amp;
      this.addHarpSample(idx, sample * gL, sample * gR, revSend);
    }
  }

  /**
   * Cloche orchestrale / carillon de bronze acoustique (modèle modal pur, zéro FM digitale)
   * Frappe au maillet feutré doux -> son noble, chaud et cristallin à la fois.
   */
  addBronzeBell({
    startSec,
    durSec = 0.55,
    midi = 74,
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

    // Partiels d'un vrai carillon en bronze / cloche tubulaire
    const ratios = [0.5, 1.0, 1.189, 1.498, 2.0, 2.756];
    const amps   = [0.18, 0.72, 0.26, 0.22, 0.32, 0.12];
    const decays = [1.8, 2.2, 3.4, 4.0, 4.8, 7.2];

    const malletBp = new Biquad().setBandPass(clamp(f0 * 2.2, 600, 3200), 2.2);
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
        if (fk > SR * 0.36) continue;
        const dec = Math.exp((-t * decays[k]) / Math.max(0.28, durSec));
        const beat = 1.0 + 0.0018 * Math.sin(TWO_PI * (2.6 + k * 0.9) * t);
        sum += Math.sin(TWO_PI * fk * beat * t) * amps[k] * dec;
      }

      let mallet = 0;
      if (i < malletLen) {
        const u = i / malletLen;
        mallet = malletBp.process(rng() * 2 - 1) * Math.sin(Math.PI * u) * Math.exp(-u * 3.5) * 0.26;
      }

      const endFade = 1.0 - Math.pow(p, 4.0);
      const out = (sum * 0.42 + mallet) * att * endFade * amp;
      this.addOrchSample(idx, out * gL, out * gR, revSend);
    }
  }

  /**
   * Climax final 100% acoustique :
   * Timbale d'orchestre / Grosse caisse peau tendue + Orgue à tuyaux en bois (Re mineur) + Cloche grave de cathédrale
   */
  addAcousticSacrificeClimax({ startSec, tier = 0 }) {
    const dur = tier >= 4 ? 1.65 : (tier >= 3 ? 1.42 : (tier >= 2 ? 1.25 : (tier === 1 ? 0.92 : 0.72)));
    const startFrame = Math.round(startSec * SR);
    const totalLen = Math.round(dur * SR);
    const rng = mulberry32(9100 + tier * 73);

    // 1. Timbale orchestrale (Ré2 = 73.42 Hz) + peau tendue (modes de membrane 1.0, 1.50, 1.98, 2.44)
    const timpF0 = tier >= 2 ? 55.0 : 73.42; // A1 ou D2
    const timpModes = [1.0, 1.504, 1.985, 2.442];
    const timpAmps = [0.85, 0.38, 0.22, 0.11];
    const timpDecays = [2.6, 4.2, 6.5, 9.5];
    const timpPh = timpModes.map(() => 0);

    const malletLp = new Biquad().setLowPass(360, 1.2);
    const chiffBp = new Biquad().setBandPass(1100, 1.6);

    // 2. Orgue à tuyaux acoustique (bourdon bois + principal doux en Ré mineur, avec léger souffle de soufflerie)
    const pipeFreqs = tier >= 2
      ? [73.42, 146.83, 220.0, 293.66, 349.23, 440.0, 587.33]
      : [146.83, 220.0, 293.66, 349.23];
    const pipePh = pipeFreqs.map(() => rng() * TWO_PI);
    const pipeLp = new Biquad().setLowPass(tier >= 2 ? 1650 : 1250, 0.75);

    const timpAmp = lerp(0.46, 0.64, tier / 4);
    const organAmp = lerp(0.24, 0.42, tier / 4);

    for (let i = 0; i < totalLen; i++) {
      const idx = startFrame + i;
      if (idx < 0 || idx >= this.frames) continue;
      const t = i / SR;
      const p = i / totalLen;

      // Tension initiale de la peau de timbale (légère descente organique de +22% -> note juste)
      const pitchBend = 1.0 + 0.22 * Math.exp(-t * 18.0);
      let timpSum = 0;
      for (let m = 0; m < timpModes.length; m++) {
        timpPh[m] += (TWO_PI * timpF0 * timpModes[m] * pitchBend) / SR;
        timpSum += Math.sin(timpPh[m]) * timpAmps[m] * Math.exp(-t * timpDecays[m]);
      }
      const timpAtt = t < 0.006 ? (0.5 - 0.5 * Math.cos((Math.PI * t) / 0.006)) : 1.0;
      const skinThud = t < 0.055 ? malletLp.process(rng() * 2 - 1) * Math.exp(-t * 58.0) * 1.65 : 0;
      const timp = (timpSum * 0.55 + skinThud) * timpAtt * timpAmp;

      // Tuyaux d'orgue en bois (harmoniques douces d'un tuyau ouvert/bourdon + léger chiff d'air à l'attaque)
      let orgSum = 0;
      const windFlutter = 1.0 + 0.0022 * Math.sin(TWO_PI * 4.8 * t);
      for (let k = 0; k < pipeFreqs.length; k++) {
        pipePh[k] += (TWO_PI * pipeFreqs[k] * windFlutter) / SR;
        const ph = pipePh[k];
        // Spectre doux de tuyau principal + flûte (pas de dent de scie agressive!)
        orgSum += Math.sin(ph) * 0.58 + Math.sin(2 * ph) * 0.26 + Math.sin(3 * ph) * 0.11 + Math.sin(4 * ph) * 0.05;
      }
      orgSum /= pipeFreqs.length;
      const chiff = t < 0.045 ? chiffBp.process(rng() * 2 - 1) * Math.exp(-t * 62.0) * 0.35 : 0;
      const orgAtt = t < 0.028 ? (t / 0.028) : 1.0;
      const orgRel = Math.pow(Math.max(0, 1.0 - p), 1.5);
      const organ = pipeLp.process(orgSum + chiff) * orgAtt * orgRel * organAmp;

      const mono = timp + organ;
      const width = organ * 0.22 * Math.sin(t * 3.5);
      this.addOrchSample(idx, mono + width, mono - width, 0.38);
    }

    // Cloche de cathédrale grave en bronze (D3 = 146.83 Hz, + A2 pour 30+)
    this.addBronzeBell({
      startSec: startSec + 0.004,
      durSec: dur * 0.92,
      midi: 50, // D3
      amp: lerp(0.24, 0.42, tier / 4),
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

    // Grand accord roulé de clavecin (comme un vrai claveciniste concluant une toccata) sur 30 / 100 / 500
    if (tier >= 2) {
      const chord = tier >= 4
        ? [50, 57, 62, 65, 69, 74, 77, 81, 86] // Grand Ré mineur sur 3 octaves
        : (tier >= 3 ? [50, 57, 62, 65, 69, 74, 81] : [50, 57, 62, 65, 69, 74]);
      chord.forEach((m, k) => {
        this.addAcousticHarpsichordNote({
          startSec: startSec + k * 0.013,
          durSec: 0.48,
          midi: m,
          velocity: 0.94,
          coupler4: 0.38,
          pan: lerp(-0.50, 0.50, k / (chord.length - 1)),
          revSend: 0.26,
          seed: 9600 + tier * 50 + k,
        });
      });
    }
  }

  /**
   * Passe le bus clavecin dans la table d'harmonie en épicéa (bois réel),
   * puis mixe avec la salle de pierre chaleureuse (réflexions précoces + queue sombre).
   */
  renderStereo() {
    // 1. Table d'harmonie en épicéa (5 modes bois parallèles + coupure douce de l'air)
    const applyWoodSoundboard = (input) => {
      const m1 = new Biquad().setBandPass(178, 2.8);  // Cavité d'air
      const m2 = new Biquad().setBandPass(310, 3.2);  // Mode principal de la table
      const m3 = new Biquad().setBandPass(580, 2.6);  // Chaleur du chevalet
      const m4 = new Biquad().setBandPass(1180, 2.4); // Corps boisé baroque
      const m5 = new Biquad().setBandPass(2450, 2.1); // Clarté de la plume
      const hp = new Biquad().setHighPass(115, 0.707);
      const airLp = new Biquad().setLowPass(6800, 0.707);

      const out = new Float64Array(input.length);
      for (let i = 0; i < input.length; i++) {
        const x = input[i];
        const body =
          m1.process(x) * 0.42 +
          m2.process(x) * 0.55 +
          m3.process(x) * 0.52 +
          m4.process(x) * 0.44 +
          m5.process(x) * 0.32;
        out[i] = airLp.process(hp.process(x * 0.56 + body * 0.78));
      }
      return out;
    };

    const woodL = applyWoodSoundboard(this.harpL);
    const woodR = applyWoodSoundboard(this.harpR);

    // 2. Réverbération de salle en pierre & bois (réflexions précoces + queue sombre chaude)
    const renderRoomChannel = (input, erDelaysMs, erGains, combLens, apLens) => {
      const len = input.length;
      const wet = new Float64Array(len);
      const erDelays = erDelaysMs.map((ms) => Math.round((ms / 1000) * SR));

      const combs = combLens.map((n) => ({ buf: new Float64Array(n), idx: 0, filt: 0 }));
      const aps = apLens.map((n) => ({ buf: new Float64Array(n), idx: 0 }));
      const tailLp = new Biquad().setLowPass(3400, 0.707);
      const fb = 0.74;
      const damp = 0.48; // amortissement naturel des murs en pierre/tapisseries (zéro queue métallique!)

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

// Gamme Ré mineur baroque naturelle/harmonique sur la tessiture réelle du clavecin (D3=50 .. A6=93)
// Rester dans la vraie tessiture acoustique d'un clavecin (<= A6) évite tout son "électronique"!
const BAROQUE_DM = [
  50, 52, 53, 55, 57, 58, 60, // D3..C4
  62, 64, 65, 67, 69, 70, 72, // D4..C5
  74, 76, 77, 79, 81, 82, 84, // D5..C6
  86, 88, 89, 91, 93,         // D6..A6 (sommet naturel d'un clavecin de concert!)
];

// =========================================================================
// 1. 5 FILLES : 5 pincements de clavecin acoustique bien comptables (1-2-3-4-5)
// =========================================================================
function build5Girls() {
  const c = new AcousticHallCanvas(1.60);
  const rng = mulberry32(1005);
  const notes = [62, 65, 67, 69, 74]; // D4 -> F4 -> G4 -> A4 -> D5
  const spacings = [0.122, 0.114, 0.106, 0.098];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const isLast = idx === 4;
    const humanJitter = (rng() - 0.5) * 0.005;
    const pan = lerp(-0.26, 0.26, idx / 4);
    c.addAcousticHarpsichordNote({
      startSec: Math.max(0.01, t + humanJitter),
      durSec: isLast ? 0.24 : 0.13,
      midi,
      velocity: lerp(0.76, 1.0, idx / 4) + (rng() - 0.5) * 0.04,
      coupler4: isLast ? 0.30 : 0.14,
      pan,
      revSend: 0.20,
      seed: 100 + idx * 17,
    });
    if (idx < spacings.length) t += spacings[idx];
  });

  c.addAcousticSacrificeClimax({ startSec: t + 0.125, tier: 0 });
  return c.renderStereo();
}

// =========================================================================
// 2. 10 FILLES : 10 notes comptables en phrasé baroque 5 + 5 -> accord #10
// =========================================================================
function build10Girls() {
  const c = new AcousticHallCanvas(2.05);
  const rng = mulberry32(1010);
  // D4 -> A5 (10 notes distinctes)
  const notes = [62, 64, 65, 67, 69, 72, 74, 76, 77, 81];
  let t = 0.03;

  notes.forEach((midi, idx) => {
    const frac = idx / 9;
    const isHalf = idx === 4;
    const isLast = idx === 9;
    const humanJitter = (rng() - 0.5) * 0.004;
    const pan = Math.sin(idx * 1.1) * 0.30;

    c.addAcousticHarpsichordNote({
      startSec: Math.max(0.01, t + humanJitter),
      durSec: isLast ? 0.26 : (isHalf ? 0.14 : 0.105),
      midi,
      velocity: lerp(0.74, 1.02, frac) + (rng() - 0.5) * 0.04,
      coupler4: lerp(0.16, 0.38, frac),
      pan,
      revSend: 0.21,
      seed: 200 + idx * 19,
    });

    if (isLast) {
      // Accord roulé baroque à la 10e + cloche de bronze douce
      c.addAcousticHarpsichordNote({
        startSec: t + 0.008,
        durSec: 0.28,
        midi: midi - 12,
        velocity: 0.88,
        coupler4: 0.32,
        pan: -pan * 0.6,
        revSend: 0.22,
        seed: 291,
      });
      c.addBronzeBell({
        startSec: t + 0.004,
        durSec: 0.42,
        midi: 81, // A5
        amp: 0.18,
        pan: 0,
        revSend: 0.36,
        seed: 295,
      });
    }

    const step = lerp(0.092, 0.068, frac) + (isHalf ? 0.032 : 0);
    if (!isLast) t += step;
  });

  c.addAcousticSacrificeClimax({ startSec: t + 0.115, tier: 1 });
  return c.renderStereo();
}

// =========================================================================
// 3. 30 FILLES : 30 pincements virtuoses en 3 vagues baroques de 10 (10 -> 20 -> 30)
// =========================================================================
function build30Girls() {
  const c = new AcousticHallCanvas(2.95);
  const rng = mulberry32(1030);
  let t = 0.03;

  // Vague 1: D3..F4 -> F5 | Vague 2: A3..C5 -> A5 | Vague 3: D4..D6 -> D6!
  const waveBase = [7, 10, 13]; // dans BAROQUE_DM (7=D4, 10=G4, 13=C5)
  const waveBell = [74, 81, 86]; // D5 (#10) -> A5 (#20) -> D6 (#30)

  for (let wave = 0; wave < 3; wave++) {
    for (let i = 0; i < 10; i++) {
      const globalIdx = wave * 10 + i;
      const frac = globalIdx / 29;
      const isWaveEnd = i === 9;
      const scaleIdx = clamp(waveBase[wave] + i, 0, BAROQUE_DM.length - 1);
      const midi = BAROQUE_DM[scaleIdx];
      const humanJitter = (rng() - 0.5) * 0.003;
      const pan = Math.sin(globalIdx * 0.9) * lerp(0.24, 0.44, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isWaveEnd ? 0.22 : lerp(0.082, 0.062, frac),
        midi,
        velocity: lerp(0.72, 1.04, frac) * (isWaveEnd ? 1.10 : 1.0) + (rng() - 0.5) * 0.03,
        coupler4: lerp(0.18, 0.46, frac),
        pan,
        revSend: 0.21,
        seed: 300 + globalIdx * 17,
      });

      if (isWaveEnd) {
        c.addAcousticHarpsichordNote({
          startSec: t + 0.007,
          durSec: 0.24,
          midi: midi - 12,
          velocity: 0.88,
          coupler4: 0.36,
          pan: -pan,
          revSend: 0.24,
          seed: 390 + wave,
        });
        c.addBronzeBell({
          startSec: t + 0.003,
          durSec: wave === 2 ? 0.52 : 0.34,
          midi: waveBell[wave],
          amp: 0.16 + wave * 0.04,
          pan: 0,
          revSend: 0.38,
          seed: 395 + wave,
        });
      }

      const step = lerp(0.052, 0.035, frac);
      if (globalIdx < 29) t += step + (isWaveEnd ? 0.048 : 0);
    }
  }

  c.addAcousticSacrificeClimax({ startSec: t + 0.105, tier: 2 });
  return c.renderStereo();
}

// =========================================================================
// 4. 100 FILLES : 50 pincements baroques regroupés en 10 dizaines montantes
//    (10, 20, 30, 40, 50 [accord milieu], 60, 70, 80, 90, 100 [grand accord]!)
// =========================================================================
function build100Girls() {
  const c = new AcousticHallCanvas(3.85);
  const rng = mulberry32(1100);
  let t = 0.03;

  for (let ten = 0; ten < 10; ten++) {
    const tenFrac = ten / 9;
    // Commence plus bas (D3/A3 -> A6) pour donner une amplitude de montée spectaculaire et réaliste !
    const baseIdx = Math.round(lerp(4, 20, tenFrac));

    for (let j = 0; j < 5; j++) {
      const globalIdx = ten * 5 + j;
      const frac = globalIdx / 49;
      const isTenEnd = j === 4;
      const isFifty = ten === 4 && isTenEnd;
      const isHundred = ten === 9 && isTenEnd;

      const scaleIdx = clamp(baseIdx + j, 0, BAROQUE_DM.length - 1);
      const midi = BAROQUE_DM[scaleIdx];
      const humanJitter = (rng() - 0.5) * 0.0025;
      const pan = Math.sin(globalIdx * 0.95) * lerp(0.28, 0.52, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isHundred ? 0.30 : (isTenEnd ? 0.14 : lerp(0.072, 0.052, frac)),
        midi,
        velocity: lerp(0.72, 1.06, frac) * (isTenEnd ? 1.12 : 0.96),
        coupler4: lerp(0.18, 0.52, frac),
        pan,
        revSend: 0.21,
        seed: 400 + globalIdx * 13,
      });

      // Chaque dizaine (10..100) résonne avec une cloche de bronze ascendante !
      if (isTenEnd) {
        const bellMidi = clamp(midi, 69, 93);
        c.addBronzeBell({
          startSec: t + 0.003,
          durSec: isHundred ? 0.56 : (isFifty ? 0.38 : 0.26),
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
            durSec: 0.22,
            midi: m,
            velocity: 0.94,
            coupler4: 0.40,
            pan: k === 0 ? -0.40 : 0.40,
            revSend: 0.24,
            seed: 495 + k,
          });
        });
      }

      if (isHundred) {
        [midi - 12, midi - 5, clamp(midi + 3, 62, 93)].forEach((m, k) => {
          c.addAcousticHarpsichordNote({
            startSec: t + 0.009 * (k + 1),
            durSec: 0.32,
            midi: m,
            velocity: 1.02,
            coupler4: 0.52,
            pan: lerp(-0.48, 0.48, k / 2),
            revSend: 0.28,
            seed: 498 + k,
          });
        });
      }

      const step = lerp(0.048, 0.030, frac);
      if (globalIdx < 49) {
        t += step + (isFifty ? 0.056 : (isTenEnd ? 0.030 : 0));
      }
    }
  }

  c.addAcousticSacrificeClimax({ startSec: t + 0.115, tier: 3 });
  return c.renderStereo();
}

// =========================================================================
// 5. 500 FILLES : 5 grandes vagues centenaires de toccata baroque (100 -> 500)
//    Démarrant dans les graves profonds du clavecin (D3) jusqu'au sommet cristallin (A6) !
// =========================================================================
function build500Girls() {
  const c = new AcousticHallCanvas(4.85);
  const rng = mulberry32(1500);
  let t = 0.03;

  // 5 vagues centenaires de 15 notes (= 75 pincements baroques naturels et lisibles)
  const centuryBase = [0, 4, 8, 12, 16]; // D3 -> A3 -> E4 -> B4/C5 -> F5 -> A6 !
  const centuryBell = [69, 74, 81, 86, 93]; // A4 (100) -> D5 (200) -> A5 (300) -> D6 (400) -> A6 (500)!

  for (let cent = 0; cent < 5; cent++) {
    const centFrac = cent / 4;

    for (let i = 0; i < 15; i++) {
      const globalIdx = cent * 15 + i;
      const frac = globalIdx / 74;
      const isCentEnd = i === 14;
      const humanJitter = (rng() - 0.5) * 0.0022;

      // Motif arpégé de toccata baroque (montées par groupes de 5 notes qui reprennent élan)
      const pat = i < 5 ? i : (i < 10 ? i - 1 : i - 2);
      const scaleIdx = clamp(centuryBase[cent] + pat, 0, BAROQUE_DM.length - 1);
      const midi = BAROQUE_DM[scaleIdx];
      const pan = Math.sin(globalIdx * 0.85) * lerp(0.30, 0.58, frac);

      c.addAcousticHarpsichordNote({
        startSec: Math.max(0.01, t + humanJitter),
        durSec: isCentEnd ? 0.28 : lerp(0.066, 0.044, frac),
        midi,
        velocity: lerp(0.76, 1.08, frac) * (isCentEnd ? 1.14 : 0.98),
        coupler4: lerp(0.20, 0.56, centFrac),
        pan,
        revSend: 0.22,
        seed: 500 + globalIdx * 11,
      });

      // Fanfare de centaine (100, 200, 300, 400, 500) : accord roulé de clavecin + cloche de bronze
      if (isCentEnd) {
        const bellMidi = centuryBell[cent];
        const chord = cent === 4
          ? [62, 65, 69, 74, 77, 81, 86, 93] // Grand arpège d'apothéose à 500 !
          : [bellMidi - 12, bellMidi - 5, bellMidi];

        chord.forEach((cm, k) => {
          c.addAcousticHarpsichordNote({
            startSec: t + k * (cent === 4 ? 0.012 : 0.007),
            durSec: cent === 4 ? 0.38 : 0.22,
            midi: clamp(cm, 50, 93),
            velocity: 0.94 + cent * 0.03,
            coupler4: 0.48,
            pan: lerp(-0.54, 0.54, chord.length > 1 ? k / (chord.length - 1) : 0.5),
            revSend: 0.26,
            seed: 590 + cent * 20 + k,
          });
        });

        c.addBronzeBell({
          startSec: t + 0.004,
          durSec: cent === 4 ? 0.68 : 0.36,
          midi: bellMidi,
          amp: 0.18 + cent * 0.03,
          pan: 0,
          revSend: 0.40,
          seed: 599 + cent,
        });
      }

      const step = lerp(0.044, 0.025, frac);
      if (globalIdx < 74) {
        t += step + (isCentEnd ? (cent === 3 ? 0.064 : 0.052) : 0);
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
    { file: 'sacrifice_005_filles_acoustique.wav', label: '5 filles', build: build5Girls },
    { file: 'sacrifice_010_filles_acoustique.wav', label: '10 filles', build: build10Girls },
    { file: 'sacrifice_030_filles_acoustique.wav', label: '30 filles', build: build30Girls },
    { file: 'sacrifice_100_filles_acoustique.wav', label: '100 filles', build: build100Girls },
    { file: 'sacrifice_500_filles_acoustique.wav', label: '500 filles', build: build500Girls },
  ];

  const rendered = [];
  console.log('=== Generation V2 : Clavecin Baroque ACOUSTIQUE (modelisation physique) ===');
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
  const allPath = path.join(OUT_DIR, 'sacrifice_ALL_acoustique_5_10_30_100_500.wav');
  const allStats = writeStereoWav(allPath, all.outL, all.outR);
  console.log(
    `Enchaine    -> sacrifice_ALL_acoustique_5_10_30_100_500.wav | dur=${allStats.durSec.toFixed(2)}s | peak=${allStats.peakDb.toFixed(2)} dB | rms=${allStats.rmsDb.toFixed(2)} dB`
  );
}

main();
