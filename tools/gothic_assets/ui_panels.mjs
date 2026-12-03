// Crimson Campus — Blood Vignette Overlay & Gothic UI Panels / Buttons / Slots / Crest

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
// 1. BLOOD VIGNETTE OVERLAY (640x360) — FOR FOLLOWER FRENZY RED SCREEN FX
// ============================================================================
export function genBloodVignette() {
  const W = 640, H = 360;
  const c = new Canvas(W, H);

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      // Normalized distance from screen center (rounded-rect profile keeps wide clear viewport & corners)
      const nx = (x / W - 0.5) * 2;
      const ny = (y / H - 0.5) * 2;
      const rEll = Math.sqrt(nx * nx * 0.95 + ny * ny * 1.05);
      const rBox = Math.max(Math.abs(nx), Math.abs(ny));
      const edge = rBox * 0.72 + rEll * 0.28;

      // Organic gothic smoky blood turbulence
      const n1 = fbm(x * 0.018, y * 0.018, 4, 401);
      const n2 = fbm(x * 0.055, y * 0.055, 3, 733);
      // Organic vein ridges: 1 - abs(2*noise - 1)
      const veinField = Math.pow(1 - Math.abs(n2 * 2 - 1), 4.2);

      // Edge creep threshold: very wide clear center (~88% viewport open) so enemies stay fully visible
      const creep = edge + (n1 - 0.5) * 0.10;
      let alpha = 0;
      if (creep > 0.88) {
        const t = Math.min(1, (creep - 0.88) / 0.22);
        alpha = Math.pow(t, 1.7) * 0.78;
      }

      // Add subtle branching arterial blood veins strictly along outer rim
      if (edge > 0.88) {
        const vt = Math.min(1, (edge - 0.88) / 0.20);
        alpha = Math.min(1, alpha + veinField * vt * 0.45);
      }

      // Very short blood drips kissing the top border only
      const dripWave = fbm(x * 0.065, 1.7, 3, 919);
      const dripLen = 4 + Math.pow(dripWave, 2.4) * 20;
      if (y < dripLen) {
        const dt = 1 - y / dripLen;
        const dripMask = Math.pow(fbm(x * 0.14, y * 0.015, 2, 121), 1.8);
        if (dripMask > 0.42) {
          const da = Math.min(1, (dripMask - 0.42) * 2.0) * Math.pow(dt, 0.7) * 0.42;
          alpha = Math.max(alpha, da);
        }
      }

      if (alpha > 0.01) {
        // Color deepens from vivid arterial crimson near inner rim to dark dried venous black-red at outer corners
        const depth = Math.min(1, Math.max(0, (edge - 0.90) / 0.22));
        let col = lerpCol(hex('#c80e2b'), hex('#320209'), depth * 0.8 + (1 - n1) * 0.25);
        if (veinField > 0.55 && edge > 0.90) col = lerpCol(col, hex('#ff1e42'), 0.40);
        c.set(x, y, withAlpha(col, alpha * 255));
      }
    }
  }

  // Add tiny gothic blood splatters tucked tightly in the 4 corners
  const corners = [
    [12, 10], [30, 14], [W - 12, 10], [W - 30, 14],
    [12, H - 10], [32, H - 14], [W - 12, H - 10], [W - 32, H - 14]
  ];
  for (let i = 0; i < corners.length; i++) {
    const [sx, sy] = corners[i];
    for (let k = 0; k < 10; k++) {
      const a = hash2(i, k, 505) * Math.PI * 2;
      const dist = Math.pow(hash2(k, i, 606), 0.7) * 10;
      const r = 1.0 + hash2(i + k, k, 707) * 2.4;
      const col = lerpCol(PAL.driedBlood, PAL.crimson, hash2(k, k, 808));
      c.ellipse(sx + Math.cos(a) * dist, sy + Math.sin(a) * dist, r, r * (0.7 + hash2(i, k, 909) * 0.6), withAlpha(col, 100), 0.35);
    }
  }

  c.save('UI/blood_vignette.png');
}

