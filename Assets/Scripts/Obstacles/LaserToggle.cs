using System.Collections;
using UnityEngine;

public class LaserToggle : MonoBehaviour, IPoolResettable
{
    [Header("Timing")]
    [Tooltip("How long the laser stays ON (active/dangerous).")]
    public float onDuration = 1.5f;

    [Tooltip("How long the laser stays OFF (safe window to pass).")]
    public float offDuration = 1.0f;

    [Tooltip("Random offset added to start time so multiple lasers don't all sync.")]
    public float randomStartOffset = 0f;

    [Header("References")]
    [Tooltip("The Line Renderer component that renders the beam.")]
    public LineRenderer laserBeam;

    [Tooltip("The Box Collider (Is Trigger) on this object.")]
    public Collider laserCollider;

    private Coroutine toggleCoroutine;
    private Coroutine overrideCoroutine;
    private bool started;

    void Start()
    {
        randomStartOffset = Random.Range(0f, onDuration + offDuration);
        started = true;
        RestartTiming();
    }

    void OnEnable()
    {
        if (started)
            RestartTiming();
    }

    void OnDisable()
    {
        StopTiming();
        SetLaserActive(false);
    }

    public void OnPoolGet()
    {
        gameObject.SetActive(true);
        if (!started)
        {
            randomStartOffset = Random.Range(0f, onDuration + offDuration);
            started = true;
        }
        RestartTiming();
    }

    public void OnPoolRelease()
    {
        StopTiming();
        SetLaserActive(false);
    }

    private void RestartTiming()
    {
        StopTiming();
        toggleCoroutine = StartCoroutine(ToggleLaser());
    }

    private void StopTiming()
    {
        if (toggleCoroutine != null) StopCoroutine(toggleCoroutine);
        if (overrideCoroutine != null) StopCoroutine(overrideCoroutine);
        toggleCoroutine = null;
        overrideCoroutine = null;
    }

    IEnumerator ToggleLaser()
    {
        yield return new WaitForSeconds(randomStartOffset);

        while (true)
        {
            SetLaserActive(true);
            yield return new WaitForSeconds(Mathf.Max(0.05f, onDuration));
            SetLaserActive(false);
            yield return new WaitForSeconds(Mathf.Max(0.05f, offDuration));
        }
    }

    void SetLaserActive(bool active)
    {
        if (laserBeam != null) laserBeam.enabled = active;
        if (laserCollider != null) laserCollider.enabled = active;
    }

    public void ForceOff(float duration)
    {
        if (toggleCoroutine != null) StopCoroutine(toggleCoroutine);
        toggleCoroutine = null;
        if (overrideCoroutine != null) StopCoroutine(overrideCoroutine);
        overrideCoroutine = StartCoroutine(ForceOffCoroutine(duration));
    }

    IEnumerator ForceOffCoroutine(float duration)
    {
        SetLaserActive(false);
        yield return new WaitForSeconds(duration);
        overrideCoroutine = null;
        RestartTiming();
    }
}
