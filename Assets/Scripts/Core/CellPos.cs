using System;

namespace MazeGame.Core
{
    /// <summary>
    /// Integer coordinates of one maze cell. Kept free of Unity types so the
    /// generation logic can be unit-tested outside the engine.
    /// </summary>
    public readonly struct CellPos : IEquatable<CellPos>
    {
        public CellPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public CellPos Offset(int dx, int dy) => new CellPos(X + dx, Y + dy);

        public bool Equals(CellPos other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is CellPos other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(CellPos left, CellPos right) => left.Equals(right);

        public static bool operator !=(CellPos left, CellPos right) => !left.Equals(right);

        public override string ToString() => $"({X}, {Y})";
    }
}
