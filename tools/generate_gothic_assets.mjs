#!/usr/bin/env node
// Crimson Campus — Gothic & Bloody 2D Asset Generator
// Generates all cohesive dark gothic / bloody PNG assets into Assets/Resources/GothicArt/
// Zero external dependencies (Node.js built-in fs, path, zlib).

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_ROOT = path.join(ROOT, 'Assets', 'Resources', 'GothicArt');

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
function encodePng(w, h, rgba) {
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
function hash2(x, y, seed = 1337) {
  let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(seed, 1442695041);
  h = (h ^ (h >>> 13)) * 1274126177;
  return ((h ^ (h >>> 16)) >>> 0) / 4294967295;
}
function smoothstep(t) { return t * t * (3 - 2 * t); }
function valueNoise(x, y, seed = 1337, periodX = 0, periodY = 0) {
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
function fbm(x, y, octaves = 4, seed = 1337, periodX = 0, periodY = 0) {
  let sum = 0, amp = 0.5, freq = 1, norm = 0;
  for (let i = 0; i < octaves; i++) {
    sum += amp * valueNoise(x * freq, y * freq, seed + i * 97, periodX * freq, periodY * freq);
    norm += amp;
    amp *= 0.5;
    freq *= 2;
  }
  return sum / norm;
}

function hex(str, a = 255) {
  const s = str.replace('#', '');
  return [
    parseInt(s.slice(0, 2), 16),
    parseInt(s.slice(2, 4), 16),
    parseInt(s.slice(4, 6), 16),
    a
  ];
}
function lerpCol(c1, c2, t) {
  const k = Math.max(0, Math.min(1, t));
  return [
    Math.round(c1[0] + (c2[0] - c1[0]) * k),
    Math.round(c1[1] + (c2[1] - c1[1]) * k),
    Math.round(c1[2] + (c2[2] - c1[2]) * k),
    Math.round(c1[3] + (c2[3] - c1[3]) * k)
  ];
}
function shade(c, factor) {
  return [
    Math.max(0, Math.min(255, Math.round(c[0] * factor))),
    Math.max(0, Math.min(255, Math.round(c[1] * factor))),
    Math.max(0, Math.min(255, Math.round(c[2] * factor))),
    c[3]
  ];
}
function withAlpha(c, a) { return [c[0], c[1], c[2], Math.max(0, Math.min(255, Math.round(a)))]; }

// Gothic & Bloody master palette
const PAL = {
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
class Canvas {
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
    const full = path.join(OUT_ROOT, relPath);
    fs.mkdirSync(path.dirname(full), { recursive: true });
    fs.writeFileSync(full, encodePng(this.w, this.h, this.data));
  }
}

// Helper: gothic heart shape
function drawHeart(c, cx, cy, size, mainCol, hiCol = PAL.scarletGlow, darkCol = PAL.driedBlood) {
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

// ============================================================================
// 1. BLOOD VIGNETTE OVERLAY (640x360) — FOR FOLLOWER FRENZY RED SCREEN FX
// ============================================================================
function genBloodVignette() {
  const W = 640, H = 360;
  const c = new Canvas(W, H);

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      // Normalized elliptical distance from screen center
      const nx = (x / W - 0.5) * 2;
      const ny = (y / H - 0.5) * 2;
      const rEll = Math.sqrt(nx * nx * 0.92 + ny * ny * 1.12);
      const rBox = Math.max(Math.abs(nx), Math.abs(ny));
      const edge = rEll * 0.58 + rBox * 0.42;

      // Organic gothic smoky blood turbulence
      const n1 = fbm(x * 0.018, y * 0.018, 4, 401);
      const n2 = fbm(x * 0.055, y * 0.055, 3, 733);
      // Organic vein ridges: 1 - abs(2*noise - 1)
      const veinField = Math.pow(1 - Math.abs(n2 * 2 - 1), 4.2);

      // Edge creep threshold: completely clear in center (edge < 0.46)
      const creep = edge + (n1 - 0.5) * 0.34;
      let alpha = 0;
      if (creep > 0.46) {
        const t = Math.min(1, (creep - 0.46) / 0.62);
        alpha = Math.pow(t, 1.55) * 0.88;
      }

      // Add branching arterial blood veins creeping further in from edges
      if (edge > 0.42) {
        const vt = Math.min(1, (edge - 0.42) / 0.55);
        alpha = Math.min(1, alpha + veinField * vt * 0.72);
      }

      // Vertical blood drips from top edge
      const dripWave = fbm(x * 0.065, 1.7, 3, 919);
      const dripLen = 18 + Math.pow(dripWave, 2.2) * 115;
      if (y < dripLen) {
        const dt = 1 - y / dripLen;
        const dripMask = Math.pow(fbm(x * 0.14, y * 0.015, 2, 121), 1.8);
        if (dripMask > 0.36) {
          const da = Math.min(1, (dripMask - 0.36) * 2.4) * Math.pow(dt, 0.55) * 0.78;
          alpha = Math.max(alpha, da);
        }
      }

      if (alpha > 0.01) {
        // Color deepens from vivid arterial crimson near inner rim to dark dried venous black-red at outer corners
        const depth = Math.min(1, Math.max(0, (edge - 0.55) / 0.65));
        let col = lerpCol(hex('#c80e2b'), hex('#320209'), depth * 0.8 + (1 - n1) * 0.25);
        if (veinField > 0.55 && edge > 0.5) col = lerpCol(col, hex('#ff1e42'), 0.45);
        c.set(x, y, withAlpha(col, alpha * 255));
      }
    }
  }

  // Add subtle gothic blood splatters near the 4 corners
  const corners = [
    [34, 28], [76, 48], [W - 38, 30], [W - 82, 54],
    [42, H - 30], [92, H - 46], [W - 44, H - 28], [W - 96, H - 44],
    [18, H * 0.5], [W - 18, H * 0.5], [W * 0.25, 16], [W * 0.75, 18]
  ];
  for (let i = 0; i < corners.length; i++) {
    const [sx, sy] = corners[i];
    for (let k = 0; k < 14; k++) {
      const a = hash2(i, k, 505) * Math.PI * 2;
      const dist = Math.pow(hash2(k, i, 606), 0.7) * 34;
      const r = 1.5 + hash2(i + k, k, 707) * 5.2;
      const col = lerpCol(PAL.driedBlood, PAL.crimson, hash2(k, k, 808));
      c.ellipse(sx + Math.cos(a) * dist, sy + Math.sin(a) * dist, r, r * (0.7 + hash2(i, k, 909) * 0.6), withAlpha(col, 165), 0.35);
    }
  }

  c.save('UI/blood_vignette.png');
}

// ============================================================================
// 2. GOTHIC UI PANELS, BUTTONS, SLOTS & CREST
// ============================================================================
function genHudPanels() {
  // 9-slice Gothic Obsidian & Wrought-Iron Panel (96x96)
  {
    const S = 96;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        // Subtle dark crimson gothic damask noise inside
        const d = ((x ^ y) & 7) === 0 ? 1 : 0;
        const n = fbm(x * 0.08, y * 0.08, 3, 101);
        const vig = Math.max(Math.abs(x / S - 0.5), Math.abs(y / S - 0.5)) * 2;
        let col = lerpCol(hex('#130712', 232), hex('#08030a', 246), vig * 0.75 + n * 0.25);
        if (d) col = lerpCol(col, hex('#2e0918', 240), 0.35);
        c.set(x, y, col);
      }
    }
    // Outer obsidian border + wrought iron rim + inner crimson hair-line
    c.rect(0, 0, S, 2, PAL.obsidian);
    c.rect(0, S - 2, S, 2, PAL.obsidian);
    c.rect(0, 0, 2, S, PAL.obsidian);
    c.rect(S - 2, 0, 2, S, PAL.obsidian);

    c.rect(2, 2, S - 4, 2, PAL.ironLight);
    c.rect(2, S - 4, S - 4, 2, PAL.ironDark);
    c.rect(2, 2, 2, S - 4, PAL.ironMid);
    c.rect(S - 4, 2, 2, S - 4, PAL.ironDark);

    c.rect(5, 5, S - 10, 1, withAlpha(PAL.venous, 210));
    c.rect(5, S - 6, S - 10, 1, withAlpha(PAL.driedBlood, 190));
    c.rect(5, 5, 1, S - 10, withAlpha(PAL.venous, 190));
    c.rect(S - 6, 5, 1, S - 10, withAlpha(PAL.driedBlood, 190));

    // Ornate corner gothic iron brackets + crimson ruby rivets
    const drawCorner = (cx, cy, sx, sy) => {
      for (let k = 0; k < 12; k++) {
        c.set(cx + sx * k, cy + sy * 2, PAL.silver);
        c.set(cx + sx * 2, cy + sy * k, PAL.silver);
        c.set(cx + sx * k, cy + sy * 3, PAL.ironMid);
        c.set(cx + sx * 3, cy + sy * k, PAL.ironMid);
      }
      c.rect(cx + (sx > 0 ? 4 : -7), cy + (sy > 0 ? 4 : -7), 4, 4, PAL.crimson);
      c.set(cx + (sx > 0 ? 5 : -6), cy + (sy > 0 ? 5 : -6), PAL.scarletGlow);
    };
    drawCorner(0, 0, 1, 1);
    drawCorner(S - 1, 0, -1, 1);
    drawCorner(0, S - 1, 1, -1);
    drawCorner(S - 1, S - 1, -1, -1);

    // Subtle blood drips & twin gothic vampire fangs along top rim
    c.bloodDrip(22, 4, 9, 1.3, PAL.crimson);
    c.bloodDrip(25, 4, 5, 1.0, PAL.venous);
    c.bloodDrip(S - 24, 4, 11, 1.4, PAL.crimson);
    // Twin razor-sharp ivory vampire canines hanging from upper iron bar
    c.poly([[35, 5], [39, 5], [37, 15]], PAL.bone);
    c.line(37, 5, 37, 15, hex('#ffffff'), 0.5);
    c.poly([[S - 39, 5], [S - 35, 5], [S - 37, 15]], PAL.bone);
    c.line(S - 37, 5, S - 37, 15, hex('#ffffff'), 0.5);
    c.set(37, 15, PAL.arterial);
    c.set(S - 37, 15, PAL.arterial);
    c.save('UI/hud_panel.png');
  }

  // Gothic Ability Slot (64x64)
  {
    const S = 64;
    const c = new Canvas(S, S);
    for (let y = 3; y < S - 3; y++) {
      for (let x = 3; x < S - 3; x++) {
        const d = Math.hypot((x - S / 2) / (S / 2), (y - S / 2) / (S / 2));
        const col = lerpCol(hex('#1c0916', 238), hex('#09030a', 248), Math.min(1, d * 0.9));
        c.set(x, y, col);
      }
    }
    // Bevelled wrought iron border
    c.rect(2, 2, S - 4, 2, PAL.ironLight);
    c.rect(2, S - 4, S - 4, 2, PAL.ironDark);
    c.rect(2, 2, 2, S - 4, PAL.ironMid);
    c.rect(S - 4, 2, 2, S - 4, PAL.ironDark);
    // Inner crimson hairline
    c.rect(5, 5, S - 10, 1, PAL.venous);
    c.rect(5, S - 6, S - 10, 1, PAL.driedBlood);
    c.rect(5, 5, 1, S - 10, PAL.venous);
    c.rect(S - 6, 5, 1, S - 10, PAL.driedBlood);
    // Pointed gothic spikes at 4 midpoints
    c.poly([[S / 2 - 4, 2], [S / 2, 0], [S / 2 + 4, 2]], PAL.silver);
    c.poly([[S / 2 - 4, S - 2], [S / 2, S - 1], [S / 2 + 4, S - 2]], PAL.ironMid);
    c.rect(4, 4, 3, 3, PAL.crimson);
    c.rect(S - 7, 4, 3, 3, PAL.crimson);
    c.rect(4, S - 7, 3, 3, PAL.venous);
    c.rect(S - 7, S - 7, 3, 3, PAL.venous);
    c.addOutline(PAL.obsidian);
    c.save('UI/hud_slot.png');
  }

  // Gothic Buttons (blood, gold, dark) 128x40
  const makeBtn = (name, topCol, botCol, borderCol, accentCol) => {
    const W = 128, H = 40;
    const c = new Canvas(W, H);
    for (let y = 2; y < H - 2; y++) {
      const t = y / H;
      for (let x = 2; x < W - 2; x++) {
        const n = (fbm(x * 0.12, y * 0.12, 2, 33) - 0.5) * 0.12;
        c.set(x, y, lerpCol(topCol, botCol, t + n));
      }
    }
    c.rect(0, 0, W, 2, PAL.obsidian);
    c.rect(0, H - 2, W, 2, PAL.obsidian);
    c.rect(0, 0, 2, H, PAL.obsidian);
    c.rect(W - 2, 0, 2, H, PAL.obsidian);
    c.rect(2, 2, W - 4, 2, borderCol);
    c.rect(2, H - 4, W - 4, 2, shade(borderCol, 0.5));
    c.rect(2, 2, 2, H - 4, shade(borderCol, 0.8));
    c.rect(W - 4, 2, 2, H - 4, shade(borderCol, 0.5));
    // Corner gothic rivets
    c.rect(4, 4, 3, 3, accentCol);
    c.rect(W - 7, 4, 3, 3, accentCol);
    c.rect(4, H - 7, 3, 3, accentCol);
    c.rect(W - 7, H - 7, 3, 3, accentCol);
    c.save(`UI/${name}.png`);
  };
  makeBtn('hud_btn_blood', hex('#8f0d24', 245), hex('#3b0510', 250), PAL.arterial, PAL.scarletGlow);
  makeBtn('hud_btn_blood_hover', hex('#c41230', 250), hex('#590717', 252), PAL.scarletGlow, PAL.bone);
  makeBtn('hud_btn_gold', hex('#8c5b19', 245), hex('#3d2409', 250), PAL.goldBright, PAL.bone);
  makeBtn('hud_btn_gold_hover', hex('#b87c24', 250), hex('#59350e', 252), PAL.bone, PAL.goldBright);
  makeBtn('hud_btn_dark', hex('#24162b', 236), hex('#0e0713', 245), PAL.ironLight, PAL.crimson);
  makeBtn('hud_btn_dark_hover', hex('#3b1a36', 245), hex('#1c0a1d', 250), PAL.crimson, PAL.scarletGlow);

  // Bloody Hover Overlay Frame (96x96, 9-slice transparent center, arterial blood glow + corner splatters + drips)
  {
    const S = 96;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = Math.min(x, S - 1 - x);
        const dy = Math.min(y, S - 1 - y);
        const dEdge = Math.min(dx, dy);
        if (dEdge < 14) {
          const n = fbm(x * 0.14, y * 0.14, 3, 913);
          const t = 1 - dEdge / 14;
          const a = Math.pow(t, 1.35) * (0.55 + n * 0.45);
          const col = lerpCol(PAL.venous, PAL.arterial, t * 0.8 + n * 0.25);
          c.set(x, y, withAlpha(col, a * 235));
        }
      }
    }
    // Crisp glowing crimson rim
    c.rect(0, 0, S, 2, PAL.arterial);
    c.rect(0, S - 2, S, 2, PAL.crimson);
    c.rect(0, 0, 2, S, PAL.arterial);
    c.rect(S - 2, 0, 2, S, PAL.crimson);
    c.rect(2, 2, S - 4, 1, withAlpha(PAL.scarletGlow, 210));
    // Bloody splatters & hanging drips along top & bottom edges
    c.bloodDrip(16, 2, 13, 1.5, PAL.arterial);
    c.bloodDrip(20, 2, 7, 1.1, PAL.crimson);
    c.bloodDrip(S - 18, 2, 15, 1.6, PAL.arterial);
    c.bloodDrip(S - 23, 2, 8, 1.1, PAL.venous);
    c.bloodDrip(S / 2 - 4, 2, 10, 1.2, PAL.crimson);
    // Corner blood beads
    for (const [cx, cy] of [[6, 6], [S - 7, 6], [6, S - 7], [S - 7, S - 7]]) {
      c.ellipse(cx, cy, 4.5, 4.5, withAlpha(PAL.arterial, 200), 0.4);
      c.set(cx - 1, cy - 1, PAL.scarletGlow);
    }
    c.save('UI/hud_hover_blood.png');
  }

  // Gothic Vampire Crest (160x160) for Death Overlay & Grimoire
  {
    const S = 160;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    // Crimson blood halo behind crest
    c.ellipse(cx, cy, 62, 62, withAlpha(PAL.driedBlood, 150), 0.7);
    c.ring(cx, cy, 56, 3, PAL.venous);
    c.ring(cx, cy, 48, 1.5, PAL.ironLight);
    // Spread gothic bat wings
    for (const side of [-1, 1]) {
      const wing = [
        [cx + side * 8, cy + 4],
        [cx + side * 38, cy - 30],
        [cx + side * 72, cy - 18],
        [cx + side * 56, cy + 2],
        [cx + side * 64, cy + 20],
        [cx + side * 42, cy + 16],
        [cx + side * 36, cy + 32],
        [cx + side * 20, cy + 18],
        [cx + side * 8, cy + 22]
      ];
      c.poly(wing, PAL.ironDark);
      const inner = wing.map(([wx, wy], i) => i === 0 ? [wx, wy] : [cx + (wx - cx) * 0.85, cy + (wy - cy) * 0.82 + 4]);
      c.poly(inner, PAL.driedBlood);
      c.line(cx + side * 8, cy + 4, cx + side * 70, cy - 18, PAL.ironLight, 1.2);
      c.line(cx + side * 38, cy - 28, cx + side * 42, cy + 16, PAL.ironMid, 1.0);
    }
    // Ornate blood chalice in center
    c.poly([[cx - 22, cy - 28], [cx + 22, cy - 28], [cx + 14, cy + 4], [cx - 14, cy + 4]], PAL.ironMid);
    c.poly([[cx - 18, cy - 24], [cx + 18, cy - 24], [cx + 11, cy + 1], [cx - 11, cy + 1]], PAL.ironDark);
    c.rect(cx - 24, cy - 31, 48, 5, PAL.goldMid);
    c.rect(cx - 5, cy + 4, 10, 26, PAL.goldDark);
    c.poly([[cx - 20, cy + 38], [cx + 20, cy + 38], [cx + 12, cy + 28], [cx - 12, cy + 28]], PAL.goldMid);
    // Overflowing arterial blood inside chalice & dripping down
    c.ellipse(cx, cy - 25, 19, 5, PAL.crimson);
    c.ellipse(cx - 4, cy - 26, 8, 2, PAL.scarletGlow);
    c.bloodDrip(cx - 12, cy - 24, 28, 2.2, PAL.arterial);
    c.bloodDrip(cx + 9, cy - 24, 22, 1.9, PAL.crimson);
    c.bloodDrip(cx, cy + 38, 18, 2.0, PAL.arterial);
    // Center ruby jewel on chalice
    drawHeart(c, cx, cy - 10, 8, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
    // Bold ivory vampire canines framing the upper chalice with dripping blood
    c.poly([[cx - 21, cy - 29], [cx - 11, cy - 29], [cx - 16, cy - 6]], PAL.bone);
    c.poly([[cx - 19, cy - 28], [cx - 15, cy - 28], [cx - 16, cy - 10]], hex('#ffffff'));
    c.poly([[cx + 11, cy - 29], [cx + 21, cy - 29], [cx + 16, cy - 6]], PAL.bone);
    c.poly([[cx + 15, cy - 28], [cx + 19, cy - 28], [cx + 16, cy - 10]], hex('#ffffff'));
    c.bloodDrip(cx - 16, cy - 8, 12, 1.5, PAL.arterial);
    c.bloodDrip(cx + 16, cy - 8, 10, 1.5, PAL.arterial);
    c.addOutline(PAL.obsidian);
    c.save('UI/gothic_crest.png');
  }

  // Ornate Gothic Threat Gauge Frame (220x22)
  {
    const W = 220, H = 22;
    const c = new Canvas(W, H);
    const outline = hex('#0b0410');

    // Recessed translucent dark gothic track interior
    for (let y = 4; y < H - 4; y++) {
      const vt = (y - 4) / (H - 8);
      for (let x = 8; x < W - 8; x++) {
        const edge = Math.min(x - 8, W - 9 - x) / 16;
        const shadeT = Math.min(1, edge);
        const col = lerpCol(hex('#0a030c', 225), hex('#19091a', 190), vt * 0.5 + shadeT * 0.5);
        c.set(x, y, col);
      }
    }

    // Outer wrought-iron & antique gold horizontal rails
    c.rect(7, 1, W - 14, 3, PAL.ironDark);
    c.rect(8, 2, W - 16, 1, PAL.ironLight);
    c.rect(7, H - 4, W - 14, 3, PAL.ironDark);
    c.rect(8, H - 3, W - 16, 1, PAL.ironMid);

    // Antique gold inner trim hairlines
    c.rect(9, 4, W - 18, 1, PAL.goldDark);
    c.rect(9, H - 5, W - 18, 1, PAL.goldDark);
    c.rect(14, 4, W - 28, 1, withAlpha(PAL.goldMid, 180));

    // Left & right pointed gothic wrought-iron & gold endcaps
    c.poly([[1, H / 2], [7, 1], [11, 3], [9, H / 2], [11, H - 3], [7, H - 1]], PAL.ironMid);
    c.poly([[3, H / 2], [7, 3], [9, 5], [7, H / 2], [9, H - 5], [7, H - 3]], PAL.goldMid);
    c.set(5, Math.floor(H / 2), PAL.arterial);
    c.set(6, Math.floor(H / 2), PAL.scarletGlow);

    c.poly([[W - 2, H / 2], [W - 8, 1], [W - 12, 3], [W - 10, H / 2], [W - 12, H - 3], [W - 8, H - 1]], PAL.ironMid);
    c.poly([[W - 4, H / 2], [W - 8, 3], [W - 10, 5], [W - 8, H / 2], [W - 10, H - 5], [W - 8, H - 3]], PAL.goldMid);
    c.set(W - 6, Math.floor(H / 2), PAL.arterial);
    c.set(W - 7, Math.floor(H / 2), PAL.scarletGlow);

    // 4 subtle tier divider ticks & corner crimson rivets
    for (let i = 1; i <= 4; i++) {
      const tx = Math.round(10 + (W - 20) * (i / 5));
      c.rect(tx, 2, 2, 4, PAL.goldBright);
      c.rect(tx, H - 6, 2, 4, PAL.goldMid);
    }
    for (const [rx, ry] of [[11, 2], [W - 13, 2], [11, H - 4], [W - 13, H - 4]]) {
      c.rect(rx, ry, 2, 2, PAL.crimson);
      c.set(rx, ry, PAL.scarletGlow);
    }

    // Center top gothic fang/crown crest accent
    const mx = Math.floor(W / 2);
    c.poly([[mx - 5, 2], [mx, 0], [mx + 5, 2], [mx, 5]], PAL.goldBright);
    c.set(mx, 2, PAL.arterial);

    c.addOutline(outline, 200);
    c.save('UI/threat_bar_frame.png');
  }
}

