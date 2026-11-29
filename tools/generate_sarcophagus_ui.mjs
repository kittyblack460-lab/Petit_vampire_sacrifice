#!/usr/bin/env node
// Crimson Campus — Sarcophagus Gothic UI Kit Generator
// Zero external dependencies (Node.js built-in fs, path, zlib).
// Samples exact gothic coffin ornaments & palette from scratch/ref.bmp and generates
// 9-slice panels, cards, riveted coffin buttons, ornaments, and a seamless quilted
// velvet tile under Assets/Resources/GothicArt/UI/ + a verification preview in scratch/.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const UI_DIR = path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'UI');
const SCRATCH_DIR = '/Users/maxime/.gemini/antigravity/brain/2783a181-3b99-4004-86bb-2187943c3644/scratch';
const REF_BMP = path.join(SCRATCH_DIR, 'ref.bmp');

const REF_W = 1024;
const REF_H = 550;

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
  ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4);
  ihdr[8] = 8; ihdr[9] = 6;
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
  if (bw !== REF_W || bh < REF_H || bpp !== 24) throw new Error(`Unexpected BMP: ${bw}x${bh} ${bpp}bpp`);
  const rowStride = Math.ceil((bw * 3) / 4) * 4;
  const rgba = new Uint8Array(REF_W * REF_H * 4);
  for (let y = 0; y < REF_H; y++) {
    const sy = topDown ? y : (bh - 1 - y);
    for (let x = 0; x < REF_W; x++) {
      const si = dataOff + sy * rowStride + x * 3;
      const di = (y * REF_W + x) * 4;
      rgba[di] = buf[si + 2]; rgba[di + 1] = buf[si + 1]; rgba[di + 2] = buf[si]; rgba[di + 3] = 255;
    }
  }
  return rgba;
}

// ============================================================================
// COLOR & DRAWING UTILITIES
// ============================================================================
const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);
const lumOf = (r, g, b) => 0.299 * r + 0.587 * g + 0.114 * b;
function hex(str, a = 255) {
  const s = str.replace('#', '');
  return [parseInt(s.slice(0, 2), 16), parseInt(s.slice(2, 4), 16), parseInt(s.slice(4, 6), 16), a];
}
function lerpCol(c1, c2, t) {
  const k = clamp(t, 0, 1);
  return [
    Math.round(c1[0] + (c2[0] - c1[0]) * k),
    Math.round(c1[1] + (c2[1] - c1[1]) * k),
    Math.round(c1[2] + (c2[2] - c1[2]) * k),
    Math.round((c1[3] ?? 255) + ((c2[3] ?? 255) - (c1[3] ?? 255)) * k),
  ];
}
function setPx(buf, w, h, x, y, col) {
  if (x < 0 || y < 0 || x >= w || y >= h) return;
  const i = (y * w + x) * 4;
  buf[i] = col[0]; buf[i + 1] = col[1]; buf[i + 2] = col[2]; buf[i + 3] = col[3] ?? 255;
}
function getRefRgb(ref, x, y) {
  const i = (clamp(y, 0, REF_H - 1) * REF_W + clamp(x, 0, REF_W - 1)) * 4;
  return [ref[i], ref[i + 1], ref[i + 2]];
}
function hash2(x, y, seed = 42) {
  let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(seed, 1442695041);
  h = (h ^ (h >>> 13)) * 1274126177;
  return ((h ^ (h >>> 16)) >>> 0) / 4294967295;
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

function cropMasked(ref, mask, x0, y0, cw, ch, pad = 0) {
  let minX = cw, minY = ch, maxX = -1, maxY = -1;
  for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) {
    if (mask[y * cw + x]) {
      if (x < minX) minX = x; if (x > maxX) maxX = x;
      if (y < minY) minY = y; if (y > maxY) maxY = y;
    }
  }
  const tw = maxX - minX + 1 + pad * 2;
  const th = maxY - minY + 1 + pad * 2;
  const out = new Uint8Array(tw * th * 4);
  for (let y = 0; y < maxY - minY + 1; y++) {
    for (let x = 0; x < maxX - minX + 1; x++) {
      if (!mask[(minY + y) * cw + (minX + x)]) continue;
      const [r, g, b] = getRefRgb(ref, x0 + minX + x, y0 + minY + y);
      setPx(out, tw, th, x + pad, y + pad, [r, g, b, 255]);
    }
  }
  return { w: tw, h: th, rgba: out, srcRect: { x: x0 + minX, y: y0 + minY, w: maxX - minX + 1, h: maxY - minY + 1 } };
}

