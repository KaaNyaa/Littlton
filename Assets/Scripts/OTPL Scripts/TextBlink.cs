using UnityEngine;
using TMPro;

/// <summary>
/// Pulses a TextMeshPro alpha using a sine wave.
/// </summary>
public class TextBlink : MonoBehaviour
{
    // Cached reference to the TextMeshPro on this GameObject.
    private TextMeshProUGUI text;

    /// <summary>
    /// Caches the TextMeshPro component on startup.
    /// </summary>
    void Start() { text = GetComponent<TextMeshProUGUI>(); }

    /// <summary>
    /// Updates the text alpha each frame along a [0, 1] sine wave.
    /// </summary>
    void Update()
    {
        // Mathf.Sin from [-1, 1] into [0, 1] to cause pulsing
        float alpha = (Mathf.Sin(Time.time * 3f) + 1f) / 2f;
        text.color = new Color(text.color.r, text.color.g, text.color.b, alpha);
    }
}