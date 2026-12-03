// Crimson Campus — 5 Animated Blood ("Sang") Currency Proposals + GIF Generator
// Converts the 5 concept artworks into crisp 64x64 pixel-art sprites, creates 12-frame
// signature animations tailored to each concept, exports individual + 5-in-1 comparison GIFs,
// and writes a static verification sheet PNG.

import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { writePng, clamp } from './landing_extractor/image_utils.mjs';
import { writeGif } from './gif_encoder.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'DesignProposals/BloodCurrency');
const ARTIFACT_DIR = '/Users/maxime/.gemini/antigravity/brain/71372e89-86e8-42da-9b0c-74b154a85220';

const ICON_SIZE = 64;
const FRAME_COUNT = 12;
const BG = [16, 10, 20]; // #100a14 obsidian backdrop

const PROPOSALS = [
  {
    id: 'blood_01_ruby_drop',
    num: 1,
    srcJpg: path.join(ARTIFACT_DIR, 'blood_01_ruby_drop_1796297976487.jpg'),
    pad: 6,
    offsetY: -3, // leave room below for the living animated falling droplet
    animate: animateRubyDrop,
    auraRgb: [232, 24, 64],
  },
  {
    id: 'blood_02_gothic_vial',
    num: 2,
    srcJpg: path.join(ARTIFACT_DIR, 'blood_02_gothic_vial_1796297976308.jpg'),
    pad: 5,
    offsetY: 0,
    animate: animateGothicVial,
    auraRgb: [230, 28, 62],
  },
  {
    id: 'blood_03_crimson_chalice',
    num: 3,
    srcJpg: path.join(ARTIFACT_DIR, 'blood_03_crimson_chalice_1796297977746.jpg'),
    pad: 5,
    offsetY: 0,
    animate: animateCrimsonChalice,
    auraRgb: [226, 36, 58],
  },
  {
    id: 'blood_04_crystal_teardrop',
    num: 4,
    srcJpg: path.join(ARTIFACT_DIR, 'blood_04_crystal_teardrop_1796297991277.jpg'),
    pad: 6,
    offsetY: 0,
    animate: animateCrystalTeardrop,
    auraRgb: [235, 34, 82],
  },
  {
    id: 'blood_05_vampiric_orb',
    num: 5,
    srcJpg: path.join(ARTIFACT_DIR, 'blood_05_vampiric_orb_1796297981155.jpg'),
    pad: 5,
    offsetY: 0,
    animate: animateVampiricOrb,
    auraRgb: [255, 42, 78],
  },
];

// ============================================================================
// IMAGE LOADING & CLEAN PIXEL-ART EXTRACTION
// ============================================================================
function readBmpAny(filePath) {
  const buf = fs.readFileSync(filePath);
  const off = buf.readUInt32LE(10);
  const w = buf.readInt32LE(18);
  const hRaw = buf.readInt32LE(22);
  const topDown = hRaw < 0;
  const h = Math.abs(hRaw);
  const bpp = buf.readUInt16LE(28);
  const bytesPerPx = bpp / 8;
  const stride = Math.ceil((w * bytesPerPx) / 4) * 4;
  const rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) {
    const sy = topDown ? y : (h - 1 - y);
    for (let x = 0; x < w; x++) {
      const si = off + sy * stride + x * bytesPerPx;
      const di = (y * w + x) * 4;
      rgba[di] = buf[si + 2];
      rgba[di + 1] = buf[si + 1];
      rgba[di + 2] = buf[si];
      rgba[di + 3] = 255;
    }
  }
  return { w, h, rgba };
}

function isBgColor(r, g, b, bg, tol) {
  const dr = Math.abs(r - bg[0]);
  const dg = Math.abs(g - bg[1]);
  const db = Math.abs(b - bg[2]);
  if (r + g + b <= 14) return false; // preserve obsidian black pixel outlines
  return (dr + dg + db) <= tol && Math.max(dr, dg, db) <= Math.ceil(tol * 0.68);
}

function extractMainComponentMask(w, h, rgba, bg) {
  const ext = new Uint8Array(w * h);
  const qx = new Int32Array(w * h);
  const qy = new Int32Array(w * h);
  let head = 0, tail = 0;
  const push = (x, y) => {
    if (x < 0 || y < 0 || x >= w || y >= h) return;
    const p = y * w + x;
    if (ext[p]) return;
    const i = p * 4;
    if (!isBgColor(rgba[i], rgba[i + 1], rgba[i + 2], bg, 28)) return;
    ext[p] = 1;
    qx[tail] = x; qy[tail] = y; tail++;
  };
  for (let x = 0; x < w; x++) { push(x, 0); push(x, h - 1); }
  for (let y = 0; y < h; y++) { push(0, y); push(w - 1, y); }
  while (head < tail) {
    const x = qx[head], y = qy[head]; head++;
    push(x - 1, y); push(x + 1, y); push(x, y - 1); push(x, y + 1);
  }

  const fg = new Uint8Array(w * h);
  for (let p = 0; p < w * h; p++) {
    if (ext[p]) continue;
    const i = p * 4;
    if (isBgColor(rgba[i], rgba[i + 1], rgba[i + 2], bg, 14)) continue;
    fg[p] = 1;
  }

  // Keep largest connected component (drops detached static artifacts cleanly)
  const visited = new Uint8Array(w * h);
  let bestCount = 0;
  let bestPixels = null;
  const compBuf = new Int32Array(w * h);
  for (let start = 0; start < w * h; start++) {
    if (!fg[start] || visited[start]) continue;
    let cHead = 0, cTail = 0;
    visited[start] = 1;
    compBuf[cTail++] = start;
    while (cHead < cTail) {
      const p = compBuf[cHead++];
      const x = p % w;
      const y = (p - x) / w;
      if (x > 0 && fg[p - 1] && !visited[p - 1]) { visited[p - 1] = 1; compBuf[cTail++] = p - 1; }
      if (x + 1 < w && fg[p + 1] && !visited[p + 1]) { visited[p + 1] = 1; compBuf[cTail++] = p + 1; }
      if (y > 0 && fg[p - w] && !visited[p - w]) { visited[p - w] = 1; compBuf[cTail++] = p - w; }
      if (y + 1 < h && fg[p + w] && !visited[p + w]) { visited[p + w] = 1; compBuf[cTail++] = p + w; }
    }
    if (cTail > bestCount) {
      bestCount = cTail;
      bestPixels = compBuf.slice(0, cTail);
    }
  }
  const mask = new Uint8Array(w * h);
  for (let k = 0; k < bestPixels.length; k++) mask[bestPixels[k]] = 1;
  return mask;
}

