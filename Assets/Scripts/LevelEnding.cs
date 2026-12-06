using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider))]
public class LevelEnding : MonoBehaviour
{
    [SerializeField, Min(0)] private int rotationsRequired = 2;
    [SerializeField, Min(0)] private int memoryFragmentsRequired = 3;
    [SerializeField] private WorldRotation worldRotation;
    [SerializeField] private RotationHUD hud;
    [SerializeField] private ScreenFader screenFader;
    private bool playerInside;
    private bool completing;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        if (worldRotation == null) worldRotation = FindAnyObjectByType<WorldRotation>();
        if (hud == null) hud = FindAnyObjectByType<RotationHUD>();
        if (screenFader == null) screenFader = FindAnyObjectByType<ScreenFader>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
        {
            playerInside = true;
            RotationArea area = worldRotation != null ? worldRotation.CurrentArea : null;
            if (area != null && area.CollectedMemoryFragments < memoryFragmentsRequired)
            {
                int missing = memoryFragmentsRequired - area.CollectedMemoryFragments;
                hud?.ShowHint($"The quiet doorway needs {missing} more memory fragment{(missing == 1 ? "" : "s")}.");
            }
            else if (worldRotation != null && worldRotation.RotationsUsedInArea < rotationsRequired)
            {
                int missing = rotationsRequired - worldRotation.RotationsUsedInArea;
                hud?.ShowHint($"The quiet doorway needs {missing} more turn{(missing == 1 ? "" : "s")}.");
            }
            else
                hud?.ShowHint("V   CROSS THE LAST THRESHOLD");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other)) playerInside = false;
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.vKey.wasPressedThisFrame)
            TryComplete();
    }

    public bool TryComplete()
    {
        RotationArea area = worldRotation != null ? worldRotation.CurrentArea : null;
        if (!playerInside || completing || worldRotation == null ||
            worldRotation.RotationsUsedInArea < rotationsRequired || area == null ||
            area.CollectedMemoryFragments < memoryFragmentsRequired)
            return false;

        StartCoroutine(CompleteSlice());
        return true;
    }

    public void ResetEnding()
    {
        playerInside = false;
        completing = false;
    }

    private bool IsPlayer(Collider other)
    {
        Transform player = worldRotation != null ? worldRotation.player : null;
        return player != null && (other.transform == player || other.transform.IsChildOf(player));
    }

    private IEnumerator CompleteSlice()
    {
        completing = true;
        worldRotation.SetTransitionLock(true);
        if (screenFader != null)
            yield return screenFader.FadeOut();
        hud?.ShowEnding();
        if (screenFader != null)
            yield return screenFader.FadeIn();
        worldRotation.SetTransitionLock(false);
    }
}
