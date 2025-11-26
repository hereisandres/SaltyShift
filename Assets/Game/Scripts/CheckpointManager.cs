using UnityEngine;
using System.Collections.Generic;

public class CheckpointManager : MonoBehaviour
{
    [Header("Checkpoint Settings")]
    [SerializeField] private List<Transform> checkpoints = new List<Transform>();
    [SerializeField] private bool autoFindCheckpoints = true;
    [SerializeField] private string checkpointTag = "Checkpoint";
    
    private void Start()
    {
        if (autoFindCheckpoints)
        {
            FindAllCheckpoints();
        }
    }
    
    private void FindAllCheckpoints()
    {
        GameObject[] checkpointObjects = GameObject.FindGameObjectsWithTag(checkpointTag);
        checkpoints.Clear();
        
        foreach (GameObject checkpoint in checkpointObjects)
        {
            checkpoints.Add(checkpoint.transform);
        }
    }
    
    public Vector3 GetClosestCheckpoint(Vector3 playerPosition)
    {
        if (checkpoints.Count == 0)
        {
            return Vector3.zero;
        }
        
        Transform closestCheckpoint = checkpoints[0];
        float closestDistance = Vector3.Distance(playerPosition, closestCheckpoint.position);
        
        for (int i = 1; i < checkpoints.Count; i++)
        {
            float distance = Vector3.Distance(playerPosition, checkpoints[i].position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestCheckpoint = checkpoints[i];
            }
        }
        
        return closestCheckpoint.position;
    }
    
    public void AddCheckpoint(Transform checkpoint)
    {
        if (!checkpoints.Contains(checkpoint))
        {
            checkpoints.Add(checkpoint);
        }
    }
    
    public void RemoveCheckpoint(Transform checkpoint)
    {
        checkpoints.Remove(checkpoint);
    }
}
