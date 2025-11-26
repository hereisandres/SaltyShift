using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using System.Collections;

public class LevelCompleteUI : MonoBehaviour
{
    [Header("UI Document")]
    [SerializeField] private UIDocument uiDocument;
    
    [Header("Collectibles Display")]
    [SerializeField] private float collectiblesCountDuration = 1.0f;
    [SerializeField] private bool animateCollectiblesCount = true;

    [Header("Star Rating")]
    [SerializeField] private float starAnimationDelay = 0.5f;
    [SerializeField] private string filledStarClass = "star-filled";
    [SerializeField] private string emptyStarClass = "star-empty";
    [SerializeField] private string starAnimatingClass = "star-animating";

    [Header("Animation")]
    [SerializeField] private float starScaleAnimation = 1.2f;
    [SerializeField] private float starAnimationDuration = 0.3f;

    [Header("Scene Management")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";
    [SerializeField] private string nextLevelSceneName = "";

    [Header("Responsive Design")]
    [SerializeField] private float smallScreenThreshold = 800f; // Screen width threshold
    [SerializeField] private bool enableResponsiveDesign = true;

    // UI Elements
    private VisualElement rootElement;
    private VisualElement levelCompletePanel;
    private Button retryButton;
    private Button levelSelectButton;
    private Button nextButton;
    private Label scoreLabel;
    private VisualElement[] starElements;

    // Animation data
    private int currentStarRating = 0;
    private int currentCollectibles = 0;
    private int totalCollectibles = 0;
    private Coroutine starAnimationCoroutine;
    private Coroutine collectiblesCountCoroutine;

    void Start()
    {
        InitializeUI();
        SubscribeToEvents();
        InitializeStars();
        InitializeCollectiblesDisplay();
        UpdateResponsiveDesign();
        EnsureTransitionManager();
    }

    void Update()
    {
        // Check for screen size changes and update responsive design
        if (enableResponsiveDesign && Time.unscaledTime % 0.5f < Time.unscaledDeltaTime)
        {
            UpdateResponsiveDesign();
        }
    }

    void OnDestroy()
    {
        UnsubscribeFromEvents();
        CleanupAnimations();
    }

    private void InitializeUI()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        if (uiDocument == null)
        {
            Debug.LogError("[LevelCompleteUI] No UIDocument found!");
            enabled = false;
            return;
        }

        rootElement = uiDocument.rootVisualElement;

        // Find UI elements
        levelCompletePanel = rootElement.Q<VisualElement>("LevelCompletePanel");
        retryButton = rootElement.Q<Button>("RetryButton");
        levelSelectButton = rootElement.Q<Button>("LevelSelectButton");
        nextButton = rootElement.Q<Button>("NextButton");
        scoreLabel = rootElement.Q<Label>("ScoreLabel");

        // Find star elements
        starElements = new VisualElement[3];
        starElements[0] = rootElement.Q<VisualElement>("Star1");
        starElements[1] = rootElement.Q<VisualElement>("Star2");
        starElements[2] = rootElement.Q<VisualElement>("Star3");

        // Validate required elements
        ValidateUIElements();

        // Setup button callbacks
        SetupButtonCallbacks();

        // Initially hide the panel
        if (levelCompletePanel != null)
        {
            levelCompletePanel.style.display = DisplayStyle.None;
        }
    }

    private void ValidateUIElements()
    {
        if (levelCompletePanel == null)
            Debug.LogError("[LevelCompleteUI] LevelCompletePanel not found in UI Document!");

        if (scoreLabel == null)
            Debug.LogError("[LevelCompleteUI] ScoreLabel not found in UI Document!");

        for (int i = 0; i < starElements.Length; i++)
        {
            if (starElements[i] == null)
                Debug.LogError($"[LevelCompleteUI] Star{i + 1} not found in UI Document!");
        }
    }

