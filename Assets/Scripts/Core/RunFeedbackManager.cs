using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Central non-blocking run feedback: pickup pops, milestone banners and the
/// teach-through-play onboarding prompts. All timing uses unscaled time so
/// feedback never freezes input or fights pause/time-scale effects.
/// </summary>
public class RunFeedbackManager : MonoBehaviour
{
    public static RunFeedbackManager Instance { get; private set; }

    [Header("Onboarding")]
    public float lanePromptDistance = 5f;
    public float jumpPromptDistance = 30f;
    public float gadgetPromptDistance = 70f;
    public float terminalPromptDistance = 120f;

    private TextMeshProUGUI promptText;
    private TextMeshProUGUI milestoneText;
    private GameObject milestoneRoot;
    private Coroutine milestoneCoroutine;
    private PlayerController playerController;

    public bool IsMilestoneVisible => milestoneRoot != null && milestoneRoot.activeSelf;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDisable()
    {
        if (milestoneCoroutine != null) StopCoroutine(milestoneCoroutine);
        milestoneCoroutine = null;
        if (milestoneRoot != null) milestoneRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        RefreshOnboardingPrompt();
    }

    public void PlayPickupPop(Transform target)
    {
        if (target != null)
            StartCoroutine(PickupPopCoroutine(target, target.localScale));
    }

    private IEnumerator PickupPopCoroutine(Transform target, Vector3 baseline)
    {
        float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
            target.localScale = new Vector3(baseline.x * pop, baseline.y * pop, baseline.z * pop);
            yield return null;
        }

        if (target != null)
            target.localScale = baseline;
    }

    public void ShowMilestone(string text)
    {
        EnsureMilestoneBanner();
        if (milestoneText == null) return;

        milestoneText.text = text;
        milestoneRoot.SetActive(true);
        if (milestoneCoroutine != null) StopCoroutine(milestoneCoroutine);
        milestoneCoroutine = StartCoroutine(HideMilestoneAfter(1.5f));
    }

    private IEnumerator HideMilestoneAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (milestoneRoot != null) milestoneRoot.SetActive(false);
        milestoneCoroutine = null;
    }

    public void ShowPrompt(string text)
    {
        EnsurePromptText();
        if (promptText == null) return;
        promptText.text = text;
        promptText.enabled = !string.IsNullOrEmpty(text);
    }

    public void RefreshOnboardingPrompt()
    {
        if (playerController == null)
            playerController = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerController>();
        if (playerController == null) return;

        float distance = playerController.DistanceRun;
        if (distance < lanePromptDistance)
            ShowPrompt("SWIPE / A D — CHANGE LANE");
        else if (distance < jumpPromptDistance)
            ShowPrompt("SWIPE UP / SPACE — JUMP   •   SWIPE DOWN — SLIDE");
        else if (distance < gadgetPromptDistance)
            ShowPrompt("TAP GADGET — DASH / EMP / TIME-SLOW");
        else if (distance < terminalPromptDistance)
            ShowPrompt("HACK TERMINALS ON THE RUN — ESCAPE THE SENTINEL");
        else
            ShowPrompt(string.Empty);
    }

    private void EnsurePromptText()
    {
        if (promptText != null) return;
        promptText = CreateOverlayText("OnboardingPrompt", new Vector2(0.5f, 0.12f), 22, new Color(0.72f, 0.78f, 0.85f));
    }

    private void EnsureMilestoneBanner()
    {
        if (milestoneText != null) return;
        milestoneRoot = CreateOverlayRoot("MilestoneBanner", new Vector2(0.5f, 0.78f));
        milestoneText = CreateOverlayText("MilestoneText", new Vector2(0.5f, 0.78f), 36, new Color(0.15f, 0.85f, 0.91f), milestoneRoot.transform);
        milestoneRoot.SetActive(false);
    }

    private TextMeshProUGUI CreateOverlayText(string objectName, Vector2 anchor, int fontSize, Color color, Transform parent = null)
    {
        GameObject go = new GameObject(objectName);
        go.AddComponent<RectTransform>();
        Transform host = parent != null ? parent : FindCanvasTransform();
        if (host != null) go.transform.SetParent(host, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(900f, 60f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = fontSize;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private GameObject CreateOverlayRoot(string objectName, Vector2 anchor)
    {
        GameObject go = new GameObject(objectName);
        go.AddComponent<RectTransform>();
        Transform host = FindCanvasTransform();
        if (host != null) go.transform.SetParent(host, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(900f, 60f);
        return go;
    }

    private Transform FindCanvasTransform()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        return canvas != null ? canvas.transform : transform;
    }
}
