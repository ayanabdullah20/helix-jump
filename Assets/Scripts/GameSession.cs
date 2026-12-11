using UnityEngine;

public enum GameMode { Levels, Endless }

// Shared between the start screen and the game scene.
public static class GameSession
{
    // Levels is the default, so pressing Play in MainScene directly in the Editor starts a level.
    public static GameMode Mode = GameMode.Levels;

    const string LevelKey = "Level";

    // The level the player is on (starts at 1), saved on the device.
    public static int Level
    {
        get => Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1));
        set { PlayerPrefs.SetInt(LevelKey, Mathf.Max(1, value)); PlayerPrefs.Save(); }
    }

    // How many normal stacks a level has before the finish platform.
    public static int StacksForLevel(int level) => Mathf.Min(10 + level * 2, 50);

    // Difficulty tier (0 = easiest) for a level.
    public static int DifficultyForLevel(int level)
    {
        if (level <= 2) return 0;
        if (level <= 5) return 1;
        if (level <= 9) return 2;
        if (level <= 14) return 3;
        return 4;
    }

    // Difficulty tier in Endless mode: one tier harder every 30 cleared stacks (300 points).
    public static int DifficultyForScore(float score) => Mathf.Min(4, (int)score / 300);
}
