// Crimson Campus — Core 2D Canvas, PNG Encoder, Noise & Gothic Palette Utilities
// Zero external dependencies (Node.js built-in fs, path, zlib).

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
let outRoot = path.join(path.resolve(__dirname, '..', '..'), 'Assets', 'Resources', 'GothicArt');

export function setOutRoot(dir) {
  outRoot = dir;
}

export function getOutRoot() {
  return outRoot;
}

// ============================================================================
// PURE-JS PNG ENCODER (RGBA8)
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
export function encodePng(w, h, rgba) {
  const sig = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0);
  ihdr.writeUInt32BE(h, 4);
  ihdr[8] = 8; // bit depth
  ihdr[9] = 6; // RGBA
  ihdr[10] = 0;
  ihdr[11] = 0;
  ihdr[12] = 0;
  const stride = w * 4;
  const raw = Buffer.alloc((stride + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (stride + 1)] = 0; // filter None
    const srcOff = y * stride;
    raw.set(rgba.subarray(srcOff, srcOff + stride), y * (stride + 1) + 1);
  }
  const idat = zlib.deflateSync(raw, { level: 9 });
  return Buffer.concat([sig, pngChunk('IHDR', ihdr), pngChunk('IDAT', idat), pngChunk('IEND', Buffer.alloc(0))]);
}

// ============================================================================
// DETERMINISTIC NOISE & COLOR UTILITIES
// ============================================================================
export function hash2(x, y, seed = 1337) {
  let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(seed, 1442695041);
  h = (h ^ (h >>> 13)) * 1274126177;
  return ((h ^ (h >>> 16)) >>> 0) / 4294967295;
}
export function smoothstep(t) { return t * t * (3 - 2 * t); }
export function valueNoise(x, y, seed = 1337, periodX = 0, periodY = 0) {
  const xi = Math.floor(x), yi = Math.floor(y);
  const xf = x - xi, yf = y - yi;
  const u = smoothstep(xf), v = smoothstep(yf);
  const wx = (a) => periodX > 0 ? ((a % periodX) + periodX) % periodX : a;
  const wy = (a) => periodY > 0 ? ((a % periodY) + periodY) % periodY : a;
  const n00 = hash2(wx(xi), wy(yi), seed);
  const n10 = hash2(wx(xi + 1), wy(yi), seed);
  const n01 = hash2(wx(xi), wy(yi + 1), seed);
  const n11 = hash2(wx(xi + 1), wy(yi + 1), seed);
  const nx0 = n00 + (n10 - n00) * u;
  const nx1 = n01 + (n11 - n01) * u;
  return nx0 + (nx1 - nx0) * v;
}
export function fbm(x, y, octaves = 4, seed = 1337, periodX = 0, periodY = 0) {
  let sum = 0, amp = 0.5, freq = 1, norm = 0;
  for (let i = 0; i < octaves; i++) {
    sum += amp * valueNoise(x * freq, y * freq, seed + i * 97, periodX * freq, periodY * freq);
    norm += amp;
    amp *= 0.5;
    freq *= 2;
  }
  return sum / norm;
}

export function hex(str, a = 255) {
  const s = str.replace('#', '');
  return [
    parseInt(s.slice(0, 2), 16),
    parseInt(s.slice(2, 4), 16),
    parseInt(s.slice(4, 6), 16),
    a
  ];
}
export function lerpCol(c1, c2, t) {
  const k = Math.max(0, Math.min(1, t));
  return [
    Math.round(c1[0] + (c2[0] - c1[0]) * k),
    Math.round(c1[1] + (c2[1] - c1[1]) * k),
    Math.round(c1[2] + (c2[2] - c1[2]) * k),
    Math.round(c1[3] + (c2[3] - c1[3]) * k)
  ];
}
export function shade(c, factor) {
  return [
    Math.max(0, Math.min(255, Math.round(c[0] * factor))),
    Math.max(0, Math.min(255, Math.round(c[1] * factor))),
    Math.max(0, Math.min(255, Math.round(c[2] * factor))),
    c[3]
  ];
}
export function withAlpha(c, a) { return [c[0], c[1], c[2], Math.max(0, Math.min(255, Math.round(a)))]; }

