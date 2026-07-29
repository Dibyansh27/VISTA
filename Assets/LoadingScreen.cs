using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    public string sceneToLoad = "MainScene";
    public GameObject loadingImageGameObject;
    [Tooltip("Optional fill-type Image to show progress.")]
    public Image progressBar;
    [Tooltip("Minimum seconds to display the loading screen so it doesn't flash by.")]
    public float minDisplaySeconds = 1.5f;

    void Start()
    {
        if (loadingImageGameObject != null) loadingImageGameObject.SetActive(true);
        StartCoroutine(LoadSceneAsync());
    }

    IEnumerator LoadSceneAsync()
    {
        float startTime = Time.time;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad);
        if (op == null) yield break;
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            if (progressBar != null) progressBar.fillAmount = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }
        if (progressBar != null) progressBar.fillAmount = 1f;

        // Honor the minimum display time so branding is readable.
        float elapsed = Time.time - startTime;
        if (elapsed < minDisplaySeconds)
            yield return new WaitForSeconds(minDisplaySeconds - elapsed);

        op.allowSceneActivation = true;
    }
}
