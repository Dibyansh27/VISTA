using UnityEngine;
using UnityEngine.UI;

public enum AvatarMode
{
    VoiceChat,
    ChatOnly
}

public class AvatarModeManager : MonoBehaviour
{
    [Header("Current Mode")]
    public AvatarMode currentMode = AvatarMode.VoiceChat;

    [Header("References")]
    public VoiceManager voiceManager;
    public ChatbotManager chatbotManager;

    [Header("UI Panels")]
    public GameObject chatUI;     // InputField + Send Button UI Panel
    public GameObject micButton;  // Mic button for voice input

    [Header("Mode Buttons")]
    public Button optionsButton;
    public Button voiceModeButton;
    public Button chatModeButton;

    void Start()
    {
        // Set button listeners
        if (optionsButton != null)
            optionsButton.onClick.AddListener(OnOptionsButtonClicked);

        if (voiceModeButton != null)
            voiceModeButton.onClick.AddListener(OnVoiceModeSelected);

        if (chatModeButton != null)
            chatModeButton.onClick.AddListener(OnChatModeSelected);

        // Hide mode buttons at start
        voiceModeButton.gameObject.SetActive(false);
        chatModeButton.gameObject.SetActive(false);

        ApplyModeSettings();
    }

    private void OnOptionsButtonClicked()
    {
        // Toggle visibility of the mode buttons
        bool isVisible = voiceModeButton.gameObject.activeSelf;
        voiceModeButton.gameObject.SetActive(!isVisible);
        chatModeButton.gameObject.SetActive(!isVisible);
    }

    private void OnVoiceModeSelected()
    {
        SetMode(AvatarMode.VoiceChat);
        HideModeButtons();
    }

    private void OnChatModeSelected()
    {
        SetMode(AvatarMode.ChatOnly);
        HideModeButtons();
    }

    private void HideModeButtons()
    {
        voiceModeButton.gameObject.SetActive(false);
        chatModeButton.gameObject.SetActive(false);
    }

    public void SetMode(AvatarMode mode)
    {
        currentMode = mode;
        ApplyModeSettings();
        Debug.Log("Switched to: " + currentMode);
    }

    private void ApplyModeSettings()
    {
        if (currentMode == AvatarMode.ChatOnly)
        {
            chatUI.SetActive(true);
            micButton.SetActive(false);

            if (voiceManager != null) voiceManager.enabled = false;
        }
        else if (currentMode == AvatarMode.VoiceChat)
        {
            chatUI.SetActive(false);
            micButton.SetActive(true);

            if (voiceManager != null) voiceManager.enabled = true;
        }
    }

    public void ToggleMode()
    {
        if (currentMode == AvatarMode.ChatOnly)
            SetMode(AvatarMode.VoiceChat);
        else
            SetMode(AvatarMode.ChatOnly);
    }
}
