// Clean background reconstruction and scarlet gothic night recoloring
// for tools/extract_landing_assets.mjs.

import {
  W,
  H,
  clamp,
  lumOf,
  getRgb,
  setRgba,
  copyPx,
} from './image_utils.mjs';

// ============================================================================
// 4. RECONSTRUCT CLEAN BACKGROUND (landing_bg_clean.png)
// ============================================================================
export function buildCleanBackground(ref, titleFullMask, borderMask) {
  const bg = new Uint8Array(ref);

  // --- A. Remove static sky bats (crisp horizontal neighbor copy, zero blur) ---
  for (const box of [{ x0: 82, y0: 168, x1: 158, y1: 252 }, { x0: 397, y0: 216, x1: 492, y1: 298 }]) {
    const bw = box.x1 - box.x0 + 1, bh = box.y1 - box.y0 + 1;
    const batMask = new Uint8Array(bw * bh);
    for (let y = box.y0; y <= box.y1; y++) {
      const rowLums = [];
      for (let x = box.x0; x <= box.x1; x++) rowLums.push(lumOf(...getRgb(bg, x, y)));
      rowLums.sort((a, b) => a - b);
      const refLum = rowLums[Math.floor(rowLums.length * 0.72)];
      for (let x = box.x0; x <= box.x1; x++) {
        const l = lumOf(...getRgb(bg, x, y));
        if (l < refLum - 12 && l < 44) batMask[(y - box.y0) * bw + (x - box.x0)] = 1;
      }
    }
    const dil = new Uint8Array(batMask);
    for (let ly = 1; ly < bh - 1; ly++) for (let lx = 1; lx < bw - 1; lx++) {
      const p = ly * bw + lx;
      if (batMask[p - 1] || batMask[p + 1] || batMask[p - bw] || batMask[p + bw]) dil[p] = 1;
    }
    for (let ly = 0; ly < bh; ly++) {
      const y = box.y0 + ly;
      for (let lx = 0; lx < bw; lx++) {
        if (!dil[ly * bw + lx]) continue;
        const x = box.x0 + lx;
        let sx = x;
        for (let d = 1; d <= 28; d++) {
          const okL = lx - d < 0 || !dil[ly * bw + (lx - d)];
          const okR = lx + d >= bw || !dil[ly * bw + (lx + d)];
          if (okL && okR) { sx = (d & 1) ? (x - d) : (x + d); break; }
          if (okL) { sx = x - d; break; }
          if (okR) { sx = x + d; break; }
        }
        copyPx(bg, x, y, ref, clamp(sx, 0, W - 1), y);
      }
    }
  }

  // --- B. Reconstruct sky/moon behind title crest so floating title never ghosts ---
  const moonCx = 504, moonCy = 117, moonR = 59.5;
  const radialBins = Array.from({ length: 520 }, () => []);
  for (let y = 16; y <= 142; y++) {
    for (let x = 22; x <= 622; x++) {
      if (titleFullMask[y * W + x] || borderMask[y * W + x]) continue;
      const d = Math.round(Math.hypot(x - moonCx, y - moonCy));
      if (d < 59 || d >= 520) continue;
      const [r, g, b] = getRgb(bg, x, y);
      if (b > r + 4 && b > g + 6 && lumOf(r, g, b) < 120) radialBins[d].push([r, g, b]);
    }
  }
  const radialColor = new Array(520);
  let firstPop = -1, lastValid = [42, 34, 68];
  for (let d = 58; d < 520; d++) {
    const arr = radialBins[d];
    if (arr && arr.length >= 3) {
      arr.sort((a, b) => lumOf(...a) - lumOf(...b));
      lastValid = arr[Math.floor(arr.length * 0.45)];
      if (firstPop === -1) firstPop = d;
    }
    radialColor[d] = lastValid;
  }
  if (firstPop > 58) for (let d = 58; d < firstPop; d++) radialColor[d] = radialColor[firstPop];

  const titleInpaint = new Uint8Array(W * H);
  for (let y = 20; y <= 204; y++) for (let x = 52; x <= 612; x++) {
    let hit = false;
    for (let dy = -2; dy <= 2 && !hit; dy++) for (let dx = -2; dx <= 2; dx++) {
      if (titleFullMask[(y + dy) * W + (x + dx)]) { hit = true; break; }
    }
    if (hit && !borderMask[y * W + x]) titleInpaint[y * W + x] = 1;
  }

  const cleanMoonPatch = [];
  for (let y = 58; y <= 174; y++) for (let x = 445; x <= 565; x++) {
    if (!titleInpaint[y * W + x] && Math.hypot(x - moonCx, y - moonCy) <= moonR - 2) {
      const [r, g, b] = getRgb(ref, x, y);
      if (lumOf(r, g, b) > 125) cleanMoonPatch.push({ r, g, b });
    }
  }

  for (let y = 20; y <= 204; y++) {
    for (let x = 52; x <= 612; x++) {
      if (!titleInpaint[y * W + x]) continue;
      const dx = x - moonCx, dy = y - moonCy, dist = Math.hypot(dx, dy);
      if (dist <= moonR) {
        const cands = [
          [Math.round(moonCx + Math.abs(dx)), Math.round(moonCy - Math.abs(dy))],
          [Math.round(moonCx - Math.abs(dx)), Math.round(moonCy + Math.abs(dy))],
          [Math.round(moonCx + dx), Math.round(moonCy - dy)],
          [Math.round(moonCx - dx), Math.round(moonCy + dy)],
          [Math.round(moonCx + dy), Math.round(moonCy - dx)],
          [Math.round(moonCx - dy), Math.round(moonCy + dx)],
        ];
        let copied = false;
        for (const [sx, sy] of cands) {
          if (sx >= 442 && sx <= 568 && sy >= 56 && sy <= 176 && !titleInpaint[sy * W + sx]) {
            const [r, g, b] = getRgb(ref, sx, sy);
            if (lumOf(r, g, b) > 118) { setRgba(bg, x, y, r, g, b, 255); copied = true; break; }
          }
        }
        if (!copied) {
          const tx = 482 + (((x >> 1) * 2) % 44);
          const ty = ((y < moonCy) ? 62 : 154) + (((y >> 1) * 2) % 14);
          const [r, g, b] = getRgb(ref, tx, ty);
          if (lumOf(r, g, b) > 125) setRgba(bg, x, y, r, g, b, 255);
          else {
            const p = cleanMoonPatch[(Math.abs((x >> 1) * 31 + (y >> 1) * 17)) % cleanMoonPatch.length];
            setRgba(bg, x, y, p.r, p.g, p.b, 255);
          }
        }
      } else {
        const c = radialColor[clamp(Math.round(dist), 58, 519)];
        setRgba(bg, x, y, c[0], c[1], c[2], 255);
      }
    }
  }

  // --- C. Reconstruct Fence, Left Gargoyle Pillar, Courtyard, & Cobblestones ---
  // 1) Floating hearts above left fence -> 16px-periodic exact copy (+64px)
  for (let y = 334; y <= 386; y++) for (let x = 48; x <= 102; x++) copyPx(bg, x, y, ref, x + 64, y);

  // 2) Left wrought-iron fence + low stone wall behind students (x=21..231, y=370..448)
  for (let y = 370; y <= 448; y++) {
    for (let x = 21; x <= 231; x++) {
      if (y <= 411) {
        const cycleIdx = ((x >> 4) * 3 + 1) % 3;
        copyPx(bg, x, y, ref, 592 + cycleIdx * 16 + (x & 15), y);
      } else {
        const blk = Math.floor((x - 21) / 36), loc = (x - 21) % 36;
        copyPx(bg, x, y, ref, (blk & 1) ? (644 - loc) : (608 + loc), y);
      }
    }
  }
  for (let y = 365; y <= 372; y++) for (let x = 21; x <= 231; x++) {
    const [r, g, b] = getRgb(bg, x, y);
    if ((r - b) > 12 || (r > 100 && g > 70 && b < 70)) copyPx(bg, x, y, ref, 608 + (x & 15), y);
  }

  // 3) Left Stone Gargoyle Pillar (x=231..276, y=358..450) from twin right pillar (+316px)
  for (let y = 358; y <= 450; y++) for (let x = 231; x <= 276; x++) copyPx(bg, x, y, ref, x + 316, y);

  // 4) Open Courtyard Gateway (x=277..506, y=348..450)
  const courtyardOcc = [
    { x0: 274, y0: 354, x1: 358, y1: 452, keepSkyAbove: 370, keepHeartBox: [296, 354, 322, 378] },
    { x0: 354, y0: 392, x1: 405, y1: 452, keepSkyAbove: 392, keepHeartBox: null },
    { x0: 416, y0: 348, x1: 504, y1: 452, keepSkyAbove: 348, keepHeartBox: null },
  ];
  for (const r of courtyardOcc) {
    for (let y = r.y0; y <= r.y1; y++) {
      for (let x = r.x0; x <= r.x1; x++) {
        if (y < r.keepSkyAbove) {
          const inH = r.keepHeartBox && x >= r.keepHeartBox[0] && x <= r.keepHeartBox[2]
            && y >= r.keepHeartBox[1] && y <= r.keepHeartBox[3];
          if (!inH) continue;
        }
        if (y < 416) {
          copyPx(bg, x, y, ref, 405 + ((x * 3) % 12), y);
        } else {
          const blk = Math.floor((x - 274) / 38), loc = (x - 274) % 38;
          const sx = (blk === 1 || blk === 4) ? (506 + (loc % 34)) : (404 + ((loc + blk * 5) % 14));
          copyPx(bg, x, y, ref, sx, y);
        }
      }
    }
  }

  // 5) Cobblestone Street (x=21..504, y=444..506) from clean right stretch x=506..652
  for (let y = 444; y <= 506; y++) {
    for (let x = 21; x <= 504; x++) {
      if (borderMask[y * W + x]) continue;
      if (y >= 498 && (x < 148 || x > 218) && (x < 348 || x > 400)) continue;
      const block = Math.floor((x - 21) / 146), local = (x - 21) % 146;
      copyPx(bg, x, y, ref, 506 + ((local + block * 36) % 146), y);
    }
  }

  return bg;
}

