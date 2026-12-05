#!/usr/bin/env node
// Vampire Ascension — 8-Bit Vampire Head & Gothic Backdrop App Icon Generator
// Generates:
//   - Assets/Editor/AppIcon/AppIcon.png (1024x1024, Unity PlayerSettings + Windows/Linux)
//   - Assets/Editor/AppIcon/AppIcon.icns (macOS multi-resolution crisp pixel-art icon)
// Zero external npm dependencies (Node.js built-ins only).

import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { Canvas, encodePng, hex, lerpCol, withAlpha } from './gothic_assets/canvas_utils.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'Assets', 'Editor', 'AppIcon');

// Cohesive gothic palette harmonized with VampireSpriteRenderer.cs & landing_bg_clean.png
const C = {
  outline: hex('#09030f'),
  skyTop: hex('#0c0314'),
  skyUpper: hex('#24061b'),
  skyMid: hex('#540920'),
  skyLow: hex('#8c112b'),
  skyHorizon: hex('#ba1837'),

  moonHalo: hex('#cf1d3d'),
  moonEdge: hex('#d9bdd0'),
  moonMid: hex('#f2e3ee'),
  moonBright: hex('#fff7fb'),
  moonCrater: hex('#c7a7bf'),

  cloudDark: hex('#3b0617'),
  cloudMid: hex('#6e0c25'),
  cloudHi: hex('#b01939'),

  spireDark: hex('#0c0412'),
  spireMid: hex('#1e1029'),
  spireRim: hex('#4f1834'),
  spireWindow: hex('#e11d48'),
  spireWindowHi: hex('#ff7597'),

  skinHi: hex('#ffffff'),
  skinMid: hex('#fff0f4'),
  skinShade: hex('#dfc0cf'),
  skinDeep: hex('#ba93a8'),

  hairDark: hex('#10061a'),
  hairMid: hex('#221038'),
  hairHi: hex('#6f25ba'),
  hairSpec: hex('#c084fc'),

  eyeOutline: hex('#0b0412'),
  eyeDark: hex('#730a28'),
  eyeMid: hex('#e11d48'),
  eyeHi: hex('#ff5983'),
  eyeGlint: hex('#ffffff'),
  cheekGlow: hex('#ff4d7d', 72),

  mouthDark: hex('#420515'),
  mouthMid: hex('#880f2e'),
  fangWhite: hex('#ffffff'),
  fangShade: hex('#dbe4f0'),
  bloodTip: hex('#ef1d42'),
  bloodHi: hex('#ff7597'),

  capeOutDark: hex('#1a030f'),
  capeOutMid: hex('#36071d'),
  capeOutHi: hex('#5e1234'),
  capeInDark: hex('#6e0b23'),
  capeInMid: hex('#b81639'),
  capeInHi: hex('#f02c55'),

  coatDark: hex('#140615'),
  coatMid: hex('#260b24'),
  coatHi: hex('#45163d'),
  cravatHi: hex('#ffffff'),
  cravatMid: hex('#e4e8f2'),
  cravatShade: hex('#b1bcd0'),

  goldDark: hex('#964508'),
  goldMid: hex('#e89a15'),
  goldHi: hex('#fef08a'),
  rubyDark: hex('#780a25'),
  rubyMid: hex('#e11d48'),
  rubyHi: hex('#ff6b8b'),

  frameDark: hex('#120b1a'),
  frameMid: hex('#352a42'),
  frameLight: hex('#6c5c80'),
  frameSpec: hex('#a696ba'),
};

// 2x2 Bayer dithering matrix for crisp retro 8-bit gradients
const BAYER2 = [
  [0.125, 0.625],
  [0.875, 0.375],
];

function ditherPick(x, y, t, c1, c2) {
  return t > BAYER2[y & 1][x & 1] ? c2 : c1;
}

