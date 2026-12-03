// Crimson Campus — Hunters, Werewolves & Expansion Enemy Sprites

import {
  Canvas,
  PAL,
  hex,
  withAlpha,
} from './canvas_utils.mjs';

export function genEnemies() {
  // Gothic Vampire Hunter (Van Helsing / Bloodborne Inquisitor, 48x60, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(48, 60);
    const bob = frame === 1 ? -1 : 0;
    c.ellipse(24, 55, 12, 4, hex('#050208', 145), 0.35);

    const lY = frame === 1 ? 43 : 45;
    const rY = frame === 1 ? 45 : 43;
    c.rect(16, lY, 5, 11, hex('#171414'));
    c.rect(27, rY, 5, 11, hex('#171414'));

    // Tattered leather trenchcoat
    c.poly([[12, 25 + bob], [36, 25 + bob], [39, 47 + bob], [29, 45 + bob], [24, 49 + bob], [19, 45 + bob], [9, 47 + bob]], hex('#242024'));
    c.poly([[15, 26 + bob], [33, 26 + bob], [34, 43 + bob], [14, 43 + bob]], hex('#383238'));
    // Silver hunter bandolier + golden buckle + crimson scarf
    c.line(15, 27 + bob, 32, 41 + bob, PAL.silver, 1.5);
    c.rect(22, 34 + bob, 4, 4, PAL.goldBright);
    c.rect(15, 24 + bob, 18, 4, PAL.venous);

    // Shadowed face with icy glowing inquisitor eyes
    c.rect(17, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(17, 16 + bob, 14, 4, hex('#1a151c', 190)); // shadow under hat brim
    c.rect(19, 19 + bob, 3, 2, hex('#66d9ff'));
    c.rect(26, 19 + bob, 3, 2, hex('#66d9ff'));

    // Wide-brimmed gothic Van Helsing hat
    c.ellipse(24, 15 + bob, 17, 4, hex('#18141c'));
    c.poly([[14, 15 + bob], [16, 4 + bob], [32, 4 + bob], [34, 15 + bob]], hex('#26212b'));
    c.rect(15, 12 + bob, 18, 2, PAL.crimson);

    // Ornate repeating silver crossbow
    c.rect(34, 31 + bob, 11, 4, hex('#5c2e14'));
    c.rect(38, 25 + bob, 3, 15, PAL.silver);
    c.rect(41, 32 + bob, 6, 2, hex('#ffffff'));

    c.addOutline(PAL.obsidian);
    c.save(`Characters/hunter_f${frame}.png`);
  }

  // Hulking Bloody Gothic Werewolf (56x60, 2 frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(56, 60);
    const bob = frame === 1 ? -2 : 0;
    c.ellipse(28, 55, 16, 4.5, hex('#050208', 150), 0.35);

    const furD = hex('#1d1b22'), furM = hex('#332f3d'), furL = hex('#524c61');
    // Shaggy tail
    c.poly([[11, 38 + bob], [3, 30 + bob], [7, 25 + bob], [15, 34 + bob]], furD);
    // Digitigrade legs & blood-stained claws
    const lY = frame === 1 ? 41 : 44;
    const rY = frame === 1 ? 44 : 41;
    c.rect(15, lY, 8, 12, furD);
    c.rect(33, rY, 8, 12, furD);
    c.rect(15, lY + 9, 8, 3, PAL.bone);
    c.rect(33, rY + 9, 8, 3, PAL.bone);
    c.rect(16, lY + 10, 6, 2, PAL.crimson);
    c.rect(34, rY + 10, 6, 2, PAL.crimson);

    // Massive hunched beast torso & spiked mane
    c.ellipse(28, 31 + bob, 16, 14, furD);
    c.ellipse(28, 30 + bob, 12, 11, furM);
    c.ellipse(28, 32 + bob, 7, 8, furL);
    // Blood-streaked chest scars
    c.line(23, 28 + bob, 32, 35 + bob, PAL.crimson, 1.2);
    c.line(25, 26 + bob, 34, 33 + bob, PAL.arterial, 0.8);

    // Huge clawed forearms
    c.poly([[13, 25 + bob], [6, 39 + bob], [12, 43 + bob], [17, 32 + bob]], furD);
    c.poly([[43, 25 + bob], [50, 39 + bob], [44, 43 + bob], [39, 32 + bob]], furD);
    c.rect(6, 41 + bob, 6, 3, PAL.bone);
    c.rect(44, 41 + bob, 6, 3, PAL.bone);
    c.bloodDrip(8, 42 + bob, 5, 1.1, PAL.arterial);
    c.bloodDrip(47, 42 + bob, 5, 1.1, PAL.arterial);

    // Snarling wolf head & pointed ears
    c.ellipse(28, 16 + bob, 12, 9, furD);
    c.ellipse(28, 17 + bob, 9, 7, furM);
    c.poly([[16, 12 + bob], [17, 3 + bob], [23, 10 + bob]], furD);
    c.poly([[40, 12 + bob], [39, 3 + bob], [33, 10 + bob]], furD);
    c.poly([[18, 10 + bob], [18, 6 + bob], [21, 9 + bob]], PAL.venous);
    c.poly([[38, 10 + bob], [38, 6 + bob], [35, 9 + bob]], PAL.venous);
    // Glowing predatory amber-crimson eyes & bloody fanged maw
    c.rect(21, 14 + bob, 4, 2, PAL.goldBright);
    c.rect(31, 14 + bob, 4, 2, PAL.goldBright);
    c.rect(22, 19 + bob, 12, 4, PAL.obsidian);
    c.rect(24, 21 + bob, 8, 2, PAL.arterial);
    c.set(23, 19 + bob, PAL.bone); c.set(25, 19 + bob, PAL.bone);
    c.set(30, 19 + bob, PAL.bone); c.set(32, 19 + bob, PAL.bone);
    c.bloodDrip(28, 22 + bob, 5, 1.0, PAL.crimson);

    c.addOutline(PAL.obsidian);
    c.save(`Characters/werewolf_f${frame}.png`);
  }

  // ============================================================================
  // NEW EXPANSION CHARACTERS (7 PNGs) — #0b0410 Gothic Outlines, Arterial Blood & Antique Gold
  // ============================================================================
  const OUTLINE = hex('#0b0410');

  // 1-2. Alpha Werewolf (64x68, 2 walk/prowl frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(64, 68);
    const bob = frame === 1 ? -2 : 0;
    const furDeep = hex('#14111a'), furDark = hex('#242030'), furMid = hex('#3d384f');
    const maneSilver = hex('#cfc8dc'), maneBright = hex('#ece6f5');

    // Ground shadow
    c.ellipse(32, 63, 20, 5, hex('#050208', 155), 0.35);

    // Massive shaggy silver-tipped wolf tail
    const tailY = frame === 1 ? -2 : 1;
    c.poly([[14, 42 + bob], [2, 32 + bob + tailY], [7, 25 + bob + tailY], [18, 37 + bob]], furDeep);
    c.poly([[6, 31 + bob + tailY], [3, 28 + bob + tailY], [9, 27 + bob + tailY]], maneSilver);

    // Powerful digitigrade hind legs & blood-drenched claws
    const lY = frame === 1 ? 47 : 50;
    const rY = frame === 1 ? 50 : 47;
    c.rect(16, lY, 9, 13, furDeep);
    c.rect(18, lY + 1, 4, 9, furDark);
    c.rect(39, rY, 9, 13, furDeep);
    c.rect(41, rY + 1, 4, 9, furDark);
    c.rect(15, lY + 10, 10, 3, PAL.bone);
    c.rect(39, rY + 10, 10, 3, PAL.bone);
    c.rect(16, lY + 11, 8, 2, PAL.arterial);
    c.rect(40, rY + 11, 8, 2, PAL.arterial);

    // Hulking Alpha beast torso + jagged silver battle-mane
    c.ellipse(32, 35 + bob, 19, 16, furDeep);
    c.ellipse(32, 34 + bob, 15, 13, furDark);
    c.ellipse(32, 36 + bob, 9, 9, furMid);
    // Silver-white spiked shoulder mane
    c.poly([[13, 27 + bob], [9, 18 + bob], [19, 21 + bob], [24, 15 + bob], [32, 20 + bob], [40, 15 + bob], [45, 21 + bob], [55, 18 + bob], [51, 27 + bob]], maneSilver);
    c.poly([[17, 25 + bob], [24, 17 + bob], [32, 22 + bob], [40, 17 + bob], [47, 25 + bob]], maneBright);
    // Glowing arterial blood rune / slash scars across alpha chest
    c.line(24, 30 + bob, 37, 40 + bob, PAL.crimson, 1.5);
    c.line(27, 28 + bob, 40, 38 + bob, PAL.arterial, 1.0);
    c.line(39, 30 + bob, 26, 40 + bob, PAL.venous, 1.1);
    // Broken antique-gold collar shackle around neck/shoulders
    c.rect(22, 24 + bob, 20, 3, PAL.goldDark);
    c.rect(24, 24 + bob, 16, 2, PAL.goldMid);
    c.set(32, 25 + bob, PAL.arterial);

    // Massive clawed forearms with blood drips
    const lArm = frame === 1 ? -2 : 1;
    const rArm = frame === 1 ? 1 : -2;
    c.poly([[14, 27 + bob], [5, 44 + bob + lArm], [13, 49 + bob + lArm], [20, 35 + bob]], furDeep);
    c.poly([[50, 27 + bob], [59, 44 + bob + rArm], [51, 49 + bob + rArm], [44, 35 + bob]], furDeep);
    c.poly([[13, 30 + bob], [8, 42 + bob + lArm], [12, 44 + bob + lArm], [17, 34 + bob]], furMid);
    c.poly([[51, 30 + bob], [56, 42 + bob + rArm], [52, 44 + bob + rArm], [47, 34 + bob]], furMid);
    // Razor claws
    c.rect(5, 47 + bob + lArm, 8, 4, PAL.bone);
    c.rect(51, 47 + bob + rArm, 8, 4, PAL.bone);
    c.bloodDrip(7, 49 + bob + lArm, 7, 1.3, PAL.arterial);
    c.bloodDrip(11, 49 + bob + lArm, 5, 1.0, PAL.crimson);
    c.bloodDrip(55, 49 + bob + rArm, 7, 1.3, PAL.arterial);
    c.bloodDrip(52, 49 + bob + rArm, 5, 1.0, PAL.crimson);

    // Apex snarling wolf head, silver crest & tall battle-notched ears
    c.ellipse(32, 16 + bob, 13, 10, furDeep);
    c.ellipse(32, 17 + bob, 10, 7.5, furDark);
    c.poly([[27, 10 + bob], [32, 5 + bob], [37, 10 + bob]], maneSilver);
    c.poly([[18, 12 + bob], [19, 2 + bob], [26, 9 + bob]], furDeep);
    c.poly([[46, 12 + bob], [45, 2 + bob], [38, 9 + bob]], furDeep);
    c.poly([[20, 10 + bob], [20, 5 + bob], [24, 9 + bob]], PAL.crimson);
    c.poly([[44, 10 + bob], [44, 5 + bob], [40, 9 + bob]], PAL.crimson);
    // Blazing arterial-crimson & gold eyes
    c.ellipse(26, 14 + bob, 3.5, 2.2, withAlpha(PAL.arterial, 160), 0.5);
    c.ellipse(38, 14 + bob, 3.5, 2.2, withAlpha(PAL.arterial, 160), 0.5);
    c.rect(24, 13 + bob, 4, 2, PAL.arterial);
    c.rect(36, 13 + bob, 4, 2, PAL.arterial);
    c.set(25, 13 + bob, PAL.goldBright);
    c.set(37, 13 + bob, PAL.goldBright);
    // Snarling fanged maw dripping blood
    c.rect(24, 19 + bob, 16, 5, PAL.obsidian);
    c.rect(26, 21 + bob, 12, 3, PAL.arterial);
    for (const fx of [25, 28, 35, 38]) {
      c.rect(fx, 19 + bob, 2, 3, PAL.bone);
    }
    c.bloodDrip(32, 23 + bob, 6, 1.2, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save(`Characters/werewolf_alpha_f${frame}.png`);
  }

  // 3. Regular Werewolf Lunge Pose (64x52)
  {
    const c = new Canvas(64, 52);
    const furD = hex('#1d1b22'), furM = hex('#332f3d'), furL = hex('#524c61');
    // Stretched pounce shadow
    c.ellipse(32, 47, 22, 4.5, hex('#050208', 145), 0.35);

    // Streaming bushy tail trailing left
    c.poly([[14, 28], [2, 22], [5, 17], [17, 24]], furD);
    c.poly([[6, 21], [3, 19], [9, 19]], furL);

    // Coiled hind legs kicking off left
    c.poly([[12, 30], [7, 43], [14, 45], [21, 35]], furD);
    c.poly([[20, 32], [18, 44], [25, 45], [28, 34]], furD);
    c.rect(7, 42, 7, 3, PAL.bone);
    c.rect(18, 42, 7, 3, PAL.bone);

    // Horizontal lunging beast torso
    c.ellipse(31, 28, 17, 11, furD);
    c.ellipse(32, 27, 13, 8.5, furM);
    c.ellipse(34, 29, 8, 5.5, furL);
    c.line(25, 25, 35, 31, PAL.crimson, 1.1);

    // Forward-slashing clawed forepaws + scarlet motion arc
    c.poly([[39, 23], [56, 26], [54, 34], [38, 32]], furD);
    c.poly([[37, 31], [54, 38], [50, 44], [34, 37]], furD);
    c.poly([[54, 25], [61, 28], [55, 33]], PAL.bone);
    c.poly([[51, 37], [58, 41], [51, 44]], PAL.bone);
    // Crimson claw-slash streaks
    c.line(54, 21, 61, 32, withAlpha(PAL.arterial, 210), 1.2);
    c.line(51, 33, 59, 44, withAlpha(PAL.crimson, 200), 1.1);

    // Low forward-thrust snarling wolf head, ears pinned back
    c.ellipse(42, 16, 11, 8, furD);
    c.ellipse(43, 17, 8, 6, furM);
    c.poly([[35, 11], [27, 6], [33, 15]], furD);
    c.poly([[41, 10], [34, 5], [39, 14]], furD);
    c.poly([[33, 10], [29, 7], [33, 12]], PAL.venous);
    // Glowing amber eyes & wide snarling maw
    c.rect(43, 13, 4, 2, PAL.goldBright);
    c.set(45, 13, hex('#ffffff'));
    c.poly([[44, 18], [56, 17], [55, 23], [44, 23]], PAL.obsidian);
    c.rect(46, 20, 8, 2, PAL.arterial);
    c.rect(47, 18, 2, 2, PAL.bone);
    c.rect(52, 18, 2, 2, PAL.bone);
    c.bloodDrip(53, 22, 5, 1.0, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save('Characters/werewolf_lunge_f0.png');
  }

  // 4. Alpha Werewolf Apex Lunge Pose (72x56)
  {
    const c = new Canvas(72, 56);
    const furDeep = hex('#14111a'), furDark = hex('#242030'), furMid = hex('#3d384f');
    const maneSilver = hex('#cfc8dc'), maneBright = hex('#ece6f5');

    c.ellipse(36, 51, 26, 5, hex('#050208', 155), 0.35);

    // Streaming silver-tipped alpha tail
    c.poly([[15, 30], [2, 23], [6, 17], [20, 25]], furDeep);
    c.poly([[7, 22], [3, 19], [11, 19]], maneSilver);

    // Coiled massive hind legs
    c.poly([[14, 32], [8, 46], [16, 49], [23, 37]], furDeep);
    c.poly([[23, 35], [20, 48], [28, 49], [31, 37]], furDeep);
    c.rect(8, 46, 8, 3, PAL.bone);
    c.rect(20, 46, 8, 3, PAL.bone);
    c.rect(9, 47, 6, 2, PAL.arterial);
    c.rect(21, 47, 6, 2, PAL.arterial);

    // Stretched muscular torso + bristling silver battle mane
    c.ellipse(35, 30, 19, 12.5, furDeep);
    c.ellipse(36, 29, 15, 9.5, furDark);
    c.ellipse(38, 31, 9, 6.5, furMid);
    c.poly([[20, 23], [17, 14], [28, 17], [34, 11], [41, 17], [46, 23]], maneSilver);
    c.poly([[24, 21], [34, 13], [40, 19]], maneBright);
    // Gold shackle & blood scars
    c.rect(36, 21, 5, 10, PAL.goldMid);
    c.line(27, 27, 40, 34, PAL.arterial, 1.4);

    // Twin forward slashing forearms + blazing crimson slash arcs
    c.poly([[44, 24], [63, 27], [60, 36], [42, 33]], furDeep);
    c.poly([[42, 33], [61, 41], [56, 48], [38, 40]], furDeep);
    c.poly([[60, 26], [69, 29], [61, 35]], PAL.bone);
    c.poly([[57, 40], [66, 44], [57, 48]], PAL.bone);
    c.line(58, 19, 69, 34, withAlpha(PAL.arterial, 230), 1.6);
    c.line(56, 33, 66, 49, withAlpha(PAL.scarletGlow, 220), 1.4);
    c.bloodDrip(63, 33, 6, 1.2, PAL.arterial);

    // Apex roaring wolf head
    c.ellipse(47, 16, 12.5, 9, furDeep);
    c.ellipse(48, 17, 9.5, 6.8, furDark);
    c.poly([[39, 11], [30, 5], [37, 15]], furDeep);
    c.poly([[45, 10], [37, 4], [43, 14]], furDeep);
    c.poly([[37, 10], [32, 6], [36, 13]], PAL.crimson);
    // Glowing scarlet-gold eye
    c.ellipse(49, 13, 3.8, 2.2, withAlpha(PAL.arterial, 170), 0.5);
    c.rect(47, 12, 4, 2, PAL.arterial);
    c.set(49, 12, PAL.goldBright);
    // Roaring bloody fanged jaws
    c.poly([[49, 18], [63, 16], [62, 24], [49, 24]], PAL.obsidian);
    c.rect(51, 20, 10, 3, PAL.arterial);
    c.rect(52, 18, 2, 3, PAL.bone);
    c.rect(58, 17, 2, 3, PAL.bone);
    c.bloodDrip(59, 23, 6, 1.2, PAL.arterial);

    c.addOutline(OUTLINE);
    c.save('Characters/werewolf_alpha_lunge_f0.png');
  }

  // 5-6. Elite Inquisitor Hunter (52x64, 2 walk frames)
  for (let frame = 0; frame < 2; frame++) {
    const c = new Canvas(52, 64);
    const bob = frame === 1 ? -1 : 0;
    const sway = frame === 1 ? 1 : -1;

    c.ellipse(26, 59, 14, 4, hex('#050208', 150), 0.35);

    // Armored inquisitor boots
    const lY = frame === 1 ? 47 : 49;
    const rY = frame === 1 ? 49 : 47;
    c.rect(17, lY, 6, 11, hex('#141016'));
    c.rect(29, rY, 6, 11, hex('#141016'));
    c.rect(18, lY + 2, 4, 2, PAL.goldMid);
    c.rect(30, rY + 2, 4, 2, PAL.goldMid);

    // Billowing crimson-lined obsidian inquisitor greatcoat
    c.poly([[12, 26 + bob], [40, 26 + bob], [44 + sway, 51 + bob], [31, 48 + bob], [26, 53 + bob], [21, 48 + bob], [8 + sway, 51 + bob]], hex('#18131d'));
    c.poly([[15, 27 + bob], [37, 27 + bob], [39 + sway, 48 + bob], [13 + sway, 48 + bob]], hex('#292130'));
    // Crimson inner coat hem & antique gold embroidery
    c.rect(11 + sway, 48 + bob, 30, 2, PAL.crimson);
    c.line(15, 28 + bob, 14, 48 + bob, PAL.goldDark, 1.0);
    c.line(37, 28 + bob, 38, 48 + bob, PAL.goldDark, 1.0);

    // Antique-gold shoulder pauldrons & crimson inquisitor mantle
    c.poly([[10, 25 + bob], [42, 25 + bob], [44, 31 + bob], [8, 31 + bob]], PAL.goldDark);
    c.rect(11, 25 + bob, 30, 3, PAL.goldMid);
    c.rect(13, 25 + bob, 26, 1, PAL.goldBright);
    c.rect(16, 24 + bob, 20, 4, PAL.crimson);

    // Silver bolt bandolier & gilded cross buckle
    c.line(16, 28 + bob, 35, 43 + bob, PAL.silver, 1.6);
    c.rect(23, 35 + bob, 6, 6, PAL.goldMid);
    c.rect(25, 35 + bob, 2, 6, PAL.goldBright);
    c.rect(23, 37 + bob, 6, 2, PAL.goldBright);

    // Shadowed inquisitor face with glowing cyan-white eyes
    c.rect(19, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(19, 16 + bob, 14, 4, hex('#140d1a', 210));
    c.rect(21, 19 + bob, 3, 2, hex('#66e0ff'));
    c.rect(28, 19 + bob, 3, 2, hex('#66e0ff'));
    c.set(22, 19 + bob, hex('#ffffff'));
    c.set(29, 19 + bob, hex('#ffffff'));

    // Ornate wide-brimmed Elite Inquisitor hat + antique gold band & crimson plume
    c.poly([[34, 11 + bob], [44 + sway, 4 + bob], [45 + sway, 10 + bob], [36, 14 + bob]], PAL.crimson);
    c.line(35, 11 + bob, 43 + sway, 6 + bob, PAL.scarletGlow, 0.8);
    c.ellipse(26, 15 + bob, 19, 4.5, hex('#14101a'));
    c.poly([[15, 15 + bob], [17, 4 + bob], [35, 4 + bob], [37, 15 + bob]], hex('#221b2b'));
    c.rect(16, 12 + bob, 20, 3, PAL.crimson);
    c.rect(24, 10 + bob, 4, 5, PAL.goldBright); // gold inquisitor buckle

    // Heavy gilded silver repeating crossbow
    c.rect(36, 32 + bob, 13, 4, hex('#4d2410'));
    c.rect(40, 25 + bob, 3, 18, PAL.silver);
    c.rect(41, 26 + bob, 1, 16, PAL.goldBright);
    c.rect(43, 33 + bob, 7, 2, hex('#ffffff'));
    c.set(49, 33 + bob, hex('#66e0ff'));

    c.addOutline(OUTLINE);
    c.save(`Characters/hunter_elite_f${frame}.png`);
  }

  // 7. Hunter Aiming Combat Pose (52x64)
  {
    const c = new Canvas(52, 64);
    const bob = 2; // braced lower combat stance
    c.ellipse(25, 59, 16, 4.2, hex('#050208', 150), 0.35);

    // Wide braced combat boots
    c.rect(13, 48, 6, 11, hex('#141016'));
    c.rect(31, 48, 6, 11, hex('#141016'));
    c.rect(14, 50, 4, 2, PAL.goldMid);
    c.rect(32, 50, 4, 2, PAL.goldMid);

    // Flared leather trenchcoat leaned forward
    c.poly([[11, 26 + bob], [37, 26 + bob], [40, 50 + bob], [29, 48 + bob], [24, 52 + bob], [19, 48 + bob], [7, 50 + bob]], hex('#1a141f'));
    c.poly([[14, 27 + bob], [35, 27 + bob], [36, 46 + bob], [12, 46 + bob]], hex('#2c2433'));
    c.rect(10, 47 + bob, 28, 2, PAL.crimson);
    c.rect(13, 25 + bob, 22, 4, PAL.crimson);
    c.line(15, 28 + bob, 33, 42 + bob, PAL.silver, 1.5);
    c.rect(22, 35 + bob, 5, 5, PAL.goldBright);

    // Focused shadowed face & blazing cyan targeting eyes
    c.rect(18, 16 + bob, 14, 9, hex('#d9b8a3'));
    c.rect(18, 16 + bob, 14, 4, hex('#140d1a', 210));
    c.ellipse(23, 19 + bob, 3.2, 2.0, hex('#66e0ff', 130), 0.6);
    c.ellipse(29, 19 + bob, 3.2, 2.0, hex('#66e0ff', 130), 0.6);
    c.rect(21, 19 + bob, 3, 2, hex('#99f0ff'));
    c.rect(28, 19 + bob, 3, 2, hex('#99f0ff'));
    c.set(22, 19 + bob, hex('#ffffff'));
    c.set(29, 19 + bob, hex('#ffffff'));

    // Wide-brimmed inquisitor hat tilted forward
    c.ellipse(25, 15 + bob, 18, 4.2, hex('#14101a'));
    c.poly([[15, 15 + bob], [17, 5 + bob], [34, 5 + bob], [36, 15 + bob]], hex('#241d2d'));
    c.rect(16, 12 + bob, 19, 2, PAL.crimson);
    c.rect(24, 10 + bob, 4, 4, PAL.goldBright);

    // Raised aimed gilded silver crossbow with taut bowstring & glowing blessed silver bolt
    c.rect(28, 27 + bob, 16, 4, hex('#5c2e14'));
    c.rect(35, 19 + bob, 3, 20, PAL.silver);
    c.rect(36, 20 + bob, 1, 18, PAL.goldBright);
    c.line(29, 29 + bob, 36, 20 + bob, PAL.silver, 0.7);
    c.line(29, 29 + bob, 36, 38 + bob, PAL.silver, 0.7);
    // Loaded blessed silver bolt + sharp luminous aiming flare at tip
    c.rect(31, 28 + bob, 17, 2, hex('#ffffff'));
    c.ellipse(47, 29 + bob, 4.5, 4.5, hex('#66e0ff', 150), 0.7);
    c.line(47, 23 + bob, 47, 35 + bob, hex('#b8f4ff'), 0.8);
    c.line(42, 29 + bob, 51, 29 + bob, hex('#ffffff'), 0.8);

    c.addOutline(OUTLINE);
    c.save('Characters/hunter_aim_f0.png');
  }
}
