using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using DG.Tweening;
using System;
using MoreMountains.Tools;
using MoreMountains.Feedbacks;

/// <summary>
/// Controls tide mechanics with two modes:
/// 1. Manual Mode (default): Player can toggle tide on/off freely
/// 2. Timer Mode: After tide change, automatically reverts after timer expires
/// 
/// TIMER MODE FEATURES:
/// - Set useTimerMode = true to enable
/// - Configure timerDuration for countdown length
/// - Assign countdownSound for audio feedback
/// - Countdown sound plays faster as timer approaches zero
/// - Player input is disabled while timer is active
/// - Tide automatically reverts to starting position when timer expires
/// 
/// EVENTS:
/// - OnTimerUpdate: Provides normalized progress (0-1) for UI updates
/// - OnTimerExpired: Called when timer reaches zero
/// </summary>
public class TideController : MonoBehaviour
{
    [SerializeField]
    private InputActionAsset inputActions;
    private InputAction tideAction;

    [SerializeField]
    private float highTideHeight = 2.0f;
    [SerializeField]
    private float lowTideHeight = 0.5f;
    [SerializeField]
    private float tideChangeSpeed = 2.0f;
    
    [SerializeField]
    private bool isLowTide = true;
      [Header("Timer Mode")]
    [SerializeField]
    [Tooltip("Enable timer mode: tide automatically reverts after timer expires. Disables manual toggle while active.")]
    private bool useTimerMode = false;
    [SerializeField]
    [Tooltip("Duration in seconds before tide automatically reverts to starting position")]
    [Range(1f, 60f)]
    private float timerDuration = 10.0f;
    [SerializeField]
    [Tooltip("Sound to play during countdown (optional)")]
    private AudioClip countdownSound;
    [SerializeField]
    [Range(0.1f, 2.0f)]
    [Tooltip("Base interval between countdown sounds in seconds")]
    private float baseSoundInterval = 1.0f; // Base interval between sounds
    [SerializeField]
    [Range(0.1f, 5.0f)]
    [Tooltip("Multiplier for how much faster the sound gets near timer end")]
    private float maxSoundSpeedMultiplier = 3.0f; // How much faster the sound gets at the end

    [Header("MM Feedbacks")]
    [SerializeField] private MMF_Player tideRisingFeedbacks;
    [SerializeField] private MMF_Player tideFallingFeedbacks;
    [Header("Sand Wetness")]
    [SerializeField] private Material sandMaterial;
    [SerializeField] private float wetnessSmoothTimeRising = 1.0f; // Smoothing for tide height changes
    [SerializeField] private float wetnessSmoothTimeFalling = 1.0f; // Smoothing for tide height changes
    [SerializeField] private float tideHeightSpeedRising = 1.0f; // Speed multiplier for sand tide height when rising
    [SerializeField] private float tideHeightSpeedFalling = 2.0f; // Speed multiplier for sand tide height when falling
    [SerializeField] private float tideHeightOffset = 0.0f; // Offset to add to tide height in material
    [SerializeField] private bool debugSandWetness = false;
    
    private bool isTimerActive = false;
    private bool inputDisabled = false;
    private float currentTimer = 0f;    private Coroutine timerCoroutine;
    private Coroutine soundCoroutine;
    private bool initialTideState; // Store the starting tide state
    private float currentWetness = 0f;
    private float targetWetness = 0f;
    private float delayedTideHeight = 0f;
    private float targetDelayedHeight = 0f;
    private int tideHeightPropertyID;// Events for tide changes
    public static event Action<bool> OnTideChanged;
    public static event Action OnTideChangeStarted;
    public static event Action OnTideTriggerStarted;
    public static event Action OnTideChangeCompleted;
    public static event Action<float> OnTimerUpdate; // New event for timer updates (normalized 0-1)
    public static event Action OnTimerExpired;

