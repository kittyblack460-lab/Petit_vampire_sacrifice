// Crimson Campus — 5 Pure Liquid Blood Drop Animation Proposals + GIFs
// Zero sparkles, zero stars, zero gothic ornaments — 100% authentic wet liquid blood physics!
// Generates 12-frame 32x32 pixel-art animations + 256x256 individual GIFs + 5-in-1 compare GIF
// + verification contact sheet inside DesignProposals/BloodLiquid/ (keeping BloodCurrency/ intact).

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { writePng, clamp } from './landing_extractor/image_utils.mjs';
import { writeGif } from './gif_encoder.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'DesignProposals/BloodLiquid');
const ARTIFACT_DIR = '/Users/maxime/.gemini/antigravity/brain/71372e89-86e8-42da-9b0c-74b154a85220';

const SIZE = 32;
const FRAME_COUNT = 12;
const BG = [16, 10, 20]; // #100a14 obsidian

// Pure glossy liquid blood palette (matching the game's original crimson blood drop)
const COL_OUTLINE = [13, 4, 16];    // #0d0410 crisp dark outline
const COL_DEEP    = [118, 12, 42];  // #760c2a deep wine shadow
const COL_DARK    = [166, 16, 52];  // #a61034 rich dark blood
const COL_MID     = [225, 29, 72];  // #e11d48 classic crimson blood
const COL_BRIGHT  = [248, 68, 102]; // #f84466 fresh bright crimson
const COL_HI      = [253, 152, 170];// #fd98aa wet pink-red sheen
const COL_SPEC    = [255, 240, 244];// #fff0f4 wet specular highlight

// ============================================================================
// SMOOTH SIGNED-FIELD LIQUID DROPLET RENDERER (PURE PIXEL ART + 1PX OUTLINE)
// ============================================================================

/**
 * Signed distance-like field <= 1.0 inside a classic plump teardrop centered at (cx, cy).
 * topY is the pointed tip, botY is the round belly bottom, maxRx is half-width of belly.
 */
function teardropHalfWidth(y, topY, botY, maxRx) {
  if (y < topY || y > botY) return -1;
  const t = (y - topY) / Math.max(0.001, botY - topY); // 0 at tip -> 1 at bottom
  // Plump organic teardrop profile: smooth concave-to-convex upper neck + round bottom bulb
  if (t < 0.68) {
    const u = t / 0.68;
    // Tip tapers cleanly to 0.5px, swelling smoothly to maxRx
    return maxRx * Math.pow(u, 0.82) * Math.sin(u * Math.PI * 0.5 + 0.08) / Math.sin(Math.PI * 0.5 + 0.08);
  }
  const v = (t - 0.68) / 0.32; // 0 -> 1 bottom hemisphere
  return maxRx * Math.sqrt(Math.max(0, 1 - v * v));
}

function setPx(buf, size, x, y, rgb, a = 255) {
  const ix = Math.round(x), iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= size || iy >= size) return;
  const i = (iy * size + ix) * 4;
  buf[i] = rgb[0]; buf[i + 1] = rgb[1]; buf[i + 2] = rgb[2]; buf[i + 3] = a;
}

function addOutline(buf, size) {
  const copy = new Uint8Array(buf);
  const dirs = [[-1, 0], [1, 0], [0, -1], [0, 1]];
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      if (copy[i + 3] >= 180) continue;
      for (const [dx, dy] of dirs) {
        const nx = x + dx, ny = y + dy;
        if (nx >= 0 && nx < size && ny >= 0 && ny < size && copy[(ny * size + nx) * 4 + 3] >= 180) {
          buf[i] = COL_OUTLINE[0]; buf[i + 1] = COL_OUTLINE[1];
          buf[i + 2] = COL_OUTLINE[2]; buf[i + 3] = 255;
          break;
        }
      }
    }
  }
}

/**
 * Shade a pixel inside a wet crimson liquid shape using normalized local coordinates:
 * nx in [-1..+1] (left..right), ny in [0..1] (top..bottom).
 */
