// Pure-JS PNG encoder (RGBA8), BMP reader, and color/mask utilities
// for tools/generate_sarcophagus_ui.mjs.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';

export const REF_W = 1024;
export const REF_H = 550;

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

export function encodePng(w, h, rgba) {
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

export function writePng(filePath, w, h, rgba) {
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, encodePng(w, h, rgba));
}

export function readRefBmp(filePath) {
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
export const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);
export const lumOf = (r, g, b) => 0.299 * r + 0.587 * g + 0.114 * b;

export function hex(str, a = 255) {
  const s = str.replace('#', '');
  return [parseInt(s.slice(0, 2), 16), parseInt(s.slice(2, 4), 16), parseInt(s.slice(4, 6), 16), a];
}

export function lerpCol(c1, c2, t) {
  const k = clamp(t, 0, 1);
  return [
    Math.round(c1[0] + (c2[0] - c1[0]) * k),
    Math.round(c1[1] + (c2[1] - c1[1]) * k),
    Math.round(c1[2] + (c2[2] - c1[2]) * k),
    Math.round((c1[3] ?? 255) + ((c2[3] ?? 255) - (c1[3] ?? 255)) * k),
  ];
}

export function setPx(buf, w, h, x, y, col) {
  if (x < 0 || y < 0 || x >= w || y >= h) return;
  const i = (y * w + x) * 4;
  buf[i] = col[0]; buf[i + 1] = col[1]; buf[i + 2] = col[2]; buf[i + 3] = col[3] ?? 255;
}

export function getRefRgb(ref, x, y) {
  const i = (clamp(y, 0, REF_H - 1) * REF_W + clamp(x, 0, REF_W - 1)) * 4;
  return [ref[i], ref[i + 1], ref[i + 2]];
}

export function hash2(x, y, seed = 42) {
  let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(seed, 1442695041);
  h = (h ^ (h >>> 13)) * 1274126177;
  return ((h ^ (h >>> 16)) >>> 0) / 4294967295;
}

export function floodFillExterior(cw, ch, isBgFn, seeds) {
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

export function cropMasked(ref, mask, x0, y0, cw, ch, pad = 0) {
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

export function keepLargestComponent(mask, cw, ch) {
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
