// Crimson Campus — Gothic Combat, Aura, Particle & Ascension FX Sprites

import {
  Canvas,
  PAL,
  drawHeart,
  hash2,
  hex,
  lerpCol,
  smoothstep,
  withAlpha,
} from './canvas_utils.mjs';

export function genFxSprites() {
  // Gothic Charm Aura Ring (192x192)
  {
    const S = 192;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;
    c.ellipse(cx, cy, 88, 88, withAlpha(PAL.crimson, 24), 0.35);
    c.ring(cx, cy, 88, 2.5, withAlpha(PAL.arterial, 170));
    c.ring(cx, cy, 80, 1.2, withAlpha(PAL.scarletGlow, 110));
    for (let i = 0; i < 24; i++) {
      const a = (i / 24) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 81, cy + Math.sin(a) * 81, cx + Math.cos(a) * 87, cy + Math.sin(a) * 87, withAlpha(PAL.arterial, 150), 0.9);
    }
    c.save('FX/charm_aura.png');
  }

  // Blood Orb FX (24x24)
  {
    const c = new Canvas(24, 24);
    c.ellipse(12, 12, 10, 10, withAlpha(PAL.arterial, 85), 0.65);
    c.ellipse(12, 12, 6, 6, PAL.crimson);
    c.ellipse(11, 10, 2.5, 2.5, PAL.scarletGlow);
    c.set(10, 9, hex('#ffffff'));
    c.save('FX/blood_orb.png');
  }

  // Heart Particle FX (24x24)
  {
    const c = new Canvas(24, 24);
    drawHeart(c, 12, 12, 7.5, PAL.arterial, PAL.scarletGlow, PAL.venous);
    c.addOutline(PAL.obsidian);
    c.save('FX/heart_fx.png');
  }

  // Mini Bat Particle FX (24x16)
  {
    const c = new Canvas(24, 16);
    for (const s of [-1, 1]) {
      c.poly([[12, 8], [12 + s * 6, 3], [12 + s * 11, 6], [12 + s * 8, 12], [12 + s * 4, 10]], hex('#1c0618'));
      c.line(12 + s * 2, 8, 12 + s * 9, 6, PAL.crimson, 0.8);
    }
    c.ellipse(12, 8, 2.5, 3, PAL.obsidian);
    c.set(11, 7, PAL.scarletGlow); c.set(13, 7, PAL.scarletGlow);
    c.save('FX/mini_bat.png');
  }

  // Vampire Bite / Twin Bloody Canines FX (64x64) for ritual sacrifice climax
  {
    const c = new Canvas(64, 64);
    c.ellipse(32, 30, 26, 18, withAlpha(PAL.driedBlood, 115), 0.7);
    // Crimson gothic upper arch
    c.poly([[10, 16], [22, 10], [32, 13], [42, 10], [54, 16], [48, 20], [32, 17], [16, 20]], PAL.driedBlood);
    c.poly([[13, 15], [23, 12], [32, 14], [41, 12], [51, 15], [47, 18], [32, 16], [17, 18]], PAL.crimson);
    // Sharp tapering needle-pointed twin canines
    c.poly([[15, 16], [25, 16], [19, 46]], PAL.bone);
    c.poly([[17, 17], [22, 17], [19, 43]], hex('#ffffff'));
    c.poly([[39, 16], [49, 16], [45, 46]], PAL.bone);
    c.poly([[42, 17], [47, 17], [45, 43]], hex('#ffffff'));
    // Fresh arterial blood dripping from the razor tips
    c.bloodDrip(19, 43, 14, 1.8, PAL.arterial);
    c.bloodDrip(45, 43, 16, 1.8, PAL.arterial);
    c.addOutline(PAL.obsidian);
    c.save('FX/fang_bite.png');
  }

  // ============================================================================
  // NEW EXPANSION FX SPRITES (6 PNGs)
  // ============================================================================
  const OUTLINE = hex('#0b0410');

  // 8. Lunge Telegraph Indicator (64x64, smooth Bilinear FX)
  {
    const S = 64;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Soft danger warning crimson fill
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 30) {
          const norm = d / 30;
          const a = (0.08 + Math.pow(norm, 2.2) * 0.36) * (1 - smoothstep(Math.max(0, (d - 27) / 3)));
          c.blend(x, y, withAlpha(PAL.crimson, a * 255));
        }
      }
    }

    // Pulsing double arterial & scarlet danger rings
    c.ring(cx, cy, 29.5, 2.4, withAlpha(PAL.arterial, 235));
    c.ring(cx, cy, 28.8, 1.0, withAlpha(PAL.scarletGlow, 240));
    c.ring(cx, cy, 22, 1.2, withAlpha(PAL.goldBright, 165));

    // 4 cardinal danger spikes & triple slash warning marks in center
    for (let i = 0; i < 4; i++) {
      const a = (i / 4) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 23, cy + Math.sin(a) * 23, cx + Math.cos(a) * 30.5, cy + Math.sin(a) * 30.5, PAL.goldBright, 1.2);
    }
    // Triple predator claw-slash warning chevron across center
    for (const off of [-6, 0, 6]) {
      c.line(cx - 12 + off * 0.4, cy + 10 + off * 0.5, cx + 12 + off * 0.4, cy - 10 + off * 0.5, withAlpha(PAL.arterial, 225), 1.8);
      c.line(cx - 11 + off * 0.4, cy + 9 + off * 0.5, cx + 11 + off * 0.4, cy - 9 + off * 0.5, withAlpha(PAL.goldBright, 185), 0.7);
    }

    c.save('FX/lunge_telegraph.png');
  }

  // 9. Blessed Silver Crossbow Bolt (32x12, crisp Point FX, pointing +X)
  {
    const c = new Canvas(32, 12);
    // Subtle luminous icy-silver holy aura around bolt head
    c.ellipse(25, 6, 6, 4.5, hex('#7ae8ff', 95), 0.75);
    // Crimson & bone fletching feathers at tail
    c.poly([[2, 2], [9, 4], [8, 6], [2, 5]], PAL.crimson);
    c.poly([[2, 10], [9, 8], [8, 6], [2, 7]], PAL.crimson);
    c.line(3, 3, 7, 5, PAL.scarletGlow, 0.6);
    c.line(3, 9, 7, 7, PAL.scarletGlow, 0.6);
    // Dark-iron & silver bolt shaft
    c.rect(5, 5, 18, 2, PAL.silver);
    c.rect(5, 5, 18, 1, hex('#ffffff'));
    c.rect(19, 4, 2, 4, PAL.goldMid); // gilded collar
    // Razor-sharp blessed silver arrowhead
    c.poly([[21, 2], [30, 6], [21, 10], [23, 6]], PAL.silver);
    c.poly([[22, 4], [29, 6], [22, 8]], hex('#ffffff'));
    c.set(29, 6, hex('#b8f4ff'));

    c.addOutline(OUTLINE, 200);
    c.save('FX/silver_bolt.png');
  }

  // 10. Vampiric Blood Shield Dome (72x72, smooth Bilinear FX)
  {
    const S = 72;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Translucent dome energy sheen (hollow center, intensifying toward rim)
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const d = Math.hypot(x - cx, y - cy);
        if (d <= 34.5) {
          const norm = d / 34.5;
          const dome = 0.06 + Math.pow(norm, 2.8) * 0.44;
          const edgeFade = 1 - smoothstep(Math.max(0, (d - 32.5) / 2));
          const col = lerpCol(PAL.crimson, PAL.arterial, norm);
          c.blend(x, y, withAlpha(col, dome * edgeFade * 255));
        }
      }
    }

    // Double luminous crimson & antique-gold protective ward rings
    c.ring(cx, cy, 33.5, 2.6, withAlpha(PAL.arterial, 230));
    c.ring(cx, cy, 32.8, 1.1, withAlpha(PAL.goldBright, 220));
    c.ring(cx, cy, 27.5, 1.2, withAlpha(PAL.scarletGlow, 155));

    // Inscribed gothic antique-gold hexagram ward & 8 cardinal ruby nodes
    const hexPts = [];
    for (let i = 0; i < 6; i++) {
      const a = (i / 6) * Math.PI * 2 - Math.PI / 2;
      hexPts.push([cx + Math.cos(a) * 28, cy + Math.sin(a) * 28]);
    }
    for (let i = 0; i < 6; i++) {
      const a = hexPts[i], b = hexPts[(i + 2) % 6];
      c.line(a[0], a[1], b[0], b[1], withAlpha(PAL.goldMid, 125), 0.9);
    }
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * Math.PI * 2;
      const rx = cx + Math.cos(a) * 30.5;
      const ry = cy + Math.sin(a) * 30.5;
      c.ellipse(rx, ry, 2.6, 2.6, withAlpha(PAL.goldBright, 220), 0.4);
      c.set(rx, ry, hex('#ffffff'));
    }

    c.save('FX/blood_shield.png');
  }

  // 11. Perfect Dodge Radiant Shockwave Ring (96x96, smooth Bilinear FX)
  {
    const S = 96;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = x - cx, dy = y - cy;
        const d = Math.hypot(dx, dy);
        if (d > 46.5) continue;

        // Primary blazing gold-scarlet outer shockwave crest at r=42
        const dOuter = Math.abs(d - 42);
        if (dOuter < 5.5) {
          const t = 1 - dOuter / 5.5;
          const col = lerpCol(PAL.arterial, PAL.goldBright, Math.pow(t, 1.3));
          c.blend(x, y, withAlpha(col, Math.pow(t, 1.4) * 235));
        }
        if (dOuter < 1.8) {
          const t = 1 - dOuter / 1.8;
          c.blend(x, y, withAlpha(hex('#ffffff'), t * 235));
        }

        // Trailing inward arterial crimson wave band
        if (d < 42 && d > 28) {
          const trail = (d - 28) / 14;
          const ang = Math.atan2(dy, dx);
          const streak = 0.72 + 0.28 * Math.sin(ang * 12);
          c.blend(x, y, withAlpha(PAL.crimson, Math.pow(trail, 2.2) * streak * 145));
        }

        // Crisp secondary echo ring at r=31
        const dInner = Math.abs(d - 31);
        if (dInner < 2.2) {
          const t = 1 - dInner / 2.2;
          c.blend(x, y, withAlpha(PAL.goldBright, t * 185));
        }
      }
    }

    // 8 sharp golden-white velocity flare needles around the ring
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * Math.PI * 2;
      c.line(cx + Math.cos(a) * 31, cy + Math.sin(a) * 31, cx + Math.cos(a) * 45.5, cy + Math.sin(a) * 45.5, withAlpha(PAL.goldBright, 225), 1.1);
      c.ellipse(cx + Math.cos(a) * 42, cy + Math.sin(a) * 42, 3.0, 3.0, withAlpha(hex('#ffffff'), 210), 0.6);
    }

    c.save('FX/perfect_dodge_ring.png');
  }

  // 12. Ascension Cathedral Light Beam (64x192, smooth Bilinear FX; base at bottom y=H-1 -> Unity pivot 0.5, 0)
  {
    const W = 64, H = 192;
    const c = new Canvas(W, H);
    const midX = W / 2;

    for (let y = 0; y < H; y++) {
      // vy = 0 at bottom (base on altar), vy = 1 at top (sky)
      const vy = (H - 1 - y) / (H - 1);
      const topFade = Math.pow(1 - vy, 0.85);
      const botSoft = Math.min(1, vy / 0.04); // prevent harsh bottom clip
      const baseFlare = Math.exp(-vy * 9.5);
      const halfW = (W * 0.45) * (1 - vy * 0.28) + baseFlare * 5.0;
      const runeShimmer = 0.85 + 0.15 * Math.sin(vy * 42);

      for (let x = 0; x < W; x++) {
        const dx = Math.abs((x + 0.5) - midX);
        const nx = dx / Math.max(1, halfW);
        if (nx >= 1) continue;

        const core = 1 - nx;
        const core2 = core * core;

        // Vertical golden-scarlet energy filaments spiraling gently upward
        const spiral = Math.sin(vy * 22 + (x - midX) * 0.22) * 0.5 + 0.5;
        const filament = Math.exp(-Math.pow((dx - 10) * 0.28, 2)) * spiral;

        let col;
        if (core > 0.72) col = lerpCol(PAL.goldBright, hex('#fffdf2'), (core - 0.72) / 0.28);
        else if (core > 0.36) col = lerpCol(PAL.arterial, PAL.goldBright, (core - 0.36) / 0.36);
        else col = lerpCol(PAL.venous, PAL.arterial, core / 0.36);

        col = lerpCol(col, PAL.goldBright, filament * 0.42);
        const alpha = Math.min(1, (core2 * 0.86 + core * 0.24 + baseFlare * 0.42 * core + filament * 0.18) * topFade * botSoft * runeShimmer);
        if (alpha > 0.005) c.set(x, y, withAlpha(col, alpha * 255));
      }
    }

    // Rising golden-crimson ascension sparks inside beam
    for (let i = 0; i < 22; i++) {
      const sx = midX + (hash2(i, 11, 808) - 0.5) * 32;
      const sy = 20 + hash2(i, 19, 808) * (H - 36);
      const r = 1.2 + hash2(i, 23, 808) * 2.0;
      c.ellipse(sx, sy, r, r * 1.8, withAlpha(i % 2 === 0 ? PAL.goldBright : PAL.scarletGlow, 210), 0.65);
    }

    c.save('FX/ascension_beam.png');
  }

  // 13. Threat Skull Aura (48x48, smooth Bilinear FX)
  {
    const S = 48;
    const c = new Canvas(S, S);
    const cx = S / 2, cy = S / 2;

    // Swirling dark arterial threat miasma halo
    for (let y = 0; y < S; y++) {
      for (let x = 0; x < S; x++) {
        const dx = x - cx, dy = y - cy;
        const d = Math.hypot(dx, dy);
        if (d >= 23) continue;
        const norm = d / 23;
        const ang = Math.atan2(dy, dx);
        const swirl = 0.7 + 0.3 * Math.sin(ang * 5 + norm * 6);
        const falloff = Math.pow(1 - norm, 1.35) * swirl;
        const col = lerpCol(PAL.arterial, PAL.driedBlood, norm);
        c.blend(x, y, withAlpha(col, falloff * 185));
      }
    }

    // Outer threat sigil ring
    c.ring(cx, cy, 20.5, 1.6, withAlpha(PAL.arterial, 210));
    c.ring(cx, cy, 19.8, 0.8, withAlpha(PAL.scarletGlow, 180));

    // Translucent spectral gothic skull silhouette at center
    c.ellipse(cx, cy - 2, 9.5, 8.5, withAlpha(PAL.bone, 195), 0.25);
    c.rect(cx - 5.5, cy + 4, 11, 6, withAlpha(PAL.bone, 185));
    // Glowing arterial eye sockets & fanged jaw slots
    c.ellipse(cx - 3.5, cy - 1, 2.8, 2.6, withAlpha(PAL.obsidian, 230), 0.2);
    c.ellipse(cx + 3.5, cy - 1, 2.8, 2.6, withAlpha(PAL.obsidian, 230), 0.2);
    c.ellipse(cx - 3.5, cy - 1, 1.6, 1.5, PAL.arterial);
    c.ellipse(cx + 3.5, cy - 1, 1.6, 1.5, PAL.arterial);
    c.set(cx - 3.5, cy - 1.5, PAL.goldBright);
    c.set(cx + 3.5, cy - 1.5, PAL.goldBright);
    c.poly([[cx, cy + 1], [cx - 1.8, cy + 4.5], [cx + 1.8, cy + 4.5]], withAlpha(PAL.obsidian, 215));
    for (const tx of [-3, 0, 3]) c.rect(cx + tx, cy + 6, 1, 4, withAlpha(PAL.obsidian, 210));

    c.save('FX/threat_skull_aura.png');
  }
}
