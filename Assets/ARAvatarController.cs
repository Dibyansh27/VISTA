using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

public class ARAvatarController : MonoBehaviour
{
    public GameObject avatarPrefab;
    public float initialScale = 0.2f;
    public float scaleSpeed = 0.01f;

    private ARRaycastManager raycastManager;
    private ARPlaneManager planeManager;
    private GameObject spawnedAvatar;
    private Vector2 lastTouchPosition;
    private bool isDragging = false;
    private float initialPinchDistance;
    private Vector3 initialAvatarScale;

    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        planeManager = GetComponent<ARPlaneManager>();
        planeManager.planesChanged += OnPlanesChanged;

        Debug.Log("ARAvatarController: Awake called, waiting for plane detection...");
    }

    void OnDestroy()
    {
        if (planeManager != null)
            planeManager.planesChanged -= OnPlanesChanged;

        Debug.Log("ARAvatarController: OnDestroy called, unsubscribed from plane events.");
    }

    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        if (spawnedAvatar == null && args.added.Count > 0)
        {
            ARPlane plane = args.added[0];
            Pose spawnPose = new Pose(plane.transform.position, Quaternion.identity);
            spawnedAvatar = Instantiate(avatarPrefab, spawnPose.position, spawnPose.rotation);
            spawnedAvatar.transform.localScale = Vector3.one * initialScale;

            Debug.Log($"ARAvatarController: Avatar spawned at {spawnPose.position} with initial scale {initialScale}");
        }
    }

    void Update()
    {
#if UNITY_ANDROID
        if (spawnedAvatar == null) return;

        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                lastTouchPosition = touch.position;
                isDragging = true;
                Debug.Log($"ARAvatarController: Touch began at {touch.position}");
            }
            else if (touch.phase == TouchPhase.Moved && isDragging)
            {
                Debug.Log($"ARAvatarController: Touch moved to {touch.position}");
                MoveAvatar(touch);
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                isDragging = false;
                Debug.Log("ARAvatarController: Touch ended.");
            }
        }
        else if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
            {
                initialPinchDistance = Vector2.Distance(touch0.position, touch1.position);
                initialAvatarScale = spawnedAvatar.transform.localScale;
                Debug.Log($"ARAvatarController: Pinch began - distance: {initialPinchDistance}");
            }
            else if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
            {
                float currentDistance = Vector2.Distance(touch0.position, touch1.position);
                float scaleFactor = (currentDistance - initialPinchDistance) * scaleSpeed;
                Vector3 newScale = initialAvatarScale + Vector3.one * scaleFactor;

                newScale = Vector3.Max(Vector3.one * 0.05f, Vector3.Min(newScale, Vector3.one * 2f));
                spawnedAvatar.transform.localScale = newScale;

                Debug.Log($"ARAvatarController: Pinch moved - distance: {currentDistance}, new scale: {newScale}");
            }
        }
#endif
    }

    void MoveAvatar(Touch touch)
    {
        if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;
            spawnedAvatar.transform.position = hitPose.position;
            Debug.Log($"ARAvatarController: Avatar moved to {hitPose.position}");
        }
        else
        {
            Debug.Log("ARAvatarController: Raycast did not hit a plane.");
        }
    }
}
