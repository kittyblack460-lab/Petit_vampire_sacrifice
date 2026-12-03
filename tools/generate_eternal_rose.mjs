// Crimson Campus — Eternal Rose (Ruby Crystal) Animated Pixel-Art Extractor
// Generates crisp 64x64 transparent pixel-art icon + 8 seamless animation frames
// into Assets/Resources/GothicArt/UI/icon_prestige.png and icon_prestige_f0..f7.png.

import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { encodePng, writePng, clamp } from './landing_extractor/image_utils.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const SRC_PNG = path.join(ROOT, 'DesignProposals/EternalRose/eternal_rose_02_ruby_crystal.png');
const OUT_DIR = path.join(ROOT, 'Assets/Resources/GothicArt/UI');
const TMP_BMP = '/tmp/cc_eternal_rose_02_src.bmp';

const ICON_SIZE = 64;
const FRAME_COUNT = 8;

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
  // Protect pure black pixel-art outlines (0,0,0..5,5,5) from being treated as bg (~16,10,20)
  if (r + g + b <= 14) return false;
  return (dr + dg + db) <= tol && Math.max(dr, dg, db) <= Math.ceil(tol * 0.65);
}

function extractMainComponentMask(w, h, rgba, bg) {
  // 1. Exterior flood-fill from image borders
  const ext = new Uint8Array(w * h);
  const qx = new Int32Array(w * h);
  const qy = new Int32Array(w * h);
  let head = 0, tail = 0;
  const push = (x, y) => {
    if (x < 0 || y < 0 || x >= w || y >= h) return;
    const p = y * w + x;
    if (ext[p]) return;
    const i = p * 4;
    if (!isBgColor(rgba[i], rgba[i + 1], rgba[i + 2], bg, 26)) return;
    ext[p] = 1;
    qx[tail] = x;
    qy[tail] = y;
    tail++;
  };
  for (let x = 0; x < w; x++) { push(x, 0); push(x, h - 1); }
  for (let y = 0; y < h; y++) { push(0, y); push(w - 1, y); }
  while (head < tail) {
    const x = qx[head], y = qy[head];
    head++;
    push(x - 1, y); push(x + 1, y); push(x, y - 1); push(x, y + 1);
  }

  // 2. Also punch out any interior pockets matching exact background color (e.g. inside filigree curls)
  const fg = new Uint8Array(w * h);
  for (let p = 0; p < w * h; p++) {
    if (ext[p]) continue;
    const i = p * 4;
    if (isBgColor(rgba[i], rgba[i + 1], rgba[i + 2], bg, 16)) continue;
    fg[p] = 1;
  }

  // 3. Keep only the largest connected component (drops detached static sparkles cleanly)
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
      const nbrs = [
        x > 0 ? p - 1 : -1,
        x + 1 < w ? p + 1 : -1,
        y > 0 ? p - w : -1,
        y + 1 < h ? p + w : -1
      ];
      for (const np of nbrs) {
        if (np >= 0 && fg[np] && !visited[np]) {
          visited[np] = 1;
          compBuf[cTail++] = np;
        }
      }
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

function downsampleToIcon(w, h, rgba, mask, outSize) {
  let minX = w, minY = h, maxX = 0, maxY = 0;
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      if (mask[y * w + x]) {
        if (x < minX) minX = x;
        if (x > maxX) maxX = x;
        if (y < minY) minY = y;
        if (y > maxY) maxY = y;
      }
    }
  }

  const bw = maxX - minX + 1;
  const bh = maxY - minY + 1;
  // Reserve ~4px border for crisp outline + twinkling eternal star sparkles
  const pad = 4;
  const targetSpan = outSize - pad * 2;
  const scale = Math.max(bw, bh) / targetSpan;
  const drawW = bw / scale;
  const drawH = bh / scale;
  const offX = (outSize - drawW) * 0.5;
  const offY = (outSize - drawH) * 0.5;

  const out = new Uint8Array(outSize * outSize * 4);

  // Sample each target pixel cell using crisp central-kernel dominant pixel selection
  for (let oy = 0; oy < outSize; oy++) {
    for (let ox = 0; ox < outSize; ox++) {
      const sx0 = minX + (ox - offX) * scale;
      const sy0 = minY + (oy - offY) * scale;
      const sx1 = minX + (ox + 1 - offX) * scale;
      const sy1 = minY + (oy + 1 - offY) * scale;

      const ix0 = Math.max(0, Math.floor(sx0));
      const iy0 = Math.max(0, Math.floor(sy0));
      const ix1 = Math.min(w - 1, Math.floor(sx1));
      const iy1 = Math.min(h - 1, Math.floor(sy1));

      let total = 0;
      let hits = 0;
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

      // Pick the median-luminance pixel among foreground samples for razor-sharp pixel art
      samples.sort((a, b) => (a[0] * 3 + a[1] * 6 + a[2]) - (b[0] * 3 + b[1] * 6 + b[2]));
      // Preserve bright specular glints on ruby petals if at least 22% of cell is bright specular
      const brightCount = samples.filter(s => s[0] > 215 && s[1] > 180).length;
      const picked = (brightCount >= Math.max(2, samples.length * 0.22))
        ? samples[samples.length - 1 - Math.floor(brightCount * 0.35)]
        : samples[Math.floor(samples.length * 0.5)];

      const di = (oy * outSize + ox) * 4;
      out[di] = picked[0];
      out[di + 1] = picked[1];
      out[di + 2] = picked[2];
      out[di + 3] = 255;
    }
  }

  // Clean stray 1px dark bg fringe and ensure crisp 1px obsidian outer outline
  const hasAlpha = (x, y) => x >= 0 && y >= 0 && x < outSize && y < outSize && out[(y * outSize + x) * 4 + 3] > 0;
  const solid = new Uint8Array(outSize * outSize);
  for (let y = 0; y < outSize; y++) {
    for (let x = 0; x < outSize; x++) {
      if (hasAlpha(x, y)) solid[y * outSize + x] = 1;
    }
  }
  // Remove isolated single speckles not connected to 2+ neighbors
  for (let y = 1; y < outSize - 1; y++) {
    for (let x = 1; x < outSize - 1; x++) {
      if (!solid[y * outSize + x]) continue;
      let n = 0;
      if (solid[y * outSize + x - 1]) n++;
      if (solid[y * outSize + x + 1]) n++;
      if (solid[(y - 1) * outSize + x]) n++;
      if (solid[(y + 1) * outSize + x]) n++;
      if (n === 0) {
        const di = (y * outSize + x) * 4;
        out[di + 3] = 0;
        solid[y * outSize + x] = 0;
      }
    }
  }

  // Normalize very dark outline pixels to crisp obsidian (#0a050d) for uniform Castlevania polish
  for (let y = 0; y < outSize; y++) {
    for (let x = 0; x < outSize; x++) {
      const di = (y * outSize + x) * 4;
      if (out[di + 3] === 0) continue;
      const lum = out[di] * 0.299 + out[di + 1] * 0.587 + out[di + 2] * 0.114;
      if (lum < 18) {
        out[di] = 10;
        out[di + 1] = 5;
        out[di + 2] = 13;
      }
    }
  }

  return out;
}

