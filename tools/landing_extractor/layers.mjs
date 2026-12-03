// Layer extraction (title crest, coffin panel, outer gothic border frame)
// for tools/extract_landing_assets.mjs.

import {
  W,
  H,
  lumOf,
  getRgb,
  copyPx,
  isPurpleSkyPixel,
  floodFillExterior,
  cropMasked,
} from './image_utils.mjs';

// ============================================================================
// 1. EXTRACT TITLE CREST & RECORD BLOOD DRIP ANCHORS
// ============================================================================
export function extractTitleCrest(ref) {
  const x0 = 54, y0 = 22, cw = 556, ch = 180;
  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }

  const isBg = (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const [r, g, b] = getRgb(ref, gx, gy);
    if (isPurpleSkyPixel(r, g, b)) return true;
    if (gy >= 158 && (gx < 212 || gx > 455) && b >= r - 2 && b >= g) return true;
    if (gy < 58 && (gx < 210 || gx > 445) && b > r && b > g) return true;
    if (gy >= 170 && gx > 295 && gx < 322 && r < 40 && g < 35 && b < 62 && b > g + 6) return true;
    return false;
  };

  const ext = floodFillExterior(cw, ch, isBg, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;

  // Punch enclosed purple-sky/moon holes inside the bat-wing filigree & bottom scrollwork
  const holeCand = new Uint8Array(cw * ch);
  for (let ly = 0; ly < ch; ly++) {
    const gy = y0 + ly;
    for (let lx = 0; lx < cw; lx++) {
      const gx = x0 + lx;
      if (!mask[ly * cw + lx]) continue;
      if (gy >= 70 && gy <= 141 && gx >= 82 && gx <= 576) continue;
      const [r, g, b] = getRgb(ref, gx, gy);
      if (isPurpleSkyPixel(r, g, b)) holeCand[ly * cw + lx] = 1;
    }
  }
  const vis = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) {
    if (!holeCand[i] || vis[i]) continue;
    const comp = [i]; vis[i] = 1;
    for (let q = 0; q < comp.length; q++) {
      const p = comp[q], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (holeCand[np] && !vis[np]) { vis[np] = 1; comp.push(np); }
      }
    }
    if (comp.length >= 4) for (const p of comp) mask[p] = 0;
  }

  // Keep only the single largest connected component (main crest)
  const compId = new Int32Array(cw * ch).fill(-1);
  let bestComp = -1, bestSize = 0, cid = 0;
  for (let i = 0; i < cw * ch; i++) {
    if (!mask[i] || compId[i] !== -1) continue;
    const q = [i]; compId[i] = cid;
    for (let k = 0; k < q.length; k++) {
      const p = q[k], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (mask[np] && compId[np] === -1) { compId[np] = cid; q.push(np); }
      }
    }
    if (q.length > bestSize) { bestSize = q.length; bestComp = cid; }
    cid++;
  }
  for (let i = 0; i < cw * ch; i++) if (compId[i] !== bestComp) mask[i] = 0;

  // Trim 1px outer bluish-purple sky spill
  const trimMask = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) {
    for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
      const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
      if ((b - g) >= 12 && (b - r) >= 8 && lumOf(r, g, b) > 35) trimMask[p] = 0;
    }
  }

  const cropped = cropMasked(ref, trimMask, x0, y0, cw, ch);

  const letterRanges = [
    ['P',  96, 138, 156], ['t1', 182, 200, 137], ['t2', 228, 246, 137], ['V',  276, 306, 137],
    ['m', 376, 396, 137], ['p',  416, 444, 156], ['r',  475, 496, 137], ['s',  542, 566, 137],
  ];
  const dripAnchors = [];
  for (const [letter, lx0, lx1, maxY] of letterRanges) {
    let bestX = Math.round((lx0 + lx1) / 2), bestY = 124;
    for (let gx = lx0; gx <= lx1; gx++) {
      for (let gy = 95; gy <= maxY; gy++) {
        const [r, g, b] = getRgb(ref, gx, gy);
        if (r > 52 && (r - g) > 28 && (r - b) > 20 && gy > bestY) { bestY = gy; bestX = gx; }
      }
    }
    dripAnchors.push({ letter, x: bestX, y: bestY + 2 });
  }

  const fullMask = new Uint8Array(W * H);
  for (let ly = 0; ly < ch; ly++) for (let lx = 0; lx < cw; lx++) {
    if (trimMask[ly * cw + lx]) fullMask[(y0 + ly) * W + (x0 + lx)] = 1;
  }
  return { ...cropped, dripAnchors, fullMask };
}

