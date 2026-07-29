using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    public string sceneToLoad = "MainScene"; // Name of your main scene to load
    public GameObject loadingImageGameObject;  // Reference to the whole GameObject containing the Image

    private Image loadingImage;

    void Start()
    {
        if (loadingImageGameObject != null)
        {
            loadingImage = loadingImageGameObject.GetComponent<Image>();
        }

        StartCoroutine(LoadSceneAsync());
    }

    IEnumerator LoadSceneAsync()
    {
        // Show the loading screen image
        if (loadingImage != null)
        {
            loadingImage.gameObject.SetActive(true);
        }

        // Start loading the scene asynchronously
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneToLoad);
        operation.allowSceneActivation = false;

        // Wait until the scene is mostly loaded
        while (operation.progress < 0.9f)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            // You could use `progress` here to update a loading bar if needed
            yield return null;
        }

        // ✅ Wait for 4 seconds *before* activating the scene
        yield return new WaitForSeconds(3f);

        // Now allow scene to activate
        operation.allowSceneActivation = true;
    }
}
