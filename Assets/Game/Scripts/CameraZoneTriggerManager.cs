using UnityEngine;
using Unity.Cinemachine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;

public class CameraZoneTriggerManager : MonoBehaviour
{
    [System.Serializable]
    public class CameraZone
    {
        [Header("Zone Settings")]
        public string zoneName;
        public Collider zoneTrigger;
        public CinemachineCamera virtualCamera;
        
        [Header("Camera Settings")]
        public int priority = 10;
        public float transitionTime = 1f;
        
        [Header("Zone Behavior")]
        public bool isDefaultZone = false;
        public bool allowReentry = true;
    }
    
    [Header("Camera Zones")]
    [SerializeField] private List<CameraZone> cameraZones = new List<CameraZone>();
    
    [Header("Default Settings")]
    [SerializeField] private CinemachineCamera defaultCamera;
    [SerializeField] private int defaultPriority = 5;
    [SerializeField] private int activePriority = 15;
    [SerializeField] private float defaultTransitionTime = 1f;
      // Events
    public static event Action<string> OnZoneEntered;
    public static event Action<string> OnZoneExited;
    public static event Action<CinemachineCamera> OnCameraChanged;
    
    private CameraZone currentZone;
    private Dictionary<Collider, CameraZone> zoneLookup;
    private CinemachineBrain cinemachineBrain;
    private Coroutine transitionCoroutine;
    private Coroutine exitDelayCoroutine;
    private float exitDelay = 0.1f; // Small delay to handle zone transition overlap
    private HashSet<CameraZone> activeZones = new HashSet<CameraZone>(); // Track all active zones
    
    void Awake()
    {
        // Find the CinemachineBrain component
        cinemachineBrain = Camera.main?.GetComponent<CinemachineBrain>();
        if (cinemachineBrain == null)
        {
            Debug.LogWarning("CinemachineBrain not found on main camera. Transition times may not work properly.");
        }
        
        // Build lookup dictionary for fast zone finding
        zoneLookup = new Dictionary<Collider, CameraZone>();
        
        foreach (var zone in cameraZones)
        {
            if (zone.zoneTrigger != null)
            {
                zoneLookup[zone.zoneTrigger] = zone;
                
                // Ensure zone trigger is set to IsTrigger
                if (!zone.zoneTrigger.isTrigger)
                {
                    Debug.LogWarning($"Zone trigger '{zone.zoneName}' is not set as trigger. Fixing automatically.");
                    zone.zoneTrigger.isTrigger = true;
                }
            }
        }
    }
    
    void Start()
    {
        // Initialize all cameras to low priority
        InitializeCameras();
        
        // Set default camera if specified
        if (defaultCamera != null)
        {
            ActivateCamera(defaultCamera, "Default", defaultTransitionTime);
        }
        else
        {
            // Find and activate default zone camera
            var defaultZone = cameraZones.Find(z => z.isDefaultZone);
            if (defaultZone != null)
            {
                ActivateZone(defaultZone);
            }
        }
    }
    
    private void InitializeCameras()
    {
        // Set all virtual cameras to default priority
        foreach (var zone in cameraZones)
        {
            if (zone.virtualCamera != null)
            {
                zone.virtualCamera.Priority = defaultPriority;
            }
        }
        
        if (defaultCamera != null)
        {
            defaultCamera.Priority = defaultPriority;
        }
    }    public void HandleZoneEntered(Collider triggerCollider, Collider playerCollider)
    {
        // Find which zone was entered
        CameraZone enteredZone = FindZoneByCollider(triggerCollider);
        if (enteredZone == null) 
        {
            Debug.LogWarning($"No zone found for trigger: {triggerCollider.name}");
            return;
        }
        
        // Add to active zones
        activeZones.Add(enteredZone);
        
        // Check if we can enter this zone
        if (!enteredZone.allowReentry && enteredZone == currentZone) return;
        
        // Cancel any pending exit delay since we're entering a new zone
        if (exitDelayCoroutine != null)
        {
            StopCoroutine(exitDelayCoroutine);
            exitDelayCoroutine = null;
        }
        
        // Activate the new zone with its specific transition time
        ActivateZone(enteredZone);
        
        // Fire events
        OnZoneEntered?.Invoke(enteredZone.zoneName);
    }
    public void HandleZoneExited(Collider triggerCollider, Collider playerCollider)
    {
        // Find which zone was exited
        CameraZone exitedZone = FindZoneByCollider(triggerCollider);
        if (exitedZone == null) return;

        // Remove from active zones
        activeZones.Remove(exitedZone);

        // Fire events
        OnZoneExited?.Invoke(exitedZone.zoneName);

        // Only process zone exit if this was the current active zone
        if (exitedZone != currentZone) return;

        // Start delayed return to default, but only if no other zones are active
        if (exitDelayCoroutine != null)
        {
            StopCoroutine(exitDelayCoroutine);
        }

        exitDelayCoroutine = StartCoroutine(DelayedReturnToDefault(exitedZone.transitionTime));
    }
    
