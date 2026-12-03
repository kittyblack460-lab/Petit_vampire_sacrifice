// HD anti-aliased Unity logo (clean & bitten) builders for tools/generate_splash_assets.mjs.
// Logical space: 460x150, rendered at scale=2 -> 920x300 RGBA8 with 4x4 SSAA.

import { createCanvas } from './canvas.mjs';
import {
  clamp,
  lerp,
  smoothstep,
  lerpColor,
  sdCircle,
  sdBox,
  sdRoundedBox,
  sdSegment,
  sdOrientedBox,
  sdPolygon,
  sdAnnularArc,
  renderSupersampled,
  blendInsideMask,
  applySoftDropShadow,
} from './sdf_canvas.mjs';

export const LOGO_LOGICAL_W = 460;
export const LOGO_LOGICAL_H = 150;
export const LOGO_SCALE = 2; // 920x300 HD output

// Authoritative jaw center & bite puncture coordinates in 460x150 logical logo space.
// All 4 punctures are strictly symmetric around JAW_LOGO_CENTER_X = 220 and hit solid opaque logo strokes:
//   - Upper Left  (114, 78): right vertical bar of the Unity cube
//   - Upper Right (326, 78): vertical stem of 't' just below crossbar
//   - Lower Left  (170, 108): bottom bowl of 'u'
//   - Lower Right (270, 108): right vertical foot of 'n'
export const JAW_LOGO_CENTER_X = 220;
export const UPPER_FANG_HALF_SPAN = 106;
export const LOWER_FANG_HALF_SPAN = 50;

export const BITE_COORDS = {
  jawCenterX: JAW_LOGO_CENTER_X,
  upperLeft: { x: JAW_LOGO_CENTER_X - UPPER_FANG_HALF_SPAN, y: 78 },
  upperRight: { x: JAW_LOGO_CENTER_X + UPPER_FANG_HALF_SPAN, y: 78 },
  lowerLeft: { x: JAW_LOGO_CENTER_X - LOWER_FANG_HALF_SPAN, y: 108 },
  lowerRight: { x: JAW_LOGO_CENTER_X + LOWER_FANG_HALF_SPAN, y: 108 },
};

const COS30 = Math.cos(Math.PI / 6);

function rotPts(pts, cx, cy, angleRad) {
  const c = Math.cos(angleRad);
  const s = Math.sin(angleRad);
  return pts.map(([x, y]) => [cx + x * c - y * s, cy + x * s + y * c]);
}

// ============================================================================
// 1. AUTHENTIC ISOMETRIC UNITY CUBE
// ============================================================================
function buildCubeGeometry(cx, cy, R) {
  const wingL = R * 0.73;
  const vShift = R * 0.238; // perpendicular thickness = vShift * cos30 ≈ 10.3
  const eDR = [COS30, 0.5];
  const eDL = [-COS30, 0.5];

  // Top chevron in local coordinates centered at (0, 0)
  const p0 = [0, -R];
  const p1 = [p0[0] + wingL * eDR[0], p0[1] + wingL * eDR[1]];
  const p2 = [p1[0], p1[1] + vShift];
  const p3 = [0, -R + vShift];
  const p5 = [p0[0] + wingL * eDL[0], p0[1] + wingL * eDL[1]];
  const p4 = [p5[0], p5[1] + vShift];
  const baseChevron = [p0, p1, p2, p3, p4, p5];

  // Inner spoke pointing straight UP from center into the chevron inner V
  const hw = (vShift * COS30) * 0.49;
  const joinY = -hw * Math.tan(Math.PI / 6);
  const tipY = -(R - vShift * 0.45);
  const baseSpoke = [
    [-hw, joinY],
    [-hw, tipY],
    [hw, tipY],
    [hw, joinY],
    [0, 0],
  ];

  const aTop = 0;
  const aRight = (2 * Math.PI) / 3;  // +120 deg -> apex at bottom-right
  const aLeft = -(2 * Math.PI) / 3;  // -120 deg -> apex at bottom-left

  return {
    cx,
    cy,
    R,
    chevTop: rotPts(baseChevron, cx, cy, aTop),
    chevRight: rotPts(baseChevron, cx, cy, aRight),
    chevLeft: rotPts(baseChevron, cx, cy, aLeft),
    spokeTop: rotPts(baseSpoke, cx, cy, aTop),
    spokeRight: rotPts(baseSpoke, cx, cy, aRight),
    spokeLeft: rotPts(baseSpoke, cx, cy, aLeft),
    // Thin top-edge specular rim for crisp 3D polish
    topRimLeft: [
      [cx + p5[0], cy + p5[1]],
      [cx + p0[0], cy + p0[1]],
    ],
    topRimRight: [
      [cx + p0[0], cy + p0[1]],
      [cx + p1[0], cy + p1[1]],
    ],
  };
}

