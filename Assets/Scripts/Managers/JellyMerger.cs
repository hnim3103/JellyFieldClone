using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using JellyGame;

public class JellyMerger : MonoBehaviour {
    [SerializeField] private PlacementSystem placementSystem;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private int minMatchToPop = 2;
    [Tooltip("Pause between chain steps so the expand animation can play before the next match.")]
    [SerializeField] private float chainStepDelay = 0.35f;

    private int activeChains;

    private void OnEnable() {
        if (placementSystem != null) {
            placementSystem.OnJellyPlaced += CheckAndMatchAt;
        }
    }

    private void OnDisable() {
        if (placementSystem != null) {
            placementSystem.OnJellyPlaced -= CheckAndMatchAt;
        }
    }

    private struct SubPos {
        public int cellX, cellY;
        public int localX, localY;

        public SubPos(int cx, int cy, int lx, int ly) {
            cellX = cx; cellY = cy; localX = lx; localY = ly;
        }
    }

    // Sub-blocks form a "global" grid at twice the cell resolution: global = cell * 2 + local.
    private static Vector2Int ToGlobal(int cellX, int cellY, int localX, int localY) {
        return new Vector2Int(cellX * 2 + localX, cellY * 2 + localY);
    }

    private static SubPos FromGlobal(Vector2Int g) {
        int cx = Mathf.FloorToInt(g.x / 2f);
        int cy = Mathf.FloorToInt(g.y / 2f);
        return new SubPos(cx, cy, g.x - cx * 2, g.y - cy * 2);
    }

    public void CheckAndMatchAt(Cell placedCell) {
        StartCoroutine(ResolveChain(placedCell));
    }

    private IEnumerator ResolveChain(Cell placedCell) {
        activeChains++;

        HashSet<Cell> pending = new HashSet<Cell> { placedCell };
        for (int step = 0; pending.Count > 0; step++) {
            HashSet<Cell> next = new HashSet<Cell>();
            foreach (Cell cell in pending) {
                next.UnionWith(MatchAt(cell, step));
            }
            pending = next;

            if (pending.Count > 0) {
                yield return new WaitForSeconds(chainStepDelay);
                if (scoreManager != null && scoreManager.IsGoalComplete()) break;
            }
        }

        activeChains--;
        // Check lose only after every running chain finishes
        if (activeChains == 0 && scoreManager != null) {
            scoreManager.CheckLoseCondition();
        }
    }

    /// <summary>
    /// Pops every match touching this cell; returns the cells whose pieces expanded (to re-check next step).
    /// </summary>
    private HashSet<Cell> MatchAt(Cell placedCell, int chainStep) {
        if (placedCell == null || !placedCell.IsOccupied) return new HashSet<Cell>();

        List<SubPos> matchedGroup = new List<SubPos>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        for (int lx = 0; lx < 2; lx++) {
            for (int ly = 0; ly < 2; ly++) {

                JellyColor color = placedCell.OccupyingJelly.GetSubColor(lx, ly);
                if (color == JellyColor.None) continue;
                if (visited.Contains(ToGlobal(placedCell.X, placedCell.Y, lx, ly))) continue;

                List<SubPos> currentConnectedGroup = FindConnectedSubBlocks(new SubPos(placedCell.X, placedCell.Y, lx, ly), color, visited);

                HashSet<Cell> distinctCells = new HashSet<Cell>();
                foreach(SubPos pos in currentConnectedGroup) {
                    Cell cell = gridManager.GetCell(pos.cellX, pos.cellY);
                    if(cell != null)
                        distinctCells.Add(cell);
                }

                if (distinctCells.Count >= minMatchToPop) {
                    matchedGroup.AddRange(currentConnectedGroup);
                }
            }
        }

        return matchedGroup.Count > 0 ? ExecutePop(matchedGroup, chainStep) : new HashSet<Cell>();
    }

    private List<SubPos> FindConnectedSubBlocks(SubPos start, JellyColor targetColor, HashSet<Vector2Int> visited) {
        List<SubPos> group = new List<SubPos>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        Vector2Int startGlobal = ToGlobal(start.cellX, start.cellY, start.localX, start.localY);
        queue.Enqueue(startGlobal);
        visited.Add(startGlobal);

        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        while (queue.Count > 0) {
            Vector2Int current = queue.Dequeue();
            group.Add(FromGlobal(current));

            foreach (Vector2Int dir in dirs) {
                Vector2Int neighborGlobal = current + dir;
                if (visited.Contains(neighborGlobal)) continue;

                SubPos n = FromGlobal(neighborGlobal);
                Cell neighborCell = gridManager.GetCell(n.cellX, n.cellY);
                if (neighborCell != null && neighborCell.IsOccupied &&
                    neighborCell.OccupyingJelly.GetSubColor(n.localX, n.localY) == targetColor) {
                    visited.Add(neighborGlobal);
                    queue.Enqueue(neighborGlobal);
                }
            }
        }

        return group;
    }

