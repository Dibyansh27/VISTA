using UnityEngine;
using UnityEngine.UI;

public class ARCharacterSelector : MonoBehaviour
{
    public GameObject[] characterPrefabs; // Assign in Inspector
    public GameObject characterSelectionPanel; // Assign in Inspector

    public PlaneAvatarSpawner spawner; // Drag your PlaneAvatarSpawner here

    public void ShowCharacterSelection()
    {
        if (characterSelectionPanel != null)
            characterSelectionPanel.SetActive(true);
    }

    public void HideCharacterSelection()
    {
        if (characterSelectionPanel != null)
            characterSelectionPanel.SetActive(false);
    }

    public void SelectCharacter(int index)
    {
        if (index >= 0 && index < characterPrefabs.Length)
        {
            GameObject selectedPrefab = characterPrefabs[index];
            spawner.ReplaceAvatar(selectedPrefab);
            HideCharacterSelection();
            Debug.Log($"🎭 Character {index} selected and spawned.");
        }
        else
        {
            Debug.LogWarning("❌ Invalid character index selected.");
        }
    }
}
