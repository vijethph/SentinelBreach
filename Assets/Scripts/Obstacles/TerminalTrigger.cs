using UnityEngine;

public class TerminalTrigger : MonoBehaviour, IPoolResettable
{
    private bool triggered;
    public Renderer screenRenderer;

    private Color originalEmissionColor = Color.black;
    private bool hasOriginalEmission;

    private void Awake()
    {
        CacheOriginalEmission();
    }

    private void CacheOriginalEmission()
    {
        if (screenRenderer == null) return;
        Material mat = screenRenderer.sharedMaterial;
        if (mat != null && mat.HasProperty("_EmissionColor"))
        {
            originalEmissionColor = mat.GetColor("_EmissionColor");
            hasOriginalEmission = true;
        }
    }

    void OnEnable()
    {
        triggered = false;
    }

    public void OnPoolGet()
    {
        triggered = false;
        if (screenRenderer != null && hasOriginalEmission && screenRenderer.material.HasProperty("_EmissionColor"))
            screenRenderer.material.SetColor("_EmissionColor", originalEmissionColor);
    }

    public void OnPoolRelease()
    {
        triggered = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;
        triggered = true;

        if (NarrativeChoiceUI.Instance != null)
            NarrativeChoiceUI.Instance.ShowChoice();

        ProgressionManager.Instance?.OnTerminalHacked();

        if (screenRenderer != null && screenRenderer.material.HasProperty("_EmissionColor"))
            screenRenderer.material.SetColor("_EmissionColor", Color.green * 3f);

        Debug.Log("[TerminalTrigger] Player hacked a terminal.");
    }
}
