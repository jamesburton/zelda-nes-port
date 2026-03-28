# Zelda ROM Deep Trace Analysis

## 1. CHR-RAM / PPU Write Analysis

### Boot Phase (20 frames)

Total PPU writes: 15728

| PPU Region | Start | End | Bytes | Description |
|------------|-------|-----|-------|-------------|
| $0000-$23FF | $0000 | $23FF | 9216 | Pattern Table 0 (sprites/BG tiles) |
| $2800-$2BFF | $2800 | $2BFF | 1024 | Nametable 2 |
| $3F00-$3F1F | $3F00 | $3F1F | 32 | BG Palette |

### Title Screen Phase (frames 20-180)

Total PPU writes: 41715

| PPU Region | Start | End | Bytes | Description |
|------------|-------|-----|-------|-------------|
| $3F04-$3F07 | $3F04 | $3F07 | 4 | BG Palette |

### Gameplay Phase

Total PPU writes: 172540

| PPU Region | Start | End | Bytes | Description |
|------------|-------|-----|-------|-------------|
| $08E0-$0FFF | $08E0 | $0FFF | 1824 | Pattern Table 0 (sprites/BG tiles) |
| $1700-$1F1F | $1700 | $1F1F | 2080 | Pattern Table 1 (sprites/BG tiles) |
| $2000-$23FF | $2000 | $23FF | 1024 | Nametable 0 |
| $2800-$2BFF | $2800 | $2BFF | 1024 | Nametable 2 |
| $3F00-$3F1F | $3F00 | $3F1F | 32 | BG Palette |

### Pattern Table Write Sources (CPU -> PPU)

| PPU Region | Write Count | Unique Source CPU Addresses |
|------------|-------------|---------------------------|
| $0000-$00FF | 256 | (none) |
| $0100-$01FF | 256 | (none) |
| $0200-$02FF | 256 | (none) |
| $0300-$03FF | 256 | (none) |
| $0400-$04FF | 256 | (none) |
| $0500-$05FF | 256 | (none) |
| $0600-$06FF | 256 | (none) |
| $0700-$07FF | 256 | (none) |
| $0800-$08FF | 288 | (none) |
| $0900-$09FF | 512 | (none) |
| $0A00-$0AFF | 512 | (none) |
| $0B00-$0BFF | 512 | (none) |
| $0C00-$0CFF | 512 | (none) |
| $0D00-$0DFF | 512 | (none) |
| $0E00-$0EFF | 512 | (none) |
| $0F00-$0FFF | 512 | (none) |
| $1000-$10FF | 256 | (none) |
| $1100-$11FF | 256 | (none) |
| $1200-$12FF | 256 | (none) |
| $1300-$13FF | 256 | (none) |
| $1400-$14FF | 256 | (none) |
| $1500-$15FF | 256 | (none) |
| $1600-$16FF | 256 | (none) |
| $1700-$17FF | 512 | (none) |
| $1800-$18FF | 512 | (none) |
| $1900-$19FF | 512 | (none) |
| $1A00-$1AFF | 512 | (none) |
| $1B00-$1BFF | 512 | (none) |
| $1C00-$1CFF | 512 | (none) |
| $1D00-$1DFF | 512 | (none) |
| $1E00-$1EFF | 512 | (none) |
| $1F00-$1FFF | 288 | (none) |

## 2. Call Graph Analysis

### Top 20 Most-Called Subroutines

| Rank | Address | Call Count |
|------|---------|------------|
| 1 | $A351 | 5220 |
| 2 | $FFAC | 4233 |
| 3 | $FE98 | 3216 |
| 4 | $B821 | 2700 |
| 5 | $A42B | 1305 |
| 6 | $E5E2 | 1294 |
| 7 | $6E36 | 1032 |
| 8 | $6E6E | 810 |
| 9 | $7013 | 805 |
| 10 | $A080 | 771 |
| 11 | $A0F6 | 771 |
| 12 | $E62D | 771 |
| 13 | $E640 | 771 |
| 14 | $9825 | 771 |
| 15 | $9AD3 | 771 |
| 16 | $99A0 | 771 |
| 17 | $9B83 | 771 |
| 18 | $9C67 | 771 |
| 19 | $98CC | 771 |
| 20 | $9C50 | 763 |

### NMI Handler

