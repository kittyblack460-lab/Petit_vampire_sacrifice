// Crimson Campus — Animated Original Blood Drop Generator
// Preserves the EXACT original glossy 3-tone ruby blood droplet from UiIconService.cs
// (#881337, #e11d48, #fb7185, #ffffff, #0d0514 outline) on a crisp 32x32 pixel grid
// and generates 8 seamless animation frames:
//   - Assets/Resources/GothicArt/UI/icon_blood_f0.png .. icon_blood_f7.png
//   - DesignProposals/BloodCurrency/blood_original_animated.gif (preview GIF)
//   - DesignProposals/BloodCurrency/blood_original_anim_sheet.png (verification strip)

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { writePng, clamp } from './landing_extractor/image_utils.mjs';
import { writeGif } from './gif_encoder.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const UI_OUT_DIR = path.join(ROOT, 'Assets/Resources/GothicArt/UI');
const DESIGN_DIR = path.join(ROOT, 'DesignProposals/BloodCurrency');
const ARTIFACT_DIR = '/Users/maxime/.gemini/antigravity/brain/71372e89-86e8-42da-9b0c-74b154a85220';

const SIZE = 32;
const FRAME_COUNT = 8;

// Exact palette from UiIconService.cs ("blood") + CharacterSpriteCommon.OutlineCol
const COL_OUTLINE = [13, 5, 20];    // #0d0514
const COL_DARK    = [136, 19, 55];  // #881337
const COL_MID     = [225, 29, 72];  // #e11d48
const COL_HI      = [251, 113, 133];// #fb7185
const COL_WHITE   = [255, 255, 255];// #ffffff

function setPx(buf, w, h, x, y, rgb, a = 255) {
  if (x < 0 || y < 0 || x >= w || y >= h) return;
  const i = (y * w + x) * 4;
  buf[i] = rgb[0]; buf[i + 1] = rgb[1]; buf[i + 2] = rgb[2]; buf[i + 3] = a;
}

function blendPx(buf, size, x, y, r, g, b, a) {
  const ix = Math.round(x), iy = Math.round(y);
  if (ix < 0 || iy < 0 || ix >= size || iy >= size || a <= 0) return;
  const i = (iy * size + ix) * 4;
  const sa = clamp(a, 0, 1);
  if (buf[i + 3] === 0) {
    buf[i] = clamp(Math.round(r), 0, 255);
    buf[i + 1] = clamp(Math.round(g), 0, 255);
    buf[i + 2] = clamp(Math.round(b), 0, 255);
    buf[i + 3] = clamp(Math.round(sa * 255), 0, 255);
  } else {
    buf[i] = clamp(Math.round(buf[i] * (1 - sa) + r * sa), 0, 255);
    buf[i + 1] = clamp(Math.round(buf[i + 1] * (1 - sa) + g * sa), 0, 255);
    buf[i + 2] = clamp(Math.round(buf[i + 2] * (1 - sa) + b * sa), 0, 255);
    buf[i + 3] = Math.max(buf[i + 3], clamp(Math.round(sa * 255), 0, 255));
  }
}

/**
 * Reproduce the EXACT 16x16 procedural blood droplet from UiIconService.cs
 * (Unity y=0 at bottom -> converted to top-down PNG coordinates yPng = 15 - yUnity).
 */