function downsampleToIcon(w, h, rgba, mask, outSize, pad = 5, offsetY = 0) {
  let minX = w, minY = h, maxX = 0, maxY = 0;
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      if (mask[y * w + x]) {
        if (x < minX) minX = x; if (x > maxX) maxX = x;
        if (y < minY) minY = y; if (y > maxY) maxY = y;
      }
    }
  }
  const bw = maxX - minX + 1;
  const bh = maxY - minY + 1;
  const targetSpan = outSize - pad * 2;
  const scale = Math.max(bw, bh) / targetSpan;
  const drawW = bw / scale;
  const drawH = bh / scale;
  const offX = (outSize - drawW) * 0.5;
  const offY = (outSize - drawH) * 0.5 + offsetY;

  const out = new Uint8Array(outSize * outSize * 4);
  for (let oy = 0; oy < outSize; oy++) {
    for (let ox = 0; ox < outSize; ox++) {
      const ix0 = Math.max(0, Math.floor(minX + (ox - offX) * scale));
      const iy0 = Math.max(0, Math.floor(minY + (oy - offY) * scale));
      const ix1 = Math.min(w - 1, Math.floor(minX + (ox + 1 - offX) * scale));
      const iy1 = Math.min(h - 1, Math.floor(minY + (oy + 1 - offY) * scale));

      let total = 0, hits = 0;
      const samples = [];
      for (let sy = iy0; sy <= iy1; sy++) {
        for (let sx = ix0; sx <= ix1; sx++) {
          total++;
          if (mask[sy * w + sx]) {
            hits++;
            const i = (sy * w + sx) * 4;
            samples.push([rgba[i], rgba[i + 1], rgba[i + 2]]);
          }
        }
      }
      if (total === 0 || hits < total * 0.42 || samples.length === 0) continue;

      samples.sort((a, b) => (a[0] * 3 + a[1] * 6 + a[2]) - (b[0] * 3 + b[1] * 6 + b[2]));
      const brightCount = samples.filter(s => s[0] > 215 && s[1] > 180).length;
      const picked = (brightCount >= Math.max(2, samples.length * 0.22))
        ? samples[samples.length - 1 - Math.floor(brightCount * 0.35)]
        : samples[Math.floor(samples.length * 0.5)];

      const di = (oy * outSize + ox) * 4;
      out[di] = picked[0]; out[di + 1] = picked[1]; out[di + 2] = picked[2]; out[di + 3] = 255;
    }
  }

  // Normalize dark outline pixels to crisp obsidian (#0a050d)
  for (let p = 0; p < outSize * outSize; p++) {
    const i = p * 4;
    if (out[i + 3] === 0) continue;
    const lum = out[i] * 0.299 + out[i + 1] * 0.587 + out[i + 2] * 0.114;
    if (lum < 18) { out[i] = 10; out[i + 1] = 5; out[i + 2] = 13; }
  }
  return out;
}

// ============================================================================
// SHARED PIXEL-ART DRAWING & TRANSFORM HELPERS
// ============================================================================
function blendPx(buf, size, x, y, r, g, b, a) {
  const ix = Math.round(x), iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= size || iy >= size || a <= 0) return;
  const i = (iy * size + ix) * 4;
  const sa = clamp(a, 0, 1);
  if (buf[i + 3] === 0) {
    buf[i] = clamp(Math.round(r), 0, 255);
    buf[i + 1] = clamp(Math.round(g), 0, 255);
    buf[i + 2] = clamp(Math.round(b), 0, 255);
    buf[i + 3] = clamp(Math.round(sa * 255), 0, 255);
  } else {
    buf[i] = clamp(Math.round(buf[i] * (1 - sa) + r * sa), 0, 255);
    buf[i + 1] = clamp(Math.round(buf[i + 1] * (1 - sa) + g * sa), 0, 255);
    buf[i + 2] = clamp(Math.round(buf[i + 2] * (1 - sa) + b * sa), 0, 255);
    buf[i + 3] = Math.max(buf[i + 3], clamp(Math.round(sa * 255), 0, 255));
  }
}

function setPx(buf, size, x, y, r, g, b, a = 255) {
  const ix = Math.round(x), iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= size || iy >= size) return;
  const i = (iy * size + ix) * 4;
  buf[i] = clamp(Math.round(r), 0, 255);
  buf[i + 1] = clamp(Math.round(g), 0, 255);
  buf[i + 2] = clamp(Math.round(b), 0, 255);
  buf[i + 3] = clamp(Math.round(a), 0, 255);
}

