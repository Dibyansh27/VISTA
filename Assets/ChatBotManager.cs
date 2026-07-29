using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Vista.Runtime;

// NOTE: Class name kept as "ChatbotManager" (lowercase 'b') — Unity scene wiring
// references by class name; renaming would break the prefab / scene component.
public class ChatbotManager : MonoBehaviour
{
    public TMP_InputField userInputField;
    public TMP_Text responseText;
    public GameObject responsePanel;
    public ScrollRect responseScrollRect;
    public Button sendButton;
    public VoiceManager voiceManager;
    public AvatarAnimationController avatarAnimator;
    public AvatarResponseMover avatarMover;

    [Header("Chat behaviour")]
    [Tooltip("How long the response panel stays visible after the reply finishes.")]
    public float panelAutoHideSeconds = 20f;
    [Tooltip("Keep this many prior (user, assistant) turns in the LLM context.")]
    public int conversationMemoryTurns = 4;
    [Tooltip("Max tokens per response. Lower = faster + shorter.")]
    public int maxTokens = 180;
    [Tooltip("Show streamed text as it arrives (fast feel). Off = wait for full response.")]
    public bool streamResponses = true;

    public event Action onAIResponseStart;
    public event Action<string> onAIResponseComplete;

    private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";
    private readonly List<ChatMessage> _history = new();
    private UnityWebRequest _activeRequest;
    private Coroutine _activeCoroutine;
    private Coroutine _autoHideCoroutine;

    // Triple-tap to hide panel
    private int _tapCount;
    private float _tapTimer;
    private const float TapDelay = 0.5f;

    void Start()
    {
        if (responsePanel != null) responsePanel.SetActive(false);
        if (sendButton != null) sendButton.onClick.AddListener(OnSendButtonClicked);
        if (userInputField != null) userInputField.onSubmit.AddListener(_ => OnSendButtonClicked());

        if (!VistaConfig.HasApiKey)
            Debug.LogWarning("[Chat] No Groq API key loaded — see Resources/VistaConfig.example.txt");
    }

    void Update() => DetectTripleTap();

    void OnDestroy() => CancelActiveRequest();

    private void OnSendButtonClicked()
    {
        if (userInputField == null) return;
        string msg = userInputField.text?.Trim();
        if (string.IsNullOrEmpty(msg)) return;
        userInputField.text = "";
        SendMessageToChatbot(msg);
    }

    /// Entry point used by both text UI and VoiceManager.
    public void SendMessageToChatbot(string userMessage)
    {
        if (string.IsNullOrEmpty(userMessage)) return;

        // Interrupt anything in-flight so new prompt takes over immediately.
        CancelActiveRequest();
        voiceManager?.StopVoice();

        onAIResponseStart?.Invoke();
        avatarMover?.ResetAvatarTransform();

        // Early-fire animation from the user's phrasing ("dance for me!" plays Dance right away).
        avatarAnimator?.TriggerAnimationFromText(userMessage);
        avatarAnimator?.StartTalkingAnimation();

        if (!VistaConfig.HasApiKey)
        {
            ShowText("Chat is offline — no API key configured.\n\nSee Resources/VistaConfig.example.txt.");
            avatarAnimator?.StopTalkingAnimation();
            return;
        }

        _activeCoroutine = StartCoroutine(SendRequestToGroq(userMessage));
    }

    private void CancelActiveRequest()
    {
        if (_activeCoroutine != null) { StopCoroutine(_activeCoroutine); _activeCoroutine = null; }
        if (_autoHideCoroutine != null) { StopCoroutine(_autoHideCoroutine); _autoHideCoroutine = null; }
        if (_activeRequest != null) { try { _activeRequest.Abort(); } catch { } _activeRequest.Dispose(); _activeRequest = null; }
    }

    IEnumerator SendRequestToGroq(string userMessage)
    {
        var messages = new List<ChatMessage>
        {
            new() { role = "system", content = VistaConfig.SystemPrompt }
        };
        messages.AddRange(_history);
        messages.Add(new ChatMessage { role = "user", content = userMessage });

        var requestBody = new
        {
            model = VistaConfig.GroqModel,
            max_tokens = maxTokens,
            temperature = 0.7,
            stream = streamResponses,
            messages = messages
        };

        byte[] postData = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(requestBody));

        var streamHandler = streamResponses ? new SseAssistantHandler(OnStreamDelta) : null;
        _activeRequest = new UnityWebRequest(Endpoint, "POST")
        {
            uploadHandler = new UploadHandlerRaw(postData),
            downloadHandler = streamResponses ? (DownloadHandler)streamHandler : new DownloadHandlerBuffer(),
            timeout = 30
        };
        _activeRequest.SetRequestHeader("Content-Type", "application/json");
        _activeRequest.SetRequestHeader("Authorization", "Bearer " + VistaConfig.GroqApiKey);

        // Reset the visible response so the streaming reveal starts clean.
        if (streamResponses) ShowText("");
        _streamedBuffer.Clear();
        _lastSpokenIndex = 0;
        _actionFiredForThisReply = false;

        yield return _activeRequest.SendWebRequest();

