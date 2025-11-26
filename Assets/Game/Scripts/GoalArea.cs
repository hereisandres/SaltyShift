using UnityEngine;

public class GoalArea : MonoBehaviour
{
    [Header("Goal Settings")]
    [SerializeField] private bool requireAllCollectibles = true;
    [SerializeField] private GameObject goalEffect;
    [SerializeField] private AudioClip goalSound;
    
    private AudioSource audioSource;
    private bool goalActivated = false;
    
    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        
        // Make sure this GameObject has the "Finish" tag
        if (!gameObject.CompareTag("Finish"))
        {
            Debug.LogWarning("GoalArea should have 'Finish' tag!");
        }
        
        // Subscribe to level events
        GameManager.OnLevelStarted += ResetGoal;
    }
    
    void OnDestroy()
    {
        GameManager.OnLevelStarted -= ResetGoal;
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if player entered the goal area
        if (other.CompareTag("Player") && !goalActivated)
        {
            // Check if all collectibles are required
            if (requireAllCollectibles && !AllCollectiblesCollected())
            {
                Debug.Log("Collect all items before reaching the goal!");
                return;
            }
            
            ActivateGoal();
        }
    }
    
    private void ActivateGoal()
    {
        goalActivated = true;
        
        // Play goal effects
        if (goalEffect != null)
        {
            goalEffect.SetActive(true);
        }
        
        if (audioSource != null && goalSound != null)
        {
            audioSource.PlayOneShot(goalSound);
        }
        
        // Complete the level
        GameManager.Instance.CompleteLevel();
        
        Debug.Log("Goal reached! Level completed!");
    }
    
    private bool AllCollectiblesCollected()
    {
        if (CollectibleManager.Instance == null)
            return true; // If no collectible manager, don't require collectibles
            
        return CollectibleManager.Instance.CurrentScore >= CollectibleManager.Instance.TotalCollectibles;
    }
    
    private void ResetGoal()
    {
        goalActivated = false;
        
        if (goalEffect != null)
        {
            goalEffect.SetActive(false);
        }
    }
    
    void OnDrawGizmosSelected()
    {
        // Draw goal area in scene view
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        
        Collider col = GetComponent<Collider>();
        if (col is BoxCollider boxCol)
        {
            Gizmos.DrawWireCube(Vector3.zero, boxCol.size);
        }
        else if (col is SphereCollider sphereCol)
        {
            Gizmos.DrawWireSphere(Vector3.zero, sphereCol.radius);
        }
    }
}
