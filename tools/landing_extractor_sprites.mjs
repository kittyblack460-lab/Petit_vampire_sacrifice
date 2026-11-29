// Companion module for tools/extract_landing_assets.mjs
// Handles exact button state remapping, 9-character segmentation + 4-frame walk cycles,
// ambient pixel-art sprites (heart, bats, blood drop), and visual verification previews.

import path from 'node:path';

export function extractButtons(ref, ctx) {
  const { idx, lumOf, clamp } = ctx;
  const specs = [
    { id: 'solo',     refState: 'active', rect: { x: 688, y: 128, w: 224, h: 56 }, inner: { x: 693, y: 134, x1: 906, y1: 177 } },
    { id: 'multi',    refState: 'dark',   rect: { x: 692, y: 197, w: 216, h: 52 }, inner: { x: 698, y: 204, x1: 900, y1: 242 } },
    { id: 'settings', refState: 'dark',   rect: { x: 692, y: 263, w: 216, h: 50 }, inner: { x: 698, y: 268, x1: 900, y1: 307 } },
    { id: 'quit',     refState: 'dark',   rect: { x: 692, y: 328, w: 216, h: 50 }, inner: { x: 698, y: 333, x1: 900, y1: 372 } },
  ];

  const CRIMSON_FILL = [102, 13, 27];
  const CRIMSON_HI   = [142, 47, 58];
  const CRIMSON_SHAD = [30, 0, 3];
  const DARK_FILL    = [31, 30, 35];
  const DARK_HI      = [61, 61, 66];
  const DARK_SHAD    = [10, 10, 14];

  const results = {};
  for (const s of specs) {
    const { x: rx, y: ry, w, h } = s.rect;
    const orig = new Uint8Array(w * h * 4);
    for (let ly = 0; ly < h; ly++) {
      for (let lx = 0; lx < w; lx++) {
        const si = idx(rx + lx, ry + ly);
        const di = (ly * w + lx) * 4;
        orig[di] = ref[si]; orig[di + 1] = ref[si + 1]; orig[di + 2] = ref[si + 2]; orig[di + 3] = 255;
      }
    }

    const swapped = new Uint8Array(orig);
    const ix0 = s.inner.x - rx, iy0 = s.inner.y - ry;
    const ix1 = s.inner.x1 - rx, iy1 = s.inner.y1 - ry;

    for (let ly = iy0; ly <= iy1; ly++) {
      for (let lx = ix0; lx <= ix1; lx++) {
        const dL = lx - ix0, dR = ix1 - lx, dT = ly - iy0, dB = iy1 - ly;
        const cornerDist = Math.min(dL + dT, dR + dT, dL + dB, dR + dB);
        if (cornerDist <= 9) continue;

        const di = (ly * w + lx) * 4;
        const r = orig[di], g = orig[di + 1], b = orig[di + 2];
        const l = lumOf(r, g, b);

        if (s.refState === 'active') {
          const isRim = dT <= 3 || dB <= 2 || dL <= 3 || dR <= 3 || cornerDist <= 12;
          const textAmt = clamp((Math.min(g, b) - 24) / 185, 0, 1);
          if (!isRim && textAmt > 0.04) {
            const t = clamp((Math.min(g, b) - 18) / 195, 0, 1);
            swapped[di]     = Math.round(DARK_FILL[0] * (1 - t) + r * t);
            swapped[di + 1] = Math.round(DARK_FILL[1] * (1 - t) + g * t);
            swapped[di + 2] = Math.round(DARK_FILL[2] * (1 - t) + b * t);
          } else if (dT === 0 || dB === 0 || dL === 0 || dR === 0) {
            swapped[di] = DARK_SHAD[0]; swapped[di + 1] = DARK_SHAD[1]; swapped[di + 2] = DARK_SHAD[2];
          } else if (dT <= 2) {
            swapped[di] = DARK_HI[0]; swapped[di + 1] = DARK_HI[1]; swapped[di + 2] = DARK_HI[2];
          } else if (dL <= 2 || dR <= 2 || dB <= 1 || cornerDist <= 11) {
            swapped[di] = 24; swapped[di + 1] = 24; swapped[di + 2] = 29;
          } else {
            const vShade = Math.round((ly - iy0) / (iy1 - iy0) * 2 - 1);
            swapped[di]     = clamp(DARK_FILL[0] + vShade, 0, 255);
            swapped[di + 1] = clamp(DARK_FILL[1] + vShade, 0, 255);
            swapped[di + 2] = clamp(DARK_FILL[2] + vShade, 0, 255);
          }
        } else {
          const isTextZone = dT >= 5 && dB >= 5 && dL >= 12 && dR >= 12;
          if (isTextZone && l > 38) {
            const t = clamp((l - 31) / 192, 0, 1);
            const txtR = clamp(r + 12, 0, 255), txtG = clamp(g + 4, 0, 255), txtB = clamp(b + 4, 0, 255);
            swapped[di]     = Math.round(CRIMSON_FILL[0] * (1 - t) + txtR * t);
            swapped[di + 1] = Math.round(CRIMSON_FILL[1] * (1 - t) + txtG * t);
            swapped[di + 2] = Math.round(CRIMSON_FILL[2] * (1 - t) + txtB * t);
          } else if (dT === 0 || dB === 0 || dL === 0 || dR === 0) {
            swapped[di] = CRIMSON_SHAD[0]; swapped[di + 1] = CRIMSON_SHAD[1]; swapped[di + 2] = CRIMSON_SHAD[2];
          } else if (dT <= 2 || dL <= 2 || dR <= 2 || dB <= 1 || cornerDist <= 11) {
            const k = (dT === 1 || dL === 1 || dR === 1) ? 0.85 : 1.0;
            swapped[di]     = Math.round(CRIMSON_HI[0] * k);
            swapped[di + 1] = Math.round(CRIMSON_HI[1] * k);
            swapped[di + 2] = Math.round(CRIMSON_HI[2] * k);
          } else {
            const tY = (ly - iy0) / (iy1 - iy0);
            swapped[di]     = Math.round(105 - tY * 5);
            swapped[di + 1] = Math.round(11 + tY * 4);
            swapped[di + 2] = Math.round(25 + tY * 2);
          }
        }
      }
    }

    results[s.id] = {
      rect: s.rect,
      active: s.refState === 'active' ? orig : swapped,
      dark:   s.refState === 'dark'   ? orig : swapped,
    };
  }
  return results;
}

