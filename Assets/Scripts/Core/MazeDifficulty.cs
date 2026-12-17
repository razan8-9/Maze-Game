namespace MazeGame.Core
{
    public enum MazeDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    /// <summary>Tuning values for one difficulty level.</summary>
    public readonly struct MazeSettings
    {
        public MazeSettings(int width, int height, int starCount, float playerSpeed)
        {
            Width = width;
            Height = height;
            StarCount = starCount;
            PlayerSpeed = playerSpeed;
        }

        public int Width { get; }
        public int Height { get; }
        public int StarCount { get; }

        /// <summary>Player speed in world units per second (one cell = 2 units).</summary>
        public float PlayerSpeed { get; }

        public static MazeSettings For(MazeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case MazeDifficulty.Easy:
                    return new MazeSettings(width: 12, height: 9, starCount: 3, playerSpeed: 6.5f);
                case MazeDifficulty.Hard:
                    return new MazeSettings(width: 26, height: 19, starCount: 7, playerSpeed: 8.5f);
                case MazeDifficulty.Medium:
                default:
                    return new MazeSettings(width: 18, height: 13, starCount: 5, playerSpeed: 7.5f);
            }
        }
    }
}
