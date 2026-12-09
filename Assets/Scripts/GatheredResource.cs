using System.Collections;
using UnityEngine;

/// <summary>
/// Animates a dropped resource falling to the ground, pausing briefly before flying 
/// towards the player and adding the item to inventory on contact.
/// </summary>
public class GatheredResource : MonoBehaviour
{
    [Header("Fall & Wait Settings")]
    [SerializeField] private float fallDuration = 0.5f;   // How long it takes to hit the ground
    [SerializeField] private float fallDistance = 1.0f;   // How far it falls from its spawn point
    [SerializeField] private float waitOnGroundDuration = 1.0f; // Delay before vacuum starts

    [Header("Fly to Player Settings")]
    [SerializeField] private float flySpeed = 5.0f;
    [SerializeField] private float acceleration = 0.2f;   // Increase speed as it gets closer

    // State management
    // True once the resource finishes waiting on ground and begins homing towards player
    private bool isFlyingToPlayer = false;

    // Cached transform of the player object to home in on.
    private Transform playerTransform;

    // Inventory item identifier awarded when collected.
    public string itemName;

    /// <summary>
    /// Starts the drop, ground wait and vacuum lifecycle coroutine.
    /// </summary>
    private void Start()
    {
        // Start the visual fall animation
        StartCoroutine(ExecuteGatherCycle());
    }

    /// <summary>
    /// Interpolates the resource downward to the ground, pauses and enables homing.
    /// </summary>
    private IEnumerator ExecuteGatherCycle()
    {
        // Find ground landing point directly below the initial spawn point
        Vector3 spawnPosition = transform.position;
        Vector3 targetGroundPosition = spawnPosition - new Vector3(0, fallDistance, 0);
        float elapsedFall = 0f;

        while (elapsedFall < fallDuration)
        {
            transform.position = Vector3.Lerp(spawnPosition, targetGroundPosition, elapsedFall / fallDuration);
            elapsedFall += Time.deltaTime;
            yield return null;
        }
        transform.position = targetGroundPosition; // Final snap to "ground"

        // Wait on the ground
        yield return new WaitForSeconds(waitOnGroundDuration);

        // Identify the player and start the vacuum
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            isFlyingToPlayer = true;
        }
        else
        {
            // If player cannot be found, the log just stays there
            Debug.LogError("GatheredResource cannot find the Player tag!");
        }
    }

    /// <summary>
    /// Moves the resource towards the player and accelerates each frame during the vacuum phase.
    /// </summary>
    private void Update()
    {
        // Use Update for smooth movement rather than Coroutines for the vacuum
        if (isFlyingToPlayer && playerTransform != null)
        {
            float step = flySpeed * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, step);

            // Accelerate over time
            flySpeed += acceleration;
        }
    }

    /// <summary>
    /// Collects the resource into the database and destroys the object when touched during
    /// vacuum phase.
    /// </summary>
    /// <param name="other">Collider entering this resources 2D trigger</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Delete only if resource is in the vacuum phase.
        if (isFlyingToPlayer && other.CompareTag("Player"))
        {
            DatabaseManager.Instance.AddOrUpdateItem(itemName, 1, "Resource");

            Destroy(gameObject);
        }
    }
}