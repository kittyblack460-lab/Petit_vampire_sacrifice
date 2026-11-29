#!/usr/bin/env node
// Crimson Campus — "Petit Vampires" Landing Screen Exact Layer Extractor
// Zero external dependencies (Node.js built-in fs, path, zlib).
// Reads ref.bmp (1024x571, topDown=true, art y=0..549) and produces pixel-exact
// layered RGBA PNG assets under Assets/Resources/GothicArt/Landing/ plus
// landing_metrics.json and verification previews in scratch/.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';
import {
  extractButtons,
  extractCharacters,
  extractHeart,
  createBatFrames,
  createBloodDrop,
  renderPreviews,
} from './landing_extractor_sprites.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'Landing');
const CHAR_DIR = path.join(OUT_DIR, 'Characters');
const SCRATCH_DIR = '/Users/maxime/.gemini/antigravity/brain/2783a181-3b99-4004-86bb-2187943c3644/scratch';
const REF_BMP = path.join(SCRATCH_DIR, 'ref.bmp');

const W = 1024;
const H = 550;

// ============================================================================
// PURE-JS PNG ENCODER (RGBA8) & BMP READER
// ============================================================================
const CRC_TABLE = new Uint32Array(256);
for (let n = 0; n < 256; n++) {
  let c = n;
  for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
  CRC_TABLE[n] = c >>> 0;
}
function crc32(buf) {
  let c = 0xffffffff;
  for (let i = 0; i < buf.length; i++) c = CRC_TABLE[(c ^ buf[i]) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
function pngChunk(type, data) {
  const typeBuf = Buffer.from(type, 'ascii');
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length, 0);
  const crcInput = Buffer.concat([typeBuf, data]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(crcInput), 0);
  return Buffer.concat([len, typeBuf, data, crc]);
}
function encodePng(w, h, rgba) {
  const sig = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0);
  ihdr.writeUInt32BE(h, 4);
  ihdr[8] = 8;
  ihdr[9] = 6;
  const stride = w * 4;
  const raw = Buffer.alloc((stride + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (stride + 1)] = 0;
    raw.set(rgba.subarray(y * stride, y * stride + stride), y * (stride + 1) + 1);
  }
  const idat = zlib.deflateSync(raw, { level: 9 });
  return Buffer.concat([sig, pngChunk('IHDR', ihdr), pngChunk('IDAT', idat), pngChunk('IEND', Buffer.alloc(0))]);
}
function writePng(filePath, w, h, rgba) {
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, encodePng(w, h, rgba));
}

function readRefBmp(filePath) {
  const buf = fs.readFileSync(filePath);
  const dataOff = buf.readUInt32LE(10);
  const bw = buf.readInt32LE(18);
  const bhRaw = buf.readInt32LE(22);
  const bpp = buf.readUInt16LE(28);
  const topDown = bhRaw < 0;
  const bh = Math.abs(bhRaw);
  if (bw !== W || bh < H || bpp !== 24) {
    throw new Error(`Unexpected BMP format: ${bw}x${bh} ${bpp}bpp`);
  }
  const rowStride = Math.ceil((bw * 3) / 4) * 4;
  const rgba = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) {
    const sy = topDown ? y : (bh - 1 - y);
    for (let x = 0; x < W; x++) {
      const si = dataOff + sy * rowStride + x * 3;
      const di = (y * W + x) * 4;
      rgba[di] = buf[si + 2];
      rgba[di + 1] = buf[si + 1];
      rgba[di + 2] = buf[si];
      rgba[di + 3] = 255;
    }
  }
  return rgba;
}

// ============================================================================
// PIXEL UTILITIES
// ============================================================================
const idx = (x, y, w = W) => (y * w + x) * 4;
const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);
const lumOf = (r, g, b) => 0.299 * r + 0.587 * g + 0.114 * b;
function getRgb(img, x, y, w = W) {
  const i = idx(clamp(x, 0, w - 1), clamp(y, 0, H - 1), w);
  return [img[i], img[i + 1], img[i + 2]];
}
function setRgba(img, x, y, r, g, b, a = 255, w = W) {
  const i = idx(x, y, w);
  img[i] = r; img[i + 1] = g; img[i + 2] = b; img[i + 3] = a;
}
function copyPx(dst, dx, dy, src, sx, sy, w = W) {
  const si = idx(sx, sy, w);
  const di = idx(dx, dy, w);
  dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = src[si + 3];
}
function colorDiff(imgA, xA, yA, imgB, xB, yB) {
  const ia = idx(xA, yA), ib = idx(xB, yB);
  return Math.abs(imgA[ia] - imgB[ib]) + Math.abs(imgA[ia + 1] - imgB[ib + 1]) + Math.abs(imgA[ia + 2] - imgB[ib + 2]);
}
function isPurpleSkyPixel(r, g, b) {
  const l = lumOf(r, g, b);
  if (l < 16) return false;
  const isMoon = r > 125 && g > 120 && b > 150 && (b - r) >= 12 && (b - g) >= 16;
  const isPurple = (b - g) >= 14 && (b - r) >= 6 && r < 145 && g < 120;
  const isDarkSky = r < 52 && g < 42 && b >= 34 && (b - g) >= 10 && (b - r) >= 4;
  return isMoon || isPurple || isDarkSky;
}

