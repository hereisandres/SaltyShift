using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Document")]
    [SerializeField] private UIDocument uiDocument;

    [Header("Input Actions")]
    [SerializeField]
    private InputActionAsset inputActions;
    private InputAction pauseAction;

    // UI Elements
    private VisualElement rootElement;
    private Button retryButton;

    private void Awake()
    {
        // Initialize input action
        pauseAction = inputActions.FindAction("Pause");
        if (pauseAction == null)
        {
            Debug.LogError("Pause action not found in Input Action Asset.");
        }
    }

    private void Start()
    {
        rootElement = uiDocument.rootVisualElement;
        rootElement.style.display = DisplayStyle.None;

        // Find UI elements
        retryButton = rootElement.Q<Button>("RetryButton");

        // Register button click event
        retryButton?.RegisterCallback<ClickEvent>(evt => RetryLevel());
    }

    private void RetryLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Update()
    {
        if (pauseAction.WasPressedThisFrame()) {
            if (rootElement.style.display == DisplayStyle.None)
            {
                rootElement.style.display = DisplayStyle.Flex;
            }
            else
            {
                rootElement.style.display = DisplayStyle.None;
            }
        }
    }
}