    private CameraZone FindZoneByCollider(Collider triggerCollider)
    {
        if (zoneLookup.ContainsKey(triggerCollider))
        {
            return zoneLookup[triggerCollider];
        }
        
        foreach (var zone in cameraZones)
        {
            if (zone.zoneTrigger == triggerCollider)
            {
                return zone;
            }
        }
        
        return null;
    }
    
    private void ActivateZone(CameraZone zone)
    {
        if (zone?.virtualCamera == null) return;
        
        // Use the zone's specific transition time
        float transitionTime = zone.transitionTime;
        
        // Stop any ongoing transition
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        
        // Set the transition time on CinemachineBrain if available
        if (cinemachineBrain != null)
        {
            // Store original blend time to restore later
            var originalBlendTime = cinemachineBrain.DefaultBlend.Time;
            
            // Set custom transition time
            cinemachineBrain.DefaultBlend.Time = transitionTime;
            
            // Start coroutine to restore original blend time after transition
            transitionCoroutine = StartCoroutine(RestoreBlendTimeAfterDelay(originalBlendTime, transitionTime + 0.1f));
        }
        
        // Deactivate current zone camera
        if (currentZone?.virtualCamera != null)
        {
            currentZone.virtualCamera.Priority = defaultPriority;
        }
        
        // Activate new zone camera
        zone.virtualCamera.Priority = zone.priority > 0 ? zone.priority : activePriority;
        currentZone = zone;
        
        // Fire camera change event
        OnCameraChanged?.Invoke(zone.virtualCamera);
    }
    
    private void ActivateCamera(CinemachineCamera camera, string zoneName, float transitionTime)
    {
        if (camera == null) return;
        
        // Stop any ongoing transition
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        
        // Set the transition time on CinemachineBrain if available
        if (cinemachineBrain != null)
        {
            var originalBlendTime = cinemachineBrain.DefaultBlend.Time;
            cinemachineBrain.DefaultBlend.Time = transitionTime;
            transitionCoroutine = StartCoroutine(RestoreBlendTimeAfterDelay(originalBlendTime, transitionTime + 0.1f));
        }
        
        // Deactivate all zone cameras
        foreach (var zone in cameraZones)
        {
            if (zone.virtualCamera != null)
            {
                zone.virtualCamera.Priority = defaultPriority;
            }
        }
        
        // Activate specified camera
        camera.Priority = activePriority;
        currentZone = null;
        
        // Fire camera change event
        OnCameraChanged?.Invoke(camera);
    }
    
    private IEnumerator RestoreBlendTimeAfterDelay(float originalBlendTime, float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (cinemachineBrain != null)
        {
            cinemachineBrain.DefaultBlend.Time = originalBlendTime;
        }
        
        transitionCoroutine = null;
    }
    