function blendPx(buf, size, x, y, r, g, b, a) {
  if (x < 0 || y < 0 || x >= size || y >= size || a <= 0) return;
  const i = (y * size + x) * 4;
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

function drawPixelStar(buf, size, cx, cy, stage, tint = 'gold') {
  // stage: 0 = off, 1 = tiny dot, 2 = 3px cross, 3 = 5px gleaming diamond-cross
  if (stage <= 0) return;
  const outer = tint === 'ruby' ? [255, 118, 152] : [248, 212, 108];
  const mid = tint === 'ruby' ? [255, 198, 215] : [255, 240, 186];
  const core = [255, 252, 245];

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
  // stage === 3: full crisp 5px eternal star sparkle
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

function buildAnimatedFrame(base, size, frameIdx, totalFrames) {
  const out = new Uint8Array(base);
  const phase = frameIdx / totalFrames; // 0 .. <1
  const breathe = 0.5 + 0.5 * Math.sin(phase * Math.PI * 2);

  // Diagonal crystal gleam sweep across the ruby blossom (top-left -> bottom-right)
  // Active strongly during first 65% of loop, then quiet shimmer for clean rhythm
  const sweepPos = -6 + phase * 62;
  const silverSweepPos = 58 - phase * 58;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (out[i + 3] === 0) continue;

      let r = out[i], g = out[i + 1], b = out[i + 2];
      const isRuby = (r > 78 && (r - g) > 28 && (r - b) > 16 && y < 38);
      const isFiligree = (!isRuby && (r + g + b) > 120 && Math.abs(r - g) < 28 && Math.abs(g - b) < 28 && y >= 22);

      if (isRuby) {
        // 1. Subtle breathing inner crystal fire
        const fire = (breathe - 0.5) * 16;
        r = clamp(r + fire * 1.15, 0, 255);
        g = clamp(g + fire * 0.30, 0, 255);
        b = clamp(b + fire * 0.48, 0, 255);

        // 2. Crisp diagonal facet gleam sweep across ruby petals
        const diag = (x * 0.85 + y * 0.95) - 18;
        const dist = Math.abs(diag - sweepPos);
        if (dist < 4.2) {
          const t = 1 - dist / 4.2;
          const k = t * t * 0.62;
          r = clamp(r + (255 - r) * k, 0, 255);
          g = clamp(g + (232 - g) * k * 0.88, 0, 255);
          b = clamp(b + (242 - b) * k * 0.92, 0, 255);
        }
      } else if (isFiligree) {
        // 3. Cool antique-silver shimmer gliding across filigree calyx & leaves
        const diag = (x * 0.7 + y * 0.85);
        const dist = Math.abs(diag - silverSweepPos);
        if (dist < 4.5) {
          const t = 1 - dist / 4.5;
          const k = t * t * 0.42;
          r = clamp(r + (248 - r) * k, 0, 255);
          g = clamp(g + (244 - g) * k, 0, 255);
          b = clamp(b + (232 - b) * k, 0, 255);
        }
      }

      out[i] = Math.round(r);
      out[i + 1] = Math.round(g);
      out[i + 2] = Math.round(b);
    }
  }

  // 4. Staggered twinkling eternal pixel-art star sparkles around the rose + on facet tips
  const sparkles = [
    // Ambient golden eternal motes around the silhouette
    { x: 52, y: 11, offset: 0, tint: 'gold' },
    { x: 13, y: 24, offset: 2, tint: 'gold' },
    { x: 54, y: 31, offset: 4, tint: 'gold' },
    { x: 19, y: 7,  offset: 6, tint: 'gold' },
    { x: 47, y: 51, offset: 5, tint: 'gold' },
    // Crisp ruby-white crystal glints directly on petal facet tips
    { x: 48, y: 19, offset: 1, tint: 'ruby' },
    { x: 25, y: 13, offset: 3, tint: 'ruby' },
    { x: 40, y: 25, offset: 7, tint: 'ruby' },
  ];

  // 8-step twinkle curve per sparkle
  const curve = [1, 2, 3, 2, 1, 0, 0, 0];
  for (const sp of sparkles) {
    const stage = curve[(frameIdx + sp.offset) % totalFrames];
    drawPixelStar(out, size, sp.x, sp.y, stage, sp.tint);
  }

  return out;
}

