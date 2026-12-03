// Pure-JS GIF89a animated encoder (256-color quantized palette, LZW, infinite loop).
// Zero external dependencies — crisp pixel-art output with exact color preservation.

import fs from 'node:fs';
import path from 'node:path';

/**
 * Quantize RGBA frames into a shared <=256 color palette using popularity + median-cut
 * refinement so bright pixel-art highlights, ruby tones, and gold sparkles stay vivid.
 */
function buildGlobalPalette(frames, w, h) {
  // Collect unique colors bucketed at 5-bit/channel (32x32x32) with exact mean RGB
  const buckets = new Map();
  for (const rgba of frames) {
    for (let i = 0; i < w * h * 4; i += 4) {
      const r = rgba[i];
      const g = rgba[i + 1];
      const b = rgba[i + 2];
      const key = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
      let entry = buckets.get(key);
      if (!entry) {
        entry = { rSum: 0, gSum: 0, bSum: 0, count: 0 };
        buckets.set(key, entry);
      }
      entry.rSum += r;
      entry.gSum += g;
      entry.bSum += b;
      entry.count++;
    }
  }

  const colors = [];
  for (const e of buckets.values()) {
    colors.push({
      r: Math.round(e.rSum / e.count),
      g: Math.round(e.gSum / e.count),
      b: Math.round(e.bSum / e.count),
      count: e.count,
    });
  }

  // If <= 256 unique buckets, use them directly!
  let palette;
  if (colors.length <= 256) {
    palette = colors.map(c => [c.r, c.g, c.b]);
  } else {
    // Median-cut box splitting up to 256 boxes (weighted by range & pixel mass)
    const boxes = [colors];
    while (boxes.length < 256) {
      let bestIdx = -1;
      let bestScore = -1;
      let bestChannel = 'r';

      for (let i = 0; i < boxes.length; i++) {
        const box = boxes[i];
        if (box.length < 2) continue;
        let rMin = 255, rMax = 0, gMin = 255, gMax = 0, bMin = 255, bMax = 0;
        let mass = 0;
        for (const c of box) {
          if (c.r < rMin) rMin = c.r; if (c.r > rMax) rMax = c.r;
          if (c.g < gMin) gMin = c.g; if (c.g > gMax) gMax = c.g;
          if (c.b < bMin) bMin = c.b; if (c.b > bMax) bMax = c.b;
          mass += c.count;
        }
        const rSpan = rMax - rMin;
        const gSpan = gMax - gMin;
        const bSpan = bMax - bMin;
        const maxSpan = Math.max(rSpan, gSpan, bSpan);
        if (maxSpan === 0) continue;
        // Favor wide color gamut + meaningful pixel presence so tiny bright sparkles survive!
        const score = maxSpan * Math.pow(mass, 0.35);
        if (score > bestScore) {
          bestScore = score;
          bestIdx = i;
          bestChannel = (rSpan >= gSpan && rSpan >= bSpan) ? 'r' : (gSpan >= bSpan ? 'g' : 'b');
        }
      }

      if (bestIdx < 0) break;
      const box = boxes.splice(bestIdx, 1)[0];
      box.sort((a, b) => a[bestChannel] - b[bestChannel]);
      const mid = Math.max(1, Math.floor(box.length / 2));
      boxes.push(box.slice(0, mid), box.slice(mid));
    }

    palette = boxes.map(box => {
      let rS = 0, gS = 0, bS = 0, wS = 0;
      for (const c of box) {
        const wt = Math.max(1, Math.sqrt(c.count));
        rS += c.r * wt; gS += c.g * wt; bS += c.b * wt; wS += wt;
      }
      return [Math.round(rS / wS), Math.round(gS / wS), Math.round(bS / wS)];
    });
  }

  while (palette.length < 256) palette.push([0, 0, 0]);
  return palette;
}

function mapFrameToIndices(rgba, w, h, palette) {
  const out = new Uint8Array(w * h);
  const cache = new Map();
  for (let p = 0; p < w * h; p++) {
    const i = p * 4;
    const r = rgba[i], g = rgba[i + 1], b = rgba[i + 2];
    const key = (r << 16) | (g << 8) | b;
    let best = cache.get(key);
    if (best === undefined) {
      let bestDist = 1e9;
      best = 0;
      for (let c = 0; c < palette.length; c++) {
        const dr = r - palette[c][0];
        const dg = g - palette[c][1];
        const db = b - palette[c][2];
        // Slight perceptual weighting preserving reds & luminance
        const d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
        if (d < bestDist) {
          bestDist = d;
          best = c;
          if (d === 0) break;
        }
      }
      cache.set(key, best);
    }
    out[p] = best;
  }
  return out;
}

/**
 * Standard GIF LZW compressor (minCodeSize = 8 -> clear=256, eoi=257).
 */
