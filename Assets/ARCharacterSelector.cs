using UnityEngine;

public class ARCharacterSelector : MonoBehaviour
{
    public GameObject[] characterPrefabs;
    public GameObject characterSelectionPanel;
    public PlaneAvatarSpawner spawner;

    public void ShowCharacterSelection()
    {
        if (characterSelectionPanel != null) characterSelectionPanel.SetActive(true);
    }

    public void HideCharacterSelection()
    {
        if (characterSelectionPanel != null) characterSelectionPanel.SetActive(false);
    }

    public void SelectCharacter(int index)
    {
        if (characterPrefabs == null || index < 0 || index >= characterPrefabs.Length)
        {
            Debug.LogWarning($"[CharacterSelector] Invalid index {index}");
            return;
        }
        if (spawner == null)
        {
            Debug.LogError("[CharacterSelector] PlaneAvatarSpawner reference missing.");
            return;
        }

        GameObject prefab = characterPrefabs[index];
        if (prefab == null)
        {
            Debug.LogWarning($"[CharacterSelector] Prefab at index {index} is null.");
            return;
        }

        spawner.ReplaceAvatar(prefab);
        HideCharacterSelection();
    }
}
