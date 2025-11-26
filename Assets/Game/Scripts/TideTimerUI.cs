using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Example UI component to display the tide timer progress
/// Attach this to a UI GameObject with a Slider and optional Text component
/// </summary>
public class TideTimerUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Slider timerSlider;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject timerUI;
    
    [Header("Visual Settings")]
    [SerializeField] private Color normalColor = Color.green;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color dangerColor = Color.red;
    [SerializeField] private float warningThreshold = 0.5f; // 50% progress
    [SerializeField] private float dangerThreshold = 0.8f;  // 80% progress

    private void OnEnable()
    {
        // Subscribe to tide controller events
        TideController.OnTimerUpdate += UpdateTimerDisplay;
        TideController.OnTideChangeStarted += OnTideChangeStarted;
        TideController.OnTimerExpired += OnTimerExpired;
    }

    private void OnDisable()
    {
        // Unsubscribe from events
        TideController.OnTimerUpdate -= UpdateTimerDisplay;
        TideController.OnTideChangeStarted -= OnTideChangeStarted;
        TideController.OnTimerExpired -= OnTimerExpired;
    }

    private void Start()
    {
        // Initially hide timer UI
        if (timerUI != null)
        {
            timerUI.SetActive(false);
        }
    }    private void OnTideChangeStarted()
    {
        // Find tide controller to check if it's using timer mode
        TideController tideController = FindAnyObjectByType<TideController>();
        if (tideController != null && timerUI != null)
        {
            // Show timer UI only if timer mode is enabled and timer will be active
            timerUI.SetActive(tideController.IsTimerActive);
        }
    }

    private void UpdateTimerDisplay(float progress)
    {
        // Show timer UI when timer is active
        if (timerUI != null && !timerUI.activeInHierarchy)
        {
            timerUI.SetActive(true);
        }

        // Update slider
        if (timerSlider != null)
        {
            timerSlider.value = progress;
            
            // Update color based on progress
            Image fillImage = timerSlider.fillRect?.GetComponent<Image>();
            if (fillImage != null)
            {
                if (progress >= dangerThreshold)
                {
                    fillImage.color = dangerColor;
                }
                else if (progress >= warningThreshold)
                {
                    fillImage.color = warningColor;
                }
                else
                {
                    fillImage.color = normalColor;
                }
            }
        }

        // Update text
        if (timerText != null)
        {
            float remainingTime = (1f - progress) * GetTimerDuration();
            timerText.text = $"Time: {remainingTime:F1}s";
        }
    }

    private void OnTimerExpired()
    {
        // Hide timer UI when timer expires
        if (timerUI != null)
        {
            timerUI.SetActive(false);
        }
    }    private float GetTimerDuration()
    {
        // Helper method to get timer duration from TideController
        TideController tideController = FindAnyObjectByType<TideController>();
        return tideController != null ? 10f : 10f; // Default fallback
    }
}
