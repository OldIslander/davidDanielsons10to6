# David Danielson 10to6: Architecture

This document was reconstructed from the code in December 2026. It describes what the code does at commit `7978bf1` (October 2024) plus the uncommitted change to `Level.cs` that sits on top of it. Where the code and the apparent intent differ, both are written down.

## What the game is

A top-down, grid-based box-pushing puzzle game in the style of Sokoban. The player character, David Danielson, walks around an island surrounded by animated water. Walking, animation and wall collision work. Boxes are loaded from the level but are not drawn, and pushing is not implemented.

## Tech stack

- C# on .NET 6 (`net6.0-windows`, `RollForward=Major`)
- MonoGame 3.8.1.303, WindowsDX backend
- MGCB content pipeline for textures; the tools are pinned in `davidDanielson10to6/.config/dotnet-tools.json`
- Tiled 1.10 for level authoring, exported to CSV (one file per layer)

## Building and running

Open `davidDanielson10to6.sln` in Visual Studio and press F5. Esc (or Back on a gamepad) quits.

The level loader reads its CSV files from `../../../Content/<level>/`, relative to the **current working directory**, not to the executable. That only lands on the project's `Content` folder when the working directory is `bin/Debug/net6.0-windows`, which is what Visual Studio uses. `dotnet run` from the project folder will not find the files. From a terminal:

```
dotnet build davidDanielson10to6
cd davidDanielson10to6\bin\Debug\net6.0-windows
.\davidDanielson10to6.exe
```

## Source layout