// ============================================================================
// 1. DRAW 64x64 LOGICAL 8-BIT ARTWORK (VISIBLE SQUIRCLE REGION: x=6..57, y=6..57)
// ============================================================================
function buildLogicalArt() {
  const g = new Canvas(64, 64);

  // --- A. Dramatic Gothic Crimson Sky with 8-bit Bayer Dithering ---
  for (let y = 0; y < 64; y++) {
    for (let x = 0; x < 64; x++) {
      const dx = (x - 31.5) / 28;
      const dy = (y - 26) / 26;
      const radial = Math.max(0, 1 - Math.hypot(dx, dy));
      const vert = Math.max(0, Math.min(1, (y - 5) / 36));
      const t = Math.max(0, Math.min(1, vert * 0.52 + radial * 0.58));

      let col;
      if (t < 0.24) col = ditherPick(x, y, t / 0.24, C.skyTop, C.skyUpper);
      else if (t < 0.54) col = ditherPick(x, y, (t - 0.24) / 0.30, C.skyUpper, C.skyMid);
      else if (t < 0.80) col = ditherPick(x, y, (t - 0.54) / 0.26, C.skyMid, C.skyLow);
      else col = ditherPick(x, y, (t - 0.80) / 0.20, C.skyLow, C.skyHorizon);
      g.set(x, y, col);
    }
  }

  // --- B. Majestic Full Blood-Tinted Gothic Moon rising high behind the vampire ---
  // Positioned at (31.5, 22.5), radius 15.5 so a wide luminous crescent arches ABOVE & AROUND the hair!
  const mx = 31.5, my = 22.5, mr = 15.5;
  for (let y = 6; y <= 44; y++) {
    for (let x = 10; x <= 53; x++) {
      const d = Math.hypot(x - mx, y - my);
      if (d <= mr + 4.5 && d > mr) {
        const ht = 1 - (d - mr) / 4.5;
        if (ht > BAYER2[y & 1][x & 1] * 0.8) {
          g.set(x, y, ht > 0.5 ? C.moonHalo : C.skyLow);
        }
      } else if (d <= mr) {
        let col = C.moonMid;
        if (d > mr - 1.5) col = C.moonEdge;
        else if (x < mx + 3 && y < my + 1 && d < mr - 2.5) col = C.moonBright;
        g.set(x, y, col);
      }
    }
  }
  // Organic asymmetrical 8-bit moon craters (no symmetric '+' artifact)
  const craterPixels = [
    [25, 11], [26, 11], [25, 12], [26, 12], [27, 12],
    [37, 12], [38, 12], [38, 13], [39, 13], [38, 14],
    [20, 18], [21, 18], [20, 19],
    [42, 18], [43, 18], [42, 19], [43, 19],
    [30, 10], [31, 10],
  ];
  for (const [px, py] of craterPixels) {
    if (Math.hypot(px - mx, py - my) <= mr - 1.6) {
      g.set(px, py, C.moonCrater);
    }
  }

  // --- C. Crimson Gothic Clouds sweeping behind the spires ---
  const drawCloud = (x0, y0, w, h, phase) => {
    for (let py = 0; py < h; py++) {
      for (let px = 0; px < w; px++) {
        const u = px / Math.max(1, w - 1);
        const env = Math.sin(u * Math.PI) * h;
        const puff = Math.sin(u * Math.PI * 3 + phase) * 1.3;
        if (h - py <= env + puff) {
          const x = x0 + px, y = y0 + py;
          if (py <= 1) g.set(x, y, C.cloudHi);
          else if (py <= 3) g.set(x, y, ditherPick(x, y, 0.5, C.cloudMid, C.cloudHi));
          else g.set(x, y, C.cloudDark);
        }
      }
    }
  };
  drawCloud(6, 32, 17, 6, 0.2);
  drawCloud(41, 31, 17, 7, 1.4);

  // --- D. Gothic Cathedral Spires & Glowing Lancet Windows framing both sides ---
  const drawSpire = (cx, baseY, tipY, halfBase, withWindow) => {
    // Tall pointed spire roof
    for (let y = tipY; y <= baseY; y++) {
      const t = (y - tipY) / Math.max(1, baseY - tipY);
      const hw = Math.floor((t * t * 0.45 + t * 0.55) * halfBase);
      for (let x = cx - hw; x <= cx + hw; x++) {
        let col = C.spireDark;
        if (cx < 32 && x === cx + hw && hw > 0) col = C.spireRim;
        if (cx > 32 && x === cx - hw && hw > 0) col = C.spireRim;
        g.set(x, y, col);
      }
    }
    // Gothic cross finial at spire apex
    g.set(cx, tipY - 1, C.spireDark);
    g.set(cx, tipY - 2, C.spireDark);
    g.set(cx - 1, tipY - 1, C.spireDark);
    g.set(cx + 1, tipY - 1, C.spireDark);

    // Stone tower shaft
    for (let y = baseY; y < 60; y++) {
      for (let x = cx - halfBase; x <= cx + halfBase; x++) {
        let col = C.spireDark;
        if ((cx < 32 && x === cx + halfBase) || (cx > 32 && x === cx - halfBase)) col = C.spireMid;
        g.set(x, y, col);
      }
    }
    // Glowing gothic arched stained-glass window
    if (withWindow) {
      g.set(cx, baseY + 2, C.spireWindowHi);
      g.set(cx, baseY + 3, C.spireWindow);
      g.set(cx, baseY + 4, C.spireWindow);
      g.set(cx, baseY + 5, C.spireWindow);
      g.set(cx, baseY + 6, C.spireWindow);
    }
  };

  // Secondary inner spires (silhouette depth)
  drawSpire(16, 40, 26, 2, false);
  drawSpire(47, 40, 25, 2, false);
  // Hero flanking gothic cathedral spires with crimson lancet windows
  drawSpire(11, 36, 17, 4, true);
  drawSpire(52, 36, 16, 4, true);

  // Subtle gothic wrought-iron fence spires along bottom horizon
  for (let x = 6; x <= 57; x++) {
    for (let y = 48; y < 60; y++) g.set(x, y, C.spireDark);
    if ((x % 3) === 0) {
      g.set(x, 46, C.spireDark);
      g.set(x, 47, C.spireDark);
    }
  }

  // --- E. Crisp 8-Bit Bats Silhouetted Across the Moonlit Sky ---
  // Left bat (wings up, overlapping moon edge for instant contrast!)
  const drawBatUp = (bx, by) => {
    g.set(bx, by, C.outline);
    g.set(bx, by - 1, C.outline);
    g.set(bx - 1, by, C.outline);
    g.set(bx + 1, by, C.outline);
    g.set(bx - 2, by - 1, C.outline);
    g.set(bx + 2, by - 1, C.outline);
    g.set(bx - 3, by - 2, C.outline);
    g.set(bx + 3, by - 2, C.outline);
    g.set(bx - 3, by - 1, C.outline);
    g.set(bx + 3, by - 1, C.outline);
  };
  // Smaller distant bat
  const drawBatSmall = (bx, by) => {
    g.set(bx, by, C.outline);
    g.set(bx - 1, by - 1, C.outline);
    g.set(bx + 1, by - 1, C.outline);
    g.set(bx - 2, by, C.outline);
    g.set(bx + 2, by, C.outline);
  };
  drawBatUp(21, 14);
  drawBatSmall(43, 13);

  // ============================================================================
  // 2. DRAW THE 8-BIT VAMPIRE HEAD & HIGH COLLAR (SHIFTED DOWN FOR MOON HALO!)
  // ============================================================================
  const v = new Canvas(64, 64);

  const fillRect = (x, y, w, h, col) => {
    for (let py = y; py < y + h; py++) {
      for (let px = x; px < x + w; px++) {
        v.set(px, py, col);
      }
    }
  };

  // --- A. Dramatic High Pointed Vampire Cape Collar ---
  for (let i = 0; i < 16; i++) {
    const y = 33 + i;
    const taper = Math.floor(i * 0.22);
    const lx0 = 15 + taper;
    const lx1 = 24;
    const rx0 = 39;
    const rx1 = 48 - taper;
    for (let x = lx0; x <= lx1; x++) {
      let col = C.capeInMid;
      if (x <= lx0 + 1) col = C.capeOutMid;
      else if (x === lx0 + 2) col = C.capeOutHi;
      else if (x >= lx1 - 2) col = C.capeInDark;
      else if (y <= 37 && x === lx0 + 3) col = C.capeInHi;
      v.set(x, y, col);
    }
    for (let x = rx0; x <= rx1; x++) {
      let col = C.capeInMid;
      if (x >= rx1 - 1) col = C.capeOutMid;
      else if (x === rx1 - 2) col = C.capeOutHi;
      else if (x <= rx0 + 2) col = C.capeInDark;
      else if (y <= 37 && x === rx1 - 3) col = C.capeInHi;
      v.set(x, y, col);
    }
  }
  // Crisp upward-swept collar points flanking the ears/cheeks
  v.set(14, 31, C.capeOutHi); v.set(15, 32, C.capeOutHi); v.set(16, 32, C.capeInHi);
  v.set(15, 31, C.capeOutMid); v.set(16, 33, C.capeInHi); v.set(17, 33, C.capeInHi);
  v.set(49, 31, C.capeOutHi); v.set(48, 32, C.capeOutHi); v.set(47, 32, C.capeInHi);
  v.set(48, 31, C.capeOutMid); v.set(47, 33, C.capeInHi); v.set(46, 33, C.capeInHi);
  // Inner velvet collar shadow behind neck
  fillRect(23, 42, 18, 8, C.capeInDark);
  fillRect(26, 43, 12, 6, C.capeOutDark);

  // --- B. Aristocratic Coat Shoulders, Crisp Cravat & Ruby Medallion ---
  for (let y = 48; y < 60; y++) {
    const spread = Math.min(7, Math.floor((y - 48) * 0.75));
    const x0 = Math.max(11, 17 - spread);
    const x1 = Math.min(52, 46 + spread);
    for (let x = x0; x <= x1; x++) {
      let col = C.coatMid;
      if (x <= x0 + 2 || x >= x1 - 2) col = C.capeOutMid;
      if (x <= x0 + 1 || x >= x1 - 1) col = C.capeOutDark;
      else if (x === x0 + 3 || x === x1 - 3) col = C.coatHi;
      v.set(x, y, col);
    }
  }
  // Crimson cape lining peeks on outer shoulders
  fillRect(17, 51, 2, 8, C.capeInDark);
  fillRect(45, 51, 2, 8, C.capeInDark);

  // Crisp white cravat
  for (let y = 48; y < 60; y++) {
    const halfW = Math.max(2, 5 - Math.floor((y - 48) * 0.22));
    for (let x = 32 - halfW; x <= 31 + halfW; x++) {
      let col = C.cravatHi;
      if (x === 32 - halfW || x === 31 + halfW) col = C.cravatShade;
      else if (y > 53 && ((x + y) % 3 === 0)) col = C.cravatMid;
      v.set(x, y, col);
    }
  }
  // Gold & Ruby Medallion at the throat
  fillRect(29, 50, 6, 5, C.goldMid);
  fillRect(30, 49, 4, 1, C.goldHi);
  fillRect(30, 55, 4, 1, C.goldDark);
  v.set(29, 50, C.goldHi); v.set(34, 54, C.goldDark);
  fillRect(30, 51, 4, 3, C.rubyMid);
  fillRect(30, 53, 4, 1, C.rubyDark);
  v.set(30, 51, C.rubyHi);
  v.set(31, 51, C.fangWhite);
  // Gold chains
  v.set(26, 49, C.goldMid); v.set(27, 50, C.goldHi); v.set(28, 51, C.goldDark);
  v.set(37, 49, C.goldMid); v.set(36, 50, C.goldHi); v.set(35, 51, C.goldDark);

  // --- C. Neck ---
  fillRect(29, 45, 6, 4, C.skinShade);
  fillRect(29, 45, 6, 1, C.skinDeep);
  fillRect(30, 46, 4, 2, C.skinMid);

  // --- D. Pointed Vampire Ears ---
  fillRect(19, 34, 3, 4, C.skinShade);
  fillRect(20, 35, 2, 2, C.skinMid);
  v.set(18, 34, C.skinMid); v.set(19, 33, C.skinHi);
  fillRect(42, 34, 3, 4, C.skinShade);
  fillRect(42, 35, 2, 2, C.skinMid);
  v.set(45, 34, C.skinMid); v.set(44, 33, C.skinHi);

  // --- E. Porcelain 8-Bit Vampire Face (x=22..41 = 20px wide, y=27..45 = 19px tall) ---
  fillRect(22, 28, 20, 13, C.skinMid);
  fillRect(23, 41, 18, 2, C.skinMid);
  fillRect(24, 43, 16, 2, C.skinMid);
  fillRect(26, 45, 12, 1, C.skinShade);
  fillRect(28, 46, 8, 1, C.skinShade);

  // Crisp jaw & cheek shading
  fillRect(22, 33, 2, 8, C.skinShade);
  fillRect(40, 33, 2, 8, C.skinShade);
  fillRect(23, 41, 2, 2, C.skinShade);
  fillRect(39, 41, 2, 2, C.skinShade);
  fillRect(24, 43, 2, 2, C.skinShade);
  fillRect(38, 43, 2, 2, C.skinShade);
  fillRect(27, 45, 10, 1, C.skinShade);
  // Subtle forehead & cheekbone porcelain sheen
  fillRect(25, 30, 3, 1, C.skinHi);
  fillRect(36, 30, 3, 1, C.skinHi);
  fillRect(24, 39, 2, 1, C.skinHi);
  fillRect(38, 39, 2, 1, C.skinHi);

  // --- F. Piercing Glowing Ruby Eyes (4x4 expressive pixel eyes!) ---
  // Left eye (x=24..28, y=33..37)
  fillRect(24, 33, 5, 1, C.eyeOutline);
  v.set(23, 33, C.eyeOutline);
  v.set(29, 34, C.eyeOutline);
  fillRect(24, 34, 5, 4, C.eyeMid);
  fillRect(24, 34, 5, 1, C.eyeDark);
  fillRect(25, 37, 3, 1, C.eyeHi);
  fillRect(26, 35, 2, 2, C.eyeDark);
  v.set(25, 35, C.eyeGlint);
  v.set(25, 34, C.eyeGlint);
  v.set(28, 37, C.eyeGlint);

  // Right eye (x=35..39, y=33..37)
  fillRect(35, 33, 5, 1, C.eyeOutline);
  v.set(40, 33, C.eyeOutline);
  v.set(34, 34, C.eyeOutline);
  fillRect(35, 34, 5, 4, C.eyeMid);
  fillRect(35, 34, 5, 1, C.eyeDark);
  fillRect(36, 37, 3, 1, C.eyeHi);
  fillRect(36, 35, 2, 2, C.eyeDark);
  v.set(36, 35, C.eyeGlint);
  v.set(36, 34, C.eyeGlint);
  v.set(39, 37, C.eyeGlint);

  // Soft ruby cheek glow right below the eyes
  v.blend(25, 38, C.cheekGlow); v.blend(26, 38, C.cheekGlow); v.blend(27, 38, C.cheekGlow);
  v.blend(36, 38, C.cheekGlow); v.blend(37, 38, C.cheekGlow); v.blend(38, 38, C.cheekGlow);

  // Minimal 8-bit nose hint
  v.set(31, 38, C.skinShade);
  v.set(32, 38, C.skinShade);

  // --- G. Clean Aristocratic Smirk & Gleaming Twin Ivory Fangs ---
  // Continuous dark crimson mouth line (no detached cheek pixels!)
  fillRect(27, 41, 10, 2, C.mouthDark);
  fillRect(28, 42, 8, 1, C.mouthMid);
  v.set(27, 42, C.skinShade);
  v.set(36, 42, C.skinShade);

  // Left fang tucked cleanly inside the left mouth edge (x=28, y=41..43)
  v.set(28, 41, C.fangWhite);
  v.set(28, 42, C.fangWhite);
  v.set(28, 43, C.fangWhite);
  v.set(29, 41, C.fangShade);

  // Right fang tucked cleanly inside the right mouth edge (x=35, y=41..43) + gleaming blood drop
  v.set(34, 41, C.fangShade);
  v.set(35, 41, C.fangWhite);
  v.set(35, 42, C.fangWhite);
  v.set(35, 43, C.fangWhite);
  v.set(35, 44, C.bloodHi);
  v.set(35, 45, C.bloodTip);

  // --- H. Lush Swept Dark Purple-Black Vampire Hair (clean aristocratic silhouette!) ---
  // Crown sits cleanly inside the glowing full moon so the silhouette pops!
  fillRect(22, 22, 20, 6, C.hairMid);
  fillRect(24, 20, 16, 3, C.hairMid);
  fillRect(27, 19, 10, 2, C.hairDark);
  // Dynamic swept vampire hair crests (like Castlevania / VampireSpriteHair!)
  fillRect(28, 17, 4, 2, C.hairMid);
  v.set(29, 16, C.hairDark);
  fillRect(34, 18, 3, 2, C.hairMid);
  v.set(35, 17, C.hairDark);
  v.set(25, 19, C.hairMid);

  // Side crown depth
  fillRect(21, 24, 2, 7, C.hairDark);
  fillRect(41, 24, 2, 7, C.hairDark);
  fillRect(22, 27, 20, 2, C.hairDark);

  // Iconic Center Widow's Peak dipping cleanly onto the pale forehead
  fillRect(29, 28, 6, 2, C.hairMid);
  fillRect(30, 30, 4, 2, C.hairDark);
  fillRect(31, 32, 2, 1, C.hairDark);

  // Swept temple bangs
  fillRect(22, 28, 4, 3, C.hairMid);
  fillRect(22, 31, 2, 2, C.hairDark);
  fillRect(38, 28, 4, 3, C.hairMid);
  fillRect(40, 31, 2, 2, C.hairDark);

  // Windswept side locks tucking cleanly behind the pointed ears
  fillRect(19, 26, 3, 7, C.hairDark);
  fillRect(18, 28, 2, 4, C.hairMid);
  fillRect(20, 38, 2, 4, C.hairDark);
  v.set(21, 42, C.hairDark);

  fillRect(42, 26, 3, 7, C.hairDark);
  fillRect(44, 28, 2, 4, C.hairMid);
  fillRect(42, 38, 2, 4, C.hairDark);
  v.set(42, 42, C.hairDark);

  // Crisp violet 8-bit specular hair sheen (balanced, clean horizontal bands)
  fillRect(25, 23, 5, 1, C.hairHi);
  fillRect(26, 23, 2, 1, C.hairSpec);
  fillRect(34, 23, 5, 1, C.hairHi);
  fillRect(35, 23, 2, 1, C.hairSpec);
  fillRect(29, 21, 5, 1, C.hairHi);
  v.set(31, 21, C.hairSpec);

  // Crisp 1px obsidian outline around the entire vampire head & collar
  v.addOutline(C.outline, 200);

  // Composite vampire over the gothic moonlit cathedral backdrop
  for (let y = 0; y < 64; y++) {
    for (let x = 0; x < 64; x++) {
      const col = v.get(x, y);
      if (col[3] > 0) g.blend(x, y, col);
    }
  }

  return g;
}

