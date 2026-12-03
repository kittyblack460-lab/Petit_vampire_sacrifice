#!/usr/bin/env node
// Vampire Ascension — HD Anti-Aliased Animated Splash Screen Asset Generator
// Zero external dependencies (Node.js built-in fs, path, zlib).
// Generates 6 crisp HD sprites under Assets/Resources/GothicArt/Splash/:
//   - splash_unity_logo.png   (920x300, authentic isometric Made with Unity logo)
//   - splash_unity_bitten.png (920x300, bitten/cracked & bleeding Unity logo, masked inside strokes)
//   - splash_fangs_upper.png  (680x320, razor-sharp curved upper vampire fangs + incisors)
//   - splash_fangs_lower.png  (560x208, razor-sharp curved lower vampire fangs + incisors)
//   - splash_eyes.png         (440x120, glowing crimson feline slit-pupil eyes)
//   - splash_crimson_glow.png (256x256, smooth radial crimson atmospheric/shockwave glow)
//
// Optional preview sheet:
//   node tools/generate_splash_assets.mjs --preview <output_dir>

import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { writePng, createCanvas, fillRect, blit } from './splash_assets/canvas.mjs';
import { blendPx } from './splash_assets/sdf_canvas.mjs';
import {
  LOGO_LOGICAL_W,
  LOGO_LOGICAL_H,
  LOGO_SCALE,
  BITE_COORDS,
  buildUnityLogoBase,
  buildUnityLogoBitten,
} from './splash_assets/unity_logo.mjs';
import {
  FANG_SCALE,
  UPPER_TIP_Y,
  LOWER_TIP_Y,
  buildUpperFangs,
  buildLowerFangs,
  buildVampireEyes,
  buildCrimsonGlow,
} from './splash_assets/vampire_parts.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'Splash');

function parsePreviewDir(argv) {
  const idx = argv.indexOf('--preview');
  if (idx >= 0 && argv[idx + 1]) return path.resolve(argv[idx + 1]);
  return null;
}

// Blit with optional alpha multiplier (for composing the radial glow in previews)
function blitScaledAlpha(dst, src, ox, oy, dstW, dstH, alphaMul = 1.0) {
  for (let y = 0; y < dstH; y++) {
    const sy = Math.min(src.h - 1, Math.floor((y / dstH) * src.h));
    for (let x = 0; x < dstW; x++) {
      const sx = Math.min(src.w - 1, Math.floor((x / dstW) * src.w));
      const i = (sy * src.w + sx) * 4;
      const a = src.data[i + 3] * alphaMul;
      if (a > 0.5) blendPx(dst, ox + x, oy + y, src.data[i], src.data[i + 1], src.data[i + 2], a);
    }
  }
}

