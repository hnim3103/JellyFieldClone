using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using JellyGame;

// Temporary repro harness: drives the real JellyMerger on a small grid in edit mode.
public static class JellyMatchSim {
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    const JellyColor _ = JellyColor.None, R = JellyColor.Ruby, G = JellyColor.Emerald, B = JellyColor.Sapphire, T = JellyColor.Topaz, Q = JellyColor.Aquamarine;

    static GridManager grid; static JellyMerger merger; static JellyGroup prefab;

    [MenuItem("Tools/Jelly/Run Match Simulation")]
    public static void Run() {
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Jellies/JellyGroup.prefab").GetComponent<JellyGroup>();
        Scenario("different colors adjacent (expect no pop)",
            (0, 0, new[] { R, R, G, G }), (1, 0, new[] { B, B, T, T }));
        Scenario("one shared color on edge",
            (0, 0, new[] { R, R, G, G }), (1, 0, new[] { R, T, Q, T }));
        Scenario("vertical neighbours, different",
            (0, 0, new[] { R, G, R, G }), (0, 1, new[] { B, T, B, T }));
        Scenario("vertical neighbours, shared bottom/top",
            (0, 0, new[] { R, G, B, B }), (0, 1, new[] { T, T, R, Q }));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Scenario(string name, params (int x, int y, JellyColor[] c)[] placements) {
        var root = new GameObject("sim");
        grid = root.AddComponent<GridManager>();
        var cells = new Cell[3, 3];
        for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) {
            var go = new GameObject($"c{x}{y}"); go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(x, 0, y);
            cells[x, y] = go.AddComponent<Cell>(); cells[x, y].Initialize(x, y);
        }
        typeof(GridManager).GetField("cells", F).SetValue(grid, cells);
        merger = root.AddComponent<JellyMerger>();
        typeof(JellyMerger).GetField("gridManager", F).SetValue(merger, grid);
        typeof(JellyMerger).GetField("minMatchToPop", F).SetValue(merger, 2);

        var sb = new StringBuilder($"[Sim] === {name}\n");
        Cell last = null;
        foreach (var (x, y, c) in placements) {
            var j = Object.Instantiate(prefab);
            j.Setup(c[0], c[1], c[2], c[3]);
            j.IsPlaced = true;
            cells[x, y].SetJelly(j);
            last = cells[x, y];
        }
        sb.Append(Dump(cells, "before"));
        var match = typeof(JellyMerger).GetMethod("MatchAt", F);
        var pending = new HashSet<Cell> { last };
        for (int wave = 1; pending.Count > 0 && wave < 10; wave++) {
            var next = new HashSet<Cell>();
            foreach (var cell in pending) next.UnionWith((HashSet<Cell>)match.Invoke(merger, new object[] { cell, wave - 1 }));
            pending = next;
            sb.Append(Dump(cells, $"after wave {wave}"));
        }
        Debug.Log(sb.ToString());
        Object.DestroyImmediate(root);
    }

    static string Dump(Cell[,] cells, string label) {
        var sb = new StringBuilder($"  {label}:\n");
        for (int y = 2; y >= 0; y--) {
            for (int half = 1; half >= 0; half--) {
                sb.Append("    ");
                for (int x = 0; x < 3; x++) {
                    var j = cells[x, y].OccupyingJelly;
                    for (int lx = 0; lx < 2; lx++) sb.Append(j == null ? '.' : Letter(j.GetSubColor(lx, half)));
                    sb.Append(' ');
                }
                sb.Append('\n');
            }
        }
        return sb.ToString();
    }

    static char Letter(JellyColor c) => c == JellyColor.None ? '_' : c.ToString()[0];
}