function drawUnityCube(canvas, scale) {
  const cx = 76;
  const cy = 78;
  const R = 50;
  const g = buildCubeGeometry(cx, cy, R);

  const TOP_HI = [254, 252, 255, 255];
  const TOP_BASE = [245, 241, 252, 255];
  const LEFT_HI = [226, 220, 238, 255];
  const LEFT_BASE = [208, 200, 224, 255];
  const RIGHT_HI = [196, 188, 214, 255];
  const RIGHT_BASE = [176, 168, 196, 255];

  const bbox = { x0: cx - R - 2, y0: cy - R - 2, x1: cx + R + 2, y1: cy + R + 2 };

  renderSupersampled(canvas, scale, bbox, (x, y) => {
    const dCT = sdPolygon(x, y, g.chevTop);
    const dCL = sdPolygon(x, y, g.chevLeft);
    const dCR = sdPolygon(x, y, g.chevRight);
    const dST = sdPolygon(x, y, g.spokeTop);
    const dSL = sdPolygon(x, y, g.spokeLeft);
    const dSR = sdPolygon(x, y, g.spokeRight);

    const dAll = Math.min(dCT, dCL, dCR, dST, dSL, dSR);
    if (dAll > 0) return null;

    // Determine which 3D isometric face / bevel owns this sample
    const gradY = clamp((y - (cy - R)) / (2 * R), 0, 1);

    if (dCT <= 0) {
      const col = lerpColor(TOP_HI, TOP_BASE, gradY * 0.65);
      // Crisp bright bevel along the upper outer edges of the top chevron
      const dRim = Math.min(
        sdSegment(x, y, g.topRimLeft[0][0], g.topRimLeft[0][1], g.topRimLeft[1][0], g.topRimLeft[1][1]),
        sdSegment(x, y, g.topRimRight[0][0], g.topRimRight[0][1], g.topRimRight[1][0], g.topRimRight[1][1]),
      );
      if (dRim < 1.55) return [255, 255, 255, 255];
      return col;
    }

    if (dCL <= 0) {
      return lerpColor(LEFT_HI, LEFT_BASE, gradY);
    }

    if (dCR <= 0) {
      return lerpColor(RIGHT_HI, RIGHT_BASE, gradY);
    }

    // Inner Y-spokes: subtle left/right 3D facet shading around center
    if (dST <= 0) {
      return x < cx ? lerpColor(TOP_HI, TOP_BASE, 0.35) : lerpColor(TOP_BASE, LEFT_HI, 0.45);
    }
    if (dSL <= 0) {
      return lerpColor(LEFT_HI, LEFT_BASE, 0.45);
    }
    if (dSR <= 0) {
      return lerpColor(RIGHT_HI, RIGHT_BASE, 0.35);
    }
    return TOP_BASE;
  }, 4);
}

