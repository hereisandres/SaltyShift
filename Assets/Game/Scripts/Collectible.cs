using UnityEngine;
using System.Collections;
using MoreMountains.Feedbacks;

public class Collectible : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int pointValue = 1;
    
    [Header("FEEL Feedbacks")]
    [SerializeField] private MMF_Player idleFeedbacks;
    [SerializeField] private MMF_Player collectFeedbacks;
    [SerializeField] private MMF_Player destructionFeedbacks;
    
    private bool isCollected = false;
    private Vector3 startPosition;
    
    void Start()
    {
        // Store starting position
        startPosition = transform.position;
        
        // Setup FEEL callbacks
        if (collectFeedbacks != null)
        {
            collectFeedbacks.Events.OnComplete.AddListener(OnCollectFeedbacksComplete);
        }
        
        if (destructionFeedbacks != null)
        {
            destructionFeedbacks.Events.OnComplete.AddListener(OnDestructionFeedbacksComplete);
        }
        
        // Start idle feedbacks (floating, glowing, animation, sound, etc.)
        if (idleFeedbacks != null)
        {
            idleFeedbacks.PlayFeedbacks();
        }
        
        // Subscribe to game events
        GameManager.OnLevelStarted += ResetCollectible;
    }
    
    void OnDestroy()
    {
        // Clean up FEEL callbacks
        if (collectFeedbacks != null)
        {
            collectFeedbacks.Events.OnComplete.RemoveListener(OnCollectFeedbacksComplete);
        }
        
        if (destructionFeedbacks != null)
        {
            destructionFeedbacks.Events.OnComplete.RemoveListener(OnDestructionFeedbacksComplete);
        }
        
        // Unsubscribe from events
        GameManager.OnLevelStarted -= ResetCollectible;
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if player collected this item
        if (other.CompareTag("Player") && !isCollected)
        {
            CollectItem();
        }
    }
    
    private void CollectItem()
    {
        if (isCollected) return;
        
        isCollected = true;
        
        // Stop idle feedbacks
        if (idleFeedbacks != null)
        {
            idleFeedbacks.StopFeedbacks();
        }
        
        // Play collect feedbacks (scale, screen shake, particles, sound, animation, etc.)
        if (collectFeedbacks != null)
        {
            collectFeedbacks.PlayFeedbacks();
            // OnCollectFeedbacksComplete will be called when done
        }
        else
        {
            // Fallback if no collect feedbacks
            OnCollectFeedbacksComplete();
        }
        
        // Add to score
        CollectibleManager.Instance.CollectItem(pointValue);
    }
    
    private void OnCollectFeedbacksComplete()
    {
        // Called when collect feedbacks finish
        if (destructionFeedbacks != null)
        {
            destructionFeedbacks.PlayFeedbacks();
            // OnDestructionFeedbacksComplete will be called when done
        }
        else
        {
            // No destruction feedbacks, destroy immediately
            Destroy(gameObject);
        }
    }
    
    private void OnDestructionFeedbacksComplete()
    {
        // Called when destruction feedbacks finish
        Destroy(gameObject);
    }
    
    private void ResetCollectible()
    {
        isCollected = false;
        transform.position = startPosition;
        
        // Restart idle feedbacks
        if (idleFeedbacks != null)
        {
            idleFeedbacks.PlayFeedbacks();
        }
    }
    
    // Optional: Add magnetism effect when player is nearby
    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player") && !isCollected)
        {
            // Simple magnetism effect
            Vector3 direction = (other.transform.position - transform.position).normalized;
            transform.position += direction * 2f * Time.deltaTime;
        }
    }
}