function floodFillExterior(cw, ch, isBgFn, seeds) {
  const ext = new Uint8Array(cw * ch);
  const qx = new Int32Array(cw * ch);
  const qy = new Int32Array(cw * ch);
  let head = 0, tail = 0;
  const push = (x, y) => {
    if (x < 0 || y < 0 || x >= cw || y >= ch) return;
    const p = y * cw + x;
    if (ext[p] || !isBgFn(x, y)) return;
    ext[p] = 1; qx[tail] = x; qy[tail] = y; tail++;
  };
  for (const [sx, sy] of seeds) push(sx, sy);
  while (head < tail) {
    const x = qx[head], y = qy[head]; head++;
    push(x - 1, y); push(x + 1, y); push(x, y - 1); push(x, y + 1);
  }
  return ext;
}

function cropMasked(ref, mask, x0, y0, cw, ch) {
  let minX = cw, minY = ch, maxX = -1, maxY = -1;
  for (let y = 0; y < ch; y++) {
    for (let x = 0; x < cw; x++) {
      if (mask[y * cw + x]) {
        if (x < minX) minX = x; if (x > maxX) maxX = x;
        if (y < minY) minY = y; if (y > maxY) maxY = y;
      }
    }
  }
  const tw = maxX - minX + 1, th = maxY - minY + 1;
  const out = new Uint8Array(tw * th * 4);
  for (let y = 0; y < th; y++) {
    for (let x = 0; x < tw; x++) {
      if (mask[(minY + y) * cw + (minX + x)]) {
        const si = idx(x0 + minX + x, y0 + minY + y);
        const di = (y * tw + x) * 4;
        out[di] = ref[si]; out[di + 1] = ref[si + 1]; out[di + 2] = ref[si + 2]; out[di + 3] = 255;
      }
    }
  }
  return { rgba: out, rect: { x: x0 + minX, y: y0 + minY, w: tw, h: th } };
}

function alphaComposite(dst, dstW, dstH, src, srcW, srcH, ox, oy) {
  for (let y = 0; y < srcH; y++) {
    const dy = oy + y;
    if (dy < 0 || dy >= dstH) continue;
    for (let x = 0; x < srcW; x++) {
      const dx = ox + x;
      if (dx < 0 || dx >= dstW) continue;
      const si = (y * srcW + x) * 4;
      const a = src[si + 3];
      if (a === 0) continue;
      const di = (dy * dstW + dx) * 4;
      if (a === 255) {
        dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = 255;
      } else {
        const k = a / 255;
        dst[di] = Math.round(src[si] * k + dst[di] * (1 - k));
        dst[di + 1] = Math.round(src[si + 1] * k + dst[di + 1] * (1 - k));
        dst[di + 2] = Math.round(src[si + 2] * k + dst[di + 2] * (1 - k));
        dst[di + 3] = 255;
      }
    }
  }
}

// ============================================================================
// 1. EXTRACT TITLE CREST & RECORD BLOOD DRIP ANCHORS
// ============================================================================
function extractTitleCrest(ref) {
  const x0 = 54, y0 = 22, cw = 556, ch = 180;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }

  const isBg = (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const [r, g, b] = getRgb(ref, gx, gy);
    if (isPurpleSkyPixel(r, g, b)) return true;
    if (gy >= 158 && (gx < 212 || gx > 455) && b >= r - 2 && b >= g) return true;
    if (gy < 58 && (gx < 210 || gx > 445) && b > r && b > g) return true;
    if (gy >= 170 && gx > 295 && gx < 322 && r < 40 && g < 35 && b < 62 && b > g + 6) return true;
    return false;
  };

  const ext = floodFillExterior(cw, ch, isBg, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;

  // Punch enclosed purple-sky/moon holes inside the bat-wing filigree & bottom scrollwork
  const holeCand = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      if (!mask[ly * cw + lx]) continue;
      if (gy >= 70 && gy <= 141 && gx >= 82 && gx <= 576) continue;
      const [r, g, b] = getRgb(ref, gx, gy);
      if (isPurpleSkyPixel(r, g, b)) holeCand[ly * cw + lx] = 1;
    }
  }
  const vis = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) {
    if (!holeCand[i] || vis[i]) continue;
    const comp = [i]; vis[i] = 1;
    for (let q = 0; q < comp.length; q++) {
      const p = comp[q], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (holeCand[np] && !vis[np]) { vis[np] = 1; comp.push(np); }
      }
    }
    if (comp.length >= 4) for (const p of comp) mask[p] = 0;
  }

  // Keep only the single largest connected component (main crest)
  const compId = new Int32Array(cw * ch).fill(-1);
  let bestComp = -1, bestSize = 0, cid = 0;
  for (let i = 0; i < cw * ch; i++) {
    if (!mask[i] || compId[i] !== -1) continue;
    const q = [i]; compId[i] = cid;
    for (let k = 0; k < q.length; k++) {
      const p = q[k], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (mask[np] && compId[np] === -1) { compId[np] = cid; q.push(np); }
      }
    }
    if (q.length > bestSize) { bestSize = q.length; bestComp = cid; }
    cid++;
  }
  for (let i = 0; i < cw * ch; i++) if (compId[i] !== bestComp) mask[i] = 0;

  // Trim 1px outer bluish-purple sky spill
  const trimMask = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) {
    for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
      const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
      if ((b - g) >= 12 && (b - r) >= 8 && lumOf(r, g, b) > 35) trimMask[p] = 0;
    }
  }

  const cropped = cropMasked(ref, trimMask, x0, y0, cw, ch);

  const letterRanges = [
    ['P',  96, 138, 156], ['t1', 182, 200, 137], ['t2', 228, 246, 137], ['V',  276, 306, 137],
    ['m', 376, 396, 137], ['p',  416, 444, 156], ['r',  475, 496, 137], ['s',  542, 566, 137],
  ];
  const dripAnchors = [];
  for (const [letter, lx0, lx1, maxY] of letterRanges) {
    let bestX = Math.round((lx0 + lx1) / 2), bestY = 124;
    for (let gx = lx0; gx <= lx1; gx++) {
      for (let gy = 95; gy <= maxY; gy++) {
        const [r, g, b] = getRgb(ref, gx, gy);
        if (r > 52 && (r - g) > 28 && (r - b) > 20 && gy > bestY) { bestY = gy; bestX = gx; }
      }
    }
    dripAnchors.push({ letter, x: bestX, y: bestY + 2 });
  }

  const fullMask = new Uint8Array(W * H);
  for (let ly = 0; ly < ch; ly++) for (let lx = 0; lx < cw; lx++) {
    if (trimMask[ly * cw + lx]) fullMask[(y0 + ly) * W + (x0 + lx)] = 1;
  }
  return { ...cropped, dripAnchors, fullMask };
}