// ============================================================================
// 2. GEOMETRIC SANS-SERIF "MADE WITH" LABEL
// ============================================================================
function sdSmallCapital(ch, x, y, ox, oy, w, h, sw) {
  const lx = x - ox;
  const ly = y - oy;
  const half = sw * 0.5;
  switch (ch) {
    case 'M': {
      const dL = sdOrientedBox(lx, ly, half, 0, half, h, sw);
      const dR = sdOrientedBox(lx, ly, w - half, 0, w - half, h, sw);
      const dV1 = sdOrientedBox(lx, ly, half, 0.6, w * 0.5, h * 0.64, sw * 0.92);
      const dV2 = sdOrientedBox(lx, ly, w - half, 0.6, w * 0.5, h * 0.64, sw * 0.92);
      return Math.min(dL, dR, dV1, dV2);
    }
    case 'A': {
      const dL = sdOrientedBox(lx, ly, w * 0.5, 0.4, half, h, sw * 0.94);
      const dR = sdOrientedBox(lx, ly, w * 0.5, 0.4, w - half, h, sw * 0.94);
      const dBar = sdOrientedBox(lx, ly, w * 0.22, h * 0.68, w * 0.78, h * 0.68, sw * 0.88);
      return Math.min(dL, dR, dBar);
    }
    case 'D': {
      const dL = sdOrientedBox(lx, ly, half, 0, half, h, sw);
      const dTop = sdOrientedBox(lx, ly, half, half, w * 0.48, half, sw);
      const dBot = sdOrientedBox(lx, ly, half, h - half, w * 0.48, h - half, sw);
      const rOut = h * 0.5;
      const rIn = rOut - sw;
      const dArc = sdAnnularArc(lx, ly, w * 0.48, h * 0.5, rIn, rOut, -Math.PI * 0.5, Math.PI * 0.5);
      return Math.min(dL, dTop, dBot, dArc);
    }
    case 'E': {
      const dL = sdOrientedBox(lx, ly, half, 0, half, h, sw);
      const dTop = sdOrientedBox(lx, ly, half, half, w, half, sw);
      const dMid = sdOrientedBox(lx, ly, half, h * 0.5, w * 0.86, h * 0.5, sw * 0.92);
      const dBot = sdOrientedBox(lx, ly, half, h - half, w, h - half, sw);
      return Math.min(dL, dTop, dMid, dBot);
    }
    case 'W': {
      const d1 = sdOrientedBox(lx, ly, half, 0, w * 0.26, h - 0.3, sw * 0.90);
      const d2 = sdOrientedBox(lx, ly, w * 0.26, h - 0.3, w * 0.5, h * 0.32, sw * 0.88);
      const d3 = sdOrientedBox(lx, ly, w * 0.5, h * 0.32, w * 0.74, h - 0.3, sw * 0.88);
      const d4 = sdOrientedBox(lx, ly, w * 0.74, h - 0.3, w - half, 0, sw * 0.90);
      return Math.min(d1, d2, d3, d4);
    }
    case 'I': {
      return sdOrientedBox(lx, ly, w * 0.5, 0, w * 0.5, h, sw);
    }
    case 'T': {
      const dTop = sdOrientedBox(lx, ly, 0, half, w, half, sw);
      const dStem = sdOrientedBox(lx, ly, w * 0.5, half, w * 0.5, h, sw);
      return Math.min(dTop, dStem);
    }
    case 'H': {
      const dL = sdOrientedBox(lx, ly, half, 0, half, h, sw);
      const dR = sdOrientedBox(lx, ly, w - half, 0, w - half, h, sw);
      const dMid = sdOrientedBox(lx, ly, half, h * 0.5, w - half, h * 0.5, sw * 0.92);
      return Math.min(dL, dR, dMid);
    }
    default:
      return 999;
  }
}

