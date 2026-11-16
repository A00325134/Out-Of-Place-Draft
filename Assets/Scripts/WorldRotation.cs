
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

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

    [Header("Rotation Settings")]
    public float rotationAngle = 90f;
    public float rotationDuration = 0.6f;

    [Header("Input Actions")]
    public InputActionReference rotateLeftAction;
    public InputActionReference rotateRightAction;
    public InputActionReference rotateForwardAction;
    public InputActionReference rotateBackwardAction;

    [Header("Rotation Restrictions")]
    public RotationDirection allowedRotations =
        RotationDirection.Left |
        RotationDirection.Right |
        RotationDirection.Forward |
        RotationDirection.Backward;

    private bool isRotating = false;
    private Vector3 lastFacing = Vector3.forward;

    // Original world transform
    private Vector3 initialWorldPosition;
    private Quaternion initialWorldRotation;
    private bool initialTransformCaptured = false;

    public bool IsRotating => isRotating;

    private void Awake()
    {
        CaptureInitialWorldTransform();
    }

    private void CaptureInitialWorldTransform()
    {
        if (worldRoot == null)
            return;

        initialWorldPosition = worldRoot.position;
        initialWorldRotation = worldRoot.rotation;

        initialTransformCaptured = true;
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
        if (isRotating)
            return;

        if (worldRoot == null ||
            player == null ||
            cameraTransform == null)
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
            if (!IsRotationAllowed(RotationDirection.Left))
                return;

            Vector3 facing = GetSnappedFacing();

            StartCoroutine(
                RotateWorld(facing, rotationAngle)
            );

            return;
        }

        if (rotateRight)
        {
            if (!IsRotationAllowed(RotationDirection.Right))
                return;

            Vector3 facing = GetSnappedFacing();

            StartCoroutine(
                RotateWorld(facing, -rotationAngle)
            );

            return;
        }

        if (rotateForward)
        {
            if (!IsRotationAllowed(RotationDirection.Forward))
                return;

            Vector3 facing = GetSnappedFacing();

            Vector3 right =
                Vector3.Cross(Vector3.up, facing);

            StartCoroutine(
                RotateWorld(right, rotationAngle)
            );

            return;
        }

        if (rotateBackward)
        {
            if (!IsRotationAllowed(RotationDirection.Backward))
                return;

            Vector3 facing = GetSnappedFacing();

            Vector3 right =
                Vector3.Cross(Vector3.up, facing);

            StartCoroutine(
                RotateWorld(right, -rotationAngle)
            );

            return;
        }
    }

    private bool IsRotationAllowed(
        RotationDirection direction)
    {
        return (allowedRotations & direction) != 0;
    }

    public void SetAllowedRotations(
        RotationDirection directions)
    {
        allowedRotations = directions;
    }

    public void AllowAllRotations()
    {
        allowedRotations =
            RotationDirection.Left |
            RotationDirection.Right |
            RotationDirection.Forward |
            RotationDirection.Backward;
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
                Mathf.Sign(forward.x),
                0f,
                0f
            );
        }
        else
        {
            lastFacing = new Vector3(
                0f,
                0f,
                Mathf.Sign(forward.z)
            );
        }

        return lastFacing;
    }

    private IEnumerator RotateWorld(
        Vector3 axis,
        float angle)
    {
        isRotating = true;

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

            float currentAngle =
                angle * smooth;

            float difference =
                currentAngle - previousAngle;

            worldRoot.RotateAround(
                pivot,
                axis,
                difference
            );

            previousAngle = currentAngle;

            Physics.SyncTransforms();

            yield return null;
        }

        worldRoot.RotateAround(
            pivot,
            axis,
            angle - previousAngle
        );

        Physics.SyncTransforms();

        isRotating = false;
    }

    // Reset the world to its original position and rotation.
    public IEnumerator ResetWorldRotation()
    {
        if (worldRoot == null)
            yield break;

        if (!initialTransformCaptured)
            CaptureInitialWorldTransform();

        if (!initialTransformCaptured)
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
}