function keepLargestComponent(mask, cw, ch) {
  const cid = new Int32Array(cw * ch).fill(-1);
  let best = -1, bestSz = 0, c = 0;
  for (let i = 0; i < cw * ch; i++) {
    if (!mask[i] || cid[i] !== -1) continue;
    const q = [i]; cid[i] = c;
    for (let k = 0; k < q.length; k++) {
      const p = q[k], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (mask[np] && cid[np] === -1) { cid[np] = c; q.push(np); }
      }
    }
    if (q.length > bestSz) { bestSz = q.length; best = c; }
    c++;
  }
  const res = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) if (cid[i] === best) res[i] = 1;
  return res;
}

// ============================================================================
// 1. 9-SLICE GLOBAL UI PANELS & CARDS
// ============================================================================
function generateHudPanel() {
  // 96x96, 9-slice border 16,16,16,16
  // Carved dark gothic wood/iron stepped coffin frame + recessed dark crimson velvet center
  const w = 96, h = 96;
  const rgba = new Uint8Array(w * h * 4);
  const cObsidian  = hex('#0c090e');
  const cBevelLit  = hex('#544c58');
  const cBevelMid  = hex('#443b46');
  const cWoodBase  = hex('#2b242c');
  const cWoodDark  = hex('#201a22');
  const cGroove    = hex('#151018');
  const cMetalLit  = hex('#787480');
  const cMetalMid  = hex('#56515c');
  const cMetalDark = hex('#322c36');
  const cVelvetHi  = hex('#280a13');
  const cVelvetMid = hex('#22080f');
  const cVelvetLo  = hex('#16050a');
  const cRivHi     = hex('#a2a0aa');
  const cRivMid    = hex('#68646e');

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const isLitSide = (d === dT || d === dL);
      const isCornerOuter = (dL + dT < 2) || (dR + dT < 2) || (dL + dB < 2) || (dR + dB < 2);
      if (isCornerOuter) continue; // crisp 2px beveled coffin outer corner (transparent)

      let col = cObsidian;
      if (d <= 1 || (dL + dT === 2) || (dR + dT === 2) || (dL + dB === 2) || (dR + dB === 2)) {
        col = cObsidian;
      } else if (d === 2 || d === 3) {
        // Outer stone/wood stepped bevel
        col = isLitSide ? (d === 2 ? cBevelLit : cBevelMid) : (d === 2 ? cWoodDark : cWoodBase);
      } else if (d >= 4 && d <= 7) {
        // Carved dark gothic wood/iron frame with subtle grain along straight rails
        const along = (d === dT || d === dB) ? x : y;
        const grain = ((along >> 1) & 1) ? 0 : 1;
        const n = hash2(x >> 1, y >> 1, 77);
        if (d === 4) col = isLitSide ? cBevelMid : cWoodBase;
        else if (d === 7) col = cWoodDark;
        else col = (n > 0.65 || grain) ? cWoodBase : cWoodDark;
      } else if (d === 8 || d === 9) {
        // Deep carved coffin step groove
        col = d === 8 ? cGroove : cObsidian;
      } else if (d === 10 || d === 11) {
        // Inner metallic iron highlight lip
        col = isLitSide ? (d === 10 ? cMetalLit : cMetalMid) : (d === 10 ? cMetalMid : cMetalDark);
      } else if (d === 12 || d === 13) {
        // Crisp inner obsidian outline framing the velvet interior
        col = d === 12 ? cObsidian : cVelvetLo;
      } else if (d === 14 || d === 15) {
        // Recessed crimson velvet inner shadow rim
        col = d === 14 ? cVelvetLo : lerpCol(cVelvetLo, cVelvetMid, 0.55);
      } else {
        // Recessed dark crimson velvet center (16..79) with subtle diamond quilt shading
        // Period 16px divides 64px evenly so center stretches cleanly in Unity 9-slice!
        const lx = (x - 16) % 16;
        const ly = (y - 16) % 16;
        const dx = Math.abs(lx - 7.5);
        const dy = Math.abs(ly - 7.5);
        const manh = dx + dy; // 0 at diamond center, 15 at corner tuft
        if (manh >= 12.5) col = cVelvetLo;
        else if (manh <= 4.5 && lx < 9 && ly < 9) col = cVelvetHi;
        else col = cVelvetMid;
      }
      setPx(rgba, w, h, x, y, col);
    }
  }

  // Carved iron corner plates & 2x2 metallic rivets strictly inside the 16x16 corner slices!
  const cornerCenters = [[6, 6], [w - 7, 6], [6, h - 7], [w - 7, h - 7]];
  for (const [cx, cy] of cornerCenters) {
    for (let dy = -3; dy <= 3; dy++) {
      for (let dx = -3; dx <= 3; dx++) {
        const md = Math.abs(dx) + Math.abs(dy);
        if (md > 4) continue;
        let c = cObsidian;
        if (md <= 1) c = (dx <= 0 && dy <= 0) ? cRivHi : cRivMid;
        else if (md === 2) c = cMetalDark;
        else if (md === 3) c = cObsidian;
        else continue;
        setPx(rgba, w, h, cx + dx, cy + dy, c);
      }
    }
  }

  // Inner corner chamfer brackets at (12..15, 12..15) so inner velvet has crisp coffin octagons
  const inCorners = [[12, 12, 1, 1], [w - 13, 12, -1, 1], [12, h - 13, 1, -1], [w - 13, h - 13, -1, -1]];
  for (const [sx, sy, dirX, dirY] of inCorners) {
    for (let a = 0; a <= 4; a++) {
      for (let b = 0; b <= 4; b++) {
        if (a + b > 4) continue;
        const c = (a + b === 4) ? cObsidian : (a + b <= 2 ? cMetalLit : cMetalDark);
        setPx(rgba, w, h, sx + a * dirX, sy + b * dirY, c);
      }
    }
  }

  return { w, h, rgba };
}

