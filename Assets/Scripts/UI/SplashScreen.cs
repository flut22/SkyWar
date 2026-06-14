using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SplashScreen : MonoBehaviour
{
    [Header("Fade")]
    public CanvasGroup fadeGroup;
    public float fadeDuration = 1f;

    public void OnPlayButton()
    {
        StartCoroutine(FadeAndLoad("MainBase"));
    }

    IEnumerator FadeAndLoad(string sceneName)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            fadeGroup.alpha = Mathf.Lerp(1f, 0f, t / fadeDuration);
            t += Time.deltaTime;
            yield return null;
        }
        SceneManager.LoadScene(sceneName);
    }

    void Start()
    {
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        fadeGroup.alpha = 0f;
        while (t < fadeDuration)
        {
            fadeGroup.alpha = Mathf.Lerp(0f, 1f, t / fadeDuration);
            t += Time.deltaTime;
            yield return null;
        }
        fadeGroup.alpha = 1f;
    }
}