| File | Role |
|---|---|
| `Program.cs` | Entry point. Creates `DDMain` and calls `Run()`. |
| `DDMain.cs` | The MonoGame `Game`. Sets the window size, loads the five textures, creates the one level (`"testLevel"`, hard-coded), and passes `Update`/`Draw` through to it. |
| `Level.cs` | Owns everything in the world: the tile layers, the player, the water and the boxes. Loads the CSVs, works out wall collision for the player, and draws the map. |
| `Player.cs` | David. Keyboard input, grid movement, walk animation, drawing. |
| `WaterTile.cs` | The animated water background that fills the screen. |
| `Box.cs` | A pushable box. Mostly a stub (see [Boxes](#boxes-in-progress)). |
| `Content/Content.mgcb` | Content pipeline project: the five PNG sprite sheets. |
| `Content/testLevel/*.csv` | Level data, read directly from disk (not through the content pipeline). |
| `Content/collision.tsx` | Tiled tileset for the collision layer. |

The Tiled map (`.tmx`) and the tilesets for the ground and brush layers are not in the repo. Only the exported CSVs are, so the level can currently be edited only by hand.

## Runtime structure

```
Program
 └─ DDMain : Game
     └─ Level
         ├─ groundLayer   Dictionary<Vector2,int>   from _ground.csv
         ├─ brushLayer    Dictionary<Vector2,int>   from _brush.csv
         ├─ collision     Dictionary<Vector2,int>   from _collision.csv
         ├─ boxes         List<Box>                 from _boxes.csv
         ├─ david         Player
         └─ water         WaterTile
```

MonoGame runs at a fixed 60 updates per second by default. All movement and animation timing counts frames; nothing uses `GameTime`.

**Each update:**

1. `DDMain.Update` checks for Esc/Back, then calls `level.Update()`.
2. `Level.Update` advances the water animation, calls `setPlayerCollision()` to copy the wall bits of David's current tile into `david.collision`, then calls `david.Update()`.

**Each draw:**

1. Clear to cornflower blue.
2. `water.Draw` runs its own `SpriteBatch.Begin(PointClamp)` / `End` and fills a 35×20 grid of water tiles.
3. `Level.Draw` opens a second batch (default sampler) and walks the grid, drawing ground, brush and David (see [Draw order](#draw-order)).

## Coordinates

- **Tile coordinates** are `Vector2(x, y)` with x in 0–26 and y in 0–17. They are the keys of the layer dictionaries.
- **Pixel coordinates** are tile × 48.
- **Window** is 1297×864. The grid is 27×48 = 1296 pixels wide, so the extra pixel looks accidental.
- The **player keeps two positions** that are not derived from each other: `positionCoordinates` (tile) and `position` (pixels, top-left of the sprite). They start at (5, 3) and (240, 115) and stay in step because every move adds exactly one tile and exactly 48 pixels.

Sprites larger than a tile are drawn with hand-tuned offsets from the tile's top-left corner:

| Sprite | Size | Offset (x, y) |
|---|---|---|
| Ground | 48×48 | (0, 0) |
| Brush | 54×54 | (−3, −3) |
| Player | 54×66 | (0, −29) |
| Box | 54×90 | (−1, −45) |

## Level data

A level is a folder `Content/<name>/` holding four CSV files exported from Tiled. Each is 27 columns × 18 rows with one integer per tile; `-1` means empty.

| File | Meaning | How a value `v` is used |
|---|---|---|
| `_ground.csv` | Floor tiles | Cell `(v % 10, v / 10)` of `groundSprites.png`, 48px cells |
| `_brush.csv` | Grass and shoreline decoration | Cell `(v % 8, v / 8)` of `brushSprites.png`, 54px cells |
| `_collision.csv` | Walls | 4-bit mask, below |
| `_boxes.csv` | Box starting positions | Any value other than `-1` creates a box |

`Level.LoadLayer` turns the first three into `Dictionary<Vector2,int>`. `Level.MakeObjects` turns the box layer into `List<Box>`.

### Collision mask

Each collision value is the sum of the directions David cannot leave the tile in:

| Bit | Direction | Field in `Player.collision` |
|---|---|---|
| 1 | up | `Y` |
| 2 | right | `Z` |
| 4 | down | `X` |
| 8 | left | `W` |

The tile IDs in `collisionArrows.png` (a 4×4 tileset) are the masks themselves, and each tile shows its arrows, so the layer can be painted in Tiled. `setPlayerCollision` decodes the mask with `% 4` and `/ 4`; `(v & 1) != 0` and so on would be the same thing, more readably.

Walls only work from one side. Movement checks the tile David is leaving, never the tile he is entering. The test level puts its walls on the inner edge of the island, which keeps him in, but something approaching from outside would not be stopped.

## Player

**Movement** is locked to the grid. When David is standing still and an arrow key is held, one direction is chosen in the order Down, Up, Right, Left. His tile coordinate changes straight away; if the wall bit for that direction is set, the change is undone and he only turns to face that way. Otherwise he slides 2 pixels per frame for 24 frames until he has covered the 48-pixel tile. Holding a key chains moves together with no pause.

**Animation** is a 4-frame walk cycle that advances every 7 frames and goes back to frame 0 when he stops. `worker_sprites.png` uses 54×66 frames: the row is the direction (0 down, 1 up, 2 right, 3 left) and the column is the frame. The rows below those appear to be pushing poses; the code doesn't use them yet.

## Water

`WaterTile` plays a 7-frame animation from `water_sprites.png`, advancing every 24 updates. Frames are 16×16, spaced 32 pixels apart with transparent gaps, and are scaled up to 48×48 with point sampling so the pixel art stays sharp. The whole background is redrawn every frame as a 35×20 grid, a little larger than the screen.

Bug: `maxFrames` is 7, so the frame index reaches 7. Frame 7 would start at x = 224, past the right edge of the 208-pixel sheet. Only frames 0–6 exist.

## Draw order

**Intended:** sort by row, so that something lower on screen draws over something above it (David hidden behind a box that is in front of him, for example). This is the "layering logic" from commit `d97281e`.

**Actual:** the loop in `Level.Draw` goes column by column (x outside, y inside) and draws David whenever `y` equals his row. He is drawn 27 times a frame, and the last copy comes after almost everything else, so he always ends up on top. Nothing is ever drawn in front of him.

**Fix:** draw the whole ground layer first, then go row by row from top to bottom (y outside), drawing brush, boxes and David once each.

## Boxes (in progress)

How it got here:

- `d97281e` (July 2024) added boxes and the layering logic.
- `3e4a90e` (September 2024) changed how the level keeps track of boxes.
- `7978bf1` (October 2024) removed the `boxLayer` dictionary because it "didn't really work in keeping track of the boxes".

Current state:

- `_boxes.csv` is read into `List<Box>`, and each `Box` stores its own tile position.
- Nothing draws, updates or collides with the boxes. David walks through them.
- `Box` has fields for a push animation (`offset`, `incrementor`, direction vectors, `beingPushed`) that nothing uses. `Update` is empty. `Draw` takes a position argument, left over from when the dictionary key was the position.
- The committed `Level.cs` does not compile: `Draw` still loops over `boxLayer`, which is commented out. The uncommitted change deletes that loop, which fixes the build.

Suggested approach for pushing (not implemented):

- Keep a lookup from tile to box (`Dictionary<Point, Box>` or a `Box[27,18]`) and move each box's entry whenever the box moves. Forgetting to move the entry is the usual reason this kind of lookup loses track of boxes.
- Use `Point` (integers) rather than `Vector2` (floats) for grid positions.
- When David tries to step from tile A to tile B, check A's wall bit for that direction and B's bit for the opposite direction. If B holds a box, run the same checks from B to the next tile C, and make sure C holds no box. Then move the box and David together.

## Known issues

- [ ] The committed code does not compile (`boxLayer` in `Level.Draw`).
- [ ] Boxes are never drawn, and nothing collides with them.
- [ ] Draw order: David is drawn 27 times a frame and always ends up on top.
- [ ] Walls only block from one side.
- [ ] Water animation frame 7 is past the end of the sprite sheet.
- [ ] Level paths depend on the working directory, and the CSVs are not copied to the build output.
- [ ] `bin/` and `obj/` are committed; `.gitignore` only lists `.vs/`.
- [ ] Leaving the 27×18 grid would throw `KeyNotFoundException` in `setPlayerCollision`. The island's walls currently prevent this.
- [ ] Unused fields (`DDMain.water`, `DDMain.david`, `Player.pushing`, most of `Box`) and unneeded imports (`SharpDX.Direct3D9`, `System.Net`, `System.Diagnostics.Metrics`).
- [ ] `StreamReader`s in `Level` are never closed.
- [ ] The window is 1297 pixels wide instead of 1296.
- [ ] Tile size (48) and grid size (27×18) are repeated as literal numbers throughout.
