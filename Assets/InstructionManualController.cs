using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class InstructionManualController : MonoBehaviour
{
    public GameObject instructionManualPrefab; // Prefab to spawn after loading
    public GameObject originalManualInScene;   // Manual already in scene (assigned manually)
    public string closeButtonName = "CloseButton";

    public float delayAfterLoad = 1f;
    public float showDuration = 30f;

    private GameObject spawnedManual;
    private Button closeButton;
    private bool cloneClosed = false;
    private bool originalClosed = false;

    void Start()
    {
        if (originalManualInScene != null)
            originalManualInScene.SetActive(false); // Hide it initially

        StartCoroutine(ShowInstructionManual());
    }

    IEnumerator ShowInstructionManual()
    {
        yield return new WaitForSeconds(delayAfterLoad);

        // Show clone first
        spawnedManual = Instantiate(instructionManualPrefab);

        closeButton = spawnedManual.transform.Find(closeButtonName)?.GetComponent<Button>();

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(HandleClose);
        }
        else
        {
            Debug.LogWarning("⚠️ Close button not found in spawned manual!");
        }

        // Auto-close after time if not closed manually
        yield return new WaitForSeconds(showDuration);

        if (!cloneClosed)
        {
            HandleClose();
        }
    }

    void HandleClose()
    {
        if (!cloneClosed && spawnedManual != null)
        {
            Destroy(spawnedManual);
            cloneClosed = true;

            // ✅ Show original manual after clone closes
            if (originalManualInScene != null)
            {
                originalManualInScene.SetActive(true);

                // Setup its close button
                Button origCloseBtn = originalManualInScene.transform.Find(closeButtonName)?.GetComponent<Button>();
                if (origCloseBtn != null)
                {
                    origCloseBtn.onClick.AddListener(() =>
                    {
                        if (!originalClosed)
                        {
                            originalManualInScene.SetActive(false);
                            originalClosed = true;
                        }
                    });
                }
            }
        }
    }
}