// ============================================================================
// 2. MACOS SQUIRCLE COMPOSITOR WITH SLEEK GOTHIC CARVED-IRON BEVEL
// ============================================================================
function squircleSdf(x, y, cx, cy, halfSize, radius) {
  const ax = Math.abs(x - cx);
  const ay = Math.abs(y - cy);
  const inner = halfSize - radius;
  const qx = Math.max(ax - inner, 0);
  const qy = Math.max(ay - inner, 0);
  const n = 2.6;
  const cornerDist = Math.pow(Math.pow(qx, n) + Math.pow(qy, n), 1 / n);
  return (ax > inner && ay > inner) ? (cornerDist - radius) : Math.max(ax - halfSize, ay - halfSize);
}

function renderMacIcon(logicalArt, size) {
  const out = new Canvas(size, size);
  const cx = (size - 1) / 2;
  const cy = (size - 1) / 2;

  const s = size / 1024;
  const halfSize = 416 * s;      // 832px at 1024 (Apple HIG macOS squircle)
  const cornerR = 186 * s;
  const borderOuter = 14 * s;
  const borderBevel = 24 * s;
  const borderInner = 31 * s;
  const aa = Math.max(0.75, 1.1 * s);

  const innerLeft = cx - halfSize;
  const innerTop = cy - halfSize;
  const innerSpan = halfSize * 2;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const dist = squircleSdf(x, y, cx, cy, halfSize, cornerR);

      // Soft Apple HIG outer drop shadow
      const shadowDist = squircleSdf(x, y - 14 * s, cx, cy, halfSize, cornerR);
      if (dist > aa) {
        if (shadowDist < 34 * s) {
          const st = Math.max(0, 1 - Math.max(0, shadowDist) / (34 * s));
          const alpha = Math.round(st * st * 95);
          if (alpha > 0) out.set(x, y, [4, 1, 8, alpha]);
        }
        continue;
      }

      // Razor-sharp nearest-neighbor sample of 52x52 active region (exact 16x at 1024!)
      const lx = Math.max(6, Math.min(57, 6 + Math.floor(((x - innerLeft) / innerSpan) * 52)));
      const ly = Math.max(6, Math.min(57, 6 + Math.floor(((y - innerTop) / innerSpan) * 52)));
      let col = logicalArt.get(lx, ly);

      // Smooth gothic carved-iron squircle rim (continuous top-lit metallic gradient)
      const inset = -dist;
      if (inset < borderInner) {
        const topWeight = Math.max(0, Math.min(1, (cy - y) / (halfSize * 1.45) + 0.5));
        if (inset < borderOuter * 0.55) {
          col = C.outline;
        } else if (inset < borderOuter) {
          col = C.frameDark;
        } else if (inset < borderBevel) {
          const t = (inset - borderOuter) / Math.max(1e-4, borderBevel - borderOuter);
          const outerTone = lerpCol(C.frameMid, C.frameSpec, topWeight);
          const innerTone = lerpCol(C.frameDark, C.frameLight, topWeight);
          col = lerpCol(outerTone, innerTone, t);
        } else {
          col = C.outline;
        }
      }

      if (dist > -aa) {
        const cov = Math.max(0, Math.min(1, (aa - dist) / (2 * aa)));
        col = withAlpha(col, Math.round(col[3] * cov));
      }
      out.set(x, y, col);
    }
  }

  return out;
}

