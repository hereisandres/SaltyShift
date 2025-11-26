using UnityEngine;

public class Floater : MonoBehaviour
{
    [Header("Buoyancy Settings")]
    [SerializeField] private float buoyancyForce = 10f;
    [SerializeField] private float waterDrag = 0.99f;
    [SerializeField] private float waterAngularDrag = 0.5f;
    [SerializeField] private LayerMask waterLayer = 1 << 4; // Water layer
    
    [Header("Wave Settings")]
    [SerializeField] private float waveHeight = 0.5f;
    [SerializeField] private float waveSpeed = 1f;
    [SerializeField] private float waveFrequency = 1f;
    [SerializeField] private Vector2 waveDirection = new Vector2(1, 0);
    
    [Header("Float Points")]
    [SerializeField] private Transform[] floatPoints;
    
    private Rigidbody rb;
    private bool inWater = false;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Floater requires a Rigidbody component!");
        }
        
        // Disable collision with water layer
        DisableWaterCollision();
        
        // If no float points assigned, create one at the center
        if (floatPoints == null || floatPoints.Length == 0)
        {
            GameObject floatPoint = new GameObject("FloatPoint");
            floatPoint.transform.SetParent(transform);
            floatPoint.transform.localPosition = Vector3.zero;
            floatPoints = new Transform[] { floatPoint.transform };
        }
    }

    void OnEnable()
    {
        // Ensure collision is disabled when object is enabled
        DisableWaterCollision();
    }

    void FixedUpdate()
    {
        inWater = false;
        
        // Check each float point
        foreach (Transform floatPoint in floatPoints)
        {
            Vector3 worldPos = floatPoint.position;
            float waterLevel = GetWaterLevel(worldPos);
            
            // Check if this point is underwater
            if (worldPos.y < waterLevel)
            {
                inWater = true;
                
                // Calculate submersion depth
                float displacementMultiplier = Mathf.Clamp01(waterLevel - worldPos.y);
                
                // Apply buoyancy force
                Vector3 buoyancyVector = Vector3.up * buoyancyForce * displacementMultiplier;
                rb.AddForceAtPosition(buoyancyVector, worldPos);
            }
        }
        
        // Apply water drag when in water
        if (inWater)
        {
            rb.linearDamping = waterDrag;
            rb.angularDamping = waterAngularDrag;
        }
        else
        {
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
        }
    }
    
    private float GetWaterLevel(Vector3 position)
    {
        // Cast ray downward to find water surface
        RaycastHit hit;
        if (Physics.Raycast(position + Vector3.up * 10f, Vector3.down, out hit, 20f, waterLayer))
        {
            float baseWaterLevel = hit.point.y;
            
            // Add wave simulation
            float waveOffset = CalculateWaveHeight(position);
            return baseWaterLevel + waveOffset;
        }
        
        return 0f; // Default water level if no water found
    }
    
    private float CalculateWaveHeight(Vector3 position)
    {
        // Simple sine wave calculation
        float time = Time.time * waveSpeed;
        float x = position.x * waveDirection.x * waveFrequency;
        float z = position.z * waveDirection.y * waveFrequency;
        
        // Combine multiple wave frequencies for more realistic waves
        float wave1 = Mathf.Sin(time + x + z) * waveHeight;
        float wave2 = Mathf.Sin(time * 0.7f + x * 0.8f + z * 0.6f) * waveHeight * 0.5f;
        float wave3 = Mathf.Sin(time * 1.3f + x * 1.2f + z * 1.1f) * waveHeight * 0.3f;
        
        return wave1 + wave2 + wave3;
    }
    
    void OnDrawGizmosSelected()
    {
        // Draw float points for debugging
        if (floatPoints != null)
        {
            Gizmos.color = Color.blue;
            foreach (Transform floatPoint in floatPoints)
            {
                if (floatPoint != null)
                {
                    Gizmos.DrawWireSphere(floatPoint.position, 0.1f);
                }
            }
        }
    }

    private void DisableWaterCollision()
    {
        // Get all colliders on this object and its children
        Collider[] colliders = GetComponentsInChildren<Collider>();
        
        // Get the water layer number
        int waterLayerNumber = (int)Mathf.Log(waterLayer.value, 2);
        
        foreach (Collider col in colliders)
        {
            // Ignore collision between this collider and the water layer
            Physics.IgnoreLayerCollision(col.gameObject.layer, waterLayerNumber, true);
        }
    }
}
