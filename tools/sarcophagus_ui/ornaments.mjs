// Exact pixel-art sarcophagus ornaments (extracted from ref.bmp coffin)
// and seamless quilted velvet tile for tools/generate_sarcophagus_ui.mjs.

import {
  clamp,
  lumOf,
  setPx,
  getRefRgb,
  floodFillExterior,
  cropMasked,
  keepLargestComponent,
} from './image_utils.mjs';

// ============================================================================
// 3. EXACT PIXEL-ART SARCOPHAGUS ORNAMENTS (EXTRACTED FROM ref.bmp COFFIN)
// ============================================================================
export function extractTopCrest(ref) {
  // Winged skull on top of coffin: x=742..858, y=26..58 (strictly above gothic cross tip!)
  const x0 = 742, y0 = 26, cw = 117, ch = 32;
  const core = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      // Exclude bottom cross tip peeking into y=56..57 around x=794..806
      if (gy >= 57 && gx >= 793 && gx <= 807) continue;
      // Exclude coffin horizontal trim line at very bottom corners (gy >= 54 outside skull)
      if (gy >= 54 && (gx < 790 || gx > 810)) continue;
      const [r, g, b] = getRefRgb(ref, gx, gy);
      const l = lumOf(r, g, b);
      // Cool silver skull & bat wings are significantly brighter than the dark brown-grey coffin bar behind them
      const isSilver = l >= 50 && Math.abs(r - b) <= 18;
      if (isSilver) core[ly * cw + lx] = 1;
    }
  }
  // Connect skull + both wings (they sit within 3px across the dark outline), then dilate 2px onto dark outline
  const mask = new Uint8Array(core);
  for (let iter = 0; iter < 2; iter++) {
    const prev = new Uint8Array(mask);
    for (let ly = 1; ly < ch - 1; ly++) {
      const gy = y0 + ly;
      for (let lx = 1; lx < cw - 1; lx++) {
        const gx = x0 + lx;
        const p = ly * cw + lx;
        if (prev[p]) continue;
        if (gy >= 57 && gx >= 793 && gx <= 807) continue;
        if (gy >= 55 && (gx < 790 || gx > 810)) continue;
        const hasNbr = prev[p - 1] || prev[p + 1] || prev[p - cw] || prev[p + cw]
          || prev[p - cw - 1] || prev[p - cw + 1] || prev[p + cw - 1] || prev[p + cw + 1];
        if (!hasNbr) continue;
        const [r, g, b] = getRefRgb(ref, gx, gy);
        if (lumOf(r, g, b) < 34) mask[p] = 1;
      }
    }
  }
  // Fill enclosed black eye sockets, nose cavity & wing notches
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => !mask[ly * cw + lx], seeds);
  for (let i = 0; i < cw * ch; i++) if (!ext[i]) mask[i] = 1;

  // Keep only the single connected winged-skull silhouette
  const clean = keepLargestComponent(mask, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

export function extractGothicCross(ref) {
  // Ornate iron-and-ruby gothic cross on crimson velvet: x=768..832, y=61..126 (below coffin top molding)
  const x0 = 768, y0 = 61, cw = 65, ch = 66;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const [r, g, b] = getRefRgb(ref, gx, gy);
    // Exterior crimson velvet background (r clearly dominates g & b) or top bar above cross outside tip
    if (r > 26 && (r - g) >= 12 && (r - b) >= 6) return true;
    if (gy <= 65 && (gx < 792 || gx > 808)) return true;
    return false;
  }, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;
  // Trim any 1px reddish velvet fringe on outer perimeter
  const trimmed = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
    const p = ly * cw + lx;
    if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
    const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
    if ((r - g) >= 14 && (r - b) >= 8) trimmed[p] = 0;
  }
  const clean = keepLargestComponent(trimmed, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

export function extractCornerSkull(ref) {
  // Carved top-left coffin skull medallion: x=700..730, y=36..64 (cleanly above diagonal silver bar at y>=64)
  const x0 = 700, y0 = 36, cw = 31, ch = 28;
  const core = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      if (gy >= 63) continue;
      const [r, g, b] = getRefRgb(ref, gx, gy);
      if (lumOf(r, g, b) >= 52 && Math.abs(r - b) <= 18) core[ly * cw + lx] = 1;
    }
  }
  const mask = new Uint8Array(core);
  for (let iter = 0; iter < 2; iter++) {
    const prev = new Uint8Array(mask);
    for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (prev[p]) continue;
      const hasNbr = prev[p - 1] || prev[p + 1] || prev[p - cw] || prev[p + cw]
        || prev[p - cw - 1] || prev[p - cw + 1] || prev[p + cw - 1] || prev[p + cw + 1];
      if (!hasNbr) continue;
      const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
      if (lumOf(r, g, b) < 34) mask[p] = 1;
    }
  }
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => !mask[ly * cw + lx], seeds);
  for (let i = 0; i < cw * ch; i++) if (!ext[i]) mask[i] = 1;
  const clean = keepLargestComponent(mask, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

export function extractBottomGem(ref) {
  // Bottom-center crimson diamond stud on crimson velvet: x=780..820, y=456..489 (stops right above coffin bottom rim at y>=490)
  const x0 = 780, y0 = 456, cw = 41, ch = 34;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }
  const ext = floodFillExterior(cw, ch, (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    if (gy >= 488 && (gx < 794 || gx > 806)) return true; // exclude coffin horizontal molding below diamond tip
    const [r, g, b] = getRefRgb(ref, gx, gy);
    return (r > 24 && (r - g) >= 12 && (r - b) >= 6);
  }, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;
  const trimmed = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) for (let lx = 1; lx < cw - 1; lx++) {
    const p = ly * cw + lx;
    if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
    const [r, g, b] = getRefRgb(ref, x0 + lx, y0 + ly);
    if ((r - g) >= 14 && (r - b) >= 8) trimmed[p] = 0;
  }
  const clean = keepLargestComponent(trimmed, cw, ch);
  return cropMasked(ref, clean, x0, y0, cw, ch, 1);
}

