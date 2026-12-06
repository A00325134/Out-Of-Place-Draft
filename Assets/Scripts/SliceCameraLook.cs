using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Mouse orbit input for the existing Cinemachine follow target.</summary>
[DefaultExecutionOrder(100)]
public sealed class SliceCameraLook : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Range(0.03f, 0.5f)] private float sensitivity = 0.12f;
    [SerializeField] private float pitchMin = -22f;
    [SerializeField] private float pitchMax = 65f;

    private float yaw;
    private float pitch;
    private bool cursorCaptured;

    private void Awake()
    {
        var controller = GetComponent<StarterAssets.ThirdPersonController>();
        if (controller != null)
            controller.LockCameraPosition = true;

        if (target == null)
        {
            if (controller != null && controller.CinemachineCameraTarget != null)
                target = controller.CinemachineCameraTarget.transform;
        }

        if (target != null)
        {
            Vector3 angles = target.rotation.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), pitchMin, pitchMax);
        }

        CaptureCursor(true);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CaptureCursor(!cursorCaptured);
            return;
        }

        if (!cursorCaptured && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            CaptureCursor(true);

        if (!cursorCaptured || target == null || Mouse.current == null)
            return;

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity, pitchMin, pitchMax);
    }

    private void LateUpdate()
    {
        if (target != null)
            target.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    public void SetFacing(Quaternion facing)
    {
        yaw = facing.eulerAngles.y;
        pitch = 0f;
        if (target != null)
            target.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            CaptureCursor(true);
        else
            CaptureCursor(false);
    }

    private void CaptureCursor(bool capture)
    {
        cursorCaptured = capture;
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }
}
