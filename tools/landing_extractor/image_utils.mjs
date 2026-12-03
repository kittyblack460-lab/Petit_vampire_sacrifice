// Pure-JS PNG encoder (RGBA8), BMP reader, and pixel/mask utilities
// for tools/extract_landing_assets.mjs.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';

export const W = 1024;
export const H = 550;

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
export const idx = (x, y, w = W) => (y * w + x) * 4;
export const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);
export const lumOf = (r, g, b) => 0.299 * r + 0.587 * g + 0.114 * b;

export function getRgb(img, x, y, w = W) {
  const i = idx(clamp(x, 0, w - 1), clamp(y, 0, H - 1), w);
  return [img[i], img[i + 1], img[i + 2]];
}

export function setRgba(img, x, y, r, g, b, a = 255, w = W) {
  const i = idx(x, y, w);
  img[i] = r; img[i + 1] = g; img[i + 2] = b; img[i + 3] = a;
}

export function copyPx(dst, dx, dy, src, sx, sy, w = W) {
  const si = idx(sx, sy, w);
  const di = idx(dx, dy, w);
  dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = src[si + 3];
}

export function colorDiff(imgA, xA, yA, imgB, xB, yB) {
  const ia = idx(xA, yA), ib = idx(xB, yB);
  return Math.abs(imgA[ia] - imgB[ib]) + Math.abs(imgA[ia + 1] - imgB[ib + 1]) + Math.abs(imgA[ia + 2] - imgB[ib + 2]);
}

export function isPurpleSkyPixel(r, g, b) {
  const l = lumOf(r, g, b);
  if (l < 16) return false;
  const isMoon = r > 125 && g > 120 && b > 150 && (b - r) >= 12 && (b - g) >= 16;
  const isPurple = (b - g) >= 14 && (b - r) >= 6 && r < 145 && g < 120;
  const isDarkSky = r < 52 && g < 42 && b >= 34 && (b - g) >= 10 && (b - r) >= 4;
  return isMoon || isPurple || isDarkSky;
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

export function cropMasked(ref, mask, x0, y0, cw, ch) {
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

export function alphaComposite(dst, dstW, dstH, src, srcW, srcH, ox, oy) {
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