// ============================================================================
// 3. GOTHIC BLOODY UI ICONS (32x32)
// ============================================================================
function genUiIcons() {
  const icons = {
    blood(c) {
      // Glossy crimson blood droplet with ornate dark iron teardrop rim
      for (let y = 3; y < 29; y++) {
        const t = (y - 3) / 26;
        const halfW = t < 0.65 ? Math.pow(t / 0.65, 1.15) * 9.5 : Math.sqrt(Math.max(0, 1 - Math.pow((t - 0.65) / 0.35, 2))) * 9.5;
        for (let x = Math.floor(16 - halfW); x <= Math.ceil(16 + halfW); x++) {
          const nx = (x - 16) / Math.max(1, halfW);
          let col = lerpCol(PAL.driedBlood, PAL.arterial, 0.55 - nx * 0.45 + (1 - t) * 0.2);
          if (nx < -0.25 && nx > -0.65 && t > 0.4 && t < 0.72) col = lerpCol(col, PAL.bone, 0.7);
          c.blend(x, y, col);
        }
      }
      c.bloodDrip(16, 26, 4, 1.2, PAL.arterial);
    },
    heart(c) {
      drawHeart(c, 16, 15, 10.5, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
      // Black iron thorns wrapped across heart
      c.line(6, 12, 26, 18, PAL.ironDark, 1.2);
      c.line(7, 20, 25, 11, PAL.ironDark, 1.1);
      c.line(11, 13, 9, 9, PAL.silver, 0.7);
      c.line(21, 16, 24, 12, PAL.silver, 0.7);
      c.bloodDrip(16, 23, 6, 1.4, PAL.crimson);
    },
    star(c) {
      // Gothic 4-point crimson vampire star / allure crown
      c.poly([[16, 2], [19, 12], [29, 16], [19, 20], [16, 30], [13, 20], [3, 16], [13, 12]], PAL.crimson);
      c.poly([[16, 6], [18, 13], [25, 16], [18, 19], [16, 26], [14, 19], [7, 16], [14, 13]], PAL.scarletGlow);
      c.ellipse(16, 16, 3.5, 3.5, PAL.bone);
      c.line(8, 8, 24, 24, withAlpha(PAL.goldBright, 200), 0.8);
      c.line(24, 8, 8, 24, withAlpha(PAL.goldBright, 200), 0.8);
    },
    rose(c) {
      // Thorny blood rose
      c.line(16, 16, 16, 29, hex('#1d3d24'), 1.5);
      c.poly([[16, 23], [9, 20], [12, 26]], hex('#295232'));
      c.poly([[16, 25], [23, 22], [20, 27]], hex('#1d3d24'));
      c.ellipse(16, 12, 9, 8, PAL.driedBlood);
      c.ellipse(16, 11, 7, 6, PAL.crimson);
      c.ellipse(15, 10, 4.5, 4, PAL.arterial);
      c.ellipse(16, 10, 2, 2, PAL.scarletGlow);
      c.bloodDrip(21, 16, 7, 1.2, PAL.arterial);
    },
    eye(c) {
      // Hypnotic glowing ruby vampire eye
      c.poly([[2, 16], [9, 8], [16, 6], [23, 8], [30, 16], [23, 24], [16, 26], [9, 24]], PAL.bone);
      c.ellipse(16, 16, 7, 7, PAL.venous);
      c.ellipse(16, 16, 5.5, 5.5, PAL.arterial);
      c.ellipse(16, 16, 2.2, 5.2, PAL.obsidian); // vertical vampire slit pupil
      c.ellipse(13, 13, 1.8, 1.8, PAL.bone);
      c.bloodDrip(10, 22, 6, 1.2, PAL.crimson);
    },
    cape(c) {
      c.poly([[7, 6], [25, 6], [29, 27], [16, 24], [3, 27]], PAL.ironDark);
      c.poly([[9, 9], [23, 9], [25, 25], [16, 22], [7, 25]], PAL.venous);
      c.poly([[5, 4], [12, 9], [8, 12]], PAL.crimson);
      c.poly([[27, 4], [20, 9], [24, 12]], PAL.crimson);
      c.rect(12, 8, 8, 3, PAL.goldBright);
    },
    wings(c) {
      for (const s of [-1, 1]) {
        c.poly([[16, 14], [16 + s * 13, 6], [16 + s * 14, 18], [16 + s * 9, 24], [16 + s * 6, 19], [16 + s * 3, 23]], PAL.ironDark);
        c.poly([[16 + s * 2, 15], [16 + s * 11, 9], [16 + s * 11, 17], [16 + s * 8, 21]], PAL.venous);
      }
      c.ellipse(16, 16, 3.5, 5, PAL.obsidian);
      c.set(15, 14, PAL.arterial); c.set(17, 14, PAL.arterial);
    },
    bat(c) {
      for (const s of [-1, 1]) {
        c.poly([[16, 13], [16 + s * 7, 6], [16 + s * 14, 10], [16 + s * 12, 20], [16 + s * 7, 17], [16 + s * 4, 22]], PAL.ironDark);
        c.poly([[16 + s * 2, 14], [16 + s * 7, 9], [16 + s * 12, 12], [16 + s * 10, 18]], PAL.crimson);
      }
      c.ellipse(16, 15, 4, 5.5, PAL.voidDark);
      c.poly([[13, 10], [14, 5], [15, 10]], PAL.ironDark);
      c.poly([[17, 10], [18, 5], [19, 10]], PAL.ironDark);
      c.rect(14, 13, 2, 2, PAL.scarletGlow);
      c.rect(17, 13, 2, 2, PAL.scarletGlow);
      c.set(15, 17, PAL.bone); c.set(17, 17, PAL.bone);
    },
    sacrifice(c) {
      // Glowing pentagram + dripping crimson dagger
      c.ring(16, 16, 12.5, 1.8, PAL.crimson);
      const pts = [];
      for (let i = 0; i < 5; i++) {
        const a = -Math.PI / 2 + i * (Math.PI * 2 / 5);
        pts.push([16 + Math.cos(a) * 11, 16 + Math.sin(a) * 11]);
      }
      for (let i = 0; i < 5; i++) c.line(pts[i][0], pts[i][1], pts[(i + 2) % 5][0], pts[(i + 2) % 5][1], PAL.arterial, 0.9);
      // Dagger vertical
      c.poly([[16, 3], [19, 17], [16, 26], [13, 17]], PAL.silver);
      c.poly([[16, 17], [19, 17], [16, 26]], PAL.crimson);
      c.rect(10, 9, 12, 3, PAL.goldMid);
      c.rect(14, 4, 4, 6, PAL.goldDark);
      c.bloodDrip(16, 25, 5, 1.2, PAL.arterial);
    },
    boots(c) {
      c.poly([[10, 5], [19, 5], [19, 20], [26, 23], [26, 27], [9, 27]], PAL.ironDark);
      c.rect(11, 7, 7, 12, PAL.ironMid);
      c.rect(10, 5, 9, 3, PAL.crimson);
      c.rect(18, 22, 7, 4, PAL.venous);
    },
    hunter(c) {
      // Van Helsing wide hat + silver cross
      c.ellipse(16, 14, 13, 3.5, PAL.ironDark);
      c.poly([[9, 14], [11, 5], [21, 5], [23, 14]], PAL.slateMid);
      c.rect(10, 11, 12, 2, PAL.crimson);
      c.rect(14, 17, 4, 12, PAL.silver);
      c.rect(10, 20, 12, 3, PAL.silver);
      c.rect(15, 18, 2, 10, PAL.bone);
    },
    wolf(c) {
      // Fierce werewolf silhouette with glowing eyes & blood fangs
      c.poly([[7, 24], [6, 12], [9, 4], [13, 11], [19, 11], [23, 4], [26, 12], [25, 24], [16, 28]], PAL.slateMid);
      c.poly([[9, 22], [9, 13], [23, 13], [23, 22], [16, 26]], PAL.ironDark);
      c.rect(10, 15, 4, 2, PAL.goldBright);
      c.rect(18, 15, 4, 2, PAL.goldBright);
      c.poly([[11, 21], [13, 26], [14, 21]], PAL.bone);
      c.poly([[18, 21], [19, 26], [21, 21]], PAL.bone);
      c.bloodDrip(13, 25, 4, 1.1, PAL.arterial);
      c.bloodDrip(19, 25, 4, 1.1, PAL.arterial);
    },
    grimoire(c) {
      // Bloody leather gothic grimoire book
      c.rect(6, 4, 20, 24, PAL.driedBlood);
      c.rect(8, 5, 17, 22, PAL.venous);
      c.rect(6, 4, 4, 24, PAL.ironDark);
      c.rect(9, 7, 14, 18, PAL.obsidian);
      c.rect(10, 8, 12, 16, PAL.driedBlood);
      // Gold clasp & blood cross
      c.rect(24, 13, 3, 6, PAL.goldBright);
      c.rect(15, 10, 2, 12, PAL.goldBright);
      c.rect(12, 13, 8, 2, PAL.goldBright);
      c.bloodDrip(19, 25, 5, 1.1, PAL.arterial);
    },
    sound_on(c) {
      c.poly([[6, 12], [12, 12], [18, 6], [18, 26], [12, 20], [6, 20]], PAL.silver);
      c.line(21, 11, 23, 16, PAL.crimson, 1.2);
      c.line(23, 16, 21, 21, PAL.crimson, 1.2);
      c.line(25, 8, 28, 16, PAL.arterial, 1.2);
      c.line(28, 16, 25, 24, PAL.arterial, 1.2);
    },
    sound_off(c) {
      c.poly([[6, 12], [12, 12], [18, 6], [18, 26], [12, 20], [6, 20]], PAL.ironLight);
      c.line(21, 11, 28, 21, PAL.arterial, 1.4);
      c.line(28, 11, 21, 21, PAL.arterial, 1.4);
    },
    fangs(c) {
      // Dark gothic crimson upper lip arch
      c.poly([[3, 11], [10, 5], [16, 7], [22, 5], [29, 11], [25, 13], [16, 11], [7, 13]], PAL.driedBlood);
      c.poly([[5, 10], [11, 6], [16, 8], [21, 6], [27, 10], [24, 11], [16, 10], [8, 11]], PAL.crimson);
      // Small incisors between the two long canines
      c.rect(13, 11, 2, 3, PAL.bone);
      c.rect(17, 11, 2, 3, shade(PAL.bone, 0.92));
      // Razor-sharp tapering twin ivory vampire canines
      c.poly([[7, 11], [12, 11], [9, 25]], PAL.bone);
      c.line(9, 11, 9, 24, hex('#ffffff'), 0.6);
      c.poly([[20, 11], [25, 11], [23, 25]], PAL.bone);
      c.line(23, 11, 23, 24, hex('#ffffff'), 0.6);
      // Fresh arterial blood drops at the sharp fang tips
      c.set(9, 25, PAL.arterial);
      c.bloodDrip(9, 25, 4, 1.0, PAL.arterial);
      c.set(23, 25, PAL.arterial);
      c.bloodDrip(23, 25, 5, 1.0, PAL.arterial);
    },
    threat(c) {
      // Gothic crimson skull with blazing arterial eye sockets & warning horns
      c.ellipse(16, 13, 10, 9, PAL.bone);
      c.ellipse(16, 12, 8.5, 7, hex('#fff6f2'));
      c.rect(10, 19, 12, 7, PAL.bone);
      c.rect(11, 20, 10, 5, shade(PAL.bone, 0.85));
      // Crown cracks & blood streak
      c.line(16, 4, 18, 9, PAL.driedBlood, 0.9);
      c.bloodDrip(18, 7, 6, 1.0, PAL.crimson);
      // Blazing arterial eye sockets
      c.ellipse(12, 14, 3.2, 3.0, PAL.obsidian);
      c.ellipse(20, 14, 3.2, 3.0, PAL.obsidian);
      c.ellipse(12, 14, 2.0, 1.8, PAL.arterial);
      c.ellipse(20, 14, 2.0, 1.8, PAL.arterial);
      c.set(12, 13, PAL.goldBright);
      c.set(20, 13, PAL.goldBright);
      // Nasal cavity & fanged jaw teeth
      c.poly([[16, 16], [14, 20], [18, 20]], PAL.obsidian);
      for (const tx of [12, 15, 18, 20]) c.rect(tx, 22, 1, 4, PAL.obsidian);
      // Crimson threat spikes flanking skull
      c.poly([[4, 9], [8, 12], [6, 16]], PAL.crimson);
      c.poly([[28, 9], [24, 12], [26, 16]], PAL.crimson);
    },
    prestige(c) {
      // Eternal Rose & Antique-Gold Prestige Crest
      c.ring(16, 16, 12.5, 1.8, PAL.goldMid);
      c.ring(16, 16, 11.2, 0.8, PAL.goldBright);
      // Radiant gold rays
      for (let i = 0; i < 8; i++) {
        const a = (i / 8) * Math.PI * 2;
        c.line(16 + Math.cos(a) * 9, 16 + Math.sin(a) * 9, 16 + Math.cos(a) * 14, 16 + Math.sin(a) * 14, PAL.goldBright, 0.9);
      }
      // Eternal crimson rose at center
      c.ellipse(16, 16, 7.5, 7.2, PAL.driedBlood);
      c.ellipse(16, 15.5, 5.8, 5.5, PAL.crimson);
      c.ellipse(15.5, 15, 3.8, 3.5, PAL.arterial);
      c.ellipse(16, 14.5, 1.8, 1.8, PAL.scarletGlow);
      c.set(15, 14, PAL.bone);
    },
    ascend(c) {
      // Ascending gilded vampire wings & crimson ascension pillar
      c.rect(14, 5, 4, 24, PAL.venous);
      c.rect(15, 4, 2, 24, PAL.goldBright);
      // Upward gothic chevron crown
      c.poly([[16, 2], [23, 10], [19, 10], [16, 6], [13, 10], [9, 10]], PAL.goldBright);
      // Spread crimson-gold ascension wings
      for (const s of [-1, 1]) {
        c.poly([
          [16 + s * 2, 17],
          [16 + s * 13, 8],
          [16 + s * 13, 17],
          [16 + s * 9, 23],
          [16 + s * 6, 19],
          [16 + s * 2, 23]
        ], PAL.crimson);
        c.line(16 + s * 2, 17, 16 + s * 13, 8, PAL.goldBright, 1.0);
        c.line(16 + s * 3, 19, 16 + s * 10, 14, PAL.scarletGlow, 0.8);
      }
      c.ellipse(16, 17, 3.2, 3.2, PAL.arterial);
      c.set(16, 16, PAL.bone);
    },
    shield(c) {
      // Gothic dark-iron & gold heater shield with blood drop crest
      const outer = [[6, 5], [16, 3], [26, 5], [25, 18], [16, 29], [7, 18]];
      const inner = [[8, 7], [16, 5], [24, 7], [23, 17], [16, 26], [9, 17]];
      c.poly(outer, PAL.goldMid);
      c.poly(inner, PAL.ironDark);
      c.line(6, 5, 16, 3, PAL.goldBright, 0.9);
      c.line(16, 3, 26, 5, PAL.goldBright, 0.9);
      // Central glowing blood droplet emblem
      c.poly([[16, 9], [20, 16], [16, 22], [12, 16]], PAL.crimson);
      c.ellipse(16, 17, 3.2, 3.6, PAL.arterial);
      c.set(15, 15, PAL.scarletGlow);
      c.set(14, 14, PAL.bone);
    },
    chalice(c) {
      // Ornate antique-gold blood chalice overflowing with arterial crimson
      c.poly([[7, 6], [25, 6], [21, 17], [11, 17]], PAL.goldMid);
      c.poly([[9, 7], [23, 7], [20, 16], [12, 16]], PAL.goldDark);
      c.rect(6, 5, 20, 3, PAL.goldBright);
      // Stem & base
      c.rect(14, 17, 4, 8, PAL.goldMid);
      c.rect(12, 20, 8, 2, PAL.goldBright);
      c.poly([[8, 28], [24, 28], [20, 24], [12, 24]], PAL.goldMid);
      c.rect(8, 27, 16, 2, PAL.goldDark);
      // Overflowing arterial blood & drips
      c.ellipse(16, 7, 8.5, 2.5, PAL.arterial);
      c.ellipse(14, 6.5, 3.5, 1.2, PAL.scarletGlow);
      c.bloodDrip(11, 8, 9, 1.2, PAL.arterial);
      c.bloodDrip(20, 8, 6, 1.1, PAL.crimson);
      // Ruby jewel in chalice center
      c.ellipse(16, 12, 2.2, 2.5, PAL.arterial);
      c.set(15, 11, PAL.bone);
    },
    tithe(c) {
      // Blood Tithe: antique-gold coin/medallion dripping arterial blood
      c.ellipse(16, 14, 10.5, 10.5, PAL.goldDark);
      c.ellipse(16, 14, 9.0, 9.0, PAL.goldMid);
      c.ring(16, 14, 8.5, 1.2, PAL.goldBright);
      c.ellipse(16, 14, 6.5, 6.5, PAL.ironDark);
      // Crimson blood drop stamped in center
      c.poly([[16, 8], [20, 15], [16, 19], [12, 15]], PAL.arterial);
      c.ellipse(16, 15, 2.8, 3.0, PAL.crimson);
      c.set(15, 13, PAL.scarletGlow);
      // Blood tithe streams dripping beneath the gold coin
      c.bloodDrip(12, 23, 6, 1.1, PAL.crimson);
      c.bloodDrip(16, 24, 6, 1.3, PAL.arterial);
      c.bloodDrip(20, 23, 5, 1.0, PAL.crimson);
    },
    cloak(c) {
      // Hooded shadow veil cloak with antique-gold crescent clasp
      c.poly([[16, 3], [24, 8], [28, 27], [16, 25], [4, 27], [8, 8]], PAL.voidDark);
      c.poly([[16, 5], [22, 10], [25, 25], [16, 23], [7, 25], [10, 10]], PAL.slateMid);
      // Deep shadowed hood cavity + subtle crimson inner lining
      c.ellipse(16, 11, 5.2, 5.5, PAL.obsidian);
      c.poly([[11, 16], [21, 16], [20, 24], [12, 24]], PAL.venous);
      // Subtle glowing eyes peering from under the veil
      c.set(14, 11, PAL.scarletGlow);
      c.set(18, 11, PAL.scarletGlow);
      // Gold crescent clasp at throat
      c.ellipse(16, 16, 3.2, 2.6, PAL.goldBright);
      c.ellipse(17, 15.5, 2.2, 2.0, PAL.obsidian);
    },
    adrenaline(c) {
      // Jagged crimson-gold lightning surge striking through a blood aura
      c.ellipse(16, 16, 11, 11, withAlpha(PAL.driedBlood, 195));
      c.ring(16, 16, 11, 1.4, PAL.crimson);
      // High-energy lightning bolt
      c.poly([
        [18, 3], [22, 3], [16, 13], [23, 13], [12, 29], [14, 17], [9, 17]
      ], PAL.arterial);
      c.poly([
        [18, 5], [20, 5], [15, 14], [20, 14], [13, 26], [15, 16], [11, 16]
      ], PAL.goldBright);
      c.line(17, 7, 14, 22, hex('#ffffff'), 0.6);
      c.set(9, 9, PAL.scarletGlow);
      c.set(24, 22, PAL.scarletGlow);
    },
    crown(c) {
      // Vampire Sovereign spiked antique-gold crown with arterial rubies
      c.poly([
        [4, 24], [3, 10], [9, 16], [12, 7], [16, 14], [20, 7], [23, 16], [29, 10], [28, 24]
      ], PAL.goldMid);
      c.poly([
        [5, 23], [5, 12], [9, 17], [12, 9], [16, 15], [20, 9], [23, 17], [27, 12], [27, 23]
      ], PAL.goldBright);
      // Dark iron velvet base band
      c.rect(5, 21, 22, 4, PAL.venous);
      c.rect(4, 24, 24, 3, PAL.goldDark);
      c.rect(5, 24, 22, 1, PAL.goldBright);
      // Three arterial ruby gems
      c.ellipse(16, 22, 2.5, 2.2, PAL.arterial);
      c.set(16, 21, PAL.bone);
      c.ellipse(9, 22, 1.8, 1.8, PAL.crimson);
      c.ellipse(23, 22, 1.8, 1.8, PAL.crimson);
      // Crown tip gems
      c.set(12, 7, PAL.arterial);
      c.set(20, 7, PAL.arterial);
    },
    testament(c) {
      // Crimson Testament: gothic bone-parchment scroll with dripping blood wax seal
      c.rect(7, 6, 18, 20, PAL.bone);
      c.rect(8, 7, 16, 18, hex('#dfd0c4'));
      // Rolled wooden/gold scroll spindles top & bottom
      c.rect(5, 4, 22, 4, PAL.goldMid);
      c.rect(6, 5, 20, 1, PAL.goldBright);
      c.rect(5, 24, 22, 4, PAL.goldDark);
      c.rect(6, 25, 20, 1, PAL.goldMid);
      // Arcane calligraphy lines
      c.rect(10, 10, 12, 1, PAL.ironMid);
      c.rect(10, 13, 10, 1, PAL.ironMid);
      c.rect(10, 16, 8, 1, PAL.ironMid);
      // Crimson wax seal & blood ribbon
      c.ellipse(20, 20, 4.2, 4.2, PAL.crimson);
      c.ellipse(20, 20, 2.6, 2.6, PAL.arterial);
      c.set(19, 19, PAL.scarletGlow);
      c.bloodDrip(20, 23, 5, 1.1, PAL.arterial);
    },
    hourglass(c) {
      // Wrought-iron & antique-gold gothic hourglass with crimson blood sand
      c.rect(7, 3, 18, 3, PAL.goldMid);
      c.rect(8, 4, 16, 1, PAL.goldBright);
      c.rect(7, 26, 18, 3, PAL.goldMid);
      c.rect(8, 27, 16, 1, PAL.goldDark);
      // Side wrought-iron struts
      c.rect(8, 6, 2, 20, PAL.ironLight);
      c.rect(22, 6, 2, 20, PAL.ironLight);
      // Glass bulbs
      c.poly([[10, 6], [22, 6], [17, 16], [15, 16]], hex('#291c33'));
      c.poly([[15, 16], [17, 16], [22, 26], [10, 26]], hex('#291c33'));
      // Upper blood reservoir & dripping thread
      c.poly([[11, 9], [21, 9], [17, 15], [15, 15]], PAL.crimson);
      c.rect(12, 9, 8, 1, PAL.scarletGlow);
      c.rect(15, 15, 2, 8, PAL.arterial);
      // Lower pooled arterial blood mound
      c.poly([[16, 20], [21, 26], [11, 26]], PAL.arterial);
      c.poly([[16, 22], [20, 26], [12, 26]], PAL.crimson);
      // Glass specular glints
      c.line(11, 7, 13, 12, hex('#ffffff', 170), 0.5);
      c.line(11, 24, 13, 19, hex('#ffffff', 140), 0.5);
    }
  };

  for (const [name, fn] of Object.entries(icons)) {
    const c = new Canvas(32, 32);
    fn(c);
    c.addOutline(hex('#0b0410'));
    c.save(`UI/icon_${name}.png`);
  }
}

// ============================================================================
// 4. GOTHIC ENVIRONMENT TILES, ALTAR, BUILDINGS, TREES, LAMPS & BLOOD DECALS
// ============================================================================
function genWorldAssets() {
  // Seamless Dark Gothic Graveyard Grass & Crimson Petals (128x128)
  {
    const S = 128;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const n = fbm(x / 16, y / 16, 4, 211, 8, 8);
        const fine = fbm(x / 6, y / 6, 2, 523, 21, 21);
        let col = lerpCol(hex('#0e0b13'), hex('#1d1724'), n * 0.8 + fine * 0.2);
        // Subtle dead gothic moss tint
        if (n > 0.62) col = lerpCol(col, hex('#1a241f'), (n - 0.62) * 1.4);
        // Occasional withered grass blades
        const h = hash2(x, y, 88);
        if (h > 0.965) col = lerpCol(col, hex('#2b2136'), 0.6);
        else if (h < 0.015) col = lerpCol(col, hex('#07040a'), 0.7);
        c.set(x, y, col);
      }
    }
    // Scattered tiny fallen crimson blood-rose petals (wrapping seamlessly)
    for (let i = 0; i < 26; i++) {
      const px = Math.floor(hash2(i, 1, 777) * S);
      const py = Math.floor(hash2(i, 2, 777) * S);
      const col = i % 3 === 0 ? hex('#82091d', 200) : hex('#4c0714', 180);
      c.blend(px, py, col);
      c.blend((px + 1) % S, py, withAlpha(col, 130));
    }
    c.save('World/tile_ground.png');
  }

  // Seamless Wet Gothic Cobblestone with subtle blood cracks (128x128)
  {
    const S = 128;
    const c = new Canvas(S, S);
    const rows = 8, cols = 4;
    const rh = S / rows, cw = S / cols;
    // Mortar base
    c.rect(0, 0, S, S, hex('#100a14'));
    for (let r = 0; r < rows; r++) {
      const offset = (r % 2) * (cw * 0.5);
      for (let k = -1; k <= cols; k++) {
        const bx = k * cw + offset;
        const by = r * rh;
        const seed = hash2((k + 8) % cols, r, 313);
        const base = lerpCol(hex('#241c2e'), hex('#332840'), seed);
        for (let py = Math.floor(by + 1); py < Math.floor(by + rh - 1); py++) {
          for (let px = Math.floor(bx + 1); px < Math.floor(bx + cw - 1); px++) {
            const wx = ((px % S) + S) % S;
            const wy = ((py % S) + S) % S;
            const ly = py - by;
            const lx = px - bx;
            let col = base;
            if (ly <= 2 || lx <= 2) col = shade(base, 1.22); // moonlight bevel
            else if (ly >= rh - 3 || lx >= cw - 3) col = shade(base, 0.72);
            const grain = (hash2(wx, wy, 909) - 0.5) * 14;
            col = [
              Math.max(0, Math.min(255, col[0] + grain)),
              Math.max(0, Math.min(255, col[1] + grain)),
              Math.max(0, Math.min(255, col[2] + grain)),
              255
            ];
            c.set(wx, wy, col);
          }
        }
      }
    }
    // Subtle dried blood seep in stone crevices
    for (let i = 0; i < 6; i++) {
      const sx = hash2(i, 3, 444) * S;
      const sy = hash2(i, 4, 444) * S;
      c.ellipse(sx, sy, 6 + hash2(i, 5, 444) * 8, 4 + hash2(i, 6, 444) * 6, withAlpha(PAL.driedBlood, 95), 0.7);
    }
    c.save('World/tile_cobble.png');
  }

  // Blood Splatter Decals (3 variants, 64x64)
  for (let v = 0; v < 3; v++) {
    const c = new Canvas(64, 64);
    for (let k = 0; k < 20; k++) {
      const a = hash2(v, k, 111) * Math.PI * 2;
      const d = Math.pow(hash2(k, v, 222), 1.4) * 22;
      const r = 1.5 + hash2(v + 3, k, 333) * (k < 4 ? 9 : 3.5);
      const col = lerpCol(PAL.driedBlood, PAL.venous, hash2(k, k, 444 + v));
      c.ellipse(32 + Math.cos(a) * d, 32 + Math.sin(a) * d, r, r * (0.7 + hash2(v, k, 555) * 0.5), withAlpha(col, 155), 0.3);
    }
    c.save(`World/blood_splatter_${v}.png`);
  }

  // Crimson Altar Ritual Stone Pentagram (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    // Outer soft crimson glow
    c.ellipse(cx, cy, 92, 92, withAlpha(PAL.driedBlood, 130), 0.5);
    // Carved dark obsidian circular stone slab
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 84) {
          const n = fbm(x * 0.08, y * 0.08, 3, 612);
          let col = lerpCol(hex('#140d1a'), hex('#291d33'), n);
          if (d > 79) col = shade(col, 0.6); // bevelled outer rim
          else if (d > 74 && d <= 77) col = PAL.ironLight; // carved stone ring
          c.set(x, y, col);
        }
      }
    }
    // Cracked blood-filled stone grooves & glowing rings
    c.ring(cx, cy, 73, 3.2, PAL.driedBlood);
    c.ring(cx, cy, 72.5, 1.6, PAL.arterial);
    c.ring(cx, cy, 60, 2.5, PAL.venous);
    c.ring(cx, cy, 59.5, 1.2, PAL.scarletGlow);
    // Arcane rune notches between outer and inner ring
    for (let i = 0; i < 20; i++) {
      const a = (i / 20) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 63, cy + Math.sin(a) * 63, cx + Math.cos(a) * 70, cy + Math.sin(a) * 70, PAL.crimson, 1.1);
    }
    // Glowing inverted blood pentagram
    const pts = [];
    for (let i = 0; i < 5; i++) {
      const a = Math.PI * 0.5 + i * (Math.PI * 2 / 5);
      pts.push([cx + Math.cos(a) * 58, cy + Math.sin(a) * 58]);
    }
    for (let i = 0; i < 5; i++) {
      const a = pts[i], b = pts[(i + 2) % 5];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.driedBlood, 220), 4.2);
      c.line(a[0], a[1], b[0], b[1], PAL.crimson, 2.2);
      c.line(a[0], a[1], b[0], b[1], PAL.scarletGlow, 0.8);
    }
    // Center pooling blood basin + heart seal
    c.ellipse(cx, cy, 20, 20, withAlpha(PAL.driedBlood, 225), 0.25);
    c.ellipse(cx, cy, 14, 14, PAL.venous, 0.2);
    drawHeart(c, cx, cy, 9.5, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
    // 5 dripping gothic ritual candles at the pentagram tips
    for (const [px, py] of pts) {
      c.ellipse(px, py, 7, 7, withAlpha(PAL.arterial, 85), 0.7);
      c.ellipse(px, py, 3.2, 3.2, PAL.bone);
      c.ellipse(px, py - 1, 2, 2.5, PAL.goldBright);
      c.set(px, py - 1, hex('#ffffff'));
    }
    c.save('World/altar_sigil.png');
  }

  // Transcendent Crimson & Antique-Gold Ascension Altar Sigil (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Radiant outer crimson-gold ascension halo
    c.ellipse(cx, cy, 94, 94, withAlpha(PAL.goldDark, 120), 0.65);
    c.ellipse(cx, cy, 88, 88, withAlpha(PAL.arterial, 110), 0.55);

    // Carved dark obsidian circular sanctuary dais with gilded inlay rim
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 84) {
          const n = fbm(x * 0.08, y * 0.08, 3, 739);
          let col = lerpCol(hex('#120818'), hex('#291836'), n);
          if (d > 80) col = PAL.goldDark;
          else if (d > 77.5) col = PAL.goldBright;
          else if (d > 74 && d <= 76.5) col = PAL.goldMid;
          c.set(x, y, col);
        }
      }
    }

    // Double luminous antique-gold & arterial-scarlet concentric rune rings
    c.ring(cx, cy, 73, 3.6, PAL.driedBlood);
    c.ring(cx, cy, 72.5, 2.0, PAL.goldBright);
    c.ring(cx, cy, 60, 2.8, PAL.crimson);
    c.ring(cx, cy, 59.5, 1.4, PAL.goldBright);
    c.ring(cx, cy, 32, 1.8, withAlpha(PAL.goldMid, 220));

    // 24 gilded arcane rune notches & crimson gems between outer and inner ring
    for (let i = 0; i < 24; i++) {
      const a = (i / 24) * Math.PI * 2;
      const col = i % 2 === 0 ? PAL.goldBright : PAL.arterial;
      c.line(cx + Math.cos(a) * 62, cy + Math.sin(a) * 62, cx + Math.cos(a) * 70, cy + Math.sin(a) * 70, col, 1.1);
      if (i % 4 === 0) {
        c.ellipse(cx + Math.cos(a) * 66, cy + Math.sin(a) * 66, 2.2, 2.2, PAL.scarletGlow);
      }
    }

    // Subtle inscribed golden 10-ray celestial burst
    for (let i = 0; i < 10; i++) {
      const a = (i / 10) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 24, cy + Math.sin(a) * 24, cx + Math.cos(a) * 57, cy + Math.sin(a) * 57, withAlpha(PAL.goldMid, 120), 0.9);
    }

    // Blazing inverted Ascension Pentagram (arterial core + antique-gold hot filament)
    const pts = [];
    for (let i = 0; i < 5; i++) {
      const a = Math.PI * 0.5 + i * (Math.PI * 2 / 5);
      pts.push([cx + Math.cos(a) * 58, cy + Math.sin(a) * 58]);
    }
    for (let i = 0; i < 5; i++) {
      const a = pts[i], b = pts[(i + 2) % 5];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.driedBlood, 230), 4.8);
      c.line(a[0], a[1], b[0], b[1], PAL.arterial, 2.6);
      c.line(a[0], a[1], b[0], b[1], PAL.goldBright, 1.1);
    }

    // Central Eternal Ascension Basin + Golden Crowned Crimson Heart-Rose
    c.ellipse(cx, cy, 24, 24, withAlpha(PAL.arterial, 175), 0.45);
    c.ellipse(cx, cy, 17, 17, PAL.venous, 0.25);
    c.ring(cx, cy, 18, 1.6, PAL.goldBright);
    // 6-petal gilded rose halo behind heart
    for (let p = 0; p < 6; p++) {
      const a = (p / 6) * Math.PI * 2;
      c.ellipse(cx + Math.cos(a) * 9, cy + Math.sin(a) * 9, 5, 5, withAlpha(PAL.crimson, 210));
      c.ellipse(cx + Math.cos(a) * 7.5, cy + Math.sin(a) * 7.5, 2.8, 2.8, withAlpha(PAL.goldBright, 190));
    }
    drawHeart(c, cx, cy, 9.5, PAL.arterial, PAL.goldBright, PAL.driedBlood);

    // 5 blazing golden-white ascension ritual flames at the star vertices
    for (const [px, py] of pts) {
      c.ellipse(px, py, 9.5, 9.5, withAlpha(PAL.goldBright, 110), 0.75);
      c.ellipse(px, py, 5.2, 5.2, withAlpha(PAL.arterial, 185), 0.4);
      c.ellipse(px, py, 3.2, 3.6, PAL.goldBright);
      c.ellipse(px, py - 1, 1.8, 2.2, hex('#ffffff'));
    }

    c.save('World/altar_ascension_sigil.png');
  }

  // 4 Distinct Gothic Victorian Cathedral-Campus Buildings
  const buildings = [
    { id: 'library', w: 200, h: 112, roof: '#1d1026', roofHi: '#341e45', wall: '#281e30', trim: '#c28d38', win: '#ff425e', winGlow: '#ff9e64' },
    { id: 'cafe', w: 200, h: 112, roof: '#2b0d1b', roofHi: '#4a152e', wall: '#331c28', trim: '#b8546d', win: '#ff5277', winGlow: '#ffd1a3' },
    { id: 'dorms', w: 210, h: 116, roof: '#2d080f', roofHi: '#520e1c', wall: '#30171d', trim: '#c4122e', win: '#ff2b4a', winGlow: '#ffcf6e' },
    { id: 'observatory', w: 196, h: 116, roof: '#121826', roofHi: '#24304a', wall: '#1f2333', trim: '#8299c2', win: '#66b8ff', winGlow: '#e8d6ff' },
  ];

  for (const b of buildings) {
    const c = new Canvas(b.w, b.h);
    const roofH = Math.round(b.h * 0.44);
    const wallTop = roofH - 4;
    const roofC = hex(b.roof), roofHiC = hex(b.roofHi), wallC = hex(b.wall), trimC = hex(b.trim), winC = hex(b.win), winGlow = hex(b.winGlow);

    // Cast ground shadow
    c.rect(4, b.h - 10, b.w - 8, 10, hex('#050208', 150));

    // Weathered gothic stone masonry walls
    for (let y = wallTop; y < b.h - 4; y++) {
      for (let x = 6; x < b.w - 6; x++) {
        const brickRow = Math.floor(y / 8);
        const brickCol = Math.floor((x + (brickRow % 2) * 8) / 16);
        const mortar = (y % 8 === 0) || ((x + (brickRow % 2) * 8) % 16 === 0);
        const vary = hash2(brickCol, brickRow, b.w) * 0.22 - 0.1;
        let col = mortar ? shade(wallC, 0.55) : shade(wallC, 1 + vary);
        if (y < wallTop + 5) col = shade(col, 0.65); // shadow under eaves
        c.set(x, y, col);
      }
    }

    // Steep pitched gothic slate shingle roof
    for (let y = 10; y < roofH; y++) {
      const t = (y - 10) / (roofH - 10);
      const inset = Math.round((1 - t) * 14);
      for (let x = inset; x < b.w - inset; x++) {
        const shingle = ((y % 6 === 0) || ((x + Math.floor(y / 6) * 5) % 10 === 0));
        let col = lerpCol(roofHiC, roofC, t * 0.85);
        if (shingle) col = shade(col, 0.72);
        c.set(x, y, col);
      }
    }
    // Wrought-iron ridge crest & gothic spires
    c.rect(14, 9, b.w - 28, 3, trimC);
    const spires = [22, b.w / 2, b.w - 22];
    for (const sx of spires) {
      c.poly([[sx - 4, 12], [sx, 1], [sx + 4, 12]], PAL.ironLight);
      c.line(sx, 0, sx, 11, PAL.silver, 0.8);
      c.rect(sx - 3, 4, 6, 1, trimC);
    }
    // Eaves gothic trim + blood drips
    c.rect(2, roofH - 2, b.w - 4, 4, trimC);
    c.rect(2, roofH + 2, b.w - 4, 2, PAL.obsidian);
    for (let dx = 18; dx < b.w - 18; dx += 29) {
      if (hash2(dx, b.w, 666) > 0.35) c.bloodDrip(dx, roofH + 2, 7 + hash2(dx, 2, 666) * 12, 1.3, PAL.crimson);
    }

    // Heavy arched gothic cathedral door in center
    const dw = 26, dh = 36, dx0 = Math.round(b.w / 2 - dw / 2), dy0 = b.h - 4 - dh;
    // Stone arch frame
    c.rect(dx0 - 4, dy0 + 8, dw + 8, dh - 8, PAL.ironMid);
    c.ellipse(b.w / 2, dy0 + 10, dw / 2 + 4, 12, PAL.ironMid);
    // Dark wooden iron-studded door
    c.rect(dx0, dy0 + 10, dw, dh - 10, hex('#1a0c16'));
    c.ellipse(b.w / 2, dy0 + 11, dw / 2, 10, hex('#1a0c16'));
    c.line(b.w / 2, dy0 + 2, b.w / 2, b.h - 5, PAL.obsidian, 1);
    for (let sy = dy0 + 16; sy < b.h - 8; sy += 8) {
      c.rect(dx0 + 2, sy, dw - 4, 1, PAL.ironLight);
    }
    c.ellipse(b.w / 2 + 5, dy0 + 24, 2, 2, trimC);
    // Subtle blood stain at door threshold
    c.ellipse(b.w / 2, b.h - 5, 16, 4, withAlpha(PAL.driedBlood, 150), 0.5);

    // Symmetric pointed lancet gothic stained-glass windows (2 left, 2 right of cathedral door)
    const cxMid = Math.round(b.w / 2);
    const winPositions = [cxMid - 74, cxMid - 44, cxMid + 28, cxMid + 58];
    for (const wx of winPositions) {
      if (wx < 12 || wx + 18 > b.w - 12) continue;
      const wy = wallTop + 14;
      const ww = 16, wh = 26;
      // Soft ambient window glow
      c.ellipse(wx + ww / 2, wy + wh / 2, 14, 18, withAlpha(winC, 55), 0.7);
      // Stone frame
      c.rect(wx - 2, wy + 5, ww + 4, wh - 5, PAL.obsidian);
      c.poly([[wx - 2, wy + 6], [wx + ww / 2, wy - 3], [wx + ww + 2, wy + 6]], PAL.obsidian);
      // Glowing stained glass gradient
      for (let py = wy; py < wy + wh; py++) {
        for (let px = wx; px < wx + ww; px++) {
          if (py < wy + 6) {
            const frac = (py - wy) / 6;
            if (Math.abs(px - (wx + ww / 2)) > frac * (ww / 2)) continue;
          }
          const gt = (py - wy) / wh;
          c.set(px, py, lerpCol(winC, winGlow, gt * 0.7));
        }
      }
      // Lead tracery mullions
      c.rect(wx + Math.floor(ww / 2), wy, 2, wh, PAL.obsidian);
      c.rect(wx, wy + 12, ww, 2, PAL.obsidian);
      c.rect(wx - 3, wy + wh, ww + 6, 3, PAL.ironLight); // window sill
    }

    c.addOutline(PAL.obsidian);
    c.save(`World/bldg_${b.id}.png`);
  }

  // Gnarled Gothic Weeping Blood-Cherry Tree & Dead Cypress Tree (64x80)
  const makeTree = (name, isCrimson) => {
    const c = new Canvas(64, 80);
    // Ground shadow
    c.ellipse(32, 72, 20, 6, hex('#060209', 135), 0.35);
    // Gnarled roots & twisted obsidian trunk
    c.poly([[23, 72], [27, 46], [37, 46], [42, 72], [35, 69], [31, 73], [27, 69]], hex('#170e18'));
    c.poly([[27, 70], [29, 46], [34, 46], [36, 70]], hex('#291b2b'));
    // Crooked branches
    c.line(30, 50, 14, 34, hex('#1a101c'), 2.2);
    c.line(34, 48, 50, 32, hex('#1a101c'), 2.2);
    c.line(32, 46, 32, 22, hex('#1a101c'), 2.5);
    // Foliage clusters
    const dark = isCrimson ? hex('#420512') : hex('#120c1a');
    const mid = isCrimson ? hex('#8f0d26') : hex('#22192e');
    const hi = isCrimson ? hex('#e01b3f') : hex('#3b2c4d');
    const spec = isCrimson ? hex('#ff708c') : hex('#594670');
    const blobs = [
      [32, 34, 24, 18, dark], [18, 36, 15, 14, dark], [46, 36, 15, 14, dark],
      [32, 26, 20, 16, mid], [20, 28, 13, 12, mid], [44, 29, 13, 12, mid],
      [28, 20, 14, 10, hi], [40, 22, 11, 9, hi], [25, 16, 7, 5, spec]
    ];
    for (const [bx, by, rx, ry, col] of blobs) {
      for (let py = by - ry; py <= by + ry; py++) {
        for (let px = bx - rx; px <= bx + rx; px++) {
          const d = Math.hypot((px - bx) / rx, (py - by) / ry);
          const n = fbm(px * 0.16, py * 0.16, 2, isCrimson ? 77 : 99);
          if (d < 0.85 + n * 0.25) c.blend(px, py, col);
        }
      }
    }
    if (isCrimson) {
      // Weeping crimson vines & blood-petal drips
      for (const vx of [13, 21, 30, 41, 49]) {
        c.bloodDrip(vx, 42 + (vx % 5), 11 + (vx % 7), 1.3, PAL.crimson);
      }
    } else {
      // Exposed dead skeletal tips poking out
      c.line(12, 26, 5, 18, PAL.ironMid, 1.0);
      c.line(52, 24, 58, 15, PAL.ironMid, 1.0);
      c.line(33, 12, 37, 4, PAL.ironMid, 1.0);
    }
    c.addOutline(PAL.obsidian);
    c.save(`World/${name}.png`);
  };
  makeTree('tree_crimson', true);
  makeTree('tree_dead', false);

  // Victorian Wrought-Iron Gothic Street Lantern (32x64)
  {
    const c = new Canvas(32, 64);
    c.ellipse(16, 60, 7, 3, hex('#050208', 130), 0.3);
    // Warm eerie crimson-amber light halo around lantern head
    c.ellipse(16, 17, 15, 15, hex('#ff4558', 55), 0.8);
    c.ellipse(16, 17, 9, 9, hex('#ffaa55', 95), 0.7);
    // Fluted iron post & base
    c.poly([[11, 60], [13, 52], [19, 52], [21, 60]], PAL.ironDark);
    c.rect(14, 24, 4, 30, PAL.ironDark);
    c.rect(15, 24, 1, 28, PAL.ironLight);
    // Iron crossbar & scrolls
    c.rect(10, 26, 12, 2, PAL.ironMid);
    // Glass lantern cage
    c.poly([[11, 13], [21, 13], [19, 23], [13, 23]], hex('#ff9c42'));
    c.ellipse(16, 18, 3, 4, hex('#fff0b8'));
    c.line(11, 13, 13, 23, PAL.obsidian, 0.8);
    c.line(21, 13, 19, 23, PAL.obsidian, 0.8);
    c.line(16, 13, 16, 23, PAL.obsidian, 0.7);
    // Pointed gothic lantern cap & finial
    c.poly([[9, 13], [16, 6], [23, 13]], PAL.ironDark);
    c.line(16, 2, 16, 7, PAL.silver, 0.8);
    c.addOutline(PAL.obsidian);
    c.save('World/lamp_gothic.png');
  }
}

