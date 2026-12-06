
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System;

public class WorldRotation : MonoBehaviour
{
    [System.Flags]
    public enum RotationDirection
    {
        None = 0,
        Left = 1,
        Right = 2,
        Forward = 4,
        Backward = 8
    }

    [Header("References")]
    public Transform worldRoot;
    public Transform player;
    public Transform cameraTransform;
    public ScreenFader screenFader;

    [Header("Rotation Settings")]
    public float rotationAngle = 90f;
    public float rotationDuration = 0.6f;

    [Header("Input Actions")]
    public InputActionReference rotateLeftAction;
    public InputActionReference rotateRightAction;
    public InputActionReference rotateForwardAction;
    public InputActionReference rotateBackwardAction;

    [Header("Current Rotation Rules")]
    public RotationDirection allowedRotations =
        RotationDirection.Left |
        RotationDirection.Right |
        RotationDirection.Forward |
        RotationDirection.Backward;

    [Header("Starting Rotation Rules")]
    public RotationDirection startingAllowedRotations =
        RotationDirection.Right;

    public int startingMaxRotations = 1;

    [Header("Level Reset")]
    public Key resetLevelKey = Key.Backspace;

    private bool isRotating = false;
    private bool isTransitioning = false;

    private int rotationsRemaining = -1;
    private int rotationsUsedInArea;
    private RotationArea currentArea;
    private RotationArea lastArea;
    private Vector3 lastFacing = Vector3.forward;

    public bool IsRotating => isRotating;
    public bool IsBusy => isRotating || isTransitioning;
    public int RotationsRemaining => rotationsRemaining;
    public int RotationsUsedInArea => rotationsUsedInArea;
    public RotationArea CurrentArea => currentArea;
    public event Action RulesChanged;

    public void NotifyRulesChanged() => RulesChanged?.Invoke();

    private Vector3 initialWorldPosition;
    private Quaternion initialWorldRotation;

    private Vector3 initialPlayerPosition;
    private Quaternion initialPlayerRotation;

    private bool initialTransformCaptured = false;

    private void Awake()
    {
        if (screenFader == null)
            screenFader = GetComponent<ScreenFader>();

        if (worldRoot != null)
        {
            initialWorldPosition = worldRoot.position;
            initialWorldRotation = worldRoot.rotation;
        }

        if (player != null)
        {
            initialPlayerPosition = player.position;
            initialPlayerRotation = player.rotation;
        }

        initialTransformCaptured =
            worldRoot != null && player != null;

        SetRotationRules(
            startingAllowedRotations,
            startingMaxRotations
        );
    }

    private void OnEnable()
    {
        if (rotateLeftAction != null)
            rotateLeftAction.action.Enable();

        if (rotateRightAction != null)
            rotateRightAction.action.Enable();

        if (rotateForwardAction != null)
            rotateForwardAction.action.Enable();

        if (rotateBackwardAction != null)
            rotateBackwardAction.action.Enable();
    }

    private void OnDisable()
    {
        if (rotateLeftAction != null)
            rotateLeftAction.action.Disable();

        if (rotateRightAction != null)
            rotateRightAction.action.Disable();

        if (rotateForwardAction != null)
            rotateForwardAction.action.Disable();

        if (rotateBackwardAction != null)
            rotateBackwardAction.action.Disable();
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current[resetLevelKey].wasPressedThisFrame)
        {
            if (!IsBusy)
                StartCoroutine(ResetLevel());

            return;
        }

        if (IsBusy || rotationsRemaining == 0)
            return;

        bool rotateLeft =
            rotateLeftAction != null &&
            rotateLeftAction.action.WasPressedThisFrame();

        bool rotateRight =
            rotateRightAction != null &&
            rotateRightAction.action.WasPressedThisFrame();

        bool rotateForward =
            rotateForwardAction != null &&
            rotateForwardAction.action.WasPressedThisFrame();

        bool rotateBackward =
            rotateBackwardAction != null &&
            rotateBackwardAction.action.WasPressedThisFrame();

        if (rotateLeft)
        {
            TryRotate(RotationDirection.Left);
            return;
        }

        if (rotateRight)
        {
            TryRotate(RotationDirection.Right);
            return;
        }

        if (rotateForward)
        {
            TryRotate(RotationDirection.Forward);
            return;
        }