// ============================================================================
// 2. EXTRACT COFFIN PANEL (SYMMETRY-CONSTRAINED OUTLINE TRACE)
// ============================================================================
function extractCoffinPanel(ref) {
  const x0 = 618, y0 = 20, cw = 364, ch = 516;
  function coffinHalfWidth(gy) {
    if (gy < 24) return 0;
    if (gy < 34) return 68;
    if (gy < 54) return 112;
    if (gy < 120) return 108 + (gy - 54) * 0.72;
    if (gy < 196) return 176;
    if (gy < 216) return 172 - (gy - 196) * 0.55;
    if (gy < 476) return 160 - (gy - 216) * 0.245;
    if (gy < 528) return 106;
    return 0;
  }

  const isBg = (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const hw = coffinHalfWidth(gy);
    if (hw <= 0 || Math.abs(gx - 800) > hw) return true;
    const [r, g, b] = getRgb(ref, gx, gy);
    if (isPurpleSkyPixel(r, g, b)) return true;
    if (gy >= 218 && gy <= 474 && (Math.abs(gx - 800) - (158 - (gy - 218) * 0.254)) > 5) return true;
    if (gy >= 527) return true;
    if (gy >= 475 && gy <= 526 && Math.abs(gx - 800) > (100 - Math.max(0, gy - 510) * 0.5) && lumOf(r, g, b) < 55) return true;
    return false;
  };

  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }

  const ext = floodFillExterior(cw, ch, isBg, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;

  const compId = new Int32Array(cw * ch).fill(-1);
  let bestComp = -1, bestSize = 0, cid = 0;
  for (let i = 0; i < cw * ch; i++) {
    if (!mask[i] || compId[i] !== -1) continue;
    const q = [i]; compId[i] = cid;
    for (let k = 0; k < q.length; k++) {
      const p = q[k], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (mask[np] && compId[np] === -1) { compId[np] = cid; q.push(np); }
      }
    }
    if (q.length > bestSize) { bestSize = q.length; bestComp = cid; }
    cid++;
  }
  for (let i = 0; i < cw * ch; i++) if (compId[i] !== bestComp) mask[i] = 0;

  const cleaned = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) {
    for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
      const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
      if ((b - g) >= 12 && (b - r) >= 8 && lumOf(r, g, b) > 30) cleaned[p] = 0;
    }
  }

  const cropped = cropMasked(ref, cleaned, x0, y0, cw, ch);
  const fullMask = new Uint8Array(W * H);
  for (let ly = 0; ly < ch; ly++) for (let lx = 0; lx < cw; lx++) {
    if (cleaned[ly * cw + lx]) fullMask[(y0 + ly) * W + (x0 + lx)] = 1;
  }
  return { ...cropped, fullMask };
}

