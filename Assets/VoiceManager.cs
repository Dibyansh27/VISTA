using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TextSpeech;

public class VoiceManager : MonoBehaviour
{
    public Button recordButton;
    public TextMeshProUGUI resultText;

    [Header("TTS Settings")]
    [Range(0.5f, 2f)] public float ttsPitch = 1f;
    [Range(0.5f, 2f)] public float ttsRate = 1f;
    public string ttsLanguage = "en-US";

    [Header("Linked Components")]
    public ChatbotManager chatbotManager;
    public AvatarAnimationController avatarAnimator;

    [Header("Voice Controls")]
    public Button stopVoiceButton;
    public GameObject listeningIndicator;

    private bool _isRecording;
    private bool _isSpeaking;
    private readonly Queue<string> _speakQueue = new();

    void Start()
    {
        if (SpeechToText.Instance != null)
        {
            SpeechToText.Instance.onResultCallback = OnFinalResult;
            SpeechToText.Instance.onPartialResultsCallback = OnPartialResult;
            SpeechToText.Instance.Setting(ttsLanguage);
        }
        else Debug.LogError("[VoiceManager] SpeechToText.Instance is null");

        if (TextToSpeech.Instance != null)
        {
            TextToSpeech.Instance.Setting(ttsLanguage, ttsPitch, ttsRate);
            TextToSpeech.Instance.onStartCallBack = OnSpeechStart;
            TextToSpeech.Instance.onDoneCallback = OnSpeechDone;
        }
        else Debug.LogError("[VoiceManager] TextToSpeech.Instance is null");

        if (recordButton != null) recordButton.onClick.AddListener(ToggleRecording);
        if (stopVoiceButton != null)
        {
            stopVoiceButton.onClick.AddListener(StopVoice);
            stopVoiceButton.gameObject.SetActive(false);
        }
        if (listeningIndicator != null) listeningIndicator.SetActive(false);
    }

    public void ToggleRecording()
    {
        if (SpeechToText.Instance == null) return;

        // Interrupt any playback so the user can talk without avatar talking over them.
        if (_isSpeaking) StopVoice();

        if (_isRecording) SpeechToText.Instance.StopRecording();
        else SpeechToText.Instance.StartRecording();

        _isRecording = !_isRecording;
        if (listeningIndicator != null) listeningIndicator.SetActive(_isRecording);
    }

    private void OnFinalResult(string result)
    {
        if (listeningIndicator != null) listeningIndicator.SetActive(false);
        _isRecording = false;
        if (resultText != null) resultText.text = result;
        if (string.IsNullOrWhiteSpace(result)) return;
        // Route to chat — animation firing happens inside SendMessageToChatbot.
        chatbotManager?.SendMessageToChatbot(result);
    }

    private void OnPartialResult(string result)
    {
        if (resultText != null && !string.IsNullOrEmpty(result)) resultText.text = result;
    }

    // ---------- TTS ----------

    /// Full-utterance speak — clears queue, speaks now.
    public void Speak(string message)
    {
        if (string.IsNullOrWhiteSpace(message) || TextToSpeech.Instance == null) return;
        _speakQueue.Clear();
        _speakQueue.Enqueue(message);
        if (!_isSpeaking) DequeueAndSpeak();
    }

    /// Streaming path — queue a fragment; plays after any currently-speaking chunk finishes.
    public void SpeakChunk(string chunk)
    {
        if (string.IsNullOrWhiteSpace(chunk) || TextToSpeech.Instance == null) return;
        _speakQueue.Enqueue(chunk.Trim());
        if (!_isSpeaking) DequeueAndSpeak();
    }

    private void DequeueAndSpeak()
    {
        if (_speakQueue.Count == 0)
        {
            _isSpeaking = false;
            avatarAnimator?.StopTalkingAnimation();
            if (stopVoiceButton != null) stopVoiceButton.gameObject.SetActive(false);
            return;
        }

        string next = _speakQueue.Dequeue();
        _isSpeaking = true;
        avatarAnimator?.StartTalkingAnimation();
        if (stopVoiceButton != null) stopVoiceButton.gameObject.SetActive(true);
        TextToSpeech.Instance.StartSpeak(next);
    }

    private void OnSpeechStart()
    {
        _isSpeaking = true;
        avatarAnimator?.StartTalkingAnimation();
        if (stopVoiceButton != null) stopVoiceButton.gameObject.SetActive(true);
    }

    private void OnSpeechDone()
    {
        // Native callback fires when current chunk ends — feed the next.
        DequeueAndSpeak();
    }

    public void StopVoice()
    {
        _speakQueue.Clear();
        _isSpeaking = false;
        if (TextToSpeech.Instance != null) TextToSpeech.Instance.StopSpeak();
        avatarAnimator?.StopTalkingAnimation();
        if (stopVoiceButton != null) stopVoiceButton.gameObject.SetActive(false);
    }
}