export function extractCharacters(ref, bgClean, borderMask, ctx) {
  const { W, getRgb, colorDiff, lumOf, floodFillExterior, cropMasked } = ctx;
  const defs = [
    {
      id: 'vamp', x0: 418, y0: 350, x1: 504, y1: 480,
      splitRatio: 0.78, hasCape: true, capeSplitRatio: 0.48,
      allowPx: (gx, gy) => !(gx < 450 && gy < 388) && !(gx < 436 && gy < 408),
    },
    {
      id: 'girl_0', x0: 348, y0: 394, x1: 406, y1: 496,
      splitRatio: 0.77, hasCape: false,
      allowPx: (gx, gy) => !(gx <= 353 && gy >= 438 && gy <= 466),
    },
    {
      id: 'girl_1', x0: 306, y0: 370, x1: 355, y1: 470,
      splitRatio: 0.76, hasCape: false,
      allowPx: (gx, gy) => {
        if (gx < 322 && gy < 375) return false;
        if (gx < 312 && gy >= 378 && gy <= 436) return false;
        if (gx >= 351 && gy >= 402 && gy <= 440) return false;
        return true;
      },
    },
    {
      id: 'girl_2', x0: 258, y0: 378, x1: 308, y1: 490,
      splitRatio: 0.78, hasCape: false,
      allowPx: (gx, gy) => {
        if (gx < 261 && gy >= 388 && gy <= 448) return false;
        if (gx > 304 && gy >= 382 && gy <= 466) return false;
        return true;
      },
    },
    {
      id: 'girl_3', x0: 205, y0: 374, x1: 258, y1: 465,
      splitRatio: 0.76, hasCape: false,
      allowPx: (gx, gy) => {
        if (gx >= 241 && gy <= 381) return false;
        if (gx <= 216 && gy >= 446) return false;
        if (gx <= 212 && gy >= 416) return false;
        if (gx >= 256 && gy >= 388) return false;
        return true;
      },
    },
    {
      id: 'girl_4', x0: 151, y0: 382, x1: 215, y1: 498,
      splitRatio: 0.78, hasCape: true, capeSplitRatio: 0.40,
      allowPx: (gx, gy) => !(gx <= 156 && gy <= 428) && !(gx >= 209 && gy <= 428),
    },
    {
      id: 'girl_5', x0: 112, y0: 376, x1: 162, y1: 472,
      splitRatio: 0.76, hasCape: false,
      allowPx: (gx, gy) => {
        if (gx <= 115 && gy >= 412 && gy <= 452) return false;
        if (gx >= 153 && gy >= 428) return false;
        if (gx >= 157 && gy >= 386) return false;
        return true;
      },
    },
    {
      id: 'girl_6', x0: 51, y0: 382, x1: 116, y1: 492,
      splitRatio: 0.78, hasCape: true, capeSplitRatio: 0.40,
      allowPx: (gx, gy) => {
        if (gy <= 384 && gx <= 98) return false;
        if (gx <= 64 && gy <= 394) return false;
        if (gx <= 54 && gy <= 424) return false;
        if (gx <= 55 && gy >= 446) return false;
        if (gx >= 113 && gy <= 416) return false;
        return true;
      },
    },
    {
      id: 'girl_7', x0: 21, y0: 368, x1: 54, y1: 465,
      splitRatio: 0.77, hasCape: false,
      allowPx: (gx, gy) => {
        if (borderMask[gy * W + gx]) return false;
        if (gx >= 51 && gy >= 422) return false;
        if (gx >= 48 && gy <= 388) return false;
        return true;
      },
    },
  ];

  const outChars = {};
  for (const d of defs) {
    const bw = d.x1 - d.x0 + 1;
    const bh = d.y1 - d.y0 + 1;

    const core = new Uint8Array(bw * bh);
    for (let ly = 0; ly < bh; ly++) {
      const gy = d.y0 + ly;
      for (let lx = 0; lx < bw; lx++) {
        const gx = d.x0 + lx;
        if (!d.allowPx(gx, gy)) continue;
        const [r, g, b] = getRgb(ref, gx, gy);
        const diff = colorDiff(ref, gx, gy, bgClean, gx, gy);
        const l = lumOf(r, g, b);
        const isWarmOrBright = (r > 130 && g > 110 && b > 110) || (r > 85 && (r - b) > 22) || (r > 90 && (r - g) > 35);
        const isStrongDiff = diff >= 42 && !(l < 24 && diff < 65);
        if (isStrongDiff || isWarmOrBright) core[ly * bw + lx] = 1;
      }
    }

    const cid = new Int32Array(bw * bh).fill(-1);
    const compSizes = [];
    let bestC = -1, bestSz = 0;
    for (let i = 0; i < bw * bh; i++) {
      if (!core[i] || cid[i] !== -1) continue;
      const q = [i]; cid[i] = compSizes.length;
      for (let k = 0; k < q.length; k++) {
        const p = q[k], px = p % bw, py = (p / bw) | 0;
        for (let dy = -2; dy <= 2; dy++) {
          for (let dx = -2; dx <= 2; dx++) {
            const nx = px + dx, ny = py + dy;
            if (nx < 0 || ny < 0 || nx >= bw || ny >= bh) continue;
            const np = ny * bw + nx;
            if (core[np] && cid[np] === -1) { cid[np] = cid[i]; q.push(np); }
          }
        }
      }
      compSizes.push(q.length);
      if (q.length > bestSz) { bestSz = q.length; bestC = cid[i]; }
    }
    const cleanCore = new Uint8Array(bw * bh);
    for (let i = 0; i < bw * bh; i++) {
      if (cid[i] === bestC || (cid[i] !== -1 && compSizes[cid[i]] >= 45)) cleanCore[i] = 1;
    }

    const mask = new Uint8Array(cleanCore);
    for (let iter = 0; iter < 2; iter++) {
      const prev = new Uint8Array(mask);
      for (let ly = 1; ly < bh - 1; ly++) {
        const gy = d.y0 + ly;
        for (let lx = 1; lx < bw - 1; lx++) {
          const gx = d.x0 + lx;
          const p = ly * bw + lx;
          if (prev[p] || !d.allowPx(gx, gy)) continue;
          const hasNbr = prev[p - 1] || prev[p + 1] || prev[p - bw] || prev[p + bw]
            || prev[p - bw - 1] || prev[p - bw + 1] || prev[p + bw - 1] || prev[p + bw + 1];
          if (!hasNbr) continue;
          const [r, g, b] = getRgb(ref, gx, gy);
          if (lumOf(r, g, b) < 36) mask[p] = 1;
        }
      }
    }

    const seeds = [];
    for (let x = 0; x < bw; x++) { seeds.push([x, 0], [x, bh - 1]); }
    for (let y = 0; y < bh; y++) { seeds.push([0, y], [bw - 1, y]); }
    const ext = floodFillExterior(bw, bh, (lx, ly) => !mask[ly * bw + lx], seeds);
    for (let i = 0; i < bw * bh; i++) if (!ext[i]) mask[i] = 1;

    const finalMask = new Uint8Array(mask);
    for (let ly = 1; ly < bh - 1; ly++) {
      const gy = d.y0 + ly;
      for (let lx = 1; lx < bw - 1; lx++) {
        const gx = d.x0 + lx;
        const p = ly * bw + lx;
        if (!mask[p]) continue;
        if (mask[p - 1] && mask[p + 1] && mask[p - bw] && mask[p + bw]) continue;
        const [r, g, b] = getRgb(ref, gx, gy);
        const diff = colorDiff(ref, gx, gy, bgClean, gx, gy);
        if (lumOf(r, g, b) > 36 && diff < 32) finalMask[p] = 0;
      }
    }

    const fCid = new Int32Array(bw * bh).fill(-1);
    let fBest = -1, fBestSz = 0, fc = 0;
    for (let i = 0; i < bw * bh; i++) {
      if (!finalMask[i] || fCid[i] !== -1) continue;
      const q = [i]; fCid[i] = fc;
      for (let k = 0; k < q.length; k++) {
        const p = q[k], px = p % bw, py = (p / bw) | 0;
        for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
          if (nx < 0 || ny < 0 || nx >= bw || ny >= bh) continue;
          const np = ny * bw + nx;
          if (finalMask[np] && fCid[np] === -1) { fCid[np] = fc; q.push(np); }
        }
      }
      if (q.length > fBestSz) { fBestSz = q.length; fBest = fc; }
      fc++;
    }
    for (let i = 0; i < bw * bh; i++) if (fCid[i] !== fBest) finalMask[i] = 0;

    const base = cropMasked(ref, finalMask, d.x0, d.y0, bw, bh);
    const frames = generateWalkFrames(base.rgba, base.rect.w, base.rect.h, d);

    outChars[d.id] = {
      id: d.id,
      origRect: base.rect,
      frameSize: { w: frames.w, h: frames.h },
      padOffset: { x: frames.padX, y: frames.padTop },
      centerX: Math.round(base.rect.x + base.rect.w / 2),
      footY: base.rect.y + base.rect.h,
      frames: frames.list,
    };
  }

  // Replace male chasers (girl_4 top-hat gentleman & girl_6 glasses gentleman) with
  // two distinct, unmistakable gothic pixel-art women derived cleanly from girl_0 & girl_2
  replaceMaleChasersWithWomen(outChars, ctx);

  return outChars;
}

