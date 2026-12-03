using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "MainLevelSequence",
    menuName = "Game/Level Sequence"
)]
public class LevelSequence : ScriptableObject
{
    [Header("Scenes In Play Order")]
    [SerializeField]
    private List<string> sceneNames = new List<string>();

    public int Count => sceneNames.Count;

    public string GetSceneName(int index)
    {
        return sceneNames[index]?.Trim();
    }

    public int FindSceneIndex(string sceneName)
    {
        for (int i = 0; i < sceneNames.Count; i++)
        {
            if (string.Equals(
                GetSceneName(i),
                sceneName,
                StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private void OnValidate()
    {
        HashSet<string> usedNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < sceneNames.Count; i++)
        {
            string sceneName = GetSceneName(i);

            if (string.IsNullOrEmpty(sceneName))
            {
                continue;
            }

            if (!usedNames.Add(sceneName))
            {
                Debug.LogWarning(
                    $"LevelSequence: Duplicate scene name '{sceneName}'. " +
                    "Each scene should appear only once.",
                    this
                );
            }
        }
    }
}