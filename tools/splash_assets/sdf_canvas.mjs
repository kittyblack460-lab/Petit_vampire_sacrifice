// Pure-Node.js analytical 2D SDF vector & supersampled rasterizer (zero dependencies).
// Used by tools/generate_splash_assets.mjs for crisp, anti-aliased HD splash sprites.

export function clamp(v, lo, hi) {
  return v < lo ? lo : (v > hi ? hi : v);
}

export function lerp(a, b, t) {
  return a + (b - a) * t;
}

export function smoothstep(edge0, edge1, x) {
  const t = clamp((x - edge0) / (edge1 - edge0), 0, 1);
  return t * t * (3 - 2 * t);
}

export function lerpColor(c0, c1, t) {
  const u = clamp(t, 0, 1);
  return [
    lerp(c0[0], c1[0], u),
    lerp(c0[1], c1[1], u),
    lerp(c0[2], c1[2], u),
    lerp(c0[3] ?? 255, c1[3] ?? 255, u),
  ];
}

// Straight-alpha over blend onto RGBA8 canvas
export function blendPx(c, x, y, r, g, b, a) {
  if (x < 0 || y < 0 || x >= c.w || y >= c.h || a <= 0.001) return;
  const i = (y * c.w + x) * 4;
  const srcA = clamp(a / 255, 0, 1);
  if (srcA >= 0.999) {
    c.data[i] = clamp(Math.round(r), 0, 255);
    c.data[i + 1] = clamp(Math.round(g), 0, 255);
    c.data[i + 2] = clamp(Math.round(b), 0, 255);
    c.data[i + 3] = 255;
    return;
  }
  const dstA = c.data[i + 3] / 255;
  const outA = srcA + dstA * (1 - srcA);
  if (outA <= 0.0001) return;
  const inv = 1 / outA;
  c.data[i] = clamp(Math.round((r * srcA + c.data[i] * dstA * (1 - srcA)) * inv), 0, 255);
  c.data[i + 1] = clamp(Math.round((g * srcA + c.data[i + 1] * dstA * (1 - srcA)) * inv), 0, 255);
  c.data[i + 2] = clamp(Math.round((b * srcA + c.data[i + 2] * dstA * (1 - srcA)) * inv), 0, 255);
  c.data[i + 3] = clamp(Math.round(outA * 255), 0, 255);
}

// ============================================================================
// 2D SIGNED DISTANCE PRIMITIVES (< 0 inside, > 0 outside)
// ============================================================================
export function sdCircle(px, py, cx, cy, r) {
  return Math.hypot(px - cx, py - cy) - r;
}

export function sdEllipse(px, py, cx, cy, rx, ry) {
  const dx = (px - cx) / rx;
  const dy = (py - cy) / ry;
  const k0 = Math.hypot(dx, dy);
  if (k0 < 1e-6) return -Math.min(rx, ry);
  const k1 = Math.hypot(dx / rx, dy / ry);
  return (k0 * (k0 - 1)) / Math.max(1e-6, k1);
}

export function sdBox(px, py, cx, cy, hx, hy) {
  const qx = Math.abs(px - cx) - hx;
  const qy = Math.abs(py - cy) - hy;
  return Math.hypot(Math.max(qx, 0), Math.max(qy, 0)) + Math.min(Math.max(qx, qy), 0);
}

export function sdRoundedBox(px, py, cx, cy, hx, hy, r) {
  const rr = Math.min(r, hx, hy);
  return sdBox(px, py, cx, cy, hx - rr, hy - rr) - rr;
}

export function sdSegment(px, py, ax, ay, bx, by) {
  const pax = px - ax;
  const pay = py - ay;
  const bax = bx - ax;
  const bay = by - ay;
  const denom = bax * bax + bay * bay;
  const h = denom > 1e-8 ? clamp((pax * bax + pay * bay) / denom, 0, 1) : 0;
  return Math.hypot(pax - bax * h, pay - bay * h);
}

// Sharp flat-ended bar from (ax, ay) to (bx, by) with full width `thickness`
export function sdOrientedBox(px, py, ax, ay, bx, by, thickness) {
  const dx = bx - ax;
  const dy = by - ay;
  const len = Math.hypot(dx, dy);
  if (len < 1e-6) return Math.hypot(px - ax, py - ay) - thickness * 0.5;
  const ux = dx / len;
  const uy = dy / len;
  const mx = (ax + bx) * 0.5;
  const my = (ay + by) * 0.5;
  const rx = px - mx;
  const ry = py - my;
  const lx = rx * ux + ry * uy;
  const ly = -rx * uy + ry * ux;
  return sdBox(lx, ly, 0, 0, len * 0.5, thickness * 0.5);
}