function buildOriginal16x16() {
  const W = 16, H = 16;
  const buf = new Uint8Array(W * H * 4);
  const putUnity = (ux, uy, rgb) => setPx(buf, W, H, ux, H - 1 - uy, rgb, 255);

  const fillCircle = (cx, cy, r, rgb) => {
    const r2 = r * r;
    for (let uy = 0; uy < H; uy++) {
      for (let ux = 0; ux < W; ux++) {
        const dx = (ux + 0.5) - cx;
        const dy = (uy + 0.5) - cy;
        if (dx * dx + dy * dy <= r2) putUnity(ux, uy, rgb);
      }
    }
  };
  const fillRect = (x, y, rw, rh, rgb) => {
    for (let dy = 0; dy < rh; dy++) {
      for (let dx = 0; dx < rw; dx++) putUnity(x + dx, y + dy, rgb);
    }
  };

  // Exact drawing calls from UiIconService.cs lines 39-49
  fillCircle(8.0, 5.5, 4.5, COL_MID);
  fillRect(5, 8, 6, 2, COL_MID);
  fillRect(6, 10, 4, 2, COL_MID);
  fillRect(7, 12, 2, 2, COL_HI);
  // Bottom shadow crescent
  fillRect(5, 2, 6, 2, COL_DARK);
  fillRect(10, 4, 2, 3, COL_DARK);
  // Specular highlight
  fillRect(5, 5, 2, 3, COL_HI);
  putUnity(5, 7, COL_WHITE);
  putUnity(6, 6, COL_WHITE);

  // AddPixelOutline (exact 4-neighbor pass from PixelDraw.cs)
  const copy = new Uint8Array(buf);
  const dirs = [[-1, 0], [1, 0], [0, -1], [0, 1]];
  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      const i = (y * W + x) * 4;
      if (copy[i + 3] >= 191) continue;
      for (const [dx, dy] of dirs) {
        const nx = x + dx, ny = y + dy;
        if (nx >= 0 && nx < W && ny >= 0 && ny < H && copy[(ny * W + nx) * 4 + 3] >= 191) {
          setPx(buf, W, H, x, y, COL_OUTLINE, 255);
          break;
        }
      }
    }
  }
  return buf;
}

/**
 * Upscale 16x16 -> 32x32 exact nearest-neighbor (preserves 100% of original pixel look).
 */
function upscale2x(src16) {
  const out = new Uint8Array(SIZE * SIZE * 4);
  for (let y = 0; y < 16; y++) {
    for (let x = 0; x < 16; x++) {
      const si = (y * 16 + x) * 4;
      if (src16[si + 3] === 0) continue;
      for (let dy = 0; dy < 2; dy++) {
        for (let dx = 0; dx < 2; dx++) {
          const di = ((y * 2 + dy) * SIZE + (x * 2 + dx)) * 4;
          out[di] = src16[si]; out[di + 1] = src16[si + 1];
          out[di + 2] = src16[si + 2]; out[di + 3] = src16[si + 3];
        }
      }
    }
  }
  return out;
}

function drawMiniStar(buf, size, cx, cy, stage, tint = 'ruby') {
  if (stage <= 0) return;
  const outer = tint === 'gold' ? [250, 212, 114] : [255, 116, 148];
  const mid = tint === 'gold' ? [255, 240, 188] : [255, 200, 216];
  const core = [255, 252, 254];
  if (stage === 1) {
    blendPx(buf, size, cx, cy, outer[0], outer[1], outer[2], 0.90);
    return;
  }
  if (stage === 2) {
    blendPx(buf, size, cx, cy, core[0], core[1], core[2], 1.0);
    blendPx(buf, size, cx - 1, cy, outer[0], outer[1], outer[2], 0.84);
    blendPx(buf, size, cx + 1, cy, outer[0], outer[1], outer[2], 0.84);
    blendPx(buf, size, cx, cy - 1, outer[0], outer[1], outer[2], 0.84);
    blendPx(buf, size, cx, cy + 1, outer[0], outer[1], outer[2], 0.84);
    return;
  }
  // stage === 3: crisp 5px eternal-style gleam
  blendPx(buf, size, cx, cy, core[0], core[1], core[2], 1.0);
  blendPx(buf, size, cx - 1, cy, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx + 1, cy, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx, cy - 1, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx, cy + 1, mid[0], mid[1], mid[2], 0.95);
  blendPx(buf, size, cx - 2, cy, outer[0], outer[1], outer[2], 0.72);
  blendPx(buf, size, cx + 2, cy, outer[0], outer[1], outer[2], 0.72);
  blendPx(buf, size, cx, cy - 2, outer[0], outer[1], outer[2], 0.72);
  blendPx(buf, size, cx, cy + 2, outer[0], outer[1], outer[2], 0.72);
}

/**
 * Build one of 8 crisp animated frames from the exact 32x32 original blood drop:
 * - Zero silhouette distortion: exact original icon with crisp 1px breathing levitation
 * - Organic two-beat vampire heartbeat crimson radiance inside the droplet
 * - Pixel-grid-aligned glossy diagonal sheen gliding across the liquid ruby body
 * - Staggered twinkling ruby & gold pixel sparkles matching the Eternal Rose aesthetic
 */
