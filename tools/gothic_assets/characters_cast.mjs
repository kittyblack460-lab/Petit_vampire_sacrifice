// Crimson Campus — Vampire Lord, Modular Overlays, Bat Dash & Student Archetypes

import {
  Canvas,
  PAL,
  drawHeart,
  hex,
  shade,
  withAlpha,
} from './canvas_utils.mjs';

export function genVampireAndStudents() {
  // Base Vampire Lord (4 directions x 2 walk frames = 8 PNGs, 48x60)
  // Plus modular upgrade overlay layers (hair, eyes, cape, rose, wings)
  for (let dir = 0; dir < 4; dir++) {
    for (let frame = 0; frame < 2; frame++) {
      const c = new Canvas(48, 60);
      const bob = frame === 1 ? -1 : 0;
      // Ground shadow
      c.ellipse(24, 55, 11, 4, hex('#06020a', 135), 0.35);

      // Legs / gothic boots
      const lY = frame === 1 ? 43 : 45;
      const rY = frame === 1 ? 45 : 43;
      c.rect(17, lY, 5, 11, hex('#120c18'));
      c.rect(26, rY, 5, 11, hex('#120c18'));
      c.rect(18, lY + 1, 2, 9, PAL.ironMid);
      c.rect(27, rY + 1, 2, 9, PAL.ironMid);

      // Victorian tailcoat body
      c.poly([[14, 26 + bob], [34, 26 + bob], [37, 46 + bob], [28, 44 + bob], [24, 47 + bob], [20, 44 + bob], [11, 46 + bob]], hex('#1a1024'));
      c.poly([[16, 26 + bob], [32, 26 + bob], [33, 42 + bob], [15, 42 + bob]], hex('#261836'));
      // Crimson lining peek at bottom hem
      c.rect(14, 43 + bob, 20, 2, PAL.driedBlood);

      // Sleeves & pale aristocratic hands
      c.rect(10, 27 + bob, 5, 13, hex('#1a1024'));
      c.rect(33, 27 + bob, 5, 13, hex('#1a1024'));
      c.rect(10, 39 + bob, 5, 4, PAL.paleSkin);
      c.rect(33, 39 + bob, 5, 4, PAL.paleSkin);

      // Ruffled gothic white jabot & crimson cravat (unless facing up)
      if (dir !== 1) {
        c.poly([[20, 26 + bob], [28, 26 + bob], [26, 37 + bob], [22, 37 + bob]], PAL.bone);
        c.rect(23, 28 + bob, 2, 7, PAL.crimson);
      }

      // Pale aristocratic head
      c.ellipse(24, 18 + bob, 9.5, 9.5, PAL.paleSkin);
      // Slight cheekbone shading
      c.rect(15, 22 + bob, 18, 3, hex('#d9c2c9', 110));

      // Base gothic dark swept hair
      c.ellipse(24, 12 + bob, 10.5, 6.5, hex('#120718'));
      c.rect(13, 12 + bob, 3, 10, hex('#120718'));
      c.rect(32, 12 + bob, 3, 10, hex('#120718'));
      c.poly([[17, 11 + bob], [24, 16 + bob], [31, 11 + bob]], hex('#120718')); // widow's peak
      c.line(18, 9 + bob, 28, 9 + bob, PAL.ironLight, 0.8);

      if (dir !== 1) {
        const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
        // Dark brooding eyes
        c.rect(18 + ex, 18 + bob, 4, 3, PAL.obsidian);
        c.rect(26 + ex, 18 + bob, 4, 3, PAL.obsidian);
        c.set(19 + ex, 19 + bob, PAL.crimson);
        c.set(27 + ex, 19 + bob, PAL.crimson);
        // Aristocratic vampire mouth with crisp needle-sharp twin ivory canines
        c.rect(20 + ex, 23 + bob, 8, 2, PAL.driedBlood);
        c.rect(21 + ex, 23 + bob, 6, 1, PAL.obsidian);
        c.set(21 + ex, 24 + bob, hex('#ffffff'));
        c.set(21 + ex, 25 + bob, PAL.bone);
        c.set(26 + ex, 24 + bob, hex('#ffffff'));
        c.set(26 + ex, 25 + bob, PAL.bone);
      } else {
        // Back of head covered by dark hair
        c.ellipse(24, 18 + bob, 10, 9.5, hex('#120718'));
        c.line(18, 12 + bob, 29, 12 + bob, PAL.ironMid, 1.0);
      }

      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_d${dir}_f${frame}.png`);
    }
  }

  // Modular Vampire Upgrade Overlays (48x60)
  for (let frame = 0; frame < 2; frame++) {
    const bob = frame === 1 ? -1 : 0;

    // 1. Dark Gothic Flowing Hair overlay
    {
      const c = new Canvas(48, 60);
      c.poly([[11, 14 + bob], [14, 5 + bob], [24, 3 + bob], [34, 5 + bob], [37, 14 + bob], [34, 25 + bob], [31, 13 + bob], [24, 10 + bob], [17, 13 + bob], [14, 25 + bob]], hex('#12051a'));
      c.line(16, 6 + bob, 31, 6 + bob, hex('#7b2cbf'), 1.1);
      c.line(21, 4 + bob, 26, 4 + bob, PAL.crimson, 0.9);
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_hair_f${frame}.png`);
    }

    // 2. Flowing Crimson Velvet High-Collar Cape (drawn behind body)
    {
      const c = new Canvas(48, 60);
      const sway = frame === 1 ? 2 : -2;
      c.poly([[11, 21 + bob], [37, 21 + bob], [42 + sway, 49 + bob], [24 + sway * 0.5, 52 + bob], [6 + sway, 49 + bob]], hex('#2b040e'));
      c.poly([[13, 23 + bob], [35, 23 + bob], [38 + sway, 47 + bob], [10 + sway, 47 + bob]], PAL.venous);
      // High pointed Dracula collar
      c.poly([[11, 26 + bob], [9, 11 + bob], [18, 22 + bob]], PAL.crimson);
      c.poly([[37, 26 + bob], [39, 11 + bob], [30, 22 + bob]], PAL.crimson);
      c.line(9, 11 + bob, 11, 26 + bob, PAL.goldMid, 0.9);
      c.line(39, 11 + bob, 37, 26 + bob, PAL.goldMid, 0.9);
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_cape_f${frame}.png`);
    }

    // 3. Animated Gothic Bat Wings (drawn behind cape/body)
    {
      const c = new Canvas(48, 60);
      const flap = frame === 1 ? -4 : 3;
      for (const s of [-1, 1]) {
        c.poly([
          [24 + s * 7, 29 + bob],
          [24 + s * 17, 16 + flap + bob],
          [24 + s * 23, 24 + flap + bob],
          [24 + s * 21, 36 + flap * 0.4 + bob],
          [24 + s * 15, 32 + bob],
          [24 + s * 11, 37 + bob],
          [24 + s * 7, 34 + bob]
        ], hex('#210514'));
        c.poly([
          [24 + s * 9, 30 + bob],
          [24 + s * 16, 20 + flap + bob],
          [24 + s * 20, 26 + flap + bob],
          [24 + s * 18, 33 + flap * 0.4 + bob]
        ], PAL.venous);
        c.line(24 + s * 7, 29 + bob, 24 + s * 17, 16 + flap + bob, PAL.ironLight, 1.0);
      }
      c.addOutline(PAL.obsidian);
      c.save(`Characters/vamp_mod_wings_f${frame}.png`);
    }

    // 4. Enchanted Blood Rose & Gold Medallion (front chest)
    {
      const c = new Canvas(48, 60);
      c.ellipse(24, 29 + bob, 3.5, 3.5, PAL.goldBright);
      c.ellipse(24, 29 + bob, 2, 2, PAL.arterial);
      c.ellipse(30, 32 + bob, 3.2, 3.2, PAL.crimson);
      c.set(30, 31 + bob, PAL.scarletGlow);
      c.save(`Characters/vamp_mod_rose_f${frame}.png`);
    }

    // 5. Glowing Hypnotic Ruby Eyes overlay (3 front/side dirs)
    for (let dir = 0; dir < 4; dir++) {
      if (dir === 1) continue;
      const c = new Canvas(48, 60);
      const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
      c.ellipse(20 + ex, 19 + bob, 4.5, 3.5, withAlpha(PAL.arterial, 130), 0.7);
      c.ellipse(28 + ex, 19 + bob, 4.5, 3.5, withAlpha(PAL.arterial, 130), 0.7);
      c.rect(18 + ex, 18 + bob, 4, 3, PAL.arterial);
      c.rect(26 + ex, 18 + bob, 4, 3, PAL.arterial);
      c.set(19 + ex, 18 + bob, hex('#ffffff'));
      c.set(27 + ex, 18 + bob, hex('#ffffff'));
      c.save(`Characters/vamp_mod_eyes_d${dir}_f${frame}.png`);
    }

    // 6. Elongated Bloody Vampire Canines overlay ("Sourire & Crocs Irresistibles")
    for (let dir = 0; dir < 4; dir++) {
      if (dir === 1) continue;
      const c = new Canvas(48, 60);
      const ex = dir === 2 ? -2 : (dir === 3 ? 2 : 0);
      // Dark crimson lips + sleek elongated needle canines + glistening blood tips
      c.rect(19 + ex, 23 + bob, 10, 2, PAL.driedBlood);
      c.rect(20 + ex, 23 + bob, 8, 1, PAL.obsidian);
      // Left canine (sharp tapering)
      c.rect(20 + ex, 24 + bob, 2, 1, hex('#ffffff'));
      c.set(21 + ex, 25 + bob, hex('#ffffff'));
      c.set(21 + ex, 26 + bob, PAL.bone);
      c.set(21 + ex, 27 + bob, PAL.arterial);
      c.set(21 + ex, 28 + bob, PAL.crimson);
      // Right canine (sharp tapering)
      c.rect(26 + ex, 24 + bob, 2, 1, hex('#ffffff'));
      c.set(26 + ex, 25 + bob, hex('#ffffff'));
      c.set(26 + ex, 26 + bob, PAL.bone);
      c.set(26 + ex, 27 + bob, PAL.arterial);
      c.set(26 + ex, 28 + bob, PAL.crimson);
      c.save(`Characters/vamp_mod_fangs_d${dir}_f${frame}.png`);
    }
  }

  // Bat Dash Form (48x36, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(48, 36);
    c.ellipse(24, 32, 10, 3, hex('#050209', 100), 0.4);
    const wingY = frame === 0 ? -7 : 7;
    for (const s of [-1, 1]) {
      c.poly([
        [24 + s * 4, 15],
        [24 + s * 15, 11 + wingY],
        [24 + s * 22, 15 + wingY],
        [24 + s * 18, 23 + wingY * 0.4],
        [24 + s * 12, 19 + wingY * 0.2],
        [24 + s * 7, 23],
        [24 + s * 4, 20]
      ], hex('#1c0618'));
      c.poly([
        [24 + s * 6, 16],
        [24 + s * 14, 13 + wingY],
        [24 + s * 19, 16 + wingY],
        [24 + s * 15, 20 + wingY * 0.4]
      ], PAL.crimson);
    }
    c.ellipse(24, 17, 5.5, 7, hex('#160516'));
    c.poly([[20, 12], [20, 5], [23, 11]], hex('#1c0618'));
    c.poly([[28, 12], [28, 5], [25, 11]], hex('#1c0618'));
    c.rect(21, 15, 2, 2, PAL.scarletGlow);
    c.rect(25, 15, 2, 2, PAL.scarletGlow);
    c.set(22, 19, PAL.bone); c.set(25, 19, PAL.bone);
    c.addOutline(PAL.obsidian);
    c.save(`Characters/bat_dash_f${frame}.png`);
  }

  // 6 Dark-Academia Gothic Student Archetypes (idle + charmed x 2 frames = 24 PNGs, 48x60)
  const girlSpecs = [
    { id: 'study', hair: '#3b2016', dress: '#263859', accent: '#d9c698', skin: '#f5ded6', accessory: 'glasses' },
    { id: 'barista', hair: '#6e2212', dress: '#183d2c', accent: '#f0e2d0', skin: '#edd0be', accessory: 'apron' },
    { id: 'artist', hair: '#801b8f', dress: '#471b66', accent: '#d61c42', skin: '#f5ded8', accessory: 'beret' },
    { id: 'goth', hair: '#120b16', dress: '#3b0716', accent: '#d9163c', skin: '#f7eaec', accessory: 'choker' },
    { id: 'cheer', hair: '#d4a637', dress: '#7a0d22', accent: '#f2e8e8', skin: '#f2d3bc', accessory: 'ribbon' },
    { id: 'queen', hair: '#e8d082', dress: '#6b0d3a', accent: '#f0be4a', skin: '#f7e2dc', accessory: 'crown' },
  ];

  for (const g of girlSpecs) {
    const hairC = hex(g.hair), dressC = hex(g.dress), accC = hex(g.accent), skinC = hex(g.skin);
    for (const variant of ['idle', 'charmed', 'back']) {
      const charmed = variant === 'charmed';
      const isBack = variant === 'back';
      for (let frame = 0; frame < 2; frame++) {
        const c = new Canvas(48, 60);
        const bob = frame === 1 ? -1 : 0;
        c.ellipse(24, 55, 10, 3.5, hex('#06020a', 120), 0.35);

        // Flowing back hair
        c.ellipse(24, 24 + bob, 13, 14, shade(hairC, 0.8));

        // Legs & dark stockings/boots
        const lY = frame === 1 ? 44 : 46;
        const rY = frame === 1 ? 46 : 44;
        c.rect(18, lY, 4, 10, skinC);
        c.rect(26, rY, 4, 10, skinC);
        c.rect(18, lY + 5, 4, 5, hex('#1a1020'));
        c.rect(26, rY + 5, 4, 5, hex('#1a1020'));

        // Gothic corset & pleated Victorian skirt
        c.poly([[16, 29 + bob], [32, 29 + bob], [38, 46 + bob], [10, 46 + bob]], dressC);
        c.poly([[17, 29 + bob], [31, 29 + bob], [33, 39 + bob], [15, 39 + bob]], shade(dressC, 1.15));
        // Lace trim / accent bodice
        c.rect(12, 44 + bob, 24, 2, accC);
        if (!isBack) c.poly([[20, 29 + bob], [28, 29 + bob], [26, 37 + bob], [22, 37 + bob]], accC);

        // Arms
        c.rect(12, 30 + bob, 4, 10, skinC);
        c.rect(32, 30 + bob, 4, 10, skinC);
        c.rect(12, 30 + bob, 4, 5, dressC);
        c.rect(32, 30 + bob, 4, 5, dressC);

        // Head & hair
        c.ellipse(24, 19 + bob, 10, 9.5, isBack ? hairC : skinC);
        c.ellipse(24, 13 + bob, 11, 6, hairC);
        c.rect(13, 13 + bob, 3, 12, hairC);
        c.rect(32, 13 + bob, 3, 12, hairC);
        c.line(18, 10 + bob, 29, 10 + bob, shade(hairC, 1.35), 0.9);

        // Archetype gothic accessory
        if (g.accessory === 'crown') {
          c.poly([[16, 10 + bob], [18, 3 + bob], [21, 8 + bob], [24, 2 + bob], [27, 8 + bob], [30, 3 + bob], [32, 10 + bob]], PAL.goldBright);
          c.set(24, 6 + bob, PAL.arterial);
        } else if (g.accessory === 'beret') {
          c.ellipse(22, 9 + bob, 10, 4.5, PAL.crimson);
        } else if (g.accessory === 'choker' && !isBack) {
          c.rect(20, 27 + bob, 8, 2, PAL.obsidian);
          c.set(24, 28 + bob, PAL.arterial);
        } else if (g.accessory === 'ribbon') {
          c.poly([[16, 10 + bob], [11, 7 + bob], [13, 13 + bob]], PAL.crimson);
          c.poly([[32, 10 + bob], [37, 7 + bob], [35, 13 + bob]], PAL.crimson);
        }

        if (!isBack) {
          if (charmed) {
            drawHeart(c, 19, 19 + bob, 3.6, PAL.arterial, hex('#ffffff'), PAL.venous);
            drawHeart(c, 29, 19 + bob, 3.6, PAL.arterial, hex('#ffffff'), PAL.venous);
            c.ellipse(15, 22 + bob, 2.5, 1.3, withAlpha(PAL.scarletGlow, 175));
            c.ellipse(33, 22 + bob, 2.5, 1.3, withAlpha(PAL.scarletGlow, 175));
            c.rect(22, 24 + bob, 4, 1, PAL.crimson);
          } else {
            c.rect(18, 17 + bob, 3, 4, PAL.obsidian);
            c.rect(27, 17 + bob, 3, 4, PAL.obsidian);
            c.set(18, 18 + bob, hex('#ffffff'));
            c.set(27, 18 + bob, hex('#ffffff'));
            if (g.accessory === 'glasses') {
              c.rect(17, 16 + bob, 5, 1, PAL.goldMid);
              c.rect(26, 16 + bob, 5, 1, PAL.goldMid);
              c.rect(22, 18 + bob, 4, 1, PAL.goldMid);
            }
          }
        }

        c.addOutline(PAL.obsidian);
        c.save(`Characters/girl_${g.id}_${variant}_f${frame}.png`);
      }
    }
  }
}