function generateHudCard(isActive) {
  // 64x48, 9-slice border 10,10,10,10
  const w = 64, h = 48;
  const rgba = new Uint8Array(w * h * 4);
  const cOutline  = hex('#0e0b10');
  const cRimLit   = isActive ? hex('#968c94') : hex('#5a5860');
  const cRimMid   = isActive ? hex('#6c5e6a') : hex('#3e3b44');
  const cRimDark  = isActive ? hex('#443642') : hex('#28242c');
  const cGroove   = hex('#120a10');
  const cInLit    = isActive ? hex('#82182b') : hex('#2b252e');
  const cInDark   = isActive ? hex('#4a0b18') : hex('#12090e');
  const cFillTop  = isActive ? hex('#3a0b17') : hex('#1a0d13');
  const cFillBot  = isActive ? hex('#2c0711') : hex('#13090e');
  const cStudHi   = isActive ? hex('#c0b6be') : hex('#86848e');

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const cMin = Math.min(dL + dT, dR + dT, dL + dB, dR + dB);
      if (cMin === 0) continue; // crisp 1px outer chamfer

      const isLit = (d === dT || d === dL);
      let col = cOutline;
      if (d === 0 || cMin === 1) {
        col = cOutline;
      } else if (d === 1 || d === 2) {
        col = isLit ? (d === 1 ? cRimLit : cRimMid) : (d === 1 ? cRimDark : cRimMid);
      } else if (d === 3) {
        col = cOutline;
      } else if (d === 4) {
        col = cGroove;
      } else if (d === 5 || d === 6) {
        col = isLit ? cInLit : cInDark;
      } else {
        // Smooth velvet/charcoal card interior
        const ty = clamp((y - 7) / (h - 15), 0, 1);
        col = lerpCol(cFillTop, cFillBot, ty);
        if (isActive && ((x + y) % 12 === 0 || (x - y + 64) % 12 === 0)) {
          col = lerpCol(col, cInDark, 0.22); // subtle crimson velvet weave
        }
      }

      // Crisp chamfered corner brackets inside the 10x10 corner slices
      if (d >= 4 && cMin <= 9) {
        if (cMin === 9) col = cOutline;
        else if (cMin === 8) col = cRimDark;
        else if (cMin === 7) col = cStudHi;
        else col = cRimMid;
      }
      setPx(rgba, w, h, x, y, col);
    }
  }
  return { w, h, rgba };
}

