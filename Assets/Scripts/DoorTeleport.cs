
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(BoxCollider))]
public class DoorTeleport : MonoBehaviour
{
    [Header("References")]
    public WorldRotation worldRotation;
    public Transform destination;

    private BoxCollider interactionZone;

    private HashSet<Collider> playerColliders =
        new HashSet<Collider>();

    private bool playerInside = false;
    private bool isTeleporting = false;

    private void Awake()
    {
        interactionZone = GetComponent<BoxCollider>();

        interactionZone.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Add(other);

        playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Remove(other);

        playerInside = playerColliders.Count > 0;
    }

    private bool IsPlayer(Collider other)
    {
        if (worldRotation == null ||
            worldRotation.player == null)
            return false;

        Transform player = worldRotation.player;

        return other.transform == player ||
               other.transform.IsChildOf(player);
    }

    private void Update()
    {
        if (!playerInside ||
            isTeleporting ||
            worldRotation == null ||
            worldRotation.player == null ||
            destination == null ||
            worldRotation.IsRotating)
            return;

        // Press V to enter the doorway.
        if (Keyboard.current != null &&
            Keyboard.current.vKey.wasPressedThisFrame)
        {
            StartCoroutine(TeleportSequence());
        }
    }

    private IEnumerator TeleportSequence()
    {
        isTeleporting = true;

        // Step 1: Reset the entire world's orientation.
        yield return worldRotation.ResetWorldRotation();

        // Step 2: Get the player.
        Transform player = worldRotation.player;

        // Step 3: Find the Character Controller.
        CharacterController controller =
            player.GetComponent<CharacterController>();

        if (controller == null)
        {
            controller =
                player.GetComponentInChildren<CharacterController>();
        }

        // Step 4: Temporarily disable player collision.
        if (controller != null)
            controller.enabled = false;

        // Step 5: Teleport player to destination.
        player.SetPositionAndRotation(
            destination.position,
            destination.rotation
        );

        Physics.SyncTransforms();

        // Step 6: Restore player collision.
        if (controller != null)
            controller.enabled = true;

        // Step 7: Clear old doorway detection.
        playerColliders.Clear();

        playerInside = false;

        Debug.Log("World reset and player teleported!");

        isTeleporting = false;
    }

    private void OnDisable()
    {
        playerInside = false;
        playerColliders.Clear();
    }
}
