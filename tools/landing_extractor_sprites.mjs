// Companion module for tools/extract_landing_assets.mjs
// Handles exact button state remapping, 9-character segmentation + 4-frame walk cycles,
// ambient pixel-art sprites (heart, bats, blood drop), and visual verification previews.

export { extractCharacters } from './landing_extractor/characters.mjs';
export { renderPreviews } from './landing_extractor/previews.mjs';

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