// ============================================================================
// 2. EXTRACT COFFIN PANEL (SYMMETRY-CONSTRAINED OUTLINE TRACE)
// ============================================================================
export function extractCoffinPanel(ref) {
  const x0 = 618, y0 = 20, cw = 364, ch = 516;
  function coffinHalfWidth(gy) {
    if (gy < 24) return 0;
    if (gy < 34) return 68;
    if (gy < 54) return 112;
    if (gy < 120) return 108 + (gy - 54) * 0.72;
    if (gy < 196) return 176;
    if (gy < 216) return 172 - (gy - 196) * 0.55;
    if (gy < 476) return 160 - (gy - 216) * 0.245;
    if (gy < 528) return 106;
    return 0;
  }

  const isBg = (lx, ly) => {
    const gx = x0 + lx, gy = y0 + ly;
    const hw = coffinHalfWidth(gy);
    if (hw <= 0 || Math.abs(gx - 800) > hw) return true;
    const [r, g, b] = getRgb(ref, gx, gy);
    if (isPurpleSkyPixel(r, g, b)) return true;
    if (gy >= 218 && gy <= 474 && (Math.abs(gx - 800) - (158 - (gy - 218) * 0.254)) > 5) return true;
    if (gy >= 527) return true;
    if (gy >= 475 && gy <= 526 && Math.abs(gx - 800) > (100 - Math.max(0, gy - 510) * 0.5) && lumOf(r, g, b) < 55) return true;
    return false;
  };

  const seeds = [];
  for (let x = 0; x < cw; x++) { seeds.push([x, 0], [x, ch - 1]); }
  for (let y = 0; y < ch; y++) { seeds.push([0, y], [cw - 1, y]); }

  const ext = floodFillExterior(cw, ch, isBg, seeds);
  const mask = new Uint8Array(cw * ch);
  for (let i = 0; i < cw * ch; i++) mask[i] = ext[i] ? 0 : 1;

  const compId = new Int32Array(cw * ch).fill(-1);
  let bestComp = -1, bestSize = 0, cid = 0;
  for (let i = 0; i < cw * ch; i++) {
    if (!mask[i] || compId[i] !== -1) continue;
    const q = [i]; compId[i] = cid;
    for (let k = 0; k < q.length; k++) {
      const p = q[k], px = p % cw, py = (p / cw) | 0;
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const np = ny * cw + nx;
        if (mask[np] && compId[np] === -1) { compId[np] = cid; q.push(np); }
      }
    }
    if (q.length > bestSize) { bestSize = q.length; bestComp = cid; }
    cid++;
  }
  for (let i = 0; i < cw * ch; i++) if (compId[i] !== bestComp) mask[i] = 0;

  const cleaned = new Uint8Array(mask);
  for (let ly = 1; ly < ch - 1; ly++) {
    for (let lx = 1; lx < cw - 1; lx++) {
      const p = ly * cw + lx;
      if (!mask[p] || (mask[p - 1] && mask[p + 1] && mask[p - cw] && mask[p + cw])) continue;
      const [r, g, b] = getRgb(ref, x0 + lx, y0 + ly);
      if ((b - g) >= 12 && (b - r) >= 8 && lumOf(r, g, b) > 30) cleaned[p] = 0;
    }
  }

  const cropped = cropMasked(ref, cleaned, x0, y0, cw, ch);
  const fullMask = new Uint8Array(W * H);
  for (let ly = 0; ly < ch; ly++) for (let lx = 0; lx < cw; lx++) {
    if (cleaned[ly * cw + lx]) fullMask[(y0 + ly) * W + (x0 + lx)] = 1;
  }
  return { ...cropped, fullMask };
}

