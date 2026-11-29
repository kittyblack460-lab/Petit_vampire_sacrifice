#!/usr/bin/env node
/**
 * Crimson Campus — Soundtrack Prototype #04
 * "8-Bit Nosferatu Crypt" (Pure Authentic NES 2A03 / Konami VRC6 Gothic Horror)
 *
 * Key:   E Harmonic Minor + Phrygian Neapolitan accents (F natural in Bar 3)
 * Tempo: 128 BPM, 4/4, 8 bars = exactly 15.000000 seconds (661,500 frames @ 44100 Hz)
 * Loop:  Rendered continuously across 2 full passes (30.000s = 1,323,000 frames),
 *        extracting Pass 2 [661500 .. 1323000) so echoes, crypt bells, and decays
 *        from Bar 8 wrap seamlessly into Bar 1.
 *
 * Pure Node.js — zero external dependencies.
 */

import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

// ============================================================================
// 1. GLOBAL TIMING, FORMAT & PITCH CONSTANTS
// ============================================================================
const SAMPLE_RATE = 44100;
const CHANNELS = 2;
const BIT_DEPTH = 16;

const BPM = 128;
const BARS = 8;
const STEPS_PER_BAR = 16;
const TOTAL_STEPS = BARS * STEPS_PER_BAR; // 128 sixteenth-note steps

const BEAT_SEC = 60 / BPM;             // 0.46875 s
const STEP_SEC = BEAT_SEC / 4;         // 0.1171875 s
const LOOP_SEC = BARS * 4 * BEAT_SEC;  // 15.000000 s exact
const LOOP_FRAMES = Math.round(LOOP_SEC * SAMPLE_RATE); // 661,500 frames exact
const RENDER_PASSES = 2;
const TOTAL_FRAMES = LOOP_FRAMES * RENDER_PASSES; // 1,323,000 frames

// Authentic 60 Hz NES/Famicom driver tick rate (735.0 samples per frame)
const NES_FRAME_HZ = 60;
const NES_FRAME_SAMPLES = SAMPLE_RATE / NES_FRAME_HZ;

const NOTE_INDEX = {
  C: 0, "C#": 1, Db: 1, D: 2, "D#": 3, Eb: 3, E: 4,
  F: 5, "F#": 6, Gb: 6, G: 7, "G#": 8, Ab: 8, A: 9, "A#": 10, Bb: 10, B: 11,
};

