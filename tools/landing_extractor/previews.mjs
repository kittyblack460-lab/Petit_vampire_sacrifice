// Visual verification preview renderer for tools/landing_extractor_sprites.mjs.

import path from 'node:path';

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