function buildAnimatedFrame(base32, f, total) {
  const p = f / total;
  const beat1 = Math.exp(-Math.pow((p - 0.16) / 0.11, 2));
  const beat2 = 0.55 * Math.exp(-Math.pow((p - 0.40) / 0.10, 2));
  const pulse = clamp(beat1 + beat2, 0, 1);

  // Subtle crisp 1px vertical breathing bob (stays razor-sharp with zero distortion)
  const shiftY = (f === 1 || f === 2 || f === 3) ? -1 : 0;

  const out = new Uint8Array(SIZE * SIZE * 4);
  for (let y = 0; y < SIZE; y++) {
    const sy = y - shiftY;
    if (sy < 0 || sy >= SIZE) continue;
    for (let x = 0; x < SIZE; x++) {
      const si = (sy * SIZE + x) * 4;
      if (base32[si + 3] === 0) continue;
      const di = (y * SIZE + x) * 4;
      out[di] = base32[si]; out[di + 1] = base32[si + 1];
      out[di + 2] = base32[si + 2]; out[di + 3] = base32[si + 3];
    }
  }

  // Pixel-grid-aligned (2px block) diagonal glossy sheen + inner crimson heartbeat
  const sweepPos = -2 + p * 34;
  for (let y = 0; y < SIZE; y++) {
    for (let x = 0; x < SIZE; x++) {
      const i = (y * SIZE + x) * 4;
      if (out[i + 3] === 0) continue;
      let r = out[i], g = out[i + 1], b = out[i + 2];
      const isOutline = (r <= 25 && g <= 15 && b <= 30);
      if (isOutline) continue;

      // Sample on the original 2x2 pixel grid so shading stays authentic to original pixel art
      const gx = (x >> 1) * 2 + 1;
      const gy = ((y - shiftY) >> 1) * 2 + 1;

      // 1. Breathing inner ruby heartbeat glow
      const distBelly = Math.hypot(gx - 15.5, gy - 20);
      const coreK = Math.max(0, 1 - distBelly / 11.5) * pulse;
      r = clamp(r + coreK * 38, 0, 255);
      g = clamp(g + coreK * 24, 0, 255);
      b = clamp(b + coreK * 30, 0, 255);

      // 2. Crisp glossy sheen sweeping down-right across the ruby drop
      const diag = (gx * 0.85 + gy * 0.95) - 10;
      const dist = Math.abs(diag - sweepPos);
      if (dist < 3.2) {
        const t = 1 - dist / 3.2;
        const k = t * t * 0.48;
        r = clamp(r + (255 - r) * k, 0, 255);
        g = clamp(g + (224 - g) * k, 0, 255);
        b = clamp(b + (235 - b) * k, 0, 255);
      }

      out[i] = Math.round(r);
      out[i + 1] = Math.round(g);
      out[i + 2] = Math.round(b);
    }
  }

  // 3. Staggered twinkling pixel-art stars around the iconic silhouette (matches Eternal Rose!)
  const curve = [1, 2, 3, 2, 1, 0, 0, 0];
  drawMiniStar(out, SIZE, 26, 8 + shiftY, curve[(f + 0) % total], 'ruby');
  drawMiniStar(out, SIZE, 6, 12 + shiftY, curve[(f + 3) % total], 'gold');
  drawMiniStar(out, SIZE, 27, 26, curve[(f + 5) % total], 'ruby');
  // Subtle sparkle pop on the classic white specular highlight during heartbeat peak
  if (f === 1 || f === 2) {
    drawMiniStar(out, SIZE, 11, 17 + shiftY, f === 1 ? 2 : 1, 'ruby');
  }

  return out;
}

