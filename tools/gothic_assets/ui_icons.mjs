// Crimson Campus — Gothic Bloody UI Icons (32x32)

import {
  Canvas,
  PAL,
  drawHeart,
  hex,
  lerpCol,
  shade,
  withAlpha,
} from './canvas_utils.mjs';

// ============================================================================
// 3. GOTHIC BLOODY UI ICONS (32x32)
// ============================================================================
export function genUiIcons() {
  const icons = {
    blood(c) {
      // Glossy crimson blood droplet with ornate dark iron teardrop rim
      for (let y = 3; y < 29; y++) {
        const t = (y - 3) / 26;
        const halfW = t < 0.65 ? Math.pow(t / 0.65, 1.15) * 9.5 : Math.sqrt(Math.max(0, 1 - Math.pow((t - 0.65) / 0.35, 2))) * 9.5;
        for (let x = Math.floor(16 - halfW); x <= Math.ceil(16 + halfW); x++) {
          const nx = (x - 16) / Math.max(1, halfW);
          let col = lerpCol(PAL.driedBlood, PAL.arterial, 0.55 - nx * 0.45 + (1 - t) * 0.2);
          if (nx < -0.25 && nx > -0.65 && t > 0.4 && t < 0.72) col = lerpCol(col, PAL.bone, 0.7);
          c.blend(x, y, col);
        }
      }
      c.bloodDrip(16, 26, 4, 1.2, PAL.arterial);
    },
    heart(c) {
      drawHeart(c, 16, 15, 10.5, PAL.arterial, PAL.scarletGlow, PAL.driedBlood);
      // Black iron thorns wrapped across heart
      c.line(6, 12, 26, 18, PAL.ironDark, 1.2);
      c.line(7, 20, 25, 11, PAL.ironDark, 1.1);
      c.line(11, 13, 9, 9, PAL.silver, 0.7);
      c.line(21, 16, 24, 12, PAL.silver, 0.7);
      c.bloodDrip(16, 23, 6, 1.4, PAL.crimson);
    },
    star(c) {
      // Gothic 4-point crimson vampire star / allure crown
      c.poly([[16, 2], [19, 12], [29, 16], [19, 20], [16, 30], [13, 20], [3, 16], [13, 12]], PAL.crimson);
      c.poly([[16, 6], [18, 13], [25, 16], [18, 19], [16, 26], [14, 19], [7, 16], [14, 13]], PAL.scarletGlow);
      c.ellipse(16, 16, 3.5, 3.5, PAL.bone);
      c.line(8, 8, 24, 24, withAlpha(PAL.goldBright, 200), 0.8);
      c.line(24, 8, 8, 24, withAlpha(PAL.goldBright, 200), 0.8);
    },
    rose(c) {
      // Thorny blood rose
      c.line(16, 16, 16, 29, hex('#1d3d24'), 1.5);
      c.poly([[16, 23], [9, 20], [12, 26]], hex('#295232'));
      c.poly([[16, 25], [23, 22], [20, 27]], hex('#1d3d24'));
      c.ellipse(16, 12, 9, 8, PAL.driedBlood);
      c.ellipse(16, 11, 7, 6, PAL.crimson);
      c.ellipse(15, 10, 4.5, 4, PAL.arterial);
      c.ellipse(16, 10, 2, 2, PAL.scarletGlow);
      c.bloodDrip(21, 16, 7, 1.2, PAL.arterial);
    },
    eye(c) {
      // Hypnotic glowing ruby vampire eye
      c.poly([[2, 16], [9, 8], [16, 6], [23, 8], [30, 16], [23, 24], [16, 26], [9, 24]], PAL.bone);
      c.ellipse(16, 16, 7, 7, PAL.venous);
      c.ellipse(16, 16, 5.5, 5.5, PAL.arterial);
      c.ellipse(16, 16, 2.2, 5.2, PAL.obsidian); // vertical vampire slit pupil
      c.ellipse(13, 13, 1.8, 1.8, PAL.bone);
      c.bloodDrip(10, 22, 6, 1.2, PAL.crimson);
    },
    cape(c) {
      c.poly([[7, 6], [25, 6], [29, 27], [16, 24], [3, 27]], PAL.ironDark);
      c.poly([[9, 9], [23, 9], [25, 25], [16, 22], [7, 25]], PAL.venous);
      c.poly([[5, 4], [12, 9], [8, 12]], PAL.crimson);
      c.poly([[27, 4], [20, 9], [24, 12]], PAL.crimson);
      c.rect(12, 8, 8, 3, PAL.goldBright);
    },
    wings(c) {
      for (const s of [-1, 1]) {
        c.poly([[16, 14], [16 + s * 13, 6], [16 + s * 14, 18], [16 + s * 9, 24], [16 + s * 6, 19], [16 + s * 3, 23]], PAL.ironDark);
        c.poly([[16 + s * 2, 15], [16 + s * 11, 9], [16 + s * 11, 17], [16 + s * 8, 21]], PAL.venous);
      }
      c.ellipse(16, 16, 3.5, 5, PAL.obsidian);
      c.set(15, 14, PAL.arterial); c.set(17, 14, PAL.arterial);
    },
    bat(c) {
      for (const s of [-1, 1]) {
        c.poly([[16, 13], [16 + s * 7, 6], [16 + s * 14, 10], [16 + s * 12, 20], [16 + s * 7, 17], [16 + s * 4, 22]], PAL.ironDark);
        c.poly([[16 + s * 2, 14], [16 + s * 7, 9], [16 + s * 12, 12], [16 + s * 10, 18]], PAL.crimson);
      }
      c.ellipse(16, 15, 4, 5.5, PAL.voidDark);
      c.poly([[13, 10], [14, 5], [15, 10]], PAL.ironDark);
      c.poly([[17, 10], [18, 5], [19, 10]], PAL.ironDark);
      c.rect(14, 13, 2, 2, PAL.scarletGlow);
      c.rect(17, 13, 2, 2, PAL.scarletGlow);
      c.set(15, 17, PAL.bone); c.set(17, 17, PAL.bone);
    },
    sacrifice(c) {
      // Glowing pentagram + dripping crimson dagger
      c.ring(16, 16, 12.5, 1.8, PAL.crimson);
      const pts = [];
      for (let i = 0; i < 5; i++) {
        const a = -Math.PI / 2 + i * (Math.PI * 2 / 5);
        pts.push([16 + Math.cos(a) * 11, 16 + Math.sin(a) * 11]);
      }
      for (let i = 0; i < 5; i++) c.line(pts[i][0], pts[i][1], pts[(i + 2) % 5][0], pts[(i + 2) % 5][1], PAL.arterial, 0.9);
      // Dagger vertical
      c.poly([[16, 3], [19, 17], [16, 26], [13, 17]], PAL.silver);
      c.poly([[16, 17], [19, 17], [16, 26]], PAL.crimson);
      c.rect(10, 9, 12, 3, PAL.goldMid);
      c.rect(14, 4, 4, 6, PAL.goldDark);
      c.bloodDrip(16, 25, 5, 1.2, PAL.arterial);
    },
    boots(c) {
      c.poly([[10, 5], [19, 5], [19, 20], [26, 23], [26, 27], [9, 27]], PAL.ironDark);
      c.rect(11, 7, 7, 12, PAL.ironMid);
      c.rect(10, 5, 9, 3, PAL.crimson);
      c.rect(18, 22, 7, 4, PAL.venous);
    },
    hunter(c) {
      // Van Helsing wide hat + silver cross
      c.ellipse(16, 14, 13, 3.5, PAL.ironDark);
      c.poly([[9, 14], [11, 5], [21, 5], [23, 14]], PAL.slateMid);
      c.rect(10, 11, 12, 2, PAL.crimson);
      c.rect(14, 17, 4, 12, PAL.silver);
      c.rect(10, 20, 12, 3, PAL.silver);
      c.rect(15, 18, 2, 10, PAL.bone);
    },
    wolf(c) {
      // Fierce werewolf silhouette with glowing eyes & blood fangs
      c.poly([[7, 24], [6, 12], [9, 4], [13, 11], [19, 11], [23, 4], [26, 12], [25, 24], [16, 28]], PAL.slateMid);
      c.poly([[9, 22], [9, 13], [23, 13], [23, 22], [16, 26]], PAL.ironDark);
      c.rect(10, 15, 4, 2, PAL.goldBright);
      c.rect(18, 15, 4, 2, PAL.goldBright);
      c.poly([[11, 21], [13, 26], [14, 21]], PAL.bone);
      c.poly([[18, 21], [19, 26], [21, 21]], PAL.bone);
      c.bloodDrip(13, 25, 4, 1.1, PAL.arterial);
      c.bloodDrip(19, 25, 4, 1.1, PAL.arterial);
    },
    grimoire(c) {
      // Bloody leather gothic grimoire book
      c.rect(6, 4, 20, 24, PAL.driedBlood);
      c.rect(8, 5, 17, 22, PAL.venous);
      c.rect(6, 4, 4, 24, PAL.ironDark);
      c.rect(9, 7, 14, 18, PAL.obsidian);
      c.rect(10, 8, 12, 16, PAL.driedBlood);
      // Gold clasp & blood cross
      c.rect(24, 13, 3, 6, PAL.goldBright);
      c.rect(15, 10, 2, 12, PAL.goldBright);
      c.rect(12, 13, 8, 2, PAL.goldBright);
      c.bloodDrip(19, 25, 5, 1.1, PAL.arterial);
    },
    sound_on(c) {
      c.poly([[6, 12], [12, 12], [18, 6], [18, 26], [12, 20], [6, 20]], PAL.silver);
      c.line(21, 11, 23, 16, PAL.crimson, 1.2);
      c.line(23, 16, 21, 21, PAL.crimson, 1.2);
      c.line(25, 8, 28, 16, PAL.arterial, 1.2);
      c.line(28, 16, 25, 24, PAL.arterial, 1.2);
    },
    sound_off(c) {
      c.poly([[6, 12], [12, 12], [18, 6], [18, 26], [12, 20], [6, 20]], PAL.ironLight);
      c.line(21, 11, 28, 21, PAL.arterial, 1.4);
      c.line(28, 11, 21, 21, PAL.arterial, 1.4);
    },
    fangs(c) {
      // Dark gothic crimson upper lip arch
      c.poly([[3, 11], [10, 5], [16, 7], [22, 5], [29, 11], [25, 13], [16, 11], [7, 13]], PAL.driedBlood);
      c.poly([[5, 10], [11, 6], [16, 8], [21, 6], [27, 10], [24, 11], [16, 10], [8, 11]], PAL.crimson);
      // Small incisors between the two long canines
      c.rect(13, 11, 2, 3, PAL.bone);
      c.rect(17, 11, 2, 3, shade(PAL.bone, 0.92));
      // Razor-sharp tapering twin ivory vampire canines
      c.poly([[7, 11], [12, 11], [9, 25]], PAL.bone);
      c.line(9, 11, 9, 24, hex('#ffffff'), 0.6);
      c.poly([[20, 11], [25, 11], [23, 25]], PAL.bone);
      c.line(23, 11, 23, 24, hex('#ffffff'), 0.6);
      // Fresh arterial blood drops at the sharp fang tips
      c.set(9, 25, PAL.arterial);
      c.bloodDrip(9, 25, 4, 1.0, PAL.arterial);
      c.set(23, 25, PAL.arterial);
      c.bloodDrip(23, 25, 5, 1.0, PAL.arterial);
    },
    threat(c) {
      // Gothic crimson skull with blazing arterial eye sockets & warning horns
      c.ellipse(16, 13, 10, 9, PAL.bone);
      c.ellipse(16, 12, 8.5, 7, hex('#fff6f2'));
      c.rect(10, 19, 12, 7, PAL.bone);
      c.rect(11, 20, 10, 5, shade(PAL.bone, 0.85));
      // Crown cracks & blood streak
      c.line(16, 4, 18, 9, PAL.driedBlood, 0.9);
      c.bloodDrip(18, 7, 6, 1.0, PAL.crimson);
      // Blazing arterial eye sockets
      c.ellipse(12, 14, 3.2, 3.0, PAL.obsidian);
      c.ellipse(20, 14, 3.2, 3.0, PAL.obsidian);
      c.ellipse(12, 14, 2.0, 1.8, PAL.arterial);
      c.ellipse(20, 14, 2.0, 1.8, PAL.arterial);
      c.set(12, 13, PAL.goldBright);
      c.set(20, 13, PAL.goldBright);
      // Nasal cavity & fanged jaw teeth
      c.poly([[16, 16], [14, 20], [18, 20]], PAL.obsidian);
      for (const tx of [12, 15, 18, 20]) c.rect(tx, 22, 1, 4, PAL.obsidian);
      // Crimson threat spikes flanking skull
      c.poly([[4, 9], [8, 12], [6, 16]], PAL.crimson);
      c.poly([[28, 9], [24, 12], [26, 16]], PAL.crimson);
    },
    prestige(c) {
      // Eternal Rose & Antique-Gold Prestige Crest
      c.ring(16, 16, 12.5, 1.8, PAL.goldMid);
      c.ring(16, 16, 11.2, 0.8, PAL.goldBright);
      // Radiant gold rays
      for (let i = 0; i < 8; i++) {
        const a = (i / 8) * Math.PI * 2;
        c.line(16 + Math.cos(a) * 9, 16 + Math.sin(a) * 9, 16 + Math.cos(a) * 14, 16 + Math.sin(a) * 14, PAL.goldBright, 0.9);
      }
      // Eternal crimson rose at center
      c.ellipse(16, 16, 7.5, 7.2, PAL.driedBlood);
      c.ellipse(16, 15.5, 5.8, 5.5, PAL.crimson);
      c.ellipse(15.5, 15, 3.8, 3.5, PAL.arterial);
      c.ellipse(16, 14.5, 1.8, 1.8, PAL.scarletGlow);
      c.set(15, 14, PAL.bone);
    },
    ascend(c) {
      // Ascending gilded vampire wings & crimson ascension pillar
      c.rect(14, 5, 4, 24, PAL.venous);
      c.rect(15, 4, 2, 24, PAL.goldBright);
      // Upward gothic chevron crown
      c.poly([[16, 2], [23, 10], [19, 10], [16, 6], [13, 10], [9, 10]], PAL.goldBright);
      // Spread crimson-gold ascension wings
      for (const s of [-1, 1]) {
        c.poly([
          [16 + s * 2, 17],
          [16 + s * 13, 8],
          [16 + s * 13, 17],
          [16 + s * 9, 23],
          [16 + s * 6, 19],
          [16 + s * 2, 23]
        ], PAL.crimson);
        c.line(16 + s * 2, 17, 16 + s * 13, 8, PAL.goldBright, 1.0);
        c.line(16 + s * 3, 19, 16 + s * 10, 14, PAL.scarletGlow, 0.8);
      }
      c.ellipse(16, 17, 3.2, 3.2, PAL.arterial);
      c.set(16, 16, PAL.bone);
    },
    shield(c) {
      // Gothic dark-iron & gold heater shield with blood drop crest
      const outer = [[6, 5], [16, 3], [26, 5], [25, 18], [16, 29], [7, 18]];
      const inner = [[8, 7], [16, 5], [24, 7], [23, 17], [16, 26], [9, 17]];
      c.poly(outer, PAL.goldMid);
      c.poly(inner, PAL.ironDark);
      c.line(6, 5, 16, 3, PAL.goldBright, 0.9);
      c.line(16, 3, 26, 5, PAL.goldBright, 0.9);
      // Central glowing blood droplet emblem
      c.poly([[16, 9], [20, 16], [16, 22], [12, 16]], PAL.crimson);
      c.ellipse(16, 17, 3.2, 3.6, PAL.arterial);
      c.set(15, 15, PAL.scarletGlow);
      c.set(14, 14, PAL.bone);
    },
    chalice(c) {
      // Ornate antique-gold blood chalice overflowing with arterial crimson
      c.poly([[7, 6], [25, 6], [21, 17], [11, 17]], PAL.goldMid);
      c.poly([[9, 7], [23, 7], [20, 16], [12, 16]], PAL.goldDark);
      c.rect(6, 5, 20, 3, PAL.goldBright);
      // Stem & base
      c.rect(14, 17, 4, 8, PAL.goldMid);
      c.rect(12, 20, 8, 2, PAL.goldBright);
      c.poly([[8, 28], [24, 28], [20, 24], [12, 24]], PAL.goldMid);
      c.rect(8, 27, 16, 2, PAL.goldDark);
      // Overflowing arterial blood & drips
      c.ellipse(16, 7, 8.5, 2.5, PAL.arterial);
      c.ellipse(14, 6.5, 3.5, 1.2, PAL.scarletGlow);
      c.bloodDrip(11, 8, 9, 1.2, PAL.arterial);
      c.bloodDrip(20, 8, 6, 1.1, PAL.crimson);
      // Ruby jewel in chalice center
      c.ellipse(16, 12, 2.2, 2.5, PAL.arterial);
      c.set(15, 11, PAL.bone);
    },
    tithe(c) {
      // Blood Tithe: antique-gold coin/medallion dripping arterial blood
      c.ellipse(16, 14, 10.5, 10.5, PAL.goldDark);
      c.ellipse(16, 14, 9.0, 9.0, PAL.goldMid);
      c.ring(16, 14, 8.5, 1.2, PAL.goldBright);
      c.ellipse(16, 14, 6.5, 6.5, PAL.ironDark);
      // Crimson blood drop stamped in center
      c.poly([[16, 8], [20, 15], [16, 19], [12, 15]], PAL.arterial);
      c.ellipse(16, 15, 2.8, 3.0, PAL.crimson);
      c.set(15, 13, PAL.scarletGlow);
      // Blood tithe streams dripping beneath the gold coin
      c.bloodDrip(12, 23, 6, 1.1, PAL.crimson);
      c.bloodDrip(16, 24, 6, 1.3, PAL.arterial);
      c.bloodDrip(20, 23, 5, 1.0, PAL.crimson);
    },
    cloak(c) {
      // Hooded shadow veil cloak with antique-gold crescent clasp
      c.poly([[16, 3], [24, 8], [28, 27], [16, 25], [4, 27], [8, 8]], PAL.voidDark);
      c.poly([[16, 5], [22, 10], [25, 25], [16, 23], [7, 25], [10, 10]], PAL.slateMid);
      // Deep shadowed hood cavity + subtle crimson inner lining
      c.ellipse(16, 11, 5.2, 5.5, PAL.obsidian);
      c.poly([[11, 16], [21, 16], [20, 24], [12, 24]], PAL.venous);
      // Subtle glowing eyes peering from under the veil
      c.set(14, 11, PAL.scarletGlow);
      c.set(18, 11, PAL.scarletGlow);
      // Gold crescent clasp at throat
      c.ellipse(16, 16, 3.2, 2.6, PAL.goldBright);
      c.ellipse(17, 15.5, 2.2, 2.0, PAL.obsidian);
    },
    adrenaline(c) {
      // Jagged crimson-gold lightning surge striking through a blood aura
      c.ellipse(16, 16, 11, 11, withAlpha(PAL.driedBlood, 195));
      c.ring(16, 16, 11, 1.4, PAL.crimson);
      // High-energy lightning bolt
      c.poly([
        [18, 3], [22, 3], [16, 13], [23, 13], [12, 29], [14, 17], [9, 17]
      ], PAL.arterial);
      c.poly([
        [18, 5], [20, 5], [15, 14], [20, 14], [13, 26], [15, 16], [11, 16]
      ], PAL.goldBright);
      c.line(17, 7, 14, 22, hex('#ffffff'), 0.6);
      c.set(9, 9, PAL.scarletGlow);
      c.set(24, 22, PAL.scarletGlow);
    },
    crown(c) {
      // Vampire Sovereign spiked antique-gold crown with arterial rubies
      c.poly([
        [4, 24], [3, 10], [9, 16], [12, 7], [16, 14], [20, 7], [23, 16], [29, 10], [28, 24]
      ], PAL.goldMid);
      c.poly([
        [5, 23], [5, 12], [9, 17], [12, 9], [16, 15], [20, 9], [23, 17], [27, 12], [27, 23]
      ], PAL.goldBright);
      // Dark iron velvet base band
      c.rect(5, 21, 22, 4, PAL.venous);
      c.rect(4, 24, 24, 3, PAL.goldDark);
      c.rect(5, 24, 22, 1, PAL.goldBright);
      // Three arterial ruby gems
      c.ellipse(16, 22, 2.5, 2.2, PAL.arterial);
      c.set(16, 21, PAL.bone);
      c.ellipse(9, 22, 1.8, 1.8, PAL.crimson);
      c.ellipse(23, 22, 1.8, 1.8, PAL.crimson);
      // Crown tip gems
      c.set(12, 7, PAL.arterial);
      c.set(20, 7, PAL.arterial);
    },
    testament(c) {
      // Crimson Testament: gothic bone-parchment scroll with dripping blood wax seal
      c.rect(7, 6, 18, 20, PAL.bone);
      c.rect(8, 7, 16, 18, hex('#dfd0c4'));
      // Rolled wooden/gold scroll spindles top & bottom
      c.rect(5, 4, 22, 4, PAL.goldMid);
      c.rect(6, 5, 20, 1, PAL.goldBright);
      c.rect(5, 24, 22, 4, PAL.goldDark);
      c.rect(6, 25, 20, 1, PAL.goldMid);
      // Arcane calligraphy lines
      c.rect(10, 10, 12, 1, PAL.ironMid);
      c.rect(10, 13, 10, 1, PAL.ironMid);
      c.rect(10, 16, 8, 1, PAL.ironMid);
      // Crimson wax seal & blood ribbon
      c.ellipse(20, 20, 4.2, 4.2, PAL.crimson);
      c.ellipse(20, 20, 2.6, 2.6, PAL.arterial);
      c.set(19, 19, PAL.scarletGlow);
      c.bloodDrip(20, 23, 5, 1.1, PAL.arterial);
    },
    hourglass(c) {
      // Wrought-iron & antique-gold gothic hourglass with crimson blood sand
      c.rect(7, 3, 18, 3, PAL.goldMid);
      c.rect(8, 4, 16, 1, PAL.goldBright);
      c.rect(7, 26, 18, 3, PAL.goldMid);
      c.rect(8, 27, 16, 1, PAL.goldDark);
      // Side wrought-iron struts
      c.rect(8, 6, 2, 20, PAL.ironLight);
      c.rect(22, 6, 2, 20, PAL.ironLight);
      // Glass bulbs
      c.poly([[10, 6], [22, 6], [17, 16], [15, 16]], hex('#291c33'));
      c.poly([[15, 16], [17, 16], [22, 26], [10, 26]], hex('#291c33'));
      // Upper blood reservoir & dripping thread
      c.poly([[11, 9], [21, 9], [17, 15], [15, 15]], PAL.crimson);
      c.rect(12, 9, 8, 1, PAL.scarletGlow);
      c.rect(15, 15, 2, 8, PAL.arterial);
      // Lower pooled arterial blood mound
      c.poly([[16, 20], [21, 26], [11, 26]], PAL.arterial);
      c.poly([[16, 22], [20, 26], [12, 26]], PAL.crimson);
      // Glass specular glints
      c.line(11, 7, 13, 12, hex('#ffffff', 170), 0.5);
      c.line(11, 24, 13, 19, hex('#ffffff', 140), 0.5);
    }
  };

  for (const [name, fn] of Object.entries(icons)) {
    // Preserve custom 8-frame Ruby Crystal Eternal Rose generated by tools/generate_eternal_rose.mjs
    if (name === 'prestige') continue;
    const c = new Canvas(32, 32);
    fn(c);
    c.addOutline(hex('#0b0410'));
    c.save(`UI/icon_${name}.png`);
  }
}