// Exact signed distance to an arbitrary closed simple polygon (pts = [[x,y], ...])
export function sdPolygon(px, py, pts) {
  const n = pts.length;
  let d2 = Infinity;
  let s = 1;
  for (let i = 0, j = n - 1; i < n; j = i++) {
    const xi = pts[i][0], yi = pts[i][1];
    const xj = pts[j][0], yj = pts[j][1];
    const ex = xj - xi;
    const ey = yj - yi;
    const wx = px - xi;
    const wy = py - yi;
    const eLen2 = ex * ex + ey * ey;
    const t = eLen2 > 1e-8 ? clamp((wx * ex + wy * ey) / eLen2, 0, 1) : 0;
    const bx = wx - ex * t;
    const by = wy - ey * t;
    const cand = bx * bx + by * by;
    if (cand < d2) d2 = cand;

    const c1 = py >= yi;
    const c2 = py < yj;
    const c3 = ex * wy > ey * wx;
    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
  }
  return s * Math.sqrt(d2);
}

// Circular arc band (flat radial ends) between angles a0 and a1 (radians, a0 <= a1)
// Center (cx, cy), inner radius rIn, outer radius rOut
export function sdAnnularArc(px, py, cx, cy, rIn, rOut, a0, a1) {
  const dx = px - cx;
  const dy = py - cy;
  const r = Math.hypot(dx, dy);
  const midA = (a0 + a1) * 0.5;
  const halfSpan = (a1 - a0) * 0.5;
  // Rotate point so arc is symmetric around +X axis
  const c = Math.cos(-midA);
  const s = Math.sin(-midA);
  const rx = dx * c - dy * s;
  const ry = Math.abs(dx * s + dy * c);
  const ang = Math.atan2(ry, rx);

  if (ang <= halfSpan) {
    return Math.max(r - rOut, rIn - r);
  }
  // Distance to closest end cap segment along angle = halfSpan from rIn to rOut
  const ex = Math.cos(halfSpan);
  const ey = Math.sin(halfSpan);
  const proj = clamp(rx * ex + ry * ey, rIn, rOut);
  return Math.hypot(rx - ex * proj, ry - ey * proj);
}

// Quadratic Bezier distance via analytical polyline subdivision (16 segments)
export function sdQuadBezier(px, py, ax, ay, bx, by, cx, cy, steps = 16) {
  let best = Infinity;
  let prevX = ax;
  let prevY = ay;
  for (let i = 1; i <= steps; i++) {
    const t = i / steps;
    const inv = 1 - t;
    const x = inv * inv * ax + 2 * inv * t * bx + t * t * cx;
    const y = inv * inv * ay + 2 * inv * t * by + t * t * cy;
    const d = sdSegment(px, py, prevX, prevY, x, y);
    if (d < best) best = d;
    prevX = x;
    prevY = y;
  }
  return best;
}

// ============================================================================
// SUPERSAMPLED RASTERIZER & MASK-CONSTRAINED BLENDING
// ============================================================================

/**
 * Supersampled rasterization into RGBA8 canvas `c`.
 * `evalFn(lx, ly)` operates in logical coordinates (pixel coords / scale)
 * and returns null or [r, g, b, a] (0..255).
 * `bbox` is in logical coordinates: { x0, y0, x1, y1 }.
 */
export function renderSupersampled(c, scale, bbox, evalFn, ssaa = 4) {
  const px0 = clamp(Math.floor(bbox.x0 * scale) - 1, 0, c.w - 1);
  const py0 = clamp(Math.floor(bbox.y0 * scale) - 1, 0, c.h - 1);
  const px1 = clamp(Math.ceil(bbox.x1 * scale) + 1, 0, c.w - 1);
  const py1 = clamp(Math.ceil(bbox.y1 * scale) + 1, 0, c.h - 1);
  const invScale = 1 / scale;
  const invN = 1 / (ssaa * ssaa);

  for (let py = py0; py <= py1; py++) {
    for (let px = px0; px <= px1; px++) {
      let accR = 0;
      let accG = 0;
      let accB = 0;
      let accA = 0;
      for (let sy = 0; sy < ssaa; sy++) {
        const ly = (py + (sy + 0.5) / ssaa) * invScale;
        for (let sx = 0; sx < ssaa; sx++) {
          const lx = (px + (sx + 0.5) / ssaa) * invScale;
          const col = evalFn(lx, ly);
          if (col && col[3] > 0.001) {
            const a = clamp(col[3] / 255, 0, 1);
            accR += col[0] * a;
            accG += col[1] * a;
            accB += col[2] * a;
            accA += a;
          }
        }
      }
      if (accA > 0.0005) {
        const outA = accA * invN;
        const r = accR / accA;
        const g = accG / accA;
        const b = accB / accA;
        blendPx(c, px, py, r, g, b, outA * 255);
      }
    }
  }
}

