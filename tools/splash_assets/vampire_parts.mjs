// HD anti-aliased vampire fangs (upper & lower), predatory slit-pupil eyes,
// and radial crimson atmospheric glow for tools/generate_splash_assets.mjs.

import { createCanvas } from './canvas.mjs';
import {
  clamp,
  lerp,
  smoothstep,
  lerpColor,
  blendPx,
  sdSegment,
  renderSupersampled,
} from './sdf_canvas.mjs';
import { UPPER_FANG_HALF_SPAN, LOWER_FANG_HALF_SPAN } from './unity_logo.mjs';

export const FANG_SCALE = 2;

export const UPPER_LOGICAL_W = 340;
export const UPPER_LOGICAL_H = 160;
export const UPPER_TIP_Y = 148; // exact logical y of needle tip

export const LOWER_LOGICAL_W = 280;
export const LOWER_LOGICAL_H = 104;
export const LOWER_TIP_Y = 10;  // exact logical y of needle tip

export const EYES_LOGICAL_W = 220;
export const EYES_LOGICAL_H = 60;

// Shared Gothic Ivory & Blood Palette
const GUM_SHADOW = [26, 3, 9, 255];
const GUM_DARK = [64, 7, 18, 255];
const GUM_MID = [118, 13, 30, 255];
const GUM_BRIGHT = [170, 26, 46, 255];
const GUM_GLOSS = [224, 76, 94, 255];

const IVORY_SPEC = [255, 253, 250, 255];
const IVORY_HI = [248, 242, 236, 255];
const IVORY_MID = [224, 212, 206, 255];
const IVORY_SH = [166, 150, 152, 255];
const IVORY_DEEP = [104, 88, 96, 255];

const BLOOD_DARK = [82, 4, 15, 255];
const BLOOD_MID = [162, 12, 28, 255];
const BLOOD_BRIGHT = [224, 28, 46, 255];
const BLOOD_SPEC = [255, 178, 184, 255];
const EDGE_DARK = [18, 3, 7, 255];

