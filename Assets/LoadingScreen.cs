using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    public string sceneToLoad = "MainScene";
    public GameObject loadingImageGameObject;
    public Image progressBar;
    public float minDisplaySeconds = 0.8f;

    IEnumerator Start()
    {
        if (loadingImageGameObject && loadingImageGameObject.TryGetComponent(out RawImage logo) && logo.texture)
        {
            var fit = logo.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)logo.texture.width / logo.texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }

        float start = Time.realtimeSinceStartup;
        var op = SceneManager.LoadSceneAsync(sceneToLoad);
        op.allowSceneActivation = false;
        while (op.progress < 0.9f || Time.realtimeSinceStartup - start < minDisplaySeconds)
        {
            if (progressBar) progressBar.fillAmount = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }
        op.allowSceneActivation = true;
    }
}
