using UnityEngine;
using UnityEngine.UIElements;
using Vista.Runtime;

public class VistaView : MonoBehaviour
{
    ChatbotManager _chat;
    PlaneAvatarSpawner _spawner;
    VoiceManager _voice;
    PanelSettings _panel;
    VisualElement _root, _safe, _overlay, _card;
    TextField _input, _key;
    Label _prompt, _reply, _keyInfo, _guide;
    Button _show, _mic, _send, _studio, _voiceToggle, _next;
    ScrollView _scroll;
    string _status;
    Rect _safeArea;
    int _width, _height;
    bool _settingsOpen;

    public void Initialize(ChatbotManager chat)
    {
        _chat = chat;
        _voice = chat.voiceManager;
        _spawner = chat.spawner;
        _panel = Instantiate(Resources.Load<PanelSettings>("VistaPanel"));
        var ui = new GameObject("VISTA interface");
        ui.SetActive(false);
        var document = ui.AddComponent<UIDocument>();
        document.panelSettings = _panel;
        document.visualTreeAsset = Resources.Load<VisualTreeAsset>("Vista");
        ui.SetActive(true);
        ui.transform.SetParent(transform, false);
        _root = document.rootVisualElement;
        _root.style.flexGrow = 1;
        _root.pickingMode = PickingMode.Ignore;
        _root.styleSheets.Add(Resources.Load<StyleSheet>("VistaStyle"));
        _safe = _root.Q("safe");
        _overlay = _root.Q("overlay");
        _card = _root.Q("card");
        _scroll = _root.Q<ScrollView>("scroll");
        _prompt = _root.Q<Label>("prompt");
        _reply = _root.Q<Label>("reply");
        _guide = _root.Q<Label>("guide");
        _keyInfo = _root.Q<Label>("keyInfo");
        _reply.enableRichText = _prompt.enableRichText = _guide.enableRichText = false;
        _input = _root.Q<TextField>("input");
        _input.textEdition.placeholder = "Ask Vista anything...";
        _input.RegisterCallback<KeyDownEvent>(e => {
            if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
            e.StopPropagation();
            Submit();
        }, TrickleDown.TrickleDown);
        _key = _root.Q<TextField>("key");
        _key.isPasswordField = true;
        _key.textEdition.placeholder = "Paste a personal Groq key";
        _send = Bind("send", Submit);
        _show = Bind("show", () => ShowReply(true));
        Bind("close", () => ShowReply(false));
        _next = Bind("next", _spawner.NextCharacter);
        _studio = Bind("studio", () => {
            if (_spawner.Studio) UnityEngine.SceneManagement.SceneManager.LoadScene("MainScene");
            else _spawner.OpenStudio();
        });
        _spawner.EnteredStudio += () => { _studio.text = "AR"; Welcome(); };
        Visible(_studio, Application.platform == RuntimePlatform.Android);
        _mic = Bind("mic", _voice.ToggleRecording);
        _voiceToggle = Bind("voice", () => {
            _voice.ReadAloud = !_voice.ReadAloud;
            if (!_voice.ReadAloud) _voice.StopVoice();
            UpdateSettings();
        });
        Bind("settings", () => Settings(true));
        Bind("done", () => Settings(false));
        Bind("clear", () => { _chat.ClearConversation(); Settings(false); });
        Bind("use", () => {
            if (string.IsNullOrWhiteSpace(_key.value) || !VistaConfig.SetSessionKey(_key.value))
            {
                _keyInfo.text = "Enter a valid Groq key beginning with gsk_.";
                return;
            }
            _chat.ClearConversation();
            Settings(false);
        });
        Bind("forget", () => {
            VistaConfig.SetSessionKey("");
            _key.value = "";
            _chat.ClearConversation();
            UpdateSettings();
        });
        foreach (var name in new[] { "wave", "dance", "jump" })
            Bind(name, () => _chat.SendMessageToChatbot(name));
        _voice.Status += text => _status = text;
        _chat.ReplyChanged += ShowText;
        _spawner.ToggleReply += () => ShowReply(_card.style.display.value == DisplayStyle.None);
        _spawner.HideReply += () => ShowReply(false);
        _spawner.OverUI = OverUI;
        Settings(false);
        Welcome();
    }