// ============================================================================
// SYNTHESIZE DISTINCT FEMALE CHASERS FOR girl_4 & girl_6 (100% WOMEN CHASING!)
// ============================================================================
function replaceMaleChasersWithWomen(outChars, ctx) {
  const { clamp, lumOf } = ctx;

  // Helper: extract tight base RGBA from an existing character's f0 frame
  function getBaseFromF0(ch) {
    const bw = ch.origRect.w, bh = ch.origRect.h;
    const fw = ch.frameSize.w, px = ch.padOffset.x, py = ch.padOffset.y;
    const f0 = ch.frames[0];
    const base = new Uint8Array(bw * bh * 4);
    for (let y = 0; y < bh; y++) {
      for (let x = 0; x < bw; x++) {
        const si = ((py + y) * fw + (px + x)) * 4;
        const di = (y * bw + x) * 4;
        base[di] = f0[si]; base[di + 1] = f0[si + 1]; base[di + 2] = f0[si + 2]; base[di + 3] = f0[si + 3];
      }
    }
    return { rgba: base, w: bw, h: bh };
  }

  function addPixelBlock(buf, w, h, x, y, r, g, b) {
    if (x < 0 || y < 0 || x >= w || y >= h) return;
    const i = (y * w + x) * 4;
    buf[i] = r; buf[i + 1] = g; buf[i + 2] = b; buf[i + 3] = 255;
  }

  // --- 1. NEW girl_4: Golden-Blonde Victorian Gothic Woman (based on girl_0 silhouette) ---
  {
    const src = getBaseFromF0(outChars.girl_0);
    const w = src.w, h = src.h;
    const out = new Uint8Array(src.rgba);

    for (let y = 0; y < h; y++) {
      for (let x = 0; x < w; x++) {
        const i = (y * w + x) * 4;
        if (out[i + 3] === 0) continue;
        const r = out[i], g = out[i + 1], b = out[i + 2];
        const l = lumOf(r, g, b);
        const isOutline = l < 24;
        const isHeart = r > 80 && (r - g) > 26 && (r - b) > 10 && y <= 42;
        if (isOutline) {
          // Crisp dark gothic ink outline
          out[i] = 18; out[i + 1] = 8; out[i + 2] = 12;
          continue;
        }
        if (isHeart) {
          // Vivid pulsing crimson-ruby heart eyes & forehead heart
          out[i] = clamp(Math.round(r * 1.12 + 12), 0, 255);
          out[i + 1] = clamp(Math.round(g * 0.85), 0, 255);
          out[i + 2] = clamp(Math.round(b * 0.85), 0, 255);
          continue;
        }

        // Face skin region (right side of head y=20..42, x>=24): warm pale rose-ivory
        if (y >= 20 && y <= 41 && x >= 23 && l > 120) {
          const t = clamp((l - 120) / 115, 0, 1);
          out[i] = Math.round(212 + t * 40);
          out[i + 1] = Math.round(170 + t * 50);
          out[i + 2] = Math.round(176 + t * 48);
          continue;
        }

        // Flowing Victorian hair (y < 49, excluding face & white lace collar): warm honey-golden blonde!
        const isCollar = y >= 41 && y <= 55 && x >= 18 && l > 138;
        if (y < 49 && !isCollar) {
          const t = clamp((l - 24) / 155, 0, 1);
          // Honey-blonde ramp: #54320c -> #b8842c -> #ebd074 -> #fff0aa
          out[i] = clamp(Math.round(82 + t * 168), 0, 255);
          out[i + 1] = clamp(Math.round(48 + t * 158), 0, 255);
          out[i + 2] = clamp(Math.round(14 + t * 102), 0, 255);
          continue;
        }

        // White lace jabot / ruffled collar & cuffs (y=41..62 bright pixels)
        if (isCollar || (y >= 52 && y <= 65 && x >= 26 && x <= 44 && l > 145)) {
          const t = clamp((l - 120) / 115, 0, 1);
          out[i] = Math.round(218 + t * 34);
          out[i + 1] = Math.round(205 + t * 40);
          out[i + 2] = Math.round(210 + t * 38);
          continue;
        }

        // Victorian crimson-velvet & black lace gown (y >= 49, boots at y >= 90 stay dark charcoal-crimson)
        if (y >= 90) {
          out[i] = clamp(Math.round(l * 0.95 + 10), 0, 255);
          out[i + 1] = clamp(Math.round(l * 0.65), 0, 255);
          out[i + 2] = clamp(Math.round(l * 0.72), 0, 255);
        } else if (l < 30) {
          out[i] = 20; out[i + 1] = 8; out[i + 2] = 12;
        } else {
          const t = clamp((l - 30) / 82, 0, 1);
          // Deep crimson velvet gown: #3c0816 -> #7a142c -> #b82642
          out[i] = clamp(Math.round(60 + t * 124), 0, 255);
          out[i + 1] = clamp(Math.round(8 + t * 30), 0, 255);
          out[i + 2] = clamp(Math.round(22 + t * 44), 0, 255);
        }
      }
    }

    // Add cascading golden-blonde curls flowing behind her left shoulder (distinct longer-hair silhouette!)
    const curlRows = [
      [44, 6, 15], [46, 5, 14], [48, 4, 14], [50, 4, 13], [52, 5, 14],
      [54, 6, 14], [56, 7, 15], [58, 8, 15], [60, 9, 14], [62, 10, 13],
    ];
    for (const [cy, cx0, cx1] of curlRows) {
      for (let dy = 0; dy < 2; dy++) {
        for (let x = cx0; x <= cx1; x++) {
          const isEdge = x <= cx0 + 1 || x >= cx1 - 1 || cy >= 62;
          const isHi = !isEdge && ((x - cx0) % 4 === 2 || (x - cx0) % 4 === 3);
          const col = isEdge ? [20, 10, 12] : (isHi ? [226, 184, 88] : [176, 128, 46]);
          addPixelBlock(out, w, h, x, cy + dy, col[0], col[1], col[2]);
        }
      }
    }
    // Tiny golden brooch dot at lace collar center
    for (let dy = 0; dy < 4; dy++) for (let dx = 0; dx < 4; dx++) {
      const isCenter = dx >= 1 && dx <= 2 && dy >= 1 && dy <= 2;
      addPixelBlock(out, w, h, 35 + dx, 54 + dy, isCenter ? 240 : 120, isCenter ? 196 : 22, isCenter ? 82 : 36);
    }

    const prev4 = outChars.girl_4;
    const frames4 = generateWalkFrames(out, w, h, { id: 'girl_4', splitRatio: 0.77, hasCape: false });
    const newX = prev4.centerX - Math.round(w / 2);
    const newY = prev4.footY - h;
    outChars.girl_4 = {
      id: 'girl_4',
      origRect: { x: newX, y: newY, w, h },
      frameSize: { w: frames4.w, h: frames4.h },
      padOffset: { x: frames4.padX, y: frames4.padTop },
      centerX: prev4.centerX,
      footY: prev4.footY,
      frames: frames4.list,
    };
  }

  // --- 2. NEW girl_6: Copper/Auburn-Haired Gothic Student Woman (derived from girl_2, top hat replaced by lush wavy hair + crimson hair bow!) ---
  {
    const src = getBaseFromF0(outChars.girl_2);
    const w = src.w, h = src.h;
    const out = new Uint8Array(src.rgba);

    // Clear the small top hat at top rows (y = 0..17) so she has purely feminine hair + crimson gothic bow!
    for (let y = 0; y < 18; y++) {
      for (let x = 0; x < w; x++) {
        const i = (y * w + x) * 4;
        out[i] = 0; out[i + 1] = 0; out[i + 2] = 0; out[i + 3] = 0;
      }
    }

    // Recolor body from y = 18..h-1
    for (let y = 18; y < h; y++) {
      for (let x = 0; x < w; x++) {
        const i = (y * w + x) * 4;
        if (out[i + 3] === 0) continue;
        const r = out[i], g = out[i + 1], b = out[i + 2];
        const l = lumOf(r, g, b);
        const isOutline = l < 22;
        const isHeart = r > 82 && (r - g) > 28 && (r - b) > 10 && y <= 52;
        if (isOutline) {
          out[i] = 18; out[i + 1] = 8; out[i + 2] = 12;
          continue;
        }
        if (isHeart) {
          out[i] = clamp(Math.round(r * 1.1 + 10), 0, 255);
          out[i + 1] = clamp(Math.round(g * 0.85), 0, 255);
          out[i + 2] = clamp(Math.round(b * 0.85), 0, 255);
          continue;
        }

        // Warm skin face & hands -> fair porcelain-peach skin (distinct from girl_2's tan skin!)
        const isSkin = y >= 32 && y <= 84 && x >= 16 && r > 115 && g > 75 && (r - b) > 18;
        if (isSkin) {
          const t = clamp((l - 95) / 100, 0, 1);
          out[i] = clamp(Math.round(202 + t * 48), 0, 255);
          out[i + 1] = clamp(Math.round(156 + t * 56), 0, 255);
          out[i + 2] = clamp(Math.round(138 + t * 58), 0, 255);
          continue;
        }

        // White collar & lace bib (y = 54..76, bright neutral)
        if (y >= 54 && y <= 78 && l > 145 && Math.abs(r - b) < 35) {
          out[i] = 244; out[i + 1] = 236; out[i + 2] = 240;
          continue;
        }

        // Hair region (y = 18..57, dark hair & bangs): rich copper-auburn red hair!
        if (y < 58 && !isSkin) {
          const t = clamp((l - 22) / 95, 0, 1);
          // Copper-auburn ramp: #56180c -> #b84222 -> #e27044
          out[i] = clamp(Math.round(92 + t * 138), 0, 255);
          out[i + 1] = clamp(Math.round(28 + t * 88), 0, 255);
          out[i + 2] = clamp(Math.round(14 + t * 54), 0, 255);
          continue;
        }

        // Dress (y >= 58..99): midnight-charcoal & deep wine-crimson gothic gown with bright scarlet hem trim!
        if (y >= 58 && y <= 101) {
          const isHemRibbon = y >= 92 && y <= 98 && r > 75;
          if (isHemRibbon) {
            out[i] = 186; out[i + 1] = 32; out[i + 2] = 52;
          } else {
            const t = clamp((l - 22) / 85, 0, 1);
            // Deep charcoal-garnet gothic dress: #240e18 -> #4c1a2e -> #7a2844
            out[i] = clamp(Math.round(36 + t * 88), 0, 255);
            out[i + 1] = clamp(Math.round(16 + t * 30), 0, 255);
            out[i + 2] = clamp(Math.round(28 + t * 44), 0, 255);
          }
        }
      }
    }

    // Sculpt lush rounded copper-auburn hair crown (y = 10..24) with crisp 2px pixel-art outline
    const crownRows = [
      [10, 15, 34], [12, 11, 38], [14, 9, 40], [16, 8, 41], [18, 7, 42], [20, 7, 36],
    ];
    for (const [cy, cx0, cx1] of crownRows) {
      for (let dy = 0; dy < 2; dy++) {
        for (let x = cx0; x <= cx1; x++) {
          // Don't overwrite the forehead heart on right side below y=18
          if (cy >= 18 && x >= 31) continue;
          const isEdge = cy === 10 || x <= cx0 + 1 || x >= cx1 - 1;
          const isHi = !isEdge && (cy === 12 || cy === 14) && x >= 15 && x <= 32 && ((x >> 1) & 1);
          const col = isEdge ? [20, 10, 12] : (isHi ? [226, 112, 68] : [172, 64, 34]);
          addPixelBlock(out, w, h, x, cy + dy, col[0], col[1], col[2]);
        }
      }
    }

    // Sculpt delicate gothic crimson velvet hair bow on top of her copper hair (y = 4..13, x = 14..32)
    const bowGrid = [
      '..........',
      '.OO....OO.',
      'ORRO..ORRO',
      'ORHROORHRO',
      '.ORRRRRRO.',
      '..OOOROO..',
    ];
    const bowPal = { O: [20, 6, 10], R: [168, 24, 42], H: [232, 74, 92] };
    for (let gy = 0; gy < bowGrid.length; gy++) {
      for (let gx = 0; gx < bowGrid[0].length; gx++) {
        const c = bowPal[bowGrid[gy][gx]];
        if (!c) continue;
        for (let dy = 0; dy < 2; dy++) for (let dx = 0; dx < 2; dx++) {
          addPixelBlock(out, w, h, 13 + gx * 2 + dx, 3 + gy * 2 + dy, c[0], c[1], c[2]);
        }
      }
    }

    // Add flowing copper-auburn hair waves trailing behind her back (x = 1..11, y = 20..64)
    const waveRows = [
      [20, 5, 11], [22, 4, 11], [24, 4, 11],
      [26, 4, 11], [28, 3, 10], [30, 3, 10], [32, 2, 10], [34, 2, 10], [36, 3, 10],
      [38, 3, 11], [40, 2, 10], [42, 2, 10], [44, 2, 10], [46, 3, 11], [48, 3, 11],
      [50, 4, 11], [52, 4, 11], [54, 4, 11], [56, 5, 11], [58, 5, 11], [60, 6, 10], [62, 7, 10],
    ];
    for (const [cy, cx0, cx1] of waveRows) {
      for (let dy = 0; dy < 2; dy++) {
        for (let x = cx0; x <= cx1; x++) {
          const isEdge = x <= cx0 + 1 || cy >= 62;
          const isHi = !isEdge && (x === cx0 + 3 || x === cx0 + 4);
          const col = isEdge ? [20, 10, 12] : (isHi ? [214, 98, 54] : [148, 52, 26]);
          addPixelBlock(out, w, h, x, cy + dy, col[0], col[1], col[2]);
        }
      }
    }

    // Trim any unused top rows cleanly so origRect is exact
    let minY = 0;
    outer: for (let y = 0; y < h; y++) {
      for (let x = 0; x < w; x++) if (out[(y * w + x) * 4 + 3] > 0) { minY = y; break outer; }
    }
    const nh = h - minY;
    const trimmed = new Uint8Array(w * nh * 4);
    trimmed.set(out.subarray(minY * w * 4));

    const prev6 = outChars.girl_6;
    const frames6 = generateWalkFrames(trimmed, w, nh, { id: 'girl_6', splitRatio: 0.78, hasCape: false });
    const newX = prev6.centerX - Math.round(w / 2);
    const newY = prev6.footY - nh;
    outChars.girl_6 = {
      id: 'girl_6',
      origRect: { x: newX, y: newY, w, h: nh },
      frameSize: { w: frames6.w, h: frames6.h },
      padOffset: { x: frames6.padX, y: frames6.padTop },
      centerX: prev6.centerX,
      footY: prev6.footY,
      frames: frames6.list,
    };
  }
}

