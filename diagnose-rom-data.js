#!/usr/bin/env node
/**
 * Zelda NES ROM Data Diagnostic Tool
 * Reads decoded game data JSON and outputs diagnostic PNG images.
 */

const fs = require('fs');
const path = require('path');
const { PNG } = require('pngjs');

// --- Paths ---
const DATA_DIR = path.join(__dirname, 'ZeldaDecoder', 'src', 'ZeldaGame', 'wwwroot', 'game-data');
const OUT_DIR = path.join(__dirname, 'diagnostics');
const GRAPHICS_DIR = path.join(DATA_DIR, 'graphics');
const OVERWORLD_DIR = path.join(DATA_DIR, 'overworld');

// --- NES System Palette ---
const NES_PALETTE = [
  [0x62,0x62,0x62],[0x00,0x1F,0xB2],[0x24,0x04,0xC8],[0x52,0x00,0xB2],
  [0x73,0x00,0x76],[0x80,0x00,0x24],[0x73,0x0B,0x00],[0x52,0x28,0x00],
  [0x24,0x44,0x00],[0x00,0x57,0x00],[0x00,0x5C,0x00],[0x00,0x53,0x24],
  [0x00,0x3C,0x76],[0x00,0x00,0x00],[0x00,0x00,0x00],[0x00,0x00,0x00],
  [0xAB,0xAB,0xAB],[0x0D,0x57,0xFF],[0x4B,0x30,0xFF],[0x8A,0x13,0xFF],
  [0xBC,0x08,0xD6],[0xD2,0x12,0x69],[0xC7,0x2E,0x00],[0x9D,0x54,0x00],
  [0x60,0x7B,0x00],[0x20,0x98,0x00],[0x00,0xA3,0x00],[0x00,0x99,0x42],
  [0x00,0x7D,0xB4],[0x00,0x00,0x00],[0x00,0x00,0x00],[0x00,0x00,0x00],
  [0xFF,0xFF,0xFF],[0x53,0xAE,0xFF],[0x90,0x85,0xFF],[0xD3,0x65,0xFF],
  [0xFF,0x57,0xFF],[0xFF,0x5D,0xCF],[0xFF,0x77,0x57],[0xFA,0x9E,0x00],
  [0xBD,0xC7,0x00],[0x7A,0xE7,0x00],[0x43,0xF6,0x11],[0x26,0xEF,0x7E],
  [0x2C,0xD5,0xF6],[0x4E,0x4E,0x4E],[0x00,0x00,0x00],[0x00,0x00,0x00],
  [0xFF,0xFF,0xFF],[0xB6,0xE1,0xFF],[0xCE,0xD1,0xFF],[0xE9,0xC3,0xFF],
  [0xFF,0xBC,0xFF],[0xFF,0xBD,0xF4],[0xFF,0xC6,0xC3],[0xFF,0xD5,0x9A],
  [0xE9,0xE6,0x81],[0xCE,0xF4,0x81],[0xB6,0xFB,0x9A],[0xA9,0xFA,0xC3],
  [0xA9,0xF0,0xF4],[0xB8,0xB8,0xB8],[0x00,0x00,0x00],[0x00,0x00,0x00],
];

// --- Load Data ---
const tilesData = JSON.parse(fs.readFileSync(path.join(GRAPHICS_DIR, 'tiles.json'), 'utf8'));
const palettesData = JSON.parse(fs.readFileSync(path.join(GRAPHICS_DIR, 'palettes.json'), 'utf8'));
const metatilesData = JSON.parse(fs.readFileSync(path.join(GRAPHICS_DIR, 'metatiles.json'), 'utf8'));
const screensData = JSON.parse(fs.readFileSync(path.join(OVERWORLD_DIR, 'screens.json'), 'utf8'));

// --- Helpers ---

/** Decode a base64 tile string into an array of 64 color indices (0-3). */
function decodeTile(base64Str) {
  const buf = Buffer.from(base64Str, 'base64');
  return Array.from(buf);
}