function drawMadeWithLabel(canvas, scale) {
  const text = 'MADE WITH';
  const y0 = 20;
  const h = 14.5;
  const sw = 2.3;
  const tracking = 5.4;
  const widths = { M: 13.5, A: 11.2, D: 10.8, E: 9.6, W: 15.2, I: 3.0, T: 10.6, H: 10.8, ' ': 9.0 };

  const glyphs = [];
  let cursor = 152.5; // aligned cleanly with left edge of 'u'
  for (const ch of text) {
    const w = widths[ch] ?? 9.0;
    if (ch !== ' ') glyphs.push({ ch, x: cursor, w });
    cursor += w + (ch === ' ' ? 2.0 : tracking);
  }

  const TOP_COL = [212, 204, 226, 245];
  const BOT_COL = [184, 174, 202, 245];

  for (const g of glyphs) {
    const bbox = { x0: g.x - 2, y0: y0 - 2, x1: g.x + g.w + 2, y1: y0 + h + 2 };
    renderSupersampled(canvas, scale, bbox, (x, y) => {
      const d = sdSmallCapital(g.ch, x, y, g.x, y0, g.w, h, sw);
      if (d > 0) return null;
      const t = clamp((y - y0) / h, 0, 1);
      return lerpColor(TOP_COL, BOT_COL, t);
    }, 4);
  }
}

// ============================================================================
// 3. GEOMETRIC LOWERCASE "unity" WORDMARK (uniform stroke width = 11.5)
// ============================================================================
function sdUnityWordmark(x, y) {
  const sw = 11.5;
  const topY = 56;
  const baseY = 114;
  let d = 999;

  // --- 'u' : x = 152..204 ---
  {
    const x0 = 152;
    const rOut = 26;
    const rIn = rOut - sw; // 14.5
    const cx = x0 + rOut;  // 178
    const cy = baseY - rOut; // 88
    const dLeftStem = sdBox(x, y, x0 + sw * 0.5, (topY + cy) * 0.5, sw * 0.5, (cy - topY) * 0.5);
    const dRightStem = sdBox(x, y, x0 + 2 * rOut - sw * 0.5, (topY + baseY) * 0.5, sw * 0.5, (baseY - topY) * 0.5);
    const dBowl = sdAnnularArc(x, y, cx, cy, rIn, rOut, 0, Math.PI);
    d = Math.min(d, dLeftStem, dRightStem, dBowl);
  }

  // --- 'n' : x = 222..275 ---
  {
    const x0 = 222;
    const rOut = 26.5;
    const rIn = rOut - sw; // 15.0
    const cx = x0 + rOut;  // 248.5
    const cy = topY + rOut; // 82.5
    const dLeftStem = sdBox(x, y, x0 + sw * 0.5, (topY + baseY) * 0.5, sw * 0.5, (baseY - topY) * 0.5);
    const dRightStem = sdBox(x, y, x0 + 2 * rOut - sw * 0.5, (cy + baseY) * 0.5, sw * 0.5, (baseY - cy) * 0.5);
    const dArch = sdAnnularArc(x, y, cx, cy, rIn, rOut, -Math.PI, 0);
    d = Math.min(d, dLeftStem, dRightStem, dArch);
  }

  // --- 'i' : x = 291..302.5 ---
  {
    const x0 = 291;
    const cx = x0 + sw * 0.5;
    const dStem = sdBox(x, y, cx, (topY + baseY) * 0.5, sw * 0.5, (baseY - topY) * 0.5);
    const dDot = sdRoundedBox(x, y, cx, 42.5, sw * 0.5, sw * 0.48, 1.4);
    d = Math.min(d, dStem, dDot);
  }

  // --- 't' : stem x = 320.5..332 (center 326.25 -> UpperRight puncture at x=326!) ---
  {
    const stemX = 320.5;
    const ascY = 38;
    const rOut = 20;
    const rIn = rOut - sw; // 8.5
    const cx = stemX + rOut; // 340.5
    const cy = baseY - rOut; // 94
    const dStem = sdBox(x, y, stemX + sw * 0.5, (ascY + cy) * 0.5, sw * 0.5, (cy - ascY) * 0.5);
    const dBar = sdBox(x, y, 331.0, topY + 5.0, 18.0, 5.0);
    const dHook = sdAnnularArc(x, y, cx, cy, rIn, rOut, Math.PI * 0.5, Math.PI);
    const dFoot = sdBox(x, y, cx + 4.8, baseY - sw * 0.5, 4.8, sw * 0.5);
    d = Math.min(d, dStem, dBar, dHook, dFoot);
  }

  // --- 'y' : x = 360..418 (exact geometric strokes clipped cleanly at topY & descY) ---
  {
    const descY = 138;
    // Left arm parallelogram: top (360..372.5, topY) -> junction (382..394.5, 111)
    const leftArm = [
      [360.0, topY],
      [372.6, topY],
      [394.2, 108.5],
      [382.2, 111.5],
    ];
    // Right full stroke straight through descender: top (405.4..418, topY) -> bottom (371..383.8, descY)
    const rightArm = [
      [405.4, topY],
      [418.0, topY],
      [383.8, descY],
      [371.0, descY],
    ];
    const dLeft = sdPolygon(x, y, leftArm);
    const dRight = sdPolygon(x, y, rightArm);
    d = Math.min(d, dLeft, dRight);
  }

  return d;
}

