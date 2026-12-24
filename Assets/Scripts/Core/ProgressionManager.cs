using System;
using UnityEngine;

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    private static readonly int[] xpThresholds = { 0, 100, 250, 450, 700, 1000, 1350, 1750, 2200, 2700 };

    public event Action<int> OnLevelUp;

    private float xpAccumulator;
    private int xpEarnedThisRun;
    private bool committed;
    private PlayerController playerControllerCache;
    private QuestManager subscribedQuestManager;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        xpAccumulator = 0f;
        xpEarnedThisRun = 0;
        committed = false;
        playerControllerCache = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerController>();

        subscribedQuestManager = QuestManager.Instance;
        if (subscribedQuestManager != null)
            subscribedQuestManager.OnQuestCompleted += OnQuestXP;
    }

    private void OnDestroy()
    {
        if (subscribedQuestManager != null)
            subscribedQuestManager.OnQuestCompleted -= OnQuestXP;
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (committed)
            return;

        if (playerControllerCache == null)
            playerControllerCache = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerController>();

        if (playerControllerCache != null && playerControllerCache.IsRunning)
            xpAccumulator += Mathf.Max(0f, playerControllerCache.runSpeed) * Time.deltaTime / 10f;
    }

    private void OnQuestXP(int xpReward)
    {
        if (!committed)
            xpEarnedThisRun += Mathf.Max(0, xpReward);
    }

    public void OnTerminalHacked()
    {
        if (!committed)
            xpEarnedThisRun += 25;
    }

    public void OnExfilReached()
    {
        if (!committed)
            xpEarnedThisRun += 100;
    }

    public int CommitXP()
    {
        if (committed)
        {
            Debug.LogWarning("[Progression] CommitXP called twice — ignoring second call.");
            return 0;
        }

        committed = true;
        int earnedThisCommit = GetXPEarnedThisRun();
        xpAccumulator = 0f;
        xpEarnedThisRun = 0;

        int totalXP = PlayerPrefs.GetInt("CipherXP", 0) + earnedThisCommit;
        PlayerPrefs.SetInt("CipherXP", totalXP);

        int oldLevel = GetCurrentLevel();
        int newLevel = CalculateLevel(totalXP);
        if (newLevel > oldLevel)
        {
            PlayerPrefs.SetInt("CipherLevel", newLevel);
            ApplyLevelPerks(oldLevel, newLevel);
            OnLevelUp?.Invoke(newLevel);
        }

        PlayerPrefs.Save();
        return earnedThisCommit;
    }

    public int GetCurrentLevel() => PlayerPrefs.GetInt("CipherLevel", 1);
    public int GetCurrentXP() => PlayerPrefs.GetInt("CipherXP", 0);
    public int GetXPForNextLevel() => GetCurrentLevel() < xpThresholds.Length
        ? xpThresholds[GetCurrentLevel()]
        : 99999;

    public int GetXPEarnedThisRun() => xpEarnedThisRun + Mathf.FloorToInt(xpAccumulator);

    private static int CalculateLevel(int totalXP)
    {
        int level = 1;
        for (int i = 1; i < xpThresholds.Length; i++)
        {
            if (totalXP >= xpThresholds[i])
                level = i + 1;
            else
                break;
        }

        return Mathf.Min(level, 10);
    }

    private void ApplyLevelPerks(int oldLevel, int newLevel)
    {
        for (int level = oldLevel + 1; level <= newLevel; level++)
        {
            switch (level)
            {
                case 2:
                    GadgetManager.Instance?.UnlockSlot(1);
                    Debug.Log("[Progression] Level 2: Gadget slot 2 (EMP) unlocked.");
                    break;
                case 5:
                    GadgetManager.Instance?.UnlockSlot(2);
                    Debug.Log("[Progression] Level 5: Gadget slot 3 (Time-Slow) unlocked.");
                    break;
            }
        }
    }
}