function writePreviewSheet(previewDir, sprites) {
  const { logo, bitten, upper, lower, eyes, glow } = sprites;

  // Composite impact preview at full 1280x720 (exact 2x of 640x360 Unity stage!)
  const S = 2;
  const stageW = 640 * S;
  const stageH = 360 * S;
  const logoX = 90 * S;
  const logoY = 115 * S;
  const jawCenterX = (90 + BITE_COORDS.jawCenterX) * S; // 310 * 2 = 620

  // 1) Clean logo frame
  const cleanPrev = createCanvas(stageW, stageH);
  fillRect(cleanPrev, 0, 0, stageW, stageH, [13, 3, 5, 255]); // #0d0305
  blitScaledAlpha(cleanPrev, glow, 140 * S, 45 * S, 360 * S, 270 * S, 0.22);
  blit(cleanPrev, logo, logoX, logoY);
  writePng(path.join(previewDir, 'preview_1_clean.png'), cleanPrev.w, cleanPrev.h, cleanPrev.data);

  // 2) Impact bite frame (verifies 1:1 pixel alignment of all 4 fang tips onto punctures!)
  const bitePrev = createCanvas(stageW, stageH);
  fillRect(bitePrev, 0, 0, stageW, stageH, [13, 3, 5, 255]);
  blitScaledAlpha(bitePrev, glow, 90 * S, 30 * S, 460 * S, 300 * S, 0.42);
  blit(bitePrev, eyes, jawCenterX - Math.floor(eyes.w / 2), 14 * S);
  blit(bitePrev, bitten, logoX, logoY);
  // Upper tip at y = UPPER_TIP_Y * FANG_SCALE lands on (logoY + upperLeft.y * LOGO_SCALE)
  const upperBiteY = logoY + BITE_COORDS.upperLeft.y * LOGO_SCALE - UPPER_TIP_Y * FANG_SCALE;
  const lowerBiteY = logoY + BITE_COORDS.lowerLeft.y * LOGO_SCALE - LOWER_TIP_Y * FANG_SCALE;
  blit(bitePrev, upper, jawCenterX - Math.floor(upper.w / 2), upperBiteY);
  blit(bitePrev, lower, jawCenterX - Math.floor(lower.w / 2), lowerBiteY);
  writePng(path.join(previewDir, 'preview_2_bite_impact.png'), bitePrev.w, bitePrev.h, bitePrev.data);

  // 3) Post-bite withdrawn frame (bitten logo clearly revealed)
  const afterPrev = createCanvas(stageW, stageH);
  fillRect(afterPrev, 0, 0, stageW, stageH, [13, 3, 5, 255]);
  blitScaledAlpha(afterPrev, glow, 110 * S, 40 * S, 420 * S, 280 * S, 0.34);
  blit(afterPrev, bitten, logoX, logoY);
  writePng(path.join(previewDir, 'preview_3_bitten_reveal.png'), afterPrev.w, afterPrev.h, afterPrev.data);
}

function main() {
  const previewDir = parsePreviewDir(process.argv.slice(2));

  const { clean: logo, mask: logoMask } = buildUnityLogoBase();
  const bitten = buildUnityLogoBitten(logo, logoMask);
  const upper = buildUpperFangs();
  const lower = buildLowerFangs();
  const eyes = buildVampireEyes();
  const glow = buildCrimsonGlow(256);

  writePng(path.join(OUT_DIR, 'splash_unity_logo.png'), logo.w, logo.h, logo.data);
  writePng(path.join(OUT_DIR, 'splash_unity_bitten.png'), bitten.w, bitten.h, bitten.data);
  writePng(path.join(OUT_DIR, 'splash_fangs_upper.png'), upper.w, upper.h, upper.data);
  writePng(path.join(OUT_DIR, 'splash_fangs_lower.png'), lower.w, lower.h, lower.data);
  writePng(path.join(OUT_DIR, 'splash_eyes.png'), eyes.w, eyes.h, eyes.data);
  writePng(path.join(OUT_DIR, 'splash_crimson_glow.png'), glow.w, glow.h, glow.data);

  if (previewDir) {
    writePreviewSheet(previewDir, { logo, bitten, upper, lower, eyes, glow });
  }

  console.log('Generated HD splash assets:', {
    logo: `${logo.w}x${logo.h} (logical ${LOGO_LOGICAL_W}x${LOGO_LOGICAL_H})`,
    bitten: `${bitten.w}x${bitten.h}`,
    upper: `${upper.w}x${upper.h} (tipY=${UPPER_TIP_Y})`,
    lower: `${lower.w}x${lower.h} (tipY=${LOWER_TIP_Y})`,
    eyes: `${eyes.w}x${eyes.h}`,
    glow: `${glow.w}x${glow.h}`,
    stageMetrics: {
      jawCenterX: 90 + BITE_COORDS.jawCenterX,
      upperBiteY: 115 + BITE_COORDS.upperLeft.y - UPPER_TIP_Y,
      lowerBiteY: 115 + BITE_COORDS.lowerLeft.y - LOWER_TIP_Y,
      upperLeftWound: [90 + BITE_COORDS.upperLeft.x, 115 + BITE_COORDS.upperLeft.y],
      upperRightWound: [90 + BITE_COORDS.upperRight.x, 115 + BITE_COORDS.upperRight.y],
      lowerLeftWound: [90 + BITE_COORDS.lowerLeft.x, 115 + BITE_COORDS.lowerLeft.y],
      lowerRightWound: [90 + BITE_COORDS.lowerRight.x, 115 + BITE_COORDS.lowerRight.y],
    },
    previewDir: previewDir || '(none)',
  });
}

main();