// ============================================================================
// 2. 9-SLICE SARCOPHAGUS MENU BUTTONS (64x36, border 10,10,8,8)
// Matches exact riveted silver-frame geometry of SOLO / MULTIPLAYER / SETTINGS / QUIT
// ============================================================================
function generateSarcophagusButton(pal) {
  const w = 64, h = 36;
  const rgba = new Uint8Array(w * h * 4);
  const cOut      = hex('#0b090d');
  const cFrameTop = hex(pal.frameTop);
  const cFrameMid = hex(pal.frameMid);
  const cFrameBot = hex(pal.frameBot);
  const cRivetHi  = hex(pal.rivetHi);
  const cInHi     = hex(pal.innerHi);
  const cInShad   = hex(pal.innerShad);
  const cFillTop  = hex(pal.fillTop);
  const cFillMid  = hex(pal.fillMid);
  const cFillBot  = hex(pal.fillBot);

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const cMin = Math.min(dL + dT, dR + dT, dL + dB, dR + dB);
      if (cMin === 0) continue; // 1px chamfered corner

      let col = cOut;
      if (d === 0 || cMin === 1) {
        col = cOut;
      } else if (d === 1 || d === 2) {
        // Thick metallic outer frame (bright top/left, shaded bottom/right)
        if (d === dT) col = (d === 1) ? cFrameTop : cFrameMid;
        else if (d === dL) col = (d === 1) ? cFrameTop : cFrameMid;
        else if (d === dR) col = (d === 1) ? cFrameBot : cFrameMid;
        else col = (d === 1) ? cFrameBot : lerpCol(cFrameBot, cFrameMid, 0.5);
      } else if (d === 3) {
        // Crisp dark inner groove framing the inner beveled plate
        col = cOut;
      } else {
        // Inside the inner plate (d >= 4)
        // 4 chamfered metallic corner brackets & rivets matching landing_btn_solo_active.png
        if (cMin <= 11) {
          if (cMin === 11) col = cOut;
          else if (cMin === 10) col = cFrameBot;
          else if (cMin === 9) col = cRivetHi;
          else if (cMin === 8) col = cFrameMid;
          else col = cFrameTop;
        } else if (d === 4) {
          col = (d === dT || d === dL) ? cInShad : cOut;
        } else if (d === 5) {
          // Crisp inner highlight bevel rim (matching SOLO's signature crimson/iron inner glow!)
          col = (d === dT || d === dL || d === dR) ? cInHi : lerpCol(cInHi, cFillBot, 0.45);
        } else if (d === 6 && d === dT) {
          col = lerpCol(cInHi, cFillTop, 0.5);
        } else {
          const ty = clamp((y - 6) / (h - 13), 0, 1);
          col = ty < 0.5 ? lerpCol(cFillTop, cFillMid, ty * 2) : lerpCol(cFillMid, cFillBot, (ty - 0.5) * 2);
        }
      }
      setPx(rgba, w, h, x, y, col);
    }
  }
  return { w, h, rgba };
}

