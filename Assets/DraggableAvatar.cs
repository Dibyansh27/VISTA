using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableAvatar : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GameObject avatarPrefab;
    public float scaleFactor = 0.5f; // Scale during drag

    private Vector3 originalPosition;
    private Transform originalParent;
    private CanvasGroup canvasGroup;
    private DropPanelManager panelManager;

    void Start()
    {
        originalPosition = transform.position;
        originalParent = transform.parent;

        panelManager = FindObjectOfType<DropPanelManager>();

        // Add CanvasGroup if missing
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // 🛠 Disable raycastTarget on any child Image to let parent handle drag
        Image[] childImages = GetComponentsInChildren<Image>();
        foreach (Image img in childImages)
        {
            if (img.gameObject != this.gameObject) // Only affect children, not self
            {
                img.raycastTarget = false;
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        panelManager?.ShowDropPanel();

        // Reduce size while dragging
        transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);

        // Make transparent to raycasts while dragging
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.8f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            transform.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out var globalMousePos
        );

        transform.position = globalMousePos;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        panelManager?.HideDropPanel();

        // Reset transform
        transform.position = originalPosition;
        transform.localScale = Vector3.one;

        // Re-enable raycasts
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;
    }
}
