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
                hud?.ShowHint("The quiet doorway needs three memories and two turns.");
            else if (worldRotation != null && worldRotation.RotationsUsedInArea < rotationsRequired)
                hud?.ShowHint("Two turns. Then the last threshold can open.");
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
        RotationArea area = worldRotation != null ? worldRotation.CurrentArea : null;
        if (!playerInside || completing || worldRotation == null || hud == null ||
            worldRotation.RotationsUsedInArea < rotationsRequired || area == null ||
            area.CollectedMemoryFragments < memoryFragmentsRequired || Keyboard.current == null)
            return;

        if (Keyboard.current.vKey.wasPressedThisFrame)
            StartCoroutine(CompleteSlice());
    }

    private bool IsPlayer(Collider other)
    {
        Transform player = worldRotation != null ? worldRotation.player : null;
        return player != null && (other.transform == player || other.transform.IsChildOf(player));
    }

    private IEnumerator CompleteSlice()
    {
        completing = true;
        if (screenFader != null)
            yield return screenFader.FadeOut();
        hud.ShowEnding();
        if (screenFader != null)
            yield return screenFader.FadeIn();
    }
}