function shadeLiquidBlood(nx, ny, specShiftY = 0, specShiftX = 0, brightBoost = 0) {
  // Wet glossy curved highlight on upper-left belly
  const hx = (nx + 0.42 - specShiftX) / 0.24;
  const hy = (ny - 0.58 - specShiftY) / 0.22;
  const hDist = hx * hx + hy * hy;
  if (hDist < 0.24 && nx < -0.18) return COL_SPEC;
  if (hDist < 0.72 && nx < -0.08) return COL_HI;

  // Secondary tiny specular bead near upper left slope
  const h2x = (nx + 0.30 - specShiftX * 0.7) / 0.16;
  const h2y = (ny - 0.36 - specShiftY * 0.7) / 0.13;
  if (h2x * h2x + h2y * h2y < 0.45) return COL_HI;

  // Deep wine crescent shadow along bottom and right edge
  const shadowScore = ny * 0.75 + nx * 0.55;
  if (shadowScore > 0.92 || ny > 0.88 || (nx > 0.62 && ny > 0.45)) return COL_DEEP;
  if (shadowScore > 0.68 || nx > 0.46) return COL_DARK;

  // Subtle brighter inner liquid glow on left/center
  if (brightBoost > 0.25 && Math.hypot(nx + 0.12, ny - 0.56) < 0.48 * brightBoost) {
    return COL_BRIGHT;
  }
  if (ny < 0.26) return COL_BRIGHT;
  return COL_MID;
}

function drawLiquidDrop(buf, size, cx, topY, botY, maxRx, opts = {}) {
  const {
    waveAmp = 0,
    waveFreq = 0.45,
    wavePhase = 0,
    specShiftY = 0,
    specShiftX = 0,
    brightBoost = 0,
    pinchNeck = 0, // >0 creates a hanging drip neck below botY
    neckLen = 0,
  } = opts;

  for (let y = 0; y < size; y++) {
    const hwBase = teardropHalfWidth(y, topY, botY, maxRx);
    if (hwBase < 0.35) continue;
    const ny = clamp((y - topY) / Math.max(1, botY - topY), 0, 1);
    const waveX = waveAmp * Math.sin(y * waveFreq - wavePhase) * Math.sin(ny * Math.PI);
    const hw = hwBase + waveAmp * 0.35 * Math.cos(y * waveFreq - wavePhase) * Math.sin(ny * Math.PI);

    for (let x = 0; x < size; x++) {
      const dx = (x - (cx + waveX));
      if (Math.abs(dx) > hw) continue;
      const nx = dx / Math.max(0.5, hw);
      const col = shadeLiquidBlood(nx, ny, specShiftY, specShiftX, brightBoost);
      setPx(buf, size, x, y, col, 255);
    }
  }

  // Optional viscous stretching neck pulling down from bottom of drop
  if (pinchNeck > 0.05 && neckLen > 0.5) {
    const startY = Math.floor(botY - 1);
    const endY = Math.ceil(botY + neckLen);
    for (let y = startY; y <= endY; y++) {
      const t = clamp((y - startY) / Math.max(1, endY - startY), 0, 1);
      // Pinches in the middle, swells slightly at top and tip
      const hw = (1.6 - 0.8 * Math.sin(t * Math.PI)) * pinchNeck;
      for (let x = Math.floor(cx - hw - 1); x <= Math.ceil(cx + hw + 1); x++) {
        if (Math.abs(x - cx) <= hw) {
          setPx(buf, size, x, y, x < cx ? COL_MID : COL_DARK, 255);
        }
      }
    }
  }
}

function drawMiniLiquidBead(buf, size, cx, cy, rx, ry) {
  if (rx < 0.4 || ry < 0.4) return;
  for (let y = Math.floor(cy - ry - 1); y <= Math.ceil(cy + ry + 1); y++) {
    for (let x = Math.floor(cx - rx - 1); x <= Math.ceil(cx + rx + 1); x++) {
      const nx = (x - cx) / rx;
      const ny = (y - cy) / ry;
      if (nx * nx + ny * ny <= 1.0) {
        let col = COL_MID;
        if (nx < -0.15 && ny < -0.1) col = COL_SPEC;
        else if (nx < 0.1 && ny < 0.15) col = COL_HI;
        else if (nx > 0.35 || ny > 0.4) col = COL_DEEP;
        setPx(buf, size, x, y, col, 255);
      }
    }
  }
}

