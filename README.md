# Kettle & Key (CS382 Final Project, Alpha)

**Author:** Cole Gruenke
**Unity version:** 2021.3 LTS
**Play it in your browser:** https://cjgruenke.github.io/KettleAndKey/

A cozy puzzle game about brewing tea for a rainy little town. You've inherited your grandmother's tea shop, and each customer's order is a small puzzle: turn the pipes so tea flows from the kettle into every cup. There are no timers and no way to lose.

## How to play

- **Left-click** a pipe to turn it clockwise. **Right-click** turns it back.
- Pipes with rivets in the corners are locked and can't turn.
- Fill every cup to serve the order.
- **Z** (or the Undo button) undoes a turn. **R** (or Reset) restarts the level.

## What's in the alpha

- Title screen, 6 customer orders with dialogue, an "order served" screen, and an end screen
- Straight, corner, tee, and locked pipes, with one kettle and up to two cups per level
- Tea flow updates instantly after every turn (breadth-first search from the kettle)
- Smooth pipe-turning animation, a cup "pop" when it fills, and sound effects
- Undo, reset, and a turn counter

## Planned for the final version

- 12 levels in 3 chapters
- Valves the player can open and close
- A second kettle of milk, with cups that need a specific blend
- Hand-drawn art, music, and rain and steam effects

## How it's built

All art and sound are generated in code, so the project has no image or audio files. `KettleGame` creates itself when the scene starts and builds the camera, UI, and board at runtime. Levels are stored as text layouts in `LevelData.cs`, written in their solved state; the game scrambles the movable pipes when a level loads, so every level is guaranteed to be solvable.

| Script | Purpose |
|---|---|
| `KettleGame.cs` | Game flow, input, tea-flow search, UI and screens |
| `PipeTile.cs` | One tile: type, rotation, turning animation |
| `LevelData.cs` | Customer orders and level layouts |
| `TileArt.cs` | Draws all tiles, the kettle, and cups in code |
| `SoundFX.cs` | Generates the click, clink, and chime sounds |
