using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuManager : MonoBehaviour {

    [Header("UI References")]
    [SerializeField] private Image loadingBar;
    [SerializeField] private GameObject startButton;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Scene")]
    [SerializeField] private string gameplaySceneName = "Gameplay";

    private AsyncOperation asyncLoad;

    private void Start() {
        if (levelText != null)
            levelText.text = $"Level {GameManager.GetSavedLevel()}";

        // Hide start button, show loading bar
        if (startButton != null)
            startButton.SetActive(false);

        StartCoroutine(LoadGameplaySceneAsync());
    }

    private IEnumerator LoadGameplaySceneAsync() {
        asyncLoad = SceneManager.LoadSceneAsync(gameplaySceneName);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone) {
            float progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);

            if (loadingBar != null)
                loadingBar.fillAmount = progress;

            // Loading complete 
            if (asyncLoad.progress >= 0.9f) {
                // Fill bar to 100%
                if (loadingBar != null)
                    loadingBar.fillAmount = 1f;

                // Hide loading bar (the fill sits inside its track)
                if (loadingBar != null)
                    loadingBar.transform.parent.gameObject.SetActive(false);

                // Show start button
                if (startButton != null)
                    startButton.SetActive(true);

                // Wait for player to press start
                yield break;
            }

            yield return null;
        }
    }

    public void OnStartButtonClicked() {
        if (asyncLoad != null) {
            asyncLoad.allowSceneActivation = true;
        }
    }
}