function drawPixelStar(buf, size, cx, cy, stage, tint = 'gold') {
  if (stage <= 0) return;
  const outer = tint === 'ruby' ? [255, 96, 132] : [248, 212, 108];
  const mid = tint === 'ruby' ? [255, 190, 208] : [255, 240, 186];
  const core = [255, 252, 246];
  if (stage === 1) {
    blendPx(buf, size, cx, cy, outer[0], outer[1], outer[2], 0.85);
    return;
  }
  if (stage === 2) {
    blendPx(buf, size, cx, cy, core[0], core[1], core[2], 0.98);
    blendPx(buf, size, cx - 1, cy, outer[0], outer[1], outer[2], 0.78);
    blendPx(buf, size, cx + 1, cy, outer[0], outer[1], outer[2], 0.78);
    blendPx(buf, size, cx, cy - 1, outer[0], outer[1], outer[2], 0.78);
    blendPx(buf, size, cx, cy + 1, outer[0], outer[1], outer[2], 0.78);
    return;
  }
  blendPx(buf, size, cx, cy, core[0], core[1], core[2], 1.0);
  blendPx(buf, size, cx - 1, cy, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx + 1, cy, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx, cy - 1, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx, cy + 1, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx - 2, cy, outer[0], outer[1], outer[2], 0.75);
  blendPx(buf, size, cx + 2, cy, outer[0], outer[1], outer[2], 0.75);
  blendPx(buf, size, cx, cy - 2, outer[0], outer[1], outer[2], 0.75);
  blendPx(buf, size, cx, cy + 2, outer[0], outer[1], outer[2], 0.75);
}

function drawDroplet(buf, size, cx, cy, rx, ry, alpha = 1.0) {
  if (alpha <= 0.05) return;
  const irx = Math.ceil(rx + 1.2);
  const iry = Math.ceil(ry + 1.2);
  for (let dy = -iry; dy <= iry; dy++) {
    for (let dx = -irx; dx <= irx; dx++) {
      const nx = dx / Math.max(0.5, rx);
      const ny = dy / Math.max(0.5, ry);
      const d = nx * nx + ny * ny;
      if (d <= 1.0) {
        // Glossy crimson inside
        const highlight = (dx <= 0 && dy <= 0 && d < 0.45);
        const r = highlight ? 255 : (d < 0.55 ? 236 : 165);
        const g = highlight ? 195 : (d < 0.55 ? 36 : 14);
        const b = highlight ? 208 : (d < 0.55 ? 72 : 34);
        blendPx(buf, size, cx + dx, cy + dy, r, g, b, alpha);
      } else if (d <= 1.95) {
        // Crisp obsidian pixel outline around droplet
        blendPx(buf, size, cx + dx, cy + dy, 10, 5, 13, alpha * 0.95);
      }
    }
  }
}

function nearestTransform(src, size, sxScale, syScale, shiftX = 0, shiftY = 0, pivotX = 32, pivotY = 32) {
  const out = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const srcX = Math.round((x - pivotX - shiftX) / sxScale + pivotX);
      const srcY = Math.round((y - pivotY - shiftY) / syScale + pivotY);
      if (srcX < 0 || srcY < 0 || srcX >= size || srcY >= size) continue;
      const si = (srcY * size + srcX) * 4;
      if (src[si + 3] === 0) continue;
      const di = (y * size + x) * 4;
      out[di] = src[si]; out[di + 1] = src[si + 1]; out[di + 2] = src[si + 2]; out[di + 3] = src[si + 3];
    }
  }
  return out;
}

const isCrimsonPx = (r, g, b) => r > 76 && (r - g) > 26 && (r - b) > 14;
const isGoldPx = (r, g, b) => r > 110 && g > 80 && (r - b) > 32 && (g - b) > 18 && (r - g) < 75;
const isSilverPx = (r, g, b) => (r + g + b) > 115 && Math.abs(r - g) < 26 && Math.abs(g - b) < 26;

// ============================================================================
// 5 TAILOR-MADE SIGNATURE PIXEL-ART ANIMATIONS (12 FRAMES EACH)
// ============================================================================

// 1. Goutte Rubis Vivante — Vampire heartbeat pulse + living falling droplet + specular glide
function animateRubyDrop(base, size, f, total) {
  const p = f / total;
  // Realistic two-pulse vampire heartbeat ("lub-dub")
  const beat1 = Math.exp(-Math.pow((p - 0.16) / 0.085, 2));
  const beat2 = 0.62 * Math.exp(-Math.pow((p - 0.34) / 0.075, 2));
  const pulse = clamp(beat1 + beat2, 0, 1);

  const sx = 1.0 + pulse * 0.055;
  const sy = 1.0 - pulse * 0.025 + Math.sin(p * Math.PI * 2) * 0.015;
  const shiftY = -Math.round(pulse * 0.8);
  const out = nearestTransform(base, size, sx, sy, 0, shiftY, 32, 30);

  // Inner heartbeat crimson fire + smooth diagonal glossy specular glide
  const gleamDiag = 8 + p * 54;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];
      if (isCrimsonPx(r, g, b)) {
        // Heartbeat radial glow from center of drop
        const distC = Math.hypot(x - 32, y - 33);
        const coreK = Math.max(0, 1 - distC / 16) * pulse;
        r = clamp(r + coreK * 46, 0, 255);
        g = clamp(g + coreK * 22, 0, 255);
        b = clamp(b + coreK * 28, 0, 255);

        // Smooth curved diagonal liquid sheen across the ruby surface
        const diag = x * 0.72 + y * 0.92 - 14;
        const dd = Math.abs(diag - gleamDiag);
        if (dd < 4.8) {
          const k = Math.pow(1 - dd / 4.8, 2) * 0.42;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (232 - g) * k, 0, 255);
          b = clamp(b + (242 - b) * k, 0, 255);
        }
      } else if (isGoldPx(r, g, b) || isSilverPx(r, g, b)) {
        // Subtle metallic glint across filigree cap
        const capGlint = Math.max(0, Math.sin(p * Math.PI * 2 + x * 0.25)) * 0.28;
        r = clamp(r + (255 - r) * capGlint, 0, 255);
        g = clamp(g + (244 - g) * capGlint, 0, 255);
        b = clamp(b + (210 - b) * capGlint, 0, 255);
      }
      out[i] = Math.round(r); out[i + 1] = Math.round(g); out[i + 2] = Math.round(b);
    }
  }

  // Living droplet swelling at the bottom rim, detaching, falling smoothly, and reforming
  const bottomY = 50;
  if (p < 0.28) {
    // Swelling bead hanging from bottom tip
    const t = p / 0.28;
    drawDroplet(out, size, 32, bottomY + t * 2.2, 1.3 + t * 1.1, 1.2 + t * 1.3, 0.98);
  } else if (p < 0.85) {
    // Detached drop accelerating cleanly downward
    const t = (p - 0.28) / 0.57;
    const dropY = bottomY + 2.2 + t * t * 9.0;
    const fade = t > 0.78 ? (1 - (t - 0.78) / 0.22) : 1.0;
    drawDroplet(out, size, 32, dropY, 2.2 - t * 0.35, 2.4 + t * 0.25, fade);
  }

  // Delicate ruby & gold micro-sparkles
  const curve = [0, 1, 2, 3, 2, 1, 0, 0, 0, 0, 0, 0];
  drawPixelStar(out, size, 17, 23, curve[(f + 1) % total], 'ruby');
  drawPixelStar(out, size, 47, 16, curve[(f + 5) % total], 'gold');
  drawPixelStar(out, size, 46, 44, curve[(f + 9) % total], 'ruby');
  return out;
}

