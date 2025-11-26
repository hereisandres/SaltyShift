using UnityEngine;

public class CameraZoneTrigger : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    
    private CameraZoneTriggerManager manager;
    
    void Start()
    {
        // Find the manager in the scene - using new Unity 6 method
        manager = FindFirstObjectByType<CameraZoneTriggerManager>();
        if (manager == null)
        {
            Debug.LogError("CameraZoneTriggerManager not found in scene!");
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag) && manager != null)
        {
            manager.HandleZoneEntered(GetComponent<Collider>(), other);
        }
    }
    
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag) && manager != null)
        {
            manager.HandleZoneExited(GetComponent<Collider>(), other);
        }
    }
}
