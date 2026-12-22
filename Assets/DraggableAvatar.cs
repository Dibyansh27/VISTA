using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableAvatar : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GameObject avatarPrefab;
    [Tooltip("Scale multiplier applied while dragging.")]
    public float scaleFactor = 0.5f;

    private Vector3 _originalPosition;
    private Vector3 _originalScale;
    private CanvasGroup _canvasGroup;
    private DropPanelManager _panelManager;

    void Start()
    {
        _originalPosition = transform.position;
        _originalScale = transform.localScale;

        _panelManager = FindAnyObjectByType<DropPanelManager>();

        _canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

        // Let the parent handle drag by disabling child raycast targets.
        foreach (Image img in GetComponentsInChildren<Image>())
            if (img.gameObject != gameObject) img.raycastTarget = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Re-capture in case the panel is toggled and layout has shifted the icon.
        _originalPosition = transform.position;
        _originalScale = transform.localScale;

        _panelManager?.ShowDropPanel();
        transform.localScale = _originalScale * scaleFactor;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.alpha = 0.8f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                transform.parent as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector3 world))
        {
            transform.position = world;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _panelManager?.HideDropPanel();
        transform.position = _originalPosition;
        transform.localScale = _originalScale;
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.alpha = 1f;
    }
}