// ============================================================================
// 5 PURE LIQUID BLOOD ANIMATION PROPOSALS (12 FRAMES EACH)
// ============================================================================

// 1. Viscous Drip & Fall — Heavy drop swells, stretches a sticky neck, drips a bead downward & rebounds
function animLiquidDripFall(f, total) {
  const p = f / total;
  const buf = new Uint8Array(SIZE * SIZE * 4);

  let topY = 4.0, botY = 22.5, maxRx = 7.4;
  let pinchNeck = 0, neckLen = 0;

  if (p < 0.35) {
    // Phase 1: Drop swells heavy at the bottom, forming a smooth rounded hanging bead
    const t = p / 0.35;
    botY = 22.5 + t * 1.4;
    maxRx = 7.4 + t * 0.45;
    pinchNeck = t * 0.72;
    neckLen = t * 2.0;
    drawMiniLiquidBead(buf, SIZE, 16, botY + neckLen * 0.75, 0.9 + t * 0.9, 1.0 + t * 1.0);
  } else if (p < 0.52) {
    // Phase 2: Viscous thread stretches thin while the rounded bead swells below
    const t = (p - 0.35) / 0.17;
    botY = 23.9 - t * 0.6;
    maxRx = 7.85 - t * 0.35;
    pinchNeck = 0.70 * (1 - t * 0.58);
    neckLen = 2.0 + t * 2.0;
    drawMiniLiquidBead(buf, SIZE, 16, 25.2 + t * 1.8, 1.85, 2.05);
  } else if (p < 0.85) {
    // Phase 3: Bead detaches and falls cleanly; main drop snaps back up with elastic rebound!
    const t = (p - 0.52) / 0.33;
    const snap = Math.sin(t * Math.PI * 2.0) * Math.exp(-t * 2.5);
    topY = 4.0 - snap * 0.9;
    botY = 22.0 + snap * 1.1;
    maxRx = 7.4 - snap * 0.55;
    // Detached crimson droplet accelerating downward
    const dropY = 26.8 + t * t * 5.2;
    const shrink = t > 0.7 ? (1 - (t - 0.7) / 0.3) : 1.0;
    drawMiniLiquidBead(buf, SIZE, 16, dropY, 1.7 * shrink, 2.1 * shrink);
  } else {
    // Phase 4: Calm settle back to ready
    const t = (p - 0.85) / 0.15;
    botY = 22.0 + t * 0.5;
  }

  drawLiquidDrop(buf, SIZE, 16, topY, botY, maxRx, {
    specShiftY: (botY - 22.5) * 0.03,
    pinchNeck,
    neckLen,
  });
  addOutline(buf, SIZE);
  return buf;
}

// 2. Organic Liquid Wobble / Heartbeat — Soft jelly surface-tension squash & stretch
function animLiquidWobble(f, total) {
  const p = f / total;
  const buf = new Uint8Array(SIZE * SIZE * 4);

  // Two-beat organic liquid pulse (volume-conserving squash & stretch)
  const beat1 = Math.exp(-Math.pow((p - 0.18) / 0.09, 2));
  const beat2 = 0.55 * Math.exp(-Math.pow((p - 0.40) / 0.08, 2));
  const rebound = -0.45 * Math.exp(-Math.pow((p - 0.62) / 0.14, 2));
  const squash = clamp(beat1 + beat2 + rebound, -0.5, 1.0);

  // Squash wider & slightly shorter -> stretch taller & narrower (pure fluid elasticity!)
  const maxRx = 7.8 + squash * 1.45;
  const topY = 4.5 + squash * 1.3;
  const botY = 26.5 - squash * 0.55;

  drawLiquidDrop(buf, SIZE, 16, topY, botY, maxRx, {
    specShiftY: squash * 0.05,
    specShiftX: -squash * 0.06,
    brightBoost: Math.max(0, squash) * 0.85,
  });
  addOutline(buf, SIZE);
  return buf;
}

