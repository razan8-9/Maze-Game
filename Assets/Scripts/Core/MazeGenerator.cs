using System;
using System.Collections.Generic;

namespace MazeGame.Core
{
    /// <summary>
    /// Procedural maze generation with the recursive-backtracker algorithm
    /// (implemented iteratively with an explicit stack, so large mazes cannot
    /// overflow the call stack).
    ///
    /// The result is a "perfect" maze: every cell is reachable and there is
    /// exactly one path between any two cells — no loops, no isolated areas.
    /// Generation is seeded, so the same seed always produces the same maze,
    /// which makes levels reproducible and bugs easy to share.
    /// </summary>
    public static class MazeGenerator
    {
        private static readonly (int dx, int dy)[] Directions =
        {
            (0, 1),   // North
            (1, 0),   // East
            (0, -1),  // South
            (-1, 0)   // West
        };

        public static MazeGrid Generate(int width, int height, int seed)
        {
            var grid = new MazeGrid(width, height);
            var random = new Random(seed);
            var visited = new bool[width, height];
            var stack = new Stack<CellPos>();

            var start = new CellPos(0, 0);
            visited[start.X, start.Y] = true;
            stack.Push(start);

            var candidates = new List<CellPos>(4);

            while (stack.Count > 0)
            {
                CellPos current = stack.Peek();

                candidates.Clear();
                foreach ((int dx, int dy) in Directions)
                {
                    CellPos next = current.Offset(dx, dy);
                    if (grid.InBounds(next) && !visited[next.X, next.Y])
                        candidates.Add(next);
                }

                if (candidates.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                CellPos chosen = candidates[random.Next(candidates.Count)];
                grid.RemoveWallBetween(current, chosen);
                visited[chosen.X, chosen.Y] = true;
                stack.Push(chosen);
            }

            return grid;
        }
    }
}
