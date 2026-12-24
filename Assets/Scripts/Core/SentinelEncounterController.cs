using System;
using UnityEngine;

public enum EncounterPhase
{
    Idle,
    Telegraph,
    CounterWindow
}

/// <summary>
/// Visible, gadget-gated SENTINEL set piece inside the endless run.
/// Telegraph -> counter window repeats for at most three cycles; EMP is the
/// primary counter, Time-Slow and Ghost are alternatives. No boss health bar
/// or separate arena: completion simply escalates the endless run.
/// </summary>
public class SentinelEncounterController : MonoBehaviour
{
    public static SentinelEncounterController Instance { get; private set; }

    [Header("Encounter")]
    public float firstEncounterDistance = 500f;
    public float encounterInterval = 600f;
    public float baseTelegraphDuration = 1.2f;
    public int maxCycles = 3;
    public int bruteForceShardBonus = 50;

    [Header("Optional HUD")]
    public TMPro.TextMeshProUGUI phaseBanner;

    private PlayerController playerController;
    private float telegraphTimer;

    public EncounterPhase Phase { get; private set; } = EncounterPhase.Idle;
    public bool IsEncounterActive => Phase != EncounterPhase.Idle;
    public int CyclesCompleted { get; private set; }
    public float TelegraphDuration { get; private set; }
    public float NextEncounterDistance { get; private set; }

    public event Action OnEncounterEnded;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);

        NextEncounterDistance = firstEncounterDistance;
        TelegraphDuration = baseTelegraphDuration;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        playerController = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerController>();
    }

    void Update()
    {
        if (playerController == null)
            playerController = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerController>();

        if (!IsEncounterActive && playerController != null &&
            playerController.DistanceRun >= NextEncounterDistance)
        {
            BeginEncounter();
        }

        if (IsEncounterActive)
            AdvanceTime(Time.deltaTime);
    }

    public bool BeginEncounter()
    {
        if (IsEncounterActive) return false;

        TelegraphDuration = ComputeTelegraphDuration();
        telegraphTimer = 0f;
        CyclesCompleted = 0;
        Phase = EncounterPhase.Telegraph;

        if (SegmentSpawner.Instance != null)
            SegmentSpawner.Instance.SetEncounterActive(true);

        ShowBanner("SENTINEL SURGE — WATCH FOR THE SIGNAL");
        RunFeedbackManager.Instance?.ShowMilestone("SENTINEL SURGE");
        AudioManager.Instance?.PlayExfil();
        return true;
    }

    public void AdvanceTime(float deltaTime)
    {
        if (Phase != EncounterPhase.Telegraph) return;

        telegraphTimer += Mathf.Max(0f, deltaTime);
        if (telegraphTimer >= TelegraphDuration)
        {
            Phase = EncounterPhase.CounterWindow;
            ShowBanner("COUNTER NOW — EMP / TIME-SLOW / GHOST");
        }
    }

    public bool TryCounter(string gadgetId)
    {
        if (Phase != EncounterPhase.CounterWindow) return false;

        string id = (gadgetId ?? string.Empty).Trim().ToLowerInvariant();
        if (id != "emp" && id != "timeslow" && id != "time-slow" && id != "ghost" && id != "ghostchip")
            return false;

        CyclesCompleted++;

        if (CyclesCompleted >= maxCycles)
        {
            CompleteEncounter();
        }
        else
        {
            Phase = EncounterPhase.Telegraph;
            telegraphTimer = 0f;
            ShowBanner($"SURGE BROKEN — {CyclesCompleted}/{maxCycles}");
        }

        return true;
    }

    private void CompleteEncounter()
    {
        Phase = EncounterPhase.Idle;
        telegraphTimer = 0f;
        NextEncounterDistance += encounterInterval;

        if (SegmentSpawner.Instance != null)
            SegmentSpawner.Instance.SetEncounterActive(false);

        if (NarrativeState.Instance != null &&
            NarrativeState.Instance.CurrentRoute == NarrativeState.RouteChoice.BruteForce)
        {
            CollectibleManager.Instance?.NotifyBonusShards(bruteForceShardBonus);
        }

        SentinelManager.Instance?.IncreaseTier();
        ShowBanner("SENTINEL SURGE CLEARED");
        RunFeedbackManager.Instance?.ShowMilestone("SENTINEL SURGE CLEARED +TIER");
        OnEncounterEnded?.Invoke();
    }

    private float ComputeTelegraphDuration()
    {
        float duration = baseTelegraphDuration;
        if (NarrativeState.Instance != null)
        {
            if (NarrativeState.Instance.CurrentRoute == NarrativeState.RouteChoice.Stealth)
                duration *= 1.5f;
            else if (NarrativeState.Instance.CurrentRoute == NarrativeState.RouteChoice.BruteForce)
                duration *= 0.75f;
        }
        return Mathf.Max(0.8f, duration);
    }

    private void ShowBanner(string text)
    {
        if (phaseBanner != null)
        {
            phaseBanner.text = text;
            phaseBanner.enabled = true;
        }
    }
}
