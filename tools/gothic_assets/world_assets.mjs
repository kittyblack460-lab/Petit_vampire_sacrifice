// Crimson Campus — Gothic Environment Tiles, Altars, Buildings, Trees, Lamps & Blood Decals

import {
  Canvas,
  PAL,
  drawHeart,
  fbm,
  hash2,
  hex,
  lerpCol,
  shade,
  withAlpha,
} from './canvas_utils.mjs';

// ============================================================================
// 4. GOTHIC ENVIRONMENT TILES, ALTAR, BUILDINGS, TREES, LAMPS & BLOOD DECALS
// ============================================================================
export function genWorldAssets() {
  // Seamless Dark Gothic Graveyard Grass & Crimson Petals (128x128)
  {
    const S = 128;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const n = fbm(x / 16, y / 16, 4, 211, 8, 8);
        const fine = fbm(x / 6, y / 6, 2, 523, 21, 21);
        let col = lerpCol(hex('#0e0b13'), hex('#1d1724'), n * 0.8 + fine * 0.2);
        // Subtle dead gothic moss tint
        if (n > 0.62) col = lerpCol(col, hex('#1a241f'), (n - 0.62) * 1.4);
        // Occasional withered grass blades
        const h = hash2(x, y, 88);
        if (h > 0.965) col = lerpCol(col, hex('#2b2136'), 0.6);
        else if (h < 0.015) col = lerpCol(col, hex('#07040a'), 0.7);
        c.set(x, y, col);
      }
    }
    // Scattered tiny fallen crimson blood-rose petals (wrapping seamlessly)
    for (let i = 0; i < 26; i++) {
      const px = Math.floor(hash2(i, 1, 777) * S);
      const py = Math.floor(hash2(i, 2, 777) * S);
      const col = i % 3 === 0 ? hex('#82091d', 200) : hex('#4c0714', 180);
      c.blend(px, py, col);
      c.blend((px + 1) % S, py, withAlpha(col, 130));
    }
    c.save('World/tile_ground.png');
  }

  // Seamless Wet Gothic Cobblestone with subtle blood cracks (128x128)
  {
    const S = 128;
    const c = new Canvas(S, S);
    const rows = 8, cols = 4;
    const rh = S / rows, cw = S / cols;
    // Mortar base
    c.rect(0, 0, S, S, hex('#100a14'));
    for (let r = 0; r < rows; r++) {
      const offset = (r % 2) * (cw * 0.5);
      for (let k = -1; k <= cols; k++) {
        const bx = k * cw + offset;
        const by = r * rh;
        const seed = hash2((k + 8) % cols, r, 313);
        const base = lerpCol(hex('#241c2e'), hex('#332840'), seed);
        for (let py = Math.floor(by + 1); py < Math.floor(by + rh - 1); py++) {
          for (let px = Math.floor(bx + 1); px < Math.floor(bx + cw - 1); px++) {
            const wx = ((px % S) + S) % S;
            const wy = ((py % S) + S) % S;
            const ly = py - by;
            const lx = px - bx;
            let col = base;
            if (ly <= 2 || lx <= 2) col = shade(base, 1.22); // moonlight bevel
            else if (ly >= rh - 3 || lx >= cw - 3) col = shade(base, 0.72);
            const grain = (hash2(wx, wy, 909) - 0.5) * 14;
            col = [
              Math.max(0, Math.min(255, col[0] + grain)),
              Math.max(0, Math.min(255, col[1] + grain)),
              Math.max(0, Math.min(255, col[2] + grain)),
              255
            ];
            c.set(wx, wy, col);
          }
        }
      }
    }
    // Subtle dried blood seep in stone crevices
    for (let i = 0; i < 6; i++) {
      const sx = hash2(i, 3, 444) * S;
      const sy = hash2(i, 4, 444) * S;
      c.ellipse(sx, sy, 6 + hash2(i, 5, 444) * 8, 4 + hash2(i, 6, 444) * 6, withAlpha(PAL.driedBlood, 95), 0.7);
    }
    c.save('World/tile_cobble.png');
  }

  // Blood Splatter Decals (3 variants, 64x64)
  for (let v = 0; v < 3; v++) {
    const c = new Canvas(64, 64);
    for (let k = 0; k < 20; k++) {
      const a = hash2(v, k, 111) * Math.PI * 2;
      const d = Math.pow(hash2(k, v, 222), 1.4) * 22;
      const r = 1.5 + hash2(v + 3, k, 333) * (k < 4 ? 9 : 3.5);
      const col = lerpCol(PAL.driedBlood, PAL.venous, hash2(k, k, 444 + v));
      c.ellipse(32 + Math.cos(a) * d, 32 + Math.sin(a) * d, r, r * (0.7 + hash2(v, k, 555) * 0.5), withAlpha(col, 155), 0.3);
    }
    c.save(`World/blood_splatter_${v}.png`);
  }

  // Crimson Altar Ritual Stone Pentagram (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    // Outer soft crimson glow
    c.ellipse(cx, cy, 92, 92, withAlpha(PAL.driedBlood, 130), 0.5);
    // Carved dark obsidian circular stone slab
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 84) {
          const n = fbm(x * 0.08, y * 0.08, 3, 612);
          let col = lerpCol(hex('#140d1a'), hex('#291d33'), n);
          if (d > 79) col = shade(col, 0.6); // bevelled outer rim
          else if (d > 74 && d <= 77) col = PAL.ironLight; // carved stone ring
          c.set(x, y, col);
        }
      }
    }
    // Cracked blood-filled stone grooves & glowing rings
    c.ring(cx, cy, 73, 3.2, PAL.driedBlood);
    c.ring(cx, cy, 72.5, 1.6, PAL.arterial);
    c.ring(cx, cy, 60, 2.5, PAL.venous);
    c.ring(cx, cy, 59.5, 1.2, PAL.scarletGlow);
    // Arcane rune notches between outer and inner ring
    for (let i = 0; i < 20; i++) {
      const a = (i / 20) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 63, cy + Math.sin(a) * 63, cx + Math.cos(a) * 70, cy + Math.sin(a) * 70, PAL.crimson, 1.1);
    }
    // Glowing inverted blood pentagram
    const pts = [];
    for (let i = 0; i < 5; i++) {
      const a = Math.PI * 0.5 + i * (Math.PI * 2 / 5);
      pts.push([cx + Math.cos(a) * 58, cy + Math.sin(a) * 58]);
    }
    for (let i = 0; i < 5; i++) {
      const a = pts[i], b = pts[(i + 2) % 5];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.driedBlood, 220), 4.2);
      c.line(a[0], a[1], b[0], b[1], PAL.crimson, 2.2);
      c.line(a[0], a[1], b[0], b[1], PAL.scarletGlow, 0.8);
    }
    // Center pooling blood basin + heart seal
    c.ellipse(cx, cy, 20, 20, withAlpha(PAL.driedBlood, 225), 0.25);
    c.ellipse(cx, cy, 14, 14, PAL.venous, 0.2);
    drawHeart(c, cx, cy, 9.5, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
    // 5 dripping gothic ritual candles at the pentagram tips
    for (const [px, py] of pts) {
      c.ellipse(px, py, 7, 7, withAlpha(PAL.arterial, 85), 0.7);
      c.ellipse(px, py, 3.2, 3.2, PAL.bone);
      c.ellipse(px, py - 1, 2, 2.5, PAL.goldBright);
      c.set(px, py - 1, hex('#ffffff'));
    }
    c.save('World/altar_sigil.png');
  }

  // Transcendent Crimson & Antique-Gold Ascension Altar Sigil (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Radiant outer crimson-gold ascension halo
    c.ellipse(cx, cy, 94, 94, withAlpha(PAL.goldDark, 120), 0.65);
    c.ellipse(cx, cy, 88, 88, withAlpha(PAL.arterial, 110), 0.55);

    // Carved dark obsidian circular sanctuary dais with gilded inlay rim
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 84) {
          const n = fbm(x * 0.08, y * 0.08, 3, 739);
          let col = lerpCol(hex('#120818'), hex('#291836'), n);
          if (d > 80) col = PAL.goldDark;
          else if (d > 77.5) col = PAL.goldBright;
          else if (d > 74 && d <= 76.5) col = PAL.goldMid;
          c.set(x, y, col);
        }
      }
    }

    // Double luminous antique-gold & arterial-scarlet concentric rune rings
    c.ring(cx, cy, 73, 3.6, PAL.driedBlood);
    c.ring(cx, cy, 72.5, 2.0, PAL.goldBright);
    c.ring(cx, cy, 60, 2.8, PAL.crimson);
    c.ring(cx, cy, 59.5, 1.4, PAL.goldBright);
    c.ring(cx, cy, 32, 1.8, withAlpha(PAL.goldMid, 220));

    // 24 gilded arcane rune notches & crimson gems between outer and inner ring
    for (let i = 0; i < 24; i++) {
      const a = (i / 24) * Math.PI * 2;
      const col = i % 2 === 0 ? PAL.goldBright : PAL.arterial;
      c.line(cx + Math.cos(a) * 62, cy + Math.sin(a) * 62, cx + Math.cos(a) * 70, cy + Math.sin(a) * 70, col, 1.1);
      if (i % 4 === 0) {
        c.ellipse(cx + Math.cos(a) * 66, cy + Math.sin(a) * 66, 2.2, 2.2, PAL.scarletGlow);
      }
    }

    // Subtle inscribed golden 10-ray celestial burst
    for (let i = 0; i < 10; i++) {
      const a = (i / 10) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 24, cy + Math.sin(a) * 24, cx + Math.cos(a) * 57, cy + Math.sin(a) * 57, withAlpha(PAL.goldMid, 120), 0.9);
    }

    // Blazing inverted Ascension Pentagram (arterial core + antique-gold hot filament)
    const pts = [];
    for (let i = 0; i < 5; i++) {
      const a = Math.PI * 0.5 + i * (Math.PI * 2 / 5);
      pts.push([cx + Math.cos(a) * 58, cy + Math.sin(a) * 58]);
    }
    for (let i = 0; i < 5; i++) {
      const a = pts[i], b = pts[(i + 2) % 5];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.driedBlood, 230), 4.8);
      c.line(a[0], a[1], b[0], b[1], PAL.arterial, 2.6);
      c.line(a[0], a[1], b[0], b[1], PAL.goldBright, 1.1);
    }

    // Central Eternal Ascension Basin + Golden Crowned Crimson Heart-Rose
    c.ellipse(cx, cy, 24, 24, withAlpha(PAL.arterial, 175), 0.45);
    c.ellipse(cx, cy, 17, 17, PAL.venous, 0.25);
    c.ring(cx, cy, 18, 1.6, PAL.goldBright);
    // 6-petal gilded rose halo behind heart
    for (let p = 0; p < 6; p++) {
      const a = (p / 6) * Math.PI * 2;
      c.ellipse(cx + Math.cos(a) * 9, cy + Math.sin(a) * 9, 5, 5, withAlpha(PAL.crimson, 210));
      c.ellipse(cx + Math.cos(a) * 7.5, cy + Math.sin(a) * 7.5, 2.8, 2.8, withAlpha(PAL.goldBright, 190));
    }
    drawHeart(c, cx, cy, 9.5, PAL.arterial, PAL.goldBright, PAL.driedBlood);

    // 5 blazing golden-white ascension ritual flames at the star vertices
    for (const [px, py] of pts) {
      c.ellipse(px, py, 9.5, 9.5, withAlpha(PAL.goldBright, 110), 0.75);
      c.ellipse(px, py, 5.2, 5.2, withAlpha(PAL.arterial, 185), 0.4);
      c.ellipse(px, py, 3.2, 3.6, PAL.goldBright);
      c.ellipse(px, py - 1, 1.8, 2.2, hex('#ffffff'));
    }

    c.save('World/altar_ascension_sigil.png');
  }

  // 4 Distinct Gothic Victorian Cathedral-Campus Buildings
  const buildings = [
    { id: 'library', w: 200, h: 112, roof: '#1d1026', roofHi: '#341e45', wall: '#281e30', trim: '#c28d38', win: '#ff425e', winGlow: '#ff9e64' },
    { id: 'cafe', w: 200, h: 112, roof: '#2b0d1b', roofHi: '#4a152e', wall: '#331c28', trim: '#b8546d', win: '#ff5277', winGlow: '#ffd1a3' },
    { id: 'dorms', w: 210, h: 116, roof: '#2d080f', roofHi: '#520e1c', wall: '#30171d', trim: '#c4122e', win: '#ff2b4a', winGlow: '#ffcf6e' },
    { id: 'observatory', w: 196, h: 116, roof: '#121826', roofHi: '#24304a', wall: '#1f2333', trim: '#8299c2', win: '#66b8ff', winGlow: '#e8d6ff' },
  ];

  for (const b of buildings) {
    const c = new Canvas(b.w, b.h);
    const roofH = Math.round(b.h * 0.44);
    const wallTop = roofH - 4;
    const roofC = hex(b.roof), roofHiC = hex(b.roofHi), wallC = hex(b.wall), trimC = hex(b.trim), winC = hex(b.win), winGlow = hex(b.winGlow);

    // Cast ground shadow
    c.rect(4, b.h - 10, b.w - 8, 10, hex('#050208', 150));

    // Weathered gothic stone masonry walls
    for (let y = wallTop; y < b.h - 4; y++) {
      for (let x = 6; x < b.w - 6; x++) {
        const brickRow = Math.floor(y / 8);
        const brickCol = Math.floor((x + (brickRow % 2) * 8) / 16);
        const mortar = (y % 8 === 0) || ((x + (brickRow % 2) * 8) % 16 === 0);
        const vary = hash2(brickCol, brickRow, b.w) * 0.22 - 0.1;
        let col = mortar ? shade(wallC, 0.55) : shade(wallC, 1 + vary);
        if (y < wallTop + 5) col = shade(col, 0.65); // shadow under eaves
        c.set(x, y, col);
      }
    }

    // Steep pitched gothic slate shingle roof
    for (let y = 10; y < roofH; y++) {
      const t = (y - 10) / (roofH - 10);
      const inset = Math.round((1 - t) * 14);
      for (let x = inset; x < b.w - inset; x++) {
        const shingle = ((y % 6 === 0) || ((x + Math.floor(y / 6) * 5) % 10 === 0));
        let col = lerpCol(roofHiC, roofC, t * 0.85);
        if (shingle) col = shade(col, 0.72);
        c.set(x, y, col);
      }
    }
    // Wrought-iron ridge crest & gothic spires
    c.rect(14, 9, b.w - 28, 3, trimC);
    const spires = [22, b.w / 2, b.w - 22];
    for (const sx of spires) {
      c.poly([[sx - 4, 12], [sx, 1], [sx + 4, 12]], PAL.ironLight);
      c.line(sx, 0, sx, 11, PAL.silver, 0.8);
      c.rect(sx - 3, 4, 6, 1, trimC);
    }
    // Eaves gothic trim + blood drips
    c.rect(2, roofH - 2, b.w - 4, 4, trimC);
    c.rect(2, roofH + 2, b.w - 4, 2, PAL.obsidian);
    for (let dx = 18; dx < b.w - 18; dx += 29) {
      if (hash2(dx, b.w, 666) > 0.35) c.bloodDrip(dx, roofH + 2, 7 + hash2(dx, 2, 666) * 12, 1.3, PAL.crimson);
    }

    // Heavy arched gothic cathedral door in center
    const dw = 26, dh = 36, dx0 = Math.round(b.w / 2 - dw / 2), dy0 = b.h - 4 - dh;
    // Stone arch frame
    c.rect(dx0 - 4, dy0 + 8, dw + 8, dh - 8, PAL.ironMid);
    c.ellipse(b.w / 2, dy0 + 10, dw / 2 + 4, 12, PAL.ironMid);
    // Dark wooden iron-studded door
    c.rect(dx0, dy0 + 10, dw, dh - 10, hex('#1a0c16'));
    c.ellipse(b.w / 2, dy0 + 11, dw / 2, 10, hex('#1a0c16'));
    c.line(b.w / 2, dy0 + 2, b.w / 2, b.h - 5, PAL.obsidian, 1);
    for (let sy = dy0 + 16; sy < b.h - 8; sy += 8) {
      c.rect(dx0 + 2, sy, dw - 4, 1, PAL.ironLight);
    }
    c.ellipse(b.w / 2 + 5, dy0 + 24, 2, 2, trimC);
    // Subtle blood stain at door threshold
    c.ellipse(b.w / 2, b.h - 5, 16, 4, withAlpha(PAL.driedBlood, 150), 0.5);

    // Symmetric pointed lancet gothic stained-glass windows (2 left, 2 right of cathedral door)
    const cxMid = Math.round(b.w / 2);
    const winPositions = [cxMid - 74, cxMid - 44, cxMid + 28, cxMid + 58];
    for (const wx of winPositions) {
      if (wx < 12 || wx + 18 > b.w - 12) continue;
      const wy = wallTop + 14;
      const ww = 16, wh = 26;
      // Soft ambient window glow
      c.ellipse(wx + ww / 2, wy + wh / 2, 14, 18, withAlpha(winC, 55), 0.7);
      // Stone frame
      c.rect(wx - 2, wy + 5, ww + 4, wh - 5, PAL.obsidian);
      c.poly([[wx - 2, wy + 6], [wx + ww / 2, wy - 3], [wx + ww + 2, wy + 6]], PAL.obsidian);
      // Glowing stained glass gradient
      for (let py = wy; py < wy + wh; py++) {
        for (let px = wx; px < wx + ww; px++) {
          if (py < wy + 6) {
            const frac = (py - wy) / 6;
            if (Math.abs(px - (wx + ww / 2)) > frac * (ww / 2)) continue;
          }
          const gt = (py - wy) / wh;
          c.set(px, py, lerpCol(winC, winGlow, gt * 0.7));
        }
      }
      // Lead tracery mullions
      c.rect(wx + Math.floor(ww / 2), wy, 2, wh, PAL.obsidian);
      c.rect(wx, wy + 12, ww, 2, PAL.obsidian);
      c.rect(wx - 3, wy + wh, ww + 6, 3, PAL.ironLight); // window sill
    }

    c.addOutline(PAL.obsidian);
    c.save(`World/bldg_${b.id}.png`);
  }

  // Gnarled Gothic Weeping Blood-Cherry Tree & Dead Cypress Tree (64x80)
  const makeTree = (name, isCrimson) => {
    const c = new Canvas(64, 80);
    // Ground shadow
    c.ellipse(32, 72, 20, 6, hex('#060209', 135), 0.35);
    // Gnarled roots & twisted obsidian trunk
    c.poly([[23, 72], [27, 46], [37, 46], [42, 72], [35, 69], [31, 73], [27, 69]], hex('#170e18'));
    c.poly([[27, 70], [29, 46], [34, 46], [36, 70]], hex('#291b2b'));
    // Crooked branches
    c.line(30, 50, 14, 34, hex('#1a101c'), 2.2);
    c.line(34, 48, 50, 32, hex('#1a101c'), 2.2);
    c.line(32, 46, 32, 22, hex('#1a101c'), 2.5);
    // Foliage clusters
    const dark = isCrimson ? hex('#420512') : hex('#120c1a');
    const mid = isCrimson ? hex('#8f0d26') : hex('#22192e');
    const hi = isCrimson ? hex('#e01b3f') : hex('#3b2c4d');
    const spec = isCrimson ? hex('#ff708c') : hex('#594670');
    const blobs = [
      [32, 34, 24, 18, dark], [18, 36, 15, 14, dark], [46, 36, 15, 14, dark],
      [32, 26, 20, 16, mid], [20, 28, 13, 12, mid], [44, 29, 13, 12, mid],
      [28, 20, 14, 10, hi], [40, 22, 11, 9, hi], [25, 16, 7, 5, spec]
    ];
    for (const [bx, by, rx, ry, col] of blobs) {
      for (let py = by - ry; py <= by + ry; py++) {
        for (let px = bx - rx; px <= bx + rx; px++) {
          const d = Math.hypot((px - bx) / rx, (py - by) / ry);
          const n = fbm(px * 0.16, py * 0.16, 2, isCrimson ? 77 : 99);
          if (d < 0.85 + n * 0.25) c.blend(px, py, col);
        }
      }
    }
    if (isCrimson) {
      // Weeping crimson vines & blood-petal drips
      for (const vx of [13, 21, 30, 41, 49]) {
        c.bloodDrip(vx, 42 + (vx % 5), 11 + (vx % 7), 1.3, PAL.crimson);
      }
    } else {
      // Exposed dead skeletal tips poking out
      c.line(12, 26, 5, 18, PAL.ironMid, 1.0);
      c.line(52, 24, 58, 15, PAL.ironMid, 1.0);
      c.line(33, 12, 37, 4, PAL.ironMid, 1.0);
    }
    c.addOutline(PAL.obsidian);
    c.save(`World/${name}.png`);
  };
  makeTree('tree_crimson', true);
  makeTree('tree_dead', false);

  // Victorian Wrought-Iron Gothic Street Lantern (32x64)
  {
    const c = new Canvas(32, 64);
    c.ellipse(16, 60, 7, 3, hex('#050208', 130), 0.3);
    // Warm eerie crimson-amber light halo around lantern head
    c.ellipse(16, 17, 15, 15, hex('#ff4558', 55), 0.8);
    c.ellipse(16, 17, 9, 9, hex('#ffaa55', 95), 0.7);
    // Fluted iron post & base
    c.poly([[11, 60], [13, 52], [19, 52], [21, 60]], PAL.ironDark);
    c.rect(14, 24, 4, 30, PAL.ironDark);
    c.rect(15, 24, 1, 28, PAL.ironLight);
    // Iron crossbar & scrolls
    c.rect(10, 26, 12, 2, PAL.ironMid);
    // Glass lantern cage
    c.poly([[11, 13], [21, 13], [19, 23], [13, 23]], hex('#ff9c42'));
    c.ellipse(16, 18, 3, 4, hex('#fff0b8'));
    c.line(11, 13, 13, 23, PAL.obsidian, 0.8);
    c.line(21, 13, 19, 23, PAL.obsidian, 0.8);
    c.line(16, 13, 16, 23, PAL.obsidian, 0.7);
    // Pointed gothic lantern cap & finial
    c.poly([[9, 13], [16, 6], [23, 13]], PAL.ironDark);
    c.line(16, 2, 16, 7, PAL.silver, 0.8);
    c.addOutline(PAL.obsidian);
    c.save('World/lamp_gothic.png');
  }
}