export function generateVelvetTile(ref) {
  // Sample exact velvet highlight, midtone, and deep crease colors from coffin (x=760..840, y=395..450)
  // Then darken ~30% so menu text drawn over it is effortlessly legible!
  const samples = [];
  for (let y = 395; y <= 450; y++) for (let x = 760; x <= 840; x++) {
    const [r, g, b] = getRefRgb(ref, x, y);
    if (r > g + 10) samples.push([r, g, b, lumOf(r, g, b)]);
  }
  samples.sort((a, b) => a[3] - b[3]);
  const pick = (pct, darkFactor = 0.68) => {
    const s = samples[Math.floor(samples.length * pct)];
    return [Math.round(s[0] * darkFactor), Math.round(s[1] * darkFactor), Math.round(s[2] * darkFactor), 255];
  };
  const cCrease = pick(0.06, 0.56); // deep diamond crease & tuft shadow
  const cLow    = pick(0.24, 0.66); // lower pillow shadow
  const cMid    = pick(0.55, 0.68); // plush crimson velvet midtone
  const cHi     = pick(0.86, 0.72); // upper-left pillowed velvet sheen
  const cBtnHi  = pick(0.95, 0.78); // tiny glossy crimson tuft button glint

  // 48x48 seamless tile (24x24 crisp 2x2 pixel-art texels!) with 2 diamond tufts per tile:
  // tufts at (0,0) and (12,12) in texel space -> 100% seamless tiling in X & Y!
  const gw = 24, gh = 24, scale = 2;
  const w = gw * scale, h = gh * scale;
  const rgba = new Uint8Array(w * h * 4);

  const bayer2 = [[0, 2], [3, 1]];
  for (let gy = 0; gy < gh; gy++) {
    for (let gx = 0; gx < gw; gx++) {
      // Distance to nearest tuft button on centered diamond lattice (0,0) and (12,12) mod 24
      const d1x = Math.min(gx, gw - gx), d1y = Math.min(gy, gh - gy);
      const d2x = Math.abs(gx - 12),     d2y = Math.abs(gy - 12);
      const r1 = Math.hypot(d1x, d1y);
      const r2 = Math.hypot(d2x, d2y);
      const rTuft = Math.min(r1, r2);

      // Diagonal crease lines satisfy (gx + gy) % 24 == 0 or (gx - gy + 24) % 24 == 0
      const diagA = Math.min((gx + gy) % 24, 24 - ((gx + gy) % 24));
      const diagB = Math.min((gx - gy + 24) % 24, 24 - ((gx - gy + 24) % 24));
      const dCrease = Math.min(diagA, diagB);

      // Pillow height inside each diamond (0 along creases, 1 at diamond center)
      // Directional top-left lighting shifts peak slightly up-left for authentic 3D quilted puff!
      const lx = ((gx + 23) % 24), ly = ((gy + 23) % 24);
      const lDiagA = Math.min((lx + ly) % 24, 24 - ((lx + ly) % 24));
      const lDiagB = Math.min((lx - ly + 24) % 24, 24 - ((lx - ly + 24) % 24));
      const puff = clamp(Math.min(lDiagA, lDiagB) / 7.5, 0, 1);

      let col;
      if (rTuft <= 0.6) {
        col = cBtnHi; // center tuft button gleam
      } else if (rTuft <= 1.6) {
        col = (d1x <= 1 && d1y <= 1 && (gx === 0 || gy === 0)) || (gx === 12 && gy === 11) ? cMid : cCrease;
      } else if (rTuft <= 2.3) {
        col = cCrease; // dark pin-tuck ring around button
      } else if (dCrease === 0) {
        col = cCrease;
      } else if (dCrease === 1) {
        col = cLow;
      } else {
        // Ordered 2x2 Bayer pixel-art shading across the diamond puff (zero smooth blur!)
        const dither = (bayer2[gy & 1][gx & 1] - 1.5) * 0.08;
        const val = puff + dither;
        if (val > 0.78) col = cHi;
        else if (val > 0.38) col = cMid;
        else col = cLow;
      }

      for (let dy = 0; dy < scale; dy++) for (let dx = 0; dx < scale; dx++) {
        setPx(rgba, w, h, gx * scale + dx, gy * scale + dy, col);
      }
    }
  }
  return { w, h, rgba };
}