/** Resolve a 4-color NES sub-palette (array of hex strings) to RGB arrays. */
function resolveSubPalette(subPal) {
  return subPal.map(hexStr => {
    const idx = parseInt(hexStr, 16) & 0x3F;
    return NES_PALETTE[idx] || [0, 0, 0];
  });
}

/** Create a new PNG image buffer (RGBA). */
function createImage(w, h) {
  const png = new PNG({ width: w, height: h });
  // Initialize to black/transparent
  for (let i = 0; i < png.data.length; i += 4) {
    png.data[i] = 0;
    png.data[i + 1] = 0;
    png.data[i + 2] = 0;
    png.data[i + 3] = 255;
  }
  return png;
}

/** Set pixel in a PNG. */
function setPixel(png, x, y, r, g, b) {
  if (x < 0 || x >= png.width || y < 0 || y >= png.height) return;
  const idx = (y * png.width + x) * 4;
  png.data[idx] = r;
  png.data[idx + 1] = g;
  png.data[idx + 2] = b;
  png.data[idx + 3] = 255;
}

/** Draw an 8x8 tile onto a PNG at (dx, dy) using resolved RGB palette (4 colors). */
function drawTile(png, tilePixels, dx, dy, rgbPalette) {
  for (let row = 0; row < 8; row++) {
    for (let col = 0; col < 8; col++) {
      const colorIdx = tilePixels[row * 8 + col] & 3;
      const [r, g, b] = rgbPalette[colorIdx];
      setPixel(png, dx + col, dy + row, r, g, b);
    }
  }
}

/** Save PNG to file. */
function savePng(png, filePath) {
  const buf = PNG.sync.write(png);
  fs.writeFileSync(filePath, buf);
}

/** Simple text drawing for labels — draw char outlines using a minimal 5x7 font. */
// We'll skip fancy labels and just use console output for context names.

// --- Decode all tile tables ---
const tileTablePixels = tilesData.tables.map(table =>
  table.tiles.map(t => decodeTile(t))
);

// --- Resolve palette sets ---
const paletteSets = palettesData.palettes.map(ps => ({
  context: ps.context,
  subPalettes: ps.palettes.map(sp => resolveSubPalette(sp)),
}));

// First background palette set (Overworld index 0)
const bgPaletteSet = paletteSets[0];
// First sprite palette set
const spritePaletteSet = paletteSets.find(p => p.context === 'Sprite') || paletteSets[2];

// --- Ensure output directory ---
fs.mkdirSync(OUT_DIR, { recursive: true });

console.log('=== Zelda NES ROM Data Diagnostics ===\n');

// =====================================================================
// 1. Tile sheets per bank
// =====================================================================
console.log('--- 1. Tile Sheets ---');
for (let tableIdx = 0; tableIdx < tilesData.tables.length; tableIdx++) {
  const table = tilesData.tables[tableIdx];
  const tiles = tileTablePixels[tableIdx];
  const png = createImage(128, 128);
  const palette = bgPaletteSet.subPalettes[0];

  // Color index 0 = black
  const palWithBlack = [[0, 0, 0], ...palette.slice(1)];

  let solidCount = 0;

  for (let i = 0; i < 256; i++) {
    const tx = (i % 16) * 8;
    const ty = Math.floor(i / 16) * 8;
    const tilePixels = tiles[i];

    // Check if solid single color
    const allSame = tilePixels.every(p => p === tilePixels[0]);
    if (allSame) solidCount++;

    drawTile(png, tilePixels, tx, ty, palWithBlack);
  }

  const outPath = path.join(OUT_DIR, `tiles-bank-${tableIdx}.png`);
  savePng(png, outPath);

  const bankIdx = table.bankIndex;
  const tblIdx = table.tableIndex;
  let msg = `  tiles-bank-${tableIdx}.png: bank=${bankIdx} table=${tblIdx}, 256 tiles rendered`;
  if (solidCount > 200) {
    msg += ` | WARNING: ${solidCount}/256 tiles are solid single color`;
  } else {
    msg += ` | ${solidCount}/256 solid tiles`;
  }
  console.log(msg);
}

