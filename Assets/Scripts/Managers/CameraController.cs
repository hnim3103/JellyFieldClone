using UnityEngine;

public class CameraController : MonoBehaviour {
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float padding = 0.5f;
    [SerializeField] private Transform[] additionalFitTargets;
    [Tooltip("Height of the top HUD (title + goals) in the HUD canvas's reference pixels; kept clear of the board.")]
    [SerializeField] private float hudHeight = 440f;
    [SerializeField] private Canvas hudCanvas;

    public void FitToGrid(Transform gridContainer) {
        Renderer[] renderers = gridContainer.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        if (additionalFitTargets != null) {
            foreach (Transform t in additionalFitTargets) {
                if (t == null) continue;
                Renderer r = t.GetComponent<Renderer>();
                if (r != null)
                    bounds.Encapsulate(r.bounds);
                else
                    bounds.Encapsulate(t.position);
            }
        }

        Fit(bounds);
    }

    public void Fit(Bounds bounds) {
        Transform cam = targetCamera.transform;

        Vector3 ext = bounds.extents;

        Vector3[] corners = {
            bounds.center + new Vector3(-ext.x,-ext.y,-ext.z),
            bounds.center + new Vector3(-ext.x,-ext.y, ext.z),
            bounds.center + new Vector3(-ext.x, ext.y,-ext.z),
            bounds.center + new Vector3(-ext.x, ext.y, ext.z),

            bounds.center + new Vector3( ext.x,-ext.y,-ext.z),
            bounds.center + new Vector3( ext.x,-ext.y, ext.z),
            bounds.center + new Vector3( ext.x, ext.y,-ext.z),
            bounds.center + new Vector3( ext.x, ext.y, ext.z),
        };

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        Matrix4x4 worldToCamera = cam.worldToLocalMatrix;

        foreach (Vector3 corner in corners) {
            Vector3 p = worldToCamera.MultiplyPoint(corner);

            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }

        float width = maxX - minX;
        float height = maxY - minY;

        // The HUD's share of the screen depends on aspect (bigger in landscape), so measure it
        float scale = hudCanvas != null ? hudCanvas.scaleFactor : 1f;
        float topReserved = Mathf.Clamp(hudHeight * scale / targetCamera.pixelHeight, 0f, 0.5f);

        // Content only gets the screen below the HUD band
        float verticalSize = height * 0.5f / (1f - topReserved);
        float horizontalSize = width * 0.5f / targetCamera.aspect;

        targetCamera.orthographicSize = Mathf.Max(verticalSize, horizontalSize) + padding;

        float centerX = (minX + maxX) * 0.5f;
        // Shift so the content is centred in the free area, not the whole screen
        float centerY = (minY + maxY) * 0.5f + targetCamera.orthographicSize * topReserved;

        Vector3 worldOffset = cam.right * centerX + cam.up * centerY;
        cam.position += worldOffset;
    }
}