function buildContactSheet(frames, size) {
  const scale = 3; // 3x crisp nearest-neighbor upscale for clear inspection
  const pad = 10;
  const cell = size * scale;
  const sw = frames.length * (cell + pad) + pad;
  const sh = cell + pad * 2;
  const sheet = new Uint8Array(sw * sh * 4);

  // Fill dark obsidian backdrop for inspection sheet
  for (let p = 0; p < sw * sh; p++) {
    sheet[p * 4] = 16;
    sheet[p * 4 + 1] = 10;
    sheet[p * 4 + 2] = 20;
    sheet[p * 4 + 3] = 255;
  }

  for (let f = 0; f < frames.length; f++) {
    const ox = pad + f * (cell + pad);
    const oy = pad;
    const src = frames[f];
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const si = (y * size + x) * 4;
        const sa = src[si + 3] / 255;
        if (sa <= 0) continue;
        for (let dy = 0; dy < scale; dy++) {
          for (let dx = 0; dx < scale; dx++) {
            const di = ((oy + y * scale + dy) * sw + (ox + x * scale + dx)) * 4;
            sheet[di] = Math.round(sheet[di] * (1 - sa) + src[si] * sa);
            sheet[di + 1] = Math.round(sheet[di + 1] * (1 - sa) + src[si + 1] * sa);
            sheet[di + 2] = Math.round(sheet[di + 2] * (1 - sa) + src[si + 2] * sa);
            sheet[di + 3] = 255;
          }
        }
      }
    }
  }
  return { w: sw, h: sh, rgba: sheet };
}

function main() {
  if (!fs.existsSync(SRC_PNG)) {
    throw new Error(`Source PNG not found: ${SRC_PNG}`);
  }
  execFileSync('/usr/bin/sips', ['-s', 'format', 'bmp', SRC_PNG, '--out', TMP_BMP], { stdio: 'ignore' });
  const { w, h, rgba } = readBmpAny(TMP_BMP);
  fs.unlinkSync(TMP_BMP);

  const bg = [rgba[0], rgba[1], rgba[2]];
  const mask = extractMainComponentMask(w, h, rgba, bg);
  const baseIcon = downsampleToIcon(w, h, rgba, mask, ICON_SIZE);

  const frames = [];
  for (let f = 0; f < FRAME_COUNT; f++) {
    const frameBuf = buildAnimatedFrame(baseIcon, ICON_SIZE, f, FRAME_COUNT);
    frames.push(frameBuf);
    writePng(path.join(OUT_DIR, `icon_prestige_f${f}.png`), ICON_SIZE, ICON_SIZE, frameBuf);
  }
  // Base static fallback = frame 0 (crisp hero pose with active glint)
  writePng(path.join(OUT_DIR, 'icon_prestige.png'), ICON_SIZE, ICON_SIZE, frames[0]);

  // Also save preview contact sheet inside DesignProposals/EternalRose/
  const sheet = buildContactSheet(frames, ICON_SIZE);
  writePng(path.join(ROOT, 'DesignProposals/EternalRose/eternal_rose_02_anim_sheet.png'), sheet.w, sheet.h, sheet.rgba);
  console.log(`Generated ${FRAME_COUNT} animated ${ICON_SIZE}x${ICON_SIZE} transparent PNGs in ${OUT_DIR}`);
}

main();