        if (rotateBackward)
            TryRotate(RotationDirection.Backward);
    }

    public bool TryRotate(RotationDirection direction)
    {
        if (IsBusy ||
            worldRoot == null ||
            player == null ||
            cameraTransform == null ||
            (direction != RotationDirection.Left &&
             direction != RotationDirection.Right &&
             direction != RotationDirection.Forward &&
             direction != RotationDirection.Backward) ||
            !IsRotationAllowed(direction))
            return false;

        Vector3 facing = GetSnappedFacing();
        Vector3 axis = facing;
        float angle = direction == RotationDirection.Left ? rotationAngle : -rotationAngle;

        if (direction == RotationDirection.Forward ||
            direction == RotationDirection.Backward)
        {
            axis = Vector3.Cross(Vector3.up, facing);
            angle = direction == RotationDirection.Forward ? rotationAngle : -rotationAngle;
        }

        StartCoroutine(RotateWorld(axis, angle));
        return true;
    }

    private bool IsRotationAllowed(
        RotationDirection direction)
    {
        if ((allowedRotations & direction) == 0 || rotationsRemaining == 0)
            return false;

        if (currentArea != null && !currentArea.IsPlayerAtRotationAnchor(player))
        {
            GetComponent<RotationHUD>()?.ShowHint("Stand on the brass compass to turn the room.");
            return false;
        }

        return true;
    }

    public void SetRotationRules(
        RotationDirection directions,
        int maxRotations)
    {
        allowedRotations = directions;

        rotationsRemaining =
            maxRotations < 0 ? -1 : maxRotations;

        RulesChanged?.Invoke();
    }

    public void EnterRotationArea(RotationArea area)
    {
        if (area == null)
            return;

        currentArea = area;
        if (lastArea != area)
        {
            rotationsUsedInArea = 0;
            lastArea = area;
            SetRotationRules(area.allowedRotations, area.maxRotations);
        }
        else
        {
            RulesChanged?.Invoke();
        }
    }

    public void LeaveRotationArea(RotationArea area)
    {
        if (currentArea == area)
            currentArea = null;
    }

    public void SetAllowedRotations(
        RotationDirection directions)
    {
        allowedRotations = directions;
    }

    public void AllowAllRotations()
    {
        SetRotationRules(
            RotationDirection.Left |
            RotationDirection.Right |
            RotationDirection.Forward |
            RotationDirection.Backward,
            -1
        );
    }

    public void SetTransitionLock(bool locked)
    {
        isTransitioning = locked;
    }

    private Vector3 GetSnappedFacing()
    {
        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.01f)
            return lastFacing;

        forward.Normalize();

        if (Mathf.Abs(forward.x) > Mathf.Abs(forward.z))
        {
            lastFacing = new Vector3(
                Mathf.Sign(forward.x), 0f, 0f
            );
        }
        else
        {
            lastFacing = new Vector3(
                0f, 0f, Mathf.Sign(forward.z)
            );
        }

        return lastFacing;
    }

    private IEnumerator RotateWorld(
        Vector3 axis,
        float angle)
    {
        isRotating = true;

        if (rotationsRemaining > 0)
            rotationsRemaining--;

        rotationsUsedInArea++;
        RulesChanged?.Invoke();

        Vector3 pivot = player.position;

        float elapsed = 0f;
        float previousAngle = 0f;

        float duration =
            Mathf.Max(0.01f, rotationDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            float smooth =
                Mathf.SmoothStep(0f, 1f, progress);

            float currentAngle = angle * smooth;

            float difference =
                currentAngle - previousAngle;

            worldRoot.RotateAround(
                pivot, axis, difference
            );

            previousAngle = currentAngle;

            Physics.SyncTransforms();

            yield return null;
        }

        worldRoot.RotateAround(
            pivot, axis, angle - previousAngle
        );

        Physics.SyncTransforms();

        isRotating = false;
    }

    // Used by doorway transitions.
    public IEnumerator ResetWorldRotation()
    {
        if (!initialTransformCaptured ||
            worldRoot == null ||
            isRotating)
            yield break;

        isRotating = true;

        Vector3 startPosition = worldRoot.position;
        Quaternion startRotation = worldRoot.rotation;

        float elapsed = 0f;

        float duration =
            Mathf.Max(0.01f, rotationDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            float smooth =
                Mathf.SmoothStep(0f, 1f, progress);

            worldRoot.position = Vector3.Lerp(
                startPosition,
                initialWorldPosition,
                smooth
            );

            worldRoot.rotation = Quaternion.Slerp(
                startRotation,
                initialWorldRotation,
                smooth
            );

            Physics.SyncTransforms();

            yield return null;
        }

        worldRoot.SetPositionAndRotation(
            initialWorldPosition,
            initialWorldRotation
        );

        Physics.SyncTransforms();

        isRotating = false;
    }

    // Find and safely disable player movement.
    private void SetPlayerMovement(bool enabledState)
    {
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

        if (!enabledState)
        {
            // Stop movement before disabling the collider.
            if (movement != null)
                movement.enabled = false;

            if (controller != null)
                controller.enabled = false;
        }
        else
        {
            // Restore collision before movement.
            if (controller != null)
                controller.enabled = true;

            if (movement != null)
                movement.enabled = true;
        }
    }

    // Full reset with screen fade.
    public IEnumerator ResetLevel()
    {
        if (IsBusy || !initialTransformCaptured)
            yield break;

        isTransitioning = true;

        if (screenFader != null)
            yield return screenFader.FadeOut();

        yield return new WaitForSecondsRealtime(0.1f);

        SetPlayerMovement(false);

        yield return ResetWorldRotation();

        player.SetPositionAndRotation(
            initialPlayerPosition,
            initialPlayerRotation
        );

        // Reset all room trigger states.
        RotationArea[] areas =
            FindObjectsByType<RotationArea>();

        foreach (RotationArea area in areas)
            area.ResetAreaState();

        foreach (MemoryFragment fragment in FindObjectsByType<MemoryFragment>(
                     FindObjectsInactive.Include))
            fragment.ResetFragment();

        foreach (LevelEnding ending in FindObjectsByType<LevelEnding>())
            ending.ResetEnding();

        GetComponent<RotationHUD>()?.HideEnding();

        SetRotationRules(
            startingAllowedRotations,
            startingMaxRotations
        );

        lastFacing = Vector3.forward;
        rotationsUsedInArea = 0;
        currentArea = null;
        lastArea = null;

        Physics.SyncTransforms();

        // Wait before allowing the movement script to update.
        yield return new WaitForFixedUpdate();

        SetPlayerMovement(true);

        if (screenFader != null)
            yield return screenFader.FadeIn();

        isTransitioning = false;

        Debug.Log("LEVEL RESET COMPLETE!");
    }
}
