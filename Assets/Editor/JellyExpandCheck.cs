using UnityEditor;
using UnityEngine;
using JellyGame;

// Self-check for JellyMerger.ExpandPieces. Run from the menu or with -executeMethod JellyExpandCheck.Run
public static class JellyExpandCheck {
    private const JellyColor _ = JellyColor.None, A = JellyColor.Ruby, B = JellyColor.Emerald, C = JellyColor.Topaz;

    [MenuItem("Tools/Jelly/Run Expand Self-Check")]
    public static void Run() {
        int failed = 0;
        // Layouts are written as rows: { top-left, top-right, bottom-left, bottom-right }
        // Left column A, popped TR: C must grow up (not A into an L)
        failed += Check("left column + popped TR", new[] { A, _, A, C }, new[] { A, C, A, C });
        // Diagonal survivors split the cell into two full rectangles
        failed += Check("diagonal survivors", new[] { _, B, C, _ }, new[] { B, B, C, C });
        // Bottom row popped: both top singles grow down
        failed += Check("bottom row popped", new[] { A, B, _, _ }, new[] { A, B, A, B });
        // Top row piece popped under it: bottom singles grow up
        failed += Check("top row popped", new[] { _, _, B, C }, new[] { B, C, B, C });
        // Last survivor fills the whole cell
        failed += Check("single survivor", new[] { _, _, _, C }, new[] { C, C, C, C });

        foreach (var (name, layout) in new[] {
            ("left column + popped TR", new[] { A, _, A, C }), ("diagonal survivors", new[] { _, B, C, _ }),
            ("three singles", new[] { A, B, C, _ }), ("top row + one", new[] { A, A, _, C }) }) {
            JellyColor[,] c = ToGrid(layout);
            JellyMerger.ExpandPieces(c);
            int area = 0;
            foreach (RectInt p in JellyGroup.GetPieces(c)) area += p.width * p.height;
            if (area != 4) { Debug.LogError($"[ExpandCheck] {name}: cell not fully covered by rectangles"); failed++; }
        }

        Debug.Log(failed == 0 ? "[ExpandCheck] all passed" : $"[ExpandCheck] {failed} FAILED");
        if (Application.isBatchMode) EditorApplication.Exit(failed == 0 ? 0 : 1);
    }

    private static JellyColor[,] ToGrid(JellyColor[] l) {
        JellyColor[,] c = new JellyColor[2, 2];
        c[0, 1] = l[0]; c[1, 1] = l[1]; c[0, 0] = l[2]; c[1, 0] = l[3];
        return c;
    }

    private static int Check(string name, JellyColor[] before, JellyColor[] expected) {
        JellyColor[,] c = ToGrid(before);
        JellyMerger.ExpandPieces(c);
        JellyColor[,] e = ToGrid(expected);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                if (c[x, y] != e[x, y]) {
                    Debug.LogError($"[ExpandCheck] {name}: quadrant ({x},{y}) is {c[x, y]}, expected {e[x, y]}");
                    return 1;
                }
        return 0;
    }
}
