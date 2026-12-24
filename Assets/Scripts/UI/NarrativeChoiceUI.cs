using System.Collections;
using UnityEngine;

public class NarrativeChoiceUI : MonoBehaviour
{
    public static NarrativeChoiceUI Instance { get; private set; }

    [Header("Panel")]
    public GameObject choicePanel;

    [Tooltip("Real seconds before the terminal prompt expires with no hack.")]
    public float autoChoiceTimeout = 1.25f;

    [Tooltip("Time scale while choosing; the run keeps moving slowly.")]
    public float choiceTimeScale = 0.35f;

    private Coroutine timeoutCoroutine;

    public bool IsChoiceActive { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (timeoutCoroutine != null) StopCoroutine(timeoutCoroutine);
        ReleaseTimeScale();
        if (Instance == this) Instance = null;
    }

    public void ShowChoice()
    {
        if (choicePanel == null) return;
        if (IsChoiceActive) return;

        IsChoiceActive = true;
        choicePanel.SetActive(true);
        TimeScaleManager.EnsureInstance().Request(TimeScaleChannel.Terminal, choiceTimeScale);

        if (timeoutCoroutine != null) StopCoroutine(timeoutCoroutine);
        timeoutCoroutine = StartCoroutine(AutoChoiceAfterTimeout());
    }

    IEnumerator AutoChoiceAfterTimeout()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, autoChoiceTimeout));

        // Timeout means the hack was not completed — never a free route reward.
        timeoutCoroutine = null;
        HidePanel();
    }

    public void OnStealthChosen()
    {
        if (timeoutCoroutine != null) { StopCoroutine(timeoutCoroutine); timeoutCoroutine = null; }
        NarrativeState.Instance?.ChooseStealth();
        HidePanel();
    }

    public void OnBruteForceChosen()
    {
        if (timeoutCoroutine != null) { StopCoroutine(timeoutCoroutine); timeoutCoroutine = null; }
        NarrativeState.Instance?.ChooseBruteForce();
        HidePanel();
    }

    void HidePanel()
    {
        IsChoiceActive = false;
        if (choicePanel != null) choicePanel.SetActive(false);
        ReleaseTimeScale();
    }

    private void ReleaseTimeScale()
    {
        if (TimeScaleManager.Instance != null)
            TimeScaleManager.Instance.Release(TimeScaleChannel.Terminal);
    }
}