/**
 * Same as renderSupersampled, but confines output strictly inside the existing alpha
 * of `maskCanvas` so cracks, blood stains, and splatter never leak into transparent space.
 */
export function blendInsideMask(c, maskCanvas, scale, bbox, evalFn, ssaa = 4) {
  const px0 = clamp(Math.floor(bbox.x0 * scale) - 1, 0, c.w - 1);
  const py0 = clamp(Math.floor(bbox.y0 * scale) - 1, 0, c.h - 1);
  const px1 = clamp(Math.ceil(bbox.x1 * scale) + 1, 0, c.w - 1);
  const py1 = clamp(Math.ceil(bbox.y1 * scale) + 1, 0, c.h - 1);
  const invScale = 1 / scale;
  const invN = 1 / (ssaa * ssaa);

  for (let py = py0; py <= py1; py++) {
    for (let px = px0; px <= px1; px++) {
      const maskA = maskCanvas.data[(py * maskCanvas.w + px) * 4 + 3] / 255;
      if (maskA <= 0.01) continue;

      let accR = 0;
      let accG = 0;
      let accB = 0;
      let accA = 0;
      for (let sy = 0; sy < ssaa; sy++) {
        const ly = (py + (sy + 0.5) / ssaa) * invScale;
        for (let sx = 0; sx < ssaa; sx++) {
          const lx = (px + (sx + 0.5) / ssaa) * invScale;
          const col = evalFn(lx, ly);
          if (col && col[3] > 0.001) {
            const a = clamp(col[3] / 255, 0, 1);
            accR += col[0] * a;
            accG += col[1] * a;
            accB += col[2] * a;
            accA += a;
          }
        }
      }
      if (accA > 0.0005) {
        const outA = accA * invN * maskA;
        const r = accR / accA;
        const g = accG / accA;
        const b = accB / accA;
        blendPx(c, px, py, r, g, b, outA * 255);
      }
    }
  }
}

/**
 * Adds a subtle, smooth drop-shadow behind an existing RGBA8 canvas (returns new canvas).
 */
export function applySoftDropShadow(src, offsetX, offsetY, radius, shadowCol) {
  const dst = { w: src.w, h: src.h, data: new Uint8Array(src.w * src.h * 4) };
  const rInt = Math.ceil(radius);
  const sigma = Math.max(0.6, radius * 0.45);
  const kernel = [];
  let kSum = 0;
  for (let k = -rInt; k <= rInt; k++) {
    const w = Math.exp(-(k * k) / (2 * sigma * sigma));
    kernel.push(w);
    kSum += w;
  }
  for (let k = 0; k < kernel.length; k++) kernel[k] /= kSum;

  // Separable Gaussian blur of alpha channel
  const tmp = new Float32Array(src.w * src.h);
  for (let y = 0; y < src.h; y++) {
    for (let x = 0; x < src.w; x++) {
      let sum = 0;
      for (let k = -rInt; k <= rInt; k++) {
        const sx = clamp(x + k, 0, src.w - 1);
        sum += src.data[(y * src.w + sx) * 4 + 3] * kernel[k + rInt];
      }
      tmp[y * src.w + x] = sum;
    }
  }
  const shAlpha = (shadowCol[3] ?? 255) / 255;
  for (let y = 0; y < src.h; y++) {
    const syBase = y - Math.round(offsetY);
    for (let x = 0; x < src.w; x++) {
      const sxBase = x - Math.round(offsetX);
      if (sxBase < 0 || sxBase >= src.w) continue;
      let sum = 0;
      for (let k = -rInt; k <= rInt; k++) {
        const sy = syBase + k;
        if (sy >= 0 && sy < src.h) {
          sum += tmp[sy * src.w + sxBase] * kernel[k + rInt];
        }
      }
      const a = sum * shAlpha;
      if (a > 0.5) {
        blendPx(dst, x, y, shadowCol[0], shadowCol[1], shadowCol[2], a);
      }
    }
  }
  // Composite original crisp foreground on top
  for (let y = 0; y < src.h; y++) {
    for (let x = 0; x < src.w; x++) {
      const i = (y * src.w + x) * 4;
      const a = src.data[i + 3];
      if (a > 0) blendPx(dst, x, y, src.data[i], src.data[i + 1], src.data[i + 2], a);
    }
  }
  return dst;
}