// ============================================================================
// 3. EXTRACT OUTER GOTHIC BORDER FRAME (1024x550 RGBA)
// ============================================================================
function extractBorderFrame(ref, coffinFullMask, titleFullMask) {
  const borderMask = new Uint8Array(W * H);

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      if (x <= 20 || x >= W - 21 || y <= 13 || y >= H - 14) borderMask[y * W + x] = 1;
    }
  }

  function addOrnamentRegion(rx0, ry0, rx1, ry1, isBgFn) {
    const rw = rx1 - rx0 + 1, rh = ry1 - ry0 + 1;
    const seeds = [];
    if (rx0 > 0) for (let y = 0; y < rh; y++) seeds.push([0, y]);
    if (rx1 < W - 1) for (let y = 0; y < rh; y++) seeds.push([rw - 1, y]);
    if (ry0 > 0) for (let x = 0; x < rw; x++) seeds.push([x, 0]);
    if (ry1 < H - 1) for (let x = 0; x < rw; x++) seeds.push([x, rh - 1]);
    const ext = floodFillExterior(rw, rh, (lx, ly) => {
      const gx = rx0 + lx, gy = ry0 + ly;
      if (borderMask[gy * W + gx]) return false;
      if (coffinFullMask[gy * W + gx] || titleFullMask[gy * W + gx]) return true;
      return isBgFn(gx, gy);
    }, seeds);
    for (let ly = 0; ly < rh; ly++) for (let lx = 0; lx < rw; lx++) {
      const gx = rx0 + lx, gy = ry0 + ly;
      if (!ext[ly * rw + lx] && !coffinFullMask[gy * W + gx] && !titleFullMask[gy * W + gx]) borderMask[gy * W + gx] = 1;
    }
  }

  const isSkyOrDarkBg = (gx, gy) => {
    const [r, g, b] = getRgb(ref, gx, gy);
    return isPurpleSkyPixel(r, g, b) || (b >= r + 3 && b >= g + 4 && r < 42 && g < 35);
  };

  // Top-Left & Top-Right medallions + crimson thorny corner vines (strictly outside title crest)
  addOrnamentRegion(0, 0, 120, 62, isSkyOrDarkBg);
  addOrnamentRegion(0, 0, 48, 112, isSkyOrDarkBg);
  addOrnamentRegion(W - 121, 0, W - 1, 62, isSkyOrDarkBg);
  addOrnamentRegion(W - 49, 0, W - 1, 112, isSkyOrDarkBg);

  // Top-center, Left-center, Right-center skulls + bat wings
  addOrnamentRegion(440, 0, 584, 38, isSkyOrDarkBg);
  addOrnamentRegion(0, 212, 32, 344, isSkyOrDarkBg);
  addOrnamentRegion(W - 33, 212, W - 1, 344, isSkyOrDarkBg);

  // Bottom-left & Bottom-right Gargoyle Medallions + red corner curls
  for (let y = 472; y < H; y++) {
    for (let x = 0; x < 78; x++) {
      const d = Math.hypot(x - 36, y - 513);
      if (d <= 35.5) borderMask[y * W + x] = 1;
      const [r, g, b] = getRgb(ref, x, y);
      if (d <= 45 && r > 55 && r > g + 22 && r > b + 15) borderMask[y * W + x] = 1;
    }
    for (let x = W - 78; x < W; x++) {
      const d = Math.hypot(x - (W - 37), y - 513);
      if (d <= 35.5) borderMask[y * W + x] = 1;
      const [r, g, b] = getRgb(ref, x, y);
      if (d <= 45 && r > 55 && r > g + 22 && r > b + 15) borderMask[y * W + x] = 1;
    }
  }

  // Bottom-center skull + bat wings
  addOrnamentRegion(442, 510, 582, H - 1, (gx, gy) => {
    const [r, g, b] = getRgb(ref, gx, gy);
    const l = lumOf(r, g, b);
    return (gy < 534 && (b - r) >= 7 && l < 75) || (gy < 522 && l < 52);
  });

  // Keep only pixels connected to outer border rail (zero stray specks!)
  const connected = new Uint8Array(W * H);
  const q = new Int32Array(W * H);
  let head = 0, tail = 0;
  const push = (x, y) => {
    const p = y * W + x;
    if (connected[p] || !borderMask[p]) return;
    connected[p] = 1; q[tail++] = p;
  };
  for (let x = 0; x < W; x++) { push(x, 0); push(x, H - 1); }
  for (let y = 0; y < H; y++) { push(0, y); push(W - 1, y); }
  while (head < tail) {
    const p = q[head++], px = p % W, py = (p / W) | 0;
    if (px > 0) push(px - 1, py);
    if (px < W - 1) push(px + 1, py);
    if (py > 0) push(px, py - 1);
    if (py < H - 1) push(px, py + 1);
  }

  const out = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (connected[y * W + x]) copyPx(out, x, y, ref, x, y);
  }
  return { rgba: out, mask: connected };
}