function lzwEncode(indices, minCodeSize = 8) {
  const clearCode = 1 << minCodeSize;
  const eoiCode = clearCode + 1;
  let codeSize = minCodeSize + 1;
  let nextCode = eoiCode + 1;

  // Trie stored as flat Int32Array: children[node * 256 + byte]
  // Using Map per prefix is very fast for small pixel-art GIFs
  let table = new Map();
  const resetTable = () => {
    table = new Map();
    codeSize = minCodeSize + 1;
    nextCode = eoiCode + 1;
  };

  const bytes = [];
  let bitBuf = 0;
  let bitCount = 0;

  const emitCode = (code) => {
    bitBuf |= (code << bitCount);
    bitCount += codeSize;
    while (bitCount >= 8) {
      bytes.push(bitBuf & 0xff);
      bitBuf >>>= 8;
      bitCount -= 8;
    }
  };

  emitCode(clearCode);
  let prefix = indices[0];

  for (let i = 1; i < indices.length; i++) {
    const k = indices[i];
    const key = (prefix << 8) | k;
    const found = table.get(key);
    if (found !== undefined) {
      prefix = found;
    } else {
      emitCode(prefix);
      if (nextCode < 4096) {
        table.set(key, nextCode);
        if (nextCode === (1 << codeSize) && codeSize < 12) {
          codeSize++;
        }
        nextCode++;
      } else {
        emitCode(clearCode);
        resetTable();
      }
      prefix = k;
    }
  }

  emitCode(prefix);
  emitCode(eoiCode);
  if (bitCount > 0) bytes.push(bitBuf & 0xff);

  // Pack into GIF sub-blocks (max 255 bytes each)
  const out = [minCodeSize];
  for (let off = 0; off < bytes.length; off += 255) {
    const len = Math.min(255, bytes.length - off);
    out.push(len);
    for (let j = 0; j < len; j++) out.push(bytes[off + j]);
  }
  out.push(0); // block terminator
  return Buffer.from(out);
}

/**
 * Encode an array of RGBA Uint8Array frames into a looping GIF89a Buffer.
 * @param {number} w Width in pixels
 * @param {number} h Height in pixels
 * @param {Uint8Array[]} frames Array of w*h*4 RGBA buffers (opaque)
 * @param {number} delayCentisecs Frame delay in 1/100s (e.g., 9 = 90ms ~ 11.1 fps)
 */
export function encodeGif(w, h, frames, delayCentisecs = 9) {
  const palette = buildGlobalPalette(frames, w, h);
  const chunks = [];

  // Header
  chunks.push(Buffer.from('GIF89a', 'ascii'));

  // Logical Screen Descriptor (Global Color Table, 256 colors => packed 0xF7)
  const lsd = Buffer.alloc(7);
  lsd.writeUInt16LE(w, 0);
  lsd.writeUInt16LE(h, 2);
  lsd[4] = 0xf7; // GCT flag=1, color res=7, sort=0, size=7 (2^(7+1)=256)
  lsd[5] = 0;    // bg color index
  lsd[6] = 0;    // pixel aspect ratio
  chunks.push(lsd);

  // Global Color Table (256 * 3 bytes)
  const gct = Buffer.alloc(256 * 3);
  for (let i = 0; i < 256; i++) {
    gct[i * 3] = palette[i][0];
    gct[i * 3 + 1] = palette[i][1];
    gct[i * 3 + 2] = palette[i][2];
  }
  chunks.push(gct);

  // NETSCAPE2.0 Application Extension (infinite loop)
  chunks.push(Buffer.from([
    0x21, 0xff, 0x0b,
    0x4e, 0x45, 0x54, 0x53, 0x43, 0x41, 0x50, 0x45, 0x32, 0x2e, 0x30,
    0x03, 0x01, 0x00, 0x00, 0x00,
  ]));

  // Frames
  for (const rgba of frames) {
    // Graphic Control Extension
    const gce = Buffer.alloc(8);
    gce[0] = 0x21;
    gce[1] = 0xf9;
    gce[2] = 0x04;
    gce[3] = 0x04; // disposal=1 (do not dispose; full opaque frames overwrite cleanly)
    gce.writeUInt16LE(delayCentisecs, 4);
    gce[6] = 0;
    gce[7] = 0;
    chunks.push(gce);

    // Image Descriptor
    const desc = Buffer.alloc(10);
    desc[0] = 0x2c;
    desc.writeUInt16LE(0, 1);
    desc.writeUInt16LE(0, 3);
    desc.writeUInt16LE(w, 5);
    desc.writeUInt16LE(h, 7);
    desc[9] = 0x00; // no local color table, not interlaced
    chunks.push(desc);

    // Indexed image data (LZW)
    const indices = mapFrameToIndices(rgba, w, h, palette);
    chunks.push(lzwEncode(indices, 8));
  }

  // Trailer
  chunks.push(Buffer.from([0x3b]));
  return Buffer.concat(chunks);
}

export function writeGif(filePath, w, h, frames, delayCentisecs = 9) {
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, encodeGif(w, h, frames, delayCentisecs));
}
