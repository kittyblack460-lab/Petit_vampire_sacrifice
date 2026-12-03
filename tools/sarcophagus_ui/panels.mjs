// 9-slice global UI panels, cards, and sarcophagus menu buttons
// for tools/generate_sarcophagus_ui.mjs.

import { clamp, hex, lerpCol, setPx, hash2 } from './image_utils.mjs';

// ============================================================================
// 1. 9-SLICE GLOBAL UI PANELS & CARDS
// ============================================================================
export function generateHudPanel() {
  // 96x96, 9-slice border 16,16,16,16
  // Carved dark gothic wood/iron stepped coffin frame + recessed dark crimson velvet center
  const w = 96, h = 96;
  const rgba = new Uint8Array(w * h * 4);
  const cObsidian  = hex('#0c090e');
  const cBevelLit  = hex('#544c58');
  const cBevelMid  = hex('#443b46');
  const cWoodBase  = hex('#2b242c');
  const cWoodDark  = hex('#201a22');
  const cGroove    = hex('#151018');
  const cMetalLit  = hex('#787480');
  const cMetalMid  = hex('#56515c');
  const cMetalDark = hex('#322c36');
  const cVelvetHi  = hex('#280a13');
  const cVelvetMid = hex('#22080f');
  const cVelvetLo  = hex('#16050a');
  const cRivHi     = hex('#a2a0aa');
  const cRivMid    = hex('#68646e');

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const isLitSide = (d === dT || d === dL);
      const isCornerOuter = (dL + dT < 2) || (dR + dT < 2) || (dL + dB < 2) || (dR + dB < 2);
      if (isCornerOuter) continue; // crisp 2px beveled coffin outer corner (transparent)

      let col = cObsidian;
      if (d <= 1 || (dL + dT === 2) || (dR + dT === 2) || (dL + dB === 2) || (dR + dB === 2)) {
        col = cObsidian;
      } else if (d === 2 || d === 3) {
        // Outer stone/wood stepped bevel
        col = isLitSide ? (d === 2 ? cBevelLit : cBevelMid) : (d === 2 ? cWoodDark : cWoodBase);
      } else if (d >= 4 && d <= 7) {
        // Carved dark gothic wood/iron frame with subtle grain along straight rails
        const along = (d === dT || d === dB) ? x : y;
        const grain = ((along >> 1) & 1) ? 0 : 1;
        const n = hash2(x >> 1, y >> 1, 77);
        if (d === 4) col = isLitSide ? cBevelMid : cWoodBase;
        else if (d === 7) col = cWoodDark;
        else col = (n > 0.65 || grain) ? cWoodBase : cWoodDark;
      } else if (d === 8 || d === 9) {
        // Deep carved coffin step groove
        col = d === 8 ? cGroove : cObsidian;
      } else if (d === 10 || d === 11) {
        // Inner metallic iron highlight lip
        col = isLitSide ? (d === 10 ? cMetalLit : cMetalMid) : (d === 10 ? cMetalMid : cMetalDark);
      } else if (d === 12 || d === 13) {
        // Crisp inner obsidian outline framing the velvet interior
        col = d === 12 ? cObsidian : cVelvetLo;
      } else if (d === 14 || d === 15) {
        // Recessed crimson velvet inner shadow rim
        col = d === 14 ? cVelvetLo : lerpCol(cVelvetLo, cVelvetMid, 0.55);
      } else {
        // Recessed dark crimson velvet center (16..79) with subtle diamond quilt shading
        // Period 16px divides 64px evenly so center stretches cleanly in Unity 9-slice!
        const lx = (x - 16) % 16;
        const ly = (y - 16) % 16;
        const dx = Math.abs(lx - 7.5);
        const dy = Math.abs(ly - 7.5);
        const manh = dx + dy; // 0 at diamond center, 15 at corner tuft
        if (manh >= 12.5) col = cVelvetLo;
        else if (manh <= 4.5 && lx < 9 && ly < 9) col = cVelvetHi;
        else col = cVelvetMid;
      }
      setPx(rgba, w, h, x, y, col);
    }
  }

  // Carved iron corner plates & 2x2 metallic rivets strictly inside the 16x16 corner slices!
  const cornerCenters = [[6, 6], [w - 7, 6], [6, h - 7], [w - 7, h - 7]];
  for (const [cx, cy] of cornerCenters) {
    for (let dy = -3; dy <= 3; dy++) {
      for (let dx = -3; dx <= 3; dx++) {
        const md = Math.abs(dx) + Math.abs(dy);
        if (md > 4) continue;
        let c = cObsidian;
        if (md <= 1) c = (dx <= 0 && dy <= 0) ? cRivHi : cRivMid;
        else if (md === 2) c = cMetalDark;
        else if (md === 3) c = cObsidian;
        else continue;
        setPx(rgba, w, h, cx + dx, cy + dy, c);
      }
    }
  }

  // Inner corner chamfer brackets at (12..15, 12..15) so inner velvet has crisp coffin octagons
  const inCorners = [[12, 12, 1, 1], [w - 13, 12, -1, 1], [12, h - 13, 1, -1], [w - 13, h - 13, -1, -1]];
  for (const [sx, sy, dirX, dirY] of inCorners) {
    for (let a = 0; a <= 4; a++) {
      for (let b = 0; b <= 4; b++) {
        if (a + b > 4) continue;
        const c = (a + b === 4) ? cObsidian : (a + b <= 2 ? cMetalLit : cMetalDark);
        setPx(rgba, w, h, sx + a * dirX, sy + b * dirY, c);
      }
    }
  }

  return { w, h, rgba };
}

