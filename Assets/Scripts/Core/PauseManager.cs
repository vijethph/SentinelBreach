using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;






public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDisable()
    {
        if (TimeScaleManager.Instance != null)
            TimeScaleManager.Instance.Release(TimeScaleChannel.Pause);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [Header("UI References")]
    public GameObject pausePanel;

    [Header("GameObjects to disable while paused")]
    [Tooltip("Optional: objects to hide during pause (e.g. HUD elements).")]
    public GameObject[] hideWhilePaused;

    public bool IsPaused { get; private set; } = false;

    void Update()
    {
        
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused) Resume();
            else          Pause();
        }
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        TimeScaleManager.EnsureInstance().Request(TimeScaleChannel.Pause, 0f);
        if (pausePanel != null) pausePanel.SetActive(true);

        foreach (var obj in hideWhilePaused)
            if (obj != null) obj.SetActive(false);

        Debug.Log("[PauseManager] Game paused.");
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;

        if (TimeScaleManager.Instance != null)
            TimeScaleManager.Instance.Release(TimeScaleChannel.Pause);
        if (pausePanel != null) pausePanel.SetActive(false);

        foreach (var obj in hideWhilePaused)
            if (obj != null) obj.SetActive(true);

        Debug.Log("[PauseManager] Game resumed.");
    }

    
    public int FinalizeProgressBeforeQuit()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.FinalizeRunProgress();
        return ProgressionManager.Instance != null ? ProgressionManager.Instance.CommitXP() : 0;
    }

    public void QuitToMenu()
    {
        FinalizeProgressBeforeQuit();
        IsPaused = false;
        TimeScaleManager.EnsureInstance().ClearAll();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}