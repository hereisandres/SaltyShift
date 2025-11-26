using UnityEngine;
using System.Collections;
using MoreMountains.Tools;

/// <summary>
/// Ambient sound player that randomly plays audio clips from an array
/// Uses FEEL's MMSoundManager for proper audio management
/// </summary>
public class AmbientSounds : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] 
    [Tooltip("Array of ambient sound clips to play randomly")]
    private AudioClip[] ambientClips;
    
    [SerializeField]
    [Tooltip("Minimum delay between ambient sounds")]
    [Range(1f, 30f)]
    private float minDelay = 5f;
    
    [SerializeField]
    [Tooltip("Maximum delay between ambient sounds")]
    [Range(1f, 60f)]
    private float maxDelay = 15f;
    
    [SerializeField]
    [Tooltip("Volume range for ambient sounds")]
    [Range(0f, 1f)]
    private float minVolume = 0.3f;
    
    [SerializeField]
    [Range(0f, 1f)]
    private float maxVolume = 0.7f;
    
    [SerializeField]
    [Tooltip("Pitch variation for more natural sound")]
    [Range(0.5f, 2f)]
    private float minPitch = 0.9f;
    
    [SerializeField]
    [Range(0.5f, 2f)]
    private float maxPitch = 1.1f;
    
    [Header("Playback Control")]
    [SerializeField]
    [Tooltip("Start playing ambient sounds automatically")]
    private bool autoStart = true;
    
    [SerializeField]
    [Tooltip("Continue playing even when game is paused")]
    private bool playWhenPaused = false;
    
    [SerializeField]
    [Tooltip("Audio track to use (from MMSoundManager)")]
    private MMSoundManager.MMSoundManagerTracks audioTrack = MMSoundManager.MMSoundManagerTracks.Sfx;
    
    [Header("Spatial Audio (Optional)")]
    [SerializeField]
    [Tooltip("Enable 3D spatial audio")]
    private bool use3DAudio = false;
    
    [SerializeField]
    [Range(0f, 1f)]
    [Tooltip("Spatial blend (0 = 2D, 1 = 3D)")]
    private float spatialBlend = 0f;
    
    private Coroutine ambientCoroutine;
    private bool isPlaying = false;

    void Start()
    {
        if (autoStart)
        {
            StartAmbientSounds();
        }
    }

    void OnDestroy()
    {
        StopAmbientSounds();
    }

    /// <summary>
    /// Start playing ambient sounds
    /// </summary>
    public void StartAmbientSounds()
    {
        if (ambientClips == null || ambientClips.Length == 0)
        {
            return;
        }

        if (isPlaying)
        {
            return;
        }

        isPlaying = true;
        ambientCoroutine = StartCoroutine(PlayAmbientLoop());
    }

    /// <summary>
    /// Stop playing ambient sounds
    /// </summary>
    public void StopAmbientSounds()
    {
        if (ambientCoroutine != null)
        {
            StopCoroutine(ambientCoroutine);
            ambientCoroutine = null;
        }
        isPlaying = false;
    }

    /// <summary>
    /// Toggle ambient sounds on/off
    /// </summary>
    public void ToggleAmbientSounds()
    {
        if (isPlaying)
        {
            StopAmbientSounds();
        }
        else
        {
            StartAmbientSounds();
        }
    }

    private IEnumerator PlayAmbientLoop()
    {
        while (isPlaying)
        {
            // Wait for random delay
            float delay = Random.Range(minDelay, maxDelay);
            
            if (playWhenPaused)
            {
                yield return new WaitForSecondsRealtime(delay);
            }
            else
            {
                yield return new WaitForSeconds(delay);
            }

            // Check if we're still supposed to be playing
            if (!isPlaying) break;

            // Play random ambient sound
            PlayRandomAmbientSound();
        }
    }

    private void PlayRandomAmbientSound()
    {
        if (ambientClips == null || ambientClips.Length == 0)
            return;

        // Select random clip
        AudioClip clipToPlay = ambientClips[Random.Range(0, ambientClips.Length)];
        
        if (clipToPlay == null)
        {
            return;
        }

        // Generate random audio parameters
        float volume = Random.Range(minVolume, maxVolume);
        float pitch = Random.Range(minPitch, maxPitch);

        // Create play options for MMSoundManager
        MMSoundManagerPlayOptions options = MMSoundManagerPlayOptions.Default;
        options.Volume = volume;
        options.Pitch = pitch;
        options.MmSoundManagerTrack = audioTrack;
        options.SpatialBlend = use3DAudio ? spatialBlend : 0f;
        
        if (use3DAudio)
        {
            options.Location = transform.position;
        }

        // Play the sound using MMSoundManager
        AudioSource playedSource = MMSoundManager.Instance.PlaySound(clipToPlay, options);
    }

    /// <summary>
    /// Play a specific ambient sound immediately (for testing)
    /// </summary>
    [ContextMenu("Play Random Sound Now")]
    public void PlayRandomSoundNow()
    {
        PlayRandomAmbientSound();
    }

    /// <summary>
    /// Validate settings in inspector
    /// </summary>
    void OnValidate()
    {
        // Ensure max values are greater than min values
        if (maxDelay < minDelay)
            maxDelay = minDelay + 1f;
            
        if (maxVolume < minVolume)
            maxVolume = minVolume;
            
        if (maxPitch < minPitch)
            maxPitch = minPitch;
    }

    // Public properties for external access
    public bool IsPlaying => isPlaying;
    public int ClipCount => ambientClips?.Length ?? 0;
    public float NextSoundDelay => Random.Range(minDelay, maxDelay);
}
