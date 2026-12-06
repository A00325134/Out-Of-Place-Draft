using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class MemoryFragment : MonoBehaviour
{
    [SerializeField] private RotationArea area;
    [SerializeField] private WorldRotation worldRotation;
    [SerializeField, TextArea(1, 2)] private string caption;
    [SerializeField] private float bobHeight = 0.14f;
    [SerializeField] private float spinSpeed = 32f;
    [SerializeField] private Renderer trailRenderer;
    [SerializeField] private Light trailLight;
    [SerializeField] private Color trailEmissionColor = Color.white;

    private Vector3 startPosition;
    private bool collected;
    private MaterialPropertyBlock trailProperties;
    private float trailPhase;

    private void Awake()
    {
        var trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;
        if (worldRotation == null)
            worldRotation = FindAnyObjectByType<WorldRotation>();
        startPosition = transform.localPosition;
        trailProperties = new MaterialPropertyBlock();
        trailPhase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        if (collected)
            return;

        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        transform.localPosition = startPosition + Vector3.up *
            (Mathf.Sin(Time.time * 1.7f + startPosition.x * 0.31f + startPosition.z * 0.17f) * bobHeight);
        UpdateTrail(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || area == null || worldRotation == null || !IsPlayer(other))
            return;

        collected = true;
        area.CollectMemoryFragment();
        UpdateTrail(false);
        var hud = FindAnyObjectByType<RotationHUD>();
        if (hud != null && !string.IsNullOrWhiteSpace(caption))
            hud.ShowHint(caption);
        gameObject.SetActive(false);
    }

    public void ResetFragment()
    {
        collected = false;
        transform.localPosition = startPosition;
        UpdateTrail(true);
        gameObject.SetActive(true);
    }

    private void UpdateTrail(bool active)
    {
        float pulse = active
            ? 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2f + trailPhase))
            : 0.025f;

        if (trailRenderer != null)
        {
            trailRenderer.GetPropertyBlock(trailProperties);
            trailProperties.SetColor("_EmissionColor", trailEmissionColor * pulse);
            trailRenderer.SetPropertyBlock(trailProperties);
        }

        if (trailLight != null)
        {
            trailLight.enabled = active;
            trailLight.intensity = 0.25f + pulse * 0.55f;
        }
    }

    private bool IsPlayer(Collider other)
    {
        Transform player = worldRotation != null ? worldRotation.player : null;
        return player != null && (other.transform == player || other.transform.IsChildOf(player));
    }
}