export function generateHudCard(isActive) {
  // 64x48, 9-slice border 10,10,10,10
  const w = 64, h = 48;
  const rgba = new Uint8Array(w * h * 4);
  const cOutline  = hex('#0e0b10');
  const cRimLit   = isActive ? hex('#968c94') : hex('#5a5860');
  const cRimMid   = isActive ? hex('#6c5e6a') : hex('#3e3b44');
  const cRimDark  = isActive ? hex('#443642') : hex('#28242c');
  const cGroove   = hex('#120a10');
  const cInLit    = isActive ? hex('#82182b') : hex('#2b252e');
  const cInDark   = isActive ? hex('#4a0b18') : hex('#12090e');
  const cFillTop  = isActive ? hex('#3a0b17') : hex('#1a0d13');
  const cFillBot  = isActive ? hex('#2c0711') : hex('#13090e');
  const cStudHi   = isActive ? hex('#c0b6be') : hex('#86848e');

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const cMin = Math.min(dL + dT, dR + dT, dL + dB, dR + dB);
      if (cMin === 0) continue; // crisp 1px outer chamfer

      const isLit = (d === dT || d === dL);
      let col = cOutline;
      if (d === 0 || cMin === 1) {
        col = cOutline;
      } else if (d === 1 || d === 2) {
        col = isLit ? (d === 1 ? cRimLit : cRimMid) : (d === 1 ? cRimDark : cRimMid);
      } else if (d === 3) {
        col = cOutline;
      } else if (d === 4) {
        col = cGroove;
      } else if (d === 5 || d === 6) {
        col = isLit ? cInLit : cInDark;
      } else {
        // Smooth velvet/charcoal card interior
        const ty = clamp((y - 7) / (h - 15), 0, 1);
        col = lerpCol(cFillTop, cFillBot, ty);
        if (isActive && ((x + y) % 12 === 0 || (x - y + 64) % 12 === 0)) {
          col = lerpCol(col, cInDark, 0.22); // subtle crimson velvet weave
        }
      }

      // Crisp chamfered corner brackets inside the 10x10 corner slices
      if (d >= 4 && cMin <= 9) {
        if (cMin === 9) col = cOutline;
        else if (cMin === 8) col = cRimDark;
        else if (cMin === 7) col = cStudHi;
        else col = cRimMid;
      }
      setPx(rgba, w, h, x, y, col);
    }
  }
  return { w, h, rgba };
}

// ============================================================================
// 2. 9-SLICE SARCOPHAGUS MENU BUTTONS (64x36, border 10,10,8,8)
// Matches exact riveted silver-frame geometry of SOLO / MULTIPLAYER / SETTINGS / QUIT
// ============================================================================
export function generateSarcophagusButton(pal) {
  const w = 64, h = 36;
  const rgba = new Uint8Array(w * h * 4);
  const cOut      = hex('#0b090d');
  const cFrameTop = hex(pal.frameTop);
  const cFrameMid = hex(pal.frameMid);
  const cFrameBot = hex(pal.frameBot);
  const cRivetHi  = hex(pal.rivetHi);
  const cInHi     = hex(pal.innerHi);
  const cInShad   = hex(pal.innerShad);
  const cFillTop  = hex(pal.fillTop);
  const cFillMid  = hex(pal.fillMid);
  const cFillBot  = hex(pal.fillBot);

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dL = x, dR = w - 1 - x, dT = y, dB = h - 1 - y;
      const d = Math.min(dL, dR, dT, dB);
      const cMin = Math.min(dL + dT, dR + dT, dL + dB, dR + dB);
      if (cMin === 0) continue; // 1px chamfered corner

      let col = cOut;
      if (d === 0 || cMin === 1) {
        col = cOut;
      } else if (d === 1 || d === 2) {
        // Thick metallic outer frame (bright top/left, shaded bottom/right)
        if (d === dT) col = (d === 1) ? cFrameTop : cFrameMid;
        else if (d === dL) col = (d === 1) ? cFrameTop : cFrameMid;
        else if (d === dR) col = (d === 1) ? cFrameBot : cFrameMid;
        else col = (d === 1) ? cFrameBot : lerpCol(cFrameBot, cFrameMid, 0.5);
      } else if (d === 3) {
        // Crisp dark inner groove framing the inner beveled plate
        col = cOut;
      } else {
        // Inside the inner plate (d >= 4)
        // 4 chamfered metallic corner brackets & rivets matching landing_btn_solo_active.png
        if (cMin <= 11) {
          if (cMin === 11) col = cOut;
          else if (cMin === 10) col = cFrameBot;
          else if (cMin === 9) col = cRivetHi;
          else if (cMin === 8) col = cFrameMid;
          else col = cFrameTop;
        } else if (d === 4) {
          col = (d === dT || d === dL) ? cInShad : cOut;
        } else if (d === 5) {
          // Crisp inner highlight bevel rim (matching SOLO's signature crimson/iron inner glow!)
          col = (d === dT || d === dL || d === dR) ? cInHi : lerpCol(cInHi, cFillBot, 0.45);
        } else if (d === 6 && d === dT) {
          col = lerpCol(cInHi, cFillTop, 0.5);
        } else {
          const ty = clamp((y - 6) / (h - 13), 0, 1);
          col = ty < 0.5 ? lerpCol(cFillTop, cFillMid, ty * 2) : lerpCol(cFillMid, cFillBot, (ty - 0.5) * 2);
        }
      }
      setPx(rgba, w, h, x, y, col);
    }
  }
  return { w, h, rgba };
}
