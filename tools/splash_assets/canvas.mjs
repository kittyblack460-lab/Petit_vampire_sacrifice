// Pure-JS PNG encoder (RGBA8), pixel canvas drawing primitives,
// and 5x7 bitmap font for tools/generate_splash_assets.mjs.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';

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
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(Buffer.concat([typeBuf, data])), 0);
  return Buffer.concat([len, typeBuf, data, crc]);
}

export function writePng(filePath, w, h, rgba) {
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
  const png = Buffer.concat([sig, pngChunk('IHDR', ihdr), pngChunk('IDAT', idat), pngChunk('IEND', Buffer.alloc(0))]);
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, png);
}

// ============================================================================
// PIXEL CANVAS (works on logical pixel grid scaled 2x for crisp chunky pixels)
// ============================================================================
export function createCanvas(w, h) {
  return { w, h, data: new Uint8Array(w * h * 4) };
}

export function setPx(c, x, y, r, g, b, a = 255) {
  x = Math.round(x);
  y = Math.round(y);
  if (x < 0 || y < 0 || x >= c.w || y >= c.h) return;
  const i = (y * c.w + x) * 4;
  if (a >= 255) {
    c.data[i] = r; c.data[i + 1] = g; c.data[i + 2] = b; c.data[i + 3] = 255;
  } else if (a > 0) {
    const srcA = a / 255;
    const dstA = c.data[i + 3] / 255;
    const outA = srcA + dstA * (1 - srcA);
    if (outA <= 0) return;
    c.data[i] = Math.round((r * srcA + c.data[i] * dstA * (1 - srcA)) / outA);
    c.data[i + 1] = Math.round((g * srcA + c.data[i + 1] * dstA * (1 - srcA)) / outA);
    c.data[i + 2] = Math.round((b * srcA + c.data[i + 2] * dstA * (1 - srcA)) / outA);
    c.data[i + 3] = Math.round(outA * 255);
  }
}

export function getPx(c, x, y) {
  if (x < 0 || y < 0 || x >= c.w || y >= c.h) return [0, 0, 0, 0];
  const i = (y * c.w + x) * 4;
  return [c.data[i], c.data[i + 1], c.data[i + 2], c.data[i + 3]];
}

export function fillRect(c, x, y, w, h, col) {
  for (let py = Math.floor(y); py < Math.floor(y + h); py++) {
    for (let px = Math.floor(x); px < Math.floor(x + w); px++) {
      setPx(c, px, py, col[0], col[1], col[2], col[3] ?? 255);
    }
  }
}

export function fillCircle(c, cx, cy, r, col) {
  const r2 = r * r;
  for (let y = Math.floor(cy - r); y <= Math.ceil(cy + r); y++) {
    for (let x = Math.floor(cx - r); x <= Math.ceil(cx + r); x++) {
      if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2) {
        setPx(c, x, y, col[0], col[1], col[2], col[3] ?? 255);
      }
    }
  }
}

export function drawThickLine(c, x0, y0, x1, y1, thickness, col) {
  const dx = x1 - x0;
  const dy = y1 - y0;
  const steps = Math.max(1, Math.ceil(Math.hypot(dx, dy) * 2));
  const r = thickness * 0.5;
  for (let s = 0; s <= steps; s++) {
    const t = s / steps;
    fillCircle(c, x0 + dx * t, y0 + dy * t, r, col);
  }
}

export function fillPolygon(c, pts, col) {
  let minY = c.h, maxY = 0;
  for (const p of pts) {
    if (p[1] < minY) minY = p[1];
    if (p[1] > maxY) maxY = p[1];
  }
  minY = Math.max(0, Math.floor(minY));
  maxY = Math.min(c.h - 1, Math.ceil(maxY));
  for (let y = minY; y <= maxY; y++) {
    const nodes = [];
    for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
      const [xi, yi] = pts[i];
      const [xj, yj] = pts[j];
      if ((yi < y + 0.5 && yj >= y + 0.5) || (yj < y + 0.5 && yi >= y + 0.5)) {
        nodes.push(xi + ((y + 0.5 - yi) / (yj - yi)) * (xj - xi));
      }
    }
    nodes.sort((a, b) => a - b);
    for (let k = 0; k < nodes.length - 1; k += 2) {
      const xStart = Math.max(0, Math.floor(nodes[k]));
      const xEnd = Math.min(c.w - 1, Math.ceil(nodes[k + 1]));
      for (let x = xStart; x <= xEnd; x++) {
        setPx(c, x, y, col[0], col[1], col[2], col[3] ?? 255);
      }
    }
  }
}

