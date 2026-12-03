#!/usr/bin/env node
// Crimson Campus — "Petit Vampires" Landing Screen Exact Layer Extractor
// Zero external dependencies (Node.js built-in fs, path, zlib).
// Reads ref.bmp (1024x571, topDown=true, art y=0..549) and produces pixel-exact
// layered RGBA PNG assets under Assets/Resources/GothicArt/Landing/ plus
// landing_metrics.json and verification previews in scratch/.

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  W,
  H,
  writePng,
  readRefBmp,
  idx,
  clamp,
  lumOf,
  getRgb,
  setRgba,
  colorDiff,
  floodFillExterior,
  cropMasked,
  alphaComposite,
} from './landing_extractor/image_utils.mjs';
import {
  extractTitleCrest,
  extractCoffinPanel,
  extractBorderFrame,
} from './landing_extractor/layers.mjs';
import {
  buildCleanBackground,
  recolorBackgroundToScarlet,
  neutralizeBorderPurpleFringe,
} from './landing_extractor/background.mjs';
import {
  extractButtons,
  extractCharacters,
  extractHeart,
  createBatFrames,
  createBloodDrop,
  renderPreviews,
} from './landing_extractor_sprites.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_DIR = path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'Landing');
const CHAR_DIR = path.join(OUT_DIR, 'Characters');
const SCRATCH_DIR = '/Users/maxime/.gemini/antigravity/brain/2783a181-3b99-4004-86bb-2187943c3644/scratch';
const REF_BMP = path.join(SCRATCH_DIR, 'ref.bmp');

// ============================================================================
// MAIN PIPELINE
// ============================================================================
function main() {
  const ctx = { W, H, idx, clamp, lumOf, getRgb, setRgba, colorDiff, floodFillExterior, cropMasked, alphaComposite, writePng };
  console.log('[LandingExtractor] Reading', REF_BMP);
  const ref = readRefBmp(REF_BMP);

  console.log('[LandingExtractor] Extracting title crest...');
  const title = extractTitleCrest(ref);

  console.log('[LandingExtractor] Extracting coffin panel...');
  const coffin = extractCoffinPanel(ref);

  console.log('[LandingExtractor] Extracting border frame...');
  const border = extractBorderFrame(ref, coffin.fullMask, title.fullMask);

  console.log('[LandingExtractor] Reconstructing clean background...');
  const bgClean = buildCleanBackground(ref, title.fullMask, border.mask);

  console.log('[LandingExtractor] Extracting & remapping 4x2 button states...');
  const buttons = extractButtons(ref, ctx);

  console.log('[LandingExtractor] Extracting 9 characters x 4 walk frames (all-female chasers)...');
  const chars = extractCharacters(ref, bgClean, border.mask, ctx);

  console.log('[LandingExtractor] Transforming background sky/clouds/horizon to scarlet red...');
  const bgScarlet = recolorBackgroundToScarlet(bgClean, coffin.fullMask, border.mask);
  neutralizeBorderPurpleFringe(border.rgba);

  console.log('[LandingExtractor] Extracting ambient sprites (heart, bats, blood drop)...');
  const heart = extractHeart(ref, ctx);
  const bats = createBatFrames(setRgba);
  const drop = createBloodDrop(setRgba);

  writePng(path.join(OUT_DIR, 'landing_bg_clean.png'), W, H, bgScarlet);
  writePng(path.join(OUT_DIR, 'landing_border_frame.png'), W, H, border.rgba);
  writePng(path.join(OUT_DIR, 'landing_title_crest.png'), title.rect.w, title.rect.h, title.rgba);
  writePng(path.join(OUT_DIR, 'landing_coffin_panel.png'), coffin.rect.w, coffin.rect.h, coffin.rgba);

  for (const [id, b] of Object.entries(buttons)) {
    writePng(path.join(OUT_DIR, `landing_btn_${id}_active.png`), b.rect.w, b.rect.h, b.active);
    writePng(path.join(OUT_DIR, `landing_btn_${id}_dark.png`), b.rect.w, b.rect.h, b.dark);
  }
  for (const [id, c] of Object.entries(chars)) {
    for (let f = 0; f < 4; f++) writePng(path.join(CHAR_DIR, `${id}_f${f}.png`), c.frameSize.w, c.frameSize.h, c.frames[f]);
  }
  writePng(path.join(OUT_DIR, 'landing_heart.png'), heart.rect.w, heart.rect.h, heart.rgba);
  bats.forEach((b, i) => writePng(path.join(OUT_DIR, `landing_bat_f${i}.png`), b.w, b.h, b.rgba));
  writePng(path.join(OUT_DIR, 'landing_blood_drop.png'), drop.w, drop.h, drop.rgba);

  const metrics = {
    canvas: { w: W, h: H },
    titleCrest: { rect: title.rect, dripAnchors: title.dripAnchors },
    coffinPanel: { rect: coffin.rect },
    buttons: {
      solo: buttons.solo.rect,
      multiplayer: buttons.multi.rect,
      settings: buttons.settings.rect,
      quit: buttons.quit.rect,
    },
    characters: Object.fromEntries(
      Object.entries(chars).map(([id, c]) => [id, {
        origRect: c.origRect,
        frameSize: c.frameSize,
        padOffset: c.padOffset,
        centerX: c.centerX,
        footY: c.footY,
      }])
    ),
    ambient: {
      heart: { w: heart.rect.w, h: heart.rect.h, sourceRect: heart.rect },
      bat: { w: bats[0].w, h: bats[0].h, frames: 3 },
      bloodDrop: { w: drop.w, h: drop.h },
    },
  };
  fs.writeFileSync(path.join(SCRATCH_DIR, 'landing_metrics.json'), JSON.stringify(metrics, null, 2));

  console.log('[LandingExtractor] Rendering verification previews...');
  renderPreviews(SCRATCH_DIR, ref, bgScarlet, border, title, coffin, buttons, chars, heart, bats, drop, ctx);
  console.log('[LandingExtractor] Done! All assets and metrics generated cleanly.');
}

main();
