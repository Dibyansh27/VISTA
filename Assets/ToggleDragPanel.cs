using UnityEngine;

public class ToggleDragPanel : MonoBehaviour
{
    public GameObject dragPanel; // Assign your Drag UI Panel here

    private bool isVisible = false;

    void Start()
    {
        if (dragPanel != null)
        {
            dragPanel.SetActive(false); // Hide panel on start
        }
        else
        {
            Debug.LogWarning("❗ Drag Panel not assigned in ToggleDragPanel script.");
        }
    }

    public void TogglePanel()
    {
        if (dragPanel == null)
        {
            Debug.LogWarning("❗ Drag Panel not assigned.");
            return;
        }

        isVisible = !isVisible;
        dragPanel.SetActive(isVisible);
        Debug.Log("📦 Drag Panel Toggled: " + (isVisible ? "Opened" : "Closed"));
    }
}
