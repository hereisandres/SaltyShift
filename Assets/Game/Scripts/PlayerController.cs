using UnityEngine;
using UnityEngine.InputSystem;
using MoreMountains.Feedbacks;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private float speed = 5.0f;
    [SerializeField]
    private float rotationSpeed = 100.0f; // Degrees per second
    [SerializeField]
    private float jumpForce = 5.0f;
    
    [Header("Anti-Flip Settings")]
    [SerializeField] private float uprightForce = 3000f;
    [SerializeField] private float uprightDamping = 50f;
    [SerializeField] private float maxSlopeAngle = 45f; // Maximum slope angle to align with
    
    [Header("Control State")]
    [SerializeField] private bool controlsEnabled = true;
    [SerializeField] private bool mobileControlsEnabled = false;

    [Header("Movement Restrictions")]
    [SerializeField] private LayerMask offBoundsLayer = 1 << 6;
    [SerializeField] private LayerMask sandLayer = 1 << 6;

    [SerializeField] private float boundaryCheckDistance = 1.0f;
    [SerializeField] private bool debugBoundaryCheck = false;

    [SerializeField] private bool canJump = true;

    [Header("MM Feedbacks")]
    [SerializeField] private MMF_Player jumpFeedbacks;
    [SerializeField] private MMF_Player jumpFeedbacksSand;
    [SerializeField] private MMF_Player landingFeedbacks;
    [SerializeField] private MMF_Player landingFeedbacksSand;
    [SerializeField] private MMF_Player movementFeedbacks;
    [SerializeField] private MMF_Player splashFeedbacks;
    [SerializeField] private MMF_Player respawnFeedbacks;

    [Header("Footstep Sounds")]
    [SerializeField] private AudioClip[] footstepSounds;
    [SerializeField] private float footstepInterval = 0.5f; // Time between footsteps
    [SerializeField] private float footstepVolumeMin = 0.7f;
    [SerializeField] private float footstepVolumeMax = 1.0f;
    [SerializeField] private float footstepPitchMin = 0.9f;
    [SerializeField] private float footstepPitchMax = 1.1f;    private Rigidbody rb;

    [Header("Controls")]
    [SerializeField] private GameObject mobileControls;

    private Vector2 moveInput;
    private Animator animator;
    private bool wasGroundedLastFrame = true;
    private AudioSource audioSource;
    private float footstepTimer;
    private int lastFootstepIndex = -1;

    private bool isInvulnerable = false;

    private void Awake()
    {
        rb = GetComponentInChildren<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Rigidbody component not found on PlayerController.");
        }

        animator = GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogWarning("Animator component not found on PlayerController.");
        }

        // Get or add AudioSource component
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f; // 3D sound
        }

        // Subscribe to game manager events
        GameManager.OnPlayerControlsToggled += SetControlsEnabled;
    }

    void OnEnable()
    {
        TideController.OnTideTriggerStarted += HandleTideTriggerStart;
        TideController.OnTideChangeCompleted += HandleTideTriggerEnd;
        CollectibleManager.OnScoreChanged += HandleScoreChanged;
        GameManager.OnPlayerRespawned += HandlePlayerRespawn;
    }

    void OnDisable()
    {
        TideController.OnTideTriggerStarted -= HandleTideTriggerStart;
        TideController.OnTideChangeCompleted -= HandleTideTriggerEnd;
        CollectibleManager.OnScoreChanged -= HandleScoreChanged;
        GameManager.OnPlayerRespawned -= HandlePlayerRespawn;
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        GameManager.OnPlayerControlsToggled -= SetControlsEnabled;
    }

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;
        mobileControls.SetActive(mobileControlsEnabled && enabled);
        
        if (!enabled)
        {
            // Stop all movement when disabled
            moveInput = Vector2.zero;

            // Update animator to stop movement animations
            UpdateAnimator();
        }
    }

    private void FixedUpdate()
    {
        // Only process movement if controls are enabled
        if (!controlsEnabled)
        {
            // Still run anti-flip logic even when controls disabled
            PreventFlipping();
            UpdateAnimator();
            return;
        }

        // Handle forward/backward movement (vertical input) with boundary check
        Vector3 movement = transform.forward * moveInput.y;
        Vector3 newPosition = transform.position + movement * speed * Time.fixedDeltaTime;        // Check if new position would be on OffBounds layer
        if (!WouldEnterOffBounds(newPosition))
        {
            rb.MovePosition(newPosition);
           // Only play movement feedback when actually moving
           if (moveInput.y != 0)
           {
               movementFeedbacks?.PlayFeedbacks();
           }
           
           // Handle footstep sounds
           HandleFootsteps();
        }
        else if (debugBoundaryCheck)
        {
            Debug.Log("Movement blocked - would enter OffBounds area");
        }

        // Handle rotation (horizontal input)
        if (moveInput.x != 0)
        {
            float rotation = moveInput.x * rotationSpeed * Time.fixedDeltaTime;
            transform.Rotate(0, rotation, 0);
        }

        // Prevent flipping and align with ground
        PreventFlipping();

        // Update animator with movement speed
        UpdateAnimator();

        // Landing
        bool isCurrentlyGrounded = IsGrounded();

        if (!wasGroundedLastFrame && isCurrentlyGrounded)
        {
            landingFeedbacks?.PlayFeedbacks();

            if (IsOnSandLayer())
            {
                landingFeedbacksSand?.PlayFeedbacks();
            }
        }

        wasGroundedLastFrame = isCurrentlyGrounded;
    }

    private bool WouldEnterOffBounds(Vector3 newPosition)
    {
        // Get current position for comparison
        Vector3 currentPosition = transform.position;
        
        // Check if the new position would put player on OffBounds surface
        Vector3 rayOrigin = newPosition + Vector3.up * 0.1f;
        
        // Cast ray down to see what surface we'd be on at the new position
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit newHit, boundaryCheckDistance, offBoundsLayer))
        {
            // Also check current position
            Vector3 currentRayOrigin = currentPosition + Vector3.up * 0.1f;
            bool currentlyOnOffBounds = Physics.Raycast(currentRayOrigin, Vector3.down, out RaycastHit currentHit, boundaryCheckDistance, offBoundsLayer);
            
            // If we're already on off-bounds, allow movement away from it
            if (currentlyOnOffBounds)
            {
                // Calculate if we're moving away from the off-bounds area
                Vector3 movementDirection = (newPosition - currentPosition).normalized;
                Vector3 offBoundsCenter = currentHit.collider.bounds.center;
                Vector3 awayFromOffBounds = (currentPosition - offBoundsCenter).normalized;
                
                // Allow movement if it's generally away from the off-bounds center
                float dot = Vector3.Dot(movementDirection, awayFromOffBounds);
                if (dot > 0.1f) // Small threshold to allow some sideways movement
                {
                    if (debugBoundaryCheck)
                    {
                        Debug.Log("Allowing movement away from OffBounds area");
                    }
                    return false; // Allow the movement
                }
            }
            
            if (debugBoundaryCheck)
            {
                Debug.Log($"Would hit OffBounds object: {newHit.collider.name}");
            }
            return true;
        }
        
        // Also check if we're overlapping with any OffBounds colliders
        Collider playerCollider = GetComponent<Collider>();
        if (playerCollider == null)
        {
            playerCollider = GetComponentInChildren<Collider>();
        }
        
        if (playerCollider != null)
        {
            // Check for overlap at new position
            Bounds checkBounds = new Bounds(newPosition, playerCollider.bounds.size);
            Collider[] offBoundsColliders = Physics.OverlapBox(
                checkBounds.center, 
                checkBounds.extents, 
                transform.rotation, 
                offBoundsLayer
            );
            
            if (offBoundsColliders.Length > 0)
            {
                // Check if we're currently overlapping too
                Bounds currentBounds = new Bounds(currentPosition, playerCollider.bounds.size);
                Collider[] currentOffBoundsColliders = Physics.OverlapBox(
                    currentBounds.center,
                    currentBounds.extents,
                    transform.rotation,
                    offBoundsLayer
                );
                
                // If we're already overlapping, allow movement that reduces overlap
                if (currentOffBoundsColliders.Length > 0)
                {
                    // Calculate distance to nearest off-bounds collider for both positions
                    float currentMinDistance = float.MaxValue;
                    float newMinDistance = float.MaxValue;
                    
                    foreach (var collider in currentOffBoundsColliders)
                    {
                        float currentDist = Vector3.Distance(currentPosition, collider.ClosestPoint(currentPosition));
                        currentMinDistance = Mathf.Min(currentMinDistance, currentDist);
                    }
                    
                    foreach (var collider in offBoundsColliders)
                    {
                        float newDist = Vector3.Distance(newPosition, collider.ClosestPoint(newPosition));
                        newMinDistance = Mathf.Min(newMinDistance, newDist);
                    }
                    
                    // Allow movement if it increases distance from off-bounds
                    if (newMinDistance >= currentMinDistance)
                    {
                        if (debugBoundaryCheck)
                        {
                            Debug.Log("Allowing movement that increases distance from OffBounds");
                        }
                        return false;
                    }
                }
                
                if (debugBoundaryCheck)
                {
                    Debug.Log($"Would overlap with OffBounds collider: {offBoundsColliders[0].name}");
                }
                return true;
            }
        }
        
        return false;
    }

    // Alternative simpler approach - add this method as a replacement if the above is too complex
    private bool WouldEnterOffBoundsSimple(Vector3 newPosition)
    {
        Vector3 currentPosition = transform.position;
        Vector3 movementDirection = (newPosition - currentPosition).normalized;
        
        // Cast a ray in the movement direction to see if we'd hit off-bounds
        float movementDistance = Vector3.Distance(currentPosition, newPosition);
        
        if (Physics.Raycast(currentPosition, movementDirection, out RaycastHit hit, movementDistance + 0.1f, offBoundsLayer))
        {
            // Check if we're already touching/very close to off-bounds
            if (Physics.CheckSphere(currentPosition, 0.2f, offBoundsLayer))
            {
                // If we're already touching off-bounds, check if movement is away from it
                Vector3 toOffBounds = (hit.point - currentPosition).normalized;
                float dot = Vector3.Dot(movementDirection, toOffBounds);
                
                // Allow movement if it's not directly toward the off-bounds (dot < 0.5)
                return dot > 0.5f;
            }
            
            return true; // Block movement toward off-bounds
        }
        
        return false; // No off-bounds detected, allow movement
    }

    public void PlayerDrowned()
    {
        splashFeedbacks?.PlayFeedbacks();
        animator?.SetTrigger("Dead");
    }

    // Debug method to test boundary detection
    [ContextMenu("Test OffBounds Detection")]
    private void TestOffBoundsDetection()
    {
        Debug.Log("=== OffBounds Detection Test ===");
        Debug.Log($"Player position: {transform.position}");
        Debug.Log($"OffBounds layer mask: {offBoundsLayer.value}");
        Debug.Log($"Boundary check distance: {boundaryCheckDistance}");
        
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        
        // Test current position
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, boundaryCheckDistance))
        {
            Debug.Log($"Standing on: {hit.collider.name} (layer {hit.collider.gameObject.layer})");
            bool isOffBounds = (offBoundsLayer.value & (1 << hit.collider.gameObject.layer)) != 0;
            Debug.Log($"Is OffBounds: {isOffBounds}");
        }
        
        // Test forward movement
        Vector3 forwardPos = transform.position + transform.forward * 0.5f;
        Debug.Log($"Would enter OffBounds if moving forward: {WouldEnterOffBounds(forwardPos)}");
    }

    // Enhanced debug visualization
    void OnDrawGizmosSelected()
    {
        if (debugBoundaryCheck)
        {
            // Draw boundary check ray
            Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
            Gizmos.color = Color.red;
            Gizmos.DrawRay(rayOrigin, Vector3.down * boundaryCheckDistance);
            
            // Show movement preview for boundary check
            if (Application.isPlaying && moveInput.magnitude > 0)
            {
                Vector3 movement = transform.forward * moveInput.y * speed * 0.1f;
                Vector3 targetPos = transform.position + movement;
                
                bool wouldEnterOffBounds = WouldEnterOffBounds(targetPos);
                Gizmos.color = wouldEnterOffBounds ? Color.red : Color.green;
                Gizmos.DrawWireCube(targetPos, Vector3.one * 0.3f);
                Gizmos.DrawLine(transform.position, targetPos);
                
                // Draw the boundary check at target position
                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(targetPos + Vector3.up * 0.1f, Vector3.down * boundaryCheckDistance);
            }
            
            // Show player bounds
            Collider playerCollider = GetComponent<Collider>();
            if (playerCollider == null)
            {
                playerCollider = GetComponentInChildren<Collider>();
            }
            
            if (playerCollider != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(playerCollider.bounds.center, playerCollider.bounds.size);
            }
        }
    }

    private void PreventFlipping()
    {
        // Cast ray downward to find ground
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out hit, 2f))
        {
            // Calculate desired rotation based on ground normal
            Vector3 groundNormal = hit.normal;
            
            // Check if slope is within acceptable range
            float slopeAngle = Vector3.Angle(Vector3.up, groundNormal);
            
            if (slopeAngle <= maxSlopeAngle)
            {
                // Align with ground but keep Y rotation intact
                Vector3 currentEuler = transform.eulerAngles;
                
                // Calculate target rotation that aligns with ground
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(forward, groundNormal);
                
                // Preserve Y rotation (turning)
                Vector3 targetEuler = targetRotation.eulerAngles;
                targetEuler.y = currentEuler.y;
                targetRotation = Quaternion.Euler(targetEuler);
                
                // Apply corrective torque
                Vector3 torque = Vector3.Cross(transform.up, groundNormal);
                rb.AddTorque(torque * uprightForce * Time.fixedDeltaTime);
            }
            else
            {
                // Slope too steep, force upright
                ForceUpright();
            }
        }
        else
        {
            // No ground detected, force upright
            ForceUpright();
        }
        
        // Apply damping to reduce excessive rotation
        rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, uprightDamping * Time.fixedDeltaTime);
    }
    
    private void ForceUpright()
    {
        // Force the crab to stay upright when not on valid ground
        Vector3 torque = Vector3.Cross(transform.up, Vector3.up);
        rb.AddTorque(torque * uprightForce * Time.fixedDeltaTime);
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;
        
        // Calculate current movement speed (0-1 normalized)
        float currentSpeed = Mathf.Abs(moveInput.y);
        
        // Set the Speed parameter in the animator
        animator.SetFloat("Speed", currentSpeed);
        
        // Update grounded state for animator
        bool isGrounded = IsGrounded();
        animator.SetBool("IsGrounded", isGrounded);
    }

    // Input System callback methods - add control checks
    public void OnMove(InputValue inputValue)
    {
        if (!controlsEnabled) 
        {
            moveInput = Vector2.zero;
            return;
        }
        
        moveInput = inputValue.Get<Vector2>();
    }

    public void OnJump(InputValue inputValue)
    {
        if (!controlsEnabled || !canJump) return;

        if (inputValue.isPressed && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

            // Trigger jump animation
            if (animator != null)
            {
                animator.SetTrigger("Jump");
            }

            // Play jump feedbacks
            jumpFeedbacks?.PlayFeedbacks();

            if (IsOnSandLayer())
            {
                jumpFeedbacksSand?.PlayFeedbacks();
            }
        }
    }
    
    public void OnTapOn(InputValue inputValue)
    {
        if (!controlsEnabled) return;
        mobileControlsEnabled = true;
        mobileControls.SetActive(true);
    }

    public void OnTapOff(InputValue inputValue)
    {
        mobileControlsEnabled = false;
        mobileControls.SetActive(false);
    }

    private bool IsOnSandLayer()
    {
        // Cast ray downward to check what surface we're on
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        float rayLength = 0.1f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayLength))
        {
            // Check if the hit collider is on the sand layer
            int hitLayer = hit.collider.gameObject.layer;
            bool isOnSand = (sandLayer.value & (1 << hitLayer)) != 0;

            if (debugBoundaryCheck)
            {
                Debug.Log($"Ground check - Hit: {hit.collider.name}, Layer: {hitLayer}, Is Sand: {isOnSand}");
            }

            return isOnSand;
        }

        return false; // No ground detected
    }

    public void HandleTideTriggerStart()
    {
        animator?.SetTrigger("Tide");
        animator?.SetBool("Hurry", true);
    }

    public void HandleTideTriggerEnd()
    {
        animator?.SetBool("Hurry", false);
    }

    public void HandleScoreChanged(int score)
    {
        animator?.SetTrigger("Happy");
    }

    public void HandlePlayerRespawn()
    {
        animator?.SetTrigger("Respawn");
        respawnFeedbacks?.PlayFeedbacks();
    }

    private bool IsGrounded()
    {
        // Use a more conservative approach focused on the player's actual position
        float rayLength = 0.3f;

        // Primary check: Cast from the center of the player (most reliable)
        Vector3 centerOrigin = transform.position + Vector3.up * 0.1f;
        if (Physics.Raycast(centerOrigin, Vector3.down, rayLength))
        {
            return true;
        }

        // Secondary check: Cast from slightly inward positions to avoid edge issues
        float inwardOffset = 0.05f; // Smaller offset, staying closer to center
        Vector3[] rayOrigins = new Vector3[]
        {
            transform.position + Vector3.forward * inwardOffset + Vector3.up * 0.1f,
            transform.position + Vector3.back * inwardOffset + Vector3.up * 0.1f,
            transform.position + Vector3.left * inwardOffset + Vector3.up * 0.1f,
            transform.position + Vector3.right * inwardOffset + Vector3.up * 0.1f
        };

        foreach (var origin in rayOrigins)
        {
            if (Physics.Raycast(origin, Vector3.down, rayLength))
            {
                return true;
            }
        }

        return false;
    }

    // Public getter for control state
    public bool AreControlsEnabled => controlsEnabled;

    // Add this to PlayerController.cs
    public void TriggerWinAnimation()
    {
        if (animator != null)
        {
            animator.SetBool("Won", true);
            Debug.Log("Player win animation triggered");
        }
        else
        {
            Debug.LogWarning("Animator not found for win animation");
        }
    }

    private void HandleFootsteps()
    {
        // Only play footsteps if moving and grounded
        if (moveInput.y != 0 && IsGrounded())
        {
            footstepTimer += Time.fixedDeltaTime;
            
            if (footstepTimer >= footstepInterval)
            {
                PlayFootstepSound();
                footstepTimer = 0f;
            }
        }
        else
        {
            // Reset timer when not moving
            footstepTimer = 0f;
        }
    }

    private void PlayFootstepSound()
    {
        if (footstepSounds == null || footstepSounds.Length == 0 || audioSource == null)
            return;

        // Select a random footstep sound, avoiding the last one played
        int soundIndex;
        if (footstepSounds.Length == 1)
        {
            soundIndex = 0;
        }
        else
        {
            do
            {
                soundIndex = Random.Range(0, footstepSounds.Length);
            }
            while (soundIndex == lastFootstepIndex);
        }

        lastFootstepIndex = soundIndex;
        AudioClip selectedClip = footstepSounds[soundIndex];

        if (selectedClip != null)
        {
            // Randomize volume and pitch for variation
            audioSource.volume = Random.Range(footstepVolumeMin, footstepVolumeMax);
            audioSource.pitch = Random.Range(footstepPitchMin, footstepPitchMax);
            audioSource.PlayOneShot(selectedClip);
        }
    }

    public void SetInvulnerable(bool invulnerable, float duration = 0f)
    {
        isInvulnerable = invulnerable;
        
        if (invulnerable && duration > 0f)
        {
            StartCoroutine(RemoveInvulnerabilityAfterDelay(duration));
        }
    }

    private IEnumerator RemoveInvulnerabilityAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        isInvulnerable = false;
    }

    public bool IsInvulnerable => isInvulnerable;
}