// ============================================================================
// 4. RECONSTRUCT CLEAN BACKGROUND (landing_bg_clean.png)
// ============================================================================
function buildCleanBackground(ref, titleFullMask, borderMask) {
  const bg = new Uint8Array(ref);

  // --- A. Remove static sky bats (crisp horizontal neighbor copy, zero blur) ---
  for (const box of [{ x0: 82, y0: 168, x1: 158, y1: 252 }, { x0: 397, y0: 216, x1: 492, y1: 298 }]) {
    const bw = box.x1 - box.x0 + 1, bh = box.y1 - box.y0 + 1;
    const batMask = new Uint8Array(bw * bh);
    for (let y = box.y0; y <= box.y1; y++) {
      const rowLums = [];
      for (let x = box.x0; x <= box.x1; x++) rowLums.push(lumOf(...getRgb(bg, x, y)));
      rowLums.sort((a, b) => a - b);
      const refLum = rowLums[Math.floor(rowLums.length * 0.72)];
      for (let x = box.x0; x <= box.x1; x++) {
        const l = lumOf(...getRgb(bg, x, y));
        if (l < refLum - 12 && l < 44) batMask[(y - box.y0) * bw + (x - box.x0)] = 1;
      }
    }
    const dil = new Uint8Array(batMask);
    for (let ly = 1; ly < bh - 1; ly++) for (let lx = 1; lx < bw - 1; lx++) {
      const p = ly * bw + lx;
      if (batMask[p - 1] || batMask[p + 1] || batMask[p - bw] || batMask[p + bw]) dil[p] = 1;
    }
    for (let ly = 0; ly < bh; ly++) {
      const y = box.y0 + ly;
      for (let lx = 0; lx < bw; lx++) {
        if (!dil[ly * bw + lx]) continue;
        const x = box.x0 + lx;
        let sx = x;
        for (let d = 1; d <= 28; d++) {
          const okL = lx - d < 0 || !dil[ly * bw + (lx - d)];
          const okR = lx + d >= bw || !dil[ly * bw + (lx + d)];
          if (okL && okR) { sx = (d & 1) ? (x - d) : (x + d); break; }
          if (okL) { sx = x - d; break; }
          if (okR) { sx = x + d; break; }
        }
        copyPx(bg, x, y, ref, clamp(sx, 0, W - 1), y);
      }
    }
  }

  // --- B. Reconstruct sky/moon behind title crest so floating title never ghosts ---
  const moonCx = 504, moonCy = 117, moonR = 59.5;
  const radialBins = Array.from({ length: 520 }, () => []);
  for (let y = 16; y <= 142; y++) {
    for (let x = 22; x <= 622; x++) {
      if (titleFullMask[y * W + x] || borderMask[y * W + x]) continue;
      const d = Math.round(Math.hypot(x - moonCx, y - moonCy));
      if (d < 59 || d >= 520) continue;
      const [r, g, b] = getRgb(bg, x, y);
      if (b > r + 4 && b > g + 6 && lumOf(r, g, b) < 120) radialBins[d].push([r, g, b]);
    }
  }
  const radialColor = new Array(520);
  let firstPop = -1, lastValid = [42, 34, 68];
  for (let d = 58; d < 520; d++) {
    const arr = radialBins[d];
    if (arr && arr.length >= 3) {
      arr.sort((a, b) => lumOf(...a) - lumOf(...b));
      lastValid = arr[Math.floor(arr.length * 0.45)];
      if (firstPop === -1) firstPop = d;
    }
    radialColor[d] = lastValid;
  }
  if (firstPop > 58) for (let d = 58; d < firstPop; d++) radialColor[d] = radialColor[firstPop];

  const titleInpaint = new Uint8Array(W * H);
  for (let y = 20; y <= 204; y++) for (let x = 52; x <= 612; x++) {
    let hit = false;
    for (let dy = -2; dy <= 2 && !hit; dy++) for (let dx = -2; dx <= 2; dx++) {
      if (titleFullMask[(y + dy) * W + (x + dx)]) { hit = true; break; }
    }
    if (hit && !borderMask[y * W + x]) titleInpaint[y * W + x] = 1;
  }

  const cleanMoonPatch = [];
  for (let y = 58; y <= 174; y++) for (let x = 445; x <= 565; x++) {
    if (!titleInpaint[y * W + x] && Math.hypot(x - moonCx, y - moonCy) <= moonR - 2) {
      const [r, g, b] = getRgb(ref, x, y);
      if (lumOf(r, g, b) > 125) cleanMoonPatch.push({ r, g, b });
    }
  }

  for (let y = 20; y <= 204; y++) {
    for (let x = 52; x <= 612; x++) {
      if (!titleInpaint[y * W + x]) continue;
      const dx = x - moonCx, dy = y - moonCy, dist = Math.hypot(dx, dy);
      if (dist <= moonR) {
        const cands = [
          [Math.round(moonCx + Math.abs(dx)), Math.round(moonCy - Math.abs(dy))],
          [Math.round(moonCx - Math.abs(dx)), Math.round(moonCy + Math.abs(dy))],
          [Math.round(moonCx + dx), Math.round(moonCy - dy)],
          [Math.round(moonCx - dx), Math.round(moonCy + dy)],
          [Math.round(moonCx + dy), Math.round(moonCy - dx)],
          [Math.round(moonCx - dy), Math.round(moonCy + dx)],
        ];
        let copied = false;
        for (const [sx, sy] of cands) {
          if (sx >= 442 && sx <= 568 && sy >= 56 && sy <= 176 && !titleInpaint[sy * W + sx]) {
            const [r, g, b] = getRgb(ref, sx, sy);
            if (lumOf(r, g, b) > 118) { setRgba(bg, x, y, r, g, b, 255); copied = true; break; }
          }
        }
        if (!copied) {
          const tx = 482 + (((x >> 1) * 2) % 44);
          const ty = ((y < moonCy) ? 62 : 154) + (((y >> 1) * 2) % 14);
          const [r, g, b] = getRgb(ref, tx, ty);
          if (lumOf(r, g, b) > 125) setRgba(bg, x, y, r, g, b, 255);
          else {
            const p = cleanMoonPatch[(Math.abs((x >> 1) * 31 + (y >> 1) * 17)) % cleanMoonPatch.length];
            setRgba(bg, x, y, p.r, p.g, p.b, 255);
          }
        }
      } else {
        const c = radialColor[clamp(Math.round(dist), 58, 519)];
        setRgba(bg, x, y, c[0], c[1], c[2], 255);
      }
    }
  }

  // --- C. Reconstruct Fence, Left Gargoyle Pillar, Courtyard, & Cobblestones ---
  // 1) Floating hearts above left fence -> 16px-periodic exact copy (+64px)
  for (let y = 334; y <= 386; y++) for (let x = 48; x <= 102; x++) copyPx(bg, x, y, ref, x + 64, y);

  // 2) Left wrought-iron fence + low stone wall behind students (x=21..231, y=370..448)
  for (let y = 370; y <= 448; y++) {
    for (let x = 21; x <= 231; x++) {
      if (y <= 411) {
        const cycleIdx = ((x >> 4) * 3 + 1) % 3;
        copyPx(bg, x, y, ref, 592 + cycleIdx * 16 + (x & 15), y);
      } else {
        const blk = Math.floor((x - 21) / 36), loc = (x - 21) % 36;
        copyPx(bg, x, y, ref, (blk & 1) ? (644 - loc) : (608 + loc), y);
      }
    }
  }
  for (let y = 365; y <= 372; y++) for (let x = 21; x <= 231; x++) {
    const [r, g, b] = getRgb(bg, x, y);
    if ((r - b) > 12 || (r > 100 && g > 70 && b < 70)) copyPx(bg, x, y, ref, 608 + (x & 15), y);
  }

  // 3) Left Stone Gargoyle Pillar (x=231..276, y=358..450) from twin right pillar (+316px)
  for (let y = 358; y <= 450; y++) for (let x = 231; x <= 276; x++) copyPx(bg, x, y, ref, x + 316, y);

  // 4) Open Courtyard Gateway (x=277..506, y=348..450)
  const courtyardOcc = [
    { x0: 274, y0: 354, x1: 358, y1: 452, keepSkyAbove: 370, keepHeartBox: [296, 354, 322, 378] },
    { x0: 354, y0: 392, x1: 405, y1: 452, keepSkyAbove: 392, keepHeartBox: null },
    { x0: 416, y0: 348, x1: 504, y1: 452, keepSkyAbove: 348, keepHeartBox: null },
  ];
  for (const r of courtyardOcc) {
    for (let y = r.y0; y <= r.y1; y++) {
      for (let x = r.x0; x <= r.x1; x++) {
        if (y < r.keepSkyAbove) {
          const inH = r.keepHeartBox && x >= r.keepHeartBox[0] && x <= r.keepHeartBox[2]
            && y >= r.keepHeartBox[1] && y <= r.keepHeartBox[3];
          if (!inH) continue;
        }
        if (y < 416) {
          copyPx(bg, x, y, ref, 405 + ((x * 3) % 12), y);
        } else {
          const blk = Math.floor((x - 274) / 38), loc = (x - 274) % 38;
          const sx = (blk === 1 || blk === 4) ? (506 + (loc % 34)) : (404 + ((loc + blk * 5) % 14));
          copyPx(bg, x, y, ref, sx, y);
        }
      }
    }
  }

  // 5) Cobblestone Street (x=21..504, y=444..506) from clean right stretch x=506..652
  for (let y = 444; y <= 506; y++) {
    for (let x = 21; x <= 504; x++) {
      if (borderMask[y * W + x]) continue;
      if (y >= 498 && (x < 148 || x > 218) && (x < 348 || x > 400)) continue;
      const block = Math.floor((x - 21) / 146), local = (x - 21) % 146;
      copyPx(bg, x, y, ref, 506 + ((local + block * 36) % 146), y);
    }
  }

  return bg;
}