    void Start()
    {
        Visible(_mic, _voice.Available);
        Visible(_voiceToggle, _voice.Available);
    }

    Button Bind(string name, System.Action click)
    {
        var button = _root.Q<Button>(name);
        button.clicked += click;
        return button;
    }

    static void Visible(VisualElement element, bool visible)
    {
        var display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (element.style.display.keyword == StyleKeyword.Null || element.style.display.value != display)
            element.style.display = display;
    }

    void Submit()
    {
        if (_settingsOpen) return;
        if (string.IsNullOrWhiteSpace(_input.value))
        {
            if (_chat.Busy || _voice.Speaking)
            {
                bool thinking = _chat.Busy;
                _chat.Cancel();
                if (thinking) ShowText("VISTA", "Reply stopped.");
            }
            return;
        }
        string question = _input.value;
        _input.value = "";
        _input.Blur();
        _chat.SendMessageToChatbot(question);
    }

    void Settings(bool open)
    {
        _settingsOpen = open;
        _key.value = "";
        Visible(_overlay, open);
        if (open) { _input.Blur(); UpdateSettings(); }
        else _key.Blur();
    }

    void UpdateSettings()
    {
        _keyInfo.text = VistaConfig.HasApiKey ? "Groq key loaded for this session." : "Add a Groq key to enable AI chat.";
        _voiceToggle.text = _voice.ReadAloud ? "Spoken answers   /   On" : "Spoken answers   /   Off";
    }

    void Welcome()
    {
        ShowText(_spawner.Studio ? "VISTA   /   STUDIO" : "VISTA   /   AR",
            VistaConfig.HasApiKey ? "Hi, I'm Vista. Ask me a question or try a move." :
            "Try a move, or add a Groq key in Settings to start chatting.");
    }

    void ShowReply(bool show)
    {
        Visible(_card, show);
        Visible(_show, !show);
    }

    void ShowText(string prompt, string text)
    {
        if (string.IsNullOrEmpty(text)) { Welcome(); return; }
        _status = "";
        if (_prompt.text != prompt || text == "Thinking..." || !_chat.Busy)
        {
            _scroll.scrollOffset = Vector2.zero;
            ShowReply(true);
        }
        _prompt.text = prompt;
        _reply.text = text;
    }

    bool OverUI(Vector2 point)
    {
        if (_settingsOpen) return true;
        Vector2 pos = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(point.x, Screen.height - point.y));
        var picked = _root.panel.Pick(pos);
        return picked != null && _root.Contains(picked);
    }

    void Update()
    {
        if (_width != Screen.width || _height != Screen.height || Screen.safeArea != _safeArea)
        {
            _width = Screen.width;
            _height = Screen.height;
            _safeArea = Screen.safeArea;
            float scale = Mathf.Max(0.35f, Mathf.Min(_safeArea.width / 410, _safeArea.height / 865));
            _panel.scale = scale;
            _safe.style.top = (_height - _safeArea.yMax) / scale;
            _safe.style.bottom = _safeArea.yMin / scale;
            _safe.style.left = _safeArea.xMin / scale;
            _safe.style.right = (_width - _safeArea.xMax) / scale;
            _safe.EnableInClassList("compact", _safeArea.width / scale < 480);
        }
        _next.text = _spawner.Switching ? "Loading..." : "Switch avatar";
        _mic.text = _voice.Listening ? "Stop" : "Mic";
        _send.text = (_chat.Busy || _voice.Speaking) && string.IsNullOrWhiteSpace(_input.value) ? "Stop" : "Send";
        string guide = string.IsNullOrEmpty(_status) ? _spawner.Guidance : _status;
        Visible(_guide, !string.IsNullOrEmpty(guide));
        _guide.text = guide;
    }

    void OnDestroy()
    {
        if (_panel) Destroy(_panel);
    }
}