// ============================================================================
// HELPER: RAZOR-SHARP CURVED VAMPIRE CANINE (needle tip halfW -> 0.0!)
// ============================================================================
function drawCurvedCanine(canvas, scale, cfg) {
  // cfg: { baseX, baseY, tipX, tipY, rootHalfW, curvePx, dirDown, sideSign }
  const { baseX, baseY, tipX, tipY, rootHalfW, curvePx, dirDown, sideSign } = cfg;
  const minY = Math.min(baseY, tipY) - 4;
  const maxY = Math.max(baseY, tipY) + 4;
  const minX = Math.min(baseX, tipX) - rootHalfW - Math.abs(curvePx) - 6;
  const maxX = Math.max(baseX, tipX) + rootHalfW + Math.abs(curvePx) + 6;
  const lenY = Math.abs(tipY - baseY);

  renderSupersampled(canvas, scale, { x0: minX, y0: minY, x1: maxX, y1: maxY }, (x, y) => {
    const u = dirDown ? (y - baseY) / lenY : (baseY - y) / lenY;
    if (u < -0.02 || u > 1.002) return null;
    const uc = clamp(u, 0, 1);

    // Graceful predatory curve: slight outward swell then inward hook toward the needle tip
    const cx = lerp(baseX, tipX, Math.pow(uc, 1.18)) + curvePx * Math.sin(uc * Math.PI);
    // Razor-sharp taper: broad ivory root, sleek mid-body, needle point reaching 0.0 at u=1
    const halfW = rootHalfW * Math.pow(1 - uc, 0.82) * (1 - 0.14 * Math.sin(uc * Math.PI));
    const dx = x - cx;
    const absDx = Math.abs(dx);

    // Subtle dark silhouette edge (0.95 logical px, tapering to 0.35 at needle tip)
    const rimW = lerp(1.05, 0.35, uc);
    if (absDx > halfW + rimW) return null;

    if (absDx > halfW) {
      const a = smoothstep(halfW + rimW, halfW, absDx);
      return [EDGE_DARK[0], EDGE_DARK[1], EDGE_DARK[2], a * 245];
    }

    // Normalized horizontal coordinate across tooth (-1 = left edge, +1 = right edge)
    const nx = halfW > 0.05 ? clamp(dx / halfW, -1, 1) : 0;
    // Cylindrical 3D lighting (key light from upper-left, rim bounce on inner edge)
    const lightDir = sideSign < 0 ? -0.38 : -0.32;
    const distLight = Math.abs(nx - lightDir);

    let col = lerpColor(IVORY_MID, IVORY_SH, smoothstep(-0.15, 0.85, nx));
    col = lerpColor(col, IVORY_DEEP, smoothstep(0.65, 1.0, nx) * 0.72);
    // Warm specular porcelain band along front curve
    const spec = Math.exp(-Math.pow(distLight / 0.28, 2));
    col = lerpColor(col, IVORY_HI, spec * 0.85);
    col = lerpColor(col, IVORY_SPEC, Math.exp(-Math.pow(distLight / 0.11, 2)) * 0.88);
    // Subtle outer rim dark occlusion
    col = lerpColor(col, IVORY_SH, smoothstep(-0.72, -1.0, nx) * 0.55);

    // Gum-pocket ambient occlusion near root
    if (uc < 0.16) {
      const rootOcc = smoothstep(0.16, 0.0, uc);
      col = lerpColor(col, GUM_DARK, rootOcc * 0.62);
    }

    // Glistening crimson blood coating the lower 26% of the fang with curved liquid meniscus
    const bloodLine = 0.71 + 0.055 * Math.sin((nx + 0.2) * Math.PI * 1.4) + 0.03 * nx * nx;
    if (uc > bloodLine) {
      const bt = smoothstep(bloodLine, bloodLine + 0.045, uc);
      let bCol = lerpColor(BLOOD_BRIGHT, BLOOD_DARK, smoothstep(-0.45, 0.85, nx));
      // Deep translucent blood right at tip
      bCol = lerpColor(bCol, BLOOD_DARK, smoothstep(0.86, 1.0, uc) * 0.35);
      // Wet specular droplet glint on the coated tip
      const glintX = (nx + 0.32) / 0.18;
      const glintY = (uc - 0.83) / 0.065;
      const glint = Math.exp(-(glintX * glintX + glintY * glintY));
      bCol = lerpColor(bCol, BLOOD_SPEC, glint * 0.88);
      col = lerpColor(col, bCol, bt);
    }

    return col;
  }, 4);
}

// ============================================================================
// HELPER: SHARP GOTHIC INCISOR TOOTH
// ============================================================================
function drawIncisor(canvas, scale, cfg) {
  const { cx, baseY, halfW, height, dirDown } = cfg;
  const minY = dirDown ? baseY - 2 : baseY - height - 2;
  const maxY = dirDown ? baseY + height + 2 : baseY + 2;

  renderSupersampled(canvas, scale, { x0: cx - halfW - 3, y0: minY, x1: cx + halfW + 3, y1: maxY }, (x, y) => {
    const u = dirDown ? (y - baseY) / height : (baseY - y) / height;
    if (u < 0 || u > 1) return null;

    // Slight taper then crisp gothic pointed tip on final 25%
    const profile = u < 0.72
      ? lerp(1.0, 0.84, u / 0.72)
      : lerp(0.84, 0.0, Math.pow((u - 0.72) / 0.28, 1.15));
    const hw = halfW * profile;
    const dx = x - cx;
    const absDx = Math.abs(dx);
    const rimW = 0.85;
    if (absDx > hw + rimW) return null;
    if (absDx > hw) {
      return [EDGE_DARK[0], EDGE_DARK[1], EDGE_DARK[2], smoothstep(hw + rimW, hw, absDx) * 235];
    }

    const nx = hw > 0.1 ? clamp(dx / hw, -1, 1) : 0;
    let col = lerpColor(IVORY_HI, IVORY_SH, smoothstep(-0.55, 0.90, nx));
    col = lerpColor(col, IVORY_DEEP, smoothstep(0.65, 1.0, nx) * 0.65);
    col = lerpColor(col, IVORY_SPEC, Math.exp(-Math.pow((nx + 0.30) / 0.22, 2)) * 0.55);
    // Root occlusion
    if (u < 0.28) {
      col = lerpColor(col, GUM_DARK, smoothstep(0.28, 0.0, u) * 0.58);
    }
    return col;
  }, 4);
}

