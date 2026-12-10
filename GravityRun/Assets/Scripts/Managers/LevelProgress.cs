using UnityEngine;

public static class LevelProgress
{
    private const string CompletedKeyPrefix =
        "TimeCat.LevelCompleted.";

    private static string GetKey(string sceneName)
    {
        return CompletedKeyPrefix +
               sceneName.Trim().ToLowerInvariant();
    }

    public static bool IsCompleted(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return false;
        }

        return PlayerPrefs.GetInt(GetKey(sceneName), 0) == 1;
    }

    public static void MarkCompleted(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) ||
            IsCompleted(sceneName))
        {
            return;
        }

        PlayerPrefs.SetInt(GetKey(sceneName), 1);
        PlayerPrefs.Save();
    }

    public static bool IsUnlocked(
        LevelSequence sequence,
        int levelIndex)
    {
        if (sequence == null ||
            levelIndex < 0 ||
            levelIndex >= sequence.Count)
        {
            return false;
        }

        // The first entry is always available.
        if (levelIndex == 0)
        {
            return true;
        }

        // Use the predecessor from the current level order.
        string previousScene =
            sequence.GetSceneName(levelIndex - 1);

        return IsCompleted(previousScene);
    }

    public static void ClearProgress(LevelSequence sequence)
    {
        if (sequence == null)
        {
            return;
        }

        // Delete only completion records belonging to this sequence.
        for (int i = 0; i < sequence.Count; i++)
        {
            string sceneName = sequence.GetSceneName(i);

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                continue;
            }

            PlayerPrefs.DeleteKey(GetKey(sceneName));
        }

        PlayerPrefs.Save();
    }
}