#!/usr/bin/env node
// Crimson Campus — Sarcophagus Gothic UI Kit Generator
// Zero external dependencies (Node.js built-in fs, path, zlib).
// Samples exact gothic coffin ornaments & palette from scratch/ref.bmp and generates
// 9-slice panels, cards, riveted coffin buttons, ornaments, and a seamless quilted
// velvet tile under Assets/Resources/GothicArt/UI/ + a verification preview in scratch/.

import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { writePng, readRefBmp } from './sarcophagus_ui/image_utils.mjs';
import {
  generateHudPanel,
  generateHudCard,
  generateSarcophagusButton,
} from './sarcophagus_ui/panels.mjs';
import {
  extractTopCrest,
  extractGothicCross,
  extractCornerSkull,
  extractBottomGem,
  generateVelvetTile,
} from './sarcophagus_ui/ornaments.mjs';
import { renderPreview } from './sarcophagus_ui/preview.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const UI_DIR = path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'UI');
const SCRATCH_DIR = '/Users/maxime/.gemini/antigravity/brain/2783a181-3b99-4004-86bb-2187943c3644/scratch';
const REF_BMP = path.join(SCRATCH_DIR, 'ref.bmp');

// ============================================================================
// MAIN
// ============================================================================
function main() {
  console.log('[SarcophagusUI] Reading', REF_BMP);
  const ref = readRefBmp(REF_BMP);

  const assets = {
    hud_panel:       generateHudPanel(),
    hud_card:        generateHudCard(false),
    hud_card_active: generateHudCard(true),

    hud_btn_blood: generateSarcophagusButton({
      frameTop: '#9c9ea4', frameMid: '#76787f', frameBot: '#52545a', rivetHi: '#c8ccd2',
      innerHi: '#9e2636', innerShad: '#280408',
      fillTop: '#7c0f1e', fillMid: '#650a18', fillBot: '#480610',
    }),
    hud_btn_blood_hover: generateSarcophagusButton({
      frameTop: '#c8ccd2', frameMid: '#9498a0', frameBot: '#686a72', rivetHi: '#eef0f4',
      innerHi: '#ca3a4e', innerShad: '#3a060e',
      fillTop: '#a2162a', fillMid: '#840e1f', fillBot: '#600815',
    }),
    hud_btn_dark: generateSarcophagusButton({
      frameTop: '#989a9e', frameMid: '#74767c', frameBot: '#505258', rivetHi: '#c2c6cc',
      innerHi: '#42424a', innerShad: '#0e0e12',
      fillTop: '#2b2b31', fillMid: '#202026', fillBot: '#141418',
    }),
    hud_btn_dark_hover: generateSarcophagusButton({
      frameTop: '#babec6', frameMid: '#8a8e96', frameBot: '#5e6068', rivetHi: '#e4e8ee',
      innerHi: '#6b3442', innerShad: '#1a0c10',
      fillTop: '#3f1e27', fillMid: '#2f161e', fillBot: '#1f0e14',
    }),
    hud_btn_gold: generateSarcophagusButton({
      frameTop: '#c8a258', frameMid: '#9c7838', frameBot: '#6c4f20', rivetHi: '#ecd088',
      innerHi: '#8a4c24', innerShad: '#220e06',
      fillTop: '#4d2414', fillMid: '#421d10', fillBot: '#34140c',
    }),
    hud_btn_gold_hover: generateSarcophagusButton({
      frameTop: '#e4c478', frameMid: '#b89248', frameBot: '#84642c', rivetHi: '#fff0be',
      innerHi: '#b46632', innerShad: '#30140a',
      fillTop: '#6e3418', fillMid: '#5e2b14', fillBot: '#4c1e0e',
    }),

    sarc_top_crest:    extractTopCrest(ref),
    sarc_cross:        extractGothicCross(ref),
    sarc_corner_skull: extractCornerSkull(ref),
    sarc_bot_gem:      extractBottomGem(ref),
    sarc_velvet_tile:  generateVelvetTile(ref),
  };

  for (const [name, a] of Object.entries(assets)) {
    const outPath = path.join(UI_DIR, `${name}.png`);
    writePng(outPath, a.w, a.h, a.rgba);
    console.log(`  Wrote ${name}.png (${a.w}x${a.h})`);
  }

  console.log('[SarcophagusUI] Rendering preview_sarcophagus_ui.png...');
  renderPreview(assets, SCRATCH_DIR);
  console.log('[SarcophagusUI] Done!');
}

main();
