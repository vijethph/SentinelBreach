using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;





public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [Header("UI — HUD")]
    public GameObject      hudPanel;
    public Image           healthBarFill;
    public TextMeshProUGUI distanceText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI shardText;
	public TextMeshProUGUI hpPercentText; 

    [Header("UI — Game Over")]
    public GameObject      gameOverPanel;
    public TextMeshProUGUI goDistanceText;
    public TextMeshProUGUI goBestText;
    public TextMeshProUGUI goScoreText;
	public TextMeshProUGUI goShardsText;     
	public TextMeshProUGUI goGadgetsText;    
	public TextMeshProUGUI goCipherLevelText; 

    private PlayerController   playerController;
    private PlayerHealth       playerHealth;
    private CollectibleManager collectibleManager;

    private float score    = 0f;
    private bool  gameOver = false;
    private bool runProgressFinalized;
	
	
	private int shardsThisRun   = 0;
	private int gadgetsUsedThisRun = 0;

    void Start()
    {
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { Debug.LogError("GameManager: No Player found!"); return; }

        playerController   = player.GetComponent<PlayerController>();
        playerHealth       = player.GetComponent<PlayerHealth>();
        collectibleManager = CollectibleManager.Instance;

        
        if (playerHealth != null)
        {
            playerHealth.OnDeath         += HandleDeath;
            playerHealth.OnHealthChanged += UpdateHealthBar;
        }
        if (collectibleManager != null)
            collectibleManager.OnShardCollected += UpdateShardUI;

        
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (hudPanel != null) hudPanel.SetActive(true);
        Application.targetFrameRate = 60;
        AudioManager.Instance?.ResetRunAudio();
        TimeScaleManager.EnsureInstance().ClearAll();
		
		
		if (collectibleManager != null)
			collectibleManager.OnShardCollected += _ => shardsThisRun = collectibleManager.TotalShards;
    }

    void Update()
    {
        if (gameOver || playerController == null || !playerController.IsRunning) return;

        score += playerController.runSpeed * Time.deltaTime * 10f;
        distanceText.text = $"{playerController.DistanceRun:F0}m";
        scoreText.text    = $"{(int)score:N0}";
    }

    

    void UpdateHealthBar(int current, int max)
	{
		if (healthBarFill == null) return;

		
		float ratio = max > 0 ? (float)current / max : 0f;
		healthBarFill.fillAmount = ratio;

		
		healthBarFill.color = Color.Lerp(Color.red, new Color(0f, 0.86f, 0.31f), ratio);

		
		if (hpPercentText != null)
			hpPercentText.text = $"{Mathf.RoundToInt(ratio * 100f)}%";
	}

    void UpdateShardUI(int total)
	{
		if (shardText != null) shardText.text = $"SHARDS: {total}";
	}

    public int FinalizeRunProgress()
    {
        if (runProgressFinalized)
            return 0;

        runProgressFinalized = true;
        float distance = playerController != null ? playerController.DistanceRun : 0f;
        float bestDistance = PlayerPrefs.GetFloat("BestDistance", 0f);
        if (distance > bestDistance)
            PlayerPrefs.SetFloat("BestDistance", distance);

        int committedXP = ProgressionManager.Instance != null ? ProgressionManager.Instance.CommitXP() : 0;
        PlayerPrefs.Save();
        CollectibleManager.Instance?.AcknowledgePendingShardSave();
        return committedXP;
    }

    private static string FormatRunXP(int level, int earnedXP)
    {
        return $"CIPHER LVL {level}  |  +{earnedXP} XP";
    }

    void HandleDeath()
    {
        if (gameOver) return;
        gameOver = true;

        if (PauseManager.Instance != null)
            PauseManager.Instance.enabled = false;

        playerController?.StopRunning();
        float distance = playerController != null ? playerController.DistanceRun : 0f;
        int xpEarned = FinalizeRunProgress();
        float bestDistance = PlayerPrefs.GetFloat("BestDistance", 0f);
        int cipherLevel = PlayerPrefs.GetInt("CipherLevel", 1);

        if (goDistanceText != null) goDistanceText.text = $"Distance: {distance:F0}m";
        if (goBestText != null) goBestText.text = $"Best: {bestDistance:F0}m";
        if (goScoreText != null) goScoreText.text = $"Score: {(int)score:N0}";
        if (goShardsText != null) goShardsText.text = $"Shards: {collectibleManager?.TotalShards ?? 0}";
        if (goGadgetsText != null) goGadgetsText.text = $"Gadgets used: {GadgetManager.Instance?.TotalGadgetsUsed ?? 0}";
        if (goCipherLevelText != null) goCipherLevelText.text = FormatRunXP(cipherLevel, xpEarned);

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (hudPanel != null) hudPanel.SetActive(false);
        AudioManager.Instance?.PlayDeath();
    }

    

    public void RestartGame()
    {
        FinalizeRunProgress();
        TimeScaleManager.EnsureInstance().ClearAll();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
	{
        FinalizeRunProgress();
		TimeScaleManager.EnsureInstance().ClearAll();
		UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
	}
}