// ============================================================================
// 3. EXACT PIXEL-ART SARCOPHAGUS ORNAMENTS (EXTRACTED FROM ref.bmp COFFIN)
// ============================================================================
function extractTopCrest(ref) {
  // Winged skull on top of coffin: x=742..858, y=26..58 (strictly above gothic cross tip!)
  const x0 = 742, y0 = 26, cw = 117, ch = 32;
  const core = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      // Exclude bottom cross tip peeking into y=56..57 around x=794..806
      if (gy >= 57 && gx >= 793 && gx <= 807) continue;
      // Exclude coffin horizontal trim line at very bottom corners (gy >= 54 outside skull)
      if (gy >= 54 && (gx < 790 || gx > 810)) continue;
      const [r, g, b] = getRefRgb(ref, gx, gy);
      const l = lumOf(r, g, b);
      // Cool silver skull & bat wings are significantly brighter than the dark brown-grey coffin bar behind them
      const isSilver = l >= 50 && Math.abs(r - b) <= 18;
      if (isSilver) core[ly * cw + lx] = 1;
    }
  }
  // Connect skull + both wings (they sit within 3px across the dark outline), then dilate 2px onto dark outline
  const mask = new Uint8Array(core);
  for (let iter = 0; iter < 2; iter++) {
    const prev = new Uint8Array(mask);
    for (let ly = 1; ly < ch - 1; ly++) {
      const gy = y0 + ly;
      for (let lx = 1; lx < cw - 1; lx++) {
        const gx = x0 + lx;
        const p = ly * cw + lx;
        if (prev[p]) continue;
        if (gy >= 57 && gx >= 793 && gx <= 807) continue;
        if (gy >= 55 && (gx < 790 || gx > 810)) continue;
        const hasNbr = prev[p - 1] || prev[p + 1] || prev[p - cw] || prev[p + cw]
          || prev[p - cw - 1] || prev[p - cw + 1] || prev[p + cw - 1] || prev[p + cw + 1];
        if (!hasNbr) continue;
        const [r, g, b] = getRefRgb(ref, gx, gy);
        if (lumOf(r, g, b) < 34) mask[p] = 1;
      }
    }
  }
  // Fill enclosed black eye sockets, nose cavity & wing notches
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => !mask[ly * cw + lx], seeds);
  for (let i = 0; i < cw * ch; i++) if (!ext[i]) mask[i] = 1;

  // Keep only the single connected winged-skull silhouette
  const clean = keepLargestComponent(mask, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

function extractGothicCross(ref) {
  // Ornate iron-and-ruby gothic cross on crimson velvet: x=768..832, y=61..126 (below coffin top molding)
  const x0 = 768, y0 = 61, cw = 65, ch = 66;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const [r, g, b] = getRefRgb(ref, gx, gy);
    // Exterior crimson velvet background (r clearly dominates g & b) or top bar above cross outside tip
    if (r > 26 && (r - g) >= 12 && (r - b) >= 6) return true;
    if (gy <= 65 && (gx < 792 || gx > 808)) return true;
    return false;
  }, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;
  // Trim any 1px reddish velvet fringe on outer perimeter
  const trimmed = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
    const p = ly * cw + lx;
    if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
    const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
    if ((r - g) >= 14 && (r - b) >= 8) trimmed[p] = 0;
  }
  const clean = keepLargestComponent(trimmed, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

function extractCornerSkull(ref) {
  // Carved top-left coffin skull medallion: x=700..730, y=36..64 (cleanly above diagonal silver bar at y>=64)
  const x0 = 700, y0 = 36, cw = 31, ch = 28;
  const core = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      if (gy >= 63) continue;
      const [r, g, b] = getRefRgb(ref, gx, gy);
      if (lumOf(r, g, b) >= 52 && Math.abs(r - b) <= 18) core[ly * cw + lx] = 1;
    }
  }
  const mask = new Uint8Array(core);
  for (let iter = 0; iter < 2; iter++) {
    const prev = new Uint8Array(mask);
    for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (prev[p]) continue;
      const hasNbr = prev[p - 1] || prev[p + 1] || prev[p - cw] || prev[p + cw]
        || prev[p - cw - 1] || prev[p - cw + 1] || prev[p + cw - 1] || prev[p + cw + 1];
      if (!hasNbr) continue;
      const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
      if (lumOf(r, g, b) < 34) mask[p] = 1;
    }
  }
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => !mask[ly * cw + lx], seeds);
  for (let i = 0; i < cw * ch; i++) if (!ext[i]) mask[i] = 1;
  const clean = keepLargestComponent(mask, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

function extractBottomGem(ref) {
  // Bottom-center crimson diamond stud on crimson velvet: x=780..820, y=456..489 (stops right above coffin bottom rim at y>=490)
  const x0 = 780, y0 = 456, cw = 41, ch = 34;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    if (gy >= 488 && (gx < 794 || gx > 806)) return true; // exclude coffin horizontal molding below diamond tip
    const [r, g, b] = getRefRgb(ref, gx, gy);
    return (r > 24 && (r - g) >= 12 && (r - b) >= 6);
  }, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;
  const trimmed = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
    const p = ly * cw + lx;
    if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
    const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
    if ((r - g) >= 14 && (r - b) >= 8) trimmed[p] = 0;
  }
  const clean = keepLargestComponent(trimmed, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

function generateVelvetTile(ref) {
  // Sample exact velvet highlight, midtone, and deep crease colors from coffin (x=760..840, y=395..450)
  // Then darken ~30% so menu text drawn over it is effortlessly legible!
  const samples = [];
  for (let y = 395; y <= 450; y++) for (let x = 760; x <= 840; x++) {
    const [r, g, b] = getRefRgb(ref, x, y);
    if (r > g + 10) samples.push([r, g, b, lumOf(r, g, b)]);
  }
  samples.sort((a, b) => a[3] - b[3]);
  const pick = (pct, darkFactor = 0.68) => {
    const s = samples[Math.floor(samples.length * pct)];
    return [Math.round(s[0] * darkFactor), Math.round(s[1] * darkFactor), Math.round(s[2] * darkFactor), 255];
  };
  const cCrease = pick(0.06, 0.56); // deep diamond crease & tuft shadow
  const cLow    = pick(0.24, 0.66); // lower pillow shadow
  const cMid    = pick(0.55, 0.68); // plush crimson velvet midtone
  const cHi     = pick(0.86, 0.72); // upper-left pillowed velvet sheen
  const cBtnHi  = pick(0.95, 0.78); // tiny glossy crimson tuft button glint

  // 48x48 seamless tile (24x24 crisp 2x2 pixel-art texels!) with 2 diamond tufts per tile:
  // tufts at (0,0) and (12,12) in texel space -> 100% seamless tiling in X & Y!
  const gw = 24, gh = 24, scale = 2;
  const w = gw * scale, h = gh * scale;
  const rgba = new Uint8Array(w * h * 4);

  const bayer2 = [[0, 2], [3, 1]];
  for (let gy = 0; gy < gh; gy++) {
    for (let gx = 0; gx < gw; gx++) {
      // Distance to nearest tuft button on centered diamond lattice (0,0) and (12,12) mod 24
      const d1x = Math.min(gx, gw - gx), d1y = Math.min(gy, gh - gy);
      const d2x = Math.abs(gx - 12),     d2y = Math.abs(gy - 12);
      const r1 = Math.hypot(d1x, d1y);
      const r2 = Math.hypot(d2x, d2y);
      const rTuft = Math.min(r1, r2);

      // Diagonal crease lines satisfy (gx + gy) % 24 == 0 or (gx - gy + 24) % 24 == 0
      const diagA = Math.min((gx + gy) % 24, 24 - ((gx + gy) % 24));
      const diagB = Math.min((gx - gy + 24) % 24, 24 - ((gx - gy + 24) % 24));
      const dCrease = Math.min(diagA, diagB);

      // Pillow height inside each diamond (0 along creases, 1 at diamond center)
      // Directional top-left lighting shifts peak slightly up-left for authentic 3D quilted puff!
      const lx = ((gx + 23) % 24), ly = ((gy + 23) % 24);
      const lDiagA = Math.min((lx + ly) % 24, 24 - ((lx + ly) % 24));
      const lDiagB = Math.min((lx - ly + 24) % 24, 24 - ((lx - ly + 24) % 24));
      const puff = clamp(Math.min(lDiagA, lDiagB) / 7.5, 0, 1);

      let col;
      if (rTuft <= 0.6) {
        col = cBtnHi; // center tuft button gleam
      } else if (rTuft <= 1.6) {
        col = (d1x <= 1 && d1y <= 1 && (gx === 0 || gy === 0)) || (gx === 12 && gy === 11) ? cMid : cCrease;
      } else if (rTuft <= 2.3) {
        col = cCrease; // dark pin-tuck ring around button
      } else if (dCrease === 0) {
        col = cCrease;
      } else if (dCrease === 1) {
        col = cLow;
      } else {
        // Ordered 2x2 Bayer pixel-art shading across the diamond puff (zero smooth blur!)
        const dither = (bayer2[gy & 1][gx & 1] - 1.5) * 0.08;
        const val = puff + dither;
        if (val > 0.78) col = cHi;
        else if (val > 0.38) col = cMid;
        else col = cLow;
      }

      for (let dy = 0; dy < scale; dy++) for (let dx = 0; dx < scale; dx++) {
        setPx(rgba, w, h, gx * scale + dx, gy * scale + dy, col);
      }
    }
  }
  return { w, h, rgba };
}

// ============================================================================
// 4. PREVIEW COMPOSITING (9-SLICE SIMULATOR + MAGENTA ALPHA VERIFICATION)
// ============================================================================
function alphaComposite(dst, dw, dh, src, sw, sh, ox, oy) {
  for (let y = 0; y < sh; y++) {
    const dy = oy + y;
    if (dy < 0 || dy >= dh) continue;
    for (let x = 0; x < sw; x++) {
      const dx = ox + x;
      if (dx < 0 || dx >= dw) continue;
      const si = (y * sw + x) * 4;
      const a = src[si + 3];
      if (a === 0) continue;
      const di = (dy * dw + dx) * 4;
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

function drawNineSlice(dst, dw, dh, src, sw, sh, bL, bR, bT, bB, ox, oy, tw, th) {
  const mapCoord = (p, targetLen, srcLen, m0, m1) => {
    if (p < m0) return p;
    if (p >= targetLen - m1) return srcLen - (targetLen - p);
    const t = (p - m0) / Math.max(1, targetLen - m0 - m1);
    return m0 + Math.floor(t * (srcLen - m0 - m1));
  };
  for (let y = 0; y < th; y++) {
    const sy = clamp(mapCoord(y, th, sh, bT, bB), 0, sh - 1);
    for (let x = 0; x < tw; x++) {
      const sx = clamp(mapCoord(x, tw, sw, bL, bR), 0, sw - 1);
      const si = (sy * sw + sx) * 4;
      if (src[si + 3] === 0) continue;
      const dx = ox + x, dy = oy + y;
      if (dx < 0 || dy < 0 || dx >= dw || dy >= dh) continue;
      const di = (dy * dw + dx) * 4;
      dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = 255;
    }
  }
}

function drawTiledRect(dst, dw, dh, tile, ox, oy, tw, th) {
  for (let y = 0; y < th; y++) {
    const sy = y % tile.h;
    for (let x = 0; x < tw; x++) {
      const sx = x % tile.w;
      const si = (sy * tile.w + sx) * 4;
      const di = ((oy + y) * dw + (ox + x)) * 4;
      dst[di] = tile.rgba[si]; dst[di + 1] = tile.rgba[si + 1]; dst[di + 2] = tile.rgba[si + 2]; dst[di + 3] = 255;
    }
  }
}

function renderPreview(assets) {
  const pw = 960, ph = 580;
  const out = new Uint8Array(pw * ph * 4);
  // Left half: dark crimson-obsidian game backdrop for simulated Pause Menu
  for (let y = 0; y < ph; y++) for (let x = 0; x < pw; x++) {
    if (x < 460) {
      setPx(out, pw, ph, x, y, [18, 6, 11, 255]);
    } else {
      // Right half: bright magenta checker so any alpha halo on ornaments/panels/buttons stands out!
      const c = (((x >> 4) + (y >> 4)) & 1) ? [255, 0, 220, 255] : [182, 0, 158, 255];
      setPx(out, pw, ph, x, y, c);
    }
  }

  // --- LEFT SIDE: Simulated Full Sarcophagus Pause Menu ---
  const mx = 52, my = 48, mw = 356, mh = 486;
  drawNineSlice(out, pw, ph, assets.hud_panel.rgba, 96, 96, 16, 16, 16, 16, mx, my, mw, mh);
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, mx + 14, my + 14, mw - 28, mh - 28);
  // Re-stamp inner frame border & corners cleanly on top of tiled velvet!
  drawNineSlice(out, pw, ph, assets.hud_panel.rgba, 96, 96, 16, 16, 16, 16, mx, my, mw, mh);
  // Now overlay velvet strictly inside inner velvet cavity (14px inset)
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, mx + 16, my + 16, mw - 32, mh - 32);

  // Ornaments placed on the simulated Pause Menu
  const crest = assets.sarc_top_crest;
  alphaComposite(out, pw, ph, crest.rgba, crest.w, crest.h, mx + Math.round((mw - crest.w) / 2), my - 10);
  const cross = assets.sarc_cross;
  alphaComposite(out, pw, ph, cross.rgba, cross.w, cross.h, mx + Math.round((mw - cross.w) / 2), my + 24);
  const sk = assets.sarc_corner_skull;
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + 8, my + 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + mw - sk.w - 8, my + 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + 8, my + mh - sk.h - 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + mw - sk.w - 8, my + mh - sk.h - 8);
  const gem = assets.sarc_bot_gem;
  alphaComposite(out, pw, ph, gem.rgba, gem.w, gem.h, mx + Math.round((mw - gem.w) / 2), my + mh - gem.h - 14);

  // Stacked 9-sliced sarcophagus buttons inside simulated Pause Menu
  const bx = mx + 52, bw = mw - 104, bh = 44;
  drawNineSlice(out, pw, ph, assets.hud_btn_blood.rgba, 64, 36, 10, 10, 8, 8, bx, my + 112, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_blood_hover.rgba, 64, 36, 10, 10, 8, 8, bx, my + 166, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_gold.rgba, 64, 36, 10, 10, 8, 8, bx, my + 220, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_dark.rgba, 64, 36, 10, 10, 8, 8, bx, my + 274, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_dark_hover.rgba, 64, 36, 10, 10, 8, 8, bx, my + 328, bw, bh);
  // Active card preview at bottom of Pause Menu
  drawNineSlice(out, pw, ph, assets.hud_card_active.rgba, 64, 48, 10, 10, 10, 10, bx, my + 382, bw, 46);

  // --- RIGHT SIDE: Asset Showcase on Bright Magenta Checker (Alpha Inspection!) ---
  const rx = 484;
  // Row 1: Extracted ornaments (sarc_top_crest, sarc_cross, sarc_corner_skull, sarc_bot_gem)
  alphaComposite(out, pw, ph, crest.rgba, crest.w, crest.h, rx, 20);
  alphaComposite(out, pw, ph, cross.rgba, cross.w, cross.h, rx + 130, 18);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, rx + 215, 24);
  alphaComposite(out, pw, ph, gem.rgba, gem.w, gem.h, rx + 265, 22);
  // Seamless 3x2 tiled velvet swatch to verify ZERO tiling seam!
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, rx + 318, 18, 144, 96);

  // Row 2: 9-Slice Panels & Cards (native + stretched)
  alphaComposite(out, pw, ph, assets.hud_panel.rgba, 96, 96, rx, 128);
  drawNineSlice(out, pw, ph, assets.hud_card.rgba, 64, 48, 10, 10, 10, 10, rx + 114, 128, 166, 96);
  drawNineSlice(out, pw, ph, assets.hud_card_active.rgba, 64, 48, 10, 10, 10, 10, rx + 294, 128, 166, 96);

  // Row 3-5: All 6 button states (left = normal, right = hover), stretched 210x44 like coffin menu buttons!
  const btnPairs = [
    [assets.hud_btn_blood, assets.hud_btn_blood_hover],
    [assets.hud_btn_dark,  assets.hud_btn_dark_hover],
    [assets.hud_btn_gold,  assets.hud_btn_gold_hover],
  ];
  btnPairs.forEach(([norm, hov], idx) => {
    const by = 246 + idx * 60;
    drawNineSlice(out, pw, ph, norm.rgba, 64, 36, 10, 10, 8, 8, rx, by, 218, 46);
    drawNineSlice(out, pw, ph, hov.rgba,  64, 36, 10, 10, 8, 8, rx + 236, by, 218, 46);
  });

  // Row 6: Native 1:1 button sprites (64x36) at bottom-right to inspect exact 1px corner rivets
  const allBtns = [
    assets.hud_btn_blood, assets.hud_btn_blood_hover,
    assets.hud_btn_dark,  assets.hud_btn_dark_hover,
    assets.hud_btn_gold,  assets.hud_btn_gold_hover,
  ];
  allBtns.forEach((b, idx) => {
    alphaComposite(out, pw, ph, b.rgba, b.w, b.h, rx + idx * 76, 444);
  });

  writePng(path.join(SCRATCH_DIR, 'preview_sarcophagus_ui.png'), pw, ph, out);
}