// ============================================================================
// 5. GOTHIC CHARACTERS & FX SPRITES (48x60)
// ============================================================================
function genCharactersAndFx() {
  // Base Vampire Lord (4 directions x 2 walk frames = 8 PNGs, 48x60)
  // Plus modular upgrade overlay layers (hair, eyes, cape, rose, wings)
  for (let dir = 0; dir < 4; dir++) {
    for (let frame = 0; frame < 2; frame++) {
      const c = new Canvas(48, 60);
      const bob = frame === 1 ? -1 : 0;
      // Ground shadow
      c.ellipse(24, 55, 11, 4, hex('#06020a', 135), 0.35);

      // Legs / gothic boots
      const lY = frame === 1 ? 43 : 45;
      const rY = frame === 1 ? 45 : 43;
      c.rect(17, lY, 5, 11, hex('#120c18'));
      c.rect(26, rY, 5, 11, hex('#120c18'));
      c.rect(18, lY + 1, 2, 9, PAL.ironMid);
      c.rect(27, rY + 1, 2, 9, PAL.ironMid);

      // Victorian tailcoat body
      c.poly([[14, 26 + bob], [34, 26 + bob], [37, 46 + bob], [28, 44 + bob], [24, 47 + bob], [20, 44 + bob], [11, 46 + bob]], hex('#1a1024'));
      c.poly([[16, 26 + bob], [32, 26 + bob], [33, 42 + bob], [15, 42 + bob]], hex('#261836'));
      // Crimson lining peek at bottom hem
      c.rect(14, 43 + bob, 20, 2, PAL.driedBlood);

      // Sleeves & pale aristocratic hands
      c.rect(10, 27 + bob, 5, 13, hex('#1a1024'));
      c.rect(33, 27 + bob, 5, 13, hex('#1a1024'));
      c.rect(10, 39 + bob, 5, 4, PAL.paleSkin);
      c.rect(33, 39 + bob, 5, 4, PAL.paleSkin);

      // Ruffled gothic white jabot & crimson cravat (unless facing up)
      if (dir !== 1) {
        c.poly([[20, 26 + bob], [28, 26 + bob], [26, 37 + bob], [22, 37 + bob]], PAL.bone);
        c.rect(23, 28 + bob, 2, 7, PAL.crimson);
      }

      // Pale aristocratic head
      c.ellipse(24, 18 + bob, 9.5, 9.5, PAL.paleSkin);
      // Slight cheekbone shading
      c.rect(15, 22 + bob, 18, 3, hex('#d9c2c9', 110));

      // Base gothic dark swept hair
      c.ellipse(24, 12 + bob, 10.5, 6.5, hex('#120718'));
      c.rect(13, 12 + bob, 3, 10, hex('#120718'));
      c.rect(32, 12 + bob, 3, 10, hex('#120718'));
      c.poly([[17, 11 + bob], [24, 16 + bob], [31, 11 + bob]], hex('#120718')); // widow's peak
      c.line(18, 9 + bob, 28, 9 + bob, PAL.ironLight, 0.8);

      if (dir !== 1) {
        const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
        // Dark brooding eyes
        c.rect(18 + ex, 18 + bob, 4, 3, PAL.obsidian);
        c.rect(26 + ex, 18 + bob, 4, 3, PAL.obsidian);
        c.set(19 + ex, 19 + bob, PAL.crimson);
        c.set(27 + ex, 19 + bob, PAL.crimson);
        // Aristocratic vampire mouth with crisp needle-sharp twin ivory canines
        c.rect(20 + ex, 23 + bob, 8, 2, PAL.driedBlood);
        c.rect(21 + ex, 23 + bob, 6, 1, PAL.obsidian);
        c.set(21 + ex, 24 + bob, hex('#ffffff'));
        c.set(21 + ex, 25 + bob, PAL.bone);
        c.set(26 + ex, 24 + bob, hex('#ffffff'));
        c.set(26 + ex, 25 + bob, PAL.bone);
      } else {
        // Back of head covered by dark hair
        c.ellipse(24, 18 + bob, 10, 9.5, hex('#120718'));
        c.line(18, 12 + bob, 29, 12 + bob, PAL.ironMid, 1.0);
      }

      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_d${dir}_f${frame}.png`);
    }
  }

  // Modular Vampire Upgrade Overlays (48x60)
  for (let frame = 0; frame < 2; frame++) {
    const bob = frame === 1 ? -1 : 0;

    // 1. Dark Gothic Flowing Hair overlay
    {
      const c = new Canvas(48, 60);
      c.poly([[11, 14 + bob], [14, 5 + bob], [24, 3 + bob], [34, 5 + bob], [37, 14 + bob], [34, 25 + bob], [31, 13 + bob], [24, 10 + bob], [17, 13 + bob], [14, 25 + bob]], hex('#12051a'));
      c.line(16, 6 + bob, 31, 6 + bob, hex('#7b2cbf'), 1.1);
      c.line(21, 4 + bob, 26, 4 + bob, PAL.crimson, 0.9);
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_hair_f${frame}.png`);
    }

    // 2. Flowing Crimson Velvet High-Collar Cape (drawn behind body)
    {
      const c = new Canvas(48, 60);
      const sway = frame === 1 ? 2 : -2;
      c.poly([[11, 21 + bob], [37, 21 + bob], [42 + sway, 49 + bob], [24 + sway * 0.5, 52 + bob], [6 + sway, 49 + bob]], hex('#2b040e'));
      c.poly([[13, 23 + bob], [35, 23 + bob], [38 + sway, 47 + bob], [10 + sway, 47 + bob]], PAL.venous);
      // High pointed Dracula collar
      c.poly([[11, 26 + bob], [9, 11 + bob], [18, 22 + bob]], PAL.crimson);
      c.poly([[37, 26 + bob], [39, 11 + bob], [30, 22 + bob]], PAL.crimson);
      c.line(9, 11 + bob, 11, 26 + bob, PAL.goldMid, 0.9);
      c.line(39, 11 + bob, 37, 26 + bob, PAL.goldMid, 0.9);
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_cape_f${frame}.png`);
    }

    // 3. Animated Gothic Bat Wings (drawn behind cape/body)
    {
      const c = new Canvas(48, 60);
      const flap = frame === 1 ? -4 : 3;
      for (const s of [-1, 1]) {
        c.poly([
          [24 + s * 7, 29 + bob],
          [24 + s * 17, 16 + flap + bob],
          [24 + s * 23, 24 + flap + bob],
          [24 + s * 21, 36 + flap * 0.4 + bob],
          [24 + s * 15, 32 + bob],
          [24 + s * 11, 37 + bob],
          [24 + s * 7, 34 + bob]
        ], hex('#210514'));
        c.poly([
          [24 + s * 9, 30 + bob],
          [24 + s * 16, 20 + flap + bob],
          [24 + s * 20, 26 + flap + bob],
          [24 + s * 18, 33 + flap * 0.4 + bob]
        ], PAL.venous);
        c.line(24 + s * 7, 29 + bob, 24 + s * 17, 16 + flap + bob, PAL.ironLight, 1.0);
      }
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_wings_f${frame}.png`);
    }

    // 4. Enchanted Blood Rose & Gold Medallion (front chest)
    {
      const c = new Canvas(48, 60);
      c.ellipse(24, 29 + bob, 3.5, 3.5, PAL.goldBright);
      c.ellipse(24, 29 + bob, 2, 2, PAL.arterial);
      c.ellipse(30, 32 + bob, 3.2, 3.2, PAL.crimson);
      c.set(30, 31 + bob, PAL.scarletGlow);
      c.save(`Characters/vamp_mod_rose_f${frame}.png`);
    }

    // 5. Glowing Hypnotic Ruby Eyes overlay (3 front/side dirs)
    for (let dir = 0; dir < 4; dir++) {
      if (dir === 1) continue;
      const c = new Canvas(48, 60);
      const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
      c.ellipse(20 + ex, 19 + bob, 4.5, 3.5, withAlpha(PAL.arterial, 130), 0.7);
      c.ellipse(28 + ex, 19 + bob, 4.5, 3.5, withAlpha(PAL.arterial, 130), 0.7);
      c.rect(18 + ex, 18 + bob, 4, 3, PAL.arterial);
      c.rect(26 + ex, 18 + bob, 4, 3, PAL.arterial);
      c.set(19 + ex, 18 + bob, hex('#ffffff'));
      c.set(27 + ex, 18 + bob, hex('#ffffff'));
      c.save(`Characters/vamp_mod_eyes_d${dir}_f${frame}.png`);
    }

    // 6. Elongated Bloody Vampire Canines overlay ("Sourire & Crocs Irresistibles")
    for (let dir = 0; dir < 4; dir++) {
      if (dir === 1) continue;
      const c = new Canvas(48, 60);
      const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
      // Dark crimson lips + sleek elongated needle canines + glistening blood tips
      c.rect(19 + ex, 23 + bob, 10, 2, PAL.driedBlood);
      c.rect(20 + ex, 23 + bob, 8, 1, PAL.obsidian);
      // Left canine (sharp tapering)
      c.rect(20 + ex, 24 + bob, 2, 1, hex('#ffffff'));
      c.set(21 + ex, 25 + bob, hex('#ffffff'));
      c.set(21 + ex, 26 + bob, PAL.bone);
      c.set(21 + ex, 27 + bob, PAL.arterial);
      c.set(21 + ex, 28 + bob, PAL.crimson);
      // Right canine (sharp tapering)
      c.rect(26 + ex, 24 + bob, 2, 1, hex('#ffffff'));
      c.set(26 + ex, 25 + bob, hex('#ffffff'));
      c.set(26 + ex, 26 + bob, PAL.bone);
      c.set(26 + ex, 27 + bob, PAL.arterial);
      c.set(26 + ex, 28 + bob, PAL.crimson);
      c.save(`Characters/vamp_mod_fangs_d${dir}_f${frame}.png`);
    }
  }

  // Bat Dash Form (48x36, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(48, 36);
    c.ellipse(24, 32, 10, 3, hex('#050209', 100), 0.4);
    const wingY = frame === 0 ? -7 : 7;
    for (const s of [-1, 1]) {
      c.poly([
        [24 + s * 4, 15],
        [24 + s * 15, 11 + wingY],
        [24 + s * 22, 15 + wingY],
        [24 + s * 18, 23 + wingY * 0.4],
        [24 + s * 12, 19 + wingY * 0.2],
        [24 + s * 7, 23],
        [24 + s * 4, 20]
      ], hex('#1c0618'));
      c.poly([
        [24 + s * 6, 16],
        [24 + s * 14, 13 + wingY],
        [24 + s * 19, 16 + wingY],
        [24 + s * 15, 20 + wingY * 0.4]
      ], PAL.crimson);
    }
    c.ellipse(24, 17, 5.5, 7, hex('#160516'));
    c.poly([[20, 12], [20, 5], [23, 11]], hex('#1c0618'));
    c.poly([[28, 12], [28, 5], [25, 11]], hex('#1c0618'));
    c.rect(21, 15, 2, 2, PAL.scarletGlow);
    c.rect(25, 15, 2, 2, PAL.scarletGlow);
    c.set(22, 19, PAL.bone); c.set(25, 19, PAL.bone);
    c.addOutline(PAL.obsidian);
    c.save(`Characters/bat_dash_f${frame}.png`);
  }

  // 6 Dark-Academia Gothic Student Archetypes (idle + charmed x 2 frames = 24 PNGs, 48x60)
  const girlSpecs = [
    { id: 'study', hair: '#3b2016', dress: '#263859', accent: '#d9c698', skin: '#f5ded6', accessory: 'glasses' },
    { id: 'barista', hair: '#6e2212', dress: '#183d2c', accent: '#f0e2d0', skin: '#edd0be', accessory: 'apron' },
    { id: 'artist', hair: '#801b8f', dress: '#471b66', accent: '#d61c42', skin: '#f5ded8', accessory: 'beret' },
    { id: 'goth', hair: '#120b16', dress: '#3b0716', accent: '#d9163c', skin: '#f7eaec', accessory: 'choker' },
    { id: 'cheer', hair: '#d4a637', dress: '#7a0d22', accent: '#f2e8e8', skin: '#f2d3bc', accessory: 'ribbon' },
    { id: 'queen', hair: '#e8d082', dress: '#6b0d3a', accent: '#f0be4a', skin: '#f7e2dc', accessory: 'crown' },
  ];

  for (const g of girlSpecs) {
    const hairC = hex(g.hair), dressC = hex(g.dress), accC = hex(g.accent), skinC = hex(g.skin);
    for (const variant of ['idle', 'charmed', 'back']) {
      const charmed = variant === 'charmed';
      const isBack = variant === 'back';
      for (let frame = 0; frame < 2; frame++) {
        const c = new Canvas(48, 60);
        const bob = frame === 1 ? -1 : 0;
        c.ellipse(24, 55, 10, 3.5, hex('#06020a', 120), 0.35);

        // Flowing back hair
        c.ellipse(24, 24 + bob, 13, 14, shade(hairC, 0.8));

        // Legs & dark stockings/boots
        const lY = frame === 1 ? 44 : 46;
        const rY = frame === 1 ? 46 : 44;
        c.rect(18, lY, 4, 10, skinC);
        c.rect(26, rY, 4, 10, skinC);
        c.rect(18, lY + 5, 4, 5, hex('#1a1020'));
        c.rect(26, rY + 5, 4, 5, hex('#1a1020'));

        // Gothic corset & pleated Victorian skirt
        c.poly([[16, 29 + bob], [32, 29 + bob], [38, 46 + bob], [10, 46 + bob]], dressC);
        c.poly([[17, 29 + bob], [31, 29 + bob], [33, 39 + bob], [15, 39 + bob]], shade(dressC, 1.15));
        // Lace trim / accent bodice
        c.rect(12, 44 + bob, 24, 2, accC);
        if (!isBack) c.poly([[20, 29 + bob], [28, 29 + bob], [26, 37 + bob], [22, 37 + bob]], accC);

        // Arms
        c.rect(12, 30 + bob, 4, 10, skinC);
        c.rect(32, 30 + bob, 4, 10, skinC);
        c.rect(12, 30 + bob, 4, 5, dressC);
        c.rect(32, 30 + bob, 4, 5, dressC);

        // Head & hair
        c.ellipse(24, 19 + bob, 10, 9.5, isBack ? hairC : skinC);
        c.ellipse(24, 13 + bob, 11, 6, hairC);
        c.rect(13, 13 + bob, 3, 12, hairC);
        c.rect(32, 13 + bob, 3, 12, hairC);
        c.line(18, 10 + bob, 29, 10 + bob, shade(hairC, 1.35), 0.9);

        // Archetype gothic accessory
        if (g.accessory === 'crown') {
          c.poly([[16, 10 + bob], [18, 3 + bob], [21, 8 + bob], [24, 2 + bob], [27, 8 + bob], [30, 3 + bob], [32, 10 + bob]], PAL.goldBright);
          c.set(24, 6 + bob, PAL.arterial);
        } else if (g.accessory === 'beret') {
          c.ellipse(22, 9 + bob, 10, 4.5, PAL.crimson);
        } else if (g.accessory === 'choker' && !isBack) {
          c.rect(20, 27 + bob, 8, 2, PAL.obsidian);
          c.set(24, 28 + bob, PAL.arterial);
        } else if (g.accessory === 'ribbon') {
          c.poly([[16, 10 + bob], [11, 7 + bob], [13, 13 + bob]], PAL.crimson);
          c.poly([[32, 10 + bob], [37, 7 + bob], [35, 13 + bob]], PAL.crimson);
        }

        if (!isBack) {
          if (charmed) {
            drawHeart(c, 19, 19 + bob, 3.6, PAL.arterial, hex('#ffffff'), PAL.venous);
            drawHeart(c, 29, 19 + bob, 3.6, PAL.arterial, hex('#ffffff'), PAL.venous);
            c.ellipse(15, 22 + bob, 2.5, 1.3, withAlpha(PAL.scarletGlow, 175));
            c.ellipse(33, 22 + bob, 2.5, 1.3, withAlpha(PAL.scarletGlow, 175));
            c.rect(22, 24 + bob, 4, 1, PAL.crimson);
          } else {
            c.rect(18, 17 + bob, 3, 4, PAL.obsidian);
            c.rect(27, 17 + bob, 3, 4, PAL.obsidian);
            c.set(18, 18 + bob, hex('#ffffff'));
            c.set(27, 18 + bob, hex('#ffffff'));
            if (g.accessory === 'glasses') {
              c.rect(17, 16 + bob, 5, 1, PAL.goldMid);
              c.rect(26, 16 + bob, 5, 1, PAL.goldMid);
              c.rect(22, 18 + bob, 4, 1, PAL.goldMid);
            }
          }
        }

        c.addOutline(PAL.obsidian);
        c.save(`Characters/girl_${g.id}_${variant}_f${frame}.png`);
      }
    }
  }

  // Gothic Vampire Hunter (Van Helsing / Bloodborne Inquisitor, 48x60, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(48, 60);
    const bob = frame === 1 ? -1 : 0;
    c.ellipse(24, 55, 12, 4, hex('#050208', 145), 0.35);

    const lY = frame === 1 ? 43 : 45;
    const rY = frame === 1 ? 45 : 43;
    c.rect(16, lY, 5, 11, hex('#171414'));
    c.rect(27, rY, 5, 11, hex('#171414'));

    // Tattered leather trenchcoat
    c.poly([[12, 25 + bob], [36, 25 + bob], [39, 47 + bob], [29, 45 + bob], [24, 49 + bob], [19, 45 + bob], [9, 47 + bob]], hex('#242024'));
    c.poly([[15, 26 + bob], [33, 26 + bob], [34, 43 + bob], [14, 43 + bob]], hex('#383238'));
    // Silver hunter bandolier + golden buckle + crimson scarf
    c.line(15, 27 + bob, 32, 41 + bob, PAL.silver, 1.5);
    c.rect(22, 34 + bob, 4, 4, PAL.goldBright);
    c.rect(15, 24 + bob, 18, 4, PAL.venous);

    // Shadowed face with icy glowing inquisitor eyes
    c.rect(17, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(17, 16 + bob, 14, 4, hex('#1a151c', 190)); // shadow under hat brim
    c.rect(19, 19 + bob, 3, 2, hex('#66d9ff'));
    c.rect(26, 19 + bob, 3, 2, hex('#66d9ff'));

    // Wide-brimmed gothic Van Helsing hat
    c.ellipse(24, 15 + bob, 17, 4, hex('#18141c'));
    c.poly([[14, 15 + bob], [16, 4 + bob], [32, 4 + bob], [34, 15 + bob]], hex('#26212b'));
    c.rect(15, 12 + bob, 18, 2, PAL.crimson);

    // Ornate repeating silver crossbow
    c.rect(34, 31 + bob, 11, 4, hex('#5c2e14'));
    c.rect(38, 25 + bob, 3, 15, PAL.silver);
    c.rect(41, 32 + bob, 6, 2, hex('#ffffff'));

    c.addOutline(PAL.obsidian);
    c.save(`Characters/hunter_f${frame}.png`);
  }

  // Hulking Bloody Gothic Werewolf (56x60, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(56, 60);
    const bob = frame === 1 ? -2 : 0;
    c.ellipse(28, 55, 16, 4.5, hex('#050208', 150), 0.35);

    const furD = hex('#1d1b22'), furM = hex('#332f3d'), furL = hex('#524c61');
    // Shaggy tail
    c.poly([[11, 38 + bob], [3, 30 + bob], [7, 25 + bob], [15, 34 + bob]], furD);
    // Digitigrade legs & blood-stained claws
    const lY = frame === 1 ? 41 : 44;
    const rY = frame === 1 ? 44 : 41;
    c.rect(15, lY, 8, 12, furD);
    c.rect(33, rY, 8, 12, furD);
    c.rect(15, lY + 9, 8, 3, PAL.bone);
    c.rect(33, rY + 9, 8, 3, PAL.bone);
    c.rect(16, lY + 10, 6, 2, PAL.crimson);
    c.rect(34, rY + 10, 6, 2, PAL.crimson);

    // Massive hunched beast torso & spiked mane
    c.ellipse(28, 31 + bob, 16, 14, furD);
    c.ellipse(28, 30 + bob, 12, 11, furM);
    c.ellipse(28, 32 + bob, 7, 8, furL);
    // Blood-streaked chest scars
    c.line(23, 28 + bob, 32, 35 + bob, PAL.crimson, 1.2);
    c.line(25, 26 + bob, 34, 33 + bob, PAL.arterial, 0.8);

    // Huge clawed forearms
    c.poly([[13, 25 + bob], [6, 39 + bob], [12, 43 + bob], [17, 32 + bob]], furD);
    c.poly([[43, 25 + bob], [50, 39 + bob], [44, 43 + bob], [39, 32 + bob]], furD);
    c.rect(6, 41 + bob, 6, 3, PAL.bone);
    c.rect(44, 41 + bob, 6, 3, PAL.bone);
    c.bloodDrip(8, 42 + bob, 5, 1.1, PAL.arterial);
    c.bloodDrip(47, 42 + bob, 5, 1.1, PAL.arterial);

    // Snarling wolf head & pointed ears
    c.ellipse(28, 16 + bob, 12, 9, furD);
    c.ellipse(28, 17 + bob, 9, 7, furM);
    c.poly([[16, 12 + bob], [17, 3 + bob], [23, 10 + bob]], furD);
    c.poly([[40, 12 + bob], [39, 3 + bob], [33, 10 + bob]], furD);
    c.poly([[18, 10 + bob], [18, 6 + bob], [21, 9 + bob]], PAL.venous);
    c.poly([[38, 10 + bob], [38, 6 + bob], [35, 9 + bob]], PAL.venous);
    // Glowing predatory amber-crimson eyes & bloody fanged maw
    c.rect(21, 14 + bob, 4, 2, PAL.goldBright);
    c.rect(31, 14 + bob, 4, 2, PAL.goldBright);
    c.rect(22, 19 + bob, 12, 4, PAL.obsidian);
    c.rect(24, 21 + bob, 8, 2, PAL.arterial);
    c.set(23, 19 + bob, PAL.bone); c.set(25, 19 + bob, PAL.bone);
    c.set(30, 19 + bob, PAL.bone); c.set(32, 19 + bob, PAL.bone);
    c.bloodDrip(28, 22 + bob, 5, 1.0, PAL.crimson);

    c.addOutline(PAL.obsidian);
    c.save(`Characters/werewolf_f${frame}.png`);
  }

  // Gothic Charm Aura Ring (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    c.ellipse(cx, cy, 88, 88, withAlpha(PAL.crimson, 24), 0.35);
    c.ring(cx, cy, 88, 2.5, withAlpha(PAL.arterial, 170));
    c.ring(cx, cy, 80, 1.2, withAlpha(PAL.scarletGlow, 110));
    for (let i = 0; i < 24; i++) {
      const a = (i / 24) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 81, cy + Math.sin(a) * 81, cx + Math.cos(a) * 87, cy + Math.sin(a) * 87, withAlpha(PAL.arterial, 150), 0.9);
    }
    c.save('FX/charm_aura.png');
  }

  // Blood Orb FX (24x24)
  {
    const c = new Canvas(24, 24);
    c.ellipse(12, 12, 10, 10, withAlpha(PAL.arterial, 85), 0.65);
    c.ellipse(12, 12, 6, 6, PAL.crimson);
    c.ellipse(11, 10, 2.5, 2.5, PAL.scarletGlow);
    c.set(10, 9, hex('#ffffff'));
    c.save('FX/blood_orb.png');
  }

  // Heart Particle FX (24x24)
  {
    const c = new Canvas(24, 24);
    drawHeart(c, 12, 12, 7.5, PAL.arterial, PAL.scarletGlow, PAL.venous);
    c.addOutline(PAL.obsidian);
    c.save('FX/heart_fx.png');
  }

  // Mini Bat Particle FX (24x16)
  {
    const c = new Canvas(24, 16);
    for (const s of [-1, 1]) {
      c.poly([[12, 8], [12 + s * 6, 3], [12 + s * 11, 6], [12 + s * 8, 12], [12 + s * 4, 10]], hex('#1c0618'));
      c.line(12 + s * 2, 8, 12 + s * 9, 6, PAL.crimson, 0.8);
    }
    c.ellipse(12, 8, 2.5, 3, PAL.obsidian);
    c.set(11, 7, PAL.scarletGlow); c.set(13, 7, PAL.scarletGlow);
    c.save('FX/mini_bat.png');
  }

  // Vampire Bite / Twin Bloody Canines FX (64x64) for ritual sacrifice climax
  {
    const c = new Canvas(64, 64);
    c.ellipse(32, 30, 26, 18, withAlpha(PAL.driedBlood, 115), 0.7);
    // Crimson gothic upper arch
    c.poly([[10, 16], [22, 10], [32, 13], [42, 10], [54, 16], [48, 20], [32, 17], [16, 20]], PAL.driedBlood);
    c.poly([[13, 15], [23, 12], [32, 14], [41, 12], [51, 15], [47, 18], [32, 16], [17, 18]], PAL.crimson);
    // Sharp tapering needle-pointed twin canines
    c.poly([[15, 16], [25, 16], [19, 46]], PAL.bone);
    c.poly([[17, 17], [22, 17], [19, 43]], hex('#ffffff'));
    c.poly([[39, 16], [49, 16], [45, 46]], PAL.bone);
    c.poly([[42, 17], [47, 17], [45, 43]], hex('#ffffff'));
    // Fresh arterial blood dripping from the razor tips
    c.bloodDrip(19, 43, 14, 1.8, PAL.arterial);
    c.bloodDrip(45, 43, 16, 1.8, PAL.arterial);
    c.addOutline(PAL.obsidian);
    c.save('FX/fang_bite.png');
  }

  // ============================================================================
  // NEW EXPANSION CHARACTERS (7 PNGs) — #0b0410 Gothic Outlines, Arterial Blood & Antique Gold
  // ============================================================================
  const OUTLINE = hex('#0b0410');

  // 1-2. Alpha Werewolf (64x68, 2 walk/prowl frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(64, 68);
    const bob = frame === 1 ? -2 : 0;
    const furDeep = hex('#14111a'), furDark = hex('#242030'), furMid = hex('#3d384f');
    const maneSilver = hex('#cfc8dc'), maneBright = hex('#ece6f5');

    // Ground shadow
    c.ellipse(32, 63, 20, 5, hex('#050208', 155), 0.35);

    // Massive shaggy silver-tipped wolf tail
    const tailY = frame === 1 ? -2 : 1;
    c.poly([[14, 42 + bob], [2, 32 + bob + tailY], [7, 25 + bob + tailY], [18, 37 + bob]], furDeep);
    c.poly([[6, 31 + bob + tailY], [3, 28 + bob + tailY], [9, 27 + bob + tailY]], maneSilver);

    // Powerful digitigrade hind legs & blood-drenched claws
    const lY = frame === 1 ? 47 : 50;
    const rY = frame === 1 ? 50 : 47;
    c.rect(16, lY, 9, 13, furDeep);
    c.rect(18, lY + 1, 4, 9, furDark);
    c.rect(39, rY, 9, 13, furDeep);
    c.rect(41, rY + 1, 4, 9, furDark);
    c.rect(15, lY + 10, 10, 3, PAL.bone);
    c.rect(39, rY + 10, 10, 3, PAL.bone);
    c.rect(16, lY + 11, 8, 2, PAL.arterial);
    c.rect(40, rY + 11, 8, 2, PAL.arterial);

    // Hulking Alpha beast torso + jagged silver battle-mane
    c.ellipse(32, 35 + bob, 19, 16, furDeep);
    c.ellipse(32, 34 + bob, 15, 13, furDark);
    c.ellipse(32, 36 + bob, 9, 9, furMid);
    // Silver-white spiked shoulder mane
    c.poly([[13, 27 + bob], [9, 18 + bob], [19, 21 + bob], [24, 15 + bob], [32, 20 + bob], [40, 15 + bob], [45, 21 + bob], [55, 18 + bob], [51, 27 + bob]], maneSilver);
    c.poly([[17, 25 + bob], [24, 17 + bob], [32, 22 + bob], [40, 17 + bob], [47, 25 + bob]], maneBright);
    // Glowing arterial blood rune / slash scars across alpha chest
    c.line(24, 30 + bob, 37, 40 + bob, PAL.crimson, 1.5);
    c.line(27, 28 + bob, 40, 38 + bob, PAL.arterial, 1.0);
    c.line(39, 30 + bob, 26, 40 + bob, PAL.venous, 1.1);
    // Broken antique-gold collar shackle around neck/shoulders
    c.rect(22, 24 + bob, 20, 3, PAL.goldDark);
    c.rect(24, 24 + bob, 16, 2, PAL.goldMid);
    c.set(32, 25 + bob, PAL.arterial);

    // Massive clawed forearms with blood drips
    const lArm = frame === 1 ? -2 : 1;
    const rArm = frame === 1 ? 1 : -2;
    c.poly([[14, 27 + bob], [5, 44 + bob + lArm], [13, 49 + bob + lArm], [20, 35 + bob]], furDeep);
    c.poly([[50, 27 + bob], [59, 44 + bob + rArm], [51, 49 + bob + rArm], [44, 35 + bob]], furDeep);
    c.poly([[13, 30 + bob], [8, 42 + bob + lArm], [12, 44 + bob + lArm], [17, 34 + bob]], furMid);
    c.poly([[51, 30 + bob], [56, 42 + bob + rArm], [52, 44 + bob + rArm], [47, 34 + bob]], furMid);
    // Razor claws
    c.rect(5, 47 + bob + lArm, 8, 4, PAL.bone);
    c.rect(51, 47 + bob + rArm, 8, 4, PAL.bone);
    c.bloodDrip(7, 49 + bob + lArm, 7, 1.3, PAL.arterial);
    c.bloodDrip(11, 49 + bob + lArm, 5, 1.0, PAL.crimson);
    c.bloodDrip(55, 49 + bob + rArm, 7, 1.3, PAL.arterial);
    c.bloodDrip(52, 49 + bob + rArm, 5, 1.0, PAL.crimson);

    // Apex snarling wolf head, silver crest & tall battle-notched ears
    c.ellipse(32, 16 + bob, 13, 10, furDeep);
    c.ellipse(32, 17 + bob, 10, 7.5, furDark);
    c.poly([[27, 10 + bob], [32, 5 + bob], [37, 10 + bob]], maneSilver);
    c.poly([[18, 12 + bob], [19, 2 + bob], [26, 9 + bob]], furDeep);
    c.poly([[46, 12 + bob], [45, 2 + bob], [38, 9 + bob]], furDeep);
    c.poly([[20, 10 + bob], [20, 5 + bob], [24, 9 + bob]], PAL.crimson);
    c.poly([[44, 10 + bob], [44, 5 + bob], [40, 9 + bob]], PAL.crimson);
    // Blazing arterial-crimson & gold eyes
    c.ellipse(26, 14 + bob, 3.5, 2.2, withAlpha(PAL.arterial, 160), 0.5);
    c.ellipse(38, 14 + bob, 3.5, 2.2, withAlpha(PAL.arterial, 160), 0.5);
    c.rect(24, 13 + bob, 4, 2, PAL.arterial);
    c.rect(36, 13 + bob, 4, 2, PAL.arterial);
    c.set(25, 13 + bob, PAL.goldBright);
    c.set(37, 13 + bob, PAL.goldBright);
    // Snarling fanged maw dripping blood
    c.rect(24, 19 + bob, 16, 5, PAL.obsidian);
    c.rect(26, 21 + bob, 12, 3, PAL.arterial);
    for (const fx of [25, 28, 35, 38]) {
      c.rect(fx, 19 + bob, 2, 3, PAL.bone);
    }
    c.bloodDrip(32, 23 + bob, 6, 1.2, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save(`Characters/werewolf_alpha_f${frame}.png`);
  }

  // 3. Regular Werewolf Lunge Pose (64x52)
  {
    const c = new Canvas(64, 52);
    const furD = hex('#1d1b22'), furM = hex('#332f3d'), furL = hex('#524c61');
    // Stretched pounce shadow
    c.ellipse(32, 47, 22, 4.5, hex('#050208', 145), 0.35);

    // Streaming bushy tail trailing left
    c.poly([[14, 28], [2, 22], [5, 17], [17, 24]], furD);
    c.poly([[6, 21], [3, 19], [9, 19]], furL);

    // Coiled hind legs kicking off left
    c.poly([[12, 30], [7, 43], [14, 45], [21, 35]], furD);
    c.poly([[20, 32], [18, 44], [25, 45], [28, 34]], furD);
    c.rect(7, 42, 7, 3, PAL.bone);
    c.rect(18, 42, 7, 3, PAL.bone);

    // Horizontal lunging beast torso
    c.ellipse(31, 28, 17, 11, furD);
    c.ellipse(32, 27, 13, 8.5, furM);
    c.ellipse(34, 29, 8, 5.5, furL);
    c.line(25, 25, 35, 31, PAL.crimson, 1.1);

    // Forward-slashing clawed forepaws + scarlet motion arc
    c.poly([[39, 23], [56, 26], [54, 34], [38, 32]], furD);
    c.poly([[37, 31], [54, 38], [50, 44], [34, 37]], furD);
    c.poly([[54, 25], [61, 28], [55, 33]], PAL.bone);
    c.poly([[51, 37], [58, 41], [51, 44]], PAL.bone);
    // Crimson claw-slash streaks
    c.line(54, 21, 61, 32, withAlpha(PAL.arterial, 210), 1.2);
    c.line(51, 33, 59, 44, withAlpha(PAL.crimson, 200), 1.1);

    // Low forward-thrust snarling wolf head, ears pinned back
    c.ellipse(42, 16, 11, 8, furD);
    c.ellipse(43, 17, 8, 6, furM);
    c.poly([[35, 11], [27, 6], [33, 15]], furD);
    c.poly([[41, 10], [34, 5], [39, 14]], furD);
    c.poly([[33, 10], [29, 7], [33, 12]], PAL.venous);
    // Glowing amber eyes & wide snarling maw
    c.rect(43, 13, 4, 2, PAL.goldBright);
    c.set(45, 13, hex('#ffffff'));
    c.poly([[44, 18], [56, 17], [55, 23], [44, 23]], PAL.obsidian);
    c.rect(46, 20, 8, 2, PAL.arterial);
    c.rect(47, 18, 2, 2, PAL.bone);
    c.rect(52, 18, 2, 2, PAL.bone);
    c.bloodDrip(53, 22, 5, 1.0, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save('Characters/werewolf_lunge_f0.png');
  }

  // 4. Alpha Werewolf Apex Lunge Pose (72x56)
  {
    const c = new Canvas(72, 56);
    const furDeep = hex('#14111a'), furDark = hex('#242030'), furMid = hex('#3d384f');
    const maneSilver = hex('#cfc8dc'), maneBright = hex('#ece6f5');

    c.ellipse(36, 51, 26, 5, hex('#050208', 155), 0.35);

    // Streaming silver-tipped alpha tail
    c.poly([[15, 30], [2, 23], [6, 17], [20, 25]], furDeep);
    c.poly([[7, 22], [3, 19], [11, 19]], maneSilver);

    // Coiled massive hind legs
    c.poly([[14, 32], [8, 46], [16, 49], [23, 37]], furDeep);
    c.poly([[23, 35], [20, 48], [28, 49], [31, 37]], furDeep);
    c.rect(8, 46, 8, 3, PAL.bone);
    c.rect(20, 46, 8, 3, PAL.bone);
    c.rect(9, 47, 6, 2, PAL.arterial);
    c.rect(21, 47, 6, 2, PAL.arterial);

    // Stretched muscular torso + bristling silver battle mane
    c.ellipse(35, 30, 19, 12.5, furDeep);
    c.ellipse(36, 29, 15, 9.5, furDark);
    c.ellipse(38, 31, 9, 6.5, furMid);
    c.poly([[20, 23], [17, 14], [28, 17], [34, 11], [41, 17], [46, 23]], maneSilver);
    c.poly([[24, 21], [34, 13], [40, 19]], maneBright);
    // Gold shackle & blood scars
    c.rect(36, 21, 5, 10, PAL.goldMid);
    c.line(27, 27, 40, 34, PAL.arterial, 1.4);

    // Twin forward slashing forearms + blazing crimson slash arcs
    c.poly([[44, 24], [63, 27], [60, 36], [42, 33]], furDeep);
    c.poly([[42, 33], [61, 41], [56, 48], [38, 40]], furDeep);
    c.poly([[60, 26], [69, 29], [61, 35]], PAL.bone);
    c.poly([[57, 40], [66, 44], [57, 48]], PAL.bone);
    c.line(58, 19, 69, 34, withAlpha(PAL.arterial, 230), 1.6);
    c.line(56, 33, 66, 49, withAlpha(PAL.scarletGlow, 220), 1.4);
    c.bloodDrip(63, 33, 6, 1.2, PAL.arterial);

    // Apex roaring wolf head
    c.ellipse(47, 16, 12.5, 9, furDeep);
    c.ellipse(48, 17, 9.5, 6.8, furDark);
    c.poly([[39, 11], [30, 5], [37, 15]], furDeep);
    c.poly([[45, 10], [37, 4], [43, 14]], furDeep);
    c.poly([[37, 10], [32, 6], [36, 13]], PAL.crimson);
    // Glowing scarlet-gold eye
    c.ellipse(49, 13, 3.8, 2.2, withAlpha(PAL.arterial, 170), 0.5);
    c.rect(47, 12, 4, 2, PAL.arterial);
    c.set(49, 12, PAL.goldBright);
    // Roaring bloody fanged jaws
    c.poly([[49, 18], [63, 16], [62, 24], [49, 24]], PAL.obsidian);
    c.rect(51, 20, 10, 3, PAL.arterial);
    c.rect(52, 18, 2, 3, PAL.bone);
    c.rect(58, 17, 2, 3, PAL.bone);
    c.bloodDrip(59, 23, 6, 1.2, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save('Characters/werewolf_alpha_lunge_f0.png');
  }

  // 5-6. Elite Inquisitor Hunter (52x64, 2 walk frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(52, 64);
    const bob = frame === 1 ? -1 : 0;
    const sway = frame === 1 ? 1 : -1;

    c.ellipse(26, 59, 14, 4, hex('#050208', 150), 0.35);

    // Armored inquisitor boots
    const lY = frame === 1 ? 47 : 49;
    const rY = frame === 1 ? 49 : 47;
    c.rect(17, lY, 6, 11, hex('#141016'));
    c.rect(29, rY, 6, 11, hex('#141016'));
    c.rect(18, lY + 2, 4, 2, PAL.goldMid);
    c.rect(30, rY + 2, 4, 2, PAL.goldMid);

    // Billowing crimson-lined obsidian inquisitor greatcoat
    c.poly([[12, 26 + bob], [40, 26 + bob], [44 + sway, 51 + bob], [31, 48 + bob], [26, 53 + bob], [21, 48 + bob], [8 + sway, 51 + bob]], hex('#18131d'));
    c.poly([[15, 27 + bob], [37, 27 + bob], [39 + sway, 48 + bob], [13 + sway, 48 + bob]], hex('#292130'));
    // Crimson inner coat hem & antique gold embroidery
    c.rect(11 + sway, 48 + bob, 30, 2, PAL.crimson);
    c.line(15, 28 + bob, 14, 48 + bob, PAL.goldDark, 1.0);
    c.line(37, 28 + bob, 38, 48 + bob, PAL.goldDark, 1.0);

    // Antique-gold shoulder pauldrons & crimson inquisitor mantle
    c.poly([[10, 25 + bob], [42, 25 + bob], [44, 31 + bob], [8, 31 + bob]], PAL.goldDark);
    c.rect(11, 25 + bob, 30, 3, PAL.goldMid);
    c.rect(13, 25 + bob, 26, 1, PAL.goldBright);
    c.rect(16, 24 + bob, 20, 4, PAL.crimson);

    // Silver bolt bandolier & gilded cross buckle
    c.line(16, 28 + bob, 35, 43 + bob, PAL.silver, 1.6);
    c.rect(23, 35 + bob, 6, 6, PAL.goldMid);
    c.rect(25, 35 + bob, 2, 6, PAL.goldBright);
    c.rect(23, 37 + bob, 6, 2, PAL.goldBright);

    // Shadowed inquisitor face with glowing cyan-white eyes
    c.rect(19, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(19, 16 + bob, 14, 4, hex('#140d1a', 210));
    c.rect(21, 19 + bob, 3, 2, hex('#66e0ff'));
    c.rect(28, 19 + bob, 3, 2, hex('#66e0ff'));
    c.set(22, 19 + bob, hex('#ffffff'));
    c.set(29, 19 + bob, hex('#ffffff'));

    // Ornate wide-brimmed Elite Inquisitor hat + antique gold band & crimson plume
    c.poly([[34, 11 + bob], [44 + sway, 4 + bob], [45 + sway, 10 + bob], [36, 14 + bob]], PAL.crimson);
    c.line(35, 11 + bob, 43 + sway, 6 + bob, PAL.scarletGlow, 0.8);
    c.ellipse(26, 15 + bob, 19, 4.5, hex('#14101a'));
    c.poly([[15, 15 + bob], [17, 4 + bob], [35, 4 + bob], [37, 15 + bob]], hex('#221b2b'));
    c.rect(16, 12 + bob, 20, 3, PAL.crimson);
    c.rect(24, 10 + bob, 4, 5, PAL.goldBright); // gold inquisitor buckle

    // Heavy gilded silver repeating crossbow
    c.rect(36, 32 + bob, 13, 4, hex('#4d2410'));
    c.rect(40, 25 + bob, 3, 18, PAL.silver);
    c.rect(41, 26 + bob, 1, 16, PAL.goldBright);
    c.rect(43, 33 + bob, 7, 2, hex('#ffffff'));
    c.set(49, 33 + bob, hex('#66e0ff'));

    c.addOutline(OUTLINE);
    c.save(`Characters/hunter_elite_f${frame}.png`);
  }

  // 7. Hunter Aiming Combat Pose (52x64)
  {
    const c = new Canvas(52, 64);
    const bob = 2; // braced lower combat stance
    c.ellipse(25, 59, 16, 4.2, hex('#050208', 150), 0.35);

    // Wide braced combat boots
    c.rect(13, 48, 6, 11, hex('#141016'));
    c.rect(31, 48, 6, 11, hex('#141016'));
    c.rect(14, 50, 4, 2, PAL.goldMid);
    c.rect(32, 50, 4, 2, PAL.goldMid);

    // Flared leather trenchcoat leaned forward
    c.poly([[11, 26 + bob], [37, 26 + bob], [40, 50 + bob], [29, 48 + bob], [24, 52 + bob], [19, 48 + bob], [7, 50 + bob]], hex('#1a141f'));
    c.poly([[14, 27 + bob], [35, 27 + bob], [36, 46 + bob], [12, 46 + bob]], hex('#2c2433'));
    c.rect(10, 47 + bob, 28, 2, PAL.crimson);
    c.rect(13, 25 + bob, 22, 4, PAL.crimson);
    c.line(15, 28 + bob, 33, 42 + bob, PAL.silver, 1.5);
    c.rect(22, 35 + bob, 5, 5, PAL.goldBright);

    // Focused shadowed face & blazing cyan targeting eyes
    c.rect(18, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(18, 16 + bob, 14, 4, hex('#140d1a', 210));
    c.ellipse(23, 19 + bob, 3.2, 2.0, hex('#66e0ff', 130), 0.6);
    c.ellipse(29, 19 + bob, 3.2, 2.0, hex('#66e0ff', 130), 0.6);
    c.rect(21, 19 + bob, 3, 2, hex('#99f0ff'));
    c.rect(28, 19 + bob, 3, 2, hex('#99f0ff'));
    c.set(22, 19 + bob, hex('#ffffff'));
    c.set(29, 19 + bob, hex('#ffffff'));

    // Wide-brimmed inquisitor hat tilted forward
    c.ellipse(25, 15 + bob, 18, 4.2, hex('#14101a'));
    c.poly([[15, 15 + bob], [17, 5 + bob], [34, 5 + bob], [36, 15 + bob]], hex('#241d2d'));
    c.rect(16, 12 + bob, 19, 2, PAL.crimson);
    c.rect(24, 10 + bob, 4, 4, PAL.goldBright);

    // Raised aimed gilded silver crossbow with taut bowstring & glowing blessed silver bolt
    c.rect(28, 27 + bob, 16, 4, hex('#5c2e14'));
    c.rect(35, 19 + bob, 3, 20, PAL.silver);
    c.rect(36, 20 + bob, 1, 18, PAL.goldBright);
    c.line(29, 29 + bob, 36, 20 + bob, PAL.silver, 0.7);
    c.line(29, 29 + bob, 36, 38 + bob, PAL.silver, 0.7);
    // Loaded blessed silver bolt + sharp luminous aiming flare at tip
    c.rect(31, 28 + bob, 17, 2, hex('#ffffff'));
    c.ellipse(47, 29 + bob, 4.5, 4.5, hex('#66e0ff', 150), 0.7);
    c.line(47, 23 + bob, 47, 35 + bob, hex('#b8f4ff'), 0.8);
    c.line(42, 29 + bob, 51, 29 + bob, hex('#ffffff'), 0.8);

    c.addOutline(OUTLINE);
    c.save('Characters/hunter_aim_f0.png');
  }

  // ============================================================================
  // NEW EXPANSION FX SPRITES (6 PNGs)
  // ============================================================================

  // 8. Lunge Telegraph Indicator (64x64, smooth Bilinear FX)
  {
    const S = 64;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Soft danger warning crimson fill
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 30) {
          const norm = d / 30;
          const a = (0.08 + Math.pow(norm, 2.2) * 0.36) * (1 - smoothstep(Math.max(0, (d - 27) / 3)));
          c.blend(x, y, withAlpha(PAL.crimson, a * 255));
        }
      }
    }

    // Pulsing double arterial & scarlet danger rings
    c.ring(cx, cy, 29.5, 2.4, withAlpha(PAL.arterial, 235));
    c.ring(cx, cy, 28.8, 1.0, withAlpha(PAL.scarletGlow, 240));
    c.ring(cx, cy, 22, 1.2, withAlpha(PAL.goldBright, 165));

    // 4 cardinal danger spikes & triple slash warning marks in center
    for (let i = 0; i < 4; i++) {
      const a = (i / 4) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 23, cy + Math.sin(a) * 23, cx + Math.cos(a) * 30.5, cy + Math.sin(a) * 30.5, PAL.goldBright, 1.2);
    }
    // Triple predator claw-slash warning chevron across center
    for (const off of [-6, 0, 6]) {
      c.line(cx - 12 + off * 0.4, cy + 10 + off * 0.5, cx + 12 + off * 0.4, cy - 10 + off * 0.5, withAlpha(PAL.arterial, 225), 1.8);
      c.line(cx - 11 + off * 0.4, cy + 9 + off * 0.5, cx + 11 + off * 0.4, cy - 9 + off * 0.5, withAlpha(PAL.goldBright, 185), 0.7);
    }

    c.save('FX/lunge_telegraph.png');
  }

  // 9. Blessed Silver Crossbow Bolt (32x12, crisp Point FX, pointing +X)
  {
    const c = new Canvas(32, 12);
    // Subtle luminous icy-silver holy aura around bolt head
    c.ellipse(25, 6, 6, 4.5, hex('#7ae8ff', 95), 0.75);
    // Crimson & bone fletching feathers at tail
    c.poly([[2, 2], [9, 4], [8, 6], [2, 5]], PAL.crimson);
    c.poly([[2, 10], [9, 8], [8, 6], [2, 7]], PAL.crimson);
    c.line(3, 3, 7, 5, PAL.scarletGlow, 0.6);
    c.line(3, 9, 7, 7, PAL.scarletGlow, 0.6);
    // Dark-iron & silver bolt shaft
    c.rect(5, 5, 18, 2, PAL.silver);
    c.rect(5, 5, 18, 1, hex('#ffffff'));
    c.rect(19, 4, 2, 4, PAL.goldMid); // gilded collar
    // Razor-sharp blessed silver arrowhead
    c.poly([[21, 2], [30, 6], [21, 10], [23, 6]], PAL.silver);
    c.poly([[22, 4], [29, 6], [22, 8]], hex('#ffffff'));
    c.set(29, 6, hex('#b8f4ff'));

    c.addOutline(OUTLINE, 200);
    c.save('FX/silver_bolt.png');
  }

  // 10. Vampiric Blood Shield Dome (72x72, smooth Bilinear FX)
  {
    const S = 72;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Translucent dome energy sheen (hollow center, intensifying toward rim)
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 34.5) {
          const norm = d / 34.5;
          const dome = 0.06 + Math.pow(norm, 2.8) * 0.44;
          const edgeFade = 1 - smoothstep(Math.max(0, (d - 32.5) / 2));
          const col = lerpCol(PAL.crimson, PAL.arterial, norm);
          c.blend(x, y, withAlpha(col, dome * edgeFade * 255));
        }
      }
    }

    // Double luminous crimson & antique-gold protective ward rings
    c.ring(cx, cy, 33.5, 2.6, withAlpha(PAL.arterial, 230));
    c.ring(cx, cy, 32.8, 1.1, withAlpha(PAL.goldBright, 220));
    c.ring(cx, cy, 27.5, 1.2, withAlpha(PAL.scarletGlow, 155));

    // Inscribed gothic antique-gold hexagram ward & 8 cardinal ruby nodes
    const hexPts = [];
    for (let i = 0; i < 6; i++) {
      const a = (i / 6) * Math.PI * 2 - Math.PI / 2;
      hexPts.push([cx + Math.cos(a) * 28, cy + Math.sin(a) * 28]);
    }
    for (let i = 0; i < 6; i++) {
      const a = hexPts[i], b = hexPts[(i + 2) % 6];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.goldMid, 125), 0.9);
    }
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * Math.PI * 2;
      const rx = cx + Math.cos(a) * 30.5;
      const ry = cy + Math.sin(a) * 30.5;
      c.ellipse(rx, ry, 2.6, 2.6, withAlpha(PAL.goldBright, 220), 0.4);
      c.set(rx, ry, hex('#ffffff'));
    }

    c.save('FX/blood_shield.png');
  }

  // 11. Perfect Dodge Radiant Shockwave Ring (96x96, smooth Bilinear FX)
  {
    const S = 96;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = x - cx, dy = y - cy;
        const d = Math.hypot(dx, dy);
        if (d > 46.5) continue;

        // Primary blazing gold-scarlet outer shockwave crest at r=42
        const dOuter = Math.abs(d - 42);
        if (dOuter < 5.5) {
          const t = 1 - dOuter / 5.5;
          const col = lerpCol(PAL.arterial, PAL.goldBright, Math.pow(t, 1.3));
          c.blend(x, y, withAlpha(col, Math.pow(t, 1.4) * 235));
        }
        if (dOuter < 1.8) {
          const t = 1 - dOuter / 1.8;
          c.blend(x, y, withAlpha(hex('#ffffff'), t * 235));
        }

        // Trailing inward arterial crimson wave band
        if (d < 42 && d > 28) {
          const trail = (d - 28) / 14;
          const ang = Math.atan2(dy, dx);
          const streak = 0.72 + 0.28 * Math.sin(ang * 12);
          c.blend(x, y, withAlpha(PAL.crimson, Math.pow(trail, 2.2) * streak * 145));
        }

        // Crisp secondary echo ring at r=31
        const dInner = Math.abs(d - 31);
        if (dInner < 2.2) {
          const t = 1 - dInner / 2.2;
          c.blend(x, y, withAlpha(PAL.goldBright, t * 185));
        }
      }
    }

    // 8 sharp golden-white velocity flare needles around the ring
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 31, cy + Math.sin(a) * 31, cx + Math.cos(a) * 45.5, cy + Math.sin(a) * 45.5, withAlpha(PAL.goldBright, 225), 1.1);
      c.ellipse(cx + Math.cos(a) * 42, cy + Math.sin(a) * 42, 3.0, 3.0, withAlpha(hex('#ffffff'), 210), 0.6);
    }

    c.save('FX/perfect_dodge_ring.png');
  }

  // 12. Ascension Cathedral Light Beam (64x192, smooth Bilinear FX; base at bottom y=H-1 -> Unity pivot 0.5, 0)
  {
    const W = 64, H = 192;
    const c = new Canvas(W, H);
    const midX = W / 2;

    for (let y = 0; y < H; y++) {
      // vy = 0 at bottom (base on altar), vy = 1 at top (sky)
      const vy = (H - 1 - y) / (H - 1);
      const topFade = Math.pow(1 - vy, 0.85);
      const botSoft = Math.min(1, vy / 0.04); // prevent harsh bottom clip
      const baseFlare = Math.exp(-vy * 9.5);
      const halfW = (W * 0.45) * (1 - vy * 0.28) + baseFlare * 5.0;
      const runeShimmer = 0.85 + 0.15 * Math.sin(vy * 42);

      for (let x = 0; x < W; x++) {
        const dx = Math.abs((x + 0.5) - midX);
        const nx = dx / Math.max(1, halfW);
        if (nx >= 1) continue;

        const core = 1 - nx;
        const core2 = core * core;

        // Vertical golden-scarlet energy filaments spiraling gently upward
        const spiral = Math.sin(vy * 22 + (x - midX) * 0.22) * 0.5 + 0.5;
        const filament = Math.exp(-Math.pow((dx - 10) * 0.28, 2)) * spiral;

        let col;
        if (core > 0.72) col = lerpCol(PAL.goldBright, hex('#fffdf2'), (core - 0.72) / 0.28);
        else if (core > 0.36) col = lerpCol(PAL.arterial, PAL.goldBright, (core - 0.36) / 0.36);
        else col = lerpCol(PAL.venous, PAL.arterial, core / 0.36);

        col = lerpCol(col, PAL.goldBright, filament * 0.42);
        const alpha = Math.min(1, (core2 * 0.86 + core * 0.24 + baseFlare * 0.42 * core + filament * 0.18) * topFade * botSoft * runeShimmer);
        if (alpha > 0.005) c.set(x, y, withAlpha(col, alpha * 255));
      }
    }

    // Rising golden-crimson ascension sparks inside beam
    for (let i = 0; i < 22; i++) {
      const sx = midX + (hash2(i, 11, 808) - 0.5) * 32;
      const sy = 20 + hash2(i, 19, 808) * (H - 36);
      const r = 1.2 + hash2(i, 23, 808) * 2.0;
      c.ellipse(sx, sy, r, r * 1.8, withAlpha(i % 2 === 0 ? PAL.goldBright : PAL.scarletGlow, 210), 0.65);
    }

    c.save('FX/ascension_beam.png');
  }

  // 13. Threat Skull Aura (48x48, smooth Bilinear FX)
  {
    const S = 48;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Swirling dark arterial threat miasma halo
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = x - cx, dy = y - cy;
        const d = Math.hypot(dx, dy);
        if (d >= 23) continue;
        const norm = d / 23;
        const ang = Math.atan2(dy, dx);
        const swirl = 0.7 + 0.3 * Math.sin(ang * 5 + norm * 6);
        const falloff = Math.pow(1 - norm, 1.35) * swirl;
        const col = lerpCol(PAL.arterial, PAL.driedBlood, norm);
        c.blend(x, y, withAlpha(col, falloff * 185));
      }
    }

    // Outer threat sigil ring
    c.ring(cx, cy, 20.5, 1.6, withAlpha(PAL.arterial, 210));
    c.ring(cx, cy, 19.8, 0.8, withAlpha(PAL.scarletGlow, 180));

    // Translucent spectral gothic skull silhouette at center
    c.ellipse(cx, cy - 2, 9.5, 8.5, withAlpha(PAL.bone, 195), 0.25);
    c.rect(cx - 5.5, cy + 4, 11, 6, withAlpha(PAL.bone, 185));
    // Glowing arterial eye sockets & fanged jaw slots
    c.ellipse(cx - 3.5, cy - 1, 2.8, 2.6, withAlpha(PAL.obsidian, 230), 0.2);
    c.ellipse(cx + 3.5, cy - 1, 2.8, 2.6, withAlpha(PAL.obsidian, 230), 0.2);
    c.ellipse(cx - 3.5, cy - 1, 1.6, 1.5, PAL.arterial);
    c.ellipse(cx + 3.5, cy - 1, 1.6, 1.5, PAL.arterial);
    c.set(cx - 3.5, cy - 1.5, PAL.goldBright);
    c.set(cx + 3.5, cy - 1.5, PAL.goldBright);
    c.poly([[cx, cy + 1], [cx - 1.8, cy + 4.5], [cx + 1.8, cy + 4.5]], withAlpha(PAL.obsidian, 215));
    for (const tx of [-3, 0, 3]) c.rect(cx + tx, cy + 6, 1, 4, withAlpha(PAL.obsidian, 210));

    c.save('FX/threat_skull_aura.png');
  }
}

// ============================================================================
// RUN ALL GENERATORS
// ============================================================================
console.log('Generating Gothic & Bloody assets into:', OUT_ROOT);
genBloodVignette();
genHudPanels();
genUiIcons();
genWorldAssets();
genCharactersAndFx();

// Count generated PNGs
let count = 0;
function walk(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const p = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(p);
    else if (entry.name.endsWith('.png')) count++;
  }
}
walk(OUT_ROOT);
console.log(`Done! Generated ${count} Gothic/Bloody PNG assets.`);
