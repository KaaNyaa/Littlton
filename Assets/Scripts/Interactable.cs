using UnityEngine;

/// <summary>
/// Base component for world objects that can be interacted with by the player.
/// </summary>
public class Interactable : MonoBehaviour
{
    public string interactMessage = "Press E to interact";

    /// <summary>
    /// Executes the interaction behaviour. override in derived classes for specific actions
    /// </summary>
    public virtual void Interact()
    {
        Debug.Log("Interacting with base object: " + gameObject.name);
    }
}