    private void SetupButtonCallbacks()
    {
        retryButton?.RegisterCallback<ClickEvent>(evt => RetryLevel());
        levelSelectButton?.RegisterCallback<ClickEvent>(evt => GoToLevelSelect());
        nextButton?.RegisterCallback<ClickEvent>(evt => LoadNextLevel());
    }

    private void SubscribeToEvents()
    {
        GameManager.OnLevelCompleted += ShowLevelComplete;
        CollectibleManager.OnStarRatingCalculated += SetStarRating;
        CollectibleManager.OnScoreChanged += UpdateCollectiblesDisplay;
    }

    private void UnsubscribeFromEvents()
    {
        GameManager.OnLevelCompleted -= ShowLevelComplete;
        CollectibleManager.OnStarRatingCalculated -= SetStarRating;
        CollectibleManager.OnScoreChanged -= UpdateCollectiblesDisplay;
    }

    private void CleanupAnimations()
    {
        if (starAnimationCoroutine != null)
        {
            StopCoroutine(starAnimationCoroutine);
            starAnimationCoroutine = null;
        }

        if (collectiblesCountCoroutine != null)
        {
            StopCoroutine(collectiblesCountCoroutine);
            collectiblesCountCoroutine = null;
        }
    }

    private void InitializeStars()
    {
        for (int i = 0; i < starElements.Length; i++)
        {
            if (starElements[i] != null)
            {
                starElements[i].RemoveFromClassList(filledStarClass);
                starElements[i].RemoveFromClassList(starAnimatingClass);
                starElements[i].AddToClassList(emptyStarClass);
                
                // Reset any inline styles
                starElements[i].style.scale = StyleKeyword.Initial;
                starElements[i].style.opacity = 1f;
            }
        }
    }

    private void InitializeCollectiblesDisplay()
    {
        if (scoreLabel != null)
        {
            // Get values from CollectibleManager
            if (CollectibleManager.Instance != null)
            {
                currentCollectibles = CollectibleManager.Instance.CurrentScore;
                totalCollectibles = CollectibleManager.Instance.TotalCollectibles;
                
                // FIXED: Don't show current score during initialization
                // Always start at 0 for animation, but only during level complete screen
                UpdateCollectiblesText(currentCollectibles, totalCollectibles);
            }
            else
            {
                scoreLabel.text = "0 / 0";
            }
        }
    }

    private void UpdateCollectiblesDisplay(int newScore)
    {
        currentCollectibles = newScore;
        
        if (CollectibleManager.Instance != null)
        {
            totalCollectibles = CollectibleManager.Instance.TotalCollectibles;
        }
        
        // FIXED: Only update immediately if panel is not visible
        // When panel is showing, let the animation handle the display
        if (levelCompletePanel != null && levelCompletePanel.style.display == DisplayStyle.None)
        {
            UpdateCollectiblesText(currentCollectibles, totalCollectibles);
        }
        // If panel is visible, don't update immediately - let animation handle it
    }

    private void UpdateCollectiblesText(int collected, int total)
    {
        if (scoreLabel != null)
        {
            scoreLabel.text = $"{collected} / {total}";
        }
    }

    private void ShowLevelComplete()
    {
        if (levelCompletePanel != null)
        {
            // FIXED: Set score to 0 just before showing the panel for animation
            if (animateCollectiblesCount)
            {
                UpdateCollectiblesText(0, totalCollectibles);
            }
            
            levelCompletePanel.style.display = DisplayStyle.Flex;
            
            // Start with invisible
            levelCompletePanel.AddToClassList("fade-in-start");
            
            // Force a layout update
            levelCompletePanel.MarkDirtyRepaint();
            
            // Then fade in
            levelCompletePanel.schedule.Execute(() =>
            {
                levelCompletePanel.RemoveFromClassList("fade-in-start");
                levelCompletePanel.AddToClassList("fade-in");
            }).ExecuteLater(10);
            
            StartCoroutine(ShowLevelCompleteSequence());
        }

        Debug.Log("Level Complete UI shown!");
    }