// ============================================================================
// 3. PURE-JS APPLE .ICNS ENCODER (PNG-BASED ICON TYPES FOR MACOS 10.7 -> 15+)
// ============================================================================
function buildIcnsBuffer(pngBySize) {
  // Standard modern macOS ICNS PNG chunk types covering 16px..1024px (@1x and @2x)
  const entries = [
    ['icp4', pngBySize.get(16)],   // 16x16
    ['icp5', pngBySize.get(32)],   // 32x32
    ['ic11', pngBySize.get(32)],   // 16x16@2x
    ['icp6', pngBySize.get(64)],   // 64x64
    ['ic12', pngBySize.get(64)],   // 32x32@2x
    ['ic07', pngBySize.get(128)],  // 128x128
    ['ic13', pngBySize.get(256)],  // 128x128@2x
    ['ic08', pngBySize.get(256)],  // 256x256
    ['ic14', pngBySize.get(512)],  // 256x256@2x
    ['ic09', pngBySize.get(512)],  // 512x512
    ['ic10', pngBySize.get(1024)], // 512x512@2x
  ];

  const chunks = [];
  let totalLen = 8;
  for (const [type, png] of entries) {
    const hdr = Buffer.alloc(8);
    hdr.write(type, 0, 4, 'ascii');
    hdr.writeUInt32BE(8 + png.length, 4);
    chunks.push(hdr, png);
    totalLen += 8 + png.length;
  }

  const fileHdr = Buffer.alloc(8);
  fileHdr.write('icns', 0, 4, 'ascii');
  fileHdr.writeUInt32BE(totalLen, 4);
  return Buffer.concat([fileHdr, ...chunks]);
}