// 2. Fiole d'Élixir Gothique — Living sloshing blood + rising bubbles + diagonal glass glint
function animateGothicVial(base, size, f, total) {
  const p = f / total;
  const out = new Uint8Array(base);
  const breathe = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);

  // 1. Sloshing surface + inner elixir glow + glass diagonal sweep
  const glassSweep = 10 + p * 56;
  const goldSweep = 56 - p * 56;

  // Compute subtle horizontal wave shift on the crimson meniscus row (around y=31..39)
  const temp = new Uint8Array(out);
  for (let y = 26; y <= 41; y++) {
    for (let x = 14; x <= 50; x++) {
      const i = (y * size + x) * 4;
      if (temp[i + 3] === 0) continue;
      const r = temp[i], g = temp[i + 1], b = temp[i + 2];
      // Only ripple the dark glass / crimson boundary inside the flask
      const isGlassOrBlood = isCrimsonPx(r, g, b) || (b >= r && r > 22 && r < 95 && g < 105);
      if (!isGlassOrBlood) continue;
      const wave = Math.round(Math.sin(p * Math.PI * 2 + x * 0.26) * 1.15);
      const sy = clamp(y + wave, 26, 46);
      const si = (sy * size + x) * 4;
      const sr = temp[si], sg = temp[si + 1], sb = temp[si + 2];
      if (temp[si + 3] > 0 && (isCrimsonPx(sr, sg, sb) || (sb >= sr && sr > 22 && sr < 95 && sg < 105))) {
        out[i] = sr; out[i + 1] = sg; out[i + 2] = sb;
      }
    }
  }

  // 2. Crimson glow & diagonal glass + gold gleam
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];
      if (isCrimsonPx(r, g, b)) {
        const glow = (breathe - 0.5) * 24;
        r = clamp(r + glow * 1.1, 0, 255);
        g = clamp(g + glow * 0.35, 0, 255);
        b = clamp(b + glow * 0.45, 0, 255);
      } else if (isGoldPx(r, g, b)) {
        const d = Math.abs((x * 0.8 + y * 0.8) - goldSweep);
        if (d < 4.5) {
          const k = Math.pow(1 - d / 4.5, 2) * 0.55;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (246 - g) * k, 0, 255);
          b = clamp(b + (205 - b) * k, 0, 255);
        }
      }
      // Crisp diagonal glass shine across bulb
      if (y >= 24 && y <= 50 && x >= 18 && x <= 46) {
        const d = Math.abs((x * 0.9 + y * 0.7) - glassSweep);
        if (d < 3.0 && !(r < 20 && g < 20 && b < 20)) {
          const k = Math.pow(1 - d / 3.0, 2) * 0.32;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (245 - g) * k, 0, 255);
          b = clamp(b + (252 - b) * k, 0, 255);
        }
      }
      out[i] = Math.round(r); out[i + 1] = Math.round(g); out[i + 2] = Math.round(b);
    }
  }

  // 3. Rising glowing ruby bubbles inside the blood chamber (y: 49 -> 34)
  const bubbles = [
    { x: 28, phaseOff: 0.00, ampX: 1.2, rad: 1.4 },
    { x: 36, phaseOff: 0.36, ampX: -1.1, rad: 1.2 },
    { x: 32, phaseOff: 0.68, ampX: 0.9, rad: 1.6 },
  ];
  for (const bb of bubbles) {
    const bp = (p + bb.phaseOff) % 1;
    const by = 49 - bp * 15;
    const bx = bb.x + Math.sin(bp * Math.PI * 2) * bb.ampX;
    if (bp < 0.85) {
      blendPx(out, size, bx, by, 255, 210, 222, 0.95);
      blendPx(out, size, bx + 1, by, 255, 118, 148, 0.80);
      blendPx(out, size, bx, by + 1, 255, 92, 124, 0.75);
      if (bb.rad > 1.4) blendPx(out, size, bx + 1, by + 1, 210, 38, 72, 0.70);
    } else {
      // Tiny surface pop spark at meniscus
      blendPx(out, size, bx - 1, by, 255, 225, 232, 0.85);
      blendPx(out, size, bx + 1, by, 255, 225, 232, 0.85);
      blendPx(out, size, bx, by - 1, 255, 245, 248, 0.90);
    }
  }

  // 4. Twinkling sparkles near the gothic stopper & glass edge
  const curve = [0, 1, 2, 3, 2, 1, 0, 0, 0, 0, 0, 0];
  drawPixelStar(out, size, 48, 17, curve[(f + 2) % total], 'gold');
  drawPixelStar(out, size, 15, 34, curve[(f + 7) % total], 'ruby');
  return out;
}

