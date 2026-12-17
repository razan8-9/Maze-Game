using System.Collections.Generic;
using MazeGame.Core;
using NUnit.Framework;

namespace MazeGame.Tests
{
    /// <summary>
    /// EditMode tests for the pure-C# maze core. Run them in Unity via
    /// Window &gt; General &gt; Test Runner &gt; EditMode &gt; Run All.
    /// </summary>
    public sealed class MazeGeneratorTests
    {
        [TestCase(12, 9, 12345)]
        [TestCase(18, 13, 777)]
        [TestCase(26, 19, 20261217)]
        public void GeneratedMaze_EveryCellIsReachable(int width, int height, int seed)
        {
            MazeGrid grid = MazeGenerator.Generate(width, height, seed);
            Dictionary<CellPos, int> distances = grid.DistancesFrom(new CellPos(0, 0));

            Assert.AreEqual(grid.CellCount, distances.Count,
                "A perfect maze must connect every cell.");
        }

        [Test]
        public void GeneratedMaze_HasExactlyOnePathBetweenCells()
        {
            MazeGrid grid = MazeGenerator.Generate(18, 13, 42);

            int openPassages = 0;
            for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                var cell = new CellPos(x, y);
                if (!grid.HasWall(cell, Walls.East)) openPassages++;
                if (!grid.HasWall(cell, Walls.North)) openPassages++;
            }

            // A spanning tree over N cells has exactly N - 1 passages:
            // connected, with no loops.
            Assert.AreEqual(grid.CellCount - 1, openPassages);
        }

        [Test]
        public void GeneratedMaze_WallsAreSymmetric()
        {
            MazeGrid grid = MazeGenerator.Generate(15, 11, 99);

            for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                var cell = new CellPos(x, y);
                if (x + 1 < grid.Width)
                {
                    Assert.AreEqual(
                        grid.HasWall(cell, Walls.East),
                        grid.HasWall(cell.Offset(1, 0), Walls.West),
                        $"East/West wall mismatch at {cell}.");
                }
                if (y + 1 < grid.Height)
                {
                    Assert.AreEqual(
                        grid.HasWall(cell, Walls.North),
                        grid.HasWall(cell.Offset(0, 1), Walls.South),
                        $"North/South wall mismatch at {cell}.");
                }
            }
        }

        [Test]
        public void GeneratedMaze_SameSeedProducesSameMaze()
        {
            MazeGrid first = MazeGenerator.Generate(14, 10, 2024);
            MazeGrid second = MazeGenerator.Generate(14, 10, 2024);

            for (int x = 0; x < first.Width; x++)
            for (int y = 0; y < first.Height; y++)
            {
                var cell = new CellPos(x, y);
                Assert.AreEqual(first.GetWalls(cell), second.GetWalls(cell),
                    $"Seeded generation diverged at {cell}.");
            }
        }

        [Test]
        public void GeneratedMaze_DifferentSeedsProduceDifferentMazes()
        {
            MazeGrid first = MazeGenerator.Generate(14, 10, 1);
            MazeGrid second = MazeGenerator.Generate(14, 10, 2);

            bool anyDifference = false;
            for (int x = 0; x < first.Width && !anyDifference; x++)
            for (int y = 0; y < first.Height && !anyDifference; y++)
            {
                var cell = new CellPos(x, y);
                anyDifference = first.GetWalls(cell) != second.GetWalls(cell);
            }

            Assert.IsTrue(anyDifference, "Different seeds should not produce identical mazes.");
        }

        [Test]
        public void FarthestCell_IsReachableAndNotTheStart()
        {
            MazeGrid grid = MazeGenerator.Generate(12, 9, 7);
            var start = new CellPos(0, 0);

            CellPos farthest = grid.FarthestCellFrom(start);
            Dictionary<CellPos, int> distances = grid.DistancesFrom(start);

            Assert.AreNotEqual(start, farthest);
            Assert.IsTrue(distances.ContainsKey(farthest));
            foreach (int distance in distances.Values)
                Assert.LessOrEqual(distance, distances[farthest]);
        }

        [Test]
        public void DeadEnds_AreSortedFarthestFirst()
        {
            MazeGrid grid = MazeGenerator.Generate(18, 13, 555);
            var start = new CellPos(0, 0);
            Dictionary<CellPos, int> distances = grid.DistancesFrom(start);

            List<CellPos> deadEnds = grid.DeadEndsByDistanceFrom(start);

            Assert.IsNotEmpty(deadEnds);
            foreach (CellPos cell in deadEnds)
                Assert.AreEqual(1, grid.Degree(cell), $"{cell} is not a dead end.");

            for (int i = 1; i < deadEnds.Count; i++)
            {
                Assert.GreaterOrEqual(
                    distances[deadEnds[i - 1]], distances[deadEnds[i]],
                    "Dead ends must be sorted farthest-first for star placement.");
            }
        }
    }
}
