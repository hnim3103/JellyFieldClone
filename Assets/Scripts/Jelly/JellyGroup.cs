using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JellyGame {
    public class JellyGroup : MonoBehaviour {
        [SerializeField] private JellyColor topLeft = JellyColor.Aquamarine;
        [SerializeField] private JellyColor topRight = JellyColor.Aquamarine;
        [SerializeField] private JellyColor bottomLeft = JellyColor.Aquamarine;
        [SerializeField] private JellyColor bottomRight = JellyColor.Aquamarine;

        [SerializeField] private GameObject prefab1x1;
        [SerializeField] private GameObject prefab1x2H;
        [SerializeField] private GameObject prefab2x1V;
        [SerializeField] private GameObject prefab2x2;

        [SerializeField] private ColorMaterialMapping[] colorMaterials;

        [SerializeField] private JellySquish squishEffect;
        [SerializeField] private Transform visualContainer;

        [Header("Expand Animation")]
        [SerializeField] private float expandDuration = 0.35f;
        [SerializeField] private float expandSquash = 0.2f;

        public bool IsPlaced { get; set; }

        public void Jiggle(float intensity = 0.3f) {
            if (squishEffect != null) squishEffect.ApplyJiggle(intensity);
        }

        public void Stretch() {
            if (squishEffect != null) squishEffect.ApplyStretch();
        }

        public void Squish() {
            if (squishEffect != null) squishEffect.ApplySquish();
        }

        // Quadrant rects in local (x right, y up) quadrant space; checked in this order so
        // the biggest same-color shape wins, matching how pieces are rendered.
        private static readonly RectInt[] PieceShapes = {
            new RectInt(0, 0, 2, 2),
            new RectInt(0, 1, 2, 1), new RectInt(0, 0, 2, 1),
            new RectInt(0, 0, 1, 2), new RectInt(1, 0, 1, 2),
            new RectInt(0, 1, 1, 1), new RectInt(1, 1, 1, 1), new RectInt(0, 0, 1, 1), new RectInt(1, 0, 1, 1),
        };

        /// <summary>
        /// Splits a 2x2 color layout into rectangular same-color pieces.
        /// </summary>
        public static List<RectInt> GetPieces(JellyColor[,] colors) {
            List<RectInt> pieces = new List<RectInt>();
            bool[,] taken = new bool[2, 2];

            foreach (RectInt shape in PieceShapes) {
                JellyColor color = colors[shape.x, shape.y];
                if (color == JellyColor.None) continue;

                bool fits = true;
                foreach (Vector2Int p in shape.allPositionsWithin)
                    if (taken[p.x, p.y] || colors[p.x, p.y] != color) fits = false;
                if (!fits) continue;

                foreach (Vector2Int p in shape.allPositionsWithin)
                    taken[p.x, p.y] = true;
                pieces.Add(shape);
            }
            return pieces;
        }

        public static Vector3 PieceCenter(RectInt piece) {
            return new Vector3((piece.x + piece.width * 0.5f - 1f) * 0.5f, 0f, (piece.y + piece.height * 0.5f - 1f) * 0.5f);
        }

        public Vector3 GetSubWorldPosition(int localX, int localY) {
            return transform.TransformPoint(PieceCenter(new RectInt(localX, localY, 1, 1)));
        }

        private Dictionary<JellyColor, Material> matDict;

        private void Awake() {
            InitMaterialDict();
            RefreshVisual();
        }

        private void InitMaterialDict() {
            matDict = new Dictionary<JellyColor, Material>();
            if (colorMaterials == null) return;
            foreach (var mapping in colorMaterials) {
                if (!matDict.ContainsKey(mapping.color)) {
                    matDict.Add(mapping.color, mapping.material);
                }
            }
        }

        public void Setup(JellyColor tl, JellyColor tr, JellyColor bl, JellyColor br) {
            topLeft = tl;
            topRight = tr;
            bottomLeft = bl;
            bottomRight = br;
            RefreshVisual();
        }

        public JellyColor GetSubColor(int localX, int localY) {
            if (localX == 0 && localY == 1) return topLeft;
            if (localX == 1 && localY == 1) return topRight;
            if (localX == 0 && localY == 0) return bottomLeft;
            if (localX == 1 && localY == 0) return bottomRight;
            return JellyColor.None;
        }
        public void SetSubColor(int localX, int localY, JellyColor color) {
            if (localX == 0 && localY == 1) topLeft = color;
            else if (localX == 1 && localY == 1) topRight = color;
            else if (localX == 0 && localY == 0) bottomLeft = color;
            else if (localX == 1 && localY == 0) bottomRight = color;
        }

        public JellyColor[,] GetColors() {
            JellyColor[,] colors = new JellyColor[2, 2];
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                    colors[x, y] = GetSubColor(x, y);
            return colors;
        }

        public void SetColors(JellyColor[,] colors) {
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                    SetSubColor(x, y, colors[x, y]);
        }

        [ContextMenu("Refresh Visual")]
        public void RefreshVisual() {
            RefreshVisual(null);
        }

        /// <param name="grown">Pieces that expanded (from -> to); their meshes animate from the old rect.</param>
        public void RefreshVisual(List<(RectInt from, RectInt to)> grown) {
            InitMaterialDict();

            if (visualContainer == null) return;

            StopAllCoroutines();
            for (int i = visualContainer.childCount - 1; i >= 0; i--) {
                if (Application.isPlaying)
                    Destroy(visualContainer.GetChild(i).gameObject);
                else
                    DestroyImmediate(visualContainer.GetChild(i).gameObject);
            }

            foreach (RectInt piece in GetPieces(GetColors())) {
                Transform mesh = SpawnSubMesh(piece, GetSubColor(piece.x, piece.y));
                if (grown == null || !Application.isPlaying) continue;
                foreach (var g in grown) {
                    if (g.to.Equals(piece)) StartCoroutine(AnimateExpand(mesh, g.from, g.to));
                }
            }

            if (squishEffect != null) squishEffect.ApplySquish();
        }

        private IEnumerator AnimateExpand(Transform mesh, RectInt from, RectInt to) {
            Vector3 startPos = PieceCenter(from);
            Vector3 endPos = PieceCenter(to);
            Vector3 startScale = new Vector3((float)from.width / to.width, 1f, (float)from.height / to.height);

            for (float t = 0f; t < expandDuration; t += Time.deltaTime) {
                if (mesh == null) yield break;
                float n = t / expandDuration;
                float k = EaseOutBack(n);
                Vector3 scale = Vector3.LerpUnclamped(startScale, Vector3.one, k);
                // Flatten while flowing into the gap, like goo spreading out
                scale.y = 1f - expandSquash * Mathf.Sin(n * Mathf.PI);
                mesh.localPosition = Vector3.LerpUnclamped(startPos, endPos, k);
                mesh.localScale = scale;
                yield return null;
            }

            if (mesh == null) yield break;
            mesh.localPosition = endPos;
            mesh.localScale = Vector3.one;
        }

        private static float EaseOutBack(float t) {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private Transform SpawnSubMesh(RectInt piece, JellyColor color) {
            GameObject prefab = piece.width == 2
                ? (piece.height == 2 ? prefab2x2 : prefab1x2H)
                : (piece.height == 2 ? prefab2x1V : prefab1x1);

            GameObject obj;
            if (prefab != null) {
                obj = Instantiate(prefab, visualContainer);
            }
            else {
                obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.transform.SetParent(visualContainer, false);
            }

            obj.name = $"Mesh_{piece.height}x{piece.width}_{piece.x}{piece.y}";
            obj.transform.localPosition = PieceCenter(piece);

            if (matDict != null && matDict.TryGetValue(color, out Material mat)) {
                Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers) {
                    r.sharedMaterial = mat;
                }
            }
            return obj.transform;
        }
    }
}