function generateWalkFrames(baseRgba, bw, bh, cfg) {
  const padX = 4, padTop = 4, padBot = 2;
  const fw = bw + padX * 2;
  const fh = bh + padTop + padBot;
  const splitY = Math.round(bh * cfg.splitRatio);
  const legMidX = Math.round(bw * (cfg.hasCape ? 0.68 : 0.50));
  const capeSplitX = cfg.hasCape ? Math.round(bw * cfg.capeSplitRatio) : -1;
  const collarY = Math.round(bh * 0.42);

  function makeFrame(opts) {
    const out = new Uint8Array(fw * fh * 4);
    const put = (dx, dy, r, g, b, a) => {
      if (a === 0 || dx < 0 || dy < 0 || dx >= fw || dy >= fh) return;
      const di = (dy * fw + dx) * 4;
      out[di] = r; out[di + 1] = g; out[di + 2] = b; out[di + 3] = a;
    };

    for (let y = splitY - 2; y < bh; y++) {
      for (let x = 0; x < bw; x++) {
        const si = (y * bw + x) * 4;
        if (baseRgba[si + 3] === 0) continue;
        if (cfg.hasCape && x < capeSplitX && y >= collarY) continue;
        let dx = padX + x, dy = padTop + y;
        if (y >= splitY) {
          const isFront = x >= legMidX;
          const tLeg = (y - splitY) / Math.max(1, bh - 1 - splitY);
          const shiftX = isFront ? opts.frontLegDx : opts.backLegDx;
          const shiftY = isFront ? opts.frontLegDy : opts.backLegDy;
          dx += Math.round(shiftX * (0.45 + 0.55 * tLeg));
          dy += (tLeg > 0.45) ? shiftY : 0;
        } else {
          dy += opts.bodyDy;
        }
        put(dx, dy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
      }
    }

    if (cfg.hasCape) {
      for (let y = collarY; y < bh; y++) {
        for (let x = 0; x < capeSplitX + 2; x++) {
          const si = (y * bw + x) * 4;
          if (baseRgba[si + 3] === 0) continue;
          const tCape = (y - collarY) / Math.max(1, bh - 1 - collarY);
          const billowDx = Math.round(opts.capeDx * tCape);
          const billowDy = opts.bodyDy + ((tCape > 0.65 && x < capeSplitX * 0.65) ? opts.capeLiftDy : 0);
          put(padX + x + billowDx, padTop + y + billowDy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
        }
      }
    }

    for (let y = 0; y < splitY; y++) {
      for (let x = 0; x < bw; x++) {
        if (cfg.hasCape && x < capeSplitX && y >= collarY) continue;
        const si = (y * bw + x) * 4;
        if (baseRgba[si + 3] === 0) continue;
        put(padX + x, padTop + y + opts.bodyDy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
      }
    }

    // Complete girl_7's left-clipped silhouette cleanly within existing 4px left padding
    // (hidden behind the left stone border at t=0, natural rounded back while walking)
    if (cfg.id === 'girl_7') {
      for (let y = 2; y < bh - 2; y++) {
        const dy = padTop + y + (y < splitY ? opts.bodyDy : 0);
        if (dy < 0 || dy >= fh) continue;
        const srcIdx = (dy * fw + padX) * 4;
        if (out[srcIdx + 3] === 0) continue;
        const r = out[srcIdx], g = out[srcIdx + 1], b = out[srcIdx + 2];
        // Rounded taper: narrower at top of crown/hair & bottom skirt hem, fuller at head/cloak
        const isTopCorner = y < 8;
        const isNeck = y >= 36 && y <= 46;
        const isHem = y > bh - 10;
        const ext = isTopCorner ? 1 : (isNeck ? 2 : (isHem ? 2 : 3));
        for (let k = 1; k <= ext; k++) {
          const isOutline = (k === ext);
          const sr = isOutline ? 16 : Math.max(0, Math.round(r * (1 - 0.14 * k)));
          const sg = isOutline ? 12 : Math.max(0, Math.round(g * (1 - 0.14 * k)));
          const sb = isOutline ? 24 : Math.max(0, Math.round(b * (1 - 0.12 * k)));
          put(padX - k, dy, sr, sg, sb, 255);
        }
      }
    }

    if (opts.bodyDy < 0) {
      const seamY = padTop + splitY + opts.bodyDy;
      for (let y = seamY; y <= padTop + splitY + 1; y++) {
        if (y < 1 || y >= fh - 1) continue;
        for (let x = 1; x < fw - 1; x++) {
          const i = (y * fw + x) * 4;
          if (out[i + 3] !== 0) continue;
          const up = ((y - 1) * fw + x) * 4;
          const dn = ((y + 1) * fw + x) * 4;
          const dn2 = (y + 2 < fh) ? ((y + 2) * fw + x) * 4 : dn;
          if (out[up + 3] === 255 && (out[dn + 3] === 255 || out[dn2 + 3] === 255)) {
            out[i] = out[up]; out[i + 1] = out[up + 1]; out[i + 2] = out[up + 2]; out[i + 3] = 255;
          }
        }
      }
    }

    for (let y = padTop + splitY; y < fh - 2; y++) {
      for (let x = 2; x < fw - 2; x++) {
        const i = (y * fw + x) * 4;
        if (out[i + 3] !== 0) continue;
        const lf = (y * fw + (x - 1)) * 4;
        const rt = (y * fw + (x + 1)) * 4;
        if (out[lf + 3] === 255 && out[rt + 3] === 255) {
          out[i] = out[lf]; out[i + 1] = out[lf + 1]; out[i + 2] = out[lf + 2]; out[i + 3] = 255;
        }
      }
    }
    return out;
  }

  const f0 = new Uint8Array(fw * fh * 4);
  for (let y = 0; y < bh; y++) {
    for (let x = 0; x < bw; x++) {
      const si = (y * bw + x) * 4;
      if (baseRgba[si + 3] === 0) continue;
      const di = ((padTop + y) * fw + (padX + x)) * 4;
      f0[di] = baseRgba[si]; f0[di + 1] = baseRgba[si + 1]; f0[di + 2] = baseRgba[si + 2]; f0[di + 3] = 255;
    }
  }
  const f1 = makeFrame({ bodyDy: -2, frontLegDx: 3, frontLegDy: -2, backLegDx: -2, backLegDy: 0, capeDx: -2, capeLiftDy: -1 });
  const f2 = makeFrame({ bodyDy: 1,  frontLegDx: -1, frontLegDy: 0, backLegDx: 1,  backLegDy: 0, capeDx: -1, capeLiftDy: 0 });
  const f3 = makeFrame({ bodyDy: -2, frontLegDx: -2, frontLegDy: 0, backLegDx: 3,  backLegDy: -2, capeDx: -3, capeLiftDy: -2 });
  return { w: fw, h: fh, padX, padTop, list: [f0, f1, f2, f3] };
}

export function extractHeart(ref, ctx) {
  const { getRgb, lumOf, cropMasked } = ctx;
  const x0 = 297, y0 = 355, cw = 24, ch = 22;
  const mask = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    for (let lx = 0; lx < cw; lx++) {
      const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
      if (r > 55 && (r - b) > 12 && (r - g) > 18) mask[ly * cw + lx] = 1;
    }
  }
  const dil = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) {
    for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (mask[p]) continue;
      if (mask[p - 1] || mask[p + 1] || mask[p - cw] || mask[p + cw]) {
        const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
        if (r > b || lumOf(r, g, b) < 35) dil[p] = 1;
      }
    }
  }
  return cropMasked(ref, dil, x0, y0, cw, ch);
}