// 3. Living Simmering Blood — Fresh crimson drop with tiny liquid bubbles rising inside & dimpling surface
function animLiquidBubbles(f, total) {
  const p = f / total;
  const buf = new Uint8Array(SIZE * SIZE * 4);

  const gentleBreathe = Math.sin(p * Math.PI * 2);
  const topY = 4.5 - gentleBreathe * 0.35;
  const botY = 26.5 + gentleBreathe * 0.35;
  const maxRx = 8.0 + gentleBreathe * 0.35;

  drawLiquidDrop(buf, SIZE, 16, topY, botY, maxRx, {
    specShiftY: gentleBreathe * 0.025,
    brightBoost: 0.35 + 0.25 * gentleBreathe,
  });

  // 3 organic liquid bubbles rising cleanly inside the crimson body (clear of left highlight)
  const bubbles = [
    { x: 16.8, off: 0.00, r: 1.7 },
    { x: 20.2, off: 0.34, r: 1.4 },
    { x: 18.2, off: 0.67, r: 1.8 },
  ];
  for (const bb of bubbles) {
    const bp = (p + bb.off) % 1;
    const by = 24.5 - bp * 12.5; // rises from deep belly up into mid-drop
    const bx = bb.x + Math.sin(bp * Math.PI * 2) * 0.8;
    const rad = bb.r * Math.sin(bp * Math.PI); // grows smoothly then shrinks/merges
    if (rad < 0.55) continue;

    // Draw liquid bubble only inside existing crimson pixels
    for (let dy = -2; dy <= 2; dy++) {
      for (let dx = -2; dx <= 2; dx++) {
        const px = Math.round(bx + dx);
        const py = Math.round(by + dy);
        if (px < 0 || py < 0 || px >= SIZE || py >= SIZE) continue;
        const idx = (py * SIZE + px) * 4;
        if (buf[idx + 3] === 0) continue; // stay strictly inside drop!
        const d = Math.hypot(dx, dy);
        if (d <= rad) {
          // Bubble rim darker crimson, top-left glossy wet bubble highlight
          if (dx <= 0 && dy <= 0 && d < rad * 0.72) setPx(buf, SIZE, px, py, COL_HI, 255);
          else if (d > rad * 0.62) setPx(buf, SIZE, px, py, COL_DARK, 255);
          else setPx(buf, SIZE, px, py, COL_BRIGHT, 255);
        }
      }
    }
  }

  addOutline(buf, SIZE);
  return buf;
}

// 4. Splash & Reform — Drop lands into a wet crimson splash with micro-droplets, then pulls back up!
function animLiquidSplashReform(f, total) {
  const p = f / total;
  const buf = new Uint8Array(SIZE * SIZE * 4);

  if (p < 0.30) {
    // Plump drop holds cleanly, then starts dipping slightly
    const t = p / 0.30;
    const dropShift = t * t * 2.2;
    drawLiquidDrop(buf, SIZE, 16, 4.5 + dropShift, 25.5 + dropShift, 7.8 - t * 0.3, {
      specShiftY: -t * 0.03,
    });
  } else if (p < 0.56) {
    // Impact! Flattens smoothly into a wet glossy crimson puddle dome + 2 arcing splash droplets
    const t = (p - 0.30) / 0.26;
    const splashK = Math.sin(t * Math.PI);
    const rx = 8.0 + splashK * 4.2;
    const ry = 7.5 - splashK * 3.2;
    const cy = 23.5 + splashK * 1.8;
    for (let y = 0; y < SIZE; y++) {
      for (let x = 0; x < SIZE; x++) {
        const nx = (x - 16) / rx;
        const nyRaw = (y - cy) / ry;
        // Rounded puddle dome (slightly flatter bottom, smooth liquid crest on top)
        const bottomFlat = nyRaw > 0 ? nyRaw * 1.25 : nyRaw;
        if (nx * nx + bottomFlat * bottomFlat <= 1.0) {
          const nyNorm = clamp((nyRaw + 1) * 0.5, 0, 1);
          setPx(buf, SIZE, x, y, shadeLiquidBlood(nx, nyNorm, 0.06 * splashK, 0, 0.55 * splashK), 255);
        }
      }
    }
    // Left & right wet splash micro-droplets arcing outward & up
    const arcY = 20.5 - Math.sin(t * Math.PI) * 6.5;
    const spread = 7.0 + t * 5.0;
    const beadR = 1.65 * Math.sin(t * Math.PI);
    drawMiniLiquidBead(buf, SIZE, 16 - spread, arcY, beadR, beadR * 1.15);
    drawMiniLiquidBead(buf, SIZE, 16 + spread * 0.92, arcY + 1.0, beadR * 0.92, beadR);
  } else {
    // Elastic surface tension pulls the crimson puddle cleanly back up into the plump teardrop!
    const t = (p - 0.56) / 0.44;
    const ease = 1 - Math.pow(1 - t, 2.2);
    const overshoot = Math.sin(t * Math.PI) * 0.9;
    const topY = 10.0 * (1 - ease) + 4.5 * ease - overshoot;
    const botY = 27.4 * (1 - ease) + 25.5 * ease;
    const maxRx = 9.2 * (1 - ease) + 7.8 * ease - overshoot * 0.5;
    drawLiquidDrop(buf, SIZE, 16, topY, botY, maxRx, {
      specShiftY: (1 - ease) * 0.05,
    });
  }

  addOutline(buf, SIZE);
  return buf;
}

