using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Transition Settings")]
    [SerializeField] private float transitionDuration = 1.0f;
    [SerializeField] private Color waveColor = new Color(0.0f, 0.5f, 1.0f); // Ocean blue
    [SerializeField] private int sortingOrder = 10000; // Ensure it's on top

    private UIDocument uiDocument;
    private WaveTransitionElement waveElement;
    private bool isTransitioning = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public void Setup(PanelSettings panelSettings)
    {
        if (uiDocument == null)
        {
            uiDocument = gameObject.GetComponent<UIDocument>();
            if (uiDocument == null)
            {
                uiDocument = gameObject.AddComponent<UIDocument>();
            }
            uiDocument.sortingOrder = sortingOrder;
        }
        
        // Always update panel settings to match current scene's UI
        if (panelSettings != null)
        {
            uiDocument.panelSettings = panelSettings;
        }
    }

    public void LoadScene(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName, -1));
    }

    public void LoadScene(int sceneIndex)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(null, sceneIndex));
    }

    private IEnumerator TransitionRoutine(string sceneName, int sceneIndex)
    {
        isTransitioning = true;
        
        // Create visual element if needed
        if (waveElement == null && uiDocument != null)
        {
             waveElement = new WaveTransitionElement();
             waveElement.WaveColor = waveColor;
             uiDocument.rootVisualElement.Add(waveElement);
        }
        
        if (waveElement == null)
        {
            Debug.LogWarning("[SceneTransitionManager] No UI Document available for transition. Loading immediately.");
            LoadSceneInternal(sceneName, sceneIndex);
            isTransitioning = false;
            yield break;
        }

        // Animate UP (Fill screen)
        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / transitionDuration;
            // Use smooth step for nicer feel
            float smoothT = Mathf.SmoothStep(0, 1, t);
            
            waveElement.Progress = smoothT;
            waveElement.TimeValue = elapsed * 5f;
            waveElement.MarkDirtyRepaint();
            yield return null;
        }
        
        waveElement.Progress = 1f;
        waveElement.MarkDirtyRepaint();

        // Load Scene
        // Wait a frame to ensure full coverage renders
        yield return null;
        
        LoadSceneInternal(sceneName, sceneIndex);
        
        // Wait for scene to load
        yield return null;

        // Animate DOWN (Reveal new level)
        elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = 1f - (elapsed / transitionDuration);
            float smoothT = Mathf.SmoothStep(0, 1, t);
            
            waveElement.Progress = smoothT;
            waveElement.TimeValue += Time.deltaTime * 5f;
            waveElement.MarkDirtyRepaint();
            yield return null;
        }
        
        waveElement.Progress = 0f;
        waveElement.MarkDirtyRepaint();
        
        isTransitioning = false;
    }

    private void LoadSceneInternal(string name, int index)
    {
        if (!string.IsNullOrEmpty(name)) SceneManager.LoadScene(name);
        else SceneManager.LoadScene(index);
    }
}