// Gothic & Bloody master palette
export const PAL = {
  obsidian: hex('#0a050d'),
  voidDark: hex('#130a18'),
  ironDark: hex('#201726'),
  ironMid: hex('#392c42'),
  ironLight: hex('#645470'),
  silver: hex('#b8b0c4'),
  bone: hex('#ede0d8'),
  paleSkin: hex('#f2e2e4'),
  driedBlood: hex('#480510'),
  venous: hex('#82091d'),
  crimson: hex('#c4122e'),
  arterial: hex('#ef1d42'),
  scarletGlow: hex('#ff5975'),
  goldDark: hex('#6e4816'),
  goldMid: hex('#b88232'),
  goldBright: hex('#f2cc72'),
  slateDark: hex('#181421'),
  slateMid: hex('#2a2338'),
  slateLight: hex('#453a59'),
};

// ============================================================================
// 2D CANVAS BUFFER (origin top-left for PNG!)
// ============================================================================
export class Canvas {
  constructor(w, h) {
    this.w = w;
    this.h = h;
    this.data = new Uint8Array(w * h * 4);
  }
  idx(x, y) { return (y * this.w + x) * 4; }
  inBounds(x, y) { return x >= 0 && y >= 0 && x < this.w && y < this.h; }
  get(x, y) {
    if (!this.inBounds(x, y)) return [0, 0, 0, 0];
    const i = this.idx(x, y);
    return [this.data[i], this.data[i + 1], this.data[i + 2], this.data[i + 3]];
  }
  set(x, y, col) {
    x = Math.round(x); y = Math.round(y);
    if (!this.inBounds(x, y)) return;
    const i = this.idx(x, y);
    this.data[i] = col[0]; this.data[i + 1] = col[1]; this.data[i + 2] = col[2]; this.data[i + 3] = col[3];
  }
  blend(x, y, col) {
    x = Math.round(x); y = Math.round(y);
    if (!this.inBounds(x, y) || col[3] <= 0) return;
    const i = this.idx(x, y);
    const sa = col[3] / 255;
    const da = this.data[i + 3] / 255;
    const oa = sa + da * (1 - sa);
    if (oa <= 0) return;
    this.data[i] = Math.round((col[0] * sa + this.data[i] * da * (1 - sa)) / oa);
    this.data[i + 1] = Math.round((col[1] * sa + this.data[i + 1] * da * (1 - sa)) / oa);
    this.data[i + 2] = Math.round((col[2] * sa + this.data[i + 2] * da * (1 - sa)) / oa);
    this.data[i + 3] = Math.round(oa * 255);
  }
  rect(x, y, w, h, col) {
    const x0 = Math.max(0, Math.floor(x)), y0 = Math.max(0, Math.floor(y));
    const x1 = Math.min(this.w, Math.ceil(x + w)), y1 = Math.min(this.h, Math.ceil(y + h));
    for (let py = y0; py < y1; py++)
      for (let px = x0; px < x1; px++)
        this.blend(px, py, col);
  }
  ellipse(cx, cy, rx, ry, col, softEdge = 0) {
    const x0 = Math.max(0, Math.floor(cx - rx - 1)), x1 = Math.min(this.w - 1, Math.ceil(cx + rx + 1));
    const y0 = Math.max(0, Math.floor(cy - ry - 1)), y1 = Math.min(this.h - 1, Math.ceil(cy + ry + 1));
    for (let py = y0; py <= y1; py++) {
      for (let px = x0; px <= x1; px++) {
        const dx = (px - cx) / rx, dy = (py - cy) / ry;
        const d = Math.sqrt(dx * dx + dy * dy);
        if (d <= 1) {
          const a = softEdge > 0 ? Math.min(1, (1 - d) / softEdge) : 1;
          this.blend(px, py, withAlpha(col, col[3] * a));
        }
      }
    }
  }
  ring(cx, cy, rOuter, thickness, col) {
    const x0 = Math.max(0, Math.floor(cx - rOuter - 2)), x1 = Math.min(this.w - 1, Math.ceil(cx + rOuter + 2));
    const y0 = Math.max(0, Math.floor(cy - rOuter - 2)), y1 = Math.min(this.h - 1, Math.ceil(cy + rOuter + 2));
    const rInner = rOuter - thickness;
    for (let py = y0; py <= y1; py++) {
      for (let px = x0; px <= x1; px++) {
        const d = Math.hypot(px - cx, py - cy);
        if (d <= rOuter && d >= rInner) this.blend(px, py, col);
      }
    }
  }
  line(x0, y0, x1, y1, col, radius = 0.6) {
    const dist = Math.hypot(x1 - x0, y1 - y0);
    const steps = Math.max(1, Math.ceil(dist * 2));
    for (let i = 0; i <= steps; i++) {
      const t = i / steps;
      const x = x0 + (x1 - x0) * t;
      const y = y0 + (y1 - y0) * t;
      if (radius <= 0.7) this.blend(x, y, col);
      else this.ellipse(x, y, radius, radius, col);
    }
  }
  poly(pts, col) {
    let minY = Infinity, maxY = -Infinity;
    for (const p of pts) { minY = Math.min(minY, p[1]); maxY = Math.max(maxY, p[1]); }
    minY = Math.max(0, Math.floor(minY));
    maxY = Math.min(this.h - 1, Math.ceil(maxY));
    for (let y = minY; y <= maxY; y++) {
      const xs = [];
      for (let i = 0; i < pts.length; i++) {
        const a = pts[i], b = pts[(i + 1) % pts.length];
        if ((a[1] <= y && b[1] > y) || (b[1] <= y && a[1] > y)) {
          xs.push(a[0] + ((y - a[1]) / (b[1] - a[1])) * (b[0] - a[0]));
        }
      }
      xs.sort((a, b) => a - b);
      for (let k = 0; k < xs.length; k += 2) {
        if (k + 1 >= xs.length) break;
        const x0 = Math.max(0, Math.floor(xs[k]));
        const x1 = Math.min(this.w - 1, Math.ceil(xs[k + 1]));
        for (let x = x0; x <= x1; x++) this.blend(x, y, col);
      }
    }
  }
  // Crisp gothic dark outline around opaque pixels (never outlines translucent shadows/glows)
  addOutline(outlineCol = PAL.obsidian, minAlpha = 215) {
    const copy = new Uint8Array(this.data);
    const dirs = [[-1, 0], [1, 0], [0, -1], [0, 1]];
    for (let y = 0; y < this.h; y++) {
      for (let x = 0; x < this.w; x++) {
        const i = this.idx(x, y);
        if (copy[i + 3] >= minAlpha) continue;
        let adj = false;
        for (const [dx, dy] of dirs) {
          const nx = x + dx, ny = y + dy;
          if (this.inBounds(nx, ny) && copy[this.idx(nx, ny) + 3] >= minAlpha) { adj = true; break; }
        }
        if (adj) this.set(x, y, outlineCol);
      }
    }
  }
  // Draw organic gothic blood drips hanging downwards
  bloodDrip(x, y, len, width = 1.5, col = PAL.crimson) {
    for (let dy = 0; dy <= len; dy++) {
      const t = dy / Math.max(1, len);
      const r = t > 0.72 ? width * (0.7 + (t - 0.72) * 1.2) : width * (1 - t * 0.42);
      const c = lerpCol(PAL.driedBlood, col, 0.25 + t * 0.75);
      this.ellipse(x, y + dy, Math.max(0.75, r), Math.max(0.75, r), c);
    }
    this.blend(x - 0.5, y + len - 1, PAL.scarletGlow);
  }
  save(relPath) {
    const full = path.join(outRoot, relPath);
    fs.mkdirSync(path.dirname(full), { recursive: true });
    fs.writeFileSync(full, encodePng(this.w, this.h, this.data));
  }
}

// Helper: gothic heart shape
export function drawHeart(c, cx, cy, size, mainCol, hiCol = PAL.scarletGlow, darkCol = PAL.driedBlood) {
  const x0 = Math.floor(cx - size * 1.4), x1 = Math.ceil(cx + size * 1.4);
  const y0 = Math.floor(cy - size * 1.4), y1 = Math.ceil(cy + size * 1.5);
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) {
      const nx = (x - cx) / size;
      const ny = -(y - cy) / size; // flip Y so heart points downward in PNG
      const eq = Math.pow(nx * nx + ny * ny - 0.65, 3) - nx * nx * Math.pow(ny, 3) * 1.25;
      if (eq <= 0) {
        const shadeT = Math.max(0, Math.min(1, (-nx * 0.45 + ny * 0.55) + 0.5));
        let col = lerpCol(darkCol, mainCol, shadeT);
        if (nx < -0.1 && nx > -0.55 && ny > 0.15 && ny < 0.55) col = lerpCol(col, hiCol, 0.65);
        c.blend(x, y, col);
      }
    }
  }
}