export function createBatFrames(setRgba) {
  const patterns = [
    ['............', '.X........X.', 'XXX......XXX', 'XXXX....XXXX', '.XXXX..XXXX.', '..XXOOOOXX..', '...OOOOOO...', '....OOOO....'],
    ['............', '............', '............', 'XXX..OO..XXX', 'XXXXOOOOXXXX', '.XXOOOOOOXX.', '....OOOO....', '............'],
    ['............', '............', '....OOOO....', '...OOOOOO...', '..XXOOOOXX..', '.XXXX..XXXX.', 'XXXX....XXXX', 'XX........XX'],
  ];
  return patterns.map((grid) => {
    const gw = grid[0].length, gh = grid.length;
    const w = gw * 2, h = gh * 2;
    const rgba = new Uint8Array(w * h * 4);
    for (let gy = 0; gy < gh; gy++) {
      for (let gx = 0; gx < gw; gx++) {
        const ch = grid[gy][gx];
        if (ch === '.') continue;
        const col = ch === 'O' ? [18, 6, 10] : (gy <= 3 ? [36, 12, 18] : [22, 8, 13]);
        for (let dy = 0; dy < 2; dy++) for (let dx = 0; dx < 2; dx++) setRgba(rgba, gx * 2 + dx, gy * 2 + dy, col[0], col[1], col[2], 255, w);
      }
    }
    return { w, h, rgba };
  });
}

