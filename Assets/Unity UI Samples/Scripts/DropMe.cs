using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DropMe : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
 
    public Image containerImage;
    public Image receivingImage;
    public Color highlightColor = Color.yellow;
    private Color normalColor;

    void Start()
    {
        if (containerImage != null)
            normalColor = containerImage.color;
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (containerImage != null)
            containerImage.color = highlightColor;
    }

    public void OnPointerExit(PointerEventData data)
    {
        if (containerImage != null)
            containerImage.color = normalColor;
    }

    public void OnDrop(PointerEventData data)
    {
        if (containerImage != null)
            containerImage.color = normalColor;

        if (receivingImage == null)
            return;

        Sprite dropSprite = GetDropSprite(data);
        if (dropSprite != null)
        {
            receivingImage.overrideSprite = dropSprite;

            GameObject draggedObj = data.pointerDrag;
            if (draggedObj != null)
            {
                DraggableAvatar draggable = draggedObj.GetComponent<DraggableAvatar>();
                if (draggable != null && draggable.avatarPrefab != null)
                {
                    PlaneAvatarSpawner spawner = FindAnyObjectByType<PlaneAvatarSpawner>();
                    if (spawner != null)
                    {
                        spawner.ReplaceAvatar(draggable.avatarPrefab);
                        Debug.Log("🎯 Dropped avatar prefab sent to PlaneAvatarSpawner.");
                    }
                    else
                    {
                        Debug.LogError("❌ PlaneAvatarSpawner not found in the scene.");
                    }
                }
                else
                {
                    Debug.LogWarning("⚠️ DraggableAvatar script or prefab missing on dragged object.");
                }
            }
        }
    }

    private Sprite GetDropSprite(PointerEventData data)
    {
        GameObject draggedObj = data.pointerDrag;
        if (draggedObj != null)
        {
            Image image = draggedObj.GetComponent<Image>();
            if (image != null)
                return image.sprite;
        }
        return null;
    }
}
