using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Vista.Runtime;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

[DefaultExecutionOrder(-500)]
public class PlaneAvatarSpawner : MonoBehaviour
{
    public GameObject defaultAvatarPrefab;
    public ARRaycastManager raycastManager;
    public ChatbotManager chat;
    public float spawnScale = 0.5f;
    public bool Switching => _loading != null;
    public bool Studio { get; private set; }
    public AvatarAnimationController Avatar { get; private set; }
    public bool Moving { get; private set; }
    public System.Func<Vector2, bool> OverUI;
    public event System.Action EnteredStudio;
    public event System.Action ToggleReply;
    public event System.Action HideReply;

    Camera _camera;
    ARCameraManager _arCamera;
    readonly CameraFrameMonitor _frames = new();
    float _noticeUntil;
    ARSession _session;
    readonly GameObject[] _characters = new GameObject[3];
    static readonly string[] CharacterPaths = { null, "Characters/character (4)", "Characters/Uncle Jon" };
    Coroutine _loading;
    GameObject _selected;
    int _index;
    readonly List<ARRaycastHit> _hits = new();
    Vector3 _target;
    float _yaw, _angle, _distance, _scale, _startYaw;
    bool _blocked, _multiTouch;
    Material _backdrop;
    int _width, _height;
    public string Guidance => Studio
        ? (Time.unscaledTime < _noticeUntil ? "Camera unavailable. Studio is ready. Tap AR to retry." : "")
        : Avatar == null
        ? "Slowly scan a flat surface, or tap Studio."
        : Moving ? "Drag to move. Double-tap to lock." : "";

    void Awake()
    {
        _camera = GetComponentInChildren<Camera>();
        _arCamera = GetComponentInChildren<ARCameraManager>();
        _session = FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        _selected = defaultAvatarPrefab;
        _characters[0] = defaultAvatarPrefab;
#if UNITY_EDITOR || !UNITY_ANDROID
        OpenStudio();
#else
        _session.gameObject.SetActive(true);
        _arCamera.frameReceived += OnCameraFrame;
        _arCamera.enabled = true;
        GetComponentInChildren<ARCameraBackground>().enabled = true;
        GetComponent<ARPlaneManager>().enabled = true;
        raycastManager.enabled = true;
#endif
    }

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();
    void OnCameraFrame(ARCameraFrameEventArgs frame) => _frames.Received(frame.timestampNs);

    void OnApplicationPause(bool paused)
    {
        _frames.Reset();
    }

    public void OpenStudio()
    {
        if (Studio) return;
        Studio = true;
        if (_arCamera) _arCamera.frameReceived -= OnCameraFrame;
        if (_session) _session.gameObject.SetActive(false);
        foreach (var component in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component is ARCameraBackground || component is ARCameraManager ||
                component is ARPlaneManager || component is ARRaycastManager ||
                component is UnityEngine.InputSystem.XR.TrackedPoseDriver ||
                component is Unity.XR.CoreUtils.XROrigin)
                component.enabled = false;
        }
        foreach (var plane in FindObjectsByType<ARPlane>(FindObjectsSortMode.None))
            plane.gameObject.SetActive(false);
        _camera.orthographic = true;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color32(14, 24, 43, 255);
        _camera.nearClipPlane = 0.05f;
        _camera.farClipPlane = 60f;
        _camera.transform.SetPositionAndRotation(new Vector3(0, 0.35f, -4), Quaternion.identity);
        _camera.orthographicSize = 0.96f;
        var light = FindAnyObjectByType<Light>();
        if (light) light.transform.rotation = Quaternion.Euler(32, -28, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.75f, 0.79f, 0.87f);
        var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "Studio backdrop";
        Destroy(backdrop.GetComponent<Collider>());
        backdrop.transform.position = new Vector3(0, 0, 2);
        backdrop.transform.localScale = Vector3.one * 20;
        _backdrop = new Material(Resources.Load<Shader>("Studio"));
        backdrop.GetComponent<Renderer>().sharedMaterial = _backdrop;
        Moving = false;
        _yaw = 0;
        Spawn(Vector3.zero, spawnScale);
        EnteredStudio?.Invoke();
    }

    void OnDestroy()
    {
        if (_arCamera) _arCamera.frameReceived -= OnCameraFrame;
        if (_backdrop) Destroy(_backdrop);
    }

    public void NextCharacter()
    {
        if (_loading != null) return;
        _index = (_index + 1) % _characters.Length;
        if (_characters[_index]) ReplaceAvatar(_characters[_index]);
        else _loading = StartCoroutine(LoadCharacter());
    }

    System.Collections.IEnumerator LoadCharacter()
    {
        var request = Resources.LoadAsync<GameObject>(CharacterPaths[_index]);
        yield return request;
        _characters[_index] = request.asset as GameObject;
        ReplaceAvatar(_characters[_index]);
        _loading = null;
    }

    public void ReplaceAvatar(GameObject prefab)
    {
        if (!prefab) return;
        _selected = prefab;
        if (Avatar) Spawn(_target, Avatar.transform.localScale.x);
    }

    void Spawn(Vector3 position, float scale)
    {
        if (Avatar) Destroy(Avatar.gameObject);
        _target = position;
        var instance = Instantiate(_selected, position, Facing(position));
        instance.transform.localScale = Vector3.one * scale;
        Avatar = instance.GetComponent<AvatarAnimationController>();
        Avatar.avatarAnimator.applyRootMotion = false;
        if (chat.voiceManager.Speaking) Avatar.StartTalkingAnimation();
    }

    Quaternion Facing(Vector3 position)
    {
        Vector3 direction = _camera.transform.position - position;
        direction.y = 0;
        return Quaternion.Euler(0, _yaw, 0) * Quaternion.LookRotation(
            direction.sqrMagnitude > 0.0001f ? direction : Vector3.back);
    }

    void Update()
    {
        if (Studio)
        {
            if (_width != Screen.width || _height != Screen.height)
            {
                _width = Screen.width;
                _height = Screen.height;
                _camera.orthographicSize = Mathf.Max(0.96f, 0.39f / _camera.aspect);
                _camera.transform.position = new Vector3(0, _camera.orthographicSize * 0.24f, -4);
            }
            return;
        }
        if (ARSession.state == ARSessionState.Unsupported)
        {
            OpenStudio();
            return;
        }
        // A live but untextured surface can take arbitrarily long to track.
        // Only time out on missing frames, never on a missing plane.
        bool expectingFrames = Application.isFocused && ARSession.state >= ARSessionState.Ready;
        if (_frames.TimedOut(expectingFrames, Time.unscaledDeltaTime))
        {
            Debug.LogWarning("VISTA received no new camera frames. Switching to Studio.");
            _noticeUntil = Time.unscaledTime + 10;
            OpenStudio();
            return;
        }
        if (!Avatar)
        {
            if (ARSession.state == ARSessionState.SessionTracking &&
                raycastManager.Raycast(new Vector2(Screen.width, Screen.height) * 0.5f, _hits,
                                       TrackableType.PlaneWithinPolygon))
                Spawn(_hits[0].pose.position, spawnScale);
            return;
        }
        HandleGestures();
        var t = Avatar.transform;
        t.position = Vector3.Lerp(t.position, _target, 1f - Mathf.Exp(-18 * Time.deltaTime));
        t.rotation = Quaternion.Slerp(t.rotation, Facing(t.position), 1f - Mathf.Exp(-14 * Time.deltaTime));
    }

    void HandleGestures()
    {
        var touches = FingerTouch.activeTouches;
        int count = touches.Count;
        if (count == 0) { _blocked = _multiTouch = false; _distance = 0; return; }
        for (int i = 0; i < count; i++)
            if (touches[i].phase == Phase.Began && OverUI?.Invoke(touches[i].screenPosition) == true)
                _blocked = true;
        if (_blocked) return;
        var first = touches[0];
        if (count >= 3)
        {
            _blocked = true;
            ToggleReply?.Invoke();
            return;
        }
        if (count == 2)
        {
            _multiTouch = true;
            Moving = false;
            Vector2 gap = touches[1].screenPosition - first.screenPosition;
            float angle = Vector2.SignedAngle(Vector2.right, gap);
            if (_distance <= 0 || first.phase == Phase.Began || touches[1].phase == Phase.Began)
            {
                _distance = Mathf.Max(gap.magnitude, 1);
                _scale = Avatar.transform.localScale.x;
                _angle = angle;
                _startYaw = _yaw;
            }
            _yaw = _startYaw + Mathf.DeltaAngle(_angle, angle);
            Avatar.transform.localScale = Vector3.one * Mathf.Clamp(_scale * gap.magnitude / _distance, 0.1f, 3f);
            return;
        }
        if (_multiTouch) return;
        if (first.phase == Phase.Ended && first.isTap)
        {
            if (first.tapCount == 2)
            {
                Ray ray = _camera.ScreenPointToRay(first.screenPosition);
                Moving = !Moving && Avatar.GetComponent<Collider>().Raycast(ray, out _, 100f);
            }
            if (first.tapCount == 3) HideReply?.Invoke();
        }
        if (Moving && first.phase == Phase.Moved &&
            raycastManager.Raycast(first.screenPosition, _hits, TrackableType.PlaneWithinPolygon))
            _target = _hits[0].pose.position;
    }
}