// ============================================================================
// 3. EXTRACT OUTER GOTHIC BORDER FRAME (1024x550 RGBA)
// ============================================================================
export function extractBorderFrame(ref, coffinFullMask, titleFullMask) {
  const borderMask = new Uint8Array(W * H);

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      if (x <= 20 || x >= W - 21 || y <= 13 || y >= H - 14) borderMask[y * W + x] = 1;
    }
  }

  function addOrnamentRegion(rx0, ry0, rx1, ry1, isBgFn) {
    const rw = rx1 - rx0 + 1, rh = ry1 - ry0 + 1;
    const seeds = [];
    if (rx0 > 0) for (let y = 0; y < rh; y++) seeds.push([0, y]);
    if (rx1 < W - 1) for (let y = 0; y < rh; y++) seeds.push([rw - 1, y]);
    if (ry0 > 0) for (let x = 0; x < rw; x++) seeds.push([x, 0]);
    if (ry1 < H - 1) for (let x = 0; x < rw; x++) seeds.push([x, rh - 1]);
    const ext = floodFillExterior(rw, rh, (lx, ly) => {
      const gx = rx0 + lx, gy = ry0 + ly;
      if (borderMask[gy * W + gx]) return false;
      if (coffinFullMask[gy * W + gx] || titleFullMask[gy * W + gx]) return true;
      return isBgFn(gx, gy);
    }, seeds);
    for (let ly = 0; ly < rh; ly++) for (let lx = 0; lx < rw; lx++) {
      const gx = rx0 + lx, gy = ry0 + ly;
      if (!ext[ly * rw + lx] && !coffinFullMask[gy * W + gx] && !titleFullMask[gy * W + gx]) borderMask[gy * W + gx] = 1;
    }
  }

  const isSkyOrDarkBg = (gx, gy) => {
    const [r, g, b] = getRgb(ref, gx, gy);
    return isPurpleSkyPixel(r, g, b) || (b >= r + 3 && b >= g + 4 && r < 42 && g < 35);
  };

  // Top-Left & Top-Right medallions + crimson thorny corner vines (strictly outside title crest)
  addOrnamentRegion(0, 0, 120, 62, isSkyOrDarkBg);
  addOrnamentRegion(0, 0, 48, 112, isSkyOrDarkBg);
  addOrnamentRegion(W - 121, 0, W - 1, 62, isSkyOrDarkBg);
  addOrnamentRegion(W - 49, 0, W - 1, 112, isSkyOrDarkBg);

  // Top-center, Left-center, Right-center skulls + bat wings
  addOrnamentRegion(440, 0, 584, 38, isSkyOrDarkBg);
  addOrnamentRegion(0, 212, 32, 344, isSkyOrDarkBg);
  addOrnamentRegion(W - 33, 212, W - 1, 344, isSkyOrDarkBg);

  // Bottom-left & Bottom-right Gargoyle Medallions + red corner curls
  for (let y = 472; y < H; y++) {
    for (let x = 0; x < 78; x++) {
      const d = Math.hypot(x - 36, y - 513);
      if (d <= 35.5) borderMask[y * W + x] = 1;
      const [r, g, b] = getRgb(ref, x, y);
      if (d <= 45 && r > 55 && r > g + 22 && r > b + 15) borderMask[y * W + x] = 1;
    }
    for (let x = W - 78; x < W; x++) {
      const d = Math.hypot(x - (W - 37), y - 513);
      if (d <= 35.5) borderMask[y * W + x] = 1;
      const [r, g, b] = getRgb(ref, x, y);
      if (d <= 45 && r > 55 && r > g + 22 && r > b + 15) borderMask[y * W + x] = 1;
    }
  }

  // Bottom-center skull + bat wings
  addOrnamentRegion(442, 510, 582, H - 1, (gx, gy) => {
    const [r, g, b] = getRgb(ref, gx, gy);
    const l = lumOf(r, g, b);
    return (gy < 534 && (b - r) >= 7 && l < 75) || (gy < 522 && l < 52);
  });

  // Keep only pixels connected to outer border rail (zero stray specks!)
  const connected = new Uint8Array(W * H);
  const q = new Int32Array(W * H);
  let head = 0, tail = 0;
  const push = (x, y) => {
    const p = y * W + x;
    if (connected[p] || !borderMask[p]) return;
    connected[p] = 1; q[tail++] = p;
  };
  for (let x = 0; x < W; x++) { push(x, 0); push(x, H - 1); }
  for (let y = 0; y < H; y++) { push(0, y); push(W - 1, y); }
  while (head < tail) {
    const p = q[head++], px = p % W, py = (p / W) | 0;
    if (px > 0) push(px - 1, py);
    if (px < W - 1) push(px + 1, py);
    if (py > 0) push(px, py - 1);
    if (py < H - 1) push(px, py + 1);
  }

  const out = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (connected[y * W + x]) copyPx(out, x, y, ref, x, y);
  }
  return { rgba: out, mask: connected };
}