export function addOutline(c, outlineCol, diag = false) {
  const src = new Uint8Array(c.data);
  const dirs = diag
    ? [[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]]
    : [[-1, 0], [1, 0], [0, -1], [0, 1]];
  for (let y = 0; y < c.h; y++) {
    for (let x = 0; x < c.w; x++) {
      const i = (y * c.w + x) * 4;
      if (src[i + 3] > 20) continue;
      let touch = false;
      for (const [dx, dy] of dirs) {
        const nx = x + dx, ny = y + dy;
        if (nx >= 0 && ny >= 0 && nx < c.w && ny < c.h && src[(ny * c.w + nx) * 4 + 3] > 180) {
          touch = true;
          break;
        }
      }
      if (touch) setPx(c, x, y, outlineCol[0], outlineCol[1], outlineCol[2], outlineCol[3] ?? 255);
    }
  }
}

export function upscaleNearest(src, factor) {
  const dst = createCanvas(src.w * factor, src.h * factor);
  for (let y = 0; y < src.h; y++) {
    for (let x = 0; x < src.w; x++) {
      const si = (y * src.w + x) * 4;
      const r = src.data[si], g = src.data[si + 1], b = src.data[si + 2], a = src.data[si + 3];
      if (a === 0) continue;
      for (let dy = 0; dy < factor; dy++) {
        for (let dx = 0; dx < factor; dx++) {
          const di = ((y * factor + dy) * dst.w + (x * factor + dx)) * 4;
          dst.data[di] = r; dst.data[di + 1] = g; dst.data[di + 2] = b; dst.data[di + 3] = a;
        }
      }
    }
  }
  return dst;
}

export function blit(dst, src, ox, oy) {
  for (let y = 0; y < src.h; y++) {
    for (let x = 0; x < src.w; x++) {
      const i = (y * src.w + x) * 4;
      const a = src.data[i + 3];
      if (a === 0) continue;
      setPx(dst, ox + x, oy + y, src.data[i], src.data[i + 1], src.data[i + 2], a);
    }
  }
}

// ============================================================================
// BITMAP FONT (5x7 small uppercase for "MADE WITH")
// ============================================================================
const FONT_5X7 = {
  M: ['10001', '11011', '10101', '10001', '10001', '10001', '10001'],
  A: ['01110', '10001', '10001', '11111', '10001', '10001', '10001'],
  D: ['11110', '10001', '10001', '10001', '10001', '10001', '11110'],
  E: ['11111', '10000', '10000', '11110', '10000', '10000', '11111'],
  W: ['10001', '10001', '10001', '10001', '10101', '11011', '10001'],
  I: ['11111', '00100', '00100', '00100', '00100', '00100', '11111'],
  T: ['11111', '00100', '00100', '00100', '00100', '00100', '00100'],
  H: ['10001', '10001', '10001', '11111', '10001', '10001', '10001'],
  ' ': ['00000', '00000', '00000', '00000', '00000', '00000', '00000'],
};

export function drawSmallText(c, text, x0, y0, col, spacing = 3) {
  let x = x0;
  for (const ch of text) {
    const g = FONT_5X7[ch] || FONT_5X7[' '];
    for (let r = 0; r < g.length; r++) {
      for (let k = 0; k < g[r].length; k++) {
        if (g[r][k] === '1') setPx(c, x + k, y0 + r, col[0], col[1], col[2], col[3] ?? 255);
      }
    }
    x += (ch === ' ' ? 4 : 5) + spacing;
  }
}
