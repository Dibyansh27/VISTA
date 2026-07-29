using UnityEngine;
using UnityEngine.UI;

public class CanvasCloseButton : MonoBehaviour
{
    [Tooltip("Assign the UI GameObject (like a Canvas or Panel) you want to hide")]
    public GameObject targetToClose;

    private void Start()
    {
        Button btn = GetComponent<Button>();

        if (btn != null && targetToClose != null)
        {
            btn.onClick.AddListener(() =>
            {
                targetToClose.SetActive(false);
            });
        }
        else
        {
            Debug.LogWarning("🛑 CanvasCloseButton: Button or Target not assigned.");
        }
    }
}