// 5. Wet Ripple & Surface Roll — Smooth thick crimson liquid rolling downward in hypnotic fluid waves
function animLiquidWetRipple(f, total) {
  const p = f / total;
  const buf = new Uint8Array(SIZE * SIZE * 4);

  const phase = p * Math.PI * 2;
  const topY = 4.5 + Math.sin(phase) * 0.35;
  const botY = 26.5 - Math.sin(phase) * 0.35;
  const maxRx = 8.0;

  // Smooth rolling liquid wave propagating gently down the drop body + sliding wet reflection
  drawLiquidDrop(buf, SIZE, 16, topY, botY, maxRx, {
    waveAmp: 0.95,
    waveFreq: 0.38,
    wavePhase: phase,
    specShiftY: Math.sin(phase) * 0.08,
    specShiftX: Math.cos(phase) * 0.04,
    brightBoost: 0.5 + 0.35 * Math.sin(phase - 0.8),
  });
  addOutline(buf, SIZE);
  return buf;
}

// ============================================================================
// PRESENTATION COMPOSITOR (INDIVIDUAL GIFS + 5-IN-1 COMPARE GIF + VERIFY SHEET)
// ============================================================================
const PROPOSALS = [
  { id: 'liquid_01_drip_fall',     num: 1, fn: animLiquidDripFall },
  { id: 'liquid_02_wobble_pulse',  num: 2, fn: animLiquidWobble },
  { id: 'liquid_03_bubbling_blood',num: 3, fn: animLiquidBubbles },
  { id: 'liquid_04_splash_reform', num: 4, fn: animLiquidSplashReform },
  { id: 'liquid_05_wet_ripple',    num: 5, fn: animLiquidWetRipple },
];

const PIXEL_DIGITS = {
  '0': ['111', '101', '101', '101', '111'],
  '1': ['010', '110', '010', '010', '111'],
  '2': ['111', '001', '111', '100', '111'],
  '3': ['111', '001', '111', '001', '111'],
  '4': ['101', '101', '111', '001', '001'],
  '5': ['111', '100', '111', '001', '111'],
  '6': ['111', '100', '111', '101', '111'],
  '7': ['111', '001', '010', '010', '010'],
  '8': ['111', '101', '111', '101', '111'],
  '9': ['111', '101', '111', '001', '111'],
};

