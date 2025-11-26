using UnityEngine;
using System;

public class CollectibleManager : MonoBehaviour
{
    public static CollectibleManager Instance { get; private set; }
    
    [Header("Scoring")]
    [SerializeField] private int currentScore = 0;
    [SerializeField] private int totalCollectibles = 0;
    
    [Header("Star Rating Thresholds")]
    [SerializeField] private float oneStarThreshold = 0.3f;   // 30% collected
    [SerializeField] private float twoStarThreshold = 0.6f;   // 60% collected
    [SerializeField] private float threeStarThreshold = 0.9f; // 90% collected
    
    // Events
    public static event Action<int> OnScoreChanged;
    public static event Action<int> OnStarRatingCalculated;
    public static event Action<int, int> OnCollectibleUpdate; // current, total
    
    public int CurrentScore => currentScore;
    public int TotalCollectibles => totalCollectibles;
    public float CollectionPercentage => totalCollectibles > 0 ? (float)currentScore / totalCollectibles : 0f;
    
    void Awake()
    {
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
    {
        // Count total collectibles in the level
        CountTotalCollectibles();
        
        // Subscribe to game events
        GameManager.OnLevelStarted += ResetScore;
        GameManager.OnLevelCompleted += CalculateStarRating; // Calculate stars when level completes
    }
    
    void OnDestroy()
    {
        // Unsubscribe from events
        GameManager.OnLevelStarted -= ResetScore;
        GameManager.OnLevelCompleted -= CalculateStarRating;
    }
    
    public void CollectItem(int points)
    {
        currentScore += points;
        OnScoreChanged?.Invoke(currentScore);
        OnCollectibleUpdate?.Invoke(currentScore, totalCollectibles);
    }
    
    private void CountTotalCollectibles()
    {
        Collectible[] collectibles = FindObjectsByType<Collectible>(FindObjectsSortMode.None);
        totalCollectibles = collectibles.Length;
        OnCollectibleUpdate?.Invoke(currentScore, totalCollectibles);
    }
    
    private void ResetScore()
    {
        currentScore = 0;
        CountTotalCollectibles();
        OnScoreChanged?.Invoke(currentScore);
        OnCollectibleUpdate?.Invoke(currentScore, totalCollectibles);
    }
    
    private void CalculateStarRating()
    {
        int stars = GetStarRating();
        OnStarRatingCalculated?.Invoke(stars);
    }
    
    public int GetStarRating()
    {
        float percentage = CollectionPercentage;
        
        if (percentage >= threeStarThreshold)
            return 3;
        else if (percentage >= twoStarThreshold)
            return 2;
        else if (percentage >= oneStarThreshold)
            return 1;
        else
            return 0;
    }
}
