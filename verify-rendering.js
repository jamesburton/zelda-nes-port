// Post-fix verification script for rendering pipeline
// Run: node verify-rendering.js

const fs = require('fs');
const path = require('path');

const dataDir = path.join(__dirname, 'ZeldaDecoder/src/ZeldaGame/wwwroot/game-data');
let failures = 0;
let passes = 0;

function check(name, condition, detail) {
  if (condition) {
    console.log(`  PASS: ${name}`);
    passes++;
  } else {
    console.log(`  FAIL: ${name} — ${detail}`);
    failures++;
  }
}

console.log('\n=== TILE DATA VERIFICATION ===\n');

// 1. tiles.json — tile diversity
const tilesPath = path.join(dataDir, 'graphics/tiles.json');
if (fs.existsSync(tilesPath)) {
  const tiles = JSON.parse(fs.readFileSync(tilesPath));
  check('tiles.json exists and parses', true, '');
  check('Has tables', tiles.tables && tiles.tables.length > 0, 'No tables found');

  tiles.tables.forEach((t, i) => {
    let uniformCount = 0;
    let diverseCount = 0;
    t.tiles.forEach(b64 => {
      const buf = Buffer.from(b64, 'base64');
      if (new Set(buf).size <= 1) uniformCount++;
      else diverseCount++;
    });
    check(
      `Table ${i} (bank ${t.bankIndex} table ${t.tableIndex}): tile diversity`,
      uniformCount < 50,
      `${uniformCount}/${t.tileCount} uniform tiles (should be < 50). Diverse: ${diverseCount}`
    );
    console.log(`    Info: ${diverseCount}/${t.tileCount} diverse tiles, ${uniformCount} uniform`);
  });

  // Check that decoded tiles have values 0-3 (2bpp indices)
  const firstTable = tiles.tables[0];
  const sampleTile = Buffer.from(firstTable.tiles[10], 'base64');
  check('Tile bytes are 64 per tile', sampleTile.length === 64, `Got ${sampleTile.length}`);
  const maxVal = Math.max(...sampleTile);
  check('Tile values are 2bpp (0-3)', maxVal <= 3, `Max value: ${maxVal}`);
} else {
  check('tiles.json exists', false, 'File not found');
}

console.log('\n=== PALETTE VERIFICATION ===\n');

// 2. palettes.json
const palPath = path.join(dataDir, 'graphics/palettes.json');
if (fs.existsSync(palPath)) {
  const pals = JSON.parse(fs.readFileSync(palPath));
  check('palettes.json exists', true, '');
  const palSets = pals.paletteSets || pals.palette_sets || pals.palettes;
  check('Has paletteSets', palSets && palSets.length > 0, `No palette sets. Keys: ${Object.keys(pals).join(', ')}`);

  if (!palSets) { console.log('    Skipping palette details — no data'); } else {
  const bgCount = palSets.filter(p => !((p.context||'').toLowerCase().includes('sprite'))).length;
  const sprCount = palSets.filter(p => ((p.context||'').toLowerCase().includes('sprite'))).length;
  console.log(`    Info: ${bgCount} background palette sets, ${sprCount} sprite palette sets`);
  console.log(`    Expected SpritePaletteOffset: ${bgCount * 4}`);

  // Verify palette format
  const firstPal = palSets[0];
  check('Palette has palettes array', Array.isArray(firstPal.palettes), 'No palettes array');
  check('Sub-palette has 4 colors', firstPal.palettes[0].length === 4, `Got ${firstPal.palettes[0].length}`);
  check('Colors are hex strings', typeof firstPal.palettes[0][0] === 'string', `Got ${typeof firstPal.palettes[0][0]}`);
  } // end if palSets
} else {
  check('palettes.json exists', false, 'File not found');
}

console.log('\n=== METATILE VERIFICATION ===\n');

