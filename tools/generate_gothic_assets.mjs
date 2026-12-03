#!/usr/bin/env node
// Crimson Campus — Gothic & Bloody 2D Asset Generator
// Generates all cohesive dark gothic / bloody PNG assets into Assets/Resources/GothicArt/
// Zero external dependencies (Node.js built-in fs, path, zlib).

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

import { setOutRoot } from './gothic_assets/canvas_utils.mjs';
import { genBloodVignette, genHudPanels } from './gothic_assets/ui_panels.mjs';
import { genUiIcons } from './gothic_assets/ui_icons.mjs';
import { genWorldAssets } from './gothic_assets/world_assets.mjs';
import { genVampireAndStudents } from './gothic_assets/characters_cast.mjs';
import { genEnemies } from './gothic_assets/characters_enemies.mjs';
import { genFxSprites } from './gothic_assets/fx_sprites.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const OUT_ROOT = path.join(ROOT, 'Assets', 'Resources', 'GothicArt');

setOutRoot(OUT_ROOT);

// ============================================================================
// RUN ALL GENERATORS
// ============================================================================
console.log('Generating Gothic & Bloody assets into:', OUT_ROOT);
genBloodVignette();
genHudPanels();
genUiIcons();
genWorldAssets();
genVampireAndStudents();
genEnemies();
genFxSprites();

// Count generated PNGs
let count = 0;
function walk(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const p = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(p);
    else if (entry.name.endsWith('.png')) count++;
  }
}
walk(OUT_ROOT);
console.log(`Done! Generated ${count} Gothic/Bloody PNG assets.`);
