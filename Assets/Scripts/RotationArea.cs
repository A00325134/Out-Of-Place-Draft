
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(BoxCollider))]
public class RotationArea : MonoBehaviour
{
    [System.Serializable]
    public class ObjectiveMilestone
    {
        [TextArea(1, 2)] public string description;
        [Min(0)] public int rotationsRequired;
        [Min(0)] public int memoriesRequired;
        public bool rotationAnchorRequired;
    }

    [Header("World Rotation Reference")]
    public WorldRotation worldRotation;

    [Header("Allowed Rotations")]
    public string areaTitle = "Unlabelled Chamber";
    [TextArea(2, 4)] public string objective = "Find the folded stair and turn the room to reach it.";
    public WorldRotation.RotationDirection allowedRotations =
        WorldRotation.RotationDirection.Right;

    [Header("Rotation Limit")]
    [Tooltip("Use -1 for unlimited rotations.")]
    public int maxRotations = 1;

    [Header("Level Objective")]
    [Min(0)] public int requiredMemoryFragments = 0;
    [Header("Rotation Anchor")]
    public Transform rotationAnchor;
    [Min(0f)] public float rotationAnchorRadius = 4.5f;
    public int CollectedMemoryFragments { get; private set; }
    public bool HasReachedRotationAnchor { get; private set; }
    public ObjectiveMilestone[] orderedObjectives = System.Array.Empty<ObjectiveMilestone>();

    private HashSet<Collider> playerColliders =
        new HashSet<Collider>();

    private bool hasAppliedRules = false;

    public void CollectMemoryFragment()
    {
        if (CollectedMemoryFragments >= requiredMemoryFragments)
            return;

        CollectedMemoryFragments++;
        worldRotation?.NotifyRulesChanged();
    }

    public bool IsPlayerAtRotationAnchor(Transform player)
    {
        bool atAnchor = rotationAnchor == null ||
                        (player != null && Vector3.Distance(player.position, rotationAnchor.position) <= rotationAnchorRadius);
        if (atAnchor)
            HasReachedRotationAnchor = true;
        return atAnchor;
    }

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (worldRotation == null || !IsPlayer(other))
            return;

        if (!playerColliders.Add(other))
            return;

        if (hasAppliedRules)
        {
            worldRotation.EnterRotationArea(this);
            return;
        }

        hasAppliedRules = true;

        worldRotation.EnterRotationArea(this);

        Debug.Log("Room rotation rules applied.");
    }

    private void OnTriggerExit(Collider other)
    {
        playerColliders.Remove(other);

        if (playerColliders.Count == 0 && hasAppliedRules && worldRotation != null)
            worldRotation.LeaveRotationArea(this);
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

    // Called by WorldRotation when resetting the level.
    public void ResetAreaState()
    {
        playerColliders.Clear();
        hasAppliedRules = false;
        CollectedMemoryFragments = 0;
        HasReachedRotationAnchor = false;
    }

    private void OnDisable()
    {
        playerColliders.Clear();
    }
}