// ============================================================================
// 5. SCARLET RED ("ROJO ESCARLATA") GOTHIC NIGHT RECOLORING
// ============================================================================
function sampleRamp(stops, u) {
  const t = clamp(u, 0, 1);
  for (let i = 0; i < stops.length - 1; i++) {
    const [t0, c0] = stops[i];
    const [t1, c1] = stops[i + 1];
    if (t <= t1) {
      const k = (t - t0) / Math.max(1e-6, t1 - t0);
      return [
        Math.round(c0[0] + (c1[0] - c0[0]) * k),
        Math.round(c0[1] + (c1[1] - c0[1]) * k),
        Math.round(c0[2] + (c1[2] - c0[2]) * k),
      ];
    }
  }
  return stops[stops.length - 1][1];
}

function recolorBackgroundToScarlet(bg, coffinFullMask, borderMask) {
  const out = new Uint8Array(bg);
  const moonCx = 504, moonCy = 117, moonR = 59.5;

  // Neutral dark midnight charcoal/obsidian ramp for upper sky & dark cathedral silhouettes
  const nightRamp = [
    [0.00, [11, 10, 14]],    // #0b0a0e deep obsidian midnight sky
    [0.25, [20, 17, 22]],    // #141116 dark gothic spire / shadow charcoal
    [0.52, [34, 29, 36]],    // #221d24 smoky twilight charcoal
    [0.78, [56, 48, 56]],    // #383038 dark slate mist
    [1.00, [88, 76, 84]],    // #584c54 pale moonlight mist
  ];

  // Darker, moodier blood-crimson / deep scarlet ramp for backlit clouds & horizon glow only
  const darkCrimsonRamp = [
    [0.00, [16, 8, 12]],     // #10080c near-black shadow wine
    [0.24, [42, 9, 15]],     // #2a090f deep oxblood shadow
    [0.48, [82, 13, 22]],    // #520d16 dark gothic crimson
    [0.70, [120, 20, 31]],   // #78141f rich dark scarlet clouds
    [0.88, [154, 34, 45]],   // #9a222d backlit dark scarlet cloud rims
    [1.00, [186, 62, 70]],   // #ba3e46 muted crimson-rose moonlit cloud edge
  ];

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      const p = y * W + x;
      if (coffinFullMask[p] || borderMask[p]) continue;
      const i = p * 4;
      const r = out[i], g = out[i + 1], b = out[i + 2];
      const l = lumOf(r, g, b);

      // 1. Full moon disc -> crisp pale silver-ivory moon with subtle warm moonlight craters (not bright pink)
      const distMoon = Math.hypot(x - moonCx, y - moonCy);
      if (distMoon <= moonR && l > 105) {
        const t = clamp((l - 105) / 85, 0, 1);
        const rim = clamp((distMoon - (moonR - 9)) / 9, 0, 1);
        out[i]     = clamp(Math.round(196 + t * 50 + rim * 10), 0, 255);
        out[i + 1] = clamp(Math.round(186 + t * 56 - rim * 18), 0, 255);
        out[i + 2] = clamp(Math.round(194 + t * 52 - rim * 16), 0, 255);
        continue;
      }

      // 2. Stone gargoyle pillars, gargoyle statues, low stone fence wall, and cobblestone street -> crisp dark neutral stone
      const inPillarShaft = y >= 332 && y <= 452 && ((x >= 230 && x <= 277) || (x >= 546 && x <= 593));
      const inGargoyleBox = y >= 272 && y <= 338 && ((x >= 218 && x <= 284) || (x >= 534 && x <= 600));
      const isNeutralStone = (b - g) < 16 && (b - r) < 13 && Math.abs(r - g) <= 10;
      const isWallOrStreet = y >= 412 || (y >= 406 && (x <= 231 || x >= 592));

      if (inPillarShaft || (inGargoyleBox && (isNeutralStone || l < 24)) || isWallOrStreet) {
        // Keep foreground warm crimson thorny vines (y >= 496, r > b + 6) untouched
        if (y >= 496 && r > b + 6 && r > g + 6) continue;
        // Crisp dark neutral charcoal stone (no red wash, no purple cast)
        if (l < 16) {
          out[i] = clamp(Math.round(l * 0.90 + 2), 0, 255);
          out[i + 1] = clamp(Math.round(l * 0.86 + 1), 0, 255);
          out[i + 2] = clamp(Math.round(l * 0.92 + 2), 0, 255);
        } else {
          out[i] = clamp(Math.round(l * 1.00 + 2), 0, 255);
          out[i + 1] = clamp(Math.round(l * 0.96 + 1), 0, 255);
          out[i + 2] = clamp(Math.round(l * 0.99 + 2), 0, 255);
        }
        continue;
      }

      // 3. Wrought-iron fence bars (y=334..411): keep iron crisp obsidian-charcoal
      if (y >= 334 && (x <= 231 || x >= 592) && l < 22) {
        out[i] = 13; out[i + 1] = 11; out[i + 2] = 14;
        continue;
      }

      // 4. Selective dark crimson atmosphere:
      //    - Upper midnight sky & dark cathedral spires stay moody obsidian/charcoal (NOT red)
      //    - Swirling backlit clouds, moon rim glow, and lower horizon mist carry rich dark crimson-scarlet
      const v = clamp((l - 12) / 100, 0, 1);
      const cloudChroma = clamp((b - g - 10) / 40, 0, 1);
      const cloudBright = clamp((l - 30) / 56, 0, 1);
      // Horizon/cloud band centered between y=135 and y=340, tapering cleanly toward top sky & bottom fence
      const bandTop = clamp((y - 75) / 105, 0, 1);
      const bandBot = clamp((385 - y) / 70, 0, 1);
      const cloudBand = bandTop * bandBot;
      // Soft dark-crimson halo around the full moon
      const moonHalo = distMoon < 155 ? Math.pow(1 - clamp((distMoon - moonR) / 95, 0, 1), 1.4) : 0;

      // Dark spires & dark upper sky have low l (<32) -> low redMix -> stay dark charcoal-obsidian
      const redMix = clamp(
        cloudBright * (0.55 + 0.45 * cloudBand) * (0.72 + 0.28 * cloudChroma) +
        moonHalo * 0.62,
        0,
        0.92
      );

      const uNight = clamp(v * 0.85, 0, 1);
      const uRed = clamp(v * 0.88 + cloudChroma * 0.16 + moonHalo * 0.14, 0, 1);
      const [nr, ng, nb] = sampleRamp(nightRamp, uNight);
      const [sr, sg, sb] = sampleRamp(darkCrimsonRamp, uRed);

      out[i]     = clamp(Math.round(nr + (sr - nr) * redMix), 0, 255);
      out[i + 1] = clamp(Math.round(ng + (sg - ng) * redMix), 0, 255);
      out[i + 2] = clamp(Math.round(nb + (sb - nb) * redMix), 0, 255);
    }
  }
  return out;
}