// 3. Calice de Sang — Rippling blood wave + overflowing drip + golden sweep + rising crimson embers
function animateCrimsonChalice(base, size, f, total) {
  const p = f / total;
  const out = new Uint8Array(base);
  const breathe = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);
  const goldSweep = 8 + p * 60;

  // 1. Subtle shimmer & living wave on the brimming blood + gold metallic sweep on chalice
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];

      if (isCrimsonPx(r, g, b)) {
        // Cresting wave shimmer at top rim (y < 28)
        const waveGlow = y < 28
          ? Math.sin(p * Math.PI * 2 - x * 0.25 + y * 0.18) * 24
          : (breathe - 0.5) * 20;
        r = clamp(r + waveGlow * 1.1, 0, 255);
        g = clamp(g + Math.max(0, waveGlow) * 0.55, 0, 255);
        b = clamp(b + Math.max(0, waveGlow) * 0.65, 0, 255);

        // Stem ruby gem pulsing brightly (around y=36..45, x=28..36)
        if (y >= 35 && y <= 46 && x >= 27 && x <= 37) {
          const gemPulse = Math.pow(0.5 + 0.5 * Math.sin(p * Math.PI * 2 + 1.2), 2);
          r = clamp(r + gemPulse * 48, 0, 255);
          g = clamp(g + gemPulse * 30, 0, 255);
          b = clamp(b + gemPulse * 35, 0, 255);
        }
      } else if (isGoldPx(r, g, b)) {
        const d = Math.abs((x * 0.8 + y * 0.85) - goldSweep);
        if (d < 4.5) {
          const k = Math.pow(1 - d / 4.5, 2) * 0.55;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (248 - g) * k, 0, 255);
          b = clamp(b + (205 - b) * k, 0, 255);
        }
      }
      out[i] = Math.round(r); out[i + 1] = Math.round(g); out[i + 2] = Math.round(b);
    }
  }

  // 2. Overflowing crimson droplet dripping down the right rim (x ~ 37, y: 29 -> 49)
  if (p < 0.78) {
    const t = p / 0.78;
    const dy = 28 + t * t * 19;
    const fade = t > 0.72 ? (1 - (t - 0.72) / 0.28) : 0.96;
    drawDroplet(out, size, 37, dy, 1.5, 2.0, fade);
  }

  // 3. Delicate crimson-gold embers rising softly above the brimming blood
  const embers = [
    { x: 24, off: 0.00 },
    { x: 33, off: 0.35 },
    { x: 42, off: 0.67 },
  ];
  for (const em of embers) {
    const ep = (p + em.off) % 1;
    const ey = 16 - ep * 11;
    const ex = em.x + Math.sin(ep * Math.PI * 2) * 1.4;
    const ea = Math.sin(ep * Math.PI);
    blendPx(out, size, ex, ey, 255, 110, 140, ea * 0.9);
    if (ea > 0.6) blendPx(out, size, ex, ey - 1, 255, 230, 180, ea * 0.7);
  }

  const curve = [0, 1, 2, 3, 2, 1, 0, 0, 0, 0, 0, 0];
  drawPixelStar(out, size, 46, 13, curve[(f + 3) % total], 'gold');
  drawPixelStar(out, size, 16, 22, curve[(f + 8) % total], 'ruby');
  return out;
}

// 4. Goutte de Cristal Facetté — Exact Ruby Crystal Eternal Rose twin: levitation + dual sweeps + stars
function animateCrystalTeardrop(base, size, f, total) {
  const p = f / total;
  const breathe = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);
  const floatY = Math.round(Math.sin(p * Math.PI * 2) * 1.2);
  const out = nearestTransform(base, size, 1.0, 1.0, 0, floatY, 32, 32);

  const sweepPos = -6 + p * 64;
  const silverSweepPos = 60 - p * 60;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];

      if (isCrimsonPx(r, g, b)) {
        // Inner ruby crystal breathing fire
        const fire = (breathe - 0.5) * 20;
        r = clamp(r + fire * 1.15, 0, 255);
        g = clamp(g + fire * 0.35, 0, 255);
        b = clamp(b + fire * 0.52, 0, 255);

        // Crisp diagonal prismatic facet gleam sweep
        const diag = (x * 0.88 + y * 0.92) - 18;
        const dist = Math.abs(diag - sweepPos);
        if (dist < 4.5) {
          const t = 1 - dist / 4.5;
          const k = t * t * 0.68;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (232 - g) * k * 0.90, 0, 255);
          b = clamp(b + (244 - b) * k * 0.95, 0, 255);
        }
      } else if (isSilverPx(r, g, b)) {
        // Counter-sweeping antique silver filigree shimmer
        const diag = x * 0.7 + y * 0.85;
        const dist = Math.abs(diag - silverSweepPos);
        if (dist < 4.8) {
          const t = 1 - dist / 4.8;
          const k = t * t * 0.48;
          r = clamp(r + (250 - r) * k, 0, 255);
          g = clamp(g + (246 - g) * k, 0, 255);
          b = clamp(b + (234 - b) * k, 0, 255);
        }
      }
      out[i] = Math.round(r); out[i + 1] = Math.round(g); out[i + 2] = Math.round(b);
    }
  }

  // Staggered twinkling eternal pixel-art stars (gold around + ruby glints on facet vertices)
  const sparkles = [
    { x: 50, y: 12, off: 0, tint: 'gold' },
    { x: 13, y: 26, off: 3, tint: 'gold' },
    { x: 52, y: 38, off: 6, tint: 'gold' },
    { x: 16, y: 10, off: 9, tint: 'gold' },
    { x: 31, y: 13, off: 2, tint: 'ruby' },
    { x: 24, y: 27, off: 5, tint: 'ruby' },
    { x: 40, y: 24, off: 10, tint: 'ruby' },
  ];
  const curve = [1, 2, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0];
  for (const sp of sparkles) {
    drawPixelStar(out, size, sp.x, sp.y + floatY, curve[(f + sp.off) % total], sp.tint);
  }
  return out;
}