function noteToMidi(name) {
  const m = /^([A-G][#b]?)(-?\d+)$/.exec(name);
  if (!m) throw new Error(`Invalid note: ${name}`);
  return (parseInt(m[2], 10) + 1) * 12 + NOTE_INDEX[m[1]];
}

function midiToFreq(midi) {
  return 440 * Math.pow(2, (midi - 69) / 12);
}

// ============================================================================
// 2. AUTHENTIC 8-BIT OSCILLATORS & QUANTIZERS
// ============================================================================
function polyBlep(t, dt) {
  if (t < dt) {
    const x = t / dt;
    return x + x - x * x - 1.0;
  }
  if (t > 1.0 - dt) {
    const x = (t - 1.0) / dt;
    return x * x + x + x + 1.0;
  }
  return 0.0;
}

/** Band-limited NES/VRC6 Pulse wave (duty: 0.125, 0.25, 0.5) */
function oscPulse(phase, dt, duty) {
  let y = phase < duty ? 1.0 : -1.0;
  y += polyBlep(phase, dt);
  let shifted = phase - duty;
  if (shifted < 0) shifted += 1.0;
  y -= polyBlep(shifted, dt);
  return y - (2.0 * duty - 1.0); // DC-compensated for narrow duties
}

/** Konami VRC6 Sawtooth (PolyBLEP clarity blended with authentic 14-step accumulator grit) */
function oscVrc6Saw(phase, dt) {
  const saw = 2.0 * phase - 1.0 - polyBlep(phase, dt);
  const stepped = (Math.floor(phase * 14) / 6.5) - 1.0;
  return saw * 0.72 + stepped * 0.28;
}

/** Authentic NES 2A03 32-step 4-bit quantized Triangle LUT */
const NES_TRI_LUT = new Float64Array([
  15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0,
   0,  1,  2,  3,  4,  5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
].map((v) => (v / 7.5) - 1.0));

function oscNesTriangle(phase) {
  return NES_TRI_LUT[Math.floor(phase * 32) & 31];
}

function quantize4BitEnv(val, attackFactor) {
  return (Math.round(Math.max(0, Math.min(1, val)) * 15) / 15) * attackFactor;
}

function panGains(pan) {
  const angle = (pan + 1) * 0.25 * Math.PI;
  return [Math.cos(angle), Math.sin(angle)];
}

function softBitCrush(x, levels, mix) {
  return x * (1.0 - mix) + (Math.round(x * levels) / levels) * mix;
}

// ============================================================================
// 3. SCORE — 8 BARS IN E HARMONIC MINOR + PHRYGIAN NEAPOLITAN ACCENTS
//    Bar 1: Em | Bar 2: C | Bar 3: F (Phrygian!) -> Am | Bar 4: B7 (D#!)
//    Bar 5: Em | Bar 6: G -> C | Bar 7: F#dim7 -> B7sus4 | Bar 8: B7 -> Dim7 sweep!
// ============================================================================

// Pulse 1 Lead tuples: [step, dur, note, duty, vel, vib, slideFrom?, slideMs?]
const LEAD_NOTES = [
  // Bar 1: Em (25% biting vampire reed)
  [0, 2.8, "E5", 0.25, 1.00, 1], [3, 0.9, "G5", 0.25, 0.88, 0],
  [4, 1.9, "B5", 0.25, 1.00, 1, "G5", 42], [6, 1.8, "G5", 0.25, 0.90, 0],
  [8, 2.8, "F#5", 0.25, 0.95, 1], [11, 0.9, "G5", 0.125, 0.86, 0],
  [12, 1.9, "E5", 0.25, 0.95, 0], [14, 1.8, "B4", 0.25, 0.85, 0],
  // Bar 2: C
  [16, 3.7, "C5", 0.25, 0.96, 1, "B4", 36], [20, 1.9, "E5", 0.25, 0.92, 0],
  [22, 1.9, "G5", 0.25, 0.96, 0], [24, 2.8, "E5", 0.25, 0.94, 1],
  [27, 0.9, "G5", 0.125, 0.86, 0], [28, 1.9, "E5", 0.25, 0.92, 0],
  [30, 1.8, "C5", 0.25, 0.88, 0],
  // Bar 3: F (Neapolitan Phrygian chill, razor 12.5%!) -> Am
  [32, 2.8, "F5", 0.125, 1.00, 1, "E5", 45], [35, 0.9, "E5", 0.125, 0.88, 0],
  [36, 1.9, "F5", 0.125, 0.96, 0], [38, 1.9, "A5", 0.25, 1.00, 0, "F5", 38],
  [40, 2.8, "E5", 0.25, 0.95, 1], [43, 0.9, "C5", 0.25, 0.85, 0],
  [44, 1.9, "A4", 0.25, 0.90, 0], [46, 1.8, "C5", 0.25, 0.90, 0],
  // Bar 4: B7 (harmonic minor D# leading tone)
  [48, 2.8, "D#5", 0.25, 1.00, 1, "C5", 40], [51, 0.9, "E5", 0.125, 0.88, 0],
  [52, 1.9, "F#5", 0.25, 0.96, 0], [54, 1.9, "A5", 0.25, 1.00, 0],
  [56, 1.9, "F#5", 0.25, 0.94, 0], [58, 1.9, "D#5", 0.25, 0.94, 0],
  [60, 1.8, "B4", 0.25, 0.90, 0], [62, 0.9, "C5", 0.125, 0.88, 0],
  [63, 0.9, "D#5", 0.125, 0.95, 0],
  // Bar 5: Em (50% duty soaring gothic square escalation!)
  [64, 2.8, "E5", 0.50, 1.00, 1], [67, 0.9, "G5", 0.50, 0.92, 0],
  [68, 1.9, "B5", 0.50, 1.00, 0, "G5", 36], [70, 1.9, "E6", 0.50, 0.96, 1, "B5", 42],
  [72, 1.9, "B5", 0.50, 0.95, 0], [74, 1.9, "G5", 0.50, 0.92, 0],
  [76, 1.9, "E5", 0.50, 0.94, 0], [78, 1.8, "F#5", 0.50, 0.92, 0],
  // Bar 6: G -> C
  [80, 2.8, "G5", 0.50, 1.00, 1], [83, 0.9, "F#5", 0.50, 0.88, 0],
  [84, 1.9, "G5", 0.50, 0.96, 0], [86, 1.9, "B5", 0.50, 1.00, 0],
  [88, 2.8, "C6", 0.50, 1.00, 1, "B5", 35], [91, 0.9, "B5", 0.50, 0.90, 0],
  [92, 1.9, "G5", 0.50, 0.94, 0], [94, 1.8, "E5", 0.25, 0.92, 0],
  // Bar 7: F#dim7 -> B7sus4 (back to razor 25% duty tension)
  [96, 1.9, "F#5", 0.25, 1.00, 0], [98, 1.9, "A5", 0.25, 0.98, 0],
  [100, 1.9, "C6", 0.25, 1.00, 0, "A5", 34], [102, 1.9, "D#5", 0.125, 0.96, 0],
  [104, 3.8, "E5", 0.25, 1.00, 1], [108, 1.9, "F#5", 0.25, 0.96, 0],
  [110, 1.8, "E5", 0.25, 0.94, 0],
  // Bar 8: B7 -> Blistering 32nd-note Diminished 7th Arpeggio Sweep -> Bar 1 Em!
  [112, 3.7, "D#5", 0.25, 1.00, 1], [116, 1.9, "F#5", 0.25, 0.96, 0],
  [118, 1.8, "B4", 0.25, 0.92, 0],
  ...[
    "D#4", "F#4", "A4", "C5", "D#5", "F#5", "A5", "C6",
    "B5", "A5", "F#5", "D#5", "C5", "D#5", "F#5", "D#5",
  ].map((n, i) => [120 + i * 0.5, 0.48, n, i < 8 ? 0.125 : 0.25, 0.84 + (i / 15) * 0.16, 0]),
];

// Pulse 2 Counter-Melody & Parallel Thirds/Sixths tuples: [step, dur, note, duty, vel]
const COUNTER_NOTES = [
  // Bars 1-2
  [8, 2.8, "B4", 0.125, 0.56], [12, 1.9, "G4", 0.125, 0.52], [14, 1.8, "G4", 0.125, 0.48],
  [16, 3.6, "G4", 0.125, 0.58], [20, 1.9, "C5", 0.125, 0.56], [22, 1.9, "E5", 0.125, 0.58],
  [24, 3.6, "C5", 0.125, 0.56], [28, 3.6, "G4", 0.125, 0.52],
  // Bars 3-4
  [32, 3.6, "A4", 0.125, 0.62], [36, 1.9, "C5", 0.125, 0.60], [38, 1.9, "F5", 0.125, 0.64],
  [40, 3.6, "C5", 0.25, 0.60], [44, 1.9, "E4", 0.25, 0.56], [46, 1.8, "A4", 0.25, 0.58],
  [48, 3.6, "F#4", 0.25, 0.64], [52, 1.9, "B4", 0.25, 0.64], [54, 1.9, "D#5", 0.25, 0.68],
  [56, 3.6, "B4", 0.25, 0.64], [60, 1.9, "F#4", 0.25, 0.60], [62, 1.8, "A4", 0.25, 0.66],
  // Bars 5-6 (soaring parallel thirds/sixths below Pulse 1!)
  [64, 2.8, "B4", 0.25, 0.72], [67, 0.9, "E5", 0.25, 0.66], [68, 1.9, "G5", 0.25, 0.74],
  [70, 1.9, "B5", 0.25, 0.76], [72, 1.9, "G5", 0.25, 0.72], [74, 1.9, "E5", 0.25, 0.70],
  [76, 1.9, "B4", 0.25, 0.70], [78, 1.8, "D5", 0.25, 0.68],
  [80, 2.8, "D5", 0.25, 0.74], [83, 0.9, "D5", 0.25, 0.66], [84, 1.9, "B4", 0.25, 0.72],
  [86, 1.9, "D5", 0.25, 0.74], [88, 2.8, "E5", 0.25, 0.76], [91, 0.9, "G5", 0.25, 0.68],
  [92, 1.9, "E5", 0.25, 0.72], [94, 1.8, "C5", 0.25, 0.70],
  // Bars 7-8
  [96, 1.9, "C5", 0.125, 0.72], [98, 1.9, "D#5", 0.125, 0.74], [100, 1.9, "F#5", 0.125, 0.76],
  [102, 1.9, "A4", 0.125, 0.70], [104, 3.8, "B4", 0.25, 0.74], [108, 3.7, "A4", 0.25, 0.72],
  [112, 3.7, "F#4", 0.25, 0.74], [116, 1.9, "A4", 0.25, 0.72], [118, 1.8, "F#4", 0.25, 0.68],
  [120, 1.9, "A4", 0.125, 0.70], [122, 1.9, "C5", 0.125, 0.74],
  [124, 1.9, "D#5", 0.125, 0.78], [126, 1.8, "F#5", 0.125, 0.82],
];

// VRC6 Chip-Clavecin: 128 relentless baroque 16th-note runs
const CLAVECIN_16THS = [
  "E4","B4","G4","B4", "E4","B4","G4","B4", "E4","B4","G4","B4", "E4","G4","B4","E5",
  "C4","G4","E4","G4", "C4","G4","E4","G4", "C4","G4","E4","G4", "C4","E4","G4","C5",
  "F4","C5","A4","C5", "F4","C5","A4","C5", "A4","E5","C5","E5", "A4","E5","C5","A4",
  "B3","F#4","D#4","F#4", "A4","F#4","D#4","F#4", "B4","A4","F#4","D#4", "B3","D#4","F#4","A4",
  "E4","G4","B4","E5", "B4","G4","E4","B4", "E4","G4","B4","E5", "G5","E5","B4","G4",
  "G4","D5","B4","D5", "G4","B4","D5","G5", "C4","G4","E4","G4", "C5","G4","E4","C5",
  "F#4","A4","C5","D#5", "F#5","D#5","C5","A4", "B4","E5","F#5","A5", "F#5","E5","B4","A4",
  "B3","F#4","D#4","F#4", "A4","F#4","D#4","B3", "D#4","A4","C5","F#5", "A5","F#5","D#5","F#5",
];

// VRC6 60 Hz rapid chord-arpeggio trills: [step, dur, notes[], vel]
const ARP60_CHORDS = [
  [0, 6.5, ["E4","G4","B4"], 0.88],      [8, 6.5, ["E4","G4","B4"], 0.78],
  [16, 6.5, ["C4","E4","G4"], 0.86],     [24, 6.5, ["C4","E4","G4"], 0.78],
  [32, 6.8, ["F4","A4","C5"], 0.92],     [40, 6.8, ["A4","C5","E5"], 0.86],
  [48, 6.5, ["B3","D#4","F#4","A4"], 0.90], [56, 6.5, ["D#4","F#4","A4"], 0.84],
  [64, 6.5, ["E4","G4","B4"], 0.92],     [72, 6.5, ["G4","B4","E5"], 0.84],
  [80, 6.8, ["G4","B4","D5"], 0.90],     [88, 6.8, ["C4","E4","G4"], 0.90],
  [96, 6.8, ["F#4","A4","C5","D#5"], 0.94], [104, 6.8, ["B4","E5","F#5","A5"], 0.92],
  [112, 6.5, ["B3","D#4","F#4","A4"], 0.92], [120, 7.4, ["D#4","F#4","A4","C5"], 0.98],
];

// NES 2A03 4-Bit Triangle Bass tuples: [step, dur, note]
const BASS_NOTES = [
  // Bars 1-4: relentless dark gothic octaves
  [0,1.7,"E2"],[2,1.5,"E3"],[4,1.7,"E2"],[6,1.5,"G2"],[8,1.7,"B2"],[10,1.5,"E3"],[12,1.7,"B2"],[14,1.5,"G2"],
  [16,1.7,"C2"],[18,1.5,"C3"],[20,1.7,"C2"],[22,1.5,"E2"],[24,1.7,"G2"],[26,1.5,"C3"],[28,1.7,"G2"],[30,1.5,"E2"],
  [32,1.7,"F2"],[34,1.5,"F3"],[36,1.7,"F2"],[38,1.5,"A2"],[40,1.7,"A2"],[42,1.5,"A3"],[44,1.7,"A2"],[46,1.5,"C3"],
  [48,1.7,"B2"],[50,1.5,"B1"],[52,1.7,"B2"],[54,1.5,"D#2"],[56,1.7,"F#2"],[58,1.5,"A2"],[60,1.7,"F#2"],[62,1.5,"D#2"],
  // Bars 5-8: gothic gallop + Bar 8 dominant 16th pedal into Bar 1 Em!
  [64,0.85,"E2"],[65,0.85,"E2"],[66,1.6,"E3"],[68,1.7,"E2"],[70,1.5,"G2"],
  [72,0.85,"B2"],[73,0.85,"B2"],[74,1.6,"E3"],[76,1.7,"B2"],[78,1.5,"G2"],
  [80,0.85,"G2"],[81,0.85,"G2"],[82,1.6,"G3"],[84,1.7,"G2"],[86,1.5,"B2"],
  [88,0.85,"C2"],[89,0.85,"C2"],[90,1.6,"C3"],[92,1.7,"E2"],[94,1.5,"G2"],
  [96,0.85,"F#2"],[97,0.85,"F#2"],[98,1.6,"F#3"],[100,1.7,"A2"],[102,1.5,"C3"],
  [104,0.85,"B1"],[105,0.85,"B1"],[106,1.6,"B2"],[108,1.7,"E2"],[110,1.5,"F#2"],
  [112,0.85,"B1"],[113,0.85,"B1"],[114,1.6,"B2"],[116,1.7,"D#2"],[118,1.5,"F#2"],
  [120,0.85,"B1"],[121,0.85,"B2"],[122,0.85,"B1"],[123,0.85,"B2"],
  [124,0.85,"B1"],[125,0.85,"D#2"],[126,0.85,"F#2"],[127,0.85,"B2"],
];

// ============================================================================
// 4. PROCEDURAL 8-BIT VOICE SYNTHESIZERS
// ============================================================================
function renderPulseEvent(bufL, bufR, startSample, durSamples, opts) {
  const {
    freq, slideFromFreq = null, slideSamples = 0, duty = 0.25, gain = 0.2, pan = 0,
    vib = false, vibDelaySec = 0.125, vibRateHz = 6.2, vibDepthCents = 22,
    envDecayRate = 2.6, envSustain = 0.52, releaseSec = 0.022,
  } = opts;

  const [gL, gR] = panGains(pan);
  const attackSamples = Math.max(1, Math.round(0.0022 * SAMPLE_RATE));
  const releaseSamples = Math.max(1, Math.round(releaseSec * SAMPLE_RATE));
  const totalLen = Math.min(durSamples + releaseSamples, TOTAL_FRAMES - startSample);
  if (totalLen <= 0) return;

  let phase = 0;
  for (let i = 0; i < totalLen; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const frameTime = Math.floor(i / NES_FRAME_SAMPLES) / NES_FRAME_HZ;

    let curFreq = freq;
    if (slideFromFreq && slideSamples > 0 && i < slideSamples) {
      curFreq = slideFromFreq * Math.pow(freq / slideFromFreq, i / slideSamples);
    }
    if (vib && frameTime > vibDelaySec) {
      const vibAge = frameTime - vibDelaySec;
      const ramp = Math.min(1.0, vibAge / 0.14);
      const cents = Math.sin(2 * Math.PI * vibRateHz * vibAge) * vibDepthCents * ramp;
      curFreq *= Math.pow(2, cents / 1200);
    }

    const attackFactor = i < attackSamples ? i / attackSamples : 1.0;
    const rawDecay = envSustain + (1.0 - envSustain) * Math.exp(-frameTime * envDecayRate);
    const releaseFactor = i >= durSamples ? Math.max(0, 1.0 - (i - durSamples) / releaseSamples) : 1.0;
    const env = quantize4BitEnv(rawDecay, attackFactor) * releaseFactor;

    const dt = curFreq / SAMPLE_RATE;
    const sample = oscPulse(phase, dt, duty) * env * gain;
    phase += dt;
    if (phase >= 1.0) phase -= 1.0;

    bufL[idx] += sample * gL;
    bufR[idx] += sample * gR;
  }
}

function renderClavecinNote(bufL, bufR, startSample, durSamples, freq, vel, pan) {
  const [gL, gR] = panGains(pan);
  const attackSamples = Math.round(0.0014 * SAMPLE_RATE);
  const tailSamples = Math.round(0.085 * SAMPLE_RATE);
  const totalLen = Math.min(durSamples + tailSamples, TOTAL_FRAMES - startSample);
  if (totalLen <= 0) return;

  let phaseSaw = 0, phasePulse = 0, lfsr = 0x4A21, clickLp = 0;
  const clickSamples = Math.round(0.0032 * SAMPLE_RATE);
  const gain = 0.160 * vel;

  for (let i = 0; i < totalLen; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;
    let env = (0.72 * Math.exp(-tSec * 14.5) + 0.28 * Math.exp(-tSec * 5.2)) * attack;
    if (i > durSamples) {
      const rel = Math.max(0, 1.0 - (i - durSamples) / tailSamples);
      env *= rel * rel;
    }

    const dt = freq / SAMPLE_RATE;
    const dtHi = Math.min(0.45, (freq * 2.0) / SAMPLE_RATE);
    const saw = oscVrc6Saw(phaseSaw, dt);
    const pulseHi = oscPulse(phasePulse, dtHi, 0.125);

    let click = 0;
    if (i < clickSamples) {
      const bit = (lfsr ^ (lfsr >> 1)) & 1;
      lfsr = (lfsr >> 1) | (bit << 14);
      const white = (lfsr & 1) ? 1.0 : -1.0;
      clickLp += 0.35 * (white - clickLp);
      click = (white - clickLp) * (1.0 - i / clickSamples) * 0.24;
    }

    phaseSaw = (phaseSaw + dt) % 1.0;
    phasePulse = (phasePulse + dtHi) % 1.0;

    const sig = (saw * 0.62 + pulseHi * 0.38 + click) * env * gain;
    bufL[idx] += sig * gL;
    bufR[idx] += sig * gR;
  }
}

function render60HzArpChord(bufL, bufR, startSample, durSamples, noteNames, vel, pan) {
  const [gL, gR] = panGains(pan);
  const freqs = noteNames.map((n) => midiToFreq(noteToMidi(n)));
  const attackSamples = Math.round(0.002 * SAMPLE_RATE);
  const releaseSamples = Math.round(0.03 * SAMPLE_RATE);
  const totalLen = Math.min(durSamples + releaseSamples, TOTAL_FRAMES - startSample);
  if (totalLen <= 0) return;

  let phase = 0;
  const gain = 0.086 * vel;
  for (let i = 0; i < totalLen; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const curFreq = freqs[Math.floor(i / NES_FRAME_SAMPLES) % freqs.length];

    const attack = i < attackSamples ? i / attackSamples : 1.0;
    const release = i >= durSamples ? Math.max(0, 1.0 - (i - durSamples) / releaseSamples) : 1.0;
    const env = quantize4BitEnv(Math.exp(-tSec * 3.8), attack) * release;

    const dt = curFreq / SAMPLE_RATE;
    const y = oscPulse(phase, dt, 0.125) * 0.72 + oscVrc6Saw(phase, dt) * 0.28;
    phase = (phase + dt) % 1.0;

    const sig = y * env * gain;
    bufL[idx] += sig * gL;
    bufR[idx] += sig * gR;
  }
}

function renderNesTriangleBass(bufL, bufR, startSample, durSamples, freq) {
  const attackSamples = Math.round(0.002 * SAMPLE_RATE);
  const releaseSamples = Math.round(0.012 * SAMPLE_RATE);
  const totalLen = Math.min(durSamples + releaseSamples, TOTAL_FRAMES - startSample);
  if (totalLen <= 0) return;

  let phase = 0, lpState = 0;
  const gain = 0.295;
  for (let i = 0; i < totalLen; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;
    const release = i >= durSamples ? Math.max(0, 1.0 - (i - durSamples) / releaseSamples) : 1.0;

    const dt = freq / SAMPLE_RATE;
    lpState += 0.44 * (oscNesTriangle(phase) - lpState);
    const sawPluck = oscVrc6Saw(phase, dt) * Math.exp(-tSec * 24.0) * attack * 0.22;
    phase = (phase + dt) % 1.0;

    const sig = (lpState + sawPluck) * attack * release * gain;
    bufL[idx] += sig;
    bufR[idx] += sig;
  }
}

function renderKick(bufL, bufR, startSample, vel = 1.0) {
  const durSamples = Math.round(0.115 * SAMPLE_RATE);
  const attackSamples = Math.round(0.0012 * SAMPLE_RATE);
  let phase = 0, lfsr = 0x3F1B, lfsrClock = 0, noiseOut = 0;

  for (let i = 0; i < durSamples; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;
    const freq = 45 + 170 * Math.exp(-tSec * 44);
    const body = oscNesTriangle(phase) * Math.exp(-tSec * 24) * attack;
    phase = (phase + freq / SAMPLE_RATE) % 1.0;

    let click = 0;
    if (tSec < 0.014) {
      if (++lfsrClock >= 3) {
        lfsrClock = 0;
        const bit = (lfsr ^ (lfsr >> 1)) & 1;
        lfsr = (lfsr >> 1) | (bit << 14);
        noiseOut = (lfsr & 1) ? 1.0 : -1.0;
      }
      click = noiseOut * Math.exp(-tSec * 240) * 0.34;
    }

    const sig = (body * 0.92 + click) * 0.35 * vel;
    bufL[idx] += sig;
    bufR[idx] += sig;
  }
}

function renderSnare(bufL, bufR, startSample, vel = 1.0) {
  const durSamples = Math.round(0.165 * SAMPLE_RATE);
  const attackSamples = Math.round(0.001 * SAMPLE_RATE);
  let lfsr = 0x5A73, lfsrClock = 0, noiseOut = 0, hpState = 0, triPhase = 0;

  for (let i = 0; i < durSamples; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;

    if (++lfsrClock >= 4) {
      lfsrClock = 0;
      const bit = (lfsr ^ (lfsr >> 1)) & 1;
      lfsr = (lfsr >> 1) | (bit << 14);
      noiseOut = (lfsr & 1) ? 1.0 : -1.0;
    }
    hpState += 0.14 * (noiseOut - hpState);
    const crispNoise = noiseOut - hpState * 0.55;
    const noiseEnv = quantize4BitEnv(Math.exp(-tSec * 19.5), attack);

    const triFreq = 112 + 83 * Math.exp(-tSec * 55);
    const tri = oscNesTriangle(triPhase) * Math.exp(-tSec * 42) * attack;
    triPhase = (triPhase + triFreq / SAMPLE_RATE) % 1.0;

    const sig = (crispNoise * noiseEnv * 0.72 + tri * 0.45) * 0.23 * vel;
    bufL[idx] += sig * 0.95;
    bufR[idx] += sig * 1.05;
  }
}

function renderLfsrCymbal(bufL, bufR, startSample, durSec, decayRate, gain, metalMix, panL, panR, seedW) {
  const durSamples = Math.round(durSec * SAMPLE_RATE);
  const attackSamples = Math.round(0.001 * SAMPLE_RATE);
  let lfsrW = seedW, lfsrM = 0x35A7, clock = 0, wOut = 0, mOut = 0, lp = 0;

  for (let i = 0; i < durSamples; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;

    if (++clock >= 2) {
      clock = 0;
      const bw = (lfsrW ^ (lfsrW >> 1)) & 1;
      lfsrW = (lfsrW >> 1) | (bw << 14);
      wOut = (lfsrW & 1) ? 1.0 : -1.0;

      const bm = (lfsrM ^ (lfsrM >> 6)) & 1; // NES metallic short-mode LFSR
      lfsrM = (lfsrM >> 1) | (bm << 14);
      mOut = (lfsrM & 1) ? 1.0 : -1.0;
    }
    const raw = wOut * (1.0 - metalMix) + mOut * metalMix;
    lp += 0.38 * (raw - lp);
    const env = quantize4BitEnv(Math.exp(-tSec * decayRate), attack);
    const sig = (raw - lp) * env * gain;
    bufL[idx] += sig * panL;
    bufR[idx] += sig * panR;
  }
}

function renderTom(bufL, bufR, startSample, startFreq, endFreq, vel = 1.0, pan = 0) {
  const [gL, gR] = panGains(pan);
  const durSamples = Math.round(0.14 * SAMPLE_RATE);
  const attackSamples = Math.round(0.0015 * SAMPLE_RATE);
  let phase = 0, lfsr = 0x19C3, clock = 0, mOut = 0;

  for (let i = 0; i < durSamples; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;
    const freq = endFreq + (startFreq - endFreq) * Math.exp(-tSec * 28);
    const env = quantize4BitEnv(Math.exp(-tSec * 16), attack);
    const tri = oscNesTriangle(phase);
    phase = (phase + freq / SAMPLE_RATE) % 1.0;

    if (++clock >= 5) {
      clock = 0;
      const bm = (lfsr ^ (lfsr >> 6)) & 1;
      lfsr = (lfsr >> 1) | (bm << 14);
      mOut = (lfsr & 1) ? 1.0 : -1.0;
    }
    const sig = (tri * 0.88 + mOut * Math.exp(-tSec * 110) * 0.18) * env * 0.24 * vel;
    bufL[idx] += sig * gL;
    bufR[idx] += sig * gR;
  }
}

/** Eerie 8-Bit Midnight Crypt Bell (Ring-Mod / Low-Bit FM Gothic Chime) */
function renderCryptBell(bufL, bufR, startSample, fundamentalHz, gain = 0.11) {
  const durSamples = Math.round(3.4 * SAMPLE_RATE);
  const attackSamples = Math.round(0.004 * SAMPLE_RATE);
  const partials = [
    [1.000, 0.55, 0.95], [2.000, 0.30, 1.35],
    [2.756, 0.26, 1.75], [4.070, 0.14, 2.60], [5.404, 0.10, 3.40],
  ];

  for (let i = 0; i < durSamples; i++) {
    const idx = startSample + i;
    if (idx < 0 || idx >= TOTAL_FRAMES) continue;
    const tSec = i / SAMPLE_RATE;
    const attack = i < attackSamples ? i / attackSamples : 1.0;
    const mod = Math.sin(2 * Math.PI * fundamentalHz * 2.756 * tSec) * 1.65 * Math.exp(-tSec * 4.2);

    let sumL = 0, sumR = 0;
    for (let p = 0; p < partials.length; p++) {
      const [ratio, amp, decay] = partials[p];
      const env = Math.exp(-tSec * decay);
      const fL = fundamentalHz * ratio;
      const fm = p < 2 ? mod : 0;
      sumL += Math.sin(2 * Math.PI * fL * tSec + fm) * amp * env;
      sumR += Math.sin(2 * Math.PI * (fL * 1.0024) * tSec + fm) * amp * env;
    }

    const envMaster = attack * Math.min(1.0, (durSamples - i) / (0.12 * SAMPLE_RATE));
    bufL[idx] += (sumL * 0.45 + (Math.round(sumL * 18) / 18) * 0.55) * envMaster * gain;
    bufR[idx] += (sumR * 0.45 + (Math.round(sumR * 18) / 18) * 0.55) * envMaster * gain;
  }
}

// ============================================================================
// 5. FULL 2-PASS SEAMLESS RENDER, RETRO CAVE SLAPBACK & MASTERING
// ============================================================================
function renderTrack() {
  const chipL = new Float64Array(TOTAL_FRAMES);
  const chipR = new Float64Array(TOTAL_FRAMES);
  const rhythmL = new Float64Array(TOTAL_FRAMES);
  const rhythmR = new Float64Array(TOTAL_FRAMES);

  for (let pass = 0; pass < RENDER_PASSES; pass++) {
    const passSec = pass * LOOP_SEC;
    const atStep = (s) => Math.round((passSec + s * STEP_SEC) * SAMPLE_RATE);

    // 1. NES Pulse 1 Lead + Classic Dotted-8th Chiptune Echo Shadow
    for (const [step, dur, note, duty, vel, vib, slideFrom, slideMs] of LEAD_NOTES) {
      const start = atStep(step);
      const durS = Math.round(dur * STEP_SEC * SAMPLE_RATE);
      const freq = midiToFreq(noteToMidi(note));
      renderPulseEvent(chipL, chipR, start, durS, {
        freq,
        slideFromFreq: slideFrom ? midiToFreq(noteToMidi(slideFrom)) : null,
        slideSamples: slideMs ? Math.round((slideMs / 1000) * SAMPLE_RATE) : 0,
        duty, gain: 0.215 * vel, pan: -0.26, vib: !!vib, envDecayRate: 2.3, envSustain: 0.56,
      });
      // Delayed echo voice (+3 sixteenths = dotted-8th, panned opposite right +0.58, 12.5% duty)
      renderPulseEvent(chipL, chipR, start + Math.round(3 * STEP_SEC * SAMPLE_RATE), Math.round(durS * 0.85), {
        freq, duty: 0.125, gain: 0.076 * vel, pan: 0.58, vib: false, envDecayRate: 4.5, envSustain: 0.34,
      });
    }

    // 2. NES Pulse 2 Counter-Melody & Parallel Thirds/Sixths
    for (const [step, dur, note, duty, vel] of COUNTER_NOTES) {
      renderPulseEvent(chipL, chipR, atStep(step), Math.round(dur * STEP_SEC * SAMPLE_RATE), {
        freq: midiToFreq(noteToMidi(note)), duty, gain: 0.16 * vel, pan: 0.40,
        vib: dur >= 2.8, vibDelaySec: 0.15, vibDepthCents: 16, envDecayRate: 2.8, envSustain: 0.48,
      });
    }

    // 3. VRC6 Chip-Clavecin (16th-note baroque runs)
    for (let step = 0; step < TOTAL_STEPS; step++) {
      const metricVel = (step % 4 === 0) ? 1.0 : (step % 4 === 2) ? 0.84 : 0.72;
      const pan = 0.44 + (step % 2 === 0 ? 0.08 : -0.08);
      renderClavecinNote(chipL, chipR, atStep(step), Math.round(0.92 * STEP_SEC * SAMPLE_RATE),
        midiToFreq(noteToMidi(CLAVECIN_16THS[step])), metricVel, pan);
    }

    // 4. VRC6 60 Hz Rapid Chord-Arpeggio Trills
    for (const [step, dur, notes, vel] of ARP60_CHORDS) {
      render60HzArpChord(chipL, chipR, atStep(step), Math.round(dur * STEP_SEC * SAMPLE_RATE), notes, vel, -0.48);
    }

    // 5. Eerie 8-Bit Midnight Crypt Bell (Bar 1 & Bar 5)
    renderCryptBell(chipL, chipR, atStep(0), midiToFreq(noteToMidi("E4")), 0.115);
    renderCryptBell(chipL, chipR, atStep(64), midiToFreq(noteToMidi("E4")), 0.105);
    renderCryptBell(chipL, chipR, atStep(64), midiToFreq(noteToMidi("B4")), 0.048);

    // 6. NES 2A03 4-Bit Quantized Triangle Bass
    for (const [step, dur, note] of BASS_NOTES) {
      renderNesTriangleBass(rhythmL, rhythmR, atStep(step), Math.round(dur * STEP_SEC * SAMPLE_RATE),
        midiToFreq(noteToMidi(note)));
    }

    // 7. Authentic 8-Bit LFSR Noise Drums & Toms
    for (let bar = 0; bar < BARS; bar++) {
      const base = bar * STEPS_PER_BAR;
      const hiEnergy = bar >= 4;
      if (bar === 0 || bar === 4) {
        renderLfsrCymbal(rhythmL, rhythmR, atStep(base), 0.68, 4.8, 0.115 * (bar === 4 ? 1.0 : 0.88), 0.35, 0.90, 1.10, 0x7C31);
      }
      for (let s = 0; s < STEPS_PER_BAR; s++) {
        if ((bar === 3 && s >= 12) || (bar === 7 && s >= 10)) continue;
        const pos = atStep(base + s);
        const kickHit = s === 0 || s === 8 || (hiEnergy && (s === 6 || s === 10))
          || (!hiEnergy && (bar % 2 === 1) && s === 10) || (bar === 7 && (s === 3 || s === 6));
        if (kickHit) renderKick(rhythmL, rhythmR, pos, (s === 0 || s === 8) ? 1.0 : 0.86);
        if (s === 4 || s === 12) renderSnare(rhythmL, rhythmR, pos, hiEnergy ? 1.0 : 0.94);
        if (s === 14) {
          renderLfsrCymbal(rhythmL, rhythmR, pos, 0.135, 20.0, 0.125 * 0.92, 0.22, 1.12, 0.88, 0x6D19);
        } else if (s % 2 === 0) {
          renderLfsrCymbal(rhythmL, rhythmR, pos, 0.036, 78.0, 0.105 * (s % 4 === 0 ? 0.95 : 0.78), 0.22, 1.10, 0.90, 0x2E95);
        } else if (hiEnergy || s === 7 || s === 15) {
          renderLfsrCymbal(rhythmL, rhythmR, pos, 0.036, 78.0, 0.105 * 0.52, 0.22, 1.10, 0.90, 0x2E95);
        }
      }
      // Bar 4 Turnaround Tom Cascade
      if (bar === 3) {
        renderSnare(rhythmL, rhythmR, atStep(60), 0.96);
        renderTom(rhythmL, rhythmR, atStep(61), 245, 165, 0.92, -0.35);
        renderTom(rhythmL, rhythmR, atStep(62), 195, 128, 0.96, 0.00);
        renderTom(rhythmL, rhythmR, atStep(63), 150, 92, 1.00, 0.35);
      }
      // Bar 8 Blistering Finale Build -> Bar 1 Em
      if (bar === 7) {
        renderKick(rhythmL, rhythmR, atStep(120), 1.00);
        renderSnare(rhythmL, rhythmR, atStep(122), 0.86);
        renderKick(rhythmL, rhythmR, atStep(123), 0.92);
        renderSnare(rhythmL, rhythmR, atStep(124), 0.96);
        renderTom(rhythmL, rhythmR, atStep(125), 260, 175, 0.92, -0.40);
        renderTom(rhythmL, rhythmR, atStep(126), 205, 130, 0.98, 0.00);
        renderSnare(rhythmL, rhythmR, atStep(127), 1.00);
        renderKick(rhythmL, rhythmR, atStep(127.5), 0.80);
      }
    }
  }

  // Subtle stereo 8-bit cave slapback (L = 1/16, R = 1/8) + DAC crunch + DC blocker
  const mixL = new Float64Array(TOTAL_FRAMES);
  const mixR = new Float64Array(TOTAL_FRAMES);
  const delayL = Math.round(STEP_SEC * SAMPLE_RATE);
  const delayR = Math.round(2 * STEP_SEC * SAMPLE_RATE);
  const bufDelayL = new Float64Array(delayL);
  const bufDelayR = new Float64Array(delayR);
  let ptrL = 0, ptrR = 0, fbLpL = 0, fbLpR = 0;

  const dcR = 1.0 - (2 * Math.PI * 18) / SAMPLE_RATE;
  let dcInL = 0, dcOutL = 0, dcInR = 0, dcOutR = 0;

  for (let i = 0; i < TOTAL_FRAMES; i++) {
    const cL = softBitCrush(chipL[i], 192, 0.30);
    const cR = softBitCrush(chipR[i], 192, 0.30);

    fbLpL += 0.48 * (bufDelayL[ptrL] - fbLpL);
    fbLpR += 0.48 * (bufDelayR[ptrR] - fbLpR);
    bufDelayL[ptrL] = cL + fbLpR * 0.16;
    bufDelayR[ptrR] = cR + fbLpL * 0.16;
    ptrL = (ptrL + 1) % delayL;
    ptrR = (ptrR + 1) % delayR;

    const rawL = cL + fbLpL * 0.115 + rhythmL[i];
    const rawR = cR + fbLpR * 0.115 + rhythmR[i];

    const outL = rawL - dcInL + dcR * dcOutL; dcInL = rawL; dcOutL = outL;
    const outR = rawR - dcInR + dcR * dcOutR; dcInR = rawR; dcOutR = outR;
    mixL[i] = outL;
    mixR[i] = outR;
  }

  // Extract Pass 2 [661500 .. 1323000) & soft-limit master to exact -1.0 dBFS
  const outL = new Float64Array(LOOP_FRAMES);
  const outR = new Float64Array(LOOP_FRAMES);
  let rawPeak = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const m = Math.max(Math.abs(mixL[LOOP_FRAMES + i]), Math.abs(mixR[LOOP_FRAMES + i]));
    if (m > rawPeak) rawPeak = m;
  }

  const targetPeak = Math.pow(10, -1.0 / 20); // 0.89125 (-1.0 dBFS)
  const drive = rawPeak > 0 ? 1.24 / rawPeak : 1.0;
  const softLimit = (x) => {
    const ax = Math.abs(x);
    if (ax <= 0.66) return x;
    const ceiling = 0.34;
    const shaped = 0.66 + ceiling * Math.tanh((ax - 0.66) / ceiling);
    return x < 0 ? -shaped : shaped;
  };

  let limPeak = 0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    const l = softLimit(mixL[LOOP_FRAMES + i] * drive);
    const r = softLimit(mixR[LOOP_FRAMES + i] * drive);
    outL[i] = l;
    outR[i] = r;
    const m = Math.max(Math.abs(l), Math.abs(r));
    if (m > limPeak) limPeak = m;
  }

  const scale = limPeak > 0 ? targetPeak / limPeak : 1.0;
  for (let i = 0; i < LOOP_FRAMES; i++) {
    outL[i] *= scale;
    outR[i] *= scale;
  }
  return { outL, outR };
}

