using UnityEngine;

/// <summary>
/// Tiny looping/entrance motions for UI: pulse (breathing scale), bob (float up and down), pop-in (bounce on enable).
/// Uses unscaled time so it keeps moving on pause screens.
/// </summary>
public class UiMotion : MonoBehaviour {
    public enum Mode { Pulse, Bob, PopIn }

    [SerializeField] private Mode mode = Mode.Pulse;
    [SerializeField] private float amount = 0.06f;      // Pulse: scale delta. Bob: pixels. PopIn: unused
    [SerializeField] private float speed = 2.5f;        // Pulse/Bob: radians per second. PopIn: duration in seconds
    [SerializeField] private float delay;               // PopIn: wait before appearing

    private RectTransform rect;
    private Vector2 basePos;
    private float startTime;
    private float phase;

    public void Configure(Mode mode, float amount, float speed, float delay = 0f) {
        this.mode = mode; this.amount = amount; this.speed = speed; this.delay = delay;
    }

    private void Awake() {
        rect = (RectTransform)transform;
        basePos = rect.anchoredPosition;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void OnEnable() {
        startTime = Time.unscaledTime;
        if (mode == Mode.PopIn) transform.localScale = Vector3.zero;
    }

    private void Update() {
        float t = Time.unscaledTime - startTime;
        switch (mode) {
            case Mode.Pulse:
                float s = 1f + Mathf.Sin(t * speed) * amount;
                transform.localScale = new Vector3(s, s, 1f);
                break;
            case Mode.Bob:
                rect.anchoredPosition = basePos + Vector2.up * Mathf.Sin(t * speed + phase) * amount;
                break;
            case Mode.PopIn:
                float n = Mathf.Clamp01((t - delay) / Mathf.Max(0.01f, speed));
                float k = n <= 0f ? 0f : EaseOutBack(n);
                transform.localScale = new Vector3(k, k, 1f);
                if (n >= 1f) enabled = false;
                break;
        }
    }

    private static float EaseOutBack(float t) {
        const float c1 = 2.2f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
