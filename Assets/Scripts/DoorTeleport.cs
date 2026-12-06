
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
    public RotationArea destinationArea;
    public ScreenFader screenFader;

    [Header("Rotation Gate")]
    [Min(0)] public int rotationsRequired = 1;
    [Min(0)] public int memoryFragmentsRequired;
    [TextArea(1, 2)] public string lockedMessage = "The passage is still folded into the wall. Turn the chamber first.";
    public RotationHUD rotationHUD;

    private HashSet<Collider> playerColliders =
        new HashSet<Collider>();

    private bool playerInside = false;
    private bool isTeleporting = false;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (rotationHUD == null)
            rotationHUD = FindAnyObjectByType<RotationHUD>();

        if (screenFader == null && worldRotation != null)
        {
            screenFader =
                worldRotation.GetComponent<ScreenFader>();
        }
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
        if (Keyboard.current != null &&
            Keyboard.current.vKey.wasPressedThisFrame)
            TryTeleport();
    }

    public bool TryTeleport()
    {
        if (!playerInside ||
            isTeleporting ||
            worldRotation == null ||
            worldRotation.player == null ||
            destination == null ||
            worldRotation.IsBusy)
            return false;

        RotationArea area = worldRotation.CurrentArea;
        int memories = area != null ? area.CollectedMemoryFragments : 0;
        if (memories < memoryFragmentsRequired)
        {
            rotationHUD?.ShowHint($"The threshold needs {memoryFragmentsRequired - memories} more memory fragment(s).");
            return false;
        }

        if (worldRotation.RotationsUsedInArea < rotationsRequired)
        {
            rotationHUD?.ShowHint(lockedMessage);
            return false;
        }

        StartCoroutine(TeleportSequence());
        return true;
    }

    private IEnumerator TeleportSequence()
    {
        isTeleporting = true;

        worldRotation.SetTransitionLock(true);

        Transform player = worldRotation.player;

        StarterAssets.ThirdPersonController movement =
            player.GetComponentInParent<
                StarterAssets.ThirdPersonController>();

        if (movement == null)
        {
            movement = player.GetComponentInChildren<
                StarterAssets.ThirdPersonController>(true);
        }

        CharacterController controller =
            player.GetComponentInParent<CharacterController>();

        if (controller == null)
        {
            controller = player.GetComponentInChildren<
                CharacterController>(true);
        }

        // Stop the player moving during the fade.
        if (movement != null)
            movement.enabled = false;

        Debug.Log("DOOR TELEPORT STARTED");

        if (screenFader != null)
            yield return screenFader.FadeOut();

        yield return new WaitForSecondsRealtime(0.1f);

        // Disable collision safely.
        if (controller != null)
            controller.enabled = false;

        // Reset world while the screen is black.
        yield return worldRotation.ResetWorldRotation();

        // Move player to destination.
        player.SetPositionAndRotation(
            destination.position,
            destination.rotation
        );

        if (destinationArea != null)
            worldRotation.EnterRotationArea(destinationArea);

        var cameraLook = player.GetComponentInChildren<SliceCameraLook>(true);
        if (cameraLook != null)
            cameraLook.SetFacing(destination.rotation);

        Physics.SyncTransforms();

        // Restore collision.
        if (controller != null)
            controller.enabled = true;

        playerColliders.Clear();
        playerInside = false;

        // Allow physics and destination triggers to update.
        yield return new WaitForFixedUpdate();

        // Restore player movement.
        if (movement != null)
            movement.enabled = true;

        // Reveal the new room.
        if (screenFader != null)
            yield return screenFader.FadeIn();

        worldRotation.SetTransitionLock(false);

        isTeleporting = false;

        Debug.Log("DOOR TELEPORT COMPLETE");
    }

    private void OnDisable()
    {
        playerColliders.Clear();
        playerInside = false;
    }
}