function drawPixelText(dst, dw, dh, text, x0, y0, scale, rgb) {
  let cx = x0;
  for (const ch of text) {
    const g = PIXEL_DIGITS[ch];
    if (!g) { cx += scale * 2; continue; }
    for (let gy = 0; gy < 5; gy++) {
      for (let gx = 0; gx < 3; gx++) {
        if (g[gy][gx] !== '1') continue;
        for (let dy = 0; dy < scale; dy++) {
          for (let dx = 0; dx < scale; dx++) {
            const px = cx + gx * scale + dx;
            const py = y0 + gy * scale + dy;
            if (px < 0 || py < 0 || px >= dw || py >= dh) continue;
            const i = (py * dw + px) * 4;
            dst[i] = rgb[0]; dst[i + 1] = rgb[1]; dst[i + 2] = rgb[2]; dst[i + 3] = 255;
          }
        }
      }
    }
    cx += 4 * scale;
  }
}

function fillRect(dst, dw, dh, x0, y0, rw, rh, rgb) {
  for (let y = Math.max(0, y0); y < Math.min(dh, y0 + rh); y++) {
    for (let x = Math.max(0, x0); x < Math.min(dw, x0 + rw); x++) {
      const i = (y * dw + x) * 4;
      dst[i] = rgb[0]; dst[i + 1] = rgb[1]; dst[i + 2] = rgb[2]; dst[i + 3] = 255;
    }
  }
}

function compositeScaledNearest(dst, dw, dh, src, sw, sh, ox, oy, targetW, targetH) {
  for (let y = 0; y < targetH; y++) {
    const sy = Math.min(sh - 1, Math.floor((y * sh) / targetH));
    const dy = oy + y;
    if (dy < 0 || dy >= dh) continue;
    for (let x = 0; x < targetW; x++) {
      const sx = Math.min(sw - 1, Math.floor((x * sw) / targetW));
      const dx = ox + x;
      if (dx < 0 || dx >= dw) continue;
      const si = (sy * sw + sx) * 4;
      const sa = src[si + 3] / 255;
      if (sa <= 0) continue;
      const di = (dy * dw + dx) * 4;
      dst[di] = Math.round(dst[di] * (1 - sa) + src[si] * sa);
      dst[di + 1] = Math.round(dst[di + 1] * (1 - sa) + src[si + 1] * sa);
      dst[di + 2] = Math.round(dst[di + 2] * (1 - sa) + src[si + 2] * sa);
      dst[di + 3] = 255;
    }
  }
}

function buildIndividualGifFrames(frames) {
  const scale = 8; // 32 * 8 = 256x256 razor-sharp pixel art
  const w = SIZE * scale, h = SIZE * scale;
  return {
    w, h,
    frames: frames.map(fr => {
      const buf = new Uint8Array(w * h * 4);
      fillRect(buf, w, h, 0, 0, w, h, BG);
      compositeScaledNearest(buf, w, h, fr, SIZE, SIZE, 0, 0, w, h);
      return buf;
    }),
  };
}

function buildCompareGifFrames(allPropFrames) {
  const cardW = 176, cardH = 228, gap = 12, margin = 14;
  const w = margin * 2 + 5 * cardW + 4 * gap;
  const h = margin * 2 + cardH;
  const outFrames = [];

  for (let f = 0; f < FRAME_COUNT; f++) {
    const buf = new Uint8Array(w * h * 4);
    fillRect(buf, w, h, 0, 0, w, h, [11, 7, 15]);

    for (let idx = 0; idx < PROPOSALS.length; idx++) {
      const prop = PROPOSALS[idx];
      const cx0 = margin + idx * (cardW + gap);
      const cy0 = margin;

      fillRect(buf, w, h, cx0, cy0, cardW, cardH, [86, 36, 48]);
      fillRect(buf, w, h, cx0 + 2, cy0 + 2, cardW - 4, cardH - 4, [20, 12, 24]);

      // Hero animated drop (128x128 = exact 4x pixel-art upscale)
      compositeScaledNearest(buf, w, h, allPropFrames[idx][f], SIZE, SIZE, cx0 + 24, cy0 + 26, 128, 128);

      // Crisp crimson-ivory number badge (1..5)
      fillRect(buf, w, h, cx0 + 8, cy0 + 8, 22, 24, [48, 14, 24]);
      drawPixelText(buf, w, h, String(prop.num), cx0 + 14, cy0 + 12, 3, [252, 232, 236]);

      // Real HUD-scale preview strip (28x28 animated drop + "240" counter)
      const pillX = cx0 + 18, pillY = cy0 + 174, pillW = cardW - 36, pillH = 38;
      fillRect(buf, w, h, pillX, pillY, pillW, pillH, [78, 42, 52]);
      fillRect(buf, w, h, pillX + 2, pillY + 2, pillW - 4, pillH - 4, [28, 14, 24]);
      compositeScaledNearest(buf, w, h, allPropFrames[idx][f], SIZE, SIZE, pillX + 8, pillY + 5, 28, 28);
      drawPixelText(buf, w, h, '240', pillX + 46, pillY + 11, 3, [248, 232, 236]);
    }
    outFrames.push(buf);
  }
  return { w, h, frames: outFrames };
}