    private IEnumerator ShowLevelCompleteSequence()
    {
        // Wait for panel fade-in
        yield return new WaitForSeconds(0.5f);
        
        // FIXED: Ensure we start from 0 for animation
        if (animateCollectiblesCount)
        {
            UpdateCollectiblesText(0, totalCollectibles);
            collectiblesCountCoroutine = StartCoroutine(AnimateCollectiblesCount());
            yield return collectiblesCountCoroutine;
        }
        else
        {
            UpdateCollectiblesText(currentCollectibles, totalCollectibles);
        }
        
        // Wait a bit then start star animation
        yield return new WaitForSeconds(0.3f);
        
        // Start star animation
        starAnimationCoroutine = StartCoroutine(AnimateStars());
    }

    private IEnumerator AnimateCollectiblesCount()
    {
        if (scoreLabel == null) yield break;

        float elapsed = 0f;
        int startValue = 0;

        while (elapsed < collectiblesCountDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / collectiblesCountDuration;
            
            // Use easing function
            float easedProgress = EaseOutQuad(progress);
            int currentValue = Mathf.RoundToInt(Mathf.Lerp(startValue, currentCollectibles, easedProgress));
            
            UpdateCollectiblesText(currentValue, totalCollectibles);
            yield return null;
        }

        UpdateCollectiblesText(currentCollectibles, totalCollectibles);
    }

    private IEnumerator AnimateStars()
    {
        // Initial delay
        yield return new WaitForSeconds(0.2f);

        for (int i = 0; i < currentStarRating; i++)
        {
            if (i < starElements.Length && starElements[i] != null)
            {
                yield return StartCoroutine(AnimateSingleStar(starElements[i]));
                
                // Delay before next star (except for the last one)
                if (i < currentStarRating - 1)
                {
                    yield return new WaitForSeconds(starAnimationDelay);
                }
            }
        }

        Debug.Log($"Star animation completed! {currentStarRating} stars awarded.");
    }

    private IEnumerator AnimateSingleStar(VisualElement star)
    {
        // Change to filled state
        star.RemoveFromClassList(emptyStarClass);
        star.AddToClassList(filledStarClass);
        star.AddToClassList(starAnimatingClass);

        // Scale up animation
        float elapsed = 0f;
        float halfDuration = starAnimationDuration / 2f;
        Vector3 originalScale = Vector3.one;
        Vector3 targetScale = Vector3.one * starScaleAnimation;

        // Scale up
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / halfDuration;
            
            // Use bounce easing for scale up
            float easedProgress = EaseOutBounce(progress);
            float currentScale = Mathf.Lerp(1f, starScaleAnimation, easedProgress);
            
            star.style.scale = new Scale(Vector3.one * currentScale);
            yield return null;
        }

        star.style.scale = new Scale(targetScale);

        // Scale down
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / halfDuration;
            
            // Use quad easing for scale down
            float easedProgress = EaseOutQuad(progress);
            float currentScale = Mathf.Lerp(starScaleAnimation, 1f, easedProgress);
            
