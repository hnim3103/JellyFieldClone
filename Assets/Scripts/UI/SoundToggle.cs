using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mute/unmute SFX button; swaps its icon to match.
/// </summary>
[RequireComponent(typeof(Button))]
public class SoundToggle : MonoBehaviour {
    [SerializeField] private Image icon;
    [SerializeField] private Sprite onSprite;
    [SerializeField] private Sprite offSprite;

    private void Awake() {
        GetComponent<Button>().onClick.AddListener(Toggle);
        Refresh();
    }

    private void Toggle() {
        Sfx.Muted = !Sfx.Muted;
        Refresh();
    }

    private void Refresh() {
        if (icon != null) icon.sprite = Sfx.Muted ? offSprite : onSprite;
    }
}
