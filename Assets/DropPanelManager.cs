using UnityEngine;

public class DropPanelManager : MonoBehaviour
{
    public GameObject dropPanel;

    private void Start()
    {
        if (dropPanel != null)
            dropPanel.SetActive(false); // Panel starts hidden
    }

    public void ShowDropPanel()
    {
        if (dropPanel != null)
            dropPanel.SetActive(true);
    }

    public void HideDropPanel()
    {
        if (dropPanel != null)
            dropPanel.SetActive(false);
    }
}
