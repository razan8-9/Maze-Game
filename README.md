# Maze Game

A procedural 3D maze game built in Unity (C#). Every run generates a new
seeded maze: race the timer to the glowing exit portal, and detour into dead
ends to collect the optional stars if you want a perfect run.

![Web demo preview — rendered from the playable web demo, not a Unity screenshot.](preview/web-demo-preview.svg)

> The preview above is rendered from the **web demo** (see below), using the
> same seeded maze generation as the Unity project. It is not a Unity
> screenshot. Replace or supplement it with a real screenshot/GIF from the
> Unity Editor (Game view) after a playtest.

## Play the web demo

A self-contained browser version lives in [`web/index.html`](web/index.html) —
no build step or dependencies. Open the file in any modern browser, or serve
the repository with GitHub Pages and visit `/web/`. It ports the Core logic
(seeded recursive-backtracker generation, BFS farthest exit, stars in the
farthest dead ends) to JavaScript and adds keyboard + touch-drag movement, a
timer, per-difficulty best times, and win/restart flow. You can also share a
specific maze with query parameters, e.g. `web/index.html?difficulty=Hard&seed=20261217`.

## Features

- **Procedural generation** — recursive-backtracker algorithm producing a
  "perfect" maze (every cell reachable, exactly one path between any two
  cells). Generation is seeded, so the same seed always rebuilds the same
  maze; the current seed is shown in the HUD.
- **Three difficulties** — Easy (12×9, 3 stars), Medium (18×13, 5 stars) and
  Hard (26×19, 7 stars), switchable from the HUD or with keys `1` / `2` / `3`.
- **Smart placement** — the exit sits in the cell farthest from the start by
  path length (breadth-first search), and stars are placed in the farthest
  dead ends so they reward exploring instead of lying on the solution path.
- **Timer + best times** — a running timer during play and a per-difficulty
  best time saved with `PlayerPrefs`.
- **Win state** — reaching the portal shows your time, stars collected and
  best time, with Play Again (same maze) and New Maze options.
- **Two cameras** — a smooth follow camera and a full-maze overview (`C` key
  or the Camera button).
- **Touch-friendly controls** — drag in the direction you want to move
  (works with mouse in the Editor too), alongside WASD/arrow keys.
- **No imported assets** — the scene, materials, lighting, UI, particles and
  sound effects are all generated in code, so the project runs from an empty
  scene with zero setup.
- **Unit tests** — EditMode tests cover maze connectivity, the spanning-tree
  property, wall symmetry, seed reproducibility and star-placement ordering.
- **Web demo** — a playable single-file browser port in `web/index.html`,
  sharing the same generation/placement rules, for quick portfolio demos
  without opening Unity.

## How to open and run

Requirements: **Unity 2022.3 LTS** (the project was authored against
2022.3.40f1; other 2022.3.x versions should open it fine, and newer Unity
versions will offer to upgrade the project on first open).

1. Clone or download this repository.
2. In Unity Hub, choose **Add → Add project from disk** and select the
   repository folder.
3. Open the project and let Unity import it (first import generates the
   `Library/` folder, which is git-ignored).
4. Create a new empty scene: **File → New Scene → Basic (Built-in)**, or open
   any existing scene.
5. Press **Play**. The game bootstraps itself into the scene — no prefabs,
   scene setup or inspector wiring needed.

To run the tests: **Window → General → Test Runner → EditMode → Run All**.

## Controls

| Input | Action |
| --- | --- |
| `W A S D` / Arrow keys | Move |
| Touch / mouse drag | Move in the drag direction |
| `R` | Restart the same maze |
| `N` | Generate a new maze |
| `C` | Toggle follow / overview camera |
| `1` / `2` / `3` | Easy / Medium / Hard (new maze) |
| HUD buttons | Difficulty, New Maze, Restart, Camera |

## Architecture

The code is split so the game logic can be tested without Unity:

```
Assets/
  Scripts/
    Core/                  Pure C#, no Unity references (MazeGame.Core.asmdef)
      CellPos.cs           Cell coordinates value type
      MazeGrid.cs          Maze data model, BFS distances, dead-end queries
      MazeGenerator.cs     Seeded recursive-backtracker generation
      MazeDifficulty.cs    Difficulty tuning (size, stars, speed)
    Gameplay/              Unity layer (MazeGame.Gameplay.asmdef)
      MazeGame.cs          Bootstrap, game loop, timer, win state, camera
      MazeBuilder.cs       Builds floor/walls/portal/stars from a MazeGrid
      PlayerController.cs  Kinematic movement + AABB wall collision
      MazeHud.cs           uGUI HUD built entirely in code
  Tests/
    EditMode/
      MazeGeneratorTests.cs  NUnit tests for the Core layer
web/
  index.html                 Playable browser demo (Core logic ported to JS)
preview/
  web-demo-preview.svg       Preview rendered from the web demo (not Unity)
```

Design choices worth noting:

- **Core/Gameplay separation** — generation and solving never touch
  `UnityEngine`, so they are unit-testable in EditMode (and would run in any
  C# host). The Gameplay layer only renders and plays what Core computes.
- **Runtime bootstrap** — `MazeGame` uses
  `[RuntimeInitializeOnLoadMethod]` to build the camera, lighting, maze and
  HUD in code. That keeps the repo free of fragile scene YAML and makes the
  demo one click to run.
- **Kinematic collision** — the player moves axis-by-axis against wall AABBs,
  which gives smooth wall-sliding and cannot tunnel through walls, without
  depending on physics settings.
- **Procedural audio/particles** — pickup and win feedback use generated
  sine tones and particle bursts, so no audio or texture assets are needed.

## Ideas to extend next

- Combine wall meshes (or use GPU instancing) to cut draw calls on Hard.
- Add a minimap, fog-of-war, or a "trail" that marks visited corridors.
- Braid the maze (remove a few extra walls) to create loops and shortcuts.
- Enemies or moving hazards, keys/doors, and a level-progression mode.
- A seed entry field in the HUD so players can share specific mazes.
- Replace the primitive-built player/portal with authored models and
  animations, and add a main menu scene.

## License

MIT — see [LICENSE](LICENSE).
