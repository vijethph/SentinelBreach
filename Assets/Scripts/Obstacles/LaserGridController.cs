using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer), typeof(BoxCollider))]
public class LaserGridController : MonoBehaviour, IPoolResettable
{
    [Header("Damage")]
    public int damage = 25;

    [Header("Timing")]
    public float onDuration = 1.5f;
    public float offDuration = 1.0f;
    public float startOffset = 0f;

    private LineRenderer lr;
    private BoxCollider bc;
    private bool isOn;
    private Coroutine toggleCoroutine;
    private Coroutine overrideCoroutine;
    private float authoredOnDuration;
    private float authoredOffDuration;
    private float authoredY;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        bc = GetComponent<BoxCollider>();
        authoredOnDuration = onDuration;
        authoredOffDuration = offDuration;
        authoredY = transform.position.y;

        Transform left = transform.Find("Emitter_Left");
        Transform right = transform.Find("Emitter_Right");
        if (left != null && right != null)
        {
            lr.positionCount = 2;
            lr.SetPosition(0, left.localPosition);
            lr.SetPosition(1, right.localPosition);
        }
    }

    void Start()
    {
        ApplyDifficultyHeight();
        authoredY = transform.position.y;
        authoredOnDuration = onDuration;
    }

    void OnEnable()
    {
        if (lr == null) lr = GetComponent<LineRenderer>();
        if (bc == null) bc = GetComponent<BoxCollider>();
        RestartTiming();
    }

    void OnDisable()
    {
        StopTiming();
        SetBeam(false);
    }

    public void OnPoolGet()
    {
        onDuration = authoredOnDuration;
        offDuration = authoredOffDuration;
        if (DifficultyManager.Instance != null)
            ApplyDifficultyHeight();
        else if (authoredY != 0f)
            transform.position = new Vector3(transform.position.x, authoredY, transform.position.z);
        gameObject.SetActive(true);
        RestartTiming();
    }

    public void OnPoolRelease()
    {
        StopTiming();
        SetBeam(false);
    }

    private void RestartTiming()
    {
        StopTiming();
        toggleCoroutine = StartCoroutine(ToggleRoutine());
    }

    private void StopTiming()
    {
        if (toggleCoroutine != null) StopCoroutine(toggleCoroutine);
        if (overrideCoroutine != null) StopCoroutine(overrideCoroutine);
        toggleCoroutine = null;
        overrideCoroutine = null;
    }

    private void ApplyDifficultyHeight()
    {
        if (DifficultyManager.Instance == null) return;

        float safeHeight = Mathf.Clamp(DifficultyManager.Instance.LaserHeight, 0.2f, 1.8f);
        transform.position = new Vector3(transform.position.x, safeHeight, transform.position.z);
        onDuration = DifficultyManager.Instance.LaserOnDuration;
    }

    IEnumerator ToggleRoutine()
    {
        if (startOffset > 0f)
            yield return new WaitForSeconds(startOffset);

        while (true)
        {
            SetBeam(true);
            yield return new WaitForSeconds(Mathf.Max(0.05f, onDuration));
            SetBeam(false);
            yield return new WaitForSeconds(Mathf.Max(0.05f, offDuration));
        }
    }

    void SetBeam(bool active)
    {
        isOn = active;
        if (lr != null) lr.enabled = active;
        if (bc != null) bc.enabled = active;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!isOn) return;
        if (!other.CompareTag("Player")) return;

        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        ph?.TakeDamage(damage, transform.position);
    }

    public void ForceOff(float duration)
    {
        if (toggleCoroutine != null) StopCoroutine(toggleCoroutine);
        if (overrideCoroutine != null) StopCoroutine(overrideCoroutine);
        toggleCoroutine = null;
        SetBeam(false);
        overrideCoroutine = StartCoroutine(ReEnableAfter(duration));
    }

    IEnumerator ForceOffCoroutine(float dur)
    {
        yield return new WaitForSeconds(dur);
        RestartTiming();
    }

    public void GhostDisable(float duration)
    {
        if (toggleCoroutine != null) StopCoroutine(toggleCoroutine);
        if (overrideCoroutine != null) StopCoroutine(overrideCoroutine);
        toggleCoroutine = null;
        SetBeam(false);
        overrideCoroutine = StartCoroutine(ReEnableAfter(duration));
    }

    IEnumerator ReEnableAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        overrideCoroutine = null;
        RestartTiming();
    }

    public void ApplyStealthTiming()
    {
        offDuration = Mathf.Min(offDuration + 0.8f, 3.5f);
        onDuration = Mathf.Max(onDuration - 0.3f, 0.5f);
        authoredOffDuration = offDuration;
        authoredOnDuration = onDuration;
        Debug.Log("[LaserGrid] Stealth timing applied.");
    }
}
