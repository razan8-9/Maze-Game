using System;
using System.Collections.Generic;

namespace MazeGame.Core
{
    /// <summary>Walls around a single cell, stored as bit flags.</summary>
    [Flags]
    public enum Walls
    {
        None = 0,
        North = 1 << 0,
        East = 1 << 1,
        South = 1 << 2,
        West = 1 << 3,
        All = North | East | South | West
    }

    /// <summary>
    /// The maze data model: a rectangular grid of cells and the walls between
    /// them. Contains no Unity dependencies, so generation and solving can be
    /// tested in plain C# (see Assets/Tests/EditMode).
    /// </summary>
    public sealed class MazeGrid
    {
        private readonly Walls[,] _walls;

        public MazeGrid(int width, int height)
        {
            if (width < 2) throw new ArgumentOutOfRangeException(nameof(width), "Maze must be at least 2 cells wide.");
            if (height < 2) throw new ArgumentOutOfRangeException(nameof(height), "Maze must be at least 2 cells tall.");

            Width = width;
            Height = height;
            _walls = new Walls[width, height];

            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                _walls[x, y] = Walls.All;
        }

        public int Width { get; }
        public int Height { get; }
        public int CellCount => Width * Height;

        public bool InBounds(CellPos cell) =>
            cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;

        public Walls GetWalls(CellPos cell)
        {
            ThrowIfOutOfBounds(cell);
            return _walls[cell.X, cell.Y];
        }

        public bool HasWall(CellPos cell, Walls direction) =>
            (GetWalls(cell) & direction) != 0;

        /// <summary>
        /// Removes the wall between two orthogonally adjacent cells, updating
        /// both cells so the grid always stays symmetric.
        /// </summary>
        public void RemoveWallBetween(CellPos a, CellPos b)
        {
            ThrowIfOutOfBounds(a);
            ThrowIfOutOfBounds(b);

            int dx = b.X - a.X;
            int dy = b.Y - a.Y;

            if (dx == 1 && dy == 0) Clear(a, Walls.East, b, Walls.West);
            else if (dx == -1 && dy == 0) Clear(a, Walls.West, b, Walls.East);
            else if (dx == 0 && dy == 1) Clear(a, Walls.North, b, Walls.South);
            else if (dx == 0 && dy == -1) Clear(a, Walls.South, b, Walls.North);
            else throw new ArgumentException($"Cells {a} and {b} are not orthogonal neighbours.");
        }

        /// <summary>Neighbours reachable from <paramref name="cell"/> without crossing a wall.</summary>
        public IEnumerable<CellPos> OpenNeighbours(CellPos cell)
        {
            Walls walls = GetWalls(cell);
            if ((walls & Walls.North) == 0) yield return cell.Offset(0, 1);
            if ((walls & Walls.East) == 0) yield return cell.Offset(1, 0);
            if ((walls & Walls.South) == 0) yield return cell.Offset(0, -1);
            if ((walls & Walls.West) == 0) yield return cell.Offset(-1, 0);
        }

        /// <summary>Number of open passages leaving a cell. 1 means a dead end.</summary>
        public int Degree(CellPos cell)
        {
            int degree = 0;
            foreach (CellPos _ in OpenNeighbours(cell)) degree++;
            return degree;
        }

        /// <summary>
        /// Breadth-first distances (in steps) from <paramref name="start"/> to
        /// every reachable cell. Unreachable cells are absent from the result.
        /// </summary>
        public Dictionary<CellPos, int> DistancesFrom(CellPos start)
        {
            ThrowIfOutOfBounds(start);

            var distances = new Dictionary<CellPos, int> { [start] = 0 };
            var queue = new Queue<CellPos>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                CellPos current = queue.Dequeue();
                foreach (CellPos next in OpenNeighbours(current))
                {
                    if (distances.ContainsKey(next)) continue;
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }

            return distances;
        }

        /// <summary>The reachable cell farthest (by path length) from <paramref name="start"/>.</summary>
        public CellPos FarthestCellFrom(CellPos start)
        {
            CellPos farthest = start;
            int best = -1;
            foreach (KeyValuePair<CellPos, int> pair in DistancesFrom(start))
            {
                if (pair.Value <= best) continue;
                best = pair.Value;
                farthest = pair.Key;
            }
            return farthest;
        }

        /// <summary>
        /// Dead-end cells sorted by distance from <paramref name="start"/>,
        /// farthest first. Used to place optional collectibles where they
        /// reward exploring instead of sitting on the solution path.
        /// </summary>
        public List<CellPos> DeadEndsByDistanceFrom(CellPos start)
        {
            Dictionary<CellPos, int> distances = DistancesFrom(start);
            var deadEnds = new List<CellPos>();

            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var cell = new CellPos(x, y);
                if (cell != start && Degree(cell) == 1)
                    deadEnds.Add(cell);
            }

            deadEnds.Sort((a, b) => DistanceOf(distances, b).CompareTo(DistanceOf(distances, a)));
            return deadEnds;
        }

        private static int DistanceOf(Dictionary<CellPos, int> distances, CellPos cell) =>
            distances.TryGetValue(cell, out int distance) ? distance : -1;

        private void Clear(CellPos a, Walls wallA, CellPos b, Walls wallB)
        {
            _walls[a.X, a.Y] &= ~wallA;
            _walls[b.X, b.Y] &= ~wallB;
        }

        private void ThrowIfOutOfBounds(CellPos cell)
        {
            if (!InBounds(cell))
                throw new ArgumentOutOfRangeException(nameof(cell), $"Cell {cell} is outside a {Width}x{Height} maze.");
        }
    }
}
