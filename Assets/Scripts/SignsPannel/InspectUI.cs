using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InspectUI : MonoBehaviour
{
    public static InspectUI Instance { get; private set; }
    public static event System.Action OnPanelClosed;

    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI inspectText;
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
        closeButton.onClick.AddListener(HidePanel);
    }

    public void ShowPanel(string text)
    {
        inspectText.text = text;
        panel.SetActive(true);
    }

    public void HidePanel()
    {
        panel.SetActive(false);
        OnPanelClosed?.Invoke();
    }
}