function buildVerifySheet(allPropFrames) {
  // 5 rows (proposals 1..5) x 6 columns (frames 0, 2, 4, 6, 8, 10) at 3x = 96px each
  const sampleIdx = [0, 2, 4, 6, 8, 10];
  const cell = SIZE * 3;
  const pad = 8;
  const sw = sampleIdx.length * (cell + pad) + pad;
  const sh = PROPOSALS.length * (cell + pad) + pad;
  const sheet = new Uint8Array(sw * sh * 4);
  fillRect(sheet, sw, sh, 0, 0, sw, sh, BG);

  for (let r = 0; r < PROPOSALS.length; r++) {
    for (let c = 0; c < sampleIdx.length; c++) {
      const ox = pad + c * (cell + pad);
      const oy = pad + r * (cell + pad);
      compositeScaledNearest(sheet, sw, sh, allPropFrames[r][sampleIdx[c]], SIZE, SIZE, ox, oy, cell, cell);
    }
  }
  return { w: sw, h: sh, rgba: sheet };
}

function main() {
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const allPropFrames = [];

  for (const prop of PROPOSALS) {
    const frames = [];
    for (let f = 0; f < FRAME_COUNT; f++) {
      frames.push(prop.fn(f, FRAME_COUNT));
    }
    allPropFrames.push(frames);

    const indiv = buildIndividualGifFrames(frames);
    const gifWork = path.join(OUT_DIR, `${prop.id}.gif`);
    const gifArt = path.join(ARTIFACT_DIR, `${prop.id}.gif`);
    writeGif(gifWork, indiv.w, indiv.h, indiv.frames, 9); // 90ms/frame (~11 fps smooth liquid)
    fs.copyFileSync(gifWork, gifArt);
    console.log(`Generated ${prop.id}.gif (${indiv.w}x${indiv.h}, ${FRAME_COUNT} frames)`);
  }

  const cmp = buildCompareGifFrames(allPropFrames);
  const cmpWork = path.join(OUT_DIR, 'blood_liquid_all_5_compare.gif');
  const cmpArt = path.join(ARTIFACT_DIR, 'blood_liquid_all_5_compare.gif');
  writeGif(cmpWork, cmp.w, cmp.h, cmp.frames, 9);
  fs.copyFileSync(cmpWork, cmpArt);

  const sheet = buildVerifySheet(allPropFrames);
  writePng(path.join(OUT_DIR, 'blood_liquid_verify_sheet.png'), sheet.w, sheet.h, sheet.rgba);
  console.log(`Generated blood_liquid_all_5_compare.gif & verify sheet in ${OUT_DIR}`);

  // Export chosen Proposal #3 (Bubbling Liquid Blood, 12 frames) into game UI assets
  const uiOutDir = path.join(ROOT, 'Assets/Resources/GothicArt/UI');
  const chosenFrames = allPropFrames[2]; // index 2 = Proposal #3 (liquid_03_bubbling_blood)
  for (let f = 0; f < chosenFrames.length; f++) {
    writePng(path.join(uiOutDir, `icon_blood_f${f}.png`), SIZE, SIZE, chosenFrames[f]);
  }
  writePng(path.join(uiOutDir, 'icon_blood.png'), SIZE, SIZE, chosenFrames[0]);
  console.log(`Exported ${chosenFrames.length} frames of Proposal #3 (Bubbling Liquid Blood) to ${uiOutDir}`);
}

main();