// ============================================================================
// 6. 16-BIT STEREO WAV WRITER & VERIFICATION SUITE
// ============================================================================
function writeWav16Stereo(filePath, left, right) {
  const numFrames = left.length;
  const blockAlign = CHANNELS * (BIT_DEPTH / 8);
  const dataBytes = numFrames * blockAlign;
  const buffer = Buffer.alloc(44 + dataBytes);

  buffer.write("RIFF", 0, 4, "ascii");
  buffer.writeUInt32LE(36 + dataBytes, 4);
  buffer.write("WAVE", 8, 4, "ascii");
  buffer.write("fmt ", 12, 4, "ascii");
  buffer.writeUInt32LE(16, 16);
  buffer.writeUInt16LE(1, 20);
  buffer.writeUInt16LE(CHANNELS, 22);
  buffer.writeUInt32LE(SAMPLE_RATE, 24);
  buffer.writeUInt32LE(SAMPLE_RATE * blockAlign, 28);
  buffer.writeUInt16LE(blockAlign, 32);
  buffer.writeUInt16LE(BIT_DEPTH, 34);
  buffer.write("data", 36, 4, "ascii");
  buffer.writeUInt32LE(dataBytes, 40);

  for (let i = 0, off = 44; i < numFrames; i++, off += 4) {
    buffer.writeInt16LE(Math.round(Math.max(-1, Math.min(1, left[i])) * 32767), off);
    buffer.writeInt16LE(Math.round(Math.max(-1, Math.min(1, right[i])) * 32767), off + 2);
  }
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, buffer);
  return buffer.length;
}

