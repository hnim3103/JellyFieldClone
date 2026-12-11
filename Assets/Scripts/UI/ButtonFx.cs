using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Squishes the button while pressed and plays the click sound.
/// </summary>
public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler {
    [SerializeField] private float pressedScale = 0.9f;

    private Vector3 baseScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;

    private void Awake() {
        baseScale = targetScale = transform.localScale;
    }

    private void Update() {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
    }

    public void OnPointerDown(PointerEventData e) => targetScale = baseScale * pressedScale;
    public void OnPointerUp(PointerEventData e) => targetScale = baseScale;
    public void OnPointerClick(PointerEventData e) => Sfx.Play("click");
}