// ============================================================================
// 4. MAIN
// ============================================================================
function main() {
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const art = buildLogicalArt();

  const sizes = [16, 32, 64, 128, 256, 512, 1024];
  const canvases = new Map();
  const pngBySize = new Map();
  for (const sz of sizes) {
    const canvas = renderMacIcon(art, sz);
    canvases.set(sz, canvas);
    pngBySize.set(sz, encodePng(sz, sz, canvas.data));
  }

  const pngPath = path.join(OUT_DIR, 'AppIcon.png');
  fs.writeFileSync(pngPath, pngBySize.get(1024));
  console.log('Wrote:', pngPath);

  const icnsPath = path.join(OUT_DIR, 'AppIcon.icns');
  fs.writeFileSync(icnsPath, buildIcnsBuffer(pngBySize));
  console.log('Wrote:', icnsPath);

  // Verify the generated .icns with macOS sips if available
  try {
    const info = execFileSync('sips', ['-g', 'pixelWidth', '-g', 'pixelHeight', icnsPath], { encoding: 'utf8' });
    console.log('Verified .icns via sips:\n' + info.trim());
  } catch (err) {
    console.warn('sips verification skipped:', err.message);
  }

  // Optional multi-size preview contact sheet
  const previewIdx = process.argv.indexOf('--preview');
  if (previewIdx !== -1 && process.argv[previewIdx + 1]) {
    const previewPath = process.argv[previewIdx + 1];
    const sheet = new Canvas(880, 580);
    // Dark macOS Dock/Desktop on left, Light Finder on right
    sheet.rect(0, 0, 560, 580, hex('#16121d'));
    sheet.rect(560, 0, 320, 580, hex('#e8eaed'));
    // Simulated translucent macOS Dock pill at bottom-right
    sheet.rect(576, 440, 288, 120, hex('#1e1a26'));

    const blit = (src, dx, dy) => {
      for (let y = 0; y < src.h; y++) {
        for (let x = 0; x < src.w; x++) {
          sheet.blend(dx + x, dy + y, src.get(x, y));
        }
      }
    };
    blit(canvases.get(512), 24, 34);
    blit(canvases.get(256), 592, 24);
    blit(canvases.get(128), 584, 296);
    blit(canvases.get(64), 732, 328);
    blit(canvases.get(32), 812, 344);
    blit(canvases.get(64), 608, 468);
    blit(canvases.get(64), 700, 468);
    blit(canvases.get(32), 792, 484);

    fs.mkdirSync(path.dirname(previewPath), { recursive: true });
    fs.writeFileSync(previewPath, encodePng(sheet.w, sheet.h, sheet.data));
    console.log('Wrote preview:', previewPath);
  }
}

main();
