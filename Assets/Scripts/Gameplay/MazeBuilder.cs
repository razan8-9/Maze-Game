using System.Collections.Generic;
using MazeGame.Core;
using UnityEngine;

namespace MazeGame.Gameplay
{
    /// <summary>Axis-aligned wall footprint on the XZ plane, used for collision.</summary>
    public readonly struct WallBox
    {
        public WallBox(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }
    }

    /// <summary>Everything <see cref="MazeBuilder"/> created for one maze.</summary>
    public sealed class BuiltMaze
    {
        public List<WallBox> Walls { get; } = new List<WallBox>();
        public List<GameObject> Stars { get; } = new List<GameObject>();
        public Vector3 StartPosition { get; set; }
        public Vector3 ExitPosition { get; set; }
        public CellPos ExitCell { get; set; }
        public GameObject ExitPortal { get; set; }
        public float HalfWidth { get; set; }
        public float HalfDepth { get; set; }
    }

    /// <summary>
    /// Turns a <see cref="MazeGrid"/> into scene objects: floor, walls, start
    /// pad, exit portal and collectible stars. Everything is built in code so
    /// the project needs no hand-authored scene or prefabs — open any empty
    /// scene, press Play, and the game assembles itself.
    /// </summary>
    public static class MazeBuilder
    {
        public const float CellSize = 2f;
        private const float WallThickness = 0.22f;
        private const float WallHeight = 1.25f;

        private static readonly Color FloorColor = new Color(0.13f, 0.16f, 0.24f);
        private static readonly Color WallColor = new Color(0.16f, 0.55f, 0.62f);
        private static readonly Color WallTopColor = new Color(0.98f, 0.75f, 0.25f);
        private static readonly Color StartColor = new Color(0.35f, 0.85f, 0.45f);
        private static readonly Color ExitColor = new Color(0.25f, 0.95f, 0.55f);
        private static readonly Color StarColor = new Color(1f, 0.78f, 0.15f);

        public static Vector3 CellToWorld(MazeGrid grid, CellPos cell)
        {
            float x = (cell.X - (grid.Width - 1) * 0.5f) * CellSize;
            float z = (cell.Y - (grid.Height - 1) * 0.5f) * CellSize;
            return new Vector3(x, 0f, z);
        }

        public static BuiltMaze Build(MazeGrid grid, int starCount, Transform parent)
        {
            var built = new BuiltMaze
            {
                HalfWidth = grid.Width * CellSize * 0.5f,
                HalfDepth = grid.Height * CellSize * 0.5f
            };

            Material floorMaterial = MakeMaterial(FloorColor);
            Material wallMaterial = MakeMaterial(WallColor);
            Material trimMaterial = MakeMaterial(WallTopColor, emission: 0.25f);
            Material startMaterial = MakeMaterial(StartColor, emission: 0.6f);
            Material exitMaterial = MakeMaterial(ExitColor, emission: 1.4f);
            Material starMaterial = MakeMaterial(StarColor, emission: 1.1f);

            BuildFloor(grid, parent, floorMaterial);
            BuildWalls(grid, parent, wallMaterial, trimMaterial, built);

            var startCell = new CellPos(0, 0);
            built.StartPosition = CellToWorld(grid, startCell);
            BuildPad(parent, built.StartPosition, startMaterial, "StartPad");

            built.ExitCell = grid.FarthestCellFrom(startCell);
            built.ExitPosition = CellToWorld(grid, built.ExitCell);
            built.ExitPortal = BuildExitPortal(parent, built.ExitPosition, exitMaterial);

            BuildStars(grid, starCount, parent, starMaterial, built);
            return built;
        }

        private static void BuildFloor(MazeGrid grid, Transform parent, Material material)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.localScale = new Vector3(
                grid.Width * CellSize + WallThickness,
                0.2f,
                grid.Height * CellSize + WallThickness);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(floor.GetComponent<Collider>());
        }