export function createBloodDrop(setRgba) {
  const grid = ['..O..', '..O..', '.OMO.', '.OMO.', 'OMHMO', 'OMHDO', 'OMDDO', '.OOO.'];
  const pal = { O: [22, 4, 8], D: [104, 12, 26], M: [158, 22, 38], H: [224, 72, 86] };
  const w = grid[0].length * 2, h = grid.length * 2;
  const rgba = new Uint8Array(w * h * 4);
  for (let gy = 0; gy < grid.length; gy++) {
    for (let gx = 0; gx < grid[0].length; gx++) {
      const c = pal[grid[gy][gx]];
      if (!c) continue;
      for (let dy = 0; dy < 2; dy++) for (let dx = 0; dx < 2; dx++) setRgba(rgba, gx * 2 + dx, gy * 2 + dy, c[0], c[1], c[2], 255, w);
    }
  }
  return { w, h, rgba };
}

export function renderPreviews(scratchDir, ref, bgClean, border, title, coffin, buttons, chars, heart, bats, drop, ctx) {
  const { W, H, clamp, setRgba, alphaComposite, writePng } = ctx;
  const fillChecker = (buf, w, h, c1, c2, cell = 12) => {
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const c = (((x / cell) | 0) + ((y / cell) | 0)) & 1 ? c1 : c2;
      setRgba(buf, x, y, c[0], c[1], c[2], 255, w);
    }
  };

  writePng(path.join(scratchDir, 'preview_bg_clean.png'), W, H, bgClean);

  const pw = 1024, ph = 560;
  const pCT = new Uint8Array(pw * ph * 4);
  fillChecker(pCT, pw, ph, [255, 0, 220], [180, 0, 160], 16);
  alphaComposite(pCT, pw, ph, title.rgba, title.rect.w, title.rect.h, 20, 20);
  for (const a of title.dripAnchors) {
    const ax = 20 + (a.x - title.rect.x), ay = 20 + (a.y - title.rect.y);
    for (let d = -3; d <= 3; d++) {
      setRgba(pCT, clamp(ax + d, 0, pw - 1), clamp(ay, 0, ph - 1), 0, 255, 255, 255, pw);
      setRgba(pCT, clamp(ax, 0, pw - 1), clamp(ay + d, 0, ph - 1), 0, 255, 255, 255, pw);
    }
  }
  alphaComposite(pCT, pw, ph, coffin.rgba, coffin.rect.w, coffin.rect.h, 620, 20);
  const drawZoom2 = (src, sw, sh, ox, oy) => {
    for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) {
      const si = (y * sw + x) * 4;
      if (src[si + 3] === 0) continue;
      for (let dy = 0; dy < 2; dy++) for (let dx = 0; dx < 2; dx++) setRgba(pCT, ox + x * 2 + dx, oy + y * 2 + dy, src[si], src[si + 1], src[si + 2], 255, pw);
    }
  };
  drawZoom2(heart.rgba, heart.rect.w, heart.rect.h, 40, 250);
  bats.forEach((b, i) => drawZoom2(b.rgba, b.w, b.h, 120 + i * 70, 250));
  drawZoom2(drop.rgba, drop.w, drop.h, 360, 250);
  ['solo', 'multi', 'settings', 'quit'].forEach((id, i) => {
    const b = buttons[id];
    alphaComposite(pCT, pw, ph, b.active, b.rect.w, b.rect.h, 30, 310 + i * 60);
    alphaComposite(pCT, pw, ph, b.dark, b.rect.w, b.rect.h, 270, 310 + i * 60);
  });
  writePng(path.join(scratchDir, 'preview_coffin_and_title.png'), pw, ph, pCT);

  const cellW = 104, cellH = 148;
  const sw = cellW * 4, sh = cellH * 9;
  const sheet = new Uint8Array(sw * sh * 4);
  fillChecker(sheet, sw, sh, [44, 38, 56], [30, 26, 40], 8);
  ['vamp', 'girl_0', 'girl_1', 'girl_2', 'girl_3', 'girl_4', 'girl_5', 'girl_6', 'girl_7'].forEach((cid, row) => {
    const c = chars[cid];
    for (let f = 0; f < 4; f++) {
      const ox = f * cellW + Math.floor((cellW - c.frameSize.w) / 2);
      const oy = row * cellH + (cellH - 8 - c.frameSize.h);
      alphaComposite(sheet, sw, sh, c.frames[f], c.frameSize.w, c.frameSize.h, ox, oy);
    }
  });
  writePng(path.join(scratchDir, 'preview_characters_sheet.png'), sw, sh, sheet);

  const pB = new Uint8Array(W * H * 4);
  fillChecker(pB, W, H, [255, 0, 220], [180, 0, 160], 16);
  alphaComposite(pB, W, H, border.rgba, W, H, 0, 0);
  writePng(path.join(scratchDir, 'preview_border_cutout.png'), W, H, pB);

  const comp = new Uint8Array(bgClean);
  for (const cid of ['girl_7', 'girl_5', 'girl_3', 'girl_1', 'girl_2', 'girl_0', 'girl_6', 'girl_4', 'vamp']) {
    const c = chars[cid];
    alphaComposite(comp, W, H, c.frames[0], c.frameSize.w, c.frameSize.h, c.origRect.x - c.padOffset.x, c.origRect.y - c.padOffset.y);
  }
  alphaComposite(comp, W, H, title.rgba, title.rect.w, title.rect.h, title.rect.x, title.rect.y);
  alphaComposite(comp, W, H, coffin.rgba, coffin.rect.w, coffin.rect.h, coffin.rect.x, coffin.rect.y);
  for (const id of ['solo', 'multi', 'settings', 'quit']) {
    const b = buttons[id];
    alphaComposite(comp, W, H, id === 'solo' ? b.active : b.dark, b.rect.w, b.rect.h, b.rect.x, b.rect.y);
  }
  alphaComposite(comp, W, H, border.rgba, W, H, 0, 0);

  const stacked = new Uint8Array(W * (H * 2 + 4) * 4);
  stacked.set(comp, 0);
  for (let y = H; y < H + 4; y++) for (let x = 0; x < W; x++) setRgba(stacked, x, y, 0, 255, 255, 255);
  stacked.set(ref, W * (H + 4) * 4);
  writePng(path.join(scratchDir, 'preview_composite_vs_ref.png'), W, H * 2 + 4, stacked);
}
