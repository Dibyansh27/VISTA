using System;
using System.Collections.Generic;
using UnityEngine;
using TextSpeech;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class VoiceManager : MonoBehaviour
{
    public ChatbotManager chatbotManager;
    public bool Available { get; private set; }
    public bool Speaking { get; private set; }
    public bool Listening { get; private set; }
    public bool ReadAloud { get; set; } = true;
    public event Action<string> Status;
    readonly Queue<string> _queue = new();
    SpeechToText _input;
    TextToSpeech _output;
    float _deadline;

    void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            _input = SpeechToText.Instance;
            _input.isShowPopupAndroid = false;
            _input.onResultCallback = OnResult;
            _input.onPartialResultsCallback = text => { if (Listening) Status?.Invoke(text); };
            _input.onErrorCallback = message => { if (Listening) EndListening(message); };
            _input.Setting("en-US");
            _output = TextToSpeech.Instance;
            _output.onDoneCallback = Next;
            _output.onErrorCallback = SpeechError;
            _output.Setting("en-US", 1f, 1f);
            Available = true;
        }
        catch (AndroidJavaException) { Debug.LogWarning("Android speech services unavailable. Use text chat."); }
#endif
    }

    public void ToggleRecording()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Available) return;
        if (Listening) { StopVoice(); return; }
        chatbotManager.Cancel();
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => { if (this && isActiveAndEnabled) BeginListening(); };
            callbacks.PermissionDenied += _ => Status?.Invoke("Allow microphone access in Android settings, or use text.");
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
            return;
        }
        BeginListening();
#endif
    }

    void BeginListening()
    {
        Listening = true;
        _deadline = Time.realtimeSinceStartup + 20;
        Status?.Invoke("Listening...");
        try { _input.StartRecording(); }
        catch (AndroidJavaException) { EndListening("Voice input unavailable. Type a message instead."); }
    }

    void EndListening(string message)
    {
        Listening = false;
        Status?.Invoke(message);
    }

    void OnResult(string result)
    {
        if (!Listening) return;
        EndListening("");
        if (!string.IsNullOrWhiteSpace(result)) chatbotManager.SendMessageToChatbot(result);
    }

    public void SpeakChunk(string text)
    {
        if (!Available || !ReadAloud || Listening || string.IsNullOrWhiteSpace(text)) return;
        _queue.Enqueue(text);
        if (!Speaking) Next();
    }

    void Next()
    {
        if (_queue.Count == 0) { SetSpeaking(false); return; }
        string text = _queue.Dequeue();
        SetSpeaking(true);
        _deadline = Time.realtimeSinceStartup + Mathf.Max(10f, text.Length * 0.15f + 3f);
        try { _output.StartSpeak(text); }
        catch (AndroidJavaException) { SpeechError(); }
    }

    void SetSpeaking(bool value)
    {
        Speaking = value;
        var avatar = chatbotManager.spawner.Avatar;
        if (avatar == null) return;
        if (value) avatar.StartTalkingAnimation();
        else avatar.StopTalkingAnimation();
    }

    void SpeechError()
    {
        _queue.Clear();
        SetSpeaking(false);
        Status?.Invoke("Audio unavailable. Check Android text-to-speech settings.");
    }

    void Update()
    {
        if ((Listening || Speaking) && Time.realtimeSinceStartup > _deadline)
        {
            StopVoice();
            Status?.Invoke("Speech timed out. Try again or use text.");
        }
    }

    public void StopVoice()
    {
        _queue.Clear();
        try
        {
            if (Speaking && _output != null) _output.StopSpeak();
            if (Listening && _input != null) _input.StopRecording();
        }
        catch (AndroidJavaException) { Debug.LogWarning("Could not stop the Android speech service."); }
        if (Listening) EndListening("");
        if (Speaking) SetSpeaking(false);
    }

    void OnDisable() => StopVoice();
}