function neutralizeBorderPurpleFringe(borderRgba) {
  for (let i = 0; i < borderRgba.length; i += 4) {
    if (borderRgba[i + 3] === 0) continue;
    const r = borderRgba[i], g = borderRgba[i + 1], b = borderRgba[i + 2];
    if (b > r + 8 && b > g + 8) {
      const l = lumOf(r, g, b);
      borderRgba[i] = clamp(Math.round(l * 1.05 + 3), 0, 255);
      borderRgba[i + 1] = clamp(Math.round(l * 0.94), 0, 255);
      borderRgba[i + 2] = clamp(Math.round(l * 0.96), 0, 255);
    }
  }
}

// ============================================================================
// MAIN PIPELINE
// ============================================================================
function main() {
  const ctx = { W, H, idx, clamp, lumOf, getRgb, setRgba, colorDiff, floodFillExterior, cropMasked, alphaComposite, writePng };
  console.log('[LandingExtractor] Reading', REF_BMP);
  const ref = readRefBmp(REF_BMP);

  console.log('[LandingExtractor] Extracting title crest...');
  const title = extractTitleCrest(ref);

  console.log('[LandingExtractor] Extracting coffin panel...');
  const coffin = extractCoffinPanel(ref);

  console.log('[LandingExtractor] Extracting border frame...');
  const border = extractBorderFrame(ref, coffin.fullMask, title.fullMask);

  console.log('[LandingExtractor] Reconstructing clean background...');
  const bgClean = buildCleanBackground(ref, title.fullMask, border.mask);

  console.log('[LandingExtractor] Extracting & remapping 4x2 button states...');
  const buttons = extractButtons(ref, ctx);

  console.log('[LandingExtractor] Extracting 9 characters x 4 walk frames (all-female chasers)...');
  const chars = extractCharacters(ref, bgClean, border.mask, ctx);

  console.log('[LandingExtractor] Transforming background sky/clouds/horizon to scarlet red...');
  const bgScarlet = recolorBackgroundToScarlet(bgClean, coffin.fullMask, border.mask);
  neutralizeBorderPurpleFringe(border.rgba);

  console.log('[LandingExtractor] Extracting ambient sprites (heart, bats, blood drop)...');
  const heart = extractHeart(ref, ctx);
  const bats = createBatFrames(setRgba);
  const drop = createBloodDrop(setRgba);

  writePng(path.join(OUT_DIR, 'landing_bg_clean.png'), W, H, bgScarlet);
  writePng(path.join(OUT_DIR, 'landing_border_frame.png'), W, H, border.rgba);
  writePng(path.join(OUT_DIR, 'landing_title_crest.png'), title.rect.w, title.rect.h, title.rgba);
  writePng(path.join(OUT_DIR, 'landing_coffin_panel.png'), coffin.rect.w, coffin.rect.h, coffin.rgba);

  for (const [id, b] of Object.entries(buttons)) {
    writePng(path.join(OUT_DIR, `landing_btn_${id}_active.png`), b.rect.w, b.rect.h, b.active);
    writePng(path.join(OUT_DIR, `landing_btn_${id}_dark.png`), b.rect.w, b.rect.h, b.dark);
  }
  for (const [id, c] of Object.entries(chars)) {
    for (let f = 0; f < 4; f++) writePng(path.join(CHAR_DIR, `${id}_f${f}.png`), c.frameSize.w, c.frameSize.h, c.frames[f]);
  }
  writePng(path.join(OUT_DIR, 'landing_heart.png'), heart.rect.w, heart.rect.h, heart.rgba);
  bats.forEach((b, i) => writePng(path.join(OUT_DIR, `landing_bat_f${i}.png`), b.w, b.h, b.rgba));
  writePng(path.join(OUT_DIR, 'landing_blood_drop.png'), drop.w, drop.h, drop.rgba);

  const metrics = {
    canvas: { w: W, h: H },
    titleCrest: { rect: title.rect, dripAnchors: title.dripAnchors },
    coffinPanel: { rect: coffin.rect },
    buttons: {
      solo: buttons.solo.rect,
      multiplayer: buttons.multi.rect,
      settings: buttons.settings.rect,
      quit: buttons.quit.rect,
    },
    characters: Object.fromEntries(
      Object.entries(chars).map(([id, c]) => [id, {
        origRect: c.origRect,
        frameSize: c.frameSize,
        padOffset: c.padOffset,
        centerX: c.centerX,
        footY: c.footY,
      }])
    ),
    ambient: {
      heart: { w: heart.rect.w, h: heart.rect.h, sourceRect: heart.rect },
      bat: { w: bats[0].w, h: bats[0].h, frames: 3 },
      bloodDrop: { w: drop.w, h: drop.h },
    },
  };
  fs.writeFileSync(path.join(SCRATCH_DIR, 'landing_metrics.json'), JSON.stringify(metrics, null, 2));

  console.log('[LandingExtractor] Rendering verification previews...');
  renderPreviews(SCRATCH_DIR, ref, bgScarlet, border, title, coffin, buttons, chars, heart, bats, drop, ctx);
  console.log('[LandingExtractor] Done! All assets and metrics generated cleanly.');
}

main();
