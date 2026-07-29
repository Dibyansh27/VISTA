using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.UI;
using TMPro;

public class PlaneAvatarSpawner : MonoBehaviour
{
    public GameObject defaultAvatarPrefab;
    public ARRaycastManager raycastManager;
    public GameObject responsePanel;

    public Button toggleUIButton;
    public TextMeshProUGUI toggleButtonText;

    [Header("Spawn behaviour")]
    public float spawnScale = 0.5f;
    public float minScale = 0.1f;
    public float maxScale = 3f;
    [Tooltip("Higher = snappier drag, lower = smoother.")]
    [Range(1f, 40f)] public float moveSmoothing = 18f;
    [Tooltip("Face the camera automatically when the avatar isn't being rotated manually.")]
    public bool autoFaceCamera = true;

    private GameObject _currentAvatarPrefab;
    private GameObject _spawnedAvatar;
    private Transform _avatarTransform;
    private bool _avatarSpawned;
    private bool _moveMode;
    private bool _userRotating;
    private Vector3 _targetPosition;

    private float _initialDistance;
    private Vector3 _initialScale;
    private float _initialRotationAngle;
    private Quaternion _initialAvatarRotation;

    private float _lastTapTime;
    private const float DoubleTapThreshold = 0.3f;

    private readonly List<ARRaycastHit> _hits = new();
    private Camera _cam;
    private VoiceManager _cachedVoiceManager;
    private ChatbotManager _cachedChatbotManager;

    void Start()
    {
        _currentAvatarPrefab = defaultAvatarPrefab;
        _cam = Camera.main;
        _cachedVoiceManager = FindObjectOfType<VoiceManager>();
        _cachedChatbotManager = FindObjectOfType<ChatbotManager>();
    }

    void Update()
    {
        if (_cam == null) _cam = Camera.main;

        if (!_avatarSpawned) { TrySpawnAvatar(); }
        else
        {
            HandleTouchInput();
            HandleThreeFingerTap();
            SmoothFollowTarget();
            if (autoFaceCamera && !_userRotating && !_moveMode) FaceCamera();
        }
        UpdateUIButtonState();
    }

    void TrySpawnAvatar()
    {
        if (raycastManager == null) return;
        Vector2 screenCenter = new(Screen.width * 0.5f, Screen.height * 0.5f);
        if (!raycastManager.Raycast(screenCenter, _hits, TrackableType.PlaneWithinPolygon)) return;

        Pose hitPose = _hits[0].pose;
        _spawnedAvatar = Instantiate(_currentAvatarPrefab, hitPose.position, Quaternion.identity);
        _avatarTransform = _spawnedAvatar.transform;
        _avatarTransform.localScale = Vector3.one * spawnScale;
        _targetPosition = hitPose.position;
        _avatarSpawned = true;
        SetupAvatar(_spawnedAvatar);
    }

    void SetupAvatar(GameObject avatar)
    {
        var animController = avatar.GetComponentInChildren<AvatarAnimationController>();
        var animator = avatar.GetComponentInChildren<Animator>();
        if (animController == null || animator == null)
        {
            Debug.LogError("[Spawner] Avatar prefab missing Animator or AvatarAnimationController.");
            return;
        }
        animController.avatarAnimator = animator;

        if (_cachedVoiceManager != null) _cachedVoiceManager.avatarAnimator = animController;

        if (_cachedChatbotManager != null)
        {
            _cachedChatbotManager.avatarAnimator = animController;
            _cachedChatbotManager.onAIResponseStart -= HandleAIResponseStart;
            _cachedChatbotManager.onAIResponseStart += HandleAIResponseStart;
        }
    }

    private void HandleAIResponseStart()
    {
        MoveAvatarBesidePanel();
        if (_spawnedAvatar != null)
        {
            var ctrl = _spawnedAvatar.GetComponentInChildren<AvatarAnimationController>();
            ctrl?.StartTalkingAnimation();
        }
    }

    public void ReplaceAvatar(GameObject newAvatarPrefab)
    {
        _currentAvatarPrefab = newAvatarPrefab;
        if (_spawnedAvatar != null)
        {
            Vector3 pos = _avatarTransform.position;
            Destroy(_spawnedAvatar);
            _spawnedAvatar = Instantiate(_currentAvatarPrefab, pos, Quaternion.identity);
            _avatarTransform = _spawnedAvatar.transform;
            _avatarTransform.localScale = Vector3.one * spawnScale;
            _targetPosition = pos;
            SetupAvatar(_spawnedAvatar);
        }
        else TrySpawnAvatar();
    }

