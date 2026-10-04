
using UnityEngine;
using System.Collections;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class WorldRotation : MonoBehaviour
{
    [Header("References")]

    public Transform worldRoot;       // the level parent
    public Transform player;          // player to rotate on
    public Transform cameraTransform; // main camer NOT CINEMACHINE 

    [Header("Rotation Settings")]

    public float rotationAngle = 90f;
    public float rotationDuration = 0.6f;

    private bool isRotating = false;

    // stores the last valid direction faced
    private Vector3 lastFacing = Vector3.forward;

    void Update()
    {
        // stops missing references error i was getting
        if (isRotating || worldRoot == null ||
            player == null || cameraTransform == null)
            return;

        bool rotateLeft = false;
        bool rotateRight = false;
        bool rotateForward = false;
        bool rotateBackward = false;

        // NEW INPUT SYSTEM - Apparently i need this - Pulled from Unity forums - Nothing happens without. 
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            rotateLeft = Keyboard.current.qKey.wasPressedThisFrame;
            rotateRight = Keyboard.current.eKey.wasPressedThisFrame;

            rotateForward = Keyboard.current.rKey.wasPressedThisFrame;
            rotateBackward = Keyboard.current.fKey.wasPressedThisFrame;
        }
#endif

        // LEGACY INPUT SYSTEM - Same thing as above. 
#if ENABLE_LEGACY_INPUT_MANAGER
        rotateLeft |= Input.GetKeyDown(KeyCode.Q);
        rotateRight |= Input.GetKeyDown(KeyCode.E);

        rotateForward |= Input.GetKeyDown(KeyCode.R);
        rotateBackward |= Input.GetKeyDown(KeyCode.F);
#endif

        // No input then no rotation required
        if (!rotateLeft && !rotateRight &&
            !rotateForward && !rotateBackward)
            return;

        // get the nearest direction the main camera is faced
        Vector3 facing = GetSnappedFacing();

        // for the camera-relative right axis.
        Vector3 right = Vector3.Cross(Vector3.up, facing);

        // LEFT / RIGHT
        if (rotateLeft)
        {
            StartCoroutine(RotateWorld(facing, rotationAngle));
        }
        else if (rotateRight)
        {
            StartCoroutine(RotateWorld(facing, -rotationAngle));
        }

        // FORWARD / BACKWARD
        else if (rotateForward)
        {
            StartCoroutine(RotateWorld(right, rotationAngle));
        }
        else if (rotateBackward)
        {
            StartCoroutine(RotateWorld(right, -rotationAngle));
        }
    }

    // get the nearest horizontal world direction
    Vector3 GetSnappedFacing()
    {
        Vector3 forward = cameraTransform.forward;

        // prevent diagonal rotations: was happening alot
        forward.y = 0f;

        // keeps direction when looking forwards
        if (forward.sqrMagnitude < 0.01f)
            return lastFacing;

        forward.Normalize();

        // snaps to nearest X or Z axis.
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

    IEnumerator RotateWorld(Vector3 axis, float angle)
    {
        // stops spamming additional rotations
        isRotating = true;

        // keepp player position as centre.
        Vector3 pivot = player.position;

        float elapsed = 0f;
        float previousAngle = 0f;

        float duration = Mathf.Max(0.01f, rotationDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

            // smooth the rotation so its not snapping and teleporting
            float smooth = Mathf.SmoothStep(0f, 1f, progress);

            // rotation needed this frame - dosent work - works now. 
            float currentAngle = angle * smooth;
            float difference = currentAngle - previousAngle;

            // rotates
            worldRoot.RotateAround(pivot, axis, difference);

            previousAngle = currentAngle;

            // changes collider positions so nothings clipped through
            Physics.SyncTransforms();

            yield return null;
        }

        // smoothing
        worldRoot.RotateAround(
            pivot,
            axis,
            angle - previousAngle
        );

        Physics.SyncTransforms();

        isRotating = false;
    }
}