    private void Awake()
    {
        // Initialize the InputAction
        tideAction = inputActions.FindAction("Tide");
        if (tideAction == null)
        {
            Debug.LogError("Tide action not found in InputActionAsset.");
            return;
        }

        tideAction.performed += OnTideInput;
    }    private void Start()
    {
        // Store the initial tide state for timer mode
        initialTideState = isLowTide;        // Cache shader property IDs for better performance
        tideHeightPropertyID = Shader.PropertyToID("_TideHeight");

        // Initialize sand material properties
        InitializeSandWetness();

        if (isLowTide)
        {
            transform.position = new Vector3(transform.position.x, lowTideHeight, transform.position.z);
        }
        else
        {
            transform.position = new Vector3(transform.position.x, highTideHeight, transform.position.z);
        }
    }

    private void OnDestroy()
    {
        // Properly unsubscribe from input action to prevent callbacks after destruction
        if (tideAction != null)
        {
            tideAction.performed -= OnTideInput;
        }
        // Stop any running coroutines
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
        }
        if (soundCoroutine != null)
        {
            StopCoroutine(soundCoroutine);
        }

        // Kill any running DOTween animations
        transform.DOKill();
    }

    private void OnTideInput(InputAction.CallbackContext ctx)
    {
        // Check if this object still exists before processing input
        if (this == null || gameObject == null)
            return;
            
        OnTide();
    }

    public void OnTide()
    {
        // Additional safety check
        if (this == null || gameObject == null)
            return;

        // In timer mode, ignore input if timer is active
        if (useTimerMode && inputDisabled)
        {
            return;
        }

        if (useTimerMode)
        {
            OnTideTriggerStarted?.Invoke();
            inputDisabled = true;
        }

        // Notify that tide change has started
        OnTideChangeStarted?.Invoke();

        // Kill any existing tween before starting a new one
        transform.DOKill();

        if (isLowTide)
        {
            isLowTide = false;

            if (tideRisingFeedbacks != null)
            {
                tideRisingFeedbacks.DurationMultiplier = tideChangeSpeed;
                tideRisingFeedbacks.PlayFeedbacks();
            }

            transform.DOMoveY(highTideHeight, tideChangeSpeed)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() =>
                {
                    // Check if object still exists before invoking events
                    if (this != null && gameObject != null)
                    {
                        OnTideChanged?.Invoke(isLowTide); // false = high tide
                        OnTideChangeCompleted?.Invoke();

                        // Start timer if in timer mode
                        if (useTimerMode)
                        {
                            StartTimer();
                        }
                    }
                });
        }
        else
        {
            isLowTide = true;

            if (tideFallingFeedbacks != null)
            {
                tideFallingFeedbacks.DurationMultiplier = tideChangeSpeed;
                tideFallingFeedbacks.PlayFeedbacks();
            }

            transform.DOMoveY(lowTideHeight, tideChangeSpeed)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() =>
                {
                    // Check if object still exists before invoking events
                    if (this != null && gameObject != null)
                    {
                        OnTideChanged?.Invoke(isLowTide); // true = low tide
                        OnTideChangeCompleted?.Invoke();

                        // Start timer if in timer mode
                        if (useTimerMode)
                        {
                            StartTimer();
                        }
                    }
                });
        }
    }

    // Property to get current tide state
    public bool IsLowTide => isLowTide;
    public float CurrentTideHeight => isLowTide ? lowTideHeight : highTideHeight;
    public bool IsTimerActive => isTimerActive;
    public float CurrentTimerProgress => useTimerMode && isTimerActive ? (timerDuration - currentTimer) / timerDuration : 0f;

    private void StartTimer()
    {
        if (!useTimerMode)
            return;

        isTimerActive = true;
        currentTimer = timerDuration;
        
        // Start timer countdown
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
        }
        timerCoroutine = StartCoroutine(TimerCountdown());
        
        // Start countdown sound
        if (countdownSound != null && soundCoroutine == null)
        {
            soundCoroutine = StartCoroutine(PlayCountdownSound());
        }
    }

    private void StopTimer()
    {
        isTimerActive = false;
        currentTimer = 0f;
        
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
        
        if (soundCoroutine != null)
        {
            StopCoroutine(soundCoroutine);
            soundCoroutine = null;
        }
    }

    private IEnumerator TimerCountdown()
    {
        while (currentTimer > 0f)
        {
            currentTimer -= Time.deltaTime;
            
            // Update timer progress (normalized 0-1, where 1 is time expired)
            float progress = (timerDuration - currentTimer) / timerDuration;
            OnTimerUpdate?.Invoke(progress);
            
            yield return null;
        }
        
        // Timer expired
        isTimerActive = false;
        OnTimerExpired?.Invoke();
        
        // Stop sound coroutine
        if (soundCoroutine != null)
        {
            StopCoroutine(soundCoroutine);
            soundCoroutine = null;
        }
        
        // Revert to initial tide state
        RevertToInitialTideState();
    }

    private IEnumerator PlayCountdownSound()
    {
        while (isTimerActive && currentTimer > 0f)
        {
            // Play sound using MMSoundManager
            if (countdownSound != null)
            {
                MMSoundManagerPlayOptions options = MMSoundManagerPlayOptions.Default;
                options.Volume = 0.7f;
                options.MmSoundManagerTrack = MMSoundManager.MMSoundManagerTracks.Sfx;
                MMSoundManager.Instance.PlaySound(countdownSound, options);
            }

            // Calculate interval based on remaining time (gets faster as time runs out)
            float timeProgress = (timerDuration - currentTimer) / timerDuration; // 0 to 1
            float speedMultiplier = Mathf.Lerp(1f, maxSoundSpeedMultiplier, timeProgress);
            float currentInterval = baseSoundInterval / speedMultiplier;

            yield return new WaitForSeconds(currentInterval);
        }
    }

    private void RevertToInitialTideState()
    {
        // Additional safety check
        if (this == null || gameObject == null)
            return;

        // Notify that tide change has started
        OnTideChangeStarted?.Invoke();

        // Kill any existing tween before starting a new one
        transform.DOKill();        // Set tide state back to initial
        isLowTide = initialTideState;
        float targetHeight = isLowTide ? lowTideHeight : highTideHeight;        // Handle sand wetness based on target state
        if (isLowTide)
        {            
            if (tideFallingFeedbacks != null)
            {
                tideFallingFeedbacks.DurationMultiplier = tideChangeSpeed;
                tideFallingFeedbacks.PlayFeedbacks();
            }
        }
        else
        {            
            if (tideRisingFeedbacks != null)
            {
                tideRisingFeedbacks.DurationMultiplier = tideChangeSpeed;
                tideRisingFeedbacks?.PlayFeedbacks();
            }
        }

        transform.DOMoveY(targetHeight, tideChangeSpeed)
            .SetEase(Ease.InOutQuad)
            .OnComplete(() => {
                inputDisabled = false;
                // Check if object still exists before invoking events
                if (this != null && gameObject != null)
                {
                    OnTideChanged?.Invoke(isLowTide);
                    OnTideChangeCompleted?.Invoke();
                }
            });    }

    #region Sand Wetness Control

    private void InitializeSandWetness()
    {
        if (sandMaterial == null)
        {
            Debug.LogWarning("[TideController] Sand material not assigned. Sand wetness effects will be disabled.");
            return;
        }

        // Set initial tide height based on current tide state
        float initialHeight = isLowTide ? lowTideHeight : highTideHeight;
        targetWetness = initialHeight;
        currentWetness = initialHeight;
        
        // Initialize delayed tide height
        targetDelayedHeight = initialHeight + tideHeightOffset;
        delayedTideHeight = targetDelayedHeight;        // Initialize material properties with offset
        sandMaterial.SetFloat(tideHeightPropertyID, delayedTideHeight);

        if (debugSandWetness)
        {
            Debug.Log($"[TideController] Sand wetness initialized - Height: {initialHeight}, Delayed Height: {delayedTideHeight}");
        }
    }
    private void UpdateSandWetness()
    {
        if (sandMaterial == null) return;

        // Get current tide height
        float currentTideHeight = transform.position.y;

        bool shouldRise = targetDelayedHeight < delayedTideHeight;

        // Determine wetness smooth time based on tide direction
        float wetnessSmoothTime = shouldRise ? wetnessSmoothTimeFalling : wetnessSmoothTimeRising;

        // Update delayed tide height target with offset
        targetDelayedHeight = currentTideHeight + tideHeightOffset;

        // Determine which delay and speed to use based on tide direction
        float currentSpeed = shouldRise ? tideHeightSpeedFalling : tideHeightSpeedRising;

        // Apply delay and speed to delayed tide height
        float delayedLerpSpeed = Time.deltaTime * currentSpeed / wetnessSmoothTime;
        delayedTideHeight = Mathf.Lerp(delayedTideHeight, targetDelayedHeight, delayedLerpSpeed);

        // Update tide height in material with delayed and offset value
        sandMaterial.SetFloat(tideHeightPropertyID, delayedTideHeight);

        if (debugSandWetness && Time.frameCount % 60 == 0) // Log every 60 frames
        {
            Debug.Log($"[TideController] Sand wetness update - Current: {currentWetness:F2}, Target Delayed: {targetDelayedHeight:F2}, Rising: {!isLowTide}, Should rise: {shouldRise}, Speed: {currentSpeed:F2}x");
        }
    }

    // Public methods for sand wetness control
    public void SetSandMaterial(Material material)
    {
        sandMaterial = material;
        if (material != null)
        {
            InitializeSandWetness();
        }
    }

    public float GetCurrentWetness()
    {
        return currentWetness;
    }

    public float GetDelayedTideHeight()
    {
        return delayedTideHeight;
    }

    public void SetTideHeightSpeed(float speed)
    {
        tideHeightSpeedRising = Mathf.Max(0.1f, speed);
        tideHeightSpeedFalling = Mathf.Max(0.1f, speed);
    }

    public void SetTideHeightSpeedRising(float speed)
    {
        tideHeightSpeedRising = Mathf.Max(0.1f, speed);
    }

    public void SetTideHeightSpeedFalling(float speed)
    {
        tideHeightSpeedFalling = Mathf.Max(0.1f, speed);
    }

    public void SetTideHeightOffset(float offset)
    {
        tideHeightOffset = offset;
    }

    #endregion

    // Public methods for external control
    public void SetTimerMode(bool enabled)
    {
        useTimerMode = enabled;
        if (!enabled)
        {
            StopTimer();
        }
    }

    public void SetTimerDuration(float duration)
    {
        timerDuration = Mathf.Max(1f, duration);
    }

    private void Update()
    {
        // Update sand wetness effects
        UpdateSandWetness();
    }
    // Debug and testing methods
    [ContextMenu("Reset Sand Wetness")]
    private void ResetSandWetness()
    {
        if (Application.isPlaying)
        {
            InitializeSandWetness();
            Debug.Log("Sand wetness reset to initial state");
        }
    }
    [ContextMenu("Log Sand Wetness Status")]
    private void LogSandWetnessStatus()
    {
        if (sandMaterial != null)
        {
            float tideHeight = sandMaterial.GetFloat(tideHeightPropertyID);
            float actualTideHeight = transform.position.y;
            bool isRising = actualTideHeight > delayedTideHeight;
            float currentSpeed = isRising ? tideHeightSpeedRising : tideHeightSpeedFalling;
            Debug.Log($"Sand Status - Material Tide Height: {tideHeight:F2}, Actual Tide Height: {actualTideHeight:F2}, Delayed Height: {delayedTideHeight:F2}, Target Delayed: {targetDelayedHeight:F2}, Current Wetness: {currentWetness:F2}, Rising: {isRising}, Speed: {currentSpeed:F2}x, Offset: {tideHeightOffset:F2}");
        }
        else
        {
            Debug.Log("Sand material is not assigned");
        }
    }
}