// ============================================================================
// 1. UPPER VAMPIRE FANGS (680x320 HD, logical 340x160)
//    Center x = 170; Tips at x = 170 ± 106 = 64 & 276, y = 148
// ============================================================================
export function buildUpperFangs() {
  const c = createCanvas(UPPER_LOGICAL_W * FANG_SCALE, UPPER_LOGICAL_H * FANG_SCALE);
  const cx = UPPER_LOGICAL_W * 0.5; // 170
  const leftTipX = cx - UPPER_FANG_HALF_SPAN;  // 64
  const rightTipX = cx + UPPER_FANG_HALF_SPAN; // 276

  // 1) Upper dark gothic velvet palate / recessed mouth shadow behind teeth
  renderSupersampled(c, FANG_SCALE, { x0: 18, y0: 4, x1: 322, y1: 68 }, (x, y) => {
    const nx = (x - cx) / 146;
    if (Math.abs(nx) > 1.0) return null;
    const archTop = 10 + nx * nx * 24;
    const archBot = 46 + nx * nx * 16;
    if (y < archTop - 4 || y > archBot + 2) return null;

    const sideFade = smoothstep(1.0, 0.72, Math.abs(nx));
    const topFade = smoothstep(archTop - 4, archTop + 12, y);
    const botEdge = smoothstep(archBot + 1.5, archBot - 1.0, y);
    const alpha = sideFade * topFade * botEdge;
    if (alpha <= 0.005) return null;

    const ty = clamp((y - archTop) / Math.max(1, archBot - archTop), 0, 1);
    let col = lerpColor(GUM_SHADOW, GUM_DARK, smoothstep(0.0, 0.48, ty));
    col = lerpColor(col, GUM_MID, smoothstep(0.42, 0.76, ty));
    col = lerpColor(col, GUM_BRIGHT, smoothstep(0.70, 0.90, ty) * (1 - 0.35 * nx * nx));
    col = lerpColor(col, GUM_SHADOW, smoothstep(0.88, 1.0, ty));
    return [col[0], col[1], col[2], alpha * 255];
  }, 4);

  // 2) 4 sculpted sharp upper incisors between the canines
  const incisors = [
    { cx: cx - 50, baseY: 42, halfW: 12.0, height: 27 },
    { cx: cx - 17, baseY: 39, halfW: 13.5, height: 30 },
    { cx: cx + 17, baseY: 39, halfW: 13.5, height: 30 },
    { cx: cx + 50, baseY: 42, halfW: 12.0, height: 27 },
  ];
  for (const inc of incisors) {
    drawIncisor(c, FANG_SCALE, { ...inc, dirDown: true });
  }

  // 3) Two HUGE needle-sharp curved vampire canines (roots tucked cleanly inside gum arch)
  drawCurvedCanine(c, FANG_SCALE, {
    baseX: leftTipX + 4.5,
    baseY: 50,
    tipX: leftTipX,
    tipY: UPPER_TIP_Y,
    rootHalfW: 15.0,
    curvePx: -4.2,
    dirDown: true,
    sideSign: -1,
  });
  drawCurvedCanine(c, FANG_SCALE, {
    baseX: rightTipX - 4.5,
    baseY: 50,
    tipX: rightTipX,
    tipY: UPPER_TIP_Y,
    rootHalfW: 15.0,
    curvePx: 4.2,
    dirDown: true,
    sideSign: 1,
  });

  // 4) Sculpted front crimson gum arch overlapping all tooth roots seamlessly
  renderSupersampled(c, FANG_SCALE, { x0: 16, y0: 20, x1: 324, y1: 66 }, (x, y) => {
    const nx = (x - cx) / 148;
    if (Math.abs(nx) > 1.0) return null;
    const scallop = 0.9 * Math.cos(nx * Math.PI * 5.0) * (1 - 0.55 * nx * nx);
    const gumBot = 44.5 + nx * nx * 14.5 + scallop;
    const gumTop = gumBot - lerp(15.0, 10.5, nx * nx);
    if (y < gumTop - 3 || y > gumBot + 2) return null;

    const sideFade = smoothstep(1.0, 0.84, Math.abs(nx));
    const topFade = smoothstep(gumTop - 3, gumTop + 6, y);
    const botEdge = smoothstep(gumBot + 1.5, gumBot - 0.8, y);
    const a = sideFade * topFade * botEdge;
    if (a <= 0.005) return null;

    const ty = clamp((y - gumTop) / Math.max(1, gumBot - gumTop), 0, 1);
    let col = lerpColor(GUM_SHADOW, GUM_DARK, smoothstep(0.0, 0.45, ty));
    col = lerpColor(col, GUM_MID, smoothstep(0.35, 0.72, ty));
    const gloss = Math.exp(-Math.pow((ty - 0.74) / 0.16, 2)) * (1 - 0.45 * nx * nx);
    col = lerpColor(col, GUM_BRIGHT, smoothstep(0.58, 0.82, ty) * 0.82);
    col = lerpColor(col, GUM_GLOSS, gloss * 0.48);
    col = lerpColor(col, GUM_SHADOW, smoothstep(0.86, 1.0, ty) * 0.90);
    return [col[0], col[1], col[2], a * 255];
  }, 4);

  return c;
}

