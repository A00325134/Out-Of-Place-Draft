using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class MemoryFragment : MonoBehaviour
{
    [SerializeField] private RotationArea area;
    [SerializeField] private WorldRotation worldRotation;
    [SerializeField, TextArea(1, 2)] private string caption;
    [SerializeField] private float bobHeight = 0.14f;
    [SerializeField] private float spinSpeed = 32f;

    private Vector3 startPosition;
    private bool collected;

    private void Awake()
    {
        var trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;
        if (worldRotation == null)
            worldRotation = FindAnyObjectByType<WorldRotation>();
        startPosition = transform.localPosition;
    }

    private void Update()
    {
        if (collected)
            return;

        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        transform.localPosition = startPosition + Vector3.up *
            (Mathf.Sin(Time.time * 1.7f + startPosition.x * 0.31f + startPosition.z * 0.17f) * bobHeight);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || area == null || worldRotation == null || !IsPlayer(other))
            return;

        collected = true;
        area.CollectMemoryFragment();
        var hud = FindAnyObjectByType<RotationHUD>();
        if (hud != null && !string.IsNullOrWhiteSpace(caption))
            hud.ShowHint(caption);
        gameObject.SetActive(false);
    }

    public void ResetFragment()
    {
        collected = false;
        transform.localPosition = startPosition;
        gameObject.SetActive(true);
    }

    private bool IsPlayer(Collider other)
    {
        Transform player = worldRotation != null ? worldRotation.player : null;
        return player != null && (other.transform == player || other.transform.IsChildOf(player));
    }
}
