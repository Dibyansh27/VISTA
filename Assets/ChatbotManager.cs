using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Vista.Runtime;

public class ChatbotManager : MonoBehaviour
{
    public VoiceManager voiceManager;
    public PlaneAvatarSpawner spawner;
    [Range(0, 10)] public int conversationMemoryTurns = 4;
    [Range(64, 2048)] public int maxTokens = 512;
    public bool streamResponses = true;

    public event Action<string, string> ReplyChanged;
    public event Action<string> onAIResponseComplete;
    public bool Busy => _request != null;
    public string LastReply { get; private set; }
    public int RememberedTurns => _history.Count / 2;

    const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";
    readonly List<JObject> _history = new();
    readonly StringBuilder _buffer = new();
    UnityWebRequest _request;
    Coroutine _routine;
    int _spoken;
    string _question;

    void Awake() => gameObject.AddComponent<VistaView>().Initialize(this);

    void OnDisable() => Cancel();

    public void SendMessageToChatbot(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        Cancel();
        _question = message.Trim();
        if (_question.Length > 1200) _question = _question.Substring(0, 1200);

        if (AvatarActionRecognizer.TryCommand(_question, out var action))
        {
            if (spawner.Avatar == null)
                Display("Point the camera at a flat surface first, or switch to Studio.");
            else if (spawner.Avatar.Play(action))
                Complete(action.TriggerName switch {
                    "Dance" => "Let's dance!",
                    "Jump" => "Here I go!",
                    _ => "Hi there! Good to see you."
                }, false);
            else Display("Try wave, dance or jump with this avatar.");
            return;
        }
        if (!VistaConfig.HasApiKey)
        {
            Display("Open Settings to add a Groq key for chat. Wave, dance and jump work offline.");
            return;
        }

        _buffer.Clear();
        _spoken = 0;
        Display("Thinking...");
        _routine = StartCoroutine(Request(_question));
    }

    static JObject Message(string role, string content) =>
        new() { ["role"] = role, ["content"] = content };

    IEnumerator Request(string question)
    {
        var messages = new JArray(Message("system", VistaConfig.SystemPrompt));
        foreach (var message in _history) messages.Add(message);
        messages.Add(Message("user", question));
        bool streaming = streamResponses;
        var body = new JObject {
            ["messages"] = messages, ["model"] = VistaConfig.GroqModel,
            ["max_completion_tokens"] = Mathf.Clamp(maxTokens, 64, 2048),
            ["stream"] = streaming
        };
        if (VistaConfig.GroqModel.StartsWith("openai/gpt-oss-", StringComparison.Ordinal))
        {
            body["reasoning_effort"] = "low";
            body["include_reasoning"] = false;
        }

        var handler = streaming ? new SseAssistantHandler(chunk => _buffer.Append(chunk)) : null;
        _request = new UnityWebRequest(Endpoint, "POST") {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Formatting.None))),
            downloadHandler = streaming ? (DownloadHandler)handler : new DownloadHandlerBuffer(),
            redirectLimit = 0, timeout = 30
        };
        _request.SetRequestHeader("Content-Type", "application/json");
        _request.SetRequestHeader("Authorization", "Bearer " + VistaConfig.GroqApiKey);
        var operation = _request.SendWebRequest();
        int shown = 0;
        while (!operation.isDone)
        {
            // Batch tokens into one UI change per frame.
            if (_buffer.Length != shown)
            {
                shown = _buffer.Length;
                Display(_buffer.ToString());
                SpeakAvailable(LastReply, false);
            }
            yield return null;
        }

        string error = null;
        string answer = null;
        if (_request.result != UnityWebRequest.Result.Success)
            error = ErrorMessage(_request.responseCode);
        else if (streaming)
        {
            if (!handler.Stream.Finished || handler.Stream.Failed)
                error = "The reply was interrupted. Please try again.";
            else answer = _buffer.ToString();
        }
        else
        {
            try { answer = (string)JObject.Parse(_request.downloadHandler.text).SelectToken("choices[0].message.content"); }
            catch (JsonException) { error = "Could not read the reply. Please try again."; }
        }
        _request.Dispose();
        _request = null;
        _routine = null;
        if (error != null || string.IsNullOrWhiteSpace(answer))
        {
            voiceManager.StopVoice();
            Display(error ?? "The model returned no text. Try a shorter question.");
            yield break;
        }
        Complete(answer, true);
    }

    public static string ErrorMessage(long code) => code switch {
        401 or 403 => "Groq rejected this key. Check your key and model access in Settings.",
        429 => "Groq's rate limit was reached. Wait a moment and try again.",
        400 or 404 => "Groq could not use this model or request. Check the configured model.",
        0 => "Can't reach Groq. Check your connection and try again.",
        _ => "Chat is temporarily unavailable. Try again shortly."
    };

    void Complete(string text, bool remember)
    {
        string reply = text.Trim();
        Display(reply);
        if (remember)
        {
            _history.Add(Message("user", _question));
            _history.Add(Message("assistant", reply));
            int excess = _history.Count - Mathf.Clamp(conversationMemoryTurns, 0, 10) * 2;
            if (excess > 0) _history.RemoveRange(0, excess);
            SpeakAvailable(text, true);
        }
        else voiceManager.SpeakChunk(reply);
        onAIResponseComplete?.Invoke(reply);
    }

    void SpeakAvailable(string text, bool final)
    {
        int end = final ? text.Length : text.LastIndexOfAny(SentenceEnds) + 1;
        if (end <= _spoken) return;
        voiceManager.SpeakChunk(text.Substring(_spoken, end - _spoken).Trim());
        _spoken = end;
    }
    static readonly char[] SentenceEnds = { '.', '!', '?', '\n' };

    void Display(string text)
    {
        LastReply = text;
        ReplyChanged?.Invoke(_question, text);
    }

    public void Cancel()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
        if (_request != null)
        {
            _request.Abort();
            _request.Dispose();
            _request = null;
        }
        if (voiceManager != null) voiceManager.StopVoice();
    }

    public void ClearConversation()
    {
        Cancel();
        _history.Clear();
        _question = "";
        Display("");
    }
}
