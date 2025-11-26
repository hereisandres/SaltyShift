using UnityEngine;
using UnityEngine.UIElements;

public class HowToPlayUI : MonoBehaviour
{
    [Header("UI Document")]
    [SerializeField] private UIDocument uiDocument;

    // UI Elements
    private VisualElement rootElement;
    private Button closeButton;

    private void Start()
    {
        rootElement = uiDocument.rootVisualElement;

        // Find UI elements
        closeButton = rootElement.Q<Button>("CloseButton");

        // Register button click event
        closeButton?.RegisterCallback<ClickEvent>(evt => CloseHelp());
    }

    private void CloseHelp()
    {
        rootElement.style.display = DisplayStyle.None;
    }
}