// 5. Orbe de Sang & Ailes — Living bat-wing flap + levitating fiery scarlet core + rising embers
function animateVampiricOrb(base, size, f, total) {
  const p = f / total;
  const flap = Math.sin(p * Math.PI * 2); // -1 .. +1
  const orbBob = Math.round(-flap * 1.1); // orb rises slightly as wings push down!
  const out = new Uint8Array(size * size * 4);

  // Split rendering: wings stay smoothly anchored to orb and flap outward with zero seam
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const si = (y * size + x) * 4;
      if (base[si + 3] === 0) continue;
      const r = base[si], g = base[si + 1], b = base[si + 2];
      const dx = Math.abs(x - 32);
      const isCoreOrb = dx <= 12 || isCrimsonPx(r, g, b) || isGoldPx(r, g, b);

      let dy;
      if (isCoreOrb) {
        dy = orbBob;
      } else {
        // Smooth transition from orbBob at the wing root (dx=12) to full flap at the wingtips (dx=26)
        const wingT = clamp((dx - 12) / 14, 0, 1);
        const targetWingDy = flap * 2.2 * wingT;
        dy = Math.round(orbBob * (1 - wingT) + targetWingDy);
      }

      const ny = y + dy;
      if (ny < 0 || ny >= size) continue;
      const di = (ny * size + x) * 4;
      // Let core orb win over wing edges if overlapping
      if (out[di + 3] === 0 || isCoreOrb) {
        out[di] = r; out[di + 1] = g; out[di + 2] = b; out[di + 3] = base[si + 3];
      }
    }
  }

  // Intense pulsing scarlet flame core + upward rising crimson energy wave
  const corePulse = 0.5 + 0.5 * Math.sin(p * Math.PI * 2 + 0.6);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];

      if (isCrimsonPx(r, g, b) || (r > 210 && g > 140 && b > 150)) {
        const flameWave = Math.sin(p * Math.PI * 2 + y * 0.28) * 0.5 + 0.5;
        const distC = Math.hypot(x - 32, y - (35 + orbBob));
        const innerK = Math.max(0, 1 - distC / 14);
        const boost = (corePulse * 28 + flameWave * 18) * (0.4 + innerK * 0.9);
        r = clamp(r + boost * 1.1, 0, 255);
        g = clamp(g + boost * 0.55, 0, 255);
        b = clamp(b + boost * 0.65, 0, 255);
      } else if (isGoldPx(r, g, b)) {
        const gGlow = corePulse * 26;
        r = clamp(r + gGlow, 0, 255);
        g = clamp(g + gGlow * 0.85, 0, 255);
        b = clamp(b + gGlow * 0.4, 0, 255);
      }
      out[i] = Math.round(r); out[i + 1] = Math.round(g); out[i + 2] = Math.round(b);
    }
  }

  // Rising scarlet sparks drifting up past the wings
  const sparks = [
    { x: 20, off: 0.00 },
    { x: 44, off: 0.28 },
    { x: 27, off: 0.56 },
    { x: 38, off: 0.80 },
  ];
  for (const sp of sparks) {
    const ep = (p + sp.off) % 1;
    const ey = 46 - ep * 34;
    const ex = sp.x + Math.sin(ep * Math.PI * 2) * 1.6;
    const ea = Math.sin(ep * Math.PI);
    blendPx(out, size, ex, ey, 255, 86, 118, ea * 0.95);
    if (ea > 0.55) blendPx(out, size, ex, ey - 1, 255, 224, 232, ea * 0.85);
  }
  return out;
}

// ============================================================================
// PRESENTATION COMPOSITOR (INDIVIDUAL GIF + 5-IN-1 COMPARE GIF + VERIFY SHEET)
// ============================================================================
const PIXEL_DIGITS = {
  '0': ['111', '101', '101', '101', '111'],
  '1': ['010', '110', '010', '010', '111'],
  '2': ['111', '001', '111', '100', '111'],
  '3': ['111', '001', '111', '001', '111'],
  '4': ['101', '101', '111', '001', '001'],
  '5': ['111', '100', '111', '001', '111'],
  '6': ['111', '100', '111', '101', '111'],
  '7': ['111', '001', '010', '010', '010'],
  '8': ['111', '101', '111', '101', '111'],
  '9': ['111', '101', '111', '001', '111'],
};