        string finalMessage;
        if (_activeRequest.result != UnityWebRequest.Result.Success)
        {
            finalMessage = "Sorry, I can't reach the assistant right now. (" + _activeRequest.error + ")";
            ShowText(finalMessage);
        }
        else if (streamResponses)
        {
            finalMessage = _streamedBuffer.ToString().Trim();
            // Flush any remaining unspoken tail so TTS finishes the last words.
            FlushRemainingSpeech();
        }
        else
        {
            finalMessage = ParseFullResponse(_activeRequest.downloadHandler.text);
            ShowText(finalMessage);
            voiceManager?.Speak(finalMessage);
        }

        _activeRequest.Dispose();
        _activeRequest = null;
        _activeCoroutine = null;

        if (!string.IsNullOrEmpty(finalMessage))
        {
            RememberTurn(userMessage, finalMessage);
            onAIResponseComplete?.Invoke(finalMessage);
        }

        _autoHideCoroutine = StartCoroutine(AutoHidePanel(panelAutoHideSeconds));
    }

    // ---------- Streaming handlers ----------

    private readonly StringBuilder _streamedBuffer = new();
    private int _lastSpokenIndex;
    private bool _actionFiredForThisReply;

    private void OnStreamDelta(string delta)
    {
        if (string.IsNullOrEmpty(delta)) return;
        _streamedBuffer.Append(delta);
        string current = _streamedBuffer.ToString();

        // Show new text.
        if (responseText != null)
        {
            responseText.text = current;
            if (responsePanel != null && !responsePanel.activeSelf) responsePanel.SetActive(true);
            if (responseScrollRect != null) responseScrollRect.verticalNormalizedPosition = 0f;
        }

        // Fire animation the moment the assistant mentions an action word.
        if (!_actionFiredForThisReply && avatarAnimator != null)
        {
            if (avatarAnimator.TriggerAnimationFromText(current))
                _actionFiredForThisReply = true;
        }

        // Speak sentence-by-sentence so voice starts almost immediately.
        SpeakCompletedSentences(current);
    }

    private void SpeakCompletedSentences(string current)
    {
        if (voiceManager == null) return;
        int scan = _lastSpokenIndex;
        int lastBoundary = -1;
        for (int i = scan; i < current.Length; i++)
        {
            char c = current[i];
            if ((c == '.' || c == '!' || c == '?' || c == '\n') && i > scan)
                lastBoundary = i;
        }
        if (lastBoundary < 0) return;

        string chunk = current.Substring(_lastSpokenIndex, lastBoundary - _lastSpokenIndex + 1).Trim();
        if (chunk.Length >= 2) voiceManager.SpeakChunk(chunk);
        _lastSpokenIndex = lastBoundary + 1;
    }

    private void FlushRemainingSpeech()
    {
        if (voiceManager == null) return;
        string current = _streamedBuffer.ToString();
        if (_lastSpokenIndex >= current.Length) return;
        string tail = current.Substring(_lastSpokenIndex).Trim();
        if (tail.Length > 0) voiceManager.SpeakChunk(tail);
        _lastSpokenIndex = current.Length;
    }

    // ---------- Non-streaming parse ----------

    private string ParseFullResponse(string json)
    {
        try
        {
            var parsed = JsonConvert.DeserializeObject<GroqResponse>(json);
            if (parsed?.choices != null && parsed.choices.Count > 0)
                return parsed.choices[0].message.content?.Trim() ?? "";
        }
        catch (Exception ex) { Debug.LogWarning("[Chat] parse error: " + ex.Message); }
        return "Sorry, I didn't get that.";
    }

    // ---------- Memory ----------

    private void RememberTurn(string user, string assistant)
    {
        _history.Add(new ChatMessage { role = "user", content = user });
        _history.Add(new ChatMessage { role = "assistant", content = assistant });
        int maxMessages = conversationMemoryTurns * 2;
        while (_history.Count > maxMessages) _history.RemoveAt(0);
    }

    public void ClearConversation()
    {
        _history.Clear();
        CancelActiveRequest();
        if (responsePanel != null) responsePanel.SetActive(false);
    }

    // ---------- UI helpers ----------

    private void ShowText(string text)
    {
        if (responseText == null) return;
        responseText.text = text;
        if (responsePanel != null) responsePanel.SetActive(true);
        var rt = responseText.GetComponent<RectTransform>();
        if (rt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        if (responseScrollRect != null) responseScrollRect.verticalNormalizedPosition = 0f;
    }

    private IEnumerator AutoHidePanel(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (responsePanel != null) responsePanel.SetActive(false);
        _autoHideCoroutine = null;
    }

    // ---------- Triple-tap to hide ----------

    void DetectTripleTap()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Ended && !IsPointerOverUIObject(touch.position))
            {
                if (_tapCount == 0) _tapTimer = Time.time;
                _tapCount++;
                if (_tapCount >= 3 && Time.time - _tapTimer <= TapDelay)
                {
                    _tapCount = 0; _tapTimer = 0f;
                    if (responsePanel != null && responsePanel.activeSelf) responsePanel.SetActive(false);
                }
            }
        }
        if (_tapCount > 0 && Time.time - _tapTimer > TapDelay) { _tapCount = 0; _tapTimer = 0f; }
    }

    private static bool IsPointerOverUIObject(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        var eventData = new PointerEventData(EventSystem.current) { position = position };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    // ---------- DTOs ----------

    [Serializable]
    public class ChatMessage { public string role; public string content; }

    [Serializable] public class Message { public string content; }
    [Serializable] public class Choice  { public Message message; }
    [Serializable] public class GroqResponse { public List<Choice> choices; }
}