// ============================================================================
// 5. SCARLET RED ("ROJO ESCARLATA") GOTHIC NIGHT RECOLORING
// ============================================================================
function sampleRamp(stops, u) {
  const t = clamp(u, 0, 1);
  for (let i = 0; i < stops.length - 1; i++) {
    const [t0, c0] = stops[i];
    const [t1, c1] = stops[i + 1];
    if (t <= t1) {
      const k = (t - t0) / Math.max(1e-6, t1 - t0);
      return [
        Math.round(c0[0] + (c1[0] - c0[0]) * k),
        Math.round(c0[1] + (c1[1] - c0[1]) * k),
        Math.round(c0[2] + (c1[2] - c0[2]) * k),
      ];
    }
  }
  return stops[stops.length - 1][1];
}

export function recolorBackgroundToScarlet(bg, coffinFullMask, borderMask) {
  const out = new Uint8Array(bg);
  const moonCx = 504, moonCy = 117, moonR = 59.5;

  // Neutral dark midnight charcoal/obsidian ramp for upper sky & dark cathedral silhouettes
  const nightRamp = [
    [0.00, [11, 10, 14]],    // #0b0a0e deep obsidian midnight sky
    [0.25, [20, 17, 22]],    // #141116 dark gothic spire / shadow charcoal
    [0.52, [34, 29, 36]],    // #221d24 smoky twilight charcoal
    [0.78, [56, 48, 56]],    // #383038 dark slate mist
    [1.00, [88, 76, 84]],    // #584c54 pale moonlight mist
  ];

  // Darker, moodier blood-crimson / deep scarlet ramp for backlit clouds & horizon glow only
  const darkCrimsonRamp = [
    [0.00, [16, 8, 12]],     // #10080c near-black shadow wine
    [0.24, [42, 9, 15]],     // #2a090f deep oxblood shadow
    [0.48, [82, 13, 22]],    // #520d16 dark gothic crimson
    [0.70, [120, 20, 31]],   // #78141f rich dark scarlet clouds
    [0.88, [154, 34, 45]],   // #9a222d backlit dark scarlet cloud rims
    [1.00, [186, 62, 70]],   // #ba3e46 muted crimson-rose moonlit cloud edge
  ];

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      const p = y * W + x;
      if (coffinFullMask[p] || borderMask[p]) continue;
      const i = p * 4;
      const r = out[i], g = out[i + 1], b = out[i + 2];
      const l = lumOf(r, g, b);

      // 1. Full moon disc -> crisp pale silver-ivory moon with subtle warm moonlight craters (not bright pink)
      const distMoon = Math.hypot(x - moonCx, y - moonCy);
      if (distMoon <= moonR && l > 105) {
        const t = clamp((l - 105) / 85, 0, 1);
        const rim = clamp((distMoon - (moonR - 9)) / 9, 0, 1);
        out[i]     = clamp(Math.round(196 + t * 50 + rim * 10), 0, 255);
        out[i + 1] = clamp(Math.round(186 + t * 56 - rim * 18), 0, 255);
        out[i + 2] = clamp(Math.round(194 + t * 52 - rim * 16), 0, 255);
        continue;
      }

      // 2. Stone gargoyle pillars, gargoyle statues, low stone fence wall, and cobblestone street -> crisp dark neutral stone
      const inPillarShaft = y >= 332 && y <= 452 && ((x >= 230 && x <= 277) || (x >= 546 && x <= 593));
      const inGargoyleBox = y >= 272 && y <= 338 && ((x >= 218 && x <= 284) || (x >= 534 && x <= 600));
      const isNeutralStone = (b - g) < 16 && (b - r) < 13 && Math.abs(r - g) <= 10;
      const isWallOrStreet = y >= 412 || (y >= 406 && (x <= 231 || x >= 592));

      if (inPillarShaft || (inGargoyleBox && (isNeutralStone || l < 24)) || isWallOrStreet) {
        // Keep foreground warm crimson thorny vines (y >= 496, r > b + 6) untouched
        if (y >= 496 && r > b + 6 && r > g + 6) continue;
        // Crisp dark neutral charcoal stone (no red wash, no purple cast)
        if (l < 16) {
          out[i] = clamp(Math.round(l * 0.90 + 2), 0, 255);
          out[i + 1] = clamp(Math.round(l * 0.86 + 1), 0, 255);
          out[i + 2] = clamp(Math.round(l * 0.92 + 2), 0, 255);
        } else {
          out[i] = clamp(Math.round(l * 1.00 + 2), 0, 255);
          out[i + 1] = clamp(Math.round(l * 0.96 + 1), 0, 255);
          out[i + 2] = clamp(Math.round(l * 0.99 + 2), 0, 255);
        }
        continue;
      }

      // 3. Wrought-iron fence bars (y=334..411): keep iron crisp obsidian-charcoal
      if (y >= 334 && (x <= 231 || x >= 592) && l < 22) {
        out[i] = 13; out[i + 1] = 11; out[i + 2] = 14;
        continue;
      }

      // 4. Selective dark crimson atmosphere:
      //    - Upper midnight sky & dark cathedral spires stay moody obsidian/charcoal (NOT red)
      //    - Swirling backlit clouds, moon rim glow, and lower horizon mist carry rich dark crimson-scarlet
      const v = clamp((l - 12) / 100, 0, 1);
      const cloudChroma = clamp((b - g - 10) / 40, 0, 1);
      const cloudBright = clamp((l - 30) / 56, 0, 1);
      // Horizon/cloud band centered between y=135 and y=340, tapering cleanly toward top sky & bottom fence
      const bandTop = clamp((y - 75) / 105, 0, 1);
      const bandBot = clamp((385 - y) / 70, 0, 1);
      const cloudBand = bandTop * bandBot;
      // Soft dark-crimson halo around the full moon
      const moonHalo = distMoon < 155 ? Math.pow(1 - clamp((distMoon - moonR) / 95, 0, 1), 1.4) : 0;

      // Dark spires & dark upper sky have low l (<32) -> low redMix -> stay dark charcoal-obsidian
      const redMix = clamp(
        cloudBright * (0.55 + 0.45 * cloudBand) * (0.72 + 0.28 * cloudChroma) +
        moonHalo * 0.62,
        0,
        0.92
      );

      const uNight = clamp(v * 0.85, 0, 1);
      const uRed = clamp(v * 0.88 + cloudChroma * 0.16 + moonHalo * 0.14, 0, 1);
      const [nr, ng, nb] = sampleRamp(nightRamp, uNight);
      const [sr, sg, sb] = sampleRamp(darkCrimsonRamp, uRed);

      out[i]     = clamp(Math.round(nr + (sr - nr) * redMix), 0, 255);
      out[i + 1] = clamp(Math.round(ng + (sg - ng) * redMix), 0, 255);
      out[i + 2] = clamp(Math.round(nb + (sb - nb) * redMix), 0, 255);
    }
  }
  return out;
}

export function neutralizeBorderPurpleFringe(borderRgba) {
  for (let i = 0; i < borderRgba.length; i += 4) {
    if (borderRgba[i + 3] === 0) continue;
    const r = borderRgba[i], g = borderRgba[i + 1], b = borderRgba[i + 2];
    if (b > r + 8 && b > g + 8) {
      const l = lumOf(r, g, b);
      borderRgba[i] = clamp(Math.round(l * 1.05 + 3), 0, 255);
      borderRgba[i + 1] = clamp(Math.round(l * 0.94), 0, 255);
      borderRgba[i + 2] = clamp(Math.round(l * 0.96), 0, 255);
    }
  }
}