function drawPixelText(dst, dw, dh, text, x0, y0, scale, rgb) {
  let cx = x0;
  for (const ch of text) {
    const g = PIXEL_DIGITS[ch];
    if (!g) { cx += scale * 2; continue; }
    for (let gy = 0; gy < 5; gy++) {
      for (let gx = 0; gx < 3; gx++) {
        if (g[gy][gx] !== '1') continue;
        for (let dy = 0; dy < scale; dy++) {
          for (let dx = 0; dx < scale; dx++) {
            const px = cx + gx * scale + dx;
            const py = y0 + gy * scale + dy;
            if (px < 0 || py < 0 || px >= dw || py >= dh) continue;
            const i = (py * dw + px) * 4;
            dst[i] = rgb[0]; dst[i + 1] = rgb[1]; dst[i + 2] = rgb[2]; dst[i + 3] = 255;
          }
        }
      }
    }
    cx += 4 * scale;
  }
}

function fillRect(dst, dw, dh, x0, y0, rw, rh, rgb) {
  for (let y = Math.max(0, y0); y < Math.min(dh, y0 + rh); y++) {
    for (let x = Math.max(0, x0); x < Math.min(dw, x0 + rw); x++) {
      const i = (y * dw + x) * 4;
      dst[i] = rgb[0]; dst[i + 1] = rgb[1]; dst[i + 2] = rgb[2]; dst[i + 3] = 255;
    }
  }
}

function drawRadialAura(dst, dw, dh, cx, cy, radius, rgb, strength) {
  const x0 = Math.max(0, Math.floor(cx - radius));
  const x1 = Math.min(dw - 1, Math.ceil(cx + radius));
  const y0 = Math.max(0, Math.floor(cy - radius));
  const y1 = Math.min(dh - 1, Math.ceil(cy + radius));
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) {
      const d = Math.hypot(x - cx, y - cy) / radius;
      if (d >= 1) continue;
      const a = Math.pow(1 - d, 2.2) * strength;
      const i = (y * dw + x) * 4;
      dst[i] = clamp(Math.round(dst[i] + (rgb[0] - dst[i]) * a), 0, 255);
      dst[i + 1] = clamp(Math.round(dst[i + 1] + (rgb[1] - dst[i + 1]) * a), 0, 255);
      dst[i + 2] = clamp(Math.round(dst[i + 2] + (rgb[2] - dst[i + 2]) * a), 0, 255);
    }
  }
}

function compositeScaledNearest(dst, dw, dh, src, sw, sh, ox, oy, targetW, targetH) {
  for (let y = 0; y < targetH; y++) {
    const sy = Math.min(sh - 1, Math.floor((y * sh) / targetH));
    const dy = oy + y;
    if (dy < 0 || dy >= dh) continue;
    for (let x = 0; x < targetW; x++) {
      const sx = Math.min(sw - 1, Math.floor((x * sw) / targetW));
      const dx = ox + x;
      if (dx < 0 || dx >= dw) continue;
      const si = (sy * sw + sx) * 4;
      const sa = src[si + 3] / 255;
      if (sa <= 0) continue;
      const di = (dy * dw + dx) * 4;
      dst[di] = Math.round(dst[di] * (1 - sa) + src[si] * sa);
      dst[di + 1] = Math.round(dst[di + 1] * (1 - sa) + src[si + 1] * sa);
      dst[di + 2] = Math.round(dst[di + 2] * (1 - sa) + src[si + 2] * sa);
      dst[di + 3] = 255;
    }
  }
}

function buildIndividualGifFrames(frames, auraRgb) {
  const scale = 4; // 64 * 4 = 256x256 crisp pixel art
  const w = ICON_SIZE * scale;
  const h = ICON_SIZE * scale;
  const outFrames = [];
  for (let f = 0; f < frames.length; f++) {
    const p = f / frames.length;
    const pulse = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);
    const buf = new Uint8Array(w * h * 4);
    fillRect(buf, w, h, 0, 0, w, h, BG);
    drawRadialAura(buf, w, h, w * 0.5, h * 0.5, w * (0.42 + pulse * 0.05), auraRgb, 0.22 + pulse * 0.14);
    compositeScaledNearest(buf, w, h, frames[f], ICON_SIZE, ICON_SIZE, 0, 0, w, h);
    outFrames.push(buf);
  }
  return { w, h, frames: outFrames };
}

function buildCompareGifFrames(allPropFrames) {
  // 5 gothic cards side-by-side: each card 176x224 (160x160 hero + HUD 28x28 mini bar below!)
  const cardW = 176;
  const cardH = 228;
  const gap = 12;
  const margin = 14;
  const w = margin * 2 + 5 * cardW + 4 * gap;
  const h = margin * 2 + cardH;

  const outFrames = [];
  for (let f = 0; f < FRAME_COUNT; f++) {
    const p = f / FRAME_COUNT;
    const pulse = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);
    const buf = new Uint8Array(w * h * 4);
    fillRect(buf, w, h, 0, 0, w, h, [11, 7, 15]);

    for (let idx = 0; idx < PROPOSALS.length; idx++) {
      const prop = PROPOSALS[idx];
      const cx0 = margin + idx * (cardW + gap);
      const cy0 = margin;

      // Card border (antique dark gold) + obsidian interior
      fillRect(buf, w, h, cx0, cy0, cardW, cardH, [94, 68, 44]);
      fillRect(buf, w, h, cx0 + 2, cy0 + 2, cardW - 4, cardH - 4, [20, 12, 24]);

      // Subtle breathing ruby aura behind hero icon
      drawRadialAura(buf, w, h, cx0 + cardW * 0.5, cy0 + 88, 72 + pulse * 6, prop.auraRgb, 0.22 + pulse * 0.12);

      // Hero animated icon (160x160 = 2.5x? Better: 128x128 exact 2x nearest-neighbor for ultra-crisp pixels!)
      compositeScaledNearest(buf, w, h, allPropFrames[idx][f], ICON_SIZE, ICON_SIZE, cx0 + 24, cy0 + 24, 128, 128);

      // Crisp antique-gold number badge (1..5) at top-left
      fillRect(buf, w, h, cx0 + 8, cy0 + 8, 22, 24, [42, 16, 28]);
      drawPixelText(buf, w, h, String(prop.num), cx0 + 14, cy0 + 12, 3, [246, 214, 130]);

      // Real HUD-scale preview strip at bottom of card (mini 26x26 icon + "120" mock counter)
      const pillX = cx0 + 18;
      const pillY = cy0 + 174;
      const pillW = cardW - 36;
      const pillH = 38;
      fillRect(buf, w, h, pillX, pillY, pillW, pillH, [78, 42, 52]);
      fillRect(buf, w, h, pillX + 2, pillY + 2, pillW - 4, pillH - 4, [28, 14, 24]);
      drawRadialAura(buf, w, h, pillX + 22, pillY + 19, 17, prop.auraRgb, 0.22 + pulse * 0.10);
      compositeScaledNearest(buf, w, h, allPropFrames[idx][f], ICON_SIZE, ICON_SIZE, pillX + 8, pillY + 5, 28, 28);
      drawPixelText(buf, w, h, '240', pillX + 46, pillY + 11, 3, [248, 232, 236]);
    }
    outFrames.push(buf);
  }
  return { w, h, frames: outFrames };
}

