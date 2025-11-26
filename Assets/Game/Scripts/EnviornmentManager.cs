using UnityEngine;

public class EnviornmentManager : MonoBehaviour
{
    [SerializeField]
    private float dayNightCycleSpeed = 1.0f;
    private Material skyboxMaterial;

    void Start()
    {
        skyboxMaterial = RenderSettings.skybox;
    }

    void Update()
    {
        // update skybox color based on time of day
        if (skyboxMaterial.HasProperty("_CubemapTransition"))
        {
            float timeOfDay = Time.time / 24f * dayNightCycleSpeed;
            // 0 if is day, 1 if is night
            float dayNightFactor = Mathf.PingPong(timeOfDay, 1f);
            skyboxMaterial.SetFloat("_CubemapTransition", dayNightFactor);
        }
    }
}