// ============================================================================
// 2. LOWER VAMPIRE FANGS (560x208 HD, logical 280x104)
//    Center x = 140; Tips at x = 140 ± 50 = 90 & 190, y = 10
// ============================================================================
export function buildLowerFangs() {
  const c = createCanvas(LOWER_LOGICAL_W * FANG_SCALE, LOWER_LOGICAL_H * FANG_SCALE);
  const cx = LOWER_LOGICAL_W * 0.5; // 140
  const leftTipX = cx - LOWER_FANG_HALF_SPAN;  // 90
  const rightTipX = cx + LOWER_FANG_HALF_SPAN; // 190

  // 1) Lower curved gothic gum bed fading softly downward into dark shadow
  renderSupersampled(c, FANG_SCALE, { x0: 26, y0: 52, x1: 254, y1: 100 }, (x, y) => {
    const nx = (x - cx) / 110;
    if (Math.abs(nx) > 1.0) return null;
    const archTop = 66 - nx * nx * 12;
    const archBot = 95 - nx * nx * 10;
    if (y < archTop - 2 || y > archBot + 4) return null;

    const sideFade = smoothstep(1.0, 0.72, Math.abs(nx));
    const topEdge = smoothstep(archTop - 1.5, archTop + 1.5, y);
    const botFade = smoothstep(archBot + 4, archBot - 9, y);
    const alpha = sideFade * topEdge * botFade;
    if (alpha <= 0.005) return null;

    const ty = clamp((y - archTop) / Math.max(1, archBot - archTop), 0, 1);
    let col = lerpColor(GUM_BRIGHT, GUM_MID, smoothstep(0.0, 0.42, ty));
    col = lerpColor(col, GUM_DARK, smoothstep(0.38, 0.72, ty));
    col = lerpColor(col, GUM_SHADOW, smoothstep(0.68, 1.0, ty));
    return [col[0], col[1], col[2], alpha * 255];
  }, 4);

  // 2) 4 sharp lower incisors tucked cleanly between the two lower canines (x = 90..190)
  const incisors = [
    { cx: cx - 26, baseY: 72, halfW: 6.8, height: 22 },
    { cx: cx - 9, baseY: 74, halfW: 7.4, height: 24 },
    { cx: cx + 9, baseY: 74, halfW: 7.4, height: 24 },
    { cx: cx + 26, baseY: 72, halfW: 6.8, height: 22 },
  ];
  for (const inc of incisors) {
    drawIncisor(c, FANG_SCALE, { ...inc, dirDown: false });
  }

  // 3) Two needle-sharp upward curved lower canines (zero flat top!)
  drawCurvedCanine(c, FANG_SCALE, {
    baseX: leftTipX + 2.5,
    baseY: 72,
    tipX: leftTipX,
    tipY: LOWER_TIP_Y,
    rootHalfW: 11.4,
    curvePx: -2.8,
    dirDown: false,
    sideSign: -1,
  });
  drawCurvedCanine(c, FANG_SCALE, {
    baseX: rightTipX - 2.5,
    baseY: 72,
    tipX: rightTipX,
    tipY: LOWER_TIP_Y,
    rootHalfW: 11.4,
    curvePx: 2.8,
    dirDown: false,
    sideSign: 1,
  });

  // 4) Sculpted lower crimson gum arch wrapping smoothly over the tooth roots
  renderSupersampled(c, FANG_SCALE, { x0: 32, y0: 56, x1: 248, y1: 96 }, (x, y) => {
    const nx = (x - cx) / 104;
    if (Math.abs(nx) > 1.0) return null;
    const scallop = -0.85 * Math.cos(nx * Math.PI * 5.0) * (1 - 0.45 * nx * nx);
    const gumTop = 70.5 - nx * nx * 9.5 + scallop;
    const gumBot = gumTop + lerp(14.5, 9.5, nx * nx);
    if (y < gumTop - 2 || y > gumBot + 3) return null;

    const sideFade = smoothstep(1.0, 0.76, Math.abs(nx));
    const topEdge = smoothstep(gumTop - 1.5, gumTop + 0.9, y);
    const botFade = smoothstep(gumBot + 3, gumBot - 6, y);
    const a = sideFade * topEdge * botFade;
    if (a <= 0.005) return null;

    const ty = clamp((y - gumTop) / Math.max(1, gumBot - gumTop), 0, 1);
    let col = lerpColor(GUM_SHADOW, GUM_BRIGHT, smoothstep(0.0, 0.22, ty));
    const gloss = Math.exp(-Math.pow((ty - 0.26) / 0.15, 2)) * (1 - 0.45 * nx * nx);
    col = lerpColor(col, GUM_GLOSS, gloss * 0.44);
    col = lerpColor(col, GUM_MID, smoothstep(0.28, 0.62, ty));
    col = lerpColor(col, GUM_SHADOW, smoothstep(0.55, 1.0, ty));
    return [col[0], col[1], col[2], a * 255];
  }, 4);

  return c;
}

