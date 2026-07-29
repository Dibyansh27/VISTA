using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class InstructionManualController : MonoBehaviour
{
    public GameObject instructionManualPrefab;
    public GameObject originalManualInScene;
    public string closeButtonName = "CloseButton";
    public float delayAfterLoad = 1f;
    public float showDuration = 30f;

    private GameObject _spawnedManual;
    private Coroutine _autoCloseCoroutine;
    private bool _cloneClosed;

    void Start()
    {
        if (originalManualInScene != null) originalManualInScene.SetActive(false);
        StartCoroutine(ShowInstructionManual());
    }

    IEnumerator ShowInstructionManual()
    {
        yield return new WaitForSeconds(delayAfterLoad);

        if (instructionManualPrefab == null)
        {
            Debug.LogWarning("[Manual] instructionManualPrefab not assigned.");
            yield break;
        }

        _spawnedManual = Instantiate(instructionManualPrefab);
        Button closeButton = _spawnedManual.transform.Find(closeButtonName)?.GetComponent<Button>();
        if (closeButton != null) closeButton.onClick.AddListener(HandleClose);

        _autoCloseCoroutine = StartCoroutine(AutoClose(showDuration));
    }

    IEnumerator AutoClose(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (!_cloneClosed) HandleClose();
    }

    void HandleClose()
    {
        if (_cloneClosed) return;
        _cloneClosed = true;

        if (_autoCloseCoroutine != null)
        {
            StopCoroutine(_autoCloseCoroutine);
            _autoCloseCoroutine = null;
        }
        if (_spawnedManual != null) Destroy(_spawnedManual);

        if (originalManualInScene == null) return;

        originalManualInScene.SetActive(true);
        Button origBtn = originalManualInScene.transform.Find(closeButtonName)?.GetComponent<Button>();
        if (origBtn != null)
        {
            // Ensure only one listener even if this runs multiple times.
            origBtn.onClick.RemoveListener(HideOriginal);
            origBtn.onClick.AddListener(HideOriginal);
        }
    }

    void HideOriginal()
    {
        if (originalManualInScene != null) originalManualInScene.SetActive(false);
    }

    void OnDestroy()
    {
        if (_autoCloseCoroutine != null) StopCoroutine(_autoCloseCoroutine);
    }
}
