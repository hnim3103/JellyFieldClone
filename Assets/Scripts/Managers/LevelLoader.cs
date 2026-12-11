using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LevelTarget {
    public int color;  // JellyColor enum value
    public int count;  // Number of sub-blocks to pop
}

[Serializable]
public class LevelData {
    public int id;
    public int width;
    public int height;
    public float cellSize;

    public int[] cells;
    public LevelTarget[] targets;
    public int preFilledCount;
    // Chance a spawned sub-block uses a goal color; lower = harder
    public float goalWeight = 0.7f;
    public bool isEndless;

    public int GetCell(int x, int y) {
        return cells[y * width + x];
    }
}


public class LevelLoader : MonoBehaviour {
    public static LevelData LoadLevel(int levelId) {
        string fileName = $"Levels/level_{levelId:D3}";

        TextAsset json = Resources.Load<TextAsset>(fileName);

        // No hand-made level left: endless mode
        if (json == null) {
            return GenerateEndless(levelId);
        }

        return JsonUtility.FromJson<LevelData>(json.text);
    }

    /// <summary>
    /// Builds a procedural level that gets harder with each id. Seeded by id so retries get the same board.
    /// </summary>
    public static LevelData GenerateEndless(int levelId) {
        int lastHandmade = levelId - 1;
        while (lastHandmade > 0 && Resources.Load<TextAsset>($"Levels/level_{lastHandmade:D3}") == null) lastHandmade--;
        int n = levelId - lastHandmade; // endless stage, 1-based

        System.Random rng = new System.Random(levelId);
        LevelData level = new LevelData {
            id = levelId,
            width = 4,
            height = 5,
            cellSize = 1f,
            isEndless = true,
        };

        // Punch a few holes into the board; more as stages go on
        level.cells = new int[level.width * level.height];
        for (int i = 0; i < level.cells.Length; i++) level.cells[i] = 1;
        int holes = Mathf.Min(1 + n / 3, 5);
        for (int h = 0; h < holes; h++) level.cells[rng.Next(level.cells.Length)] = 0;

        int openCells = 0;
        foreach (int c in level.cells) openCells += c;

        // More goal colors, bigger counts, fewer goal-colored spawns as n grows
        int goalCount = Mathf.Min(2 + n / 3, 4);
        List<JellyColor> pool = new List<JellyColor>(ColorUtils.AllColors);
        level.targets = new LevelTarget[goalCount];
        for (int i = 0; i < goalCount; i++) {
            int pick = rng.Next(pool.Count);
            level.targets[i] = new LevelTarget { color = (int)pool[pick], count = Mathf.Min(14 + 2 * n, 40) };
            pool.RemoveAt(pick);
        }

        level.goalWeight = Mathf.Max(0.25f, 0.4f - 0.02f * n);
        level.preFilledCount = Mathf.Min(2 + n / 2, openCells / 3);
        return level;
    }
}