NMI vector ($FFFA/$FFFB) points to: **$E484**

Subroutines called from NMI handler region:

- $9825 (called 771 times)
- $A080 (called 771 times)
- $E62D (called 771 times)
- $E8F8 (called 31 times)
- $EB30 (called 740 times)
- $FFAC (called 4233 times)

### Reset Vector

Reset vector ($FFFC/$FFFD) points to: **$FF50**

## 3. Memory Map Analysis

### Top 30 Zero-Page Addresses by Access Count
(sampled during 30-frame gameplay window)

| Address | Total | Reads | Writes | Likely Purpose |
|---------|-------|-------|--------|----------------|
| $00 | 4089 | 2709 | 1380 | General purpose / temp |
| $01 | 1440 | 975 | 465 | General purpose / temp |
| $F8 | 1260 | 720 | 540 |  |
| $F9 | 1140 | 600 | 540 |  |
| $0B | 810 | 510 | 300 | Temp / scratch |
| $02 | 585 | 285 | 300 | Scroll direction / temp |
| $03 | 510 | 270 | 240 | Temp / scratch |
| $0C | 510 | 240 | 270 | Temp / scratch |
| $0E | 420 | 315 | 105 | Temp / scratch |
| $EF | 330 | 300 | 30 |  |
| $FF | 300 | 165 | 135 | Temp / pointer high |
| $12 | 300 | 300 | 0 | Game mode |
| $04 | 270 | 150 | 120 | Temp / scratch |
| $10 | 270 | 270 | 0 | NMI counter / frame flag |
| $08 | 240 | 150 | 90 | Temp / scratch |
| $0F | 195 | 90 | 105 | Temp / scratch |
| $AC | 180 | 180 | 0 |  |
| $EB | 180 | 180 | 0 | Scroll X |
| $70 | 160 | 130 | 30 |  |
| $07 | 150 | 60 | 90 | Temp / scratch |
| $84 | 130 | 100 | 30 | Object / enemy state |
| $14 | 120 | 90 | 30 | Frame counter |
| $E0 | 120 | 120 | 0 |  |
| $98 | 120 | 120 | 0 | Object / enemy state |
| $09 | 120 | 60 | 60 | Temp / scratch |
| $19 | 91 | 61 | 30 |  |
| $E3 | 90 | 90 | 0 |  |
| $11 | 90 | 90 | 0 | Game sub-state |
| $E1 | 90 | 90 | 0 |  |
| $FA | 90 | 60 | 30 |  |

### OAM Shadow ($0200-$02FF)

Total writes (sampled window): 1440

### Game Data Buffers ($0300-$03FF) - Top Accessed

| Address | Access Count |
|---------|-------------|
| $0340 | 1020 |
| $03F8 | 210 |
| $0394 | 180 |
| $0302 | 105 |
| $0350 | 90 |
| $0343 | 90 |
| $0344 | 90 |
| $0301 | 60 |
| $0342 | 60 |
| $0341 | 60 |

### SRAM ($6000-$60FF)

Total accesses (sampled window): 0 (reads: 0, writes: 0)

## 4. Bank Switching Analysis

Final mapper state:

- Control register: $0F (PRG mode: 3, CHR mode: 0, Mirroring: 3)
- PRG bank: 5 (of 8 banks)
- CHR bank 0: 0
- CHR bank 1: 0

Mapper writes in sampled trace window: 150

| MMC1 Register | Address Range | Write Count |
|---------------|---------------|-------------|
| PRG Bank ($E000) | $E000-$FFFF | 150 |

PRG bank switch initiated from CPU addresses:

- $FFAC
- $FFB0
- $FFB4
- $FFB8
- $FFBC

## 5. Screen / Level Data Access Patterns

### Nametable Writes During Gameplay

Total nametable VRAM writes: 11215

| Nametable | PPU Range | Write Count |
|-----------|-----------|-------------|
| NT0 ($2000) | $2000-$23FF | 7951 |
| NT2 ($2800) | $2800-$2BFF | 3264 |

### Execution Coverage (sampled 30-frame gameplay window)

Total unique PC addresses executed: 1088
Total trace entries: 100000

- Switchable bank ($8000-$BFFF): 357 unique addresses
- Fixed bank ($C000-$FFFF): 497 unique addresses
- RAM ($0000-$07FF): 0 unique addresses

