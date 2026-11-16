using UnityEngine;

public class RotationArea : MonoBehaviour
{
    [Header("World Rotation Reference")]

    public WorldRotation worldRotation;


    [Header("Allowed Rotations")]

    public WorldRotation.RotationDirection allowedRotations =
        WorldRotation.RotationDirection.Left |
        WorldRotation.RotationDirection.Right |
        WorldRotation.RotationDirection.Forward |
        WorldRotation.RotationDirection.Backward;


    private void OnTriggerEnter(Collider other)
    {
        if (worldRotation == null)
            return;

        if (other.transform == worldRotation.player ||
            other.transform.IsChildOf(worldRotation.player))
        {
            worldRotation.SetAllowedRotations(
                allowedRotations
            );
        }
    }
} //no on trig exit so im hoping it wont weirdly overlap or default to all
