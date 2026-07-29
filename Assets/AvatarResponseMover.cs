using UnityEngine;

public class AvatarResponseMover : MonoBehaviour
{
    [Header("References")]
    public GameObject avatar;
    public bool faceCameraOnReset = true;

    private void Start()
    {
        if (avatar == null)
        {
            GameObject avatarObject = GameObject.FindWithTag("Player");
            if (avatarObject != null)
            {
                avatar = avatarObject;
                Debug.Log("✅ Avatar found automatically.");
            }
            else
            {
                Debug.LogWarning("⚠️ Avatar not found! Please assign it in the inspector.");
            }
        }
    }

    public void ResetAvatarTransform()
    {
        if (avatar == null) return;

        // Reset position and scale
        avatar.transform.position = Vector3.zero;
        avatar.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

        // Make it face the camera if enabled
        if (faceCameraOnReset && Camera.main != null)
        {
            Vector3 lookDirection = Camera.main.transform.position - avatar.transform.position;
            lookDirection.y = 0f;
            avatar.transform.rotation = Quaternion.LookRotation(lookDirection);
        }

        Debug.Log("🔄 Avatar reset to position (0,0,0) and scale (0.5,0.5,0.5).");
    }
}