// ============================================================================
// 2. GOTHIC UI PANELS, BUTTONS, SLOTS & CREST
// ============================================================================
export function genHudPanels() {
  // 9-slice Gothic Obsidian & Wrought-Iron Panel (96x96)
  {
    const S = 96;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        // Subtle dark crimson gothic damask noise inside
        const d = ((x ^ y) & 7) === 0 ? 1 : 0;
        const n = fbm(x * 0.08, y * 0.08, 3, 101);
        const vig = Math.max(Math.abs(x / S - 0.5), Math.abs(y / S - 0.5)) * 2;
        let col = lerpCol(hex('#130712', 232), hex('#08030a', 246), vig * 0.75 + n * 0.25);
        if (d) col = lerpCol(col, hex('#2e0918', 240), 0.35);
        c.set(x, y, col);
      }
    }
    // Outer obsidian border + wrought iron rim + inner crimson hair-line
    c.rect(0, 0, S, 2, PAL.obsidian);
    c.rect(0, S - 2, S, 2, PAL.obsidian);
    c.rect(0, 0, 2, S, PAL.obsidian);
    c.rect(S - 2, 0, 2, S, PAL.obsidian);

    c.rect(2, 2, S - 4, 2, PAL.ironLight);
    c.rect(2, S - 4, S - 4, 2, PAL.ironDark);
    c.rect(2, 2, 2, S - 4, PAL.ironMid);
    c.rect(S - 4, 2, 2, S - 4, PAL.ironDark);

    c.rect(5, 5, S - 10, 1, withAlpha(PAL.venous, 210));
    c.rect(5, S - 6, S - 10, 1, withAlpha(PAL.driedBlood, 190));
    c.rect(5, 5, 1, S - 10, withAlpha(PAL.venous, 190));
    c.rect(S - 6, 5, 1, S - 10, withAlpha(PAL.driedBlood, 190));

    // Ornate corner gothic iron brackets + crimson ruby rivets
    const drawCorner = (cx, cy, sx, sy) => {
      for (let k = 0; k < 12; k++) {
        c.set(cx + sx * k, cy + sy * 2, PAL.silver);
        c.set(cx + sx * 2, cy + sy * k, PAL.silver);
        c.set(cx + sx * k, cy + sy * 3, PAL.ironMid);
        c.set(cx + sx * 3, cy + sy * k, PAL.ironMid);
      }
      c.rect(cx + (sx > 0 ? 4 : -7), cy + (sy > 0 ? 4 : -7), 4, 4, PAL.crimson);
      c.set(cx + (sx > 0 ? 5 : -6), cy + (sy > 0 ? 5 : -6), PAL.scarletGlow);
    };
    drawCorner(0, 0, 1, 1);
    drawCorner(S - 1, 0, -1, 1);
    drawCorner(0, S - 1, 1, -1);
    drawCorner(S - 1, S - 1, -1, -1);

    // Subtle blood drips & twin gothic vampire fangs along top rim
    c.bloodDrip(22, 4, 9, 1.3, PAL.crimson);
    c.bloodDrip(25, 4, 5, 1.0, PAL.venous);
    c.bloodDrip(S - 24, 4, 11, 1.4, PAL.crimson);
    // Twin razor-sharp ivory vampire canines hanging from upper iron bar
    c.poly([[35, 5], [39, 5], [37, 15]], PAL.bone);
    c.line(37, 5, 37, 15, hex('#ffffff'), 0.5);
    c.poly([[S - 39, 5], [S - 35, 5], [S - 37, 15]], PAL.bone);
    c.line(S - 37, 5, S - 37, 15, hex('#ffffff'), 0.5);
    c.set(37, 15, PAL.arterial);
    c.set(S - 37, 15, PAL.arterial);
    c.save('UI/hud_panel.png');
  }

  // Gothic Ability Slot (64x64)
  {
    const S = 64;
    const c = new Canvas(S, S);
    for (let y = 3; y < S - 3; y++) {
      for (let x = 3; x < S - 3; x++) {
        const d = Math.hypot((x - S / 2) / (S / 2), (y - S / 2) / (S / 2));
        const col = lerpCol(hex('#1c0916', 238), hex('#09030a', 248), Math.min(1, d * 0.9));
        c.set(x, y, col);
      }
    }
    // Bevelled wrought iron border
    c.rect(2, 2, S - 4, 2, PAL.ironLight);
    c.rect(2, S - 4, S - 4, 2, PAL.ironDark);
    c.rect(2, 2, 2, S - 4, PAL.ironMid);
    c.rect(S - 4, 2, 2, S - 4, PAL.ironDark);
    // Inner crimson hairline
    c.rect(5, 5, S - 10, 1, PAL.venous);
    c.rect(5, S - 6, S - 10, 1, PAL.driedBlood);
    c.rect(5, 5, 1, S - 10, PAL.venous);
    c.rect(S - 6, 5, 1, S - 10, PAL.driedBlood);
    // Pointed gothic spikes at 4 midpoints
    c.poly([[S / 2 - 4, 2], [S / 2, 0], [S / 2 + 4, 2]], PAL.silver);
    c.poly([[S / 2 - 4, S - 2], [S / 2, S - 1], [S / 2 + 4, S - 2]], PAL.ironMid);
    c.rect(4, 4, 3, 3, PAL.crimson);
    c.rect(S - 7, 4, 3, 3, PAL.crimson);
    c.rect(4, S - 7, 3, 3, PAL.venous);
    c.rect(S - 7, S - 7, 3, 3, PAL.venous);
    c.addOutline(PAL.obsidian);
    c.save('UI/hud_slot.png');
  }

  // Gothic Buttons (blood, gold, dark) 128x40
  const makeBtn = (name, topCol, botCol, borderCol, accentCol) => {
    const W = 128, H = 40;
    const c = new Canvas(W, H);
    for (let y = 2; y < H - 2; y++) {
      const t = y / H;
      for (let x = 2; x < W - 2; x++) {
        const n = (fbm(x * 0.12, y * 0.12, 2, 33) - 0.5) * 0.12;
        c.set(x, y, lerpCol(topCol, botCol, t + n));
      }
    }
    c.rect(0, 0, W, 2, PAL.obsidian);
    c.rect(0, H - 2, W, 2, PAL.obsidian);
    c.rect(0, 0, 2, H, PAL.obsidian);
    c.rect(W - 2, 0, 2, H, PAL.obsidian);
    c.rect(2, 2, W - 4, 2, borderCol);
    c.rect(2, H - 4, W - 4, 2, shade(borderCol, 0.5));
    c.rect(2, 2, 2, H - 4, shade(borderCol, 0.8));
    c.rect(W - 4, 2, 2, H - 4, shade(borderCol, 0.5));
    // Corner gothic rivets
    c.rect(4, 4, 3, 3, accentCol);
    c.rect(W - 7, 4, 3, 3, accentCol);
    c.rect(4, H - 7, 3, 3, accentCol);
    c.rect(W - 7, H - 7, 3, 3, accentCol);
    c.save(`UI/${name}.png`);
  };
  makeBtn('hud_btn_blood', hex('#8f0d24', 245), hex('#3b0510', 250), PAL.arterial, PAL.scarletGlow);
  makeBtn('hud_btn_blood_hover', hex('#c41230', 250), hex('#590717', 252), PAL.scarletGlow, PAL.bone);
  makeBtn('hud_btn_gold', hex('#8c5b19', 245), hex('#3d2409', 250), PAL.goldBright, PAL.bone);
  makeBtn('hud_btn_gold_hover', hex('#b87c24', 250), hex('#59350e', 252), PAL.bone, PAL.goldBright);
  makeBtn('hud_btn_dark', hex('#24162b', 236), hex('#0e0713', 245), PAL.ironLight, PAL.crimson);
  makeBtn('hud_btn_dark_hover', hex('#3b1a36', 245), hex('#1c0a1d', 250), PAL.crimson, PAL.scarletGlow);

  // Bloody Hover Overlay Frame (96x96, 9-slice transparent center, arterial blood glow + corner splatters + drips)
  {
    const S = 96;
    const c = new Canvas(S, S);
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = Math.min(x, S - 1 - x);
        const dy = Math.min(y, S - 1 - y);
        const dEdge = Math.min(dx, dy);
        if (dEdge < 14) {
          const n = fbm(x * 0.14, y * 0.14, 3, 913);
          const t = 1 - dEdge / 14;
          const a = Math.pow(t, 1.35) * (0.55 + n * 0.45);
          const col = lerpCol(PAL.venous, PAL.arterial, t * 0.8 + n * 0.25);
          c.set(x, y, withAlpha(col, a * 235));
        }
      }
    }
    // Crisp glowing crimson rim
    c.rect(0, 0, S, 2, PAL.arterial);
    c.rect(0, S - 2, S, 2, PAL.crimson);
    c.rect(0, 0, 2, S, PAL.arterial);
    c.rect(S - 2, 0, 2, S, PAL.crimson);
    c.rect(2, 2, S - 4, 1, withAlpha(PAL.scarletGlow, 210));
    // Bloody splatters & hanging drips along top & bottom edges
    c.bloodDrip(16, 2, 13, 1.5, PAL.arterial);
    c.bloodDrip(20, 2, 7, 1.1, PAL.crimson);
    c.bloodDrip(S - 18, 2, 15, 1.6, PAL.arterial);
    c.bloodDrip(S - 23, 2, 8, 1.1, PAL.venous);
    c.bloodDrip(S / 2 - 4, 2, 10, 1.2, PAL.crimson);
    // Corner blood beads
    for (const [cx, cy] of [[6, 6], [S - 7, 6], [6, S - 7], [S - 7, S - 7]]) {
      c.ellipse(cx, cy, 4.5, 4.5, withAlpha(PAL.arterial, 200), 0.4);
      c.set(cx - 1, cy - 1, PAL.scarletGlow);
    }
    c.save('UI/hud_hover_blood.png');
  }

  // Gothic Vampire Crest (160x160) for Death Overlay & Grimoire
  {
    const S = 160;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    // Crimson blood halo behind crest
    c.ellipse(cx, cy, 62, 62, withAlpha(PAL.driedBlood, 150), 0.7);
    c.ring(cx, cy, 56, 3, PAL.venous);
    c.ring(cx, cy, 48, 1.5, PAL.ironLight);
    // Spread gothic bat wings
    for (const side of [-1, 1]) {
      const wing = [
        [cx + side * 8, cy + 4],
        [cx + side * 38, cy - 30],
        [cx + side * 72, cy - 18],
        [cx + side * 56, cy + 2],
        [cx + side * 64, cy + 20],
        [cx + side * 42, cy + 16],
        [cx + side * 36, cy + 32],
        [cx + side * 20, cy + 18],
        [cx + side * 8, cy + 22]
      ];
      c.poly(wing, PAL.ironDark);
      const inner = wing.map(([wx, wy], i) => i === 0 ? [wx, wy] : [cx + (wx - cx) * 0.85, cy + (wy - cy) * 0.82 + 4]);
      c.poly(inner, PAL.driedBlood);
      c.line(cx + side * 8, cy + 4, cx + side * 70, cy - 18, PAL.ironLight, 1.2);
      c.line(cx + side * 38, cy - 28, cx + side * 42, cy + 16, PAL.ironMid, 1.0);
    }
    // Ornate blood chalice in center
    c.poly([[cx - 22, cy - 28], [cx + 22, cy - 28], [cx + 14, cy + 4], [cx - 14, cy + 4]], PAL.ironMid);
    c.poly([[cx - 18, cy - 24], [cx + 18, cy - 24], [cx + 11, cy + 1], [cx - 11, cy + 1]], PAL.ironDark);
    c.rect(cx - 24, cy - 31, 48, 5, PAL.goldMid);
    c.rect(cx - 5, cy + 4, 10, 26, PAL.goldDark);
    c.poly([[cx - 20, cy + 38], [cx + 20, cy + 38], [cx + 12, cy + 28], [cx - 12, cy + 28]], PAL.goldMid);
    // Overflowing arterial blood inside chalice & dripping down
    c.ellipse(cx, cy - 25, 19, 5, PAL.crimson);
    c.ellipse(cx - 4, cy - 26, 8, 2, PAL.scarletGlow);
    c.bloodDrip(cx - 12, cy - 24, 28, 2.2, PAL.arterial);
    c.bloodDrip(cx + 9, cy - 24, 22, 1.9, PAL.crimson);
    c.bloodDrip(cx, cy + 38, 18, 2.0, PAL.arterial);
    // Center ruby jewel on chalice
    drawHeart(c, cx, cy - 10, 8, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
    // Bold ivory vampire canines framing the upper chalice with dripping blood
    c.poly([[cx - 21, cy - 29], [cx - 11, cy - 29], [cx - 16, cy - 6]], PAL.bone);
    c.poly([[cx - 19, cy - 28], [cx - 15, cy - 28], [cx - 16, cy - 10]], hex('#ffffff'));
    c.poly([[cx + 11, cy - 29], [cx + 21, cy - 29], [cx + 16, cy - 6]], PAL.bone);
    c.poly([[cx + 15, cy - 28], [cx + 19, cy - 28], [cx + 16, cy - 10]], hex('#ffffff'));
    c.bloodDrip(cx - 16, cy - 8, 12, 1.5, PAL.arterial);
    c.bloodDrip(cx + 16, cy - 8, 10, 1.5, PAL.arterial);
    c.addOutline(PAL.obsidian);
    c.save('UI/gothic_crest.png');
  }

  // Ornate Gothic Threat Gauge Frame (220x22)
  {
    const W = 220, H = 22;
    const c = new Canvas(W, H);
    const outline = hex('#0b0410');

    // Recessed translucent dark gothic track interior
    for (let y = 4; y < H - 4; y++) {
      const vt = (y - 4) / (H - 8);
      for (let x = 8; x < W - 8; x++) {
        const edge = Math.min(x - 8, W - 9 - x) / 16;
        const shadeT = Math.min(1, edge);
        const col = lerpCol(hex('#0a030c', 225), hex('#19091a', 190), vt * 0.5 + shadeT * 0.5);
        c.set(x, y, col);
      }
    }

    // Outer wrought-iron & antique gold horizontal rails
    c.rect(7, 1, W - 14, 3, PAL.ironDark);
    c.rect(8, 2, W - 16, 1, PAL.ironLight);
    c.rect(7, H - 4, W - 14, 3, PAL.ironDark);
    c.rect(8, H - 3, W - 16, 1, PAL.ironMid);

    // Antique gold inner trim hairlines
    c.rect(9, 4, W - 18, 1, PAL.goldDark);
    c.rect(9, H - 5, W - 18, 1, PAL.goldDark);
    c.rect(14, 4, W - 28, 1, withAlpha(PAL.goldMid, 180));

    // Left & right pointed gothic wrought-iron & gold endcaps
    c.poly([[1, H / 2], [7, 1], [11, 3], [9, H / 2], [11, H - 3], [7, H - 1]], PAL.ironMid);
    c.poly([[3, H / 2], [7, 3], [9, 5], [7, H / 2], [9, H - 5], [7, H - 3]], PAL.goldMid);
    c.set(5, Math.floor(H / 2), PAL.arterial);
    c.set(6, Math.floor(H / 2), PAL.scarletGlow);

    c.poly([[W - 2, H / 2], [W - 8, 1], [W - 12, 3], [W - 10, H / 2], [W - 12, H - 3], [W - 8, H - 1]], PAL.ironMid);
    c.poly([[W - 4, H / 2], [W - 8, 3], [W - 10, 5], [W - 8, H / 2], [W - 10, H - 5], [W - 8, H - 3]], PAL.goldMid);
    c.set(W - 6, Math.floor(H / 2), PAL.arterial);
    c.set(W - 7, Math.floor(H / 2), PAL.scarletGlow);

    // 4 subtle tier divider ticks & corner crimson rivets
    for (let i = 1; i <= 4; i++) {
      const tx = Math.round(10 + (W - 20) * (i / 5));
      c.rect(tx, 2, 2, 4, PAL.goldBright);
      c.rect(tx, H - 6, 2, 4, PAL.goldMid);
    }
    for (const [rx, ry] of [[11, 2], [W - 13, 2], [11, H - 4], [W - 13, H - 4]]) {
      c.rect(rx, ry, 2, 2, PAL.crimson);
      c.set(rx, ry, PAL.scarletGlow);
    }

    // Center top gothic fang/crown crest accent
    const mx = Math.floor(W / 2);
    c.poly([[mx - 5, 2], [mx, 0], [mx + 5, 2], [mx, 5]], PAL.goldBright);
    c.set(mx, 2, PAL.arterial);

    c.addOutline(outline, 200);
    c.save('UI/threat_bar_frame.png');
  }
}
