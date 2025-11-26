using UnityEngine;
using System.Collections;
using DG.Tweening;
using UnityEngine.Audio;

public class TideTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float countdownTime = 5f;
    [SerializeField] private bool oneTimeUse = false;
    
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip tickSound;
    [SerializeField] private float minTickInterval = 0.1f; // Fastest tick rate
    [SerializeField] private float maxTickInterval = 1f;   // Slowest tick rate
    [SerializeField] private AnimationCurve tickSpeedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Header("Visual States")]
    [SerializeField] private GameObject idleVisuals;
    [SerializeField] private GameObject activeVisuals;
    [SerializeField] private Transform visualContainer; // Parent object for visual effects
    
    [Header("Visual Effects")]
    [SerializeField] private float pulseScale = 1.2f;
    [SerializeField] private float pulseDuration = 0.5f;
    [SerializeField] private Color activeColor = Color.red;
    [SerializeField] private Color idleColor = Color.blue;
    [SerializeField] private Renderer[] coloredRenderers; // Renderers to change color
    
    [Header("Particle Effects (Optional)")]
    [SerializeField] private ParticleSystem activationParticles;
    [SerializeField] private ParticleSystem countdownParticles;
    
    // Private variables
    private TideController tideController;
    private bool isActive = false;
    private bool hasBeenUsed = false;
    private bool originalTideState;
    private Coroutine countdownCoroutine;
    private Coroutine tickCoroutine;
    private Collider triggerCollider;
    
    // Visual tweens
    private Sequence pulseSequence;
    private Tween colorTween;
    
    void Awake()
    {
        // Find TideController in scene
        tideController = FindFirstObjectByType<TideController>();
        if (tideController == null)
        {
            Debug.LogError("TideController not found in scene!");
        }
        
        // Get trigger collider
        triggerCollider = GetComponent<Collider>();
        if (triggerCollider == null || !triggerCollider.isTrigger)
        {
            Debug.LogError("TideTrigger requires a Collider component set as trigger!");
        }
        
        // Setup audio source if not assigned
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        // Configure audio source
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D sound
    }
    
    void Start()
    {
        // Initialize visual state
        SetVisualState(false);
        
        // Store original tide state
        if (tideController != null)
        {
            originalTideState = tideController.IsLowTide;
        }
    }
    
    void OnDestroy()
    {
        // Clean up tweens
        pulseSequence?.Kill();
        colorTween?.Kill();
        
        // Stop coroutines
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
        }
        if (tickCoroutine != null)
        {
            StopCoroutine(tickCoroutine);
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if player entered and trigger is available
        if (!other.CompareTag(playerTag) || isActive || (oneTimeUse && hasBeenUsed) || tideController == null)
            return;
        
        Debug.Log($"Player activated tide trigger: {gameObject.name}");
        
        // Activate trigger
        ActivateTrigger();
    }
    
    private void ActivateTrigger()
    {
        isActive = true;
        hasBeenUsed = true;
        
        // Store current tide state before toggling
        originalTideState = tideController.IsLowTide;
        
        // Toggle tide state
        tideController.GetComponent<TideController>().OnTide();
        
        // Start visual effects
        SetVisualState(true);
        
        // Play activation particles
        if (activationParticles != null)
        {
            activationParticles.Play();
        }
        
        // Start countdown and ticking
        countdownCoroutine = StartCoroutine(CountdownCoroutine());
        tickCoroutine = StartCoroutine(TickingCoroutine());
        
        Debug.Log($"Tide trigger activated! Countdown started: {countdownTime} seconds");
    }
    
    private IEnumerator CountdownCoroutine()
    {
        float timeRemaining = countdownTime;
        
        // Start countdown particles
        if (countdownParticles != null)
        {
            countdownParticles.Play();
        }
        
        while (timeRemaining > 0f)
        {
            yield return null;
            timeRemaining -= Time.deltaTime;
            
            // Update visual intensity based on time remaining
            float normalizedTime = 1f - (timeRemaining / countdownTime);
            UpdateCountdownVisuals(normalizedTime);
        }
        
        // Time's up - reset everything
        ResetTrigger();
    }
    
    private IEnumerator TickingCoroutine()
    {
        float timeElapsed = 0f;
        
        while (timeElapsed < countdownTime)
        {
            // Calculate current tick interval based on time remaining
            float normalizedTime = timeElapsed / countdownTime;
            float curveValue = tickSpeedCurve.Evaluate(normalizedTime);
            float currentTickInterval = Mathf.Lerp(maxTickInterval, minTickInterval, curveValue);
            
            // Play tick sound
            if (tickSound != null && audioSource != null)
            {
                audioSource.pitch = Mathf.Lerp(0.8f, 2f, normalizedTime); // Pitch increases with urgency
                audioSource.PlayOneShot(tickSound);
            }
            
            // Wait for next tick
            yield return new WaitForSeconds(currentTickInterval);
            timeElapsed += currentTickInterval;
        }
    }
    
    private void UpdateCountdownVisuals(float normalizedTime)
    {
        // Increase pulse frequency as time runs out
        float pulseSpeed = Mathf.Lerp(1f, 3f, normalizedTime);
        
        // Update pulse animation if active visuals exist
        if (activeVisuals != null && activeVisuals.activeInHierarchy)
        {
            // Kill existing pulse and start new one with updated speed
            pulseSequence?.Kill();
            pulseSequence = DOTween.Sequence()
                .Append(activeVisuals.transform.DOScale(pulseScale, pulseDuration / pulseSpeed))
                .Append(activeVisuals.transform.DOScale(1f, pulseDuration / pulseSpeed))
                .SetLoops(-1);
        }
        
        // Update color intensity
        Color currentColor = Color.Lerp(activeColor, Color.white, normalizedTime);
        SetRenderersColor(currentColor);
        
        // Update particle emission rate
        if (countdownParticles != null)
        {
            var emission = countdownParticles.emission;
            emission.rateOverTime = Mathf.Lerp(10f, 50f, normalizedTime);
        }
    }
    
    private void ResetTrigger()
    {
        Debug.Log($"Tide trigger timeout! Resetting to original state: {originalTideState}");
        
        // Stop all coroutines
        if (tickCoroutine != null)
        {
            StopCoroutine(tickCoroutine);
            tickCoroutine = null;
        }
        
        // Reset tide to original state
        if (tideController != null && tideController.IsLowTide != originalTideState)
        {
            // Call OnTide directly to reset
            tideController.GetComponent<TideController>().OnTide();
        }
        
        // Reset visual state
        SetVisualState(false);
        
        // Stop particles
        if (countdownParticles != null)
        {
            countdownParticles.Stop();
        }
        
        // Reset for potential reuse (if not one-time use)
        if (!oneTimeUse)
        {
            StartCoroutine(ResetAfterDelay(2f)); // Small delay before reactivation
        }
        
        isActive = false;
    }
    
    private IEnumerator ResetAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (!oneTimeUse)
        {
            hasBeenUsed = false;
            Debug.Log($"Tide trigger {gameObject.name} ready for reuse");
        }
    }
    
    private void SetVisualState(bool active)
    {
        // Kill existing visual tweens
        pulseSequence?.Kill();
        colorTween?.Kill();
        
        // Switch visual objects
        if (idleVisuals != null)
        {
            idleVisuals.SetActive(!active);
        }
        
        if (activeVisuals != null)
        {
            activeVisuals.SetActive(active);
        }
        
        // Animate visual container scale
        if (visualContainer != null)
        {
            float targetScale = active ? 1.1f : 1f;
            visualContainer.DOScale(targetScale, 0.3f).SetEase(Ease.OutBack);
        }
        
        // Set renderer colors
        Color targetColor = active ? activeColor : idleColor;
        SetRenderersColor(targetColor);
        
        // Start pulsing animation if active
        if (active && activeVisuals != null)
        {
            pulseSequence = DOTween.Sequence()
                .Append(activeVisuals.transform.DOScale(pulseScale, pulseDuration))
                .Append(activeVisuals.transform.DOScale(1f, pulseDuration))
                .SetLoops(-1);
        }
    }
    
    private void SetRenderersColor(Color color)
    {
        colorTween?.Kill();
        
        if (coloredRenderers != null && coloredRenderers.Length > 0)
        {
            // Animate color change
            colorTween = DOTween.To(
                () => coloredRenderers[0].material.color,
                (c) => {
                    foreach (var renderer in coloredRenderers)
                    {
                        if (renderer != null)
                        {
                            renderer.material.color = c;
                        }
                    }
                },
                color,
                0.3f
            );
        }
    }
    
    // Public methods for external control
    public void ForceActivate()
    {
        if (!isActive && (!oneTimeUse || !hasBeenUsed))
        {
            ActivateTrigger();
        }
    }
    
    public void ForceReset()
    {
        if (isActive)
        {
            ResetTrigger();
        }
    }
    
    // Public properties
    public bool IsActive => isActive;
    public bool HasBeenUsed => hasBeenUsed;
    public float TimeRemaining => countdownCoroutine != null ? countdownTime : 0f;
    
    // Debug visualization
    void OnDrawGizmosSelected()
    {
        if (triggerCollider != null)
        {
            Gizmos.color = isActive ? Color.red : Color.blue;
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (triggerCollider is BoxCollider box)
            {
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (triggerCollider is SphereCollider sphere)
            {
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }
        }
    }
}
