using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Persistent singleton managing asynchronous scene transitions with a screen-fade
/// CanvasGroup transition.
/// </summary>
public class SceneChanger : MonoBehaviour
{
    // Global singleton instance preserved across scene loads.
    public static SceneChanger Instance;
    public CanvasGroup faderGroup;
    public float fadeDuration = 1f;

    /// <summary>
    /// Enforces singleton uniqueness and keeps the scene fader alive across scene loads.
    /// </summary>
    private void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); }
    }

    /// <summary>
    /// Starts an asynchronous transition to the specified scene with fade-out and fade-in effects.
    /// </summary>
    /// <param name="sceneName">Name of the target scene in Build Settings</param>
    public void MoveToScene(string sceneName)
    {
        StartCoroutine(FadeAndLoad(sceneName));
    }

    /// <summary>
    /// Fades the screen to opaque, loads the target scene asynchronously, then fades back to clear.
    /// </summary>
    /// <param name="sceneName">Name of the target scene to load</param>
    private IEnumerator FadeAndLoad(string sceneName)
    {
        yield return StartCoroutine(FadeOut());
        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return StartCoroutine(FadeIn());
    }

    /// <summary>
    /// Smoothly increases faderGroup alpha from 0 to 1 over fadeDuration seconds.
    /// </summary>
    public IEnumerator FadeOut()
    {
        float timer = 0;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            faderGroup.alpha = timer / fadeDuration;
            yield return null;
        }
        faderGroup.alpha = 1;
    }

    /// <summary>
    /// Smoothly decreases faderGroup alpha from 1 to 0 over fadeDuration seconds.
    /// </summary>
    public IEnumerator FadeIn()
    {
        float timer = 0;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            faderGroup.alpha = 1 - (timer / fadeDuration);
            yield return null;
        }
        faderGroup.alpha = 0;
    }
}