// ============================================================================
// MAIN
// ============================================================================
function main() {
  console.log('[SarcophagusUI] Reading', REF_BMP);
  const ref = readRefBmp(REF_BMP);

  const assets = {
    hud_panel:       generateHudPanel(),
    hud_card:        generateHudCard(false),
    hud_card_active: generateHudCard(true),

    hud_btn_blood: generateSarcophagusButton({
      frameTop: '#9c9ea4', frameMid: '#76787f', frameBot: '#52545a', rivetHi: '#c8ccd2',
      innerHi: '#9e2636', innerShad: '#280408',
      fillTop: '#7c0f1e', fillMid: '#650a18', fillBot: '#480610',
    }),
    hud_btn_blood_hover: generateSarcophagusButton({
      frameTop: '#c8ccd2', frameMid: '#9498a0', frameBot: '#686a72', rivetHi: '#eef0f4',
      innerHi: '#ca3a4e', innerShad: '#3a060e',
      fillTop: '#a2162a', fillMid: '#840e1f', fillBot: '#600815',
    }),
    hud_btn_dark: generateSarcophagusButton({
      frameTop: '#989a9e', frameMid: '#74767c', frameBot: '#505258', rivetHi: '#c2c6cc',
      innerHi: '#42424a', innerShad: '#0e0e12',
      fillTop: '#2b2b31', fillMid: '#202026', fillBot: '#141418',
    }),
    hud_btn_dark_hover: generateSarcophagusButton({
      frameTop: '#babec6', frameMid: '#8a8e96', frameBot: '#5e6068', rivetHi: '#e4e8ee',
      innerHi: '#6b3442', innerShad: '#1a0c10',
      fillTop: '#3f1e27', fillMid: '#2f161e', fillBot: '#1f0e14',
    }),
    hud_btn_gold: generateSarcophagusButton({
      frameTop: '#c8a258', frameMid: '#9c7838', frameBot: '#6c4f20', rivetHi: '#ecd088',
      innerHi: '#8a4c24', innerShad: '#220e06',
      fillTop: '#4d2414', fillMid: '#421d10', fillBot: '#34140c',
    }),
    hud_btn_gold_hover: generateSarcophagusButton({
      frameTop: '#e4c478', frameMid: '#b89248', frameBot: '#84642c', rivetHi: '#fff0be',
      innerHi: '#b46632', innerShad: '#30140a',
      fillTop: '#6e3418', fillMid: '#5e2b14', fillBot: '#4c1e0e',
    }),

    sarc_top_crest:    extractTopCrest(ref),
    sarc_cross:        extractGothicCross(ref),
    sarc_corner_skull: extractCornerSkull(ref),
    sarc_bot_gem:      extractBottomGem(ref),
    sarc_velvet_tile:  generateVelvetTile(ref),
  };

  for (const [name, a] of Object.entries(assets)) {
    const outPath = path.join(UI_DIR, `${name}.png`);
    writePng(outPath, a.w, a.h, a.rgba);
    console.log(`  Wrote ${name}.png (${a.w}x${a.h})`);
  }

  console.log('[SarcophagusUI] Rendering preview_sarcophagus_ui.png...');
  renderPreview(assets);
  console.log('[SarcophagusUI] Done!');
}

main();