        private static void BuildWalls(
            MazeGrid grid, Transform parent, Material wallMaterial, Material trimMaterial, BuiltMaze built)
        {
            for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                var cell = new CellPos(x, y);
                Vector3 center = CellToWorld(grid, cell);
                Walls walls = grid.GetWalls(cell);

                // East and North walls are emitted for every cell; West/South
                // only on the border, so shared walls are never duplicated.
                if ((walls & Walls.East) != 0)
                    AddWall(parent, wallMaterial, trimMaterial, built,
                        center + new Vector3(CellSize * 0.5f, 0f, 0f), vertical: true);
                if ((walls & Walls.North) != 0)
                    AddWall(parent, wallMaterial, trimMaterial, built,
                        center + new Vector3(0f, 0f, CellSize * 0.5f), vertical: false);
                if (x == 0 && (walls & Walls.West) != 0)
                    AddWall(parent, wallMaterial, trimMaterial, built,
                        center + new Vector3(-CellSize * 0.5f, 0f, 0f), vertical: true);
                if (y == 0 && (walls & Walls.South) != 0)
                    AddWall(parent, wallMaterial, trimMaterial, built,
                        center + new Vector3(0f, 0f, -CellSize * 0.5f), vertical: false);
            }
        }

        private static void AddWall(
            Transform parent, Material wallMaterial, Material trimMaterial,
            BuiltMaze built, Vector3 center, bool vertical)
        {
            float length = CellSize + WallThickness;
            Vector3 scale = vertical
                ? new Vector3(WallThickness, WallHeight, length)
                : new Vector3(length, WallHeight, WallThickness);

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = vertical ? "WallVertical" : "WallHorizontal";
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = new Vector3(center.x, WallHeight * 0.5f, center.z);
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            Object.Destroy(wall.GetComponent<Collider>());

            // A thin glowing cap makes the maze readable from the angled camera.
            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "WallTrim";
            trim.transform.SetParent(wall.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            trim.transform.localScale = new Vector3(1.15f, 0.07f, 1.02f);
            trim.GetComponent<Renderer>().sharedMaterial = trimMaterial;
            Object.Destroy(trim.GetComponent<Collider>());

            built.Walls.Add(new WallBox(
                center.x - scale.x * 0.5f, center.x + scale.x * 0.5f,
                center.z - scale.z * 0.5f, center.z + scale.z * 0.5f));
        }

        private static void BuildPad(Transform parent, Vector3 position, Material material, string name)
        {
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = position + new Vector3(0f, 0.03f, 0f);
            pad.transform.localScale = new Vector3(1.1f, 0.03f, 1.1f);
            pad.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(pad.GetComponent<Collider>());
        }

        private static GameObject BuildExitPortal(Transform parent, Vector3 position, Material material)
        {
            var portal = new GameObject("ExitPortal");
            portal.transform.SetParent(parent, false);
            portal.transform.localPosition = position;

            // Four glowing posts + a lintel read as a doorway from any angle.
            Vector3[] postOffsets =
            {
                new Vector3(-0.62f, 0.75f, -0.62f),
                new Vector3(0.62f, 0.75f, -0.62f),
                new Vector3(-0.62f, 0.75f, 0.62f),
                new Vector3(0.62f, 0.75f, 0.62f)
            };

            foreach (Vector3 offset in postOffsets)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "ExitPost";
                post.transform.SetParent(portal.transform, false);
                post.transform.localPosition = offset;
                post.transform.localScale = new Vector3(0.16f, 0.75f, 0.16f);
                post.GetComponent<Renderer>().sharedMaterial = material;
                Object.Destroy(post.GetComponent<Collider>());
            }

            GameObject lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.name = "ExitLintel";
            lintel.transform.SetParent(portal.transform, false);
            lintel.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            lintel.transform.localScale = new Vector3(1.45f, 0.16f, 1.45f);
            lintel.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(lintel.GetComponent<Collider>());

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "ExitOrb";
            orb.transform.SetParent(portal.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            orb.transform.localScale = Vector3.one * 0.55f;
            orb.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(orb.GetComponent<Collider>());

            var lightObject = new GameObject("ExitLight");
            lightObject.transform.SetParent(portal.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = ExitColor;
            light.intensity = 1.6f;
            light.range = 6f;

            return portal;
        }

        private static void BuildStars(
            MazeGrid grid, int starCount, Transform parent, Material material, BuiltMaze built)
        {
            Mesh starMesh = CreateOctahedronMesh();
            List<CellPos> deadEnds = grid.DeadEndsByDistanceFrom(new CellPos(0, 0));

            int placed = 0;
            foreach (CellPos cell in deadEnds)
            {
                if (placed >= starCount) break;
                if (cell == built.ExitCell) continue;

                var star = new GameObject($"Star_{placed + 1}");
                star.transform.SetParent(parent, false);
                star.transform.localPosition = CellToWorld(grid, cell) + new Vector3(0f, 0.75f, 0f);
                star.transform.localScale = new Vector3(0.42f, 0.62f, 0.42f);
                star.AddComponent<MeshFilter>().sharedMesh = starMesh;
                star.AddComponent<MeshRenderer>().sharedMaterial = material;

                built.Stars.Add(star);
                placed++;
            }
        }

        /// <summary>A stretched octahedron reads as a gem/star pickup without any imported model.</summary>
        private static Mesh CreateOctahedronMesh()
        {
            Vector3 top = new Vector3(0f, 1f, 0f);
            Vector3 bottom = new Vector3(0f, -1f, 0f);
            Vector3 north = new Vector3(0f, 0f, 1f);
            Vector3 east = new Vector3(1f, 0f, 0f);
            Vector3 south = new Vector3(0f, 0f, -1f);
            Vector3 west = new Vector3(-1f, 0f, 0f);

            var vertices = new[]
            {
                top, north, east,   top, east, south,   top, south, west,   top, west, north,
                bottom, east, north, bottom, south, east, bottom, west, south, bottom, north, west
            };

            var triangles = new int[vertices.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            var mesh = new Mesh { name = "StarOctahedron" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MakeMaterial(Color color, float emission = 0f)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            return material;
        }
    }
}
