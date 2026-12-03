// Synthesize distinct female chasers for girl_4 & girl_6 (100% women chasing!).

import { generateWalkFrames } from './walk_frames.mjs';

export function replaceMaleChasersWithWomen(outChars, ctx) {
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