function buildPreviewGifAndSheet(frames) {
  // 1. Individual preview GIF (256x256, 8x crisp pixel upscale + HUD-style soft ruby aura)
  const scale = 8;
  const gw = SIZE * scale;
  const gh = SIZE * scale;
  const gifFrames = [];

  for (let f = 0; f < frames.length; f++) {
    const p = f / frames.length;
    const pulse = 0.5 + 0.5 * Math.sin(p * Math.PI * 2);
    const buf = new Uint8Array(gw * gh * 4);
    for (let i = 0; i < gw * gh; i++) {
      buf[i * 4] = 16; buf[i * 4 + 1] = 10; buf[i * 4 + 2] = 20; buf[i * 4 + 3] = 255;
    }
    const cx = gw * 0.5, cy = gh * 0.54, rad = gw * (0.38 + pulse * 0.05);
    for (let y = 0; y < gh; y++) {
      for (let x = 0; x < gw; x++) {
        const d = Math.hypot(x - cx, y - cy) / rad;
        if (d >= 1) continue;
        const a = Math.pow(1 - d, 2.2) * (0.20 + pulse * 0.14);
        const i = (y * gw + x) * 4;
        buf[i] = clamp(Math.round(buf[i] + (235 - buf[i]) * a), 0, 255);
        buf[i + 1] = clamp(Math.round(buf[i + 1] + (24 - buf[i + 1]) * a), 0, 255);
        buf[i + 2] = clamp(Math.round(buf[i + 2] + (68 - buf[i + 2]) * a), 0, 255);
      }
    }
    for (let y = 0; y < SIZE; y++) {
      for (let x = 0; x < SIZE; x++) {
        const si = (y * SIZE + x) * 4;
        const sa = frames[f][si + 3] / 255;
        if (sa <= 0) continue;
        for (let dy = 0; dy < scale; dy++) {
          for (let dx = 0; dx < scale; dx++) {
            const di = ((y * scale + dy) * gw + (x * scale + dx)) * 4;
            buf[di] = Math.round(buf[di] * (1 - sa) + frames[f][si] * sa);
            buf[di + 1] = Math.round(buf[di + 1] * (1 - sa) + frames[f][si + 1] * sa);
            buf[di + 2] = Math.round(buf[di + 2] * (1 - sa) + frames[f][si + 2] * sa);
            buf[di + 3] = 255;
          }
        }
      }
    }
    gifFrames.push(buf);
  }

  // 2. Contact sheet PNG (all 8 frames in a single row at 4x = 128px each)
  const sScale = 4;
  const cell = SIZE * sScale;
  const pad = 8;
  const sw = frames.length * (cell + pad) + pad;
  const sh = cell + pad * 2;
  const sheet = new Uint8Array(sw * sh * 4);
  for (let i = 0; i < sw * sh; i++) {
    sheet[i * 4] = 16; sheet[i * 4 + 1] = 10; sheet[i * 4 + 2] = 20; sheet[i * 4 + 3] = 255;
  }
  for (let f = 0; f < frames.length; f++) {
    const ox = pad + f * (cell + pad);
    const oy = pad;
    for (let y = 0; y < SIZE; y++) {
      for (let x = 0; x < SIZE; x++) {
        const si = (y * SIZE + x) * 4;
        const sa = frames[f][si + 3] / 255;
        if (sa <= 0) continue;
        for (let dy = 0; dy < sScale; dy++) {
          for (let dx = 0; dx < sScale; dx++) {
            const di = ((oy + y * sScale + dy) * sw + (ox + x * sScale + dx)) * 4;
            sheet[di] = Math.round(sheet[di] * (1 - sa) + frames[f][si] * sa);
            sheet[di + 1] = Math.round(sheet[di + 1] * (1 - sa) + frames[f][si + 1] * sa);
            sheet[di + 2] = Math.round(sheet[di + 2] * (1 - sa) + frames[f][si + 2] * sa);
            sheet[di + 3] = 255;
          }
        }
      }
    }
  }

  return { gw, gh, gifFrames, sw, sh, sheet };
}

function main() {
  const orig16 = buildOriginal16x16();
  const base32 = upscale2x(orig16);
  const frames = [];

  for (let f = 0; f < FRAME_COUNT; f++) {
    const frameBuf = buildAnimatedFrame(base32, f, FRAME_COUNT);
    frames.push(frameBuf);
    writePng(path.join(UI_OUT_DIR, `icon_blood_f${f}.png`), SIZE, SIZE, frameBuf);
  }

  const { gw, gh, gifFrames, sw, sh, sheet } = buildPreviewGifAndSheet(frames);
  const gifWorkspace = path.join(DESIGN_DIR, 'blood_original_animated.gif');
  const gifArtifact = path.join(ARTIFACT_DIR, 'blood_original_animated.gif');
  writeGif(gifWorkspace, gw, gh, gifFrames, 11);
  fs.copyFileSync(gifWorkspace, gifArtifact);
  writePng(path.join(DESIGN_DIR, 'blood_original_anim_sheet.png'), sw, sh, sheet);

  console.log(`Generated ${FRAME_COUNT} animated ${SIZE}x${SIZE} frames in ${UI_OUT_DIR}`);
  console.log(`Generated preview GIF: ${gifWorkspace}`);
}

main();
