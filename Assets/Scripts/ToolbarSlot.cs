using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Represents a single hotbar UI slot displaying an optional item icon and selection highlight.
/// </summary>
public class ToolbarSlot : MonoBehaviour
{
    public Image iconImage;          // Drag the child 'Icon' image here
    public GameObject selectionBorder; // Optional highlight border

    /// <summary>
    /// Automatically find the child 'Icon' if it's not manually assigned
    /// </summary>
    private void Awake()
    {
        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }
        }
    }

    /// <summary>
    /// Updates the slot's displayed icon sprite, visibility and active selection border state.
	/// </summary>
	/// <param name="icon">Sprite to display in the slot, or null when the slot is empty.</param>
	/// <param name="isSelected">True to show the selection highlight border. else False.</param>
    public void SetSlot(Sprite icon, bool isSelected)
    {
        if (iconImage != null)
        {
            if (icon != null)
            {
                iconImage.gameObject.SetActive(true);
                iconImage.sprite = icon;

                // Ensure the icon is fully opaque (solid color)
                Color c = iconImage.color;
                c.a = 1f;
                iconImage.color = c;
            }
            else
            {
                // Hide only the icon when the slot is empty, keeping the box visible
                iconImage.gameObject.SetActive(false);
            }
        }

        // Toggle the selection highlight border
        if (selectionBorder != null)
        {
            selectionBorder.SetActive(isSelected);
        }
    }
}