# Village ground tiles

All tiles are 16×16 px.

| File | Contents |
|---|---|
| `AutumnGrass.png` | The base grass tile. |
| `DirtPath_4x4.png`, `Cobbles_4x4.png`, `Stream_4x4.png` | 16 transition tiles each, between grass and the surface. All three use the layout below. |
| `DirtPath_Fill.png`, `Cobbles_Fill.png`, `Stream_Fill.png` | A plain variant of each surface's full tile (mask 0 below). |
| `Doodad_*.png` | Single tiles with transparent backgrounds, drawn over the ground. |

## Transition sheet layout

Each 64×64 sheet is a 4×4 grid. A tile is described by its four corners, and each corner is either grass or the surface (dirt, cobbles, or water). This is a corner-based, or "dual grid", set: all 16 corner combinations appear once, including all-surface and all-grass.

A tile's index is a bitmask of its **grass** corners:

| Corner | Bit |
|---|---|
| Top left | 1 |
| Top right | 2 |
| Bottom left | 4 |
| Bottom right | 8 |

Tiles are in index order, left to right, then top to bottom, so the tile at column `c` and row `r` (counting from the top) has index `r * 4 + c`. Unity's grid slicer numbers sprites in the same order, so the sprite `Cobbles_4x4_5` has mask 5.

Corners per tile, written as top left, top right, bottom left, bottom right, where G is grass and S is surface:

|  | col 0 | col 1 | col 2 | col 3 |
|---|---|---|---|---|
| **row 0** | 0 `SSSS` | 1 `GSSS` | 2 `SGSS` | 3 `GGSS` |
| **row 1** | 4 `SSGS` | 5 `GSGS` | 6 `SGGS` | 7 `GGGS` |
| **row 2** | 8 `SSSG` | 9 `GSSG` | 10 `SGSG` | 11 `GGSG` |
| **row 3** | 12 `SSGG` | 13 `GSGG` | 14 `SGGG` | 15 `GGGG` |

Some useful ones:

- **Straight edges:** 3 (grass on top), 12 (grass below), 5 (grass left), 10 (grass right).
- **Outer corners**, where grass covers three corners: 7, 11, 13, 14.
- **Inner corners**, where grass covers one corner: 1, 2, 4, 8.
- **Diagonals:** 6 and 9.

## Wiring

- **Dual grid:** each visual tile sits on the shared corner of four logic cells, offset by half a tile. Its mask comes from which of those four cells are grass.
- **Rule tile on the same grid:** a cell's corner counts as grass when the cell itself isn't the surface, or when any of the three neighbours that meet at that corner is grass. Those per-corner checks are the eight-neighbour rules.

In every sheet, mask 15 is plain grass, identical to `AutumnGrass.png`.
