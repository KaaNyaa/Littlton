using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Plays a fade-in splash on a CanvasGroup befrom transitioning scenes.
/// </summary>
public class SplashScreen : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private CanvasGroup logoGroup; // Logo Image here
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float stayDuration = 2.0f;
    [SerializeField] private string nextSceneName = "StartScreen";

    /// <summary>
    /// Starts the splash fade sequence if a target CanvasGroup is assigned.
    /// </summary>
    void Start()
    {
        if (logoGroup != null)
        {
            // Starts animating fade squence.
            StartCoroutine(FadeSequence());
        }
    }

    /// <summary>
    /// Fades the logo in over fadeDuration, holds for stayDuration, and loads nextSceneName.
    /// </summary>
    IEnumerator FadeSequence()
    {
        float counter = 0f;

        // Incrementally interpolate alpha from 0 to 1 until fadeDuration completes.
        while (counter < fadeDuration)
        {
            counter += Time.deltaTime;
            logoGroup.alpha = Mathf.Lerp(0, 1, counter / fadeDuration);
            yield return null;
        }

        // Pause on splash screen so title remains visible before scene transition.
        yield return new WaitForSeconds(stayDuration);

        // Prefer SceneChanger when present, fall back directly to SceneManager for standalone scenes.
        if (SceneChanger.Instance != null)
        {
            SceneChanger.Instance.MoveToScene(nextSceneName);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }
}