// =====================================================================
// 2. Palettes visualization
// =====================================================================
console.log('\n--- 2. Palettes ---');
{
  const SWATCH = 16;
  const ROW_H = SWATCH + 4; // padding between rows
  const imgW = 4 * SWATCH + 8; // 4 swatches + margin
  const rows = paletteSets.reduce((n, ps) => n + ps.subPalettes.length, 0);
  const imgH = rows * ROW_H + 4;
  const png = createImage(imgW, imgH);

  let rowY = 2;
  for (const ps of paletteSets) {
    for (let si = 0; si < ps.subPalettes.length; si++) {
      const sp = ps.subPalettes[si];
      for (let ci = 0; ci < 4; ci++) {
        const [r, g, b] = sp[ci];
        const sx = 2 + ci * SWATCH;
        for (let py = 0; py < SWATCH; py++) {
          for (let px = 0; px < SWATCH; px++) {
            setPixel(png, sx + px, rowY + py, r, g, b);
          }
        }
      }
      rowY += ROW_H;
    }
  }

  const outPath = path.join(OUT_DIR, 'palettes.png');
  savePng(png, outPath);
  console.log(`  palettes.png: ${paletteSets.length} palette sets, ${rows} sub-palettes rendered`);
  for (const ps of paletteSets) {
    console.log(`    ${ps.context}: ${ps.subPalettes.length} sub-palettes`);
  }
}

// =====================================================================
// 3. Starting screen metatile map
// =====================================================================
console.log('\n--- 3. Starting Screen (row=7, col=7) ---');
{
  const screen = screensData.screens.find(s => s.row === 7 && s.col === 7);
  if (!screen) {
    console.log('  ERROR: Starting screen (7,7) not found!');
  } else {
    console.log(`  Screen ID: ${screen.screenId}`);
    const metatiles = metatilesData.metatiles;
    // Background tiles are in table 0
    const bgTiles = tileTablePixels[0];

    // Screen metatiles: 16 columns x 11 rows
    // screen.metatiles[col][row]
    const png = createImage(256, 176);

    let missingTiles = new Set();

    for (let col = 0; col < 16; col++) {
      for (let row = 0; row < 11; row++) {
        const mtIdx = screen.metatiles[col][row];
        const mt = metatiles[mtIdx];
        if (!mt) {
          console.log(`  WARNING: metatile index ${mtIdx} not found`);
          continue;
        }

        const palIdx = mt.palette;
        const subPal = bgPaletteSet.subPalettes[palIdx] || bgPaletteSet.subPalettes[0];
        const palWithBlack = [[0, 0, 0], ...subPal.slice(1)];

        const dx = col * 16;
        const dy = row * 16;

        // tl, tr, bl, br
        const tileIds = [mt.tl, mt.tr, mt.bl, mt.br];
        const offsets = [[0, 0], [8, 0], [0, 8], [8, 8]];

        for (let ti = 0; ti < 4; ti++) {
          const tileId = tileIds[ti];
          if (tileId >= bgTiles.length) {
            missingTiles.add(tileId);
            continue;
          }
          drawTile(png, bgTiles[tileId], dx + offsets[ti][0], dy + offsets[ti][1], palWithBlack);
        }
      }
    }

    const outPath = path.join(OUT_DIR, 'screen-start.png');
    savePng(png, outPath);
    console.log(`  screen-start.png: 256x176, 16x11 metatiles rendered`);
    if (missingTiles.size > 0) {
      console.log(`  WARNING: ${missingTiles.size} tile IDs out of range: ${[...missingTiles].sort((a, b) => a - b).join(', ')}`);
    }

    // Print first few metatile details
    const colMeta = screen.metatiles[0];
    console.log('  First column metatile IDs:', colMeta.join(', '));
    for (let i = 0; i < Math.min(3, colMeta.length); i++) {
      const mt = metatiles[colMeta[i]];
      console.log(`    Metatile ${colMeta[i]}: tiles [${mt.tl},${mt.tr},${mt.bl},${mt.br}] palette ${mt.palette} collision ${mt.collision}`);
    }
  }
}

