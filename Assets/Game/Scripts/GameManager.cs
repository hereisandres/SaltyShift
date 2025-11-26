using UnityEngine;
using System;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using DG.Tweening;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
      // Game events
    public static event Action OnLevelStarted;
    public static event Action OnLevelCompleted;
    public static event Action OnGameOver;
    public static event Action<bool> OnPlayerControlsToggled; // New event for control state
    
    // New events for respawn system
    public static event Action OnPlayerDrowned;
    public static event Action OnPlayerRespawning;
    public static event Action OnPlayerRespawned;
    
    [Header("Level Settings")]
    [SerializeField] private bool levelStarted = false;
    [SerializeField] private bool levelCompleted = false;
    [SerializeField] private bool gameOver = false;
      [Header("Drowning Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform waterSurface;
    [SerializeField] private float drownCheckInterval = 0.1f;
    [SerializeField] private float drownTime = 2f;
    [SerializeField] private float playerHeightOffset = 1.8f;
    
    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 1.0f;
    [SerializeField] private float respawnInvulnerabilityTime = 2.0f;
    [SerializeField] private bool debugRespawn = false;
    
    [Header("UI References")]
    [SerializeField] private GameObject gameOverScreen;
    
    [Header("Retry Settings")]
    [SerializeField] private float retryDelay = 0.5f;

    
    [Header("Audio Settings")]
    [SerializeField] private AudioSource musicAudioSource;
    [SerializeField] private AudioClip gameOverMusic;
    [SerializeField] private float musicFadeDuration = 2.0f;
    [SerializeField] private float gameOverMusicVolume = 0.5f;
      private float timeUnderwater = 0f;
    private bool playerUnderwater = false;
    private bool isRestarting = false;
    private bool isRespawning = false;
    private PlayerController playerController;
    private float originalMusicVolume;
    private Coroutine musicFadeCoroutine;
    private CheckpointManager checkpointManager;
    
    void Awake()
    {
        // Don't use DontDestroyOnLoad for proper scene reloading
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void Start()
    {        // Find player if not assigned - using Unity 6 method
        if (player == null)
        {
            GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null)
            {
                player = playerGO.transform;
                playerController = playerGO.GetComponent<PlayerController>();
            }
        }
        else
        {
            playerController = player.GetComponent<PlayerController>();
        }
        
        // Find checkpoint manager
        checkpointManager = FindFirstObjectByType<CheckpointManager>();
        if (checkpointManager == null)
        {
            Debug.LogWarning("CheckpointManager not found! Player won't be able to respawn properly.");
        }
        
        // Find game over screen if not assigned
        if (gameOverScreen == null)
        {
            gameOverScreen = GameObject.Find("GameOverScreen");
        }
        
        // Store original music volume if music source exists
        if (musicAudioSource != null)
        {
            originalMusicVolume = musicAudioSource.volume;
        }
        
        StartLevel();
        InvokeRepeating(nameof(CheckPlayerDrowning), 0f, drownCheckInterval);
    }
    
    void OnDestroy()
    {
        // Clean up all invocations and coroutines
        CancelInvoke();
        StopAllCoroutines();
        
        // Kill any DOTween animations on this object
        if (gameObject != null)
        {
            transform.DOKill();
        }
    }
    public void StartLevel()
    {
        levelStarted = true;
        levelCompleted = false;
        gameOver = false;
        timeUnderwater = 0f;
        playerUnderwater = false;
        isRestarting = false;
        isRespawning = false;
        
        // Hide game over screen
        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(false);
        }
        
        // Enable player controls
        EnablePlayerControls(true);
        
        OnLevelStarted?.Invoke();
    }
    
    public void CompleteLevel()
    {
        if (!levelStarted || levelCompleted || gameOver || isRestarting) return;
        
        levelStarted = false;
        levelCompleted = true;
        
        // Disable player controls on level completion
        EnablePlayerControls(false);

        // Trigger win animation via PlayerController
        if (playerController != null)
        {
            playerController.TriggerWinAnimation();
        }
        
        // Trigger level completed event
        OnLevelCompleted?.Invoke();
    }

    public void GameOver()
    {
        if (!levelStarted || levelCompleted || gameOver || isRestarting) return;

        levelStarted = false;
        gameOver = true;

        // Disable player controls immediately
        EnablePlayerControls(false);

        // fade to game over music
        FadeToGameOverMusic();

        // Show game over screen
        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(true);
        }

        // Stop drowning checks
        CancelInvoke(nameof(CheckPlayerDrowning));

        OnGameOver?.Invoke();
    }
    
    private void FadeToGameOverMusic()
    {
        if (musicAudioSource == null) return;
        
        // Stop any existing fade coroutine
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
        }
        
        musicFadeCoroutine = StartCoroutine(FadeToGameOverMusicCoroutine());
    }

    private IEnumerator FadeToGameOverMusicCoroutine()
    {
        float startVolume = musicAudioSource.volume;
        float fadeOutDuration = musicFadeDuration * 0.6f; // 60% of time for fade out
        float fadeInDuration = musicFadeDuration * 0.4f;  // 40% of time for fade in
        
        // Fade out current music
        float timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.unscaledDeltaTime; // Use unscaled time in case game is paused
            float volume = Mathf.Lerp(startVolume, 0f, timer / fadeOutDuration);
            musicAudioSource.volume = volume;
            yield return null;
        }
        
        musicAudioSource.volume = 0f;
        
        // Switch to game over music if provided
        if (gameOverMusic != null)
        {
            musicAudioSource.clip = gameOverMusic;
            musicAudioSource.Play();
            
            // Fade in game over music
            timer = 0f;
            while (timer < fadeInDuration)
            {
                timer += Time.unscaledDeltaTime;
                float volume = Mathf.Lerp(0f, gameOverMusicVolume, timer / fadeInDuration);
                musicAudioSource.volume = volume;
                yield return null;
            }
            
            musicAudioSource.volume = gameOverMusicVolume;
        }
        
        musicFadeCoroutine = null;
    }

    public void RestoreOriginalMusic()
    {
        if (musicAudioSource == null) return;
        
        // Stop any existing fade coroutine
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }
        
        // Restore original volume
        musicAudioSource.volume = originalMusicVolume;
    }
    
    private void EnablePlayerControls(bool enabled)
    {
        // Method 1: Direct control via PlayerController reference
        if (playerController != null)
        {
            playerController.SetControlsEnabled(enabled);
        }

        // Method 2: Broadcast event for any listening systems
        OnPlayerControlsToggled?.Invoke(enabled);
    }
    
    public void RestartLevel()
    {
        if (isRestarting) return;
        
        StartCoroutine(GracefulRestart());
    }
    
    private IEnumerator GracefulRestart()
    {
        isRestarting = true;
        
        // Disable player controls during restart
        EnablePlayerControls(false);

        // Stop music fade if running
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }
        
        // Stop all game systems first
        levelStarted = false;
        CancelInvoke();
        
        // Kill all DOTween animations globally
        DOTween.KillAll();
        
        // Clear static events safely
        try
        {
            OnLevelStarted = null;
            OnLevelCompleted = null;
            OnGameOver = null;
            OnPlayerControlsToggled = null;
            
            // Clear other static events from other managers
            ClearOtherManagerEvents();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Error clearing events: {e.Message}");
        }
        
        // Stop all coroutines on this object
        StopAllCoroutines();
        
        // Small delay to let everything settle
        yield return new WaitForSeconds(retryDelay);
        
        // Force garbage collection to clean up references
        System.GC.Collect();
        
        // Reload the scene
        try
        {
            int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
            SceneManager.LoadScene(currentSceneIndex);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error reloading scene: {e.Message}");
            string sceneName = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(sceneName);
        }
    }
    
    private void ClearOtherManagerEvents()
    {
        // Clear events from other managers to prevent reference issues
        try
        {
            // Clear TideController events
            var tideControllerType = System.Type.GetType("TideController");
            if (tideControllerType != null)
            {
                var onTideChangedField = tideControllerType.GetField("OnTideChanged", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var onTideChangeStartedField = tideControllerType.GetField("OnTideChangeStarted", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var onTideChangeCompletedField = tideControllerType.GetField("OnTideChangeCompleted", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                
                onTideChangedField?.SetValue(null, null);
                onTideChangeStartedField?.SetValue(null, null);
                onTideChangeCompletedField?.SetValue(null, null);
            }
            
            // Clear CameraZoneTriggerManager events
            var cameraManagerType = System.Type.GetType("CameraZoneTriggerManager");
            if (cameraManagerType != null)
            {
                var onZoneEnteredField = cameraManagerType.GetField("OnZoneEntered", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var onZoneExitedField = cameraManagerType.GetField("OnZoneExited", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var onCameraChangedField = cameraManagerType.GetField("OnCameraChanged", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                
                onZoneEnteredField?.SetValue(null, null);
                onZoneExitedField?.SetValue(null, null);
                onCameraChangedField?.SetValue(null, null);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Error clearing manager events: {e.Message}");
        }
    }
      private void CheckPlayerDrowning()
    {
        if (!levelStarted || levelCompleted || gameOver || isRestarting || isRespawning ||
            player == null || waterSurface == null) return;
        
        bool isCurrentlyUnderwater = IsPlayerUnderwater();
        
        if (isCurrentlyUnderwater)
        {
            if (!playerUnderwater)
            {
                playerUnderwater = true;
                timeUnderwater = 0f;
            }
            
            timeUnderwater += drownCheckInterval;
            
            if (timeUnderwater >= drownTime)
            {
                HandlePlayerDrowning();
            }
        }
        else
        {
            if (playerUnderwater)
            {
                playerUnderwater = false;
                timeUnderwater = 0f;
            }
        }
    }
    
    private bool IsPlayerUnderwater()
    {
        if (player == null || waterSurface == null) return false;
        
        float playerHeadY = player.position.y + playerHeightOffset;
        float waterY = waterSurface.position.y;
        
        return waterY > playerHeadY;
    }
    
    private void HandlePlayerDrowning()
    {
        if (isRespawning) return;
        
        // Trigger drowning effects
        if (playerController != null)
        {
            playerController.PlayerDrowned();
        }
        
        // Start respawn process
        StartCoroutine(RespawnPlayer());
    }

    private IEnumerator RespawnPlayer()
    {
        isRespawning = true;
        
        // Disable player controls during respawn
        EnablePlayerControls(false);
        
        // Reset drowning state
        timeUnderwater = 0f;
        playerUnderwater = false;
        
        // Notify that player is drowning/respawning
        OnPlayerDrowned?.Invoke();
        OnPlayerRespawning?.Invoke();
        
        // Wait for respawn delay
        yield return new WaitForSeconds(respawnDelay);
        
        // Find closest checkpoint
        Vector3 respawnPosition = GetRespawnPosition();
        
        // Wait until the checkpoint is above water before respawning
        yield return StartCoroutine(WaitForCheckpointAboveWater(respawnPosition));
        
        // Move player to respawn position
        if (player != null)
        {
            // Disable physics temporarily to prevent issues during teleport
            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            if (playerRb != null)
            {
                playerRb.linearVelocity = Vector3.zero;
                playerRb.angularVelocity = Vector3.zero;
            }
            
            // Teleport player
            player.position = respawnPosition;
            
            if (debugRespawn)
            {
                Debug.Log($"Player respawned at position: {respawnPosition}");
            }
        }
        
        // Re-enable player controls
        EnablePlayerControls(true);
        
        // Start invulnerability period
        if (playerController != null)
        {
            playerController.SetInvulnerable(true, respawnInvulnerabilityTime);
        }
        
        // Notify that respawn is complete
        OnPlayerRespawned?.Invoke();
        
        isRespawning = false;
    }
    
    private Vector3 GetRespawnPosition()
    {
        // Try to find CheckpointManager
        if (checkpointManager == null)
        {
            checkpointManager = FindFirstObjectByType<CheckpointManager>();
        }
        
        if (checkpointManager != null)
        {
            Vector3 closestCheckpoint = checkpointManager.GetClosestCheckpoint(player.position);
            if (closestCheckpoint != Vector3.zero)
            {
                return closestCheckpoint;
            }
        }
        
        // Fallback: try to find any checkpoint in the scene
        GameObject[] checkpoints = GameObject.FindGameObjectsWithTag("Checkpoint");
        if (checkpoints.Length > 0)
        {
            Vector3 playerPos = player.position;
            GameObject closestCheckpoint = checkpoints[0];
            float closestDistance = Vector3.Distance(playerPos, closestCheckpoint.transform.position);
            
            for (int i = 1; i < checkpoints.Length; i++)
            {
                float distance = Vector3.Distance(playerPos, checkpoints[i].transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestCheckpoint = checkpoints[i];
                }
            }
            
            return closestCheckpoint.transform.position;
        }
        
        // Final fallback: return player's starting position or world origin
        Debug.LogWarning("No checkpoints found! Using world origin as respawn point.");
        return Vector3.zero;
    }

    private IEnumerator WaitForCheckpointAboveWater(Vector3 checkpointPosition)
    {
        if (waterSurface == null)
        {
            // No water surface to check against, proceed immediately
            yield break;
        }

        // Check if checkpoint is underwater
        while (IsPositionUnderwater(checkpointPosition - new Vector3(0, playerHeightOffset, 0)))
        {
            if (debugRespawn)
            {
                Debug.Log($"Checkpoint at {checkpointPosition} is underwater (water level: {waterSurface.position.y}). Waiting...");
            }

            // Wait a short time before checking again
            yield return new WaitForSeconds(0.1f);

            // Safety check to prevent infinite loop if player object is destroyed
            if (player == null || !isRespawning)
            {
                yield break;
            }
        }

        if (debugRespawn)
        {
            Debug.Log($"Checkpoint at {checkpointPosition} is now above water. Proceeding with respawn.");
        }
    }

    private bool IsPositionUnderwater(Vector3 position)
    {
        if (waterSurface == null) return false;
        
        // Add a small buffer to ensure the checkpoint is safely above water
        float safetyBuffer = 0.5f;
        return waterSurface.position.y > (position.y + safetyBuffer);
    }

    // Manual respawn method for other systems to use
    public void RespawnPlayerManually()
    {
        if (!isRespawning)
        {
            StartCoroutine(RespawnPlayer());
        }
    }
    
    void Update()
    {
        // Don't process debug input during restart, game over, or respawn
        if (isRestarting || gameOver || isRespawning) return;
        
        #if UNITY_EDITOR
        if(Keyboard.current.cKey.wasPressedThisFrame)
        {
            CompleteLevel();
        }
        
        if(Keyboard.current.gKey.wasPressedThisFrame)
        {
            GameOver();
        }
        
        if(Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartLevel();
        }
        
        // Debug respawn
        if(Keyboard.current.tKey.wasPressedThisFrame)
        {
            RespawnPlayerManually();
        }
        #endif
    }
    
    // Public properties
    public bool IsGameOver => gameOver;
    public bool IsRespawning => isRespawning;
    public float TimeUnderwater => timeUnderwater;
    public float DrownTime => drownTime;
    public float DrownProgress => Mathf.Clamp01(timeUnderwater / drownTime);
    public bool IsRestarting => isRestarting;
    public bool AreControlsEnabled => levelStarted && !gameOver && !levelCompleted && !isRestarting && !isRespawning;
}
