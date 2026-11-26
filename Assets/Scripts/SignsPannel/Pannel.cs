using UnityEngine;
using UnityEngine.InputSystem;

public class InspectableObject : MonoBehaviour
{
    [SerializeField] private string inspectText;
    [SerializeField] private GameObject entryButtonPrefab;
    [SerializeField] private Vector3 buttonOffset = new Vector3(0, 1f, 0);
    private GameObject entryButtonInstance;
    private bool playerInRange = false;

    private void OnEnable()
    {
        InspectUI.OnPanelClosed += OnPanelClosed;
    }

    private void OnDisable()
    {
        InspectUI.OnPanelClosed -= OnPanelClosed;
    }

    private void Update()
    {
        // Solo durante la exploración: no durante diálogos, retos ni dinámicas.
        var gm = PartidaDoble.GameManager.Instance;
        if (gm != null && !gm.CanInteract) return;

        if (playerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            DestroyButton();
            InspectUI.Instance.ShowPanel(inspectText);
        }
    }

    private void OnPanelClosed()
    {
        if (playerInRange)
            SpawnButton();
    }

    private void SpawnButton()
    {
        if (entryButtonPrefab != null && entryButtonInstance == null)
            entryButtonInstance = Instantiate(entryButtonPrefab, transform.position + buttonOffset, Quaternion.identity);
    }

    private void DestroyButton()
    {
        if (entryButtonInstance != null)
        {
            Destroy(entryButtonInstance);
            entryButtonInstance = null;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            SpawnButton();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            DestroyButton();
        }
    }
}