    void SmoothFollowTarget()
    {
        if (_avatarTransform == null) return;
        _avatarTransform.position = Vector3.Lerp(_avatarTransform.position, _targetPosition,
                                                 Time.deltaTime * moveSmoothing);
    }

    void FaceCamera()
    {
        if (_avatarTransform == null || _cam == null) return;
        Vector3 dir = _cam.transform.position - _avatarTransform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        _avatarTransform.rotation = Quaternion.Slerp(_avatarTransform.rotation, target, Time.deltaTime * 6f);
    }

    void HandleTouchInput()
    {
        int touchCount = Input.touchCount;

        if (touchCount == 1)
        {
            _userRotating = false;
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Ended)
            {
                if (Time.time - _lastTapTime < DoubleTapThreshold)
                {
                    if (IsTouchOnAvatar(touch.position)) _moveMode = !_moveMode;
                    else _moveMode = false;
                }
                _lastTapTime = Time.time;
            }

            if (_moveMode && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                && raycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
            {
                _targetPosition = _hits[0].pose.position;
            }
        }
        else if (touchCount == 2)
        {
            _moveMode = false;
            _userRotating = true;
            Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1);

            if (t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
            {
                _initialDistance = Vector2.Distance(t0.position, t1.position);
                _initialScale = _avatarTransform.localScale;
                _initialRotationAngle = Vector2.SignedAngle(t1.position - t0.position, Vector2.right);
                _initialAvatarRotation = _avatarTransform.rotation;
            }
            else if ((t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved) && _initialDistance > 0)
            {
                float scaleFactor = Vector2.Distance(t0.position, t1.position) / _initialDistance;
                Vector3 newScale = _initialScale * scaleFactor;
                float clamped = Mathf.Clamp(newScale.x, minScale, maxScale);
                _avatarTransform.localScale = Vector3.one * clamped;

                float currentAngle = Vector2.SignedAngle(t1.position - t0.position, Vector2.right);
                float delta = currentAngle - _initialRotationAngle;
                _avatarTransform.rotation = Quaternion.Euler(0, -delta, 0) * _initialAvatarRotation;
            }

            if (t0.phase == TouchPhase.Ended || t1.phase == TouchPhase.Ended) _userRotating = false;
        }
        else
        {
            _userRotating = false;
        }
    }

    void HandleThreeFingerTap()
    {
        if (Input.touchCount != 3) return;
        Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1), t2 = Input.GetTouch(2);
        if (t0.phase == TouchPhase.Ended && t1.phase == TouchPhase.Ended && t2.phase == TouchPhase.Ended
            && !IsPointerOverUI(t0) && !IsPointerOverUI(t1) && !IsPointerOverUI(t2))
        {
            ToggleUIPanel();
        }
    }

    public void ToggleUIPanel()
    {
        if (responsePanel == null) return;
        responsePanel.SetActive(!responsePanel.activeSelf);
    }

    void UpdateUIButtonState()
    {
        if (toggleUIButton != null)
        {
            bool show = responsePanel != null && responsePanel.activeSelf;
            if (toggleUIButton.gameObject.activeSelf != show) toggleUIButton.gameObject.SetActive(show);
            toggleUIButton.interactable = _avatarSpawned;
        }
        if (toggleButtonText != null && responsePanel != null && responsePanel.activeSelf)
            toggleButtonText.text = "Hide UI";
    }

    bool IsTouchOnAvatar(Vector2 touchPosition)
    {
        if (_cam == null || _spawnedAvatar == null) return false;
        Ray ray = _cam.ScreenPointToRay(touchPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return false;
        return hit.transform == _avatarTransform || hit.transform.IsChildOf(_avatarTransform);
    }

    static bool IsPointerOverUI(Touch touch)
    {
        if (EventSystem.current == null) return false;
        var eventData = new PointerEventData(EventSystem.current) { position = touch.position };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    public void MoveAvatarBesidePanel()
    {
        if (_avatarTransform == null) return;
        _avatarTransform.localScale = Vector3.one * spawnScale;
    }
}
