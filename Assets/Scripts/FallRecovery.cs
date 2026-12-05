using UnityEngine;

/// <summary>Returns the player to their last stable ledge after a long fall.</summary>
[DefaultExecutionOrder(100)]
public sealed class FallRecovery : MonoBehaviour
{
    [SerializeField] private WorldRotation worldRotation;
    [SerializeField, Min(2f)] private float fallDistance = 4.5f;

    private CharacterController characterController;
    private StarterAssets.ThirdPersonController movement;
    private Vector3 safePosition;
    private Quaternion safeRotation;

    private void Awake()
    {
        characterController = GetComponentInChildren<CharacterController>(true);
        movement = GetComponentInChildren<StarterAssets.ThirdPersonController>(true);
        safePosition = transform.position;
        safeRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        if (worldRotation != null && worldRotation.IsBusy)
            return;

        if (characterController != null && characterController.isGrounded)
        {
            safePosition = transform.position;
            safeRotation = transform.rotation;
            return;
        }

        if (safePosition.y - transform.position.y >= fallDistance)
            Recover();
    }

    private void Recover()
    {
        if (characterController != null)
            characterController.enabled = false;

        transform.SetPositionAndRotation(safePosition, safeRotation);

        if (characterController != null)
            characterController.enabled = true;

        if (movement != null)
            movement.ResetVerticalVelocity();

        if (worldRotation != null)
            worldRotation.NotifyRulesChanged();
    }
}