    private void ReturnToDefault(float transitionTime = -1f)
    {
        // Use provided transition time, or fall back to default
        float actualTransitionTime = transitionTime > 0 ? transitionTime : defaultTransitionTime;
        
        if (defaultCamera != null)
        {
            ActivateCamera(defaultCamera, "Default", actualTransitionTime);
        }
        else
        {
            var defaultZone = cameraZones.Find(z => z.isDefaultZone);
            if (defaultZone != null)
            {
                // For default zone, use its own transition time or the provided one
                float zoneTransitionTime = transitionTime > 0 ? transitionTime : defaultZone.transitionTime;
                ActivateZoneWithCustomTransition(defaultZone, zoneTransitionTime);
            }
        }
    }

    private void ActivateZoneWithCustomTransition(CameraZone zone, float customTransitionTime)
    {
        if (zone?.virtualCamera == null) return;
        
        // Stop any ongoing transition
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        
        // Set the transition time on CinemachineBrain if available
        if (cinemachineBrain != null)
        {
            var originalBlendTime = cinemachineBrain.DefaultBlend.Time;
            cinemachineBrain.DefaultBlend.Time = customTransitionTime;
            transitionCoroutine = StartCoroutine(RestoreBlendTimeAfterDelay(originalBlendTime, customTransitionTime + 0.1f));
        }
        
        // Deactivate current zone camera
        if (currentZone?.virtualCamera != null)
        {
            currentZone.virtualCamera.Priority = defaultPriority;
        }
        
        // Activate new zone camera
        zone.virtualCamera.Priority = zone.priority > 0 ? zone.priority : activePriority;
        currentZone = zone;
        
        // Fire camera change event
        OnCameraChanged?.Invoke(zone.virtualCamera);
    }
    
    // Public methods for manual camera control
    public void SwitchToZone(string zoneName)
    {
        var zone = cameraZones.Find(z => z.zoneName == zoneName);
        if (zone != null)
        {
            ActivateZone(zone);
        }
        else
        {
            Debug.LogWarning($"Zone '{zoneName}' not found!");
        }
    }
    
    public void SwitchToDefaultCamera()
    {
        ReturnToDefault(); // Uses default transition time
    }
    
    public string GetCurrentZoneName()
    {
        return currentZone?.zoneName ?? "Default";
    }
    
    public CinemachineCamera GetCurrentCamera()
    {
        return currentZone?.virtualCamera ?? defaultCamera;
    }
      void OnDestroy()
    {
        // Clean up coroutines
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        
        if (exitDelayCoroutine != null)
        {
            StopCoroutine(exitDelayCoroutine);
        }
    }
    
    [ContextMenu("List All Zones")]
    private void ListAllZones()
    {
        Debug.Log($"Total zones: {cameraZones.Count}");
        foreach (var zone in cameraZones)
        {
            Debug.Log($"Zone: {zone.zoneName}, Camera: {zone.virtualCamera?.name}, Trigger: {zone.zoneTrigger?.name}, Transition: {zone.transitionTime}s");
        }
    }
    
    void OnDrawGizmosSelected()
    {
        foreach (var zone in cameraZones)
        {
            if (zone.zoneTrigger != null)
            {
                Gizmos.color = zone.isDefaultZone ? Color.green : Color.cyan;
                Gizmos.matrix = zone.zoneTrigger.transform.localToWorldMatrix;
                
                if (zone.zoneTrigger is BoxCollider box)
                {
                    Gizmos.DrawWireCube(Vector3.zero, box.size);
                }
                else if (zone.zoneTrigger is SphereCollider sphere)
                {
                    Gizmos.DrawWireSphere(Vector3.zero, sphere.radius);
                }
            }
        }
    }    private IEnumerator DelayedReturnToDefault(float transitionTime)
    {
        // Wait for a small delay to handle zone transition overlaps
        yield return new WaitForSeconds(exitDelay);
        
        // Only return to default if no zones are currently active
        if (activeZones.Count == 0)
        {
            ReturnToDefault(transitionTime);
        }
        else
        {
            // If there are still active zones, switch to the highest priority one
            var highestPriorityZone = activeZones.OrderByDescending(z => z.priority).First();
            if (highestPriorityZone != currentZone)
            {
                ActivateZone(highestPriorityZone);
            }
        }
        
        exitDelayCoroutine = null;
    }
}