function analyzeAudio(left, right) {
  const n = left.length;
  let peak = 0, sumSqL = 0, sumSqR = 0, sumL = 0, sumR = 0, badSamples = 0;
  for (let i = 0; i < n; i++) {
    const l = left[i], r = right[i];
    if (!Number.isFinite(l) || !Number.isFinite(r)) { badSamples++; continue; }
    peak = Math.max(peak, Math.abs(l), Math.abs(r));
    sumSqL += l * l; sumSqR += r * r;
    sumL += l; sumR += r;
  }
  const db = (x) => 20 * Math.log10(x || 1e-12);
  const seamL = Math.abs(left[0] - left[n - 1]);
  const seamR = Math.abs(right[0] - right[n - 1]);
  return {
    frames: n, durationSec: n / SAMPLE_RATE, peak, peakDb: db(peak),
    rmsDb: db(Math.sqrt((sumSqL + sumSqR) / (2 * n))),
    rmsDbL: db(Math.sqrt(sumSqL / n)), rmsDbR: db(Math.sqrt(sumSqR / n)),
    dcL: sumL / n, dcR: sumR / n, dcMax: Math.max(Math.abs(sumL / n), Math.abs(sumR / n)),
    badSamples, seamL, seamR, seamMax: Math.max(seamL, seamR),
  };
}

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const outWavPath = path.join(__dirname, "04_nosferatu_8bit_chiptune.wav");

