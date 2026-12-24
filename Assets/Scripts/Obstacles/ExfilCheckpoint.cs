using System.Collections;
using UnityEngine;

public class ExfilCheckpoint : MonoBehaviour, IPoolResettable
{
    [Header("UI Reference")]
    public GameObject exfilOverlayPanel;

    private bool triggered;
    private Coroutine sequenceCoroutine;
    private BoxCollider triggerCollider;

    private void Awake()
    {
        if (exfilOverlayPanel == null)
            ResolveOverlayFromScene();

        triggerCollider = GetComponent<BoxCollider>();
        if (triggerCollider == null)
            triggerCollider = gameObject.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = new Vector3(5f, 4f, 1f);
        triggerCollider.center = Vector3.zero;
    }

    private void OnEnable()
    {
        triggered = false;
    }

    public void OnPoolGet()
    {
        triggered = false;
        if (exfilOverlayPanel != null) exfilOverlayPanel.SetActive(false);
    }

    public void OnPoolRelease()
    {
        if (sequenceCoroutine != null) StopCoroutine(sequenceCoroutine);
        sequenceCoroutine = null;
        triggered = false;
        if (exfilOverlayPanel != null) exfilOverlayPanel.SetActive(false);
        if (TimeScaleManager.Instance != null)
            TimeScaleManager.Instance.Release(TimeScaleChannel.Exfil);
    }

    private void OnDisable()
    {
        OnPoolRelease();
    }

    public void SetOverlay(GameObject overlay)
    {
        exfilOverlayPanel = overlay;
    }

    private void ResolveOverlayFromScene()
    {
        // GameObject.Find cannot return inactive objects, so scan loaded scene
        // objects (including inactive UI) once at spawn instead.
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.name == "Exfil_Overlay" && candidate.scene.IsValid() && candidate.scene.isLoaded)
            {
                exfilOverlayPanel = candidate;
                return;
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;
        triggered = true;

        QuestManager.Instance?.NotifyExfilReached();
        ProgressionManager.Instance?.OnExfilReached();

        sequenceCoroutine = StartCoroutine(ExfilSequence());
        Debug.Log("[ExfilCheckpoint] Triggered! SENTINEL tier will increase.");
    }

    IEnumerator ExfilSequence()
    {
        try
        {
            TimeScaleManager.EnsureInstance().Request(TimeScaleChannel.Exfil, 0.5f);
            if (exfilOverlayPanel != null) exfilOverlayPanel.SetActive(true);

            yield return new WaitForSecondsRealtime(2f);

            SentinelManager.Instance?.IncreaseTier();
            Debug.Log("[ExfilCheckpoint] Checkpoint reached. SENTINEL tier increased.");
            AudioManager.Instance?.PlayExfil();
        }
        finally
        {
            if (exfilOverlayPanel != null) exfilOverlayPanel.SetActive(false);
            if (TimeScaleManager.Instance != null)
                TimeScaleManager.Instance.Release(TimeScaleChannel.Exfil);
            sequenceCoroutine = null;
        }
    }
}