function drawUnityWordmark(canvas, scale) {
  const TOP_WHITE = [253, 251, 255, 255];
  const MID_SILVER = [238, 234, 246, 255];
  const BOT_ICE = [206, 200, 220, 255];

  const bbox = { x0: 149, y0: 34, x1: 422, y1: 142 };
  renderSupersampled(canvas, scale, bbox, (x, y) => {
    const d = sdUnityWordmark(x, y);
    if (d > 0) return null;
    const t = clamp((y - 38) / 100, 0, 1);
    const col = t < 0.55
      ? lerpColor(TOP_WHITE, MID_SILVER, t / 0.55)
      : lerpColor(MID_SILVER, BOT_ICE, (t - 0.55) / 0.45);
    // Subtle crisp top-edge specular polish
    if (d > -1.1 && y < 62) {
      return lerpColor(col, [255, 255, 255, 255], 0.45);
    }
    return col;
  }, 4);
}

// ============================================================================
// PUBLIC BUILDER 1: CLEAN UNITY LOGO (920x300 HD)
// ============================================================================
export function buildUnityLogoBase() {
  const raw = createCanvas(LOGO_LOGICAL_W * LOGO_SCALE, LOGO_LOGICAL_H * LOGO_SCALE);
  drawUnityCube(raw, LOGO_SCALE);
  drawMadeWithLabel(raw, LOGO_SCALE);
  drawUnityWordmark(raw, LOGO_SCALE);
  // Subtle dark ambient shadow for separation against gothic crimson background
  const withShadow = applySoftDropShadow(raw, 0, 3, 4.5, [12, 2, 6, 150]);
  return { clean: withShadow, mask: raw };
}

// ============================================================================
// PUBLIC BUILDER 2: BITTEN UNITY LOGO (all cracks & blood strictly inside mask!)
// ============================================================================
function verifyPuncturesHitSolidLogo(maskCanvas) {
  const checks = [
    ['upperLeft', BITE_COORDS.upperLeft],
    ['upperRight', BITE_COORDS.upperRight],
    ['lowerLeft', BITE_COORDS.lowerLeft],
    ['lowerRight', BITE_COORDS.lowerRight],
  ];
  for (const [name, pt] of checks) {
    const px = Math.round(pt.x * LOGO_SCALE);
    const py = Math.round(pt.y * LOGO_SCALE);
    const alpha = maskCanvas.data[(py * maskCanvas.w + px) * 4 + 3];
    if (alpha < 200) {
      throw new Error(
        `Bite alignment check FAILED for ${name} at logical (${pt.x}, ${pt.y}) -> pixel (${px}, ${py}): alpha=${alpha} (< 200)`,
      );
    }
  }
}

