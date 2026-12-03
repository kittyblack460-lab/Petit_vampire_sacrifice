#!/usr/bin/env node
// Generates blank gothic coffin button plates (primary 224x56 & secondary 216x50,
// active + dark states) by preserving the exact pixel-art bevel/corners of the
// existing landing buttons and filling only the center text interior from clean
// side scanlines. Zero external dependencies.

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { writePng } from './landing_extractor/image_utils.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const LANDING_DIR = path.resolve(__dirname, '..', 'Assets', 'Resources', 'GothicArt', 'Landing');

function paethPredictor(a, b, c) {
  const p = a + b - c;
  const pa = Math.abs(p - a);
  const pb = Math.abs(p - b);
  const pc = Math.abs(p - c);
  if (pa <= pb && pa <= pc) return a;
  if (pb <= pc) return b;
  return c;
}

function readPngRgba(filePath) {
  const buf = fs.readFileSync(filePath);
  const sig = [137, 80, 78, 71, 13, 10, 26, 10];
  for (let i = 0; i < 8; i++) {
    if (buf[i] !== sig[i]) throw new Error(`Not a PNG: ${filePath}`);
  }

  let off = 8;
  let w = 0, h = 0, bitDepth = 0, colorType = 0;
  const idatChunks = [];
  while (off < buf.length) {
    const len = buf.readUInt32BE(off);
    const type = buf.toString('ascii', off + 4, off + 8);
    const data = buf.subarray(off + 8, off + 8 + len);
    off += 12 + len;
    if (type === 'IHDR') {
      w = data.readUInt32BE(0);
      h = data.readUInt32BE(4);
      bitDepth = data[8];
      colorType = data[9];
    } else if (type === 'IDAT') {
      idatChunks.push(data);
    } else if (type === 'IEND') {
      break;
    }
  }

  if (bitDepth !== 8 || colorType !== 6) {
    throw new Error(`Unsupported PNG format (${bitDepth}bit, type ${colorType}) in ${filePath}`);
  }

  const raw = zlib.inflateSync(Buffer.concat(idatChunks));
  const bpp = 4;
  const stride = w * bpp;
  const rgba = new Uint8Array(w * h * 4);

  for (let y = 0; y < h; y++) {
    const filter = raw[y * (stride + 1)];
    const rowStart = y * (stride + 1) + 1;
    const dstStart = y * stride;
    for (let i = 0; i < stride; i++) {
      const x = raw[rowStart + i];
      const a = i >= bpp ? rgba[dstStart + i - bpp] : 0;
      const b = y > 0 ? rgba[dstStart - stride + i] : 0;
      const c = (i >= bpp && y > 0) ? rgba[dstStart - stride + i - bpp] : 0;
      let v;
      if (filter === 0) v = x;
      else if (filter === 1) v = (x + a) & 0xff;
      else if (filter === 2) v = (x + b) & 0xff;
      else if (filter === 3) v = (x + ((a + b) >> 1)) & 0xff;
      else if (filter === 4) v = (x + paethPredictor(a, b, c)) & 0xff;
      else throw new Error(`Unknown PNG filter ${filter}`);
      rgba[dstStart + i] = v;
    }
  }
  return { w, h, rgba };
}

function clearButtonText(png, padX, padY) {
  const { w, h } = png;
  const out = new Uint8Array(png.rgba);

  for (let y = padY; y < h - padY; y++) {
    // Sample clean interior fill from left and right margins outside the text zone
    const sampleXs = [padX - 2, padX - 1, w - padX, w - padX + 1];
    let sr = 0, sg = 0, sb = 0, sa = 0;
    for (const sx of sampleXs) {
      const si = (y * w + sx) * 4;
      sr += png.rgba[si];
      sg += png.rgba[si + 1];
      sb += png.rgba[si + 2];
      sa += png.rgba[si + 3];
    }
    const r = Math.round(sr / sampleXs.length);
    const g = Math.round(sg / sampleXs.length);
    const b = Math.round(sb / sampleXs.length);
    const a = Math.round(sa / sampleXs.length);

    for (let x = padX; x < w - padX; x++) {
      const di = (y * w + x) * 4;
      out[di] = r;
      out[di + 1] = g;
      out[di + 2] = b;
      out[di + 3] = a;
    }
  }

  return out;
}

const specs = [
  { src: 'landing_btn_solo_active.png',     dst: 'landing_btn_primary_active.png',   padX: 24, padY: 11 },
  { src: 'landing_btn_solo_dark.png',       dst: 'landing_btn_primary_dark.png',     padX: 24, padY: 11 },
  { src: 'landing_btn_settings_active.png', dst: 'landing_btn_secondary_active.png', padX: 22, padY: 10 },
  { src: 'landing_btn_settings_dark.png',   dst: 'landing_btn_secondary_dark.png',   padX: 22, padY: 10 },
];

for (const s of specs) {
  const png = readPngRgba(path.join(LANDING_DIR, s.src));
  const clean = clearButtonText(png, s.padX, s.padY);
  const outPath = path.join(LANDING_DIR, s.dst);
  writePng(outPath, png.w, png.h, clean);
  console.log(`[LandingButtons] Generated ${s.dst} (${png.w}x${png.h}) from ${s.src}`);
}