            star.style.scale = new Scale(Vector3.one * currentScale);
            yield return null;
        }

        star.style.scale = new Scale(originalScale);
        star.RemoveFromClassList(starAnimatingClass);
    }

    // Easing functions
    private float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    private float EaseOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;

        if (t < 1f / d1)
        {
            return n1 * t * t;
        }
        else if (t < 2f / d1)
        {
            return n1 * (t -= 1.5f / d1) * t + 0.75f;
        }
        else if (t < 2.5f / d1)
        {
            return n1 * (t -= 2.25f / d1) * t + 0.9375f;
        }
        else
        {
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
        }
    }

    private void SetStarRating(int starRating)
    {
        currentStarRating = Mathf.Clamp(starRating, 0, starElements.Length);
    }

    private void RetryLevel()
    {
        CleanupAnimations();
        SceneTransitionManager.Instance.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void GoToLevelSelect()
    {
        CleanupAnimations();

        if (!string.IsNullOrEmpty(levelSelectSceneName))
        {
            SceneTransitionManager.Instance.LoadScene(levelSelectSceneName);
        }
        else
        {
            Debug.LogWarning("[LevelCompleteUI] Level select scene name not specified!");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void LoadNextLevel()
    {
        CleanupAnimations();

        if (!string.IsNullOrEmpty(nextLevelSceneName))
        {
            SceneTransitionManager.Instance.LoadScene(nextLevelSceneName);
        }
        else
        {
            int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
            int nextSceneIndex = currentSceneIndex + 1;
            
            if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneTransitionManager.Instance.LoadScene(nextSceneIndex);
            }
            else
            {
                Debug.Log("[LevelCompleteUI] No more levels! Going to level select.");
                GoToLevelSelect();
            }
        }
    }

    // Public method to manually show level complete (for testing)
    [ContextMenu("Test Level Complete")]
    public void TestLevelComplete()
    {
        // Set test values
        currentCollectibles = 2;
        totalCollectibles = 3;
        
        ShowLevelComplete();
        SetStarRating(3); // Test with 3 stars
    }

    // Public methods for external control
    public void SetCollectiblesCount(int collected, int total)
    {
        currentCollectibles = collected;
        totalCollectibles = total;
        UpdateCollectiblesText(collected, total);
    }

    public void ForceShowPanel()
    {
        if (levelCompletePanel != null)
        {
            levelCompletePanel.style.display = DisplayStyle.Flex;
            levelCompletePanel.style.opacity = 1f;
        }
    }

    public void ForceHidePanel()
    {
        if (levelCompletePanel != null)
        {
            levelCompletePanel.style.display = DisplayStyle.None;
        }
    }

    private void UpdateResponsiveDesign()
    {
        if (!enableResponsiveDesign) return;

        float screenWidth = Screen.width;
        float screenHeight = Screen.height;
        
        // Determine if we're on a small screen
        bool isSmallScreen = screenWidth < smallScreenThreshold || screenHeight < 600f;
        
        if (levelCompletePanel != null)
        {
            // Toggle small screen classes
            if (isSmallScreen)
            {
                levelCompletePanel.AddToClassList("PopupPanel--small");
            }
            else
            {
                levelCompletePanel.RemoveFromClassList("PopupPanel--small");
            }
        }
        
        // Update title
        var titleElement = rootElement.Q<Label>("Title");
        if (titleElement != null)
        {
            if (isSmallScreen)
            {
                titleElement.AddToClassList("PopupTitle--small");
            }
            else
            {
                titleElement.RemoveFromClassList("PopupTitle--small");
            }
        }
        
        // Update score label
        if (scoreLabel != null)
        {
            if (isSmallScreen)
            {
                scoreLabel.AddToClassList("ScoreLabel--small");
            }
            else
            {
                scoreLabel.RemoveFromClassList("ScoreLabel--small");
            }
        }
        
        // Update buttons
        var buttons = new[] { retryButton, levelSelectButton, nextButton };
        foreach (var button in buttons)
        {
            if (button != null)
            {
                if (isSmallScreen)
                {
                    button.AddToClassList("PopupButton--small");
                }
                else
                {
                    button.RemoveFromClassList("PopupButton--small");
                }
            }
        }
        
        // Update stars
        for (int i = 0; i < starElements.Length; i++)
        {
            if (starElements[i] != null)
            {
                if (isSmallScreen)
                {
                    starElements[i].AddToClassList("StarContainer--small");
                }
                else
                {
                    starElements[i].RemoveFromClassList("StarContainer--small");
                }
            }
        }
    }

    private void EnsureTransitionManager()
    {
        if (SceneTransitionManager.Instance == null)
        {
            GameObject go = new GameObject("SceneTransitionManager");
            go.AddComponent<SceneTransitionManager>();
        }
        
        // Setup with current panel settings if available
        if (uiDocument != null && uiDocument.panelSettings != null)
        {
            SceneTransitionManager.Instance.Setup(uiDocument.panelSettings);
        }
    }
}