// =====================================================================
// 4. Link sprite tiles
// =====================================================================
console.log('\n--- 4. Link Sprite Tiles ---');
{
  // Sprite table is index 1
  const spriteTiles = tileTablePixels[1];
  const numTiles = Math.min(40, spriteTiles.length);
  // Render in a strip: 40 tiles = 8 cols x 5 rows
  const cols = 8;
  const rows = Math.ceil(numTiles / cols);
  const png = createImage(cols * 8, rows * 8);

  const spritePal = spritePaletteSet.subPalettes[0];
  // For sprites, color 0 is transparent (render as magenta for visibility)
  const palForSprites = [[255, 0, 255], ...spritePal.slice(1)];

  let solidCount = 0;
  for (let i = 0; i < numTiles; i++) {
    const tx = (i % cols) * 8;
    const ty = Math.floor(i / cols) * 8;
    const tilePixels = spriteTiles[i];
    const allSame = tilePixels.every(p => p === tilePixels[0]);
    if (allSame) solidCount++;
    drawTile(png, tilePixels, tx, ty, palForSprites);
  }

  const outPath = path.join(OUT_DIR, 'link-sprites.png');
  savePng(png, outPath);
  console.log(`  link-sprites.png: ${numTiles} tiles (${cols}x${rows} grid), sprite table index 1`);
  if (solidCount > 0) {
    console.log(`  Note: ${solidCount}/${numTiles} tiles are solid single color (may be blank/unused)`);
  }
}

// =====================================================================
// 5. Metatile sheet
// =====================================================================
console.log('\n--- 5. Metatile Sheet ---');
{
  const metatiles = metatilesData.metatiles;
  const bgTiles = tileTablePixels[0];
  const png = createImage(256, 256);

  let missingTiles = new Set();
  let totalMetatiles = Math.min(256, metatiles.length);

  for (let i = 0; i < totalMetatiles; i++) {
    const mt = metatiles[i];
    const gx = (i % 16) * 16;
    const gy = Math.floor(i / 16) * 16;

    const palIdx = mt.palette;
    const subPal = bgPaletteSet.subPalettes[palIdx] || bgPaletteSet.subPalettes[0];
    const palWithBlack = [[0, 0, 0], ...subPal.slice(1)];

    const tileIds = [mt.tl, mt.tr, mt.bl, mt.br];
    const offsets = [[0, 0], [8, 0], [0, 8], [8, 8]];

    for (let ti = 0; ti < 4; ti++) {
      const tileId = tileIds[ti];
      if (tileId >= bgTiles.length) {
        missingTiles.add(tileId);
        continue;
      }
      drawTile(png, bgTiles[tileId], gx + offsets[ti][0], gy + offsets[ti][1], palWithBlack);
    }
  }

  const outPath = path.join(OUT_DIR, 'metatiles.png');
  savePng(png, outPath);
  console.log(`  metatiles.png: ${totalMetatiles} metatiles in 16x16 grid (256x256)`);
  if (missingTiles.size > 0) {
    console.log(`  WARNING: ${missingTiles.size} tile IDs out of range: ${[...missingTiles].sort((a, b) => a - b).join(', ')}`);
  }

  // Print sample metatile details
  console.log('  Sample metatile details:');
  for (let i = 0; i < Math.min(10, totalMetatiles); i++) {
    const mt = metatiles[i];
    const tileIds = [mt.tl, mt.tr, mt.bl, mt.br];
    const allExist = tileIds.every(id => id < bgTiles.length);
    console.log(`    Metatile ${i}: tiles [${tileIds.join(',')}] palette ${mt.palette} collision ${mt.collision}${allExist ? '' : ' MISSING_TILES'}`);
  }
}

console.log('\n=== Diagnostics complete ===');
console.log(`Output directory: ${OUT_DIR}`);
