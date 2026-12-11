using System.Collections;
using UnityEngine;

public class UIManager : MonoBehaviour {

    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private float fadeDuration = 0.25f;

    public void ShowWinPopup() {
        Sfx.Play("win");
        ShowPopup(winPanel);
    }

    public void ShowLosePopup() {
        Sfx.Play("lose");
        ShowPopup(losePanel);
    }

    // The dim backdrop fades in; the card and stars bounce in via their own UiMotion
    private void ShowPopup(GameObject panel) {
        if (panel == null) return;
        panel.SetActive(true);
        StartCoroutine(FadeIn(panel));
    }

    private IEnumerator FadeIn(GameObject panel) {
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();

        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime) {
            group.alpha = t / fadeDuration;
            yield return null;
        }
        group.alpha = 1f;
    }
}
