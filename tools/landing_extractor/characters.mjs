// 9-character segmentation + 4-frame walk cycle orchestration
// for tools/landing_extractor_sprites.mjs.

import { generateWalkFrames } from './walk_frames.mjs';
import { replaceMaleChasersWithWomen } from './female_chasers.mjs';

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
