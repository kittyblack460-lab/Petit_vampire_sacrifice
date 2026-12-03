// Preview compositing (9-slice simulator + magenta alpha verification)
// for tools/generate_sarcophagus_ui.mjs.

import path from 'node:path';
import { clamp, setPx, writePng } from './image_utils.mjs';

// ============================================================================
// 4. PREVIEW COMPOSITING (9-SLICE SIMULATOR + MAGENTA ALPHA VERIFICATION)
// ============================================================================
function alphaComposite(dst, dw, dh, src, sw, sh, ox, oy) {
  for (let y = 0; y < sh; y++) {
    const dy = oy + y;
    if (dy < 0 || dy >= dh) continue;
    for (let x = 0; x < sw; x++) {
      const dx = ox + x;
      if (dx < 0 || dx >= dw) continue;
      const si = (y * sw + x) * 4;
      const a = src[si + 3];
      if (a === 0) continue;
      const di = (dy * dw + dx) * 4;
      if (a === 255) {
        dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = 255;
      } else {
        const k = a / 255;
        dst[di] = Math.round(src[si] * k + dst[di] * (1 - k));
        dst[di + 1] = Math.round(src[si + 1] * k + dst[di + 1] * (1 - k));
        dst[di + 2] = Math.round(src[si + 2] * k + dst[di + 2] * (1 - k));
        dst[di + 3] = 255;
      }
    }
  }
}

function drawNineSlice(dst, dw, dh, src, sw, sh, bL, bR, bT, bB, ox, oy, tw, th) {
  const mapCoord = (p, targetLen, srcLen, m0, m1) => {
    if (p < m0) return p;
    if (p >= targetLen - m1) return srcLen - (targetLen - p);
    const t = (p - m0) / Math.max(1, targetLen - m0 - m1);
    return m0 + Math.floor(t * (srcLen - m0 - m1));
  };
  for (let y = 0; y < th; y++) {
    const sy = clamp(mapCoord(y, th, sh, bT, bB), 0, sh - 1);
    for (let x = 0; x < tw; x++) {
      const sx = clamp(mapCoord(x, tw, sw, bL, bR), 0, sw - 1);
      const si = (sy * sw + sx) * 4;
      if (src[si + 3] === 0) continue;
      const dx = ox + x, dy = oy + y;
      if (dx < 0 || dy < 0 || dx >= dw || dy >= dh) continue;
      const di = (dy * dw + dx) * 4;
      dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = 255;
    }
  }
}

function drawTiledRect(dst, dw, dh, tile, ox, oy, tw, th) {
  for (let y = 0; y < th; y++) {
    const sy = y % tile.h;
    for (let x = 0; x < tw; x++) {
      const sx = x % tile.w;
      const si = (sy * tile.w + sx) * 4;
      const di = ((oy + y) * dw + (ox + x)) * 4;
      dst[di] = tile.rgba[si]; dst[di + 1] = tile.rgba[si + 1]; dst[di + 2] = tile.rgba[si + 2]; dst[di + 3] = 255;
    }
  }
}

