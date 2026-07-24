namespace backend.Services;

public static class StudentLevelService
{
    public static int GetRequiredPointsForNextLevel(int level)
    {
        var safeLevel = Math.Max(1, level);
        return safeLevel * safeLevel * 100;
    }

    public static int GetLevelByPoints(int points)
    {
        var safePoints = Math.Max(0, points);
        var level = 1;

        while (safePoints >= GetRequiredPointsForNextLevel(level))
        {
            level++;
        }

        return level;
    }

    public static int GetLevelStartPoints(int level)
    {
        if (level <= 1)
            return 0;

        var previousLevel = level - 1;
        return previousLevel * previousLevel * 100;
    }

    public static int GetProgressToNextLevel(int points, int level)
    {
        var levelStart = GetLevelStartPoints(level);
        var nextLevel = GetRequiredPointsForNextLevel(level);
        var currentProgress = Math.Max(0, points - levelStart);
        var levelRange = Math.Max(1, nextLevel - levelStart);

        return Math.Clamp((int)Math.Round((double)currentProgress / levelRange * 100), 0, 100);
    }
}