export function buildUnityLogoBitten(cleanCanvas, maskCanvas) {
  verifyPuncturesHitSolidLogo(maskCanvas);

  const c = createCanvas(cleanCanvas.w, cleanCanvas.h);
  c.data.set(cleanCanvas.data);

  const upperBites = [BITE_COORDS.upperLeft, BITE_COORDS.upperRight];
  const lowerBites = [BITE_COORDS.lowerLeft, BITE_COORDS.lowerRight];

  const CRACK_DARK = [26, 3, 9, 255];
  const BLOOD_ABYSS = [38, 2, 8, 255];
  const BLOOD_DEEP = [104, 6, 18, 255];
  const BLOOD_CORE = [174, 14, 30, 255];
  const BLOOD_BRIGHT = [226, 32, 48, 255];
  const BLOOD_GLINT = [255, 168, 174, 240];

  // Deterministic crack rays radiating from each upper puncture (strictly masked inside solid letters/cube!)
  const upperCrackSets = [
    [
      [[0, 0], [-4.5, -9.5], [-6.0, -16.0]],
      [[0, 0], [3.5, -7.0], [5.0, -13.5]],
      [[0, 0], [-4.0, 8.5], [-5.5, 16.5]],
      [[0, 0], [4.0, 9.5], [2.5, 18.0]],
      [[0, 0], [-6.5, 1.5]],
    ],
    [
      [[0, 0], [-5.0, -11.0], [-10.5, -16.5]],
      [[0, 0], [5.5, -10.0], [11.5, -14.5]],
      [[0, 0], [-4.0, 10.5], [-6.0, 20.0]],
      [[0, 0], [4.5, 11.5], [7.5, 22.0]],
      [[0, 0], [6.5, -1.5], [14.0, -5.5]],
    ],
  ];

  // 1. Confined blood stain + fracture cracks inside the solid logo mask
  upperBites.forEach((b, idx) => {
    const cracks = upperCrackSets[idx];
    const bbox = { x0: b.x - 24, y0: b.y - 24, x1: b.x + 24, y1: b.y + 32 };

    blendInsideMask(c, maskCanvas, LOGO_SCALE, bbox, (x, y) => {
      const dx = x - b.x;
      const dy = y - b.y;
      const ang = Math.atan2(dy, dx);
      // Subtle organic irregularity around the circular stain
      const wobble = 1.0 + 0.16 * Math.sin(ang * 3 + idx * 1.7) + 0.10 * Math.cos(ang * 5 - idx);
      const dist = Math.hypot(dx, dy * 0.88) / wobble;

      // Check fracture crack lines first
      let dCrack = 999;
      for (const poly of cracks) {
        for (let k = 0; k < poly.length - 1; k++) {
          const dSeg = sdSegment(dx, dy, poly[k][0], poly[k][1], poly[k + 1][0], poly[k + 1][1]);
          if (dSeg < dCrack) dCrack = dSeg;
        }
      }

      // Soft crimson stain soaking into the letter/cube surface
      let col = null;
      if (dist < 17.5) {
        const stainT = clamp(1 - dist / 17.5, 0, 1);
        const stainAlpha = smoothstep(0, 1, stainT) * 230;
        const base = dist < 7.0
          ? BLOOD_DEEP
          : (dist < 12.0 ? BLOOD_CORE : BLOOD_BRIGHT);
        col = [base[0], base[1], base[2], stainAlpha];
      }

      // Downward wet blood streak confined to letter body
      if (dy > 0 && dy < 28 && Math.abs(dx) < 5.5) {
        const halfW = lerp(4.2, 1.8, dy / 28) + 0.45 * Math.sin(dy * 0.45);
        if (Math.abs(dx) < halfW) {
          const edge = smoothstep(halfW, halfW - 1.1, Math.abs(dx));
          const streakCol = dx < -0.5 ? BLOOD_BRIGHT : BLOOD_CORE;
          col = [streakCol[0], streakCol[1], streakCol[2], Math.max(col ? col[3] : 0, edge * 240)];
        }
      }

      // Crisp dark fracture cracks radiating from the fang puncture
      const crackRadius = lerp(0.95, 0.32, clamp(Math.hypot(dx, dy) / 22, 0, 1));
      if (dCrack < crackRadius) {
        return CRACK_DARK;
      }

      return col;
    }, 4);

    // 2. Deep puncture crater + glossy wet crimson rim directly on the impact point (strictly inside mask)
    const craterBox = { x0: b.x - 10, y0: b.y - 10, x1: b.x + 10, y1: b.y + 14 };
    blendInsideMask(c, maskCanvas, LOGO_SCALE, craterBox, (x, y) => {
      const dx = x - b.x;
      const dy = y - b.y;
      const r = Math.hypot(dx, dy * 0.92);
      if (r < 3.4) {
        return lerpColor(BLOOD_ABYSS, BLOOD_DEEP, smoothstep(1.8, 3.4, r));
      }
      if (r < 6.4) {
        const rim = lerpColor(BLOOD_DEEP, BLOOD_BRIGHT, smoothstep(3.4, 5.4, r));
        // Glossy wet highlight on upper-left lip of wound
        const glintD = Math.hypot(dx + 2.0, dy + 2.0);
        if (glintD < 1.7) return lerpColor(rim, BLOOD_GLINT, smoothstep(1.7, 0.3, glintD));
        const alpha = smoothstep(6.4, 4.9, r) * 250;
        return [rim[0], rim[1], rim[2], alpha];
      }
      return null;
    }, 4);
  });

  // 3. Lower fang puncture craters (smaller, crisp, confined strictly inside 'u' bowl and 'n' foot)
  lowerBites.forEach((b, idx) => {
    const bbox = { x0: b.x - 14, y0: b.y - 14, x1: b.x + 14, y1: b.y + 14 };
    const cracks = [
      [[0, 0], [-5.5, -5.0], [-9.5, -7.5]],
      [[0, 0], [5.5, -4.5], [9.0, -7.5]],
      [[0, 0], [-4.5, 4.5]],
      [[0, 0], [4.5, 4.0]],
    ];

    blendInsideMask(c, maskCanvas, LOGO_SCALE, bbox, (x, y) => {
      const dx = x - b.x;
      const dy = y - b.y;
      const r = Math.hypot(dx, dy);

      let dCrack = 999;
      for (const poly of cracks) {
        for (let k = 0; k < poly.length - 1; k++) {
          const dSeg = sdSegment(dx, dy, poly[k][0], poly[k][1], poly[k + 1][0], poly[k + 1][1]);
          if (dSeg < dCrack) dCrack = dSeg;
        }
      }

      if (r < 2.5) return lerpColor(BLOOD_ABYSS, BLOOD_DEEP, smoothstep(1.3, 2.5, r));
      if (r < 4.8) {
        const rim = lerpColor(BLOOD_DEEP, BLOOD_BRIGHT, smoothstep(2.5, 4.1, r));
        const glintD = Math.hypot(dx + 1.5, dy + 1.3);
        if (glintD < 1.3) return lerpColor(rim, BLOOD_GLINT, smoothstep(1.3, 0.2, glintD));
        return [rim[0], rim[1], rim[2], 245];
      }

      if (dCrack < 0.65 && r < 10.5) return CRACK_DARK;

      const wobble = 1 + 0.14 * Math.sin(Math.atan2(dy, dx) * 4 + idx);
      const dr = r / wobble;
      if (dr < 10.5) {
        const a = smoothstep(10.5, 4.5, dr) * 210;
        const col = dr < 7.0 ? BLOOD_CORE : BLOOD_BRIGHT;
        return [col[0], col[1], col[2], a];
      }
      return null;
    }, 4);
  });

  return c;
}