function buildVerifySheet(allPropFrames) {
  // 5 rows (proposals 1..5) x 4 columns (frames 0, 3, 6, 9) at 2x scale
  const sampleIdx = [0, 3, 6, 9];
  const cell = ICON_SIZE * 2;
  const pad = 10;
  const sw = sampleIdx.length * (cell + pad) + pad;
  const sh = PROPOSALS.length * (cell + pad) + pad;
  const sheet = new Uint8Array(sw * sh * 4);
  fillRect(sheet, sw, sh, 0, 0, sw, sh, BG);

  for (let r = 0; r < PROPOSALS.length; r++) {
    for (let c = 0; c < sampleIdx.length; c++) {
      const ox = pad + c * (cell + pad);
      const oy = pad + r * (cell + pad);
      compositeScaledNearest(sheet, sw, sh, allPropFrames[r][sampleIdx[c]], ICON_SIZE, ICON_SIZE, ox, oy, cell, cell);
    }
  }
  return { w: sw, h: sh, rgba: sheet };
}

// ============================================================================
// MAIN
// ============================================================================
function main() {
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const allPropFrames = [];

  for (const prop of PROPOSALS) {
    if (!fs.existsSync(prop.srcJpg)) {
      throw new Error(`Missing source image: ${prop.srcJpg}`);
    }
    // 1. Save clean high-res PNG proposal in DesignProposals/BloodCurrency/
    const outPng = path.join(OUT_DIR, `${prop.id}.png`);
    execFileSync('/usr/bin/sips', ['-s', 'format', 'png', prop.srcJpg, '--out', outPng], { stdio: 'ignore' });

    // 2. Convert to BMP temporarily to read raw RGB pixels
    const tmpBmp = `/tmp/cc_${prop.id}.bmp`;
    execFileSync('/usr/bin/sips', ['-s', 'format', 'bmp', prop.srcJpg, '--out', tmpBmp], { stdio: 'ignore' });
    const { w, h, rgba } = readBmpAny(tmpBmp);
    fs.unlinkSync(tmpBmp);

    // 3. Extract crisp 64x64 transparent pixel-art base
    const bg = [rgba[0], rgba[1], rgba[2]];
    const mask = extractMainComponentMask(w, h, rgba, bg);
    const baseIcon = downsampleToIcon(w, h, rgba, mask, ICON_SIZE, prop.pad, prop.offsetY);

    // 4. Generate 12 animation frames
    const frames = [];
    for (let f = 0; f < FRAME_COUNT; f++) {
      frames.push(prop.animate(baseIcon, ICON_SIZE, f, FRAME_COUNT));
    }
    allPropFrames.push(frames);

    // 5. Write individual animated GIF (both to DesignProposals/BloodCurrency/ and Artifact dir)
    const indiv = buildIndividualGifFrames(frames, prop.auraRgb);
    const gifWorkspace = path.join(OUT_DIR, `${prop.id}.gif`);
    const gifArtifact = path.join(ARTIFACT_DIR, `${prop.id}.gif`);
    writeGif(gifWorkspace, indiv.w, indiv.h, indiv.frames, 9); // 90ms/frame (~11.1 fps)
    fs.copyFileSync(gifWorkspace, gifArtifact);
    console.log(`Generated ${prop.id}.gif (${indiv.w}x${indiv.h}, ${FRAME_COUNT} frames)`);
  }

  // 6. Write 5-in-1 animated comparison GIF
  const compare = buildCompareGifFrames(allPropFrames);
  const cmpWorkspace = path.join(OUT_DIR, 'blood_all_5_compare.gif');
  const cmpArtifact = path.join(ARTIFACT_DIR, 'blood_all_5_compare.gif');
  writeGif(cmpWorkspace, compare.w, compare.h, compare.frames, 9);
  fs.copyFileSync(cmpWorkspace, cmpArtifact);
  console.log(`Generated blood_all_5_compare.gif (${compare.w}x${compare.h}, ${FRAME_COUNT} frames)`);

  // 7. Write static verification sheet PNG (frames 0, 3, 6, 9 for all 5)
  const sheet = buildVerifySheet(allPropFrames);
  writePng(path.join(OUT_DIR, 'blood_verify_sheet.png'), sheet.w, sheet.h, sheet.rgba);
  console.log(`Generated blood_verify_sheet.png (${sheet.w}x${sheet.h})`);
}

main();