export function renderPreview(assets, scratchDir) {
  const pw = 960, ph = 580;
  const out = new Uint8Array(pw * ph * 4);
  // Left half: dark crimson-obsidian game backdrop for simulated Pause Menu
  for (let y = 0; y < ph; y++) for (let x = 0; x < pw; x++) {
    if (x < 460) {
      setPx(out, pw, ph, x, y, [18, 6, 11, 255]);
    } else {
      // Right half: bright magenta checker so any alpha halo on ornaments/panels/buttons stands out!
      const c = (((x >> 4) + (y >> 4)) & 1) ? [255, 0, 220, 255] : [182, 0, 158, 255];
      setPx(out, pw, ph, x, y, c);
    }
  }

  // --- LEFT SIDE: Simulated Full Sarcophagus Pause Menu ---
  const mx = 52, my = 48, mw = 356, mh = 486;
  drawNineSlice(out, pw, ph, assets.hud_panel.rgba, 96, 96, 16, 16, 16, 16, mx, my, mw, mh);
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, mx + 14, my + 14, mw - 28, mh - 28);
  // Re-stamp inner frame border & corners cleanly on top of tiled velvet!
  drawNineSlice(out, pw, ph, assets.hud_panel.rgba, 96, 96, 16, 16, 16, 16, mx, my, mw, mh);
  // Now overlay velvet strictly inside inner velvet cavity (14px inset)
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, mx + 16, my + 16, mw - 32, mh - 32);

  // Ornaments placed on the simulated Pause Menu
  const crest = assets.sarc_top_crest;
  alphaComposite(out, pw, ph, crest.rgba, crest.w, crest.h, mx + Math.round((mw - crest.w) / 2), my - 10);
  const cross = assets.sarc_cross;
  alphaComposite(out, pw, ph, cross.rgba, cross.w, cross.h, mx + Math.round((mw - cross.w) / 2), my + 24);
  const sk = assets.sarc_corner_skull;
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + 8, my + 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + mw - sk.w - 8, my + 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + 8, my + mh - sk.h - 8);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, mx + mw - sk.w - 8, my + mh - sk.h - 8);
  const gem = assets.sarc_bot_gem;
  alphaComposite(out, pw, ph, gem.rgba, gem.w, gem.h, mx + Math.round((mw - gem.w) / 2), my + mh - gem.h - 14);

  // Stacked 9-sliced sarcophagus buttons inside simulated Pause Menu
  const bx = mx + 52, bw = mw - 104, bh = 44;
  drawNineSlice(out, pw, ph, assets.hud_btn_blood.rgba, 64, 36, 10, 10, 8, 8, bx, my + 112, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_blood_hover.rgba, 64, 36, 10, 10, 8, 8, bx, my + 166, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_gold.rgba, 64, 36, 10, 10, 8, 8, bx, my + 220, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_dark.rgba, 64, 36, 10, 10, 8, 8, bx, my + 274, bw, bh);
  drawNineSlice(out, pw, ph, assets.hud_btn_dark_hover.rgba, 64, 36, 10, 10, 8, 8, bx, my + 328, bw, bh);
  // Active card preview at bottom of Pause Menu
  drawNineSlice(out, pw, ph, assets.hud_card_active.rgba, 64, 48, 10, 10, 10, 10, bx, my + 382, bw, 46);

  // --- RIGHT SIDE: Asset Showcase on Bright Magenta Checker (Alpha Inspection!) ---
  const rx = 484;
  // Row 1: Extracted ornaments (sarc_top_crest, sarc_cross, sarc_corner_skull, sarc_bot_gem)
  alphaComposite(out, pw, ph, crest.rgba, crest.w, crest.h, rx, 20);
  alphaComposite(out, pw, ph, cross.rgba, cross.w, cross.h, rx + 130, 18);
  alphaComposite(out, pw, ph, sk.rgba, sk.w, sk.h, rx + 215, 24);
  alphaComposite(out, pw, ph, gem.rgba, gem.w, gem.h, rx + 265, 22);
  // Seamless 3x2 tiled velvet swatch to verify ZERO tiling seam!
  drawTiledRect(out, pw, ph, assets.sarc_velvet_tile, rx + 318, 18, 144, 96);

  // Row 2: 9-Slice Panels & Cards (native + stretched)
  alphaComposite(out, pw, ph, assets.hud_panel.rgba, 96, 96, rx, 128);
  drawNineSlice(out, pw, ph, assets.hud_card.rgba, 64, 48, 10, 10, 10, 10, rx + 114, 128, 166, 96);
  drawNineSlice(out, pw, ph, assets.hud_card_active.rgba, 64, 48, 10, 10, 10, 10, rx + 294, 128, 166, 96);

  // Row 3-5: All 6 button states (left = normal, right = hover), stretched 210x44 like coffin menu buttons!
  const btnPairs = [
    [assets.hud_btn_blood, assets.hud_btn_blood_hover],
    [assets.hud_btn_dark,  assets.hud_btn_dark_hover],
    [assets.hud_btn_gold,  assets.hud_btn_gold_hover],
  ];
  btnPairs.forEach(([norm, hov], idx) => {
    const by = 246 + idx * 60;
    drawNineSlice(out, pw, ph, norm.rgba, 64, 36, 10, 10, 8, 8, rx, by, 218, 46);
    drawNineSlice(out, pw, ph, hov.rgba,  64, 36, 10, 10, 8, 8, rx + 236, by, 218, 46);
  });

  // Row 6: Native 1:1 button sprites (64x36) at bottom-right to inspect exact 1px corner rivets
  const allBtns = [
    assets.hud_btn_blood, assets.hud_btn_blood_hover,
    assets.hud_btn_dark,  assets.hud_btn_dark_hover,
    assets.hud_btn_gold,  assets.hud_btn_gold_hover,
  ];
  allBtns.forEach((b, idx) => {
    alphaComposite(out, pw, ph, b.rgba, b.w, b.h, rx + idx * 76, 444);
  });

  writePng(path.join(scratchDir, 'preview_sarcophagus_ui.png'), pw, ph, out);
}