// ============================================================================
// 3. PREDATORY GLOWING CRIMSON VAMPIRE EYES WITH VERTICAL SLIT PUPILS
//    440x120 HD, logical 220x60
// ============================================================================
export function buildVampireEyes() {
  const c = createCanvas(EYES_LOGICAL_W * FANG_SCALE, EYES_LOGICAL_H * FANG_SCALE);

  const eyeCenters = [
    { cx: 60, cy: 31, dir: -1 },  // left eye tilts down-right (menacing scowl)
    { cx: 160, cy: 31, dir: 1 },  // right eye tilts down-left
  ];

  const AURA_COL = [196, 16, 36];
  const LIMBUS_COL = [72, 4, 14, 255];
  const IRIS_DEEP = [178, 12, 28, 255];
  const IRIS_FIRE = [242, 44, 52, 255];
  const IRIS_CORE = [255, 152, 118, 255];
  const PUPIL_COL = [12, 2, 5, 255];
  const CATCHLIGHT = [255, 248, 244, 255];

  for (const eye of eyeCenters) {
    const ang = eye.dir * 0.25; // inward predatory slant
    const cosA = Math.cos(ang);
    const sinA = Math.sin(ang);

    const bbox = { x0: eye.cx - 48, y0: eye.cy - 28, x1: eye.cx + 48, y1: eye.cy + 28 };
    renderSupersampled(c, FANG_SCALE, bbox, (x, y) => {
      const dx = x - eye.cx;
      const dy = y - eye.cy;
      const rx = dx * cosA - dy * sinA;
      const ry = dx * sinA + dy * cosA;

      // Sharp feline almond equation (continuous across corners, zero pinprick artifacts)
      const hw = 27.5;
      const hh = 10.6;
      const nx = rx / hw;
      const ny = ry / hh;
      const lidH = Math.max(0, 1.0 - nx * nx) * (ry < 0 ? 0.94 : 1.05);
      const almondDist = Math.abs(nx) < 1.0
        ? (Math.abs(ny) - lidH)
        : Math.hypot((Math.abs(nx) - 1.0) * (hw / hh), ny);

      // Soft outer crimson glow aura extending around the eye
      const auraR = Math.hypot(rx / 38, ry / 20);
      const auraAlpha = Math.pow(clamp(1 - auraR, 0, 1), 2.2) * 0.62;

      if (almondDist > 0.14) {
        if (auraAlpha <= 0.005) return null;
        return [AURA_COL[0], AURA_COL[1], AURA_COL[2], auraAlpha * 255];
      }

      // Dark obsidian eyeliner / eyelid rim around the almond
      if (almondDist > 0.0) {
        const rimT = smoothstep(0.14, 0.0, almondDist);
        const r = lerp(AURA_COL[0], 20, rimT);
        const g = lerp(AURA_COL[1], 3, rimT);
        const b = lerp(AURA_COL[2], 7, rimT);
        const a = Math.max(auraAlpha, rimT * 0.92);
        return [r, g, b, a * 255];
      }

      // Inside the glowing crimson eye!
      const irisR = Math.hypot(dx / 13.5, dy / 10.5);
      // Outer sclera corners are deep smoldering crimson-black
      let col = lerpColor(IRIS_FIRE, IRIS_DEEP, smoothstep(0.32, 0.95, irisR));
      col = lerpColor(col, LIMBUS_COL, smoothstep(0.75, 1.35, irisR));

      // Fiery inner halo ringing the vertical slit pupil
      const innerGlow = smoothstep(0.72, 0.18, irisR);
      col = lerpColor(col, IRIS_CORE, innerGlow * 0.72);

      // Subtle radial iris fibers for predatory depth
      const fiberAng = Math.atan2(dy, dx);
      const fiber = 0.5 + 0.5 * Math.sin(fiberAng * 18 + eye.dir * 1.4);
      if (irisR > 0.22 && irisR < 0.92) {
        col = lerpColor(col, IRIS_CORE, fiber * 0.14 * (1 - irisR));
      }

      // Upper-lid cast shadow across top of iris for intense menacing gaze
      const lidShadow = smoothstep(-0.35, -0.95, ny);
      col = lerpColor(col, LIMBUS_COL, lidShadow * 0.55);

      // Razor-sharp upright vertical black slit pupil (in world space!)
      const slitH = 8.8;
      const slitRatioY = Math.abs(dy) / slitH;
      const slitHalfW = slitRatioY < 1.0 ? 2.35 * Math.pow(1 - slitRatioY * slitRatioY, 0.85) : -1;
      if (slitHalfW > 0 && Math.abs(dx) < slitHalfW + 0.7) {
        const pCov = smoothstep(slitHalfW + 0.55, slitHalfW - 0.35, Math.abs(dx));
        col = lerpColor(col, PUPIL_COL, pCov);
      }

      // Crisp specular catchlight glint (upper-left of pupil in world space)
      const glintD = sdSegment(dx, dy, -4.4, -3.2, -2.8, -1.8);
      if (glintD < 2.0) {
        col = lerpColor(col, CATCHLIGHT, smoothstep(1.9, 0.4, glintD) * 0.95);
      }
      // Tiny secondary lower-right pinpoint reflection
      const glint2 = Math.hypot(dx - 4.2, dy - 2.4);
      if (glint2 < 1.25) {
        col = lerpColor(col, CATCHLIGHT, smoothstep(1.25, 0.2, glint2) * 0.55);
      }

      return col;
    }, 4);
  }

  return c;
}

// ============================================================================
// 4. RADIAL CRIMSON GLOW TEXTURE (256x256 smooth falloff, zero box edge)
// ============================================================================
export function buildCrimsonGlow(size = 256) {
  const c = createCanvas(size, size);
  const half = (size - 1) * 0.5;
  const CORE = [255, 118, 128];
  const MID = [196, 18, 38];
  const OUTER = [92, 6, 18];

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const dx = (x - half) / half;
      const dy = (y - half) / half;
      const r = Math.hypot(dx, dy);
      if (r >= 1.0) continue;

      // Smooth falloff guaranteed to reach exact 0 at r = 1.0
      const f = Math.pow(1 - r * r, 2.4);
      const col = r < 0.38
        ? lerpColor(CORE, MID, r / 0.38)
        : lerpColor(MID, OUTER, (r - 0.38) / 0.62);
      blendPx(c, x, y, col[0], col[1], col[2], f * 255);
    }
  }
  return c;
}