const t0 = performance.now();
const { outL, outR } = renderTrack();
const bytesWritten = writeWav16Stereo(outWavPath, outL, outR);
const stats = analyzeAudio(outL, outR);
const elapsedMs = (performance.now() - t0).toFixed(1);

console.log("=== Crimson Campus — Prototype #04: 8-Bit Nosferatu Crypt ===");
console.log(`Output WAV : ${outWavPath}`);
console.log(`File Size  : ${bytesWritten.toLocaleString()} bytes`);
console.log(`Format     : ${SAMPLE_RATE} Hz, ${BIT_DEPTH}-bit PCM, ${CHANNELS} ch (Stereo)`);
console.log(`Duration   : ${stats.durationSec.toFixed(6)} s (${stats.frames} frames)`);
console.log(`Peak Level : ${stats.peakDb.toFixed(3)} dBFS (linear ${stats.peak.toFixed(5)})`);
console.log(`RMS Level  : ${stats.rmsDb.toFixed(2)} dBFS (L: ${stats.rmsDbL.toFixed(2)} dBFS, R: ${stats.rmsDbR.toFixed(2)} dBFS)`);
console.log(`DC Offset  : max ${stats.dcMax.toExponential(3)} (L: ${stats.dcL.toExponential(3)}, R: ${stats.dcR.toExponential(3)})`);
console.log(`NaN / Inf  : ${stats.badSamples}`);
console.log(`Loop Seam  : max |first - last| = ${stats.seamMax.toFixed(6)} (L: ${stats.seamL.toFixed(6)}, R: ${stats.seamR.toFixed(6)})`);
console.log(`Render Time: ${elapsedMs} ms`);

if (stats.frames !== 661500) throw new Error(`Expected 661500 frames, got ${stats.frames}`);
if (stats.badSamples !== 0) throw new Error(`Found ${stats.badSamples} NaN/Inf samples!`);
if (stats.seamMax >= 0.02) throw new Error(`Loop seam delta too high: ${stats.seamMax}`);
console.log("VERIFICATION: PASSED (100% seamless, clean, studio-level 8-bit loop!)");
