using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering.Universal;

/// <summary>
/// FootPrint decal that automatically fades out and destroys itself
/// Uses DOTween to animate the _Alpha material property
/// </summary>
public class FootPrintDecal : MonoBehaviour
{
    [SerializeField] private Material decalMaterial;

    [Header("Fade Settings")]
    [SerializeField]
    [Tooltip("Delay before fade animation starts")]
    [Range(0f, 10f)]
    private float startDelay = 1f;
    
    [SerializeField]
    [Tooltip("Duration of the fade animation")]
    [Range(0.1f, 10f)]
    private float fadeDuration = 2f;
    
    [SerializeField]
    [Tooltip("Ease type for fade animation")]
    private Ease fadeEase = Ease.OutQuad;
    
    private Material materialInstance;
    private Tween fadeTween;

    void Start()
    {
        InitializeDecal();
        StartFadeSequence();
    }

    void OnDestroy()
    {
        // Clean up tween if object is destroyed before animation completes
        if (fadeTween != null && fadeTween.IsActive())
        {
            fadeTween.Kill();
        }
        
        // Clean up material instance
        if (materialInstance != null)
        {
            DestroyImmediate(materialInstance);
        }
    }

    private void InitializeDecal()
    {
        // Create material instance to avoid affecting shared materials
        materialInstance = new Material(decalMaterial);
        GetComponent<DecalProjector>().material = materialInstance;
        
        // Ensure alpha starts at 1
        if (materialInstance.HasProperty("_Alpha"))
        {
            materialInstance.SetFloat("_Alpha", 1f);
        }
        else
        {
            Debug.LogWarning($"FootPrintDecal: Material doesn't have _Alpha property");
        }
    }

    private void StartFadeSequence()
    {
        // Create fade sequence with delay
        fadeTween = DOTween.Sequence()
            .AppendInterval(startDelay)
            .Append(CreateFadeTween())
            .OnComplete(OnFadeComplete);
    }

    private Tween CreateFadeTween()
    {
        // Animate _Alpha from 1 to 0
        return DOTween.To(
            getter: () => materialInstance.GetFloat("_Alpha"),
            setter: (alpha) => materialInstance.SetFloat("_Alpha", alpha),
            endValue: 0f,
            duration: fadeDuration
        ).SetEase(fadeEase);
    }

    private void OnFadeComplete()
    {
        // Destroy the GameObject when fade is complete
        Destroy(gameObject);
    }

    /// <summary>
    /// Public method to immediately destroy the decal (skip animation)
    /// </summary>
    public void DestroyImmediately()
    {
        if (fadeTween != null && fadeTween.IsActive())
        {
            fadeTween.Kill();
        }
        Destroy(gameObject);
    }

    /// <summary>
    /// Public method to pause/resume the fade animation
    /// </summary>
    public void SetPaused(bool paused)
    {
        if (fadeTween != null && fadeTween.IsActive())
        {
            if (paused)
                fadeTween.Pause();
            else
                fadeTween.Play();
        }
    }

    /// <summary>
    /// Set fade parameters at runtime (before Start is called)
    /// </summary>
    public void SetFadeParameters(float delay, float duration, Ease ease = Ease.OutQuad)
    {
        startDelay = delay;
        fadeDuration = duration;
        fadeEase = ease;
    }

    // Validation in inspector
    void OnValidate()
    {
        if (fadeDuration <= 0f)
            fadeDuration = 0.1f;
            
        if (startDelay < 0f)
            startDelay = 0f;
    }

    /// <summary>
    /// Static factory method to create a footprint decal
    /// </summary>
    public static FootPrintDecal CreateFootprint(GameObject prefab, Vector3 position, Quaternion rotation, float delay = 1f, float duration = 2f)
    {
        if (prefab == null)
        {
            Debug.LogError("FootPrintDecal.CreateFootprint: Prefab is null!");
            return null;
        }
        
        GameObject instance = Instantiate(prefab, position, rotation);
        FootPrintDecal decal = instance.GetComponent<FootPrintDecal>();
        
        if (decal == null)
        {
            decal = instance.AddComponent<FootPrintDecal>();
        }
        
        decal.SetFadeParameters(delay, duration);
        return decal;
    }
}