    private HashSet<Cell> ExecutePop(List<SubPos> matchedGroup, int chainStep) {
        HashSet<Cell> affectedCells = new HashSet<Cell>();
        HashSet<Cell> spreadCells = new HashSet<Cell>();
        Dictionary<JellyColor, int> poppedCounts = new Dictionary<JellyColor, int>();

        foreach (SubPos pos in matchedGroup) {
            Cell cell = gridManager.GetCell(pos.cellX, pos.cellY);
            if (cell != null && cell.IsOccupied) {
                // Count and trigger VFX for the color before clearing it
                JellyColor color = cell.OccupyingJelly.GetSubColor(pos.localX, pos.localY);
                if (color != JellyColor.None) {
                    if (!poppedCounts.ContainsKey(color))
                        poppedCounts[color] = 0;
                    poppedCounts[color]++;

                    // Play Pop VFX
                    Vector3 worldPos = cell.OccupyingJelly.GetSubWorldPosition(pos.localX, pos.localY);
                    if (JellyPopVFX.Instance != null) {
                        JellyPopVFX.Instance.PlayPopFX(worldPos, color);
                    }
                }

                cell.OccupyingJelly.SetSubColor(pos.localX, pos.localY, JellyColor.None);
                affectedCells.Add(cell);
            }
        }

        // Each chain step pops a little higher, for a rising combo feel
        Sfx.Play("pop", 1f + 0.12f * Mathf.Min(chainStep, 6));

        // Report popped colors to score manager
        if (scoreManager != null && poppedCounts.Count > 0) {
            scoreManager.RegisterPoppedBlocks(poppedCounts);
        }

        foreach (Cell cell in affectedCells) {
            JellyGroup jelly = cell.OccupyingJelly;
            if (jelly == null) continue; // Already cleared by another chain

            JellyColor[,] colors = jelly.GetColors();
            List<(RectInt from, RectInt to)> grown = ExpandPieces(colors);

            if (JellyGroup.GetPieces(colors).Count == 0) {
                Destroy(jelly.gameObject);
                cell.ClearJelly();
            }
            else {
                if (grown.Count > 0) Sfx.Play("expand", Random.Range(0.9f, 1.1f), 0.7f);
                jelly.SetColors(colors);
                jelly.RefreshVisual(grown);
                jelly.Jiggle(0.4f);
                spreadCells.Add(cell);
            }
        }

        // Jiggle neighbor cells that weren't popped (ripple effect)
        JiggleNeighbors(affectedCells);

        return spreadCells;
    }

    private void JiggleNeighbors(HashSet<Cell> affectedCells) {
        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };
        HashSet<Cell> neighbors = new HashSet<Cell>();

        foreach (Cell cell in affectedCells) {
            for (int i = 0; i < 4; i++) {
                Cell neighbor = gridManager.GetCell(cell.X + dx[i], cell.Y + dy[i]);
                if (neighbor != null && neighbor.IsOccupied && !affectedCells.Contains(neighbor)) {
                    neighbors.Add(neighbor);
                }
            }
        }

        foreach (Cell neighbor in neighbors) {
            neighbor.OccupyingJelly.Jiggle(0.2f);
        }
    }

    /// <summary>
    /// Fills empty quadrants by growing surviving pieces along a full side, so every piece
    /// stays a rectangle (never an L-shape). Mutates colors; returns each grown piece's from -> to rect.
    /// </summary>
    public static List<(RectInt from, RectInt to)> ExpandPieces(JellyColor[,] colors) {
        List<RectInt> pieces = JellyGroup.GetPieces(colors);
        List<RectInt> original = new List<RectInt>(pieces);

        // Each step grows one piece by one row/column; prefer the growth that fills the most space
        while (true) {
            int best = -1;
            RectInt bestRect = default;
            int bestGain = 0;

            for (int i = 0; i < pieces.Count; i++) {
                RectInt p = pieces[i];
                RectInt[] options = {
                    new RectInt(p.x - 1, p.y, p.width + 1, p.height),
                    new RectInt(p.x, p.y, p.width + 1, p.height),
                    new RectInt(p.x, p.y - 1, p.width, p.height + 1),
                    new RectInt(p.x, p.y, p.width, p.height + 1),
                };
                foreach (RectInt g in options) {
                    if (g.xMin < 0 || g.yMin < 0 || g.xMax > 2 || g.yMax > 2) continue;
                    if (!IsEmptyOutside(colors, g, p)) continue;

                    int gain = g.width * g.height - p.width * p.height;
                    if (gain > bestGain) {
                        best = i; bestRect = g; bestGain = gain;
                    }
                }
            }

            if (best < 0) break;

            JellyColor color = colors[pieces[best].x, pieces[best].y];
            foreach (Vector2Int q in bestRect.allPositionsWithin) colors[q.x, q.y] = color;
            pieces[best] = bestRect;
        }

        List<(RectInt from, RectInt to)> grown = new List<(RectInt from, RectInt to)>();
        for (int i = 0; i < pieces.Count; i++) {
            if (!pieces[i].Equals(original[i])) grown.Add((original[i], pieces[i]));
        }
        return grown;
    }

    private static bool IsEmptyOutside(JellyColor[,] colors, RectInt grown, RectInt piece) {
        foreach (Vector2Int q in grown.allPositionsWithin) {
            if (!piece.Contains(q) && colors[q.x, q.y] != JellyColor.None) return false;
        }
        return true;
    }
}