// 3. metatiles.json
const metaPath = path.join(dataDir, 'graphics/metatiles.json');
if (fs.existsSync(metaPath)) {
  const meta = JSON.parse(fs.readFileSync(metaPath));
  check('metatiles.json exists', true, '');
  check('Has metatiles', meta.metatiles && meta.metatiles.length > 0, 'No metatiles');
  console.log(`    Info: ${meta.metatiles.length} metatile definitions`);

  // Check tile ID ranges
  const allTileIds = meta.metatiles.flatMap(m => [m.tl, m.tr, m.bl, m.br]);
  const maxTileId = Math.max(...allTileIds);
  const minTileId = Math.min(...allTileIds);
  check('Tile IDs in valid range (0-255)', maxTileId <= 255 && minTileId >= 0, `Range: ${minTileId}-${maxTileId}`);
  console.log(`    Info: Tile ID range ${minTileId}-${maxTileId}`);

  // Check palette indices
  const palIndices = new Set(meta.metatiles.map(m => m.palette));
  console.log(`    Info: Palette indices used: ${[...palIndices].sort((a,b)=>a-b).join(', ')}`);
} else {
  check('metatiles.json exists', false, 'File not found');
}

console.log('\n=== SCREEN DATA VERIFICATION ===\n');

// 4. screens.json
const scrPath = path.join(dataDir, 'overworld/screens.json');
if (fs.existsSync(scrPath)) {
  const scr = JSON.parse(fs.readFileSync(scrPath));
  check('screens.json exists', true, '');
  check('Has screens', scr.screens && scr.screens.length > 0, 'No screens');
  check('Has 128 screens', scr.screens.length === 128, `Got ${scr.screens.length}`);

  // Check metatile structure per screen (16 columns x 11 rows)
  const colCounts = new Set(scr.screens.map(s => s.metatiles.length));
  check('All screens have 16 columns', colCounts.size === 1 && colCounts.has(16), `Column counts: ${[...colCounts].join(', ')}`);
  const rowCounts = new Set(scr.screens.flatMap(s => s.metatiles.map(col => col.length)));
  check('All columns have 11 rows', rowCounts.size === 1 && rowCounts.has(11), `Row counts: ${[...rowCounts].join(', ')}`);

  // Check starting screen
  const start = scr.screens.find(s => s.row === 7 && s.col === 7);
  check('Starting screen (7,7) exists', !!start, 'Not found');
  if (start) {
    const uniqueMetatiles = new Set(start.metatiles).size;
    check('Starting screen has variety', uniqueMetatiles > 3, `Only ${uniqueMetatiles} unique metatile IDs`);
    console.log(`    Info: Starting screen has ${uniqueMetatiles} unique metatile types`);
  }
} else {
  check('screens.json exists', false, 'File not found');
}

console.log('\n=== ENEMY DATA VERIFICATION ===\n');

// 5. enemies.json
const enemyPath = path.join(dataDir, 'enemies/enemies.json');
if (fs.existsSync(enemyPath)) {
  const enemies = JSON.parse(fs.readFileSync(enemyPath));
  check('enemies.json exists', true, '');
  const screenCount = enemies.screens ? enemies.screens.length : 0;
  const typeCount = enemies.types ? enemies.types.length : 0;
  check('Has enemy data', screenCount > 0 || typeCount > 0, 'No enemy data found');
  if (screenCount > 0) console.log(`    Info: ${screenCount} screens with placement data`);
  if (typeCount > 0) console.log(`    Info: ${typeCount} enemy type definitions (NOTE: no per-screen placement data yet)`);
  if (screenCount === 0) console.log(`    WARNING: No per-screen enemy placement data — enemies won't spawn`);
} else {
  check('enemies.json exists', false, 'File not found');
}

console.log('\n=== SUMMARY ===\n');
console.log(`Results: ${passes} passed, ${failures} failed`);
if (failures > 0) {
  console.log('STATUS: ISSUES FOUND — review failures above');
  process.exit(1);
} else {
  console.log('STATUS: ALL CHECKS PASSED');
  process.